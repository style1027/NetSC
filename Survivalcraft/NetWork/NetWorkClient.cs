using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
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
        public bool DoDisconnect = false;
        /// <summary>
        /// 连接到服务器
        /// </summary>
        /// <param name="ip">服务器的ip地址加端口（例如127.0.0.1:8080）</param>
        public void ConnectServer(string ip)
        {
            try
            {
                if (Uri.TryCreate(string.Format("http://{0}", ip), UriKind.Absolute, out Uri uri))
                {
                    TcpClient tcpServer = new TcpClient();
                    tcpServer.ReceiveBufferSize = 81920;//80kb
                    tcpServer.Connect(uri.Host, uri.IsDefaultPort ? 8080 : uri.Port);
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
            }
            catch (Exception e)
            {
                _connected = false;
            }
        }

        public void CheckConnection()
        {
            _connected = _server.client.Connected;
        }

        // 从服务端断开
        public void DisconnectServer()
        {
            try
            {
                lock (_server.client)
                {
                    _server._packages.Clear();
                    _server.client.Client.Close();
                }
            }catch
            {
            }
            if (CommonLib.ReadyToPlay) {
                ProjectNet.QueQueList.Add(()=> {
                    _connected = false;
                    ProjectNet.readyToLoad = false;
                    Log.Information("switching to net play");
                    ScreensManager.SwitchScreen("NetPlay");
                    DialogsManager.ShowDialog(null, new MessageDialog("连接失败", "与服务器连接断开", "确定", null, (a) => { DialogsManager.HideAllDialogs(); }));
                    CommonLib.ReadyToPlay = false;
                    return true;
                });
            }

            CommonLib.ReadyToPlay = false;
        }
        //从服务端读取数据的回调函数
        //读取服务器发送过来的数据
        private void HandleServerDataReceived(IAsyncResult iar)
        {
            lock (syncInstanceObj) {
                try {
                    int bytesRead=0;
                    Client server = (Client)iar.AsyncState;

                    if (server.client.Connected)
                    {
                        NetworkStream ns = server.client.GetStream();
                        bytesRead = ns.EndRead(iar);
                    }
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
                catch{
                    DisconnectServer();
                    if (CommonLib.ReadyToPlay) {
                        ProjectNet.QueQueList.Add(()=> {
                            ScreensManager.SwitchScreen("MainMenu");
                            DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
                            return true;
                        });
                    }
                }
            }
        }

        //发送自己的当前的状态包给服务端
        //每一帧发送一次心跳包
        public void SendPackage(Package p,bool SendGuid=true)
        {
            try
            {
                if (_connected)
                {
                    byte[] bp;
                    bp = CommonLib.Serialize(p);
                    if(_server.client.Connected)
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
                if (!CommonLib.ReadyToPlay) {
                    Log.Debug($"处理包:[{p.packageHeader.Flag}]");
                    Log.Debug(CommonLib.GetStackTraceModelName());
                }
                _server._packages.RemoveAt(0);
            }

            return true;
        }

    }
}
