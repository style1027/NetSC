using System;
using System.Net;
using System.Net.Sockets;
using Engine;
using System.Collections.Generic;
using System.Threading.Tasks;

using LiteNetLib;

namespace Game.NetWork
{
    public class NetWorkServer
    {
        public EventBasedNetListener listener;
        public NetManager netManager;
        public bool isServer;
        public List<Client> _clients = new List<Client>();//客户列表
        public List<Client> clientToRemove = new List<Client>();
        public static Action<string> ClientRemoved;
        public NetWorkServer() {
        }
        // 加入客户
        private void AddClient(Client c)
        {
            _clients.Add(c);
        }

        // 删除客户
        public void RemoveClient(Client c)
        {
            if (_clients.Contains(c))
            {
                _clients.Remove(c);
                c.peer.Disconnect();
                ClientRemoved?.Invoke(c.GUID);
            }
        }


        public void StartServer()
        {
            try
            {
                SettingsManager.MultithreadedTerrainUpdate = false;//强制单线程更新
                listener = new EventBasedNetListener();
                netManager = new NetManager(listener);
                netManager.MaxConnectAttempts = 6;
                netManager.DisconnectTimeout = CommonLib.DISCONNECT_TIMEOUT;
                netManager.EnableStatistics = true;
                listener.ConnectionRequestEvent += ConnectionRequestEvent;
                listener.NetworkReceiveEvent += NetworkReceiveEvent;
                listener.PeerDisconnectedEvent += PeerDisconnectedEvent;
                if (!netManager.Start(SettingsManager.ServerPort))
                {
                    isServer = false;
                }
                else
                {
                    isServer = true;
                    Log.Information("开启服务器成功");
                    Window.Frame += Update;
                }
            }
            catch (Exception e)
            {
                isServer = false;
                Log.Error(e.Message);
            }
        }

        public void Update()
        {
            netManager?.PollEvents();
        }

        private void PeerDisconnectedEvent(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            Log.Information($"{peer.EndPoint} disconnected");
            RemoveClient(peer.Tag as Client);
        }

        private void NetworkReceiveEvent(NetPeer peer, NetPacketReader reader, DeliveryMethod deliveryMethod)
        {
            try
            {
                Package p = CommonLib.DeserializePackege((Client)peer.Tag, reader);
                Client c = (Client)peer.Tag;
#if LOG_MSG
                Log.Debug($"recived package from {peer.EndPoint}: {p.packageHeader.Flag}");
#endif
                reader.Recycle();
                lock (c._packages)
                {
                    c._packages.Enqueue(p);
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
                RemoveClient((Client) peer.Tag);
            }
        }

        private void ConnectionRequestEvent(ConnectionRequest request)
        {
            NetPeer p = null;
            if (request.Data.GetString() == "Magic")
            {
                string userId = request.Data.GetString();
                if (userId.Length == 8)
                {
                    p = request.Accept();
                    Client client = new Client { peer = p, GUID = userId };
                    p.Tag = client;
                    AddClient(client);
                }
            }
            Log.Information("received connection request from " + request.RemoteEndPoint + ", " + (p != null ? "accepted" : "rejected"));
        }

        // 停止停止服务端
        public void StopServer()
        {
            try
            {
                isServer = false;
                netManager.Stop(true);
                // 清空客户列表
                lock (_clients)
                {
                    List<Client> toRemove = new List<Client>();
                    foreach (Client c in _clients)
                    {
                        // 清空数据包
                        c._packages.Clear();
                        toRemove.Add(c);
                    }
                    for (int i=0;i<toRemove.Count;i++) {
                        RemoveClient(toRemove[i]);
                    }
                    _clients.Clear();
                }
            }
            catch (Exception e)
            {
                Log.Information(e.Message);
            }
            finally
            {
                Window.Frame -= Update;
            }
        }

        public bool GetClientByGUID(string guid,out Client client) {
            foreach (Client s in _clients) {
                if (s.GUID == guid)
                {
                    client = s;
                    return true;
                }
            }
            client = new Client();
            return false;
        }
        public bool GetClientByID(int id, out Client client)
        {
            foreach (Client s in _clients)
            {
                if (s.ID == id)
                {
                    client = s;
                    return true;
                }
            }
            client = new Client();
            return false;
        }
        public void SendPackage(Package p, Client client, DeliveryMethod? method = null)
        {
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);

            try
            {
                DeliveryMethod m = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.packageHeader.Flag);
                client.peer.Send(bp, m);
#if LOG_MSG
                Log.Debug($"sent to peer at {client.peer.EndPoint}: {p.packageHeader.Flag}");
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
        /// 向客户端发送数据包
        /// </summary>
        /// <param name="p">数据包</param>
        public void SendPackage(Package p, bool sendToSelf = false, bool sendToNoReady = false, DeliveryMethod? method = null)
        {
            byte[] bp;
            //发送hello包
            bp = CommonLib.Serialize(p);
            foreach (NetPeer peer in netManager.ConnectedPeerList)
            {
                Client client = peer.Tag as Client;
                if (!client.isReady && !sendToNoReady) continue;
                if (!sendToSelf && p.FromClientID == client.ID) continue;
                try
                {
                    DeliveryMethod m = method.HasValue ? method.Value : CommonLib.GetDeliveryMethod(p.packageHeader.Flag);
                    peer.Send(bp, m);
                    Log.Debug($"sent to peer at {peer.EndPoint}: {p.packageHeader.Flag}");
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
            foreach (Client client in _clients) {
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
