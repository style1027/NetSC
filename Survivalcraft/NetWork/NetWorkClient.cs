//using System;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Net;
//using System.Net.Sockets;
//using System.Threading;
//using Engine;

//using LiteNetLib;
//using LiteNetLib.Utils;

//namespace Game.NetWork
//{
//    public class NetWorkClient
//    {
//        public EventBasedNetListener listener;

//        public NetManager netManager;

//        public Client _server;

//        public WorkStatus WorkStatus;

//        private bool waitForServer = false;

//        private Dictionary<int, Client> clients = new Dictionary<int, Client>();

//        public Client Self;

//        public Package MakePackage(PackageFlag flag,NetDataReader reader) => new Package(flag, reader, Self);

//        public List<Package> SendPackages = new List<Package>();

//        public NetWorkClient()
//        {
//            listener = new EventBasedNetListener();
//            netManager = new NetManager(listener);
//            netManager.MaxConnectAttempts = 6;
//            netManager.DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT;
//            netManager.EnableStatistics = true;
//            listener.PeerConnectedEvent += PeerConnectedEvent;
//            listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
//        }

//        private void AddClient(Client c)
//        {
//            List<int> toRemove = new List<int>();
//            foreach (var pair in clients)
//            {
//                if (pair.Value.GUID == c.GUID)
//                {
//                    toRemove.Add(pair.Key);
//                }
//            }
//            foreach (int k in toRemove)
//            {
//                clients.Remove(k);
//            }
//            clients[c.ID] = c;
//        }

//        /// <summary>
//        /// 连接到服务器
//        /// </summary>
//        /// <param name="ip">服务器的ip地址加端口（例如127.0.0.1:8080）</param>
//        public bool ConnectServer(IPEndPoint ep, bool useFramUpdate = true)
//        {
//            try
//            {
//                Log.Information($"connecting to server at {ep.Address}");
//                netManager.Start();

//                //连接服务器，请求服务器的Client列表
//                var connData = new NetDataWriter();
//                connData.Put("Magic");
//                if (SettingsManager.UserId.Length != 8)
//                {
//                    SettingsManager.UserId = SettingsManager.UserId.Substring(0, 8);
//                }
//                connData.Put(SettingsManager.UserId);
//                //连接并发送数据
//                netManager.Connect(ep, connData);
//                waitForServer = true;
//                //接收事件
//                listener.NetworkReceiveEvent += WaitForClientList;
//                Stopwatch time = Stopwatch.StartNew();
//                while (waitForServer && time.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
//                {
//                    Update();
//                    Thread.Sleep(50);
//                }
//                listener.NetworkReceiveEvent -= WaitForClientList;

//                if (useFramUpdate)
//                {
//                    Window.Closed += Stop;
//                    Window.Frame += Update;
//                    listener.NetworkReceiveEvent += NetworkReceiveEvent;
//                }
//                SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
//            }
//            catch (Exception e)
//            {
//                WorkStatus = WorkStatus.Off;
//            }
//            return WorkStatus==WorkStatus.On;
//        }

//        private void PeerConnectedEvent(NetPeer peer)
//        {
//            Log.Information($"connected to server at {peer.EndPoint}");
//        }

//        public void Update()
//        {
//            netManager.PollEvents();
//        }

//        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
//        {
//            Log.Information($"disconnected from server at {peer.EndPoint}");
//            Stop();
//            if (CommonLib.ReadyToPlay)
//            {
//                ProjectNet.QueQueList.Enqueue(() => {
//                    ScreensManager.SwitchScreen("MainMenu");
//                    DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
//                    return true;
//                });
//            }
//            waitForServer = false;
//        }
//        /// <summary>
//        /// 获取服务器返回的Client列表(包含本身)并设置服务器的Client
//        /// </summary>
//        /// <param name="peer"></param>
//        /// <param name="reader"></param>
//        /// <param name="method"></param>
//        private void WaitForClientList(NetPeer peer, NetPacketReader reader, DeliveryMethod method)
//        {
//            try
//            {
//                byte count = reader.GetByte();
//                for (int i = 0; i < count; i++)
//                {
//                    var id = reader.GetByte();
//                    AddClient(new Client(id, reader.GetString()));
//                }
//                _server = clients[0];
//                _server.peer = peer;
//                foreach (var c in clients.Values)
//                {
//                    if (c.GUID == SettingsManager.UserId)
//                        Self = c;
//                }
//                if (Self == null) throw new Exception("cannot find self in client infos");
//                waitForServer = false;
//                CheckConnection();
//                WorkStatus = WorkStatus.Off;
//                Log.Information($"recived client infos: id={Self.ID}");
//            }
//            catch (Exception e)
//            {
//                Log.Error(e);
//                Stop();
//                if (CommonLib.ReadyToPlay)
//                {
//                    ProjectNet.QueQueList.Enqueue(() => {
//                        ScreensManager.SwitchScreen("MainMenu");
//                        DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
//                        return true;
//                    });
//                }
//            }
//        }

//        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
//        {
//            try
//            {
//                byte cid = reader.GetByte();
//                Package p = Package.MakePackage(clients[cid], reader);
//                if (peer.Id != _server.peer.Id) return;
//#if LOG_MSG
//                Log.Debug($"recived package from {peer.EndPoint}: {p.Flag}");
//#endif
//                if (p.Flag == PackageFlag.ClientJoin)
//                {
//                    var r = new NetDataReader(p.Data);
//                    AddClient(new Client(r.GetByte(), r.GetString()));
//                }
//                else
//                {
//                    lock (_server._packages)
//                    {
//                        _server._packages.Enqueue(p);
//                    }
//                }
//            }
//            catch (Exception e)
//            {
//                Log.Error(e);
//                Stop();
//                if (CommonLib.ReadyToPlay)
//                {
//                    ProjectNet.QueQueList.Enqueue(() => {
//                        ScreensManager.SwitchScreen("MainMenu");
//                        DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
//                        return true;
//                    });
//                }
//            }
//            finally
//            {
//                reader.Recycle();
//            }
//        }

//        public void CheckConnection()
//        {
//            if (_server.peer != null && (_server.peer.ConnectionState | ConnectionState.Connected) != 0) WorkStatus = WorkStatus.On;
//            else WorkStatus = WorkStatus.Off;
//        }

//        // 从服务端断开
//        public void Stop()
//        {
//            Log.Information("disconnected from server");
//            try
//            {
//                netManager.DisconnectAll();
//                netManager.Stop();
//                _server._packages.Clear();
//            }
//            catch
//            {
//            }
//            finally
//            {
//                WorkStatus = WorkStatus.Off;
//            }
//            SubsystemTerrain.UserChunks.Clear();
//            if (CommonLib.ReadyToPlay) {
//                ProjectNet.QueQueList.Enqueue(()=> {
//                    ScreensManager.SwitchScreen("NetPlay");
//                    DialogsManager.ShowDialog(null, new MessageDialog("连接失败", "与服务器连接断开", "确定", null, (a) => { DialogsManager.HideAllDialogs(); }));
//                    CommonLib.ReadyToPlay = false;
//                    Window.Closed -= Stop;
//                    Window.Frame -= Update;
//                    return true;
//                });
//            }
//        }

//        public Package CreatePackage(PackageFlag p, DeliveryMethod? method = null) {
//            Package package = new Package(p);
//            package.DeliveryMethod = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.Flag);
//            SendPackages.Add(package);
//            return package;
//        }

//        public void SendPackage()
//        {
//            for (int i=0;i<SendPackages.Count;i++) {
//                try
//                {
//                    if (_server.peer != null)
//                    {
//                        _server.peer.Send(SendPackages[i].Serialize(), SendPackages[i].DeliveryMethod);
//#if LOG_MSG
//                        Log.Debug($"sent package to {_server.peer.EndPoint}: {p.Flag}");
//#endif
//                    }
//                    else
//                    {
//                        Log.Error("not connected to server");
//                        Stop();
//                    }
//                }
//                catch (Exception e)
//                {
//                    Log.Error(e.Message);
//                    Log.Information(e.StackTrace);
//                    Stop();
//                }

//            }
//        }

//        // 获取包
//        public bool NextPackage(out Package p)
//        {
//            lock (_server._packages)
//            {
//                if (_server._packages.Count > 0)
//                {
//                    p = _server._packages.Dequeue();
//                    return true;
//                }
//            }
//            p = null;
//            return false;
//        }

//    }
//}
