using System;
using System.Net;
using System.Net.Sockets;
using LiteNetLib.Utils;
using Engine;
using System.Collections.Generic;

namespace Game.NetWork
{
    public class NetWorkServer
    {
        public TcpListener tcpListener;
        public bool isServer;
        public List<Client> _clients = new List<Client>();//客户列表
        public static Object syncInstanceObj = new Object();
        public static Action<string> ClientRemoved;
        public NetWorkServer() {
        }
        // 加入客户
        private void AddClient(Client c)
        {
            _clients.Add(c);
            Log.Information("客户端 " + c.client.Client.RemoteEndPoint.ToString() + " 已加入连接");
        }

        // 删除客户
        private void RemoveClient(Client c)
        {
            if (_clients.Contains(c)) {
                _clients.Remove(c);
                ClientRemoved?.Invoke(c.GUID);
                Log.Information(c.GUID + "连接断开");
            }
        }


        public void StartServer()
        {
            try
            {
                tcpListener = new TcpListener(IPAddress.Parse(CommonLib.IP), 8080);
                tcpListener.Start();
                tcpListener.BeginAcceptSocket(HandleAccepted, tcpListener);//绑定监听
                isServer = true;
                Log.Information("开启服务器成功");
            }
            catch (Exception e)
            {
                isServer = false;
                Log.Error(e.Message);
            }
        }
        // 停止停止服务端
        public void StopServer()
        {
            try
            {
                tcpListener.Stop();
                // 清空客户列表
                lock (_clients)
                {
                    foreach (Client c in _clients)
                    {
                        // 清空数据包
                        c._packages.Clear();
                        RemoveClient(c);
                    }
                    _clients.Clear();
                }
                isServer = false;
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
        }
        //处理连接请求
        private void HandleAccepted(IAsyncResult iar)
        {
            if (isServer)
            {
                try {
                    TcpClient tcpClient = tcpListener.EndAcceptTcpClient(iar);
                    Client client = new Client();
                    client.client = tcpClient;
                    client.buffer = new byte[tcpClient.ReceiveBufferSize];
                    client._packages = new List<Package>();
                    client.pendingData = new List<byte>();
                    client.ID = new Game.Random().Int(1, 9999);
                    // 把客户加入到客户列表
                    lock (_clients)
                    {
                        AddClient(client);
                    }

                    // 开始异步接收从客户端收到的数据
                    tcpClient.GetStream().BeginRead(
                            client.buffer,
                            0,
                            client.buffer.Length,
                            HandleClientDataReceived,
                            client);

                    // 开始异步接收连接
                    tcpListener.BeginAcceptSocket(HandleAccepted, tcpListener);

                }
                catch { 
                
                }
            }
        }
        //收到来自客户端的数据
        private void HandleClientDataReceived(IAsyncResult iar)
        {
            Client client = (Client)iar.AsyncState;
            try
            {
                lock (syncInstanceObj) {
                    if (isServer)
                    {
                        int bytesRead = 0;
                        try {
                            NetworkStream ns = client.client.GetStream();
                            bytesRead = ns.EndRead(iar);
                        }catch {
                        }
                        // 连接中断
                        if (bytesRead == 0)
                        {
                            lock (_clients)
                            {
                                RemoveClient(client);
                            }
                            return;
                        }

                        // 保存数据
                        for (int i = 0; i < bytesRead; ++i)
                        {
                            client.pendingData.Add(client.buffer[i]);
                        }
                        if (client.LastPackage == null) client.packagesize = new PackageHeader().GetSize();
                        //把数据解析成包
                        while (client.pendingData.Count >= client.packagesize)
                        {
                            byte[] bp = client.pendingData.GetRange(0, client.packagesize).ToArray();
                            client.pendingData.RemoveRange(0, client.packagesize);
                            if (client.LastPackage == null)
                            {
                                client.LastPackage = new Package();
                                client.LastPackage.packageHeader = new PackageHeader();
                                client.LastPackage.packageHeader.DeCode(bp);
                                lock (_clients)
                                {
                                    foreach (Client c in _clients)
                                    {
                                        if (c.ID == client.ID) continue;
                                        c.client.GetStream().Write(bp, 0, client.packagesize);
                                        c.client.GetStream().Flush();
                                    }
                                }
                                client.packagesize = client.LastPackage.packageHeader.PackageSize;
                            }
                            else
                            {
                                client.LastPackage.packageData = new PackageData();
                                client.LastPackage.packageData.DeCode(bp);
                                Package package = new Package();
                                package.packageHeader = client.LastPackage.packageHeader;
                                package.packageData = client.LastPackage.packageData;
                                client._packages.Add(package);
                                client.LastPackage = null;
                                lock (_clients)
                                {
                                    foreach (Client c in _clients)
                                    {
                                        if (c.ID == client.ID) continue;
                                        c.client.GetStream().Write(bp, 0, client.packagesize);
                                        c.client.GetStream().Flush();
                                    }
                                }
                                // 把数据包分发给所有客户
                                client.packagesize = new PackageHeader().GetSize();
                            }
                        }
                        // 开始异步接收从客户端收到的数据
                        client.client.GetStream().BeginRead(
                                client.buffer,
                                0,
                                client.buffer.Length,
                                HandleClientDataReceived,
                                client);
                    }

                }
            }
            catch (Exception e)
            {
                RemoveClient(client);
                Log.Information(e.Message);
            }
        }
        public bool GetClientByGUID(string guid,out Client client) {
            foreach (Client s in _clients) {
                if (s.GUID == guid)
                {
                    client = s;
                    return true;
                }
            }
            client = new Client();
            return false;
        }
        public bool GetClientByID(int id, out Client client)
        {
            foreach (Client s in _clients)
            {
                if (s.ID == id)
                {
                    client = s;
                    return true;
                }
            }
            client = new Client();
            return false;
        }
        public void SendPackage(Package p,Client client,bool isServer=false)
        {
            if(isServer||string.IsNullOrEmpty(p.packageData.GUID))p.Guid = SettingsManager.UserId;
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);
            lock (_clients)
            {
                try
                {
                    client.client.GetStream().Write(bp, 0, bp.Length);
                    client.client.GetStream().Flush();
                }
                catch (Exception e)
                {
                    RemoveClient(client);
                    Log.Information(e.Message);
                }
            }
        }
        /// <summary>
        /// 向客户端发送数据包
        /// </summary>
        /// <param name="p">数据包</param>
        /// <param name="isServer">是否为服务器向客户发送数据</param>
        /// <param name="toSelf">是否向客户本身发送数据</param>
        public void SendPackage(Package p,bool isServer=true)
        {
            if(isServer)p.Guid = SettingsManager.UserId;
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);
            lock (_clients)
            {
                foreach (Client client in _clients)
                {
                    if (!client.isReady) continue;
                    try
                    {
                        client.client.GetStream().Write(bp, 0, bp.Length);
                        client.client.GetStream().Flush();
                    }
                    catch (Exception e)
                    {
                        RemoveClient(client);
                        Log.Information(e.Message);
                    }

                }
            }
        }

        public bool NextPackage(out Package p,out Client connection)
        {
            lock (_clients) {
                foreach (Client client in _clients) {
                    if (client._packages.Count == 0)
                    {
                        p = new Package();
                        connection = new Client();
                        return false;
                    }
                    connection = client;
                    p = client._packages[0];
                    client._packages.RemoveAt(0);
                    return true;
                }
            }
            p = new Package();
            connection = new Client();
            return false;
        }
    }
}
