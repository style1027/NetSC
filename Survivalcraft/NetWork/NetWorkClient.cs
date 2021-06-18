using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Engine;

using LiteNetLib;
using LiteNetLib.Utils;

namespace Game.NetWork
{
    public class NetWorkClient
    {
        public EventBasedNetListener listener;
        public NetManager netManager;
        public Client _server;
        public bool _connected;// 连接至服务端

        private bool waitForServer = false;

        private Dictionary<int, Client> clients = new Dictionary<int, Client>();
        public Client Self;

        public Package MakePackage(CommonLib.PackageFlag flag, byte[] data = null) => new Package(flag, data, Self);

        public event Action<IPEndPoint, NetDataReader> OnUnconnectedPackage;

        public NetWorkClient()
        {
            listener = new EventBasedNetListener();
            netManager = new NetManager(listener);
            netManager.MaxConnectAttempts = 6;
            netManager.DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT;
            netManager.EnableStatistics = true;
            listener.PeerConnectedEvent += PeerConnectedEvent;
            listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
            listener.NetworkReceiveUnconnectedEvent += UnconnectedReceiveEvent;
        }

        public void SendUnconnected(Package p, IPEndPoint ep)
        {
            netManager.SendUnconnectedMessage(p.Serialize(), ep);
        }

        private void AddClient(Client c)
        {
            List<int> toRemove = new List<int>();
            foreach (var pair in clients)
            {
                if (pair.Value.GUID == c.GUID)
                {
                    toRemove.Add(pair.Key);
                }
            }
            foreach (int k in toRemove)
            {
                clients.Remove(k);
            }
            clients[c.ID] = c;
        }

        /// <summary>
        /// 连接到服务器
        /// </summary>
        /// <param name="ip">服务器的ip地址加端口（例如127.0.0.1:8080）</param>
        public bool ConnectServer(IPEndPoint ep, bool useFramUpdate = true)
        {
            try
            {
                Log.Information($"connecting to server at {ep.Address}");
                netManager.Start();
                var connData = new LiteNetLib.Utils.NetDataWriter();
                connData.Put("Magic");
                connData.Put(SettingsManager.UserId);
                netManager.Connect(ep, connData);

                waitForServer = true;
                listener.NetworkReceiveEvent += WaitForClientList;
                Stopwatch time = Stopwatch.StartNew();
                while (waitForServer && time.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
                {
                    Update();
                    Thread.Sleep(50);
                }
                listener.NetworkReceiveEvent -= WaitForClientList;

                if (_connected && useFramUpdate)
                {
                    Window.Closed += DisconnectServer;
                    Window.Frame += Update;
                    listener.NetworkReceiveEvent += NetworkReceiveEvent;
                }
                SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
            }
            catch (Exception e)
            {
                _connected = false;
            }
            return _connected;
        }

        private void PeerConnectedEvent(NetPeer peer)
        {
            Log.Information($"connected to server at {peer.EndPoint}");
        }

        public void Update()
        {
            netManager.PollEvents();
        }

        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"disconnected from server at {peer.EndPoint}");
            DisconnectServer();
            if (CommonLib.ReadyToPlay)
            {
                ProjectNet.QueQueList.Enqueue(() => {
                    ScreensManager.SwitchScreen("MainMenu");
                    DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
                    return true;
                });
            }
            waitForServer = false;
        }

        private void WaitForClientList(NetPeer peer, NetPacketReader reader, DeliveryMethod method)
        {
            try
            {
                byte count = reader.GetByte();
                for (int i = 0; i < count; i++)
                {
                    var id = reader.GetByte();
                    AddClient(new Client(id, reader.GetString()));
                }
                _server = clients[0];
                _server.peer = peer;
                foreach (var c in clients.Values)
                {
                    if (c.GUID == SettingsManager.UserId)
                        Self = c;
                }
                if (Self == null) throw new Exception("cannot find self in client infos");
                waitForServer = false;
                CheckConnection();
                _connected = true;
                Log.Information($"recived client infos: id={Self.ID}");
            }
            catch (Exception e)
            {
                Log.Error(e);
                DisconnectServer();
                if (CommonLib.ReadyToPlay)
                {
                    ProjectNet.QueQueList.Enqueue(() => {
                        ScreensManager.SwitchScreen("MainMenu");
                        DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
                        return true;
                    });
                }
            }
        }

        private void UnconnectedReceiveEvent(IPEndPoint remoteEndPoint, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            try
            {
                OnUnconnectedPackage?.Invoke(remoteEndPoint, reader);
            }
            catch
            {
            }
            finally
            {
                reader.Recycle();
            }
        }

        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            try
            {
                byte cid = reader.GetByte();
                Package p = Package.MakePackage(clients[cid], reader);
                if (peer.Id != _server.peer.Id) return;
#if LOG_MSG
                Log.Debug($"recived package from {peer.EndPoint}: {p.Flag}");
#endif
                if (p.Flag == CommonLib.PackageFlag.ClientJoin)
                {
                    var r = new LiteNetLib.Utils.NetDataReader(p.Data);
                    AddClient(new Client(r.GetByte(), r.GetString()));
                }
                else
                {
                    lock (_server._packages)
                    {
                        _server._packages.Enqueue(p);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                DisconnectServer();
                if (CommonLib.ReadyToPlay)
                {
                    ProjectNet.QueQueList.Enqueue(() => {
                        ScreensManager.SwitchScreen("MainMenu");
                        DialogsManager.ShowDialog(null, new AlertDialog("连接断开", "与服务器的连接已断开", "确定", null, () => DialogsManager.HideAllDialogs()));
                        return true;
                    });
                }
            }
            finally
            {
                reader.Recycle();
            }
        }

        public void CheckConnection()
        {
            _connected = _server.peer != null && (_server.peer.ConnectionState | ConnectionState.Connected) != 0;
        }

        // 从服务端断开
        public void DisconnectServer()
        {
            Log.Information("disconnected from server");
            try
            {
                _server._packages.Clear();
                netManager.DisconnectAll();
                netManager.Stop();
            }
            catch
            {
            }
            finally
            {
                _connected = false;
            }
            SubsystemTerrain.UserChunks.Clear();
            if (CommonLib.ReadyToPlay) {
                ProjectNet.QueQueList.Enqueue(()=> {
                    ScreensManager.SwitchScreen("NetPlay");
                    DialogsManager.ShowDialog(null, new MessageDialog("连接失败", "与服务器连接断开", "确定", null, (a) => { DialogsManager.HideAllDialogs(); }));
                    CommonLib.ReadyToPlay = false;
                    Window.Closed -= DisconnectServer;
                    Window.Frame -= Update;
                    return true;
                });
            }
        }

        //发送自己的当前的状态包给服务端
        //每一帧发送一次心跳包
        public void SendPackage(Package p, DeliveryMethod? method = null)
        {
            try
            {
                if (_connected)
                {
                    if (_server.peer != null)
                    {
                        DeliveryMethod m = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.Flag);
                        _server.peer.Send(p.Serialize(), m);
#if LOG_MSG
                        Log.Debug($"sent package to {_server.peer.EndPoint}: {p.Flag}");
#endif
                    }
                    else
                    {
                        Log.Error("not connected to server");
                        DisconnectServer();
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e.Message);
                Log.Information(e.StackTrace);
                DisconnectServer();
            }
        }

        // 获取包
        public bool NextPackage(out Package p)
        {
            lock (_server._packages)
            {
                if (_server._packages.Count > 0)
                {
                    p = _server._packages.Dequeue();
                    return true;
                }
            }
            p = null;
            return false;
        }

    }
}
