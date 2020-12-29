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
        public List<Package> _packages = new List<Package>();// 数据包
        public List<Client> _clients = new List<Client>();//客户列表
        private int _packageSize;// 数据包大小

        public NetWorkServer() {
            _packageSize = CommonLib.PackageSize();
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
                        RemoveClient(c);
                    }
                    _clients.Clear();
                }

                // 清空数据包
                lock (_packages)
                {
                    _packages.Clear();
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
                client.pendingData = new List<byte>();

                // 把客户加入到客户列表
                lock (_clients)
                {
                    AddClient(client);
                    Log.Information("client "+client.client.Client.AddressFamily+" has been joined");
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

        // 从客户端接收数据的回调函数
        //处理接收到的客户端的数据
        private void HandleClientDataReceived(IAsyncResult iar)
        {
            try
            {
                if (isServer)
                {
                    Client client = (Client)iar.AsyncState;
                    NetworkStream ns = client.client.GetStream();
                    int bytesRead = ns.EndRead(iar);

                    // 连接中断
                    if (bytesRead == 0)
                    {
                        lock (_clients)
                        {
                            _clients.Remove(client);
                        }
                        return;
                    }

                    // 保存数据
                    for (int i = 0; i < bytesRead; ++i)
                    {
                        client.pendingData.Add(client.buffer[i]);
                    }

                    // 把数据解析成包
                    while (client.pendingData.Count >= _packageSize)
                    {
                        byte[] bp = client.pendingData.GetRange(0, _packageSize).ToArray();
                        client.pendingData.RemoveRange(0, _packageSize);
                        // 把数据包分发给所有客户
                        lock (_clients)
                        {
                            foreach (Client c in _clients)
                            {
                                c.client.GetStream().Write(bp, 0, _packageSize);
                                c.client.GetStream().Flush();
                            }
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
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
        }
    }
}
