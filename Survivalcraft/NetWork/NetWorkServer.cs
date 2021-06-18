using System;
using System.Linq;
using Engine;
using System.Collections.Generic;
using System.Threading.Tasks;

using LiteNetLib;
using System.Net;

namespace Game.NetWork
{
    public class NetWorkServer
    {
        public EventBasedNetListener listener;
        public NetManager netManager;
        public bool isServer;
        public List<Client> clientToRemove = new List<Client>();
        public event Action<Client> ClientRemoved;

        private Dictionary<byte, Client> clients = new Dictionary<byte, Client>();
        private byte nextClientId = 1;

        public Client Self = new Client(0, SettingsManager.UserId);

        private NetPeer pendingPeer = null;
        private Client pendingClient => (Client)pendingPeer?.Tag;

        public ReadOnlyList<Client> Clients => new ReadOnlyList<Client>(new List<Client>(clients.Values));

        public NetWorkServer()
        {
            clients.Add(0, Self);
            Self.knowsClients = true;
            listener = new EventBasedNetListener();
            netManager = new NetManager(listener);
            netManager.MaxConnectAttempts = 6;
            netManager.DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT;
            netManager.EnableStatistics = true;
            netManager.UnconnectedMessagesEnabled = true;
            listener.ConnectionRequestEvent += ConnectionRequestEvent;
            listener.NetworkReceiveUnconnectedEvent += UnconnectedReceiveEvent;
            listener.NetworkReceiveEvent += NetworkReceiveEvent;
            listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
            listener.DeliveryEvent += DeliveryEvent;
        }

        public Package MakePackage(CommonLib.PackageFlag flag, byte[] data = null) => new Package(flag, data, Self);

        // 加入客户
        private Client CreateClient(NetPeer peer, string guid)
        {
            if (nextClientId == 0) nextClientId++;
            byte id = nextClientId++;
            var c = new Client(id, guid);
            peer.Tag = c;
            c.peer = peer;
            return c;
        }

        // 删除客户
        public void RemoveClient(Client c)
        {
            if (c == Self) return; // 不删除服务器
            if (clients.ContainsKey(c.ID))
            {
                c.peer.Disconnect();
                clients.Remove(c.ID);
                ClientRemoved?.Invoke(c);
            }
        }

        public bool IsConnected(Client c)
        {
            return clients.ContainsKey(c.ID);
        }

        public void StartServer()
        {
            try
            {
                SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
                if (!netManager.Start(SettingsManager.ServerPort))
                {
                    isServer = false;
                }
                else
                {
                    isServer = true;
                    Log.Information($"开启服务器成功，端口 {netManager.LocalPort}");
                    Window.Frame += Update;
                }
            }
            catch (Exception e)
            {
                isServer = false;
                Log.Error(e.Message);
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
                clients.Add(pendingClient.ID, pendingClient);
                SendClientList(pendingPeer);
                pendingPeer = null;
            }
        }

        public void Update()
        {
            netManager?.PollEvents();
        }

        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"{peer.EndPoint} disconnected, reason: " + disconnectInfo.Reason);
            RemoveClient(peer.Tag as Client);
            if (peer == pendingPeer)
            {
                pendingPeer = null;
            }
        }

        private void UnconnectedReceiveEvent(IPEndPoint remoteEndPoint, NetPacketReader reader, UnconnectedMessageType messageType)
        {
            try
            {
                Package p = Package.MakePackage(null, reader);
                if (messageType == UnconnectedMessageType.BasicMessage)
                {
                    if (p.Flag == CommonLib.PackageFlag.ServerInfo)
                    {
                        Package re = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.ServerInfo, CommonLib.SerializeServerInfo());
                        netManager.SendUnconnectedMessage(re.Serialize(), remoteEndPoint);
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

        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            try
            {
                if (peer.Tag != null)
                {
                    Package p = Package.MakePackage((Client)peer.Tag, reader);
                    Client c = (Client)peer.Tag;
                    c.lastRecived = Time.RealTime;
#if LOG_MSG
                Log.Debug($"recived package from {peer.EndPoint}: {p.Flag}");
#endif
                    lock (c._packages)
                    {
                        c._packages.Enqueue(p);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                RemoveClient((Client) peer.Tag);
            }
            finally
            {
                reader.Recycle();
            }
        }

        private void ConnectionRequestEvent(ConnectionRequest request)
        {
            if (pendingClient != null) return;

            if (request.Data.GetString() == "Magic")
            {
                string userId = request.Data.GetString();
                if (userId.Length == 8)
                {
                    pendingPeer = request.Accept();
                    CreateClient(pendingPeer, userId);

                    var w = new LiteNetLib.Utils.NetDataWriter();
                    w.Put(Self.ID);
                    w.Put((byte)CommonLib.PackageFlag.ClientJoin);
                    w.Put(pendingClient.ID);
                    w.Put(pendingClient.GUID);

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
            Log.Information("received connection request from " + request.RemoteEndPoint + ", " + (pendingPeer != null ? "accepted" : "rejected"));

            DeliveryEvent(null, null);
        }

        private void SendClientList(NetPeer p)
        {
            var writer = new LiteNetLib.Utils.NetDataWriter();
            writer.Put((byte)clients.Count);
            foreach (var c in clients.Values)
            {
                writer.Put(c.ID);
                writer.Put(c.GUID);
            }
            p.Send(writer, DeliveryMethod.ReliableUnordered);
        }

        // 停止停止服务端
        public void StopServer()
        {
            try
            {
                netManager.Stop(true);
                // 清空客户列表
                lock (clients)
                {
                    List<Client> toRemove = new List<Client>();
                    foreach (var c in clients.Values)
                    {
                        // 清空数据包
                        c._packages.Clear();
                        toRemove.Add(c);
                    }
                    for (int i = 0; i < toRemove.Count; i++)
                    {
                        RemoveClient(toRemove[i]);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
            finally
            {
                isServer = false;
                nextClientId = 1;
                pendingPeer = null;
                Window.Frame -= Update;
            }
        }

        public bool GetClientByGUID(string guid,out Client client)
        {
            foreach (var s in clients.Values)
            {
                if (s.GUID == guid)
                {
                    client = s;
                    return true;
                }
            }
            client = null;
            return false;
        }

        public bool GetClientByID(byte id, out Client client)
        {
            return clients.TryGetValue(id, out client);
        }

        public void SendPackage(Package p, Client client, DeliveryMethod? method = null)
        {
            try
            {
                DeliveryMethod m = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.Flag);
                client.peer.Send(p.Serialize(), m);
#if LOG_MSG
                Log.Debug($"sent to peer at {client.peer.EndPoint}: {p.Flag}");
#endif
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

        /// <summary>
        /// 向所有客户端发送数据包
        /// </summary>
        /// <param name="p">数据包</param>
        public void BroadcastPackage(Package p, bool sendToSelf = false, bool sendToNoReady = false, DeliveryMethod? method = null)
        {
            foreach (NetPeer peer in netManager.ConnectedPeerList)
            {
                Client client = peer.Tag as Client;
                if (!client.isReady && !sendToNoReady) continue;
                if (!sendToSelf && p.FromClientID == client.ID) continue;
                try
                {
                    DeliveryMethod m = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.Flag);
                    peer.Send(p.Serialize(), m);
#if LOG_MSG
                    Log.Debug($"sent to peer at {peer.EndPoint}: {p.Flag}");
#endif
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

        public bool NextPackage(out Package p, out Client connection)
        {
            foreach (var client in clients.Values)
            {
                lock (client._packages)
                {
                    if (client._packages.Count > 0)
                    {
                        p = client._packages.Dequeue();
                        connection = client;
                        return true;
                    }
                }
            }
            p = null;
            connection = null;
            return false;
        }
    }
}
