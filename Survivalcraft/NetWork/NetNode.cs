using LiteNetLib;
using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Threading;
using LiteNetLib.Utils;
using System.Text;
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

        public IClient Self { get; private set; }

        public IClient Server { get; private set; }

        public string Error { get; private set; }

        public Stage CurrentStage { get; private set; } = Stage.NotConnected;

        public bool IsConnected => CurrentStage == Stage.Connected;

        public bool IsServer => CurrentStage == Stage.Connected && Self == Server;

        public int ClientCount
        {
            get
            {
                int count = 0;
                foreach (var c in clients) { if (c.Value != Self) count++; }
                return count;
            }
        }

        private readonly Dictionary<int, IClient> clients = new Dictionary<int, IClient>();

        private NetPeer pendingPeer = null;
        // 只有这些客户端同意以后新客户端才能加入
        private HashSet<byte> agreeOnPendingPeer = new HashSet<byte>();

        private IClient pendingClient => (IClient)pendingPeer?.Tag;

        public IEnumerable<IClient> Peers => clients.Values.Where(c => c != Self);

        private List<IPackage> PendingPackages = new List<IPackage>();

        public event Action Stopped;

        // 当一个客户端收到一个消息
        public event Action<Package> OnRecieve;
        public event Action<IClient> OnClientStateChanged;
        public event Action<IPEndPoint, Package> OnUnconnectedRecieve;
        public event Action<IPEndPoint, Package> OnBroadcastRecieve;
        public static string CommunityNickName = "";
        private readonly NetManager broadcastNetManager;
        private Dictionary<IClient, string> clientsToRemove = new Dictionary<IClient, string>();
        private bool isStopping;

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
            package.ID = PackageManager.FindPackageId(package);
            lock (PendingPackages)
            {
                PendingPackages.Add(package);
            }
        }

        public Package MakePackage(PackageFlag flag, Action<NetDataWriter> f = null)
        {
            var p = new Package(Self, flag);
            f?.Invoke(p.Writer);
            return p;
        }

        public void SendPackage(PackageFlag flag, Action<NetDataWriter> f, IClient to = null, DeliveryMethod m = DeliveryMethod.ReliableOrdered)
        {
            Send(MakePackage(flag, f), to, m);
        }

        private byte FindUnusedIndex()
        {
            for (byte i = 0; i < 255; i++)
            {
                if (!clients.ContainsKey(i)) return i;
            }
            throw new Exception("服务器连接人数已满");
        }


        // 创建客户
        private Client CreateClient(NetPeer peer, Guid guid,string dataId)
        {
            if (!IsServer) throw new InvalidOperationException("creating client as non-server");
            var peers = new List<IClient>(Peers);
            foreach (var p in peers)
            {
                if (p.GUID == guid) RemoveClient(p);
            }
            var c = new Client(FindUnusedIndex(), guid, ProjectNet.project,dataId);
            peer.Tag = c;
            c.SetPeer(peer);
            return c;
        }

        private void AddClient(IClient c)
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

        public void RemoveClient(IClient c, string reason = null)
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
        public void RemoveClientImmediate(IClient c, string reason = null)
        {
            if (c == Self)
            {
                // 如果是自己，停止服务器
                Stop();
                return;
            }

            if (c.Peer != null && c.Peer.ConnectionState != ConnectionState.Disconnected)

            if (c.Peer != null && c.Peer.ConnectionState != ConnectionState.Disconnected)
            {
                if (string.IsNullOrEmpty(reason))
                    c.Peer.Disconnect();
                else
                    c.Peer.Disconnect(NetDataWriter.FromString(reason));
            }
            if (c == Server)
            {
                Stop();
                CurrentStage = Stage.NotConnected;
                return;
            }
            if (clients.ContainsKey(c.ID))
            {
                if (IsServer)
                {
                    SendToAll(MakePackage(PackageFlag.RemoveClient, f => f.Put(c.ID)), true, DeliveryMethod.ReliableOrdered);
                }
                c.State = ClientState.NotConnected;
                OnClientStateChanged?.Invoke(c);
                clients.Remove(c.ID);
            }
        }
        /// <summary>
        /// 服务器关闭，不执行OnClientStateChanged，防止多次Dispose
        /// </summary>
        /// <param name="reason"></param>
        public void RemoveAllClients(string reason = null)
        {
            var cs = new List<IClient>(clients.Values);
            foreach (var c in cs)
            {
                if (c == Self) continue;
                if (c.Peer != null && c.Peer.ConnectionState != ConnectionState.Disconnected)
                {
                    if (reason != null) c.Peer.Disconnect(NetDataWriter.FromString(reason));
                    else c.Peer.Disconnect();
                }
                clients.Remove(c.ID);
                c.State = ClientState.NotConnected;                
            }
        }

        public IClient GetClientByID(byte id)
        {
            if (clients.ContainsKey(id))
                return clients[id];
            return null;
        }

		public IClient GetClientByGUID(Guid? guid)
        {
            return clients.Values.FirstOrDefault(c => c.GUID == guid);
        }
        /// <summary>
        /// 发送客户端列表
        /// </summary>
        /// <param name="p">发送对象</param>
        private void SendClientList(NetPeer p)
        {
            var writer = new NetDataWriter();
            writer.Put((byte)PackageFlag.ClientList);
            writer.Put((byte)clients.Count);
            foreach (var c in clients.Values)
            {
                writer.Put(c.ID);
                writer.Put(c.dataId);
                writer.PutGuid(c.GUID);
                writer.Put((byte)c.State);
            }
            p.Send(writer, DeliveryMethod.ReliableOrdered);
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
                        var dataId = reader.GetString();
                        var guid = reader.GetGuid();
                        var state = reader.GetByte();
                        var client = new Client(id, guid, ProjectNet.project, dataId) { State = (ClientState)state };
                        AddClient(client);
                    }
                    Server = clients[0];
                    Server.SetPeer(peer);
                    peer.Tag = Server;
                    foreach (var c in clients.Values)
                    {
                        if (c.GUID == CommonLib.UserId)
                            Self = c;
                    }
                    if (Self == null) throw new Exception("cannot find self in client infos");
                    CurrentStage = Stage.Connected;
                }
                else if (flag == PackageFlag.GetNickName)
                {
                    CommunityNickName = reader.GetString();
                }
                else
                {
                    Log.Information($"未处理的消息类型: {flag}");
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
                agreeOnPendingPeer.Remove(c.ID);                
            }
            if (agreeOnPendingPeer.Count == 0 && pendingClient != null)
            {
                AddClient(pendingClient);
                SendClientList(pendingPeer);
                pendingPeer = null;
            }
        }

        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"{peer.EndPoint}连接关闭: " + disconnectInfo.Reason);
            if (disconnectInfo.AdditionalData != null && disconnectInfo.AdditionalData.TryGetString(out string str))
            {
                Log.Information("----Additional message----");
                Error = str;
                Log.Information(Error);
                Log.Information("----End of message----");
            }
            IClient client = peer.Tag as Client;
            client.State = ClientState.NotConnected;
            RemoveClient(client);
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
        /// <summary>
        /// 第一层包处理事件
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="reader"></param>
        /// <param name="deliveryMethod"></param>
        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            if (CurrentStage == Stage.NotConnected) return;
            var fromClient = peer.Tag as IClient;
            Package p = null;
            try
            {
                p = new Package(fromClient, reader);
                if (!IsServer && peer.Id != Server.Peer.Id) return;

#if LOG_MSG
                Log.Debug($"recived package from {peer.EndPoint}: {p.Flag}");
#endif
                if (IsServer)
                {
                    switch (p.Flag)
                    {
                        case PackageFlag.ClientState:
                            var state = (ClientState)p.Reader.GetByte();
                            if (fromClient != null && fromClient.State != state)
                            {
                                fromClient.State = state;
                                OnClientStateChanged?.Invoke(fromClient);
                            }
                            break;
                        default:
                            OnRecieve?.Invoke(p);
                            break;
                    }
                }
                else
                {
                    switch (p.Flag)
                    {
                        case PackageFlag.ClientState:
                            byte id = p.Reader.GetByte();
                            var state = (ClientState)p.Reader.GetByte();
                            fromClient = GetClientByID(id);
                            if (fromClient != null && fromClient.State != state)
                            {
                                fromClient.State = state;
                                OnClientStateChanged?.Invoke(fromClient);
                            }
                            break;
                        case PackageFlag.AddClient:
                            id = p.Reader.GetByte();
                            var dataId = reader.GetString();
                            Guid clientGuid = p.Reader.GetGuid();
                            AddClient(new Client(id, clientGuid, ProjectNet.project, dataId));
                            break;
                        case PackageFlag.RemoveClient:
                            id = p.Reader.GetByte();
                            var c = GetClientByID(id);
                            if (c != null) RemoveClient(c);
                            break;
                        default:
                            OnRecieve?.Invoke(p);
                            break;
                    }
                }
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
            Log.Information("接收到连接请求 " + request.RemoteEndPoint);

#if NOGUI

            if(Game.Server.BanManager.IsBanIp(request.RemoteEndPoint.Address.ToString()) == true)
            {
                request.Reject();
                var w = new NetDataWriter();
                w.Put((byte)PackageFlag.ConnectionReject);
                w.Put($"不好意思，你已经被封号了");
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                Log.Information($"ip {request.RemoteEndPoint.Address.ToString()} 在封禁列表里面，拒绝其连接请求");
                return;
            }

#endif

            if (ProjectNet.project == null)
            {
                request.Reject();
                var w = new NetDataWriter();
                w.Put((byte)PackageFlag.ConnectionReject);
                w.Put("请等待服务器启动完成后加入");
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                return;
            }
            if (pendingClient != null)
            {
                request.Reject();
                var w = new NetDataWriter();
                w.Put((byte)PackageFlag.ConnectionReject);
                w.Put($"当前服务器连接请求太多，请稍候再试，等待客户端回应数{agreeOnPendingPeer.Count}");
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                Log.Information("当前服务器连接请求太多，请稍候再试" + request.RemoteEndPoint);

                Log.Information("pendingClient::" + pendingClient.ID);
                return;
            }

            try
            {
                var magic = request.Data.GetString();
                var userId = request.Data.GetGuid();
                var version = request.Data.GetString();
                var pwd = request.Data.GetString();
                var modCount = request.Data.GetInt();
                string token = userId.ToString().Replace("-", "");
                StringBuilder ConnectionError = new StringBuilder();
                string nickname = string.Empty;
                string dataId = string.Empty;
                if (ProjectNet.project.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin)
                {
                    WebManager.Get(SPMBoxExternalContentProvider.m_redirectUri + "/com/checkuser?token=" + token, null, null, new CancellableProgress(), data =>
                    {
                        string ret = System.Text.Encoding.UTF8.GetString(data);
                        SimpleJson.JsonObject jsonObj = (SimpleJson.JsonObject)SimpleJson.SimpleJson.DeserializeObject(ret);
                        if (jsonObj["code"].ToString() != "200")
                        {
                            ConnectionError.AppendLine("用户校验失败，请重新登录社区");
                        }
                        else
                        {
                            SimpleJson.JsonObject dataInfo = (jsonObj["data"] as SimpleJson.JsonObject);
                            nickname = dataInfo["nickname"].ToString();
                            dataId = dataInfo["id"].ToString();
                            if (string.IsNullOrEmpty(nickname))
                            {
                                nickname = "Anonymous_" + token.Substring(0, 6);
                            }
                            Log.Information($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}[{request.RemoteEndPoint}]用户登录名称[{nickname}]，ID[{dataId}]");
#if NOGUI
                            if (Game.Server.Plugins.PasswordCore.IsUse && Game.Server.Plugins.PasswordCore.GetPassword(nickname) != pwd)
                            {
                                request.Reject();
                                var w = new NetDataWriter();
                                w.Put((byte)PackageFlag.ConnectionReject);
                                w.Put($"不好意思，你的密码错误");
                                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                                Log.Information($"玩家 {nickname} 的密码输入错误: {pwd}");
                                return;
                            }

                            if (Game.Server.BanManager.IsBan(nickname, request.RemoteEndPoint.Address.ToString()) == true)
                            {
                                request.Reject();
                                var w = new NetDataWriter();
                                w.Put((byte)PackageFlag.ConnectionReject);
                                w.Put($"不好意思，你已经被封号了");
                                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                                Log.Information($"玩家 {nickname} 在封禁列表里面，拒绝其连接请求");
                                return;
                            }

#endif




                        }
                        AcceptClient(magic, userId, version, pwd, modCount, nickname, ConnectionError, request, dataId);

                    }, e =>
                    {
                        DialogsManager.Alert(e.Message);
                    });
                }
                else AcceptClient(magic, userId, version, pwd, modCount, nickname, ConnectionError, request, dataId);
            }
            catch (Exception e)
            {
                request.Reject();
                var w = new NetDataWriter();
                w.Put((byte)PackageFlag.ConnectionReject);
                w.Put("ConnectionRequestEvent Error:" + e.Message);
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                Log.Information("ConnectionRequestEvent Error:" + e.StackTrace);
            }
        }

        private struct ResCheck
        {
            public bool systemMod;
            public string resMd5;
            public string modName;
            public string modVer;
        }

        public void AcceptClient(string magic, Guid userId, string version, string pwd, int modCount,string nickname, StringBuilder ConnectionError, ConnectionRequest request,string dataId)
        {
            var pwd2 = ProjectNet.subsystemGameInfo.WorldSettings.Password;
            string token = userId.ToString().Replace("-", "");
            var reader = request.Data;
            List<ResCheck> ClientModList = new List<ResCheck>();
            var mList = ModsManager.ModList;
            for (int i = 0; i < modCount; i++)
            {
                ResCheck check = default;
                check.systemMod = reader.GetBool();
                check.resMd5 = reader.GetString();
                check.modName = reader.GetString();
                check.modVer = reader.GetString();
                var find = mList.Find(x => x.modInfo.PackageName == check.modName && x.modInfo.Version == check.modVer);
                if (find == null)
                {
                    ConnectionError.AppendLine($"服务器没有安装客户端Mod[{check.modName}:{check.modVer}]");
                }
                else
                {
                    if (find.ResourcesMd5 != check.resMd5)
                    {
                        ConnectionError.AppendLine($"资源包{check.modName}校验不通过");
                        ConnectionError.AppendLine($"[服务端]{find.ResourcesMd5}");
                        ConnectionError.AppendLine($"[客户端]{check.resMd5}");
                    }
                }
                ClientModList.Add(check);
            }
            foreach (var item in mList)
            {
                ResCheck? find = ClientModList.Find(x => x.modName == item.modInfo.PackageName && x.modVer == item.modInfo.Version);
                if (!find.HasValue)
                {
                    ConnectionError.AppendLine($"客户端没有安装服务器Mod[{item.modInfo.PackageName}:{item.modInfo.Version}]");
                }
                else
                {

                }
            }
            if (magic == "Magic")
            {
                if (userId == CommonLib.UserId)
                {
                    ConnectionError.AppendLine("客户端和服务器token相同");
                }
                else if (modCount != mList.Count)
                {
                    ConnectionError.AppendLine("客户端Mod数量和服务器Mod数量不一致");
                    if (mList.Count > 0)
                    {
                        int i = 1;
                        foreach (var m in mList)
                        {
                            ConnectionError.AppendLine($"[服务器]{i++}.{m.modInfo.Name}:{m.modInfo.Version}");
                        }
                    }
                    else
                    {
                        ConnectionError.Append("[服务器]无");
                    }
                    if (ClientModList.Count > 0)
                    {
                        int i = 1;
                        foreach (var m in ClientModList)
                        {
                            ConnectionError.Append($"[客户端]{i++}.{m.modName}:{m.modVer}");
                        }
                    }
                    else ConnectionError.AppendLine("[客户端]无");
                }
                else if (Peers.Where(c => c != Self && c.GUID == userId).FirstOrDefault() != null)
                {
                    ConnectionError.AppendLine("你的ID与服务器中某个在线玩家的ID相同");
                }
                else if (version != ProjectNet.Server_Version)
                {
                    ConnectionError.AppendLine("客户端和服务器版本不一致");
                }
                else if (clients.Count >= ProjectNet.subsystemGameInfo.WorldSettings.MaxOnlinePlayerCount)
                {
                    ConnectionError.AppendLine("在线人数达到最大，拒绝加入");
                }
                else if (!string.IsNullOrEmpty(pwd2) && pwd != pwd2)
                {
                    ConnectionError.AppendLine("密码验证错误");
                }
                else
                {
                    pendingPeer = request.Accept();
                    Client From = CreateClient(pendingPeer, userId, dataId);
                    From.Nickname = nickname;
                    var w = new NetDataWriter();
                    w.Put((byte)PackageFlag.AddClient);
                    w.Put(pendingClient.ID);
                    w.Put(dataId);
                    w.PutGuid(pendingClient.GUID);
                    pendingClient.OnGranteStateChange(true);
                    foreach (var c in Peers)
                    {
                        if (c != Self)
                        {
                            agreeOnPendingPeer.Add(c.ID);
                            c.Peer.SendWithDeliveryEvent(w, 0, DeliveryMethod.ReliableOrdered, c);
                        }
                    }
                    NetDataWriter w2 = new NetDataWriter();
                    w2.Put((byte)PackageFlag.GetNickName);
                    w2.Put(nickname);
                    From.Peer.Send(w2, DeliveryMethod.ReliableOrdered);
                }
                if (ConnectionError.Length > 0)
                {
                    request.Reject();
                    var w = new NetDataWriter();
                    w.Put((byte)PackageFlag.ConnectionReject);
                    w.Put(ConnectionError.ToString());
                    netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                }
                else
                {
                    Log.Information("Received connection request from " + request.RemoteEndPoint + ", " + (pendingPeer != null ? "accepted" : "rejected -- " + ConnectionError.ToString()));
                    DeliveryEvent(null, null);
                }
            }
            else
            {
                request.Reject();
                var w = new NetDataWriter();
                w.Put((byte)PackageFlag.ConnectionReject);
                w.Put("非法请求");
                netManager.SendUnconnectedMessage(w, request.RemoteEndPoint);
                Log.Information("非Magic连接请求!" + request.RemoteEndPoint.ToString());
            }

        }

        public bool StartServer(int port, int? broadcastPort)
        {
            if (netManager.IsRunning)
                throw new InvalidOperationException("已经开启服务器");
            try
            {
                isStopping = false;
                Self = new Client(0, CommonLib.UserId, ProjectNet.project, string.Empty)
                {
                    State = ClientState.Connected
				};
				clients.Clear();
                clients.Add(0, Self);

                bool flag = netManager.Start(port);
                if (broadcastPort.HasValue)
                {
                    flag &= broadcastNetManager.Start(broadcastPort.Value);
                }
                if (flag)
                {
                    Log.Information($"开启服务器成功，端口 {netManager.LocalPort}");
                    Window.Frame += Update;
                    Window.Closed += StopImmediate;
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

        public void Send(Package p, IClient to = null, DeliveryMethod method = DeliveryMethod.ReliableOrdered, byte? channel = null)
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
                    if (to.Peer != null)
                    {
                        
                        if (channel.HasValue)
                        {
                            to.Peer.Send(p.Writer, channel.Value, DeliveryMethod.ReliableOrdered);
                        }
                        else
                        {
                            to.Peer.Send(p.Writer, method);
                        }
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

        public void SendToAllExcept(Package p, IClient except, bool sendToNotReady = false, DeliveryMethod method = DeliveryMethod.ReliableOrdered)
        {
            SendToAllExcept(p, except?.ID, sendToNotReady, method);
        }

        public void SendToAllExcept(Package p, byte? except, bool sendToNotReady = false, DeliveryMethod method = DeliveryMethod.ReliableOrdered)
        {
            foreach (Client c in Peers)
            {
                if (c.ID != except && (sendToNotReady || c.State == ClientState.Playing))
                    Send(p, c, method);
            }
        }

        public void SendToAll(Package p, bool sendToNotReady = false, DeliveryMethod method = DeliveryMethod.ReliableOrdered)
        {
            foreach (Client c in Peers)
            {
                if (sendToNotReady || c.State == ClientState.Playing) Send(p, c, method);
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
                var mList = ModsManager.ModList;
                connData.Put(mList.Count);
                for (int i = 0; i < mList.Count; i++)
                {
                    var item = mList[i];
                    connData.Put(item.IsSystemMod);
                    connData.Put(item.ResourcesMd5);
                    connData.Put(item.modInfo.PackageName);
                    connData.Put(item.modInfo.Version);
                }
                netManager.Connect(ep, connData);
                CurrentStage = Stage.WaitForClientList;
                listener.NetworkReceiveEvent += WaitForClientList;
                listener.NetworkReceiveUnconnectedEvent += HandleConnectionReject;
                listener.NetworkErrorEvent += (obj, arg) => {
                    Log.Information("连接错误" + arg);
                };
                var time = Stopwatch.StartNew();
                //Fix me::客户端中断连接口再次连接会卡住
                while (CurrentStage == Stage.WaitForClientList && time.ElapsedMilliseconds < CommonLib.DISCONNECT_TIMEOUT)
                {
                    if (netManager.IsRunning)
                    {
                        Update();
                        Thread.Sleep(50);
                    }
                    else break;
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
                    SendPackage(PackageFlag.ClientState, w => w.Put((byte) ClientState.Connected), Server);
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
                if (CommonLib.WorkType == WorkType.Server)
                {
                    RemoveAllClients("服务器主动关闭");
                }
                netManager.Stop(true);
                if (broadcastNetManager.IsRunning) broadcastNetManager.Stop();
                Stopped?.Invoke();
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
            finally
            {
                Stopped = null;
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
                OnUnconnectedRecieve = null;
                OnBroadcastRecieve = null;
                CurrentStage = Stage.NotConnected;
            }
        }

        public long sec_length;
        public long sec_length_total;
        public long sec_total;

        public void Update()
        {
            //先处理UI操作，Inventory序号增加后再处理客户端过来的包
            //发送物品同步数据
            SubsystemInventories.flushSyncItems();

            foreach (var pair in clientsToRemove)
            {
                RemoveClientImmediate(pair.Key, pair.Value);
            }
            clientsToRemove.Clear();
            //批处理发送包队列，0.05s发送一次
            if (PendingPackages.Count > 0 && Time.PeriodicEvent(0.05, 0.0))
            {
                lock (PendingPackages)
                {
                    foreach (var c in clients.Values)
                    {
                        if (c.IsConnected)
                        {
                            PackageStreamWriter writer = new PackageStreamWriter();
                            writer.IsServer = IsServer;
                            writer.Project = ProjectNet.project;
                            bool hasWrite = false;
                            foreach (var packet in PendingPackages)
                            {
                                if (packet.To != null && packet.To != c) continue;
                                if (packet.Except != null && packet.Except == c) continue;
                                if (c.State >= packet.MinNeedState || CommonLib.WorkType == WorkType.Client)
                                {
                                    writer.Write(packet.ID);
                                    packet.WriteData(writer);
                                    hasWrite = true;
                                }
                            }
                            if (hasWrite)
                            {
                                Package package = new Package(c, PackageFlag.Package);
                                byte[] data = writer.Data();
                                package.Writer.PutBytesWithLength(data, 0, data.Length);
                                Send(package, c);
                                sec_length += data.Length;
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
