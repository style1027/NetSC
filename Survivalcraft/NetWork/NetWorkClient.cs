using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using Engine;

namespace Game.NetWork
{
    public class NetWorkClient
    {
        public Client _server;
        public bool _connected;// 连接至服务端        
        public int _packageSize;// 数据包大小
        public List<Package> _packages = new List<Package>();// 数据包
        public void ConnectServer(string _ip,int _port)
        {
            try
            {
                TcpClient tcpServer = new TcpClient();
                tcpServer.Connect(_ip, _port);
                _server = new Client();
                _server.client = tcpServer;
                _server.buffer = new byte[tcpServer.ReceiveBufferSize];
                _server.pendingData = new List<byte>();

                // 异步接收服务端数据
                tcpServer.GetStream().BeginRead(
                    _server.buffer,
                    0,
                    tcpServer.ReceiveBufferSize,
                    HandleServerDataReceived,
                    _server);

                _connected = true;
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
        }

        // 从服务端断开
        public void DisconnectServer()
        {
            try
            {
                lock (_server.client)
                {
                    _server.client.Client.Close();
                }

                // 清空数据包
                lock (_packages)
                {
                    _packages.Clear();
                }
                //删除人物操作
                _connected = false;
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
        }
        //从服务端读取数据的回调函数
        //读取服务器发送过来的数据
        private void HandleServerDataReceived(IAsyncResult iar)
        {
            if (_connected)
            {
                Client server = (Client)iar.AsyncState;
                NetworkStream ns = server.client.GetStream();
                int bytesRead = ns.EndRead(iar);

                // 连接中断
                if (bytesRead == 0)
                {
                    DisconnectServer();
                    return;
                }

                // 保存数据
                for (int i = 0; i < bytesRead; ++i)
                {
                    server.pendingData.Add(server.buffer[i]);
                }

                // 把数据解析成包
                while (server.pendingData.Count >= _packageSize)
                {
                    byte[] bp = server.pendingData.GetRange(0, _packageSize).ToArray();
                    server.pendingData.RemoveRange(0, _packageSize);

                    // 把数据转换成包然后再储存包列表
                    object obj;
                    CommonLib.Deserialize(bp, out obj);

                    lock (_packages)
                    {
                        Package package = (Package)obj;
                        Log.Information("receive package msg:" + package.msg);
                        _packages.Add(package);
                    }
                }
                // 异步接收服务端数据
                server.client.GetStream().BeginRead(
                    server.buffer,
                    0,
                    server.client.ReceiveBufferSize,
                    HandleServerDataReceived,
                    server);
            }
        }

        //发送自己的当前的状态包给服务端
        //每一帧发送一次心跳包
        public void SendStatus()
        {
            try
            {
                if (_connected)
                {
                    //发送状态包
                    Package p = new Package();
                    p.msg = "hello";
                    // 发送包到服务端
                    byte[] bp;
                    CommonLib.Serialize(p, out bp);

                    lock (_server.client)
                    {
                        _server.client.GetStream().Write(bp, 0, _packageSize);
                        _server.client.GetStream().Flush();
                    }
                }
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
                // 断开服务端
                DisconnectServer();
            }
        }

        // 获取包
        public bool NextPackage(out Package p)
        {
            lock (_packages)
            {
                if (_packages.Count == 0)
                {
                    p = new Package();
                    return false;
                }

                p = _packages[0];
                _packages.RemoveAt(0);
            }

            return true;
        }

    }
}
