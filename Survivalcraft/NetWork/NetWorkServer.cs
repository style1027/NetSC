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
        public NetWorkServer() {
        }
        // 加入客户
        private void AddClient(Client c)
        {
            _clients.Add(c);
        }

        // 删除客户
        private void RemoveClient(Client c)
        {
            c.client.Client.Disconnect(false);
        }


        public void StartServer()
        {
            try
            {
                tcpListener = new TcpListener(IPAddress.Parse(CommonLib.IP), 8080);
                tcpListener.Start();
                tcpListener.BeginAcceptSocket(HandleAccepted, tcpListener);//绑定监听
                isServer = true;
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
                TcpClient tcpClient = tcpListener.EndAcceptTcpClient(iar);
                Client client = new Client();
                client.client = tcpClient;
                client.buffer = new byte[tcpClient.ReceiveBufferSize];
                client._packages = new List<Package>();
                client.pendingData = new List<byte>();

                // 把客户加入到客户列表
                lock (_clients)
                {
                    AddClient(client);
                    Log.Information("客户端 "+client.client.Client.RemoteEndPoint.ToString()+" 已加入连接");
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
        }
        //收到来自客户端的数据
        private void HandleClientDataReceived(IAsyncResult iar)
        {
            try
            {
                lock (syncInstanceObj) {
                    if (isServer)
                    {
                        Client client = (Client)iar.AsyncState;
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
                                _clients.Remove(client);
                                Log.Information(client.client.Client.RemoteEndPoint.ToString()+"连接断开");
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
                                // 把数据包分发给所有客户
                                lock (_clients)
                                {
                                    foreach (Client c in _clients)
                                    {
                                        c.client.GetStream().Write(bp, 0, client.packagesize);
                                        c.client.GetStream().Flush();
                                    }
                                }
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
        public void SendPackage(Package p,Client client)
        {
            try
            {
                byte[] bp;
                //发送hello包
                bp = CommonLib.Serialize(p);
                lock (_clients)
                {
                    client.client.GetStream().Write(bp, 0, bp.Length);
                    client.client.GetStream().Flush();
                }
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
                // 断开服务端
                client.client.Dispose();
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
