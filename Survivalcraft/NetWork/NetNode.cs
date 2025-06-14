using LiteNetLib;
using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using LiteNetLib.Utils;
using Game.NetWork.Packages;
using GameEntitySystem;

namespace Game.NetWork
{
    public class NetNode
    {
        public enum Stage
        {
            NotConnected,
            WaitForClientList,
            Connected
        }

        public readonly EventBasedNetListener listener;

        public readonly NetManager netManager;

        public Client Self { get; set; }

        public Client Server { get; set; }

        public string Error { get; private set; }

        public Stage CurrentStage { get; set; } = Stage.NotConnected;

        public bool IsConnected => CurrentStage == Stage.Connected;

        public bool IsServer => CurrentStage == Stage.Connected && Self == Server;

        private long m_lastConnectTime = 0;

        private const byte verifyByte = 0x88;

        public int ClientCount
        {
            get
            {
#if NOGUI
                return Peers.Count();
#else
                return Peers.Count() + 1;
#endif
            }
        }

        public Dictionary<int, Client> Clients = new Dictionary<int, Client>();

        public NetPeer pendingPeer = null;
        // 只有这些客户端同意以后新客户端才能加入
        public HashSet<byte> agreeOnPendingPeer = new HashSet<byte>();

        private Client pendingClient => (Client)pendingPeer?.Tag;

        public IEnumerable<Client> Peers => Clients.Values.Where(c => c != Self);

        /// <summary>
        /// 包发送队列
        /// </summary>
        private List<IPackage> PendingPackages = new List<IPackage>();
        /// <summary>
        /// 包处理队列
        /// </summary>
        private List<IPackage> PendingHanldePackages = new List<IPackage>();

        // 当一个客户端收到一个消息
        public event Action<NetNode, IEnumerable<IPackage>> OnRecieve;
        public Action<Client> OnClientStateChanged;
        public Guid TokenId;
        private readonly NetManager broadcastNetManager;
        private Dictionary<Client, string> ClientsToRemove = new Dictionary<Client, string>();
        private bool isStopping;
        private long sec_length;
        private long sec_length_total;
        private long sec_total;
        public bool AllowHanlde = true;
        public NetNode()
        {
            listener = new EventBasedNetListener();
            netManager = new NetManager(listener)
            {
                MaxConnectAttempts = 6,
                DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT,
                UnconnectedMessagesEnabled = true,
                UseSafeMtu = true,
                UpdateTime = 25,
                ReuseAddress = true
            };
            var broadcastListener = new EventBasedNetListener();
            broadcastListener.NetworkReceiveUnconnectedEvent += HanldeBroadcastUnconnectedEvent;
            broadcastNetManager = new NetManager(broadcastListener);
            broadcastNetManager.UnconnectedMessagesEnabled = true;
            broadcastNetManager.BroadcastReceiveEnabled = true;
        }

        //添加到队列
        public void QueuePackage(IPackage package)
        {
            lock (PendingPackages)
            {
                PendingPackages.Add(package);
            }
        }

        private byte FindUnusedIndex()
        {
            for (byte i = 0; i < 255; i++)
            {
                if (!Clients.ContainsKey(i)) return i;
            }
            throw new Exception("服务器连接人数已满");
        }


        // 创建客户
     
        public Client CreateClient(NetPeer peer, Guid tokenId, Guid guid, string dataId, string nickname)
        {
            if (!IsServer) throw new InvalidOperationException("creating client as non-server");

            if (peer == null)
            {
                Log.Error("Attempted to create client on a non-server NetNode.");
                return null; 
            }

            if (Peers == null)
            {
                Log.Error("Attempted to create client on a non-server NetNode.");
                return null; 
            }

            foreach (var p in Peers)
            {
                if (p.GUID == guid)
                {
                    RemoveClient(p, "账号从其它设备登录");
                }
            }

            var c = new Client(peer, FindUnusedIndex(), tokenId, guid, ProjectNet.project, dataId, nickname);
            peer.Tag = c;
            return c;
        }
        public void AddClient(Client c)
        {
#if NOGUI
            // 伪崩服的触发原因是客户端发现Clients字典中有和自己相同的Guid和ClientID
            // 但是客户端并不需要负责玩家的异常退出部分
            if (CommonLib.WorkType != WorkType.Server)
            {
                Clients[c.ID] = c;
            }
            else
            {
                var toRemove = new List<int>();
                foreach (var pair in Clients)
                {
                    if (pair.Value.GUID == c.GUID)
                    {
                        toRemove.Add(pair.Key);
                    }
                }
                foreach (int k in toRemove)
                {
                    RemoveClient(Clients[k], "玩家从其他地方登录");
                }
                if (Clients.ContainsKey(c.ID))
                {
                    RemoveClient(Clients[c.ID], "检测到重复的ClientID，请重新连接");
                }
                else
                {
                    Clients[c.ID] = c;
                }
            }
#else
            Clients[c.ID] = c;
#endif
        }
        public void RemoveClient(Client c, string reason = null)
        {
            if (ClientsToRemove.ContainsKey(c))
            {
                if (string.IsNullOrEmpty(reason))
                    ClientsToRemove[c] += '\n' + reason;
            }
            else
            {
                ClientsToRemove[c] = reason ?? string.Empty;
            }
        }

        // 删除客户
        public void RemoveClientImmediate(Client c, string reason = null)
        {
            if (c == Self)
            {
                // 如果是自己，停止服务器
                Stop();
                return;
            }

            if (c.Peer != null && c.Peer.ConnectionState != ConnectionState.Disconnected)
            {
                if (string.IsNullOrEmpty(reason)) c.Peer.Disconnect();
                else c.Peer.Disconnect(NetDataWriter.FromString(reason));
            }

            if (c == Server)
            {
                Stop();
                CurrentStage = Stage.NotConnected;
                return;
            }
            if (Clients.ContainsKey(c.ID))
            {
                if (IsServer)
                {
                    QueuePackage(new ClientPackage(c.ID));
                }
                c.State = ClientState.NotConnected;
                OnClientStateChanged?.Invoke(c);
                Clients.Remove(c.ID);
            }
        }
        /// <summary>
        /// 服务器关闭，不执行OnClientStateChanged，防止多次Dispose
        /// </summary>
        /// <param name="reason"></param>
        public void RemoveAllClients(string reason = null)
        {
            var cs = new List<Client>(Clients.Values);
            foreach (var c in cs)
            {
                if (c == Self) continue;
                if (c.Peer != null && c.Peer.ConnectionState != ConnectionState.Disconnected)
                {
                    if (reason != null) c.Peer.Disconnect(NetDataWriter.FromString(reason));
                    else c.Peer.Disconnect();
                }
                Clients.Remove(c.ID);
                c.State = ClientState.NotConnected;
            }
        }

        public Client GetClientByID(byte id)
        {
            if (Clients.ContainsKey(id))
                return Clients[id];
            return null;
        }

        public Client GetClientByGUID(Guid? guid)
        {
            return Clients.Values.FirstOrDefault(c => c.GUID == guid);
        }

        public void HanldeUnconnectedEvent(IPEndPoint ip, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            UnconnectedReceiveEvent(ip, reader, false);
        }

        public void HanldeBroadcastUnconnectedEvent(IPEndPoint ip, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            UnconnectedReceiveEvent(ip, reader, true);
        }

        /// <summary>
        /// 连接断开事件 服务端
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="disconnectInfo"></param>
        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"{peer.EndPoint}连接关闭: " + disconnectInfo.Reason);
            if (disconnectInfo.AdditionalData != null && disconnectInfo.AdditionalData.TryGetString(out string str))
            {
                Log.Information("----Additional message----");
                Log.Information(str);
                Log.Information("----End of message----");
            }
            else str = disconnectInfo.Reason.ToString();

            if (CommonLib.WorkType == WorkType.Client)
            {
                Stop(str);
            }
            else
            {
                Client client = peer.Tag as Client;
                if (client != null)
                {
                    client.State = ClientState.NotConnected;
                    RemoveClientImmediate(client);
                    OnClientStateChanged?.Invoke(client);
                    //同步Client列表
                    if (peer == pendingPeer)
                    {
                        pendingPeer = null;
                        agreeOnPendingPeer.Clear();
                    }
                    else
                    {
                        agreeOnPendingPeer.Remove(client.ID);
                        DeliveryEvent(null, null);
                    }
                }
            }
        }
        /// <summary>
        /// 连接断开事件 客户端
        /// </summary>
        /// <param name="remoteEndPoint"></param>
        /// <param name="reader"></param>
        /// <param name="messageType"></param>
        private void UnconnectedReceiveEvent(IPEndPoint remoteEndPoint, NetPacketReader reader, bool fromBroadcast)
        {
            if (CurrentStage == Stage.NotConnected) return;
            var list = PackageManager.DecodePackages(this, reader, null, null, remoteEndPoint);
            try
            {
                foreach (var c in list)
                {
                    c.From.IsLocalRemote = fromBroadcast;
                    try
                    {
                        c.Handle(null, this, IsServer);
                    }
                    catch (Exception e)
                    {
                        Log.Error(string.Format("[{0}]{1}", c.GetType().Name, e.Message));

                    }
                }
            }
            catch
            {
            }
            finally
            {
                reader.Recycle();
            }
        }
        public void AddPendingHanldePackage(IPackage package)
        {
#if DEBUG
            Log.Information("[排队]添加到处理队列：" + package.ID);
#endif
            PendingHanldePackages.Add(package);
        }
        /// <summary>
        /// 数据接收事件
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="reader"></param>
        /// <param name="deliveryMethod"></param>
        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            if (CurrentStage == Stage.NotConnected) return;
            var fromClient = peer.Tag as Client;
            var list = PackageManager.DecodePackages(this, reader, peer);
            list.InsertRange(0, PendingHanldePackages);
            PendingHanldePackages.Clear();
            try
            {
                if (OnRecieve == null)
                {
#if DEBUG
                    Log.Information("检测到有未处理的包:" + list.Count);
#endif
                    PendingHanldePackages.AddRange(list);
                }
                else
                {
                    OnRecieve?.Invoke(this, list);
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                RemoveClient(fromClient, "Error On RecieveEvent:\n" + e.ToString());
            }
            finally
            {
                reader.Recycle();
            }
        }
        /// <summary>
        /// 连接被拒绝事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="reader"></param>
        /// <param name="type"></param>
        public void HandleConnectionReject(IPEndPoint sender, NetDataReader reader, UnconnectedMessageType type)
        {
            try
            {
                ConnectionRejectPackage rejectPackage = PackageManager.DecodePackage<ConnectionRejectPackage>(this, reader, null, null, sender);
                rejectPackage.Handle(null, this, IsServer);
            }
            catch
            {
            }
        }
        /// <summary>
        /// 新客户端连接事件
        /// </summary>
        /// <param name="request"></param>
        private void ConnectionRequestEvent(ConnectionRequest request)
        {
            //long now = CommonLib.GetMicroSeconds();
            //if (now - m_lastConnectTime < 10000)
            //{
            //    SendWriterFromPackage(new ConnectionRejectPackage("当前连接较多，请等待1秒加入"), request, true);
            //    return;
            //}
            //else
            //{
            //    m_lastConnectTime = CommonLib.GetMicroSeconds();
            //}
            Log.Information("接收到连接请求 " + request.RemoteEndPoint);

#if NOGUI

            if (Game.Server.BanEventManager.IsBanIp(request.RemoteEndPoint.Address.ToString(), this, request) == true)
            {
                return;
            }

#endif

            if (ProjectNet.project == null)
            {
                SendWriterFromPackage(new ConnectionRejectPackage("请等待服务器启动完成后加入"), request, true);
            }
            else if (pendingClient != null)
            {
                Log.Information($"Too Many Request And Reject Current Request:{request.RemoteEndPoint}");
                Log.Information($"Current Pending Client:{pendingClient}");
                SendWriterFromPackage(new ConnectionRejectPackage($"当前服务器连接请求太多，请稍候再试，等待客户端回应数{agreeOnPendingPeer.Count}"), request, true);
            }
            else
            {
                try
                {
                    ConnectionRequestPackage requestPackage = PackageManager.DecodePackage<ConnectionRequestPackage>(this, request.Data, null, request);
                    requestPackage.Handle(ProjectNet.project, this, true);
                }
                catch (Exception e)
                {
                    SendWriterFromPackage(new ConnectionRejectPackage($"错误的连接请求数据包:{e.Message}"), request, true);
                    Log.Information("ConnectionRequestEvent Error:" + e.StackTrace);
                }
            }

        }
        public void StartLocal()
        {
            Clients.Clear();
            Self = new Client(new Guid(SettingsManager.OnlineAccessToken), ProjectNet.project);
            AddClient(Self);
        }
        /// <summary>
        /// 开启服务器
        /// </summary>
        /// <param name="port"></param>
        /// <param name="broadcastPort"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public bool StartServer(int port, int? broadcastPort)
        {
            if (netManager.IsRunning)
            {
                StopImmediate();
                throw new InvalidOperationException("已经开启服务器");
            }
            try
            {
                isStopping = false;
                StartLocal();
                bool flag = netManager.Start(port);
                if (broadcastPort.HasValue)
                {
                    flag &= broadcastNetManager.Start(broadcastPort.Value);
                }
                if (flag)
                {
                    if (SettingsManager.StartModServer && !String.IsNullOrEmpty(SettingsManager.ModServerAddress))
                    {
                        ModFileService.ModFileServer.StartServer(SettingsManager.ModServerAddress);
                        Log.Information("模组服务器已开启");
                    }
                    if (!String.IsNullOrEmpty(SettingsManager.ModServerAddress))
                    {
                        Log.Information($"模组服务器已被指定为: {SettingsManager.ModServerAddress}");
                    }
                    Log.Information($"开启服务器成功，端口 {netManager.LocalPort}");
                    Window.Frame += Update;
                    Window.Closed += StopImmediate;
                    listener.ConnectionRequestEvent += ConnectionRequestEvent;
                    listener.NetworkReceiveUnconnectedEvent += HanldeUnconnectedEvent;
                    listener.NetworkReceiveEvent += NetworkReceiveEvent;
                    listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
                    listener.DeliveryEvent += DeliveryEvent;
                    CurrentStage = Stage.Connected;
                    Server = Self;
                    CommonLib.WorkType = WorkType.Server;
                }
                else
                {
                    CurrentStage = Stage.NotConnected;
                    Stop();
                }
            }
            catch (Exception e)
            {
                Log.Error(e.Message);
            }
            return CurrentStage == Stage.Connected;
        }
        /// <summary>
        /// 连接服务器
        /// </summary>
        /// <param name="ep"></param>
        /// <param name="passwd"></param>
        /// <returns></returns>
        public void ConnectServer(IPEndPoint ep, string passwd = "")
        {
            try
            {
                isStopping = false;
                Log.Information($"connecting to server at {ep.Address}");
                Clients.Clear();
                netManager.Start();
                TokenId = Guid.NewGuid();
                SendWriterFromPackage(new ConnectionRequestPackage(TokenId, ProjectNet.Server_Version, SettingsManager.CommunityAccessUser, SettingsManager.OnlineAccessToken, passwd, ModsManager.ModList), ep, false);
                listener.NetworkReceiveUnconnectedEvent -= HandleConnectionReject;
                listener.NetworkReceiveEvent += NetworkReceiveEvent;
                listener.ConnectionRequestEvent += ConnectionRequestEvent;
                listener.NetworkReceiveUnconnectedEvent += HanldeUnconnectedEvent;
                listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
                listener.NetworkErrorEvent += (obj, arg) =>
                {
                    Log.Information("连接错误" + arg);
                    Stop(arg.ToString());
                };
                CurrentStage = Stage.WaitForClientList;
                CommonLib.WorkType = WorkType.Client;
                Window.Frame += Update;
                Window.Closed += StopImmediate;
            }
            catch
            {
                CurrentStage = Stage.NotConnected;
            }
        }
        /// <summary>
        /// 发送回调事件
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="userData"></param>
        public void DeliveryEvent(NetPeer peer, object userData)
        {
            if (userData is NetPeer netPeer && netPeer.Tag is Client client)
            {
                agreeOnPendingPeer.Remove(client.ID);
#if DEBUG
                Log.Information($"Client[{client.ID}]已收到Client[{pendingClient.ID}]加入通知");
#endif
            }
            if (agreeOnPendingPeer.Count == 0 && pendingClient != null)
            {
                AddClient(pendingClient);
                QueuePackage(new ClientPackage(Clients.Values) { To = pendingClient });
#if DEBUG
                Log.Information($"Client[{pendingClient.ID}]已完成加入过程");
#endif
                pendingPeer = null;
            }
        }

        public void Stop(string error = null)
        {
            isStopping = true;
            Error = error;
        }
        public void StopImmediate()
        {
            try
            {
                if (pendingPeer != null) pendingPeer = null;
                agreeOnPendingPeer.Clear();
                PendingPackages.Clear();
                if (broadcastNetManager.IsRunning) broadcastNetManager.Stop();
                // 先发送提示，然后再关闭服务器
                if (CommonLib.WorkType == WorkType.Server)
                {
                    RemoveAllClients("服务器主动关闭");
                }
                if (netManager.IsRunning)
                {
                    netManager.Stop(true);
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
            finally
            {
                Window.Closed -= StopImmediate;
                Window.Frame -= Update;
                listener.ClearConnectionRequestEvent();
                listener.ClearNetworkReceiveUnconnectedEvent();
                listener.ClearNetworkReceiveEvent();
                listener.ClearPeerDisconnectedEvent();
                listener.ClearDeliveryEvent();
                listener.ClearPeerConnectedEvent();
                OnRecieve = null;
                OnClientStateChanged = null;
                CurrentStage = Stage.NotConnected;
                CommonLib.WorkType = WorkType.Local;
                if (Error != null)
                {
                    DialogsManager.Confirm(Error, btn =>
                    {
                        ScreensManager.SwitchScreen("MainMenu");
                    });
                }
            }
        }
        /// <summary>
        /// 开启包处理
        /// </summary>
        public void TurnOnPackageHanlde(ProjectNet projectNet)
        {
            CommonLib.Net.OnRecieve += (node, list) =>
            {
                foreach (var c in list)
                {
                    try
                    {
                        c.Handle(projectNet, node, IsServer);
                    }
                    catch (Exception e)
                    {
                        Log.Error(string.Format("[{0}]{1}", c.GetType().Name, e.Message));
                    }
                }
            };
        }

        public void SendWriterFromPackage(IPackage package, IPEndPoint endPoint, bool isSend = true)
        {
            SendWriterFromPackages(new IPackage[] { package }, null, null, endPoint, isSend);
        }

        public void SendWriterFromPackage(IPackage package, NetPeer netPeer, bool useDeliveryEvent = false)
        {
            SendWriterFromPackages(new IPackage[] { package }, netPeer, null, null, useDeliveryEvent);
        }
        /// <summary>
        /// 发送一个数据包到还未连接的远程
        /// </summary>
        /// <param name="package">数据包</param>
        /// <param name="request">远程连接请求</param>
        /// <param name="reject">发送后是否拒绝连接 true拒绝 false不拒绝</param>
        public void SendWriterFromPackage(IPackage package, ConnectionRequest request, bool reject)
        {
            if (reject) request.Reject();
            SendWriterFromPackages(new IPackage[] { package }, null, request, null);
        }
        /// <summary>
        /// 发送多个数据包
        /// </summary>
        /// <param name="packages"></param>
        /// <param name="netPeer"></param>
        /// <param name="request"></param>
        /// <param name="iPEndPoint"></param>
        /// <param name="useDeliveryEvent">true 使用delivery事件回调 true 发送消息 false 发送连接消息</param>
        public void SendWriterFromPackages(IEnumerable<IPackage> packages, NetPeer netPeer = null, ConnectionRequest request = null, IPEndPoint iPEndPoint = null, bool useDeliveryEvent = false)
        {
            PackageStreamWriter writer = new PackageStreamWriter();
            writer.IsServer = IsServer;
            writer.Project = ProjectNet.project;
            foreach (var package in packages)
            {
                writer.Write(verifyByte);
                writer.Write(package.ID);
                package.WriteData(writer);
            }
            var w = CommonLib.GetWriter(writer, out int size);
            if (netPeer != null)
            {
                if (!useDeliveryEvent) netPeer.Send(w, DeliveryMethod.ReliableOrdered);
                else netPeer.SendWithDeliveryEvent(w, 0, DeliveryMethod.ReliableOrdered, netPeer);
            }
            else if (request != null)
            {
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
            }
            else if (iPEndPoint != null)
            {
                if (!useDeliveryEvent) netManager.Connect(iPEndPoint, w);
                else netManager.SendUnconnectedMessage(w, iPEndPoint);
            }
        }

        public static int SendWriterFromPackage(NetManager netManager, IEnumerable<IPackage> packages, IPEndPoint endPoint)
        {
            PackageStreamWriter writer = new PackageStreamWriter();
            writer.IsServer = false;
            writer.Project = ProjectNet.project;
            foreach (var packet in packages)
            {
                writer.Write(verifyByte);
                writer.Write(packet.ID);
                packet.WriteData(writer);
            }
            var w = CommonLib.GetWriter(writer, out int size);
            if (endPoint != null) netManager.SendUnconnectedMessage(w, endPoint);
            else netManager.SendBroadcast(w, SettingsManager.BroadcastPort);
            return size;
        }

        public void Update()
        {
            //先处理UI操作，Inventory序号增加后再处理客户端过来的包
            //发送物品同步数据
            SubsystemInventories.flushSyncItems();

            foreach (var pair in ClientsToRemove)
            {
                RemoveClientImmediate(pair.Key, pair.Value);
            }
            ClientsToRemove.Clear();
            //批处理发送包队列，0.05s发送一次
            if (PendingPackages.Count > 0 && Time.PeriodicEvent(0.05, 0.0))
            {
                lock (PendingPackages)
                {
                    if (CommonLib.WorkType == WorkType.Client)
                    {
                        if (Clients.Count > 0)
                        {
                            var c = Clients[0];
                            PackageStreamWriter writer = new PackageStreamWriter();
                            writer.IsServer = IsServer;
                            writer.Project = ProjectNet.project;
                            bool hasWrite = false; int count = 0;
                            foreach (var packet in PendingPackages)
                            {
                                if (packet.To != null && packet.To != c) continue;
                                if (packet.Except != null && packet.Except == c) continue;
                                writer.Write(verifyByte);
                                writer.Write(packet.ID);
                                packet.WriteData(writer);
                                hasWrite = true;
                                count++;
                            }
                            if (hasWrite)
                            {
                                c.Peer.Send(CommonLib.GetWriter(writer, out int size), DeliveryMethod.ReliableOrdered);
                                sec_length += size;
                            }
                        }
                    }
                    else
                    {
                        foreach (var c in Clients.Values)
                        {
                            if (c.IsConnected)
                            {
                                PackageStreamWriter writer = new PackageStreamWriter();
                                writer.IsServer = IsServer;
                                writer.Project = ProjectNet.project;
                                bool hasWrite = false; int count = 0;
                                foreach (var packet in PendingPackages)
                                {
                                    if (packet.To != null && packet.To != c) continue;
                                    if (packet.Except != null && packet.Except == c) continue;
                                    if (c.State >= packet.MinNeedState || CommonLib.WorkType == WorkType.Client)
                                    {
                                        writer.Write(verifyByte);
                                        writer.Write(packet.ID);
                                        packet.WriteData(writer);
                                        hasWrite = true;
                                        count++;
                                    }
                                }
                                if (hasWrite)
                                {
                                    c.Peer.Send(CommonLib.GetWriter(writer, out int size), DeliveryMethod.ReliableOrdered);
                                    sec_length += size;
#if DEBUG
                                    //Log.Information($"本次发送包{count}个，{size}字节");
#endif
                                }
                            }
                        }
                    }



#if NETSTAT
                    if (Time.PeriodicEvent(1.0, 0.0))
                    {
                        sec_length_total += sec_length;
                        sec_total++;
                        float f = (sec_length / 1024f);
                        float f2 = (sec_length_total / 1024f);
                        sec_length = 0;
                        Log.Information($"1s内累计发送包长度：{f:0.000}kb /// {sec_total}s内累计发送包长度：{f2:0.000}kb");
                    }
#endif

                    PendingPackages.Clear();
                }
            }

            if (isStopping)
            {
                StopImmediate();
            }
            else
            {
                netManager.PollEvents();
                if (broadcastNetManager.IsRunning)
                    broadcastNetManager.PollEvents();
            }
        }
    }
}
