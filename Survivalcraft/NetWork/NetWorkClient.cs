using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using Engine;

namespace Game.NetWork
{
    public class NetWorkClient
    {

        public static Object syncInstanceObj = new Object();
        public Client _server;
        public bool _connected;// 连接至服务端        
        public List<Package> _packages = new List<Package>();// 数据包
        public void ConnectServer(string _ip,int _port)
        {
            try
            {
                TcpClient tcpServer = new TcpClient();
                tcpServer.Connect(_ip, _port);
                _server = new Client();
                _server.GUID = SettingsManager.UserId;
                _server.client = tcpServer;
                _server._packages = new List<Package>();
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
                _connected = false;
                Log.Information(e.Message);
            }
        }

        // 从服务端断开
        public void DisconnectServer(bool back=true)
        {
            try
            {
                lock (_server.client)
                {
                    _server.client.Client.Close();
                }

                // 清空数据包
                lock (_server._packages)
                {
                    _server._packages.Clear();
                }
                //删除人物操作
                _connected = false;
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
            if (back) {
                GameManager.DisposeProject();
                ScreensManager.SwitchScreen("MainMenu");

            }
        }
        //从服务端读取数据的回调函数
        //读取服务器发送过来的数据
        private void HandleServerDataReceived(IAsyncResult iar)
        {
            lock (syncInstanceObj) {
                try {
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
                        if (server.LastPackage == null) server.packagesize = new PackageHeader().GetSize();
                        // 把数据解析成包
                        while (server.pendingData.Count >= server.packagesize)
                        {
                            byte[] bp = server.pendingData.GetRange(0, server.packagesize).ToArray();
                            server.pendingData.RemoveRange(0, server.packagesize);
                            // 把数据转换成包然后再储存包列表
                            lock (_server._packages)
                            {
                                if (server.LastPackage == null)
                                {
                                    server.LastPackage = new Package();
                                    server.LastPackage.packageHeader.DeCode(bp);
                                    server.packagesize = server.LastPackage.packageHeader.PackageSize;
                                }
                                else
                                {
                                    server.LastPackage.packageData = new PackageData();
                                    server.LastPackage.packageData.DeCode(bp);
                                    Package package = new Package();
                                    package.packageHeader = server.LastPackage.packageHeader;
                                    package.packageData = server.LastPackage.packageData;
                                    _server._packages.Add(package);
                                    server.packagesize = new PackageHeader().GetSize();
                                    server.LastPackage = null;
                                }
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
                catch(Exception e) {
                    Log.Information(e.Message);
                }
            }
        }

        //发送自己的当前的状态包给服务端
        //每一帧发送一次心跳包
        public void SendPackage(Package p)
        {
            try
            {
                if (_connected)
                {
                    byte[] bp;
                    //发送hello包
                    p.packageData.GUID = SettingsManager.UserId;
                    bp = CommonLib.Serialize(p);
                    lock (_server.client)
                    {
                        NetworkStream ns = _server.client.GetStream();
                        IAsyncResult asyncResult = ns.BeginWrite(bp, 0, bp.Length, null, null);
                        if (!asyncResult.AsyncWaitHandle.WaitOne())
                        {
                            DisconnectServer();
                        }
                        else
                        {
                            ns.EndWrite(asyncResult);
                        }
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
            lock (_server._packages)
            {
                if (_server._packages.Count == 0)
                {
                    p = new Package();
                    return false;
                }

                p = _server._packages[0];
                _server._packages.RemoveAt(0);
            }

            return true;
        }

    }
}
