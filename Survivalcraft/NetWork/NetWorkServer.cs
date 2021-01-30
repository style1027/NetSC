using System;
using System.Net;
using System.Net.Sockets;
using Engine;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public class NetWorkServer
    {
        public TcpListener tcpListener;
        public bool isServer;
        public List<Client> _clients = new List<Client>();//客户列表
        public List<Client> clientToRemove = new List<Client>();
        public static Object syncInstanceObj = new Object();
        public static Action<string> ClientRemoved;
        public NetWorkServer() {
        }
        // 加入客户
        private void AddClient(Client c)
        {
            _clients.Add(c);
        }

        // 删除客户
        public void RemoveClient(Client c)
        {
            if (_clients.Contains(c))
            {
                _clients.Remove(c);
                c.client.Close();
                ClientRemoved?.Invoke(c.GUID);
            }
        }


        public void StartServer()
        {
            try
            {
                SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
                tcpListener = new TcpListener(IPAddress.Any, SettingsManager.ServerPort);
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
                isServer = false;
                tcpListener.Stop();
                // 清空客户列表
                lock (_clients)
                {
                    List<Client> toRemove = new List<Client>();
                    foreach (Client c in _clients)
                    {
                        c.client.Client.Close();
                        // 清空数据包
                        c._packages.Clear();
                        toRemove.Add(c);
                    }
                    for (int i=0;i<toRemove.Count;i++) {
                        RemoveClient(toRemove[i]);
                    }
                    _clients.Clear();
                }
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
                try
                {
                    TcpClient tcpClient = tcpListener.EndAcceptTcpClient(iar);
                    Client client = new Client();
                    client.client = tcpClient;
                    client.client.ReceiveBufferSize = 81920;
                    client.buffer = new byte[tcpClient.ReceiveBufferSize];
                    client._packages = new List<Package>();
                    client.pendingData = new List<byte>();
                    client.ID = new Random().Int(1, 99999);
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
                            new AsyncCallback(HandleClientDataReceived),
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
                lock (_clients)
                {
                    int bytesRead = 0;
                    if (client.client.Connected)
                    {
                        NetworkStream ns = client.client.GetStream();
                        bytesRead = ns.EndRead(iar);
                    }
                    else {
                        RemoveClient(client);
                    }
                    // 连接中断
                    if (bytesRead == 0)
                    {
                        RemoveClient(client);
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
            catch
            {
                RemoveClient(client);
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
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);
            lock (_clients)
            {
                try
                {
                    NetworkStream ns = client.client.GetStream();
                    IAsyncResult asyncResult = ns.BeginWrite(bp, 0, bp.Length, null, null);
                    if (!asyncResult.AsyncWaitHandle.WaitOne())
                    {
                        clientToRemove.Add(client);
                    }
                    else
                    {
                        ns.EndWrite(asyncResult);
                    }
                }
                catch
                {
                    clientToRemove.Add(client);
                }
                if (clientToRemove.Count > 0)
                {
                    for (int i = 0; i < clientToRemove.Count; i++)
                    {
                        RemoveClient(clientToRemove[i]);
                    }
                }
            }
        }
        /// <summary>
        /// 向客户端发送数据包
        /// </summary>
        /// <param name="p">数据包</param>
        public void SendPackage(Package p,bool sendToSelf=false,bool sendToNoReady=false)
        {
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);
            lock (_clients)
            {
                for (int i=0;i<_clients.Count;i++) {
                    Client client = _clients[i];
                    if (!client.isReady && !sendToNoReady) continue;
                    if (!sendToSelf && p.FromClientID == client.ID) continue;
                    try
                    {
                        NetworkStream ns = client.client.GetStream();
                        IAsyncResult asyncResult = ns.BeginWrite(bp, 0, bp.Length, null, null);
                        if (!asyncResult.AsyncWaitHandle.WaitOne())
                        {
                            clientToRemove.Add(client);
                        }
                        else
                        {
                            ns.EndWrite(asyncResult);
                        }
                    }
                    catch
                    {
                        clientToRemove.Add(client);
                    }
                }
                if (clientToRemove.Count > 0)
                {
                    for (int i = 0; i < clientToRemove.Count; i++)
                    {
                        RemoveClient(clientToRemove[i]);
                    }
                }
            }
        }

        public bool NextPackage(out Package p,out Client connection)
        {
            lock (_clients) {

                foreach (Client client in _clients) {
                    if (client._packages.Count == 0) continue;
                    connection = client;
                    p = client._packages[0];
                    if (p == null) return false;
                    client._packages.RemoveAt(0);
                    return true;
                }
            }
            p = null;
            connection = null;
            return false;
        }
    }
}
