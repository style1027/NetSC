using LiteNetLib;
using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Threading;
using LiteNetLib.Utils;
using System.IO;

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

        public Client Self { get; private set; }
        public Client Server { get; private set; }

        public string Error { get; private set; }

        public Stage CurrentStage { get; private set; } = Stage.NotConnected;
        public bool IsConnected => CurrentStage == Stage.Connected;
        public bool IsServer => CurrentStage == Stage.Connected && Self == Server;

        private readonly Dictionary<int, Client> clients = new Dictionary<int, Client>();

        private byte nextClientId = 1;

        private NetPeer pendingPeer = null;
        private Client pendingClient => (Client)pendingPeer?.Tag;

        public IEnumerable<Client> Peers => clients.Values.Where(c => c != Self);
        private List<IPackage> PendingPackages = new List<IPackage>();

        // 当一个客户端收到一个消息
        public event Action<Package> OnRecieve;
        public event Action<Client> OnClientStateChanged;
        public event Action<IPEndPoint, Package> OnUnconnectedRecieve;
        public event Action<IPEndPoint, Package> OnBroadcastRecieve;

        private readonly NetManager broadcastNetManager;

        private Dictionary<Client, string> clientsToRemove = new Dictionary<Client, string>();
        private bool isStopping;

#if NET_STAT
        private const double showNetStatPeriod = 5.0;
        private const int topPackageFlagToShow = 5;

        private bool isNewNetStateCycle = false;
        private uint netStatCycles = 0;
        //private long lastBytesRecieved;
        //private long lastBytesSent;
        private Dictionary<PackageFlag, long> communicationByType = new Dictionary<PackageFlag, long>();
#endif

        public NetNode()
        {
            listener = new EventBasedNetListener();
            netManager = new NetManager(listener)
            {
                MaxConnectAttempts = 6,
                DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT,
				UnconnectedMessagesEnabled = true,
                UseSafeMtu = true,
                UpdateTime = 25
			};
            var broadcastListener = new EventBasedNetListener();
            broadcastListener.NetworkReceiveUnconnectedEvent += UnconnectedReceiveEvent;
            broadcastNetManager = new NetManager(broadcastListener);
            broadcastNetManager.UnconnectedMessagesEnabled = true;
            broadcastNetManager.BroadcastReceiveEnabled = true;
        }
        //添加到队列
        public void QueuePackage(IPackage package)
        {
            PendingPackages.Add(package);
        }
        public Package MakePackage(PackageFlag flag, Action<NetDataWriter> f = null)
        {
            var p = new Package(Self, flag);
            f?.Invoke(p.Writer);
            return p;
        }

        public void SendPackage(PackageFlag flag, Action<NetDataWriter> f, Client to = null, DeliveryMethod? m = null)
        {
            Send(MakePackage(flag, f), to, m);
        }

        // 创建客户
        private Client CreateClient(NetPeer peer, Guid guid)
        {
            if (!IsServer) throw new InvalidOperationException("creating client as non-server");
            var peers = new List<Client>(Peers);
            foreach (var p in peers)
            {
                if (p.GUID == guid) RemoveClient(p);
            }
            if (nextClientId == 255) nextClientId += 2;
            else if (nextClientId == 0) nextClientId++;
            byte id = nextClientId++;
            var c = new Client(id, guid);
            peer.Tag = c;
            c.peer = peer;
            return c;
        }

        private void AddClient(Client c)
        {
            var toRemove = new List<int>();
            foreach (var pair in clients)
            {
                if (pair.Value.GUID == c.GUID)
                {
                    toRemove.Add(pair.Key);
                }
            }
            foreach (int k in toRemove)
            {
                RemoveClient(clients[k], "玩家从其他地方登录");
            }
            clients[c.ID] = c;
        }

        public void RemoveClient(Client c, string reason = null)
        {
            if (clientsToRemove.ContainsKey(c))
            {
                if (string.IsNullOrEmpty(reason))
                    clientsToRemove[c] += '\n' + reason;
            }
            else
            {
                clientsToRemove[c] = reason ?? string.Empty;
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
            if (c.peer != null && c.peer.ConnectionState != ConnectionState.Disconnected)
            {
                if (string.IsNullOrEmpty(reason))
                    c.peer.Disconnect();
                else
                    c.peer.Disconnect(NetDataWriter.FromString(reason));
            }
            if (c == Server)
            {
                Stop();
                CurrentStage = Stage.NotConnected;
                return;
            }
            if (clients.ContainsKey(c.ID))
            {
                clients.Remove(c.ID);
                SendToAll(MakePackage(PackageFlag.RemoveClient, f => f.Put(c.ID)), true, DeliveryMethod.ReliableUnordered);
                if (c.state != Client.State.NotConnected)
                {
                    c.state = Client.State.NotConnected;
                    OnClientStateChanged?.Invoke(c);
                }
            }
        }

        public void RemoveAllClients()
        {
            var cs = new List<Client>(clients.Values);
            foreach (var c in cs)
            {
                if (c == Self) continue;
                if (c.peer != null && c.peer.ConnectionState != ConnectionState.Disconnected)
                    c.peer.Disconnect();
                clients.Remove(c.ID);
                c.state = Client.State.NotConnected;
                OnClientStateChanged?.Invoke(c);
            }
        }

        public Client GetClientByID(byte id)
        {
            if (clients.ContainsKey(id))
                return clients[id];
            return null;
        }

		public Client GetClientByGUID(Guid? guid)
        {
            return clients.Values.FirstOrDefault(c => c.GUID == guid);
        }

        private void SendClientList(NetPeer p)
        {
            var writer = new NetDataWriter();
            writer.Put((byte)PackageFlag.ClientList);
            writer.Put((byte)clients.Count);
            foreach (var c in clients.Values)
            {
                writer.Put(c.ID);
                writer.PutGuid(c.GUID);
            }
            p.Send(writer, DeliveryMethod.ReliableUnordered);
        }

        private void WaitForClientList(NetPeer peer, NetPacketReader reader, DeliveryMethod method)
        {
            try
            {
                var flag = (PackageFlag)reader.GetByte();
                if (flag == PackageFlag.ClientList)
                {
                    byte count = reader.GetByte();
                    for (int i = 0; i < count; i++)
                    {
                        var id = reader.GetByte();
                        AddClient(new Client(id, reader.GetGuid()));
                    }
                    Server = clients[0];
                    Server.peer = peer;
                    peer.Tag = Server;
                    foreach (var c in clients.Values)
                    {
                        if (c.GUID == CommonLib.UserId)
                            Self = c;
                    }
                    if (Self == null) throw new Exception("cannot find self in client infos");
                    CurrentStage = Stage.Connected;
                }
                else
                {
                    Log.Information("unexpected message: " + flag);
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                Error = e.ToString();
                Stop();
            }
        }

        private void DeliveryEvent(NetPeer peer, object userData)
        {
            var c = userData as Client;
            if (c != null)
            {
                c.knowsClients = true;
            }
            if (pendingClient != null && clients.Values.All(cc => cc.knowsClients))
            {
                AddClient(pendingClient);
                SendClientList(pendingPeer);
                pendingPeer = null;
            }
        }

        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"{peer.EndPoint} disconnected, reason: " + disconnectInfo.Reason);
            if (disconnectInfo.AdditionalData != null && disconnectInfo.AdditionalData.TryGetString(out string str))
            {
                Log.Information("----Additional message----");
                Error = str;
                Log.Information(Error);
                Log.Information("----End of message----");
            }
            RemoveClient(peer.Tag as Client);
            if (peer == pendingPeer)
            {
                pendingPeer = null;
            }
        }

        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            if (CurrentStage == Stage.NotConnected) return;
            var fromClient = peer.Tag as Client;
            Package p = null;
            try
            {
                p = new Package(fromClient, reader);
                if (!IsServer && peer.Id != Server.peer.Id) return;

#if NET_STAT
                if (!communicationByType.ContainsKey(p.Flag))
                {
                    communicationByType[p.Flag] = 0;
                }
                communicationByType[p.Flag] += p.Reader.UserDataSize;
#endif
#if LOG_MSG
                Log.Debug($"recived package from {peer.EndPoint}: {p.Flag}");
#endif
                if (IsServer)
                {
                    if (p.Flag == PackageFlag.ClientState)
                    {
                        var state = (Client.State)p.Reader.GetByte();
                        if (fromClient != null && fromClient.state != state)
                        {
                            fromClient.state = state;
                            OnClientStateChanged?.Invoke(fromClient);
                        }
                        return;
                    }


                }
                else
                {
                    if (p.Flag == PackageFlag.AddClient)
                    {
                        AddClient(new Client(p.Reader.GetByte(), p.Reader.GetGuid()));
                        return;
                    }
                    else if (p.Flag == PackageFlag.RemoveClient)
                    {
                        var c = GetClientByID(p.Reader.GetByte());
                        if (c != null) RemoveClient(c);
                        return;
                    }
                }
                OnRecieve?.Invoke(p);
            }
            catch (Exception e)
            {
                Log.Error(e);
                if (fromClient != null)
                {
                    if (p != null)
                    {
                        RemoveClient(fromClient, "error on recieving " + p.Flag + ":\n" + e.ToString());
                    }
                    else
                    {
                        RemoveClient(fromClient, e.ToString());
                    }
                }
            }
            finally
            {
                reader.Recycle();
            }
        }

        private void UnconnectedReceiveEvent(IPEndPoint remoteEndPoint, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            if (CurrentStage == Stage.NotConnected) return;
            try
            {
                var p = new Package(null, reader);
                if (messageType == UnconnectedMessageType.BasicMessage)
                {
                    OnUnconnectedRecieve?.Invoke(remoteEndPoint, p);
                }
                else
                {
                    OnBroadcastRecieve?.Invoke(remoteEndPoint, p);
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

        private void ConnectionRequestEvent(ConnectionRequest request)
        {
            if (pendingClient != null) return;

            string error = null;
            try
            {
                var magic = request.Data.GetString();
                var userId = request.Data.GetGuid();
                var version = request.Data.GetString();
                var pwd = request.Data.GetString();
                var pwd2 = ProjectNet.subsystemGameInfo.WorldSettings.Password;
                if (magic == "Magic")
                {
                    if (userId == CommonLib.UserId)
                    {
                        error = "客户端和服务器token相同";
                    }
                    else if (version != ProjectNet.Server_Version)
                    {
                        error = "客户端和服务器版本不一致";
                    }
                    else if (ProjectNet.subsystemPlayers.PlayersData.Count >= SubsystemPlayers.MaxPlayers)
                    {
                        error = "在线人数达到最大，拒绝加入";
                    }
                    else if (!string.IsNullOrEmpty(pwd2) && pwd != pwd2)
                    {
                        error = "密码验证错误";
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(pwd2) == false && pwd != pwd2)
                        {
                            error = "密码验证错误";
                        }
                        else {
                            pendingPeer = request.Accept();
                            CreateClient(pendingPeer, userId);
                            var w = new NetDataWriter();
                            w.Put((byte)PackageFlag.AddClient);
                            w.Put(pendingClient.ID);
                            w.PutGuid(pendingClient.GUID);
                            pendingClient.Granted = true;
                            foreach (var c in clients.Values)
                            {
                                if (c != Self)
                                {
                                    c.knowsClients = false;
                                    c.peer.SendWithDeliveryEvent(w, 0, DeliveryMethod.ReliableOrdered, c);
                                }
                            }

                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                error = error ?? "错误的连接请求";
                Log.Information("received connection request from " + request.RemoteEndPoint + ", " + (pendingPeer != null ? "accepted" : "rejected -- " + error));
                if (pendingPeer == null)
                {
                    request.Reject();
                    var w = new NetDataWriter();
                    w.Put((byte)PackageFlag.ConnectionReject);
                    w.Put(error);
                    netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                }

                DeliveryEvent(null, null);
            }
        }

        public bool StartServer(int port, int? broadcastPort)
        {
            if (netManager.IsRunning)
                throw new InvalidOperationException("已经开启服务器");

            try
            {
                isStopping = false;
				Self = new Client(0, CommonLib.UserId)
				{
					knowsClients = true,
					state = Client.State.Connected
				};
				clients.Clear();
                clients.Add(0, Self);

                //SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
                bool flag = netManager.Start(port);
                if (broadcastPort.HasValue)
                {
                    flag &= broadcastNetManager.Start(broadcastPort.Value);
                }
                if (flag)
                {
                    Log.Information($"开启服务器成功，端口 {netManager.LocalPort}");
                    Window.Frame += Update;
                    listener.ConnectionRequestEvent += ConnectionRequestEvent;
                    listener.NetworkReceiveUnconnectedEvent += UnconnectedReceiveEvent;
                    listener.NetworkReceiveEvent += NetworkReceiveEvent;
                    listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
                    listener.DeliveryEvent += DeliveryEvent;
                    CurrentStage = Stage.Connected;
                    Server = Self;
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

        public void Send(Package p, Client to = null, DeliveryMethod? method = null, byte? channel = null)
        {
            try
            {
                if (CurrentStage == Stage.Connected)
                {
                    if (to == null)
                    {
                        if (IsServer)
                        {
                            SendToAll(p);
                            return;
                        }
                        to = Server;
                    }
                    if (to.peer != null)
                    {
                        DeliveryMethod m = method ?? CommonLib.GetDeliveryMethod(p.Flag);
                        if (channel.HasValue)
                        {
                            to.peer.Send(p.Writer, channel.Value, DeliveryMethod.Sequenced);
                        }
                        else
                        {
                            to.peer.Send(p.Writer, m);
                        }
#if NET_STAT
                        if (!communicationByType.ContainsKey(p.Flag))
                        {
                            communicationByType[p.Flag] = 0;
                        }
                        communicationByType[p.Flag] += p.Writer.Length;
#endif
#if LOG_MSG
                        Log.Debug($"sent package to {_server.peer.EndPoint}: {p.Flag}");
#endif
                    }
                    else
                    {
                        Log.Error($"not connected to client: {to}");
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                if (to != null)
                {
                    if (p != null)
                    {
                        RemoveClient(to, "error on sending " + p.Flag + ":\n" + e.ToString());
                    }
                    else
                    {
                        RemoveClient(to, e.ToString());
                    }
                }
            }
        }

        public void SendToAllExcept(Package p, Client except, bool sendToNotReady = false, DeliveryMethod? method = null)
        {
            SendToAllExcept(p, except?.ID, sendToNotReady, method);
        }

        public void SendToAllExcept(Package p, byte? except, bool sendToNotReady = false, DeliveryMethod? method = null)
        {
            foreach (Client c in Peers)
            {
                if (c.ID != except && (sendToNotReady || c.state == Client.State.Playing))
                    Send(p, c, method);
            }
        }

        public void SendToAll(Package p, bool sendToNotReady = false, DeliveryMethod? method = null)
        {
            foreach (Client c in Peers)
            {
                if (sendToNotReady || c.state == Client.State.Playing) Send(p, c, method);
            }
        }

        private void HandleConnectionReject(IPEndPoint sender, NetDataReader reader, UnconnectedMessageType type)
        {
            try
            {
                if ((PackageFlag)reader.GetByte() == PackageFlag.ConnectionReject)
                {
                    Stop();
                    Error = "[连接拒绝] " + reader.GetString();
                }
            }
            catch
            {
            }
        }

        public bool ConnectServer(IPEndPoint ep,string passwd="", bool useFrameUpdate = true)
        {
            try
            {
                isStopping = false;
                clients.Clear();
                Log.Information($"connecting to server at {ep.Address}");
                netManager.Start();
                var connData = new NetDataWriter();
                connData.Put("Magic");
                connData.PutGuid(CommonLib.UserId);
                connData.Put(ProjectNet.Server_Version);
                connData.Put(passwd);
                netManager.Connect(ep, connData);
                CurrentStage = Stage.WaitForClientList;
                listener.NetworkReceiveEvent += WaitForClientList;
                listener.NetworkReceiveUnconnectedEvent += HandleConnectionReject;
                var time = Stopwatch.StartNew();
                while (CurrentStage == Stage.WaitForClientList && time.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
                {
                    Update();
                    Thread.Sleep(50);
                }
                time.Stop();
                listener.NetworkReceiveEvent -= WaitForClientList;
                listener.NetworkReceiveUnconnectedEvent -= HandleConnectionReject;

                if (time.ElapsedMilliseconds >= CommonLib.DISCONNECT_TIMEOUT) Error = "连接超时";
                if (CurrentStage != Stage.Connected) CurrentStage = Stage.NotConnected;

                if (CurrentStage == Stage.Connected && useFrameUpdate)
                {
                    Window.Closed += StopImmediate;
                    Window.Frame += Update;
                    listener.NetworkReceiveEvent += NetworkReceiveEvent;
                    listener.ConnectionRequestEvent += ConnectionRequestEvent;
                    listener.NetworkReceiveUnconnectedEvent += UnconnectedReceiveEvent;
                    listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
                    listener.DeliveryEvent += DeliveryEvent;

                    SendPackage(PackageFlag.ClientState, w => w.Put((byte) Client.State.Connected), Server);
                }
            }
            catch
            {
                CurrentStage = Stage.NotConnected;
            }
            return CurrentStage == Stage.Connected;
        }

        public void Stop()
        {
            isStopping = true;
        }

        public void StopImmediate()
        {
            try
            {
                netManager.Stop(true);
                if (broadcastNetManager.IsRunning) broadcastNetManager.Stop();
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
            finally
            {
                CurrentStage = Stage.NotConnected;
                Window.Closed -= StopImmediate;
                Window.Frame -= Update;
                listener.ClearConnectionRequestEvent();
                listener.ClearNetworkReceiveUnconnectedEvent();
                listener.ClearNetworkReceiveEvent();
                listener.ClearPeerDisconnectedEvent();
                listener.ClearDeliveryEvent();

                OnRecieve = null;
                OnClientStateChanged = null;
                OnUnconnectedRecieve = null;
                OnBroadcastRecieve = null;
            }
        }

#if NET_STAT
        public void CollectNetStat(uint cycles)
        {
            if (netStatCycles == 0)
            {
                isNewNetStateCycle = true;
            }
            netStatCycles = cycles;
        }
#endif

        public void Update()
        {

            foreach (var pair in clientsToRemove)
            {
                RemoveClientImmediate(pair.Key, pair.Value);
            }
            clientsToRemove.Clear();
            //批处理发送包队列，0.02s发送一次
            if (PendingPackages.Count > 0 && Time.PeriodicEvent(0.02, 0.0))
            {
                foreach (var c in clients.Values)
                {
                    if (c.IsConnected)
                    {
                        Package package = new Package(c, PackageFlag.Package);
                        PackageStreamWriter writer = new PackageStreamWriter();
                        foreach (var packet in PendingPackages)
                        {
                            writer.Write(packet.ID);
                            packet.WriteData(writer);
                        }
                        byte[] data = writer.Data();
                        package.Writer.Put(data.Length);
                        package.Writer.Put(data);
                        Send(package, c);
                    }
                }
                PendingPackages.Clear();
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
#if NET_STAT
#if DEBUG
                netStatCycles = 1;
#endif
                if (Time.PeriodicEvent(showNetStatPeriod, 0) && netStatCycles > 0)
                {
                    //Log.Information($"[Net Status] Upload: {(netManager.Statistics.BytesSent - lastBytesSent) / showNetStatPeriod}\t" +
                    //    $"Download: {(netManager.Statistics.BytesReceived - lastBytesRecieved) / showNetStatPeriod}\t" +
                    //    $"Packet Loss: {netManager.Statistics.PacketLossPercent}%");
                    //lastBytesSent = netManager.Statistics.BytesSent;
                    //lastBytesRecieved = netManager.Statistics.BytesReceived;

                    if (isNewNetStateCycle)
                    {
                        isNewNetStateCycle = false;
                        communicationByType.Clear();
                    }
                    else
                    {
                        var list = new List<(long, PackageFlag)>();
                        long send = 0, recieve = 0;
                        foreach (var pair in communicationByType)
                        {
                            list.Add((pair.Value, pair.Key));
                            if (IsServer == CommonLib.IsServerPackage(pair.Key))
                            {
                                send += pair.Value;
                            }
                            else
                            {
                                recieve += pair.Value;
                            }
                        }

                        Log.Information($"[Net Status] Upload: {send / showNetStatPeriod} Bps \tDownload: {recieve / showNetStatPeriod} Bps");

                        var count = Math.Min(topPackageFlagToShow, list.Count);
                        if (count > 0)
                        {
                            list.Sort((e1, e2) => (int)(e2.Item1 - e1.Item1));
                            Log.Information($"top {count} packages:");
                            for (int i = 0; i < count; i++)
                            {
                                Log.Information($"{list[i].Item2} with\t{list[i].Item1} bytes\t({list[i].Item1 / showNetStatPeriod} Bps)");
                            }
                        }
                        communicationByType.Clear();
                        netStatCycles--;

                        Log.Information($"Cycles left: {netStatCycles}");
                    }
                }
#endif
            }
        }
    }
}
