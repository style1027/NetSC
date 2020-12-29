using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Linq;

using LiteNetLib;
using LiteNetLib.Utils;

using Engine;

namespace Game
{
    public static class NetworkManager
    {
        private const string ClientIdLocation = "data:/ClientId.dat";
        public const int DEFAULT_PORT = 50550;

        private class PeerInfoPacket
        {
            public int PeerStage { get; set; }
            public Guid UserId { get; set; }
        }

        private readonly static NetPacketProcessor packetProcessor_ = new NetPacketProcessor();
        
        public enum PeerStage
        {
            Invalid,
            Connected,
            DownloadingWorld,
            NotReady,
            Ready
        }
        public class PeerData
        {
            public PeerStage PeerStage;
            public Guid UserId;

            public Dictionary<PeerStage, Queue<Action>> PendingPackets = new Dictionary<PeerStage, Queue<Action>> {
                { PeerStage.Invalid, new Queue<Action>() },
                { PeerStage.Connected, new Queue<Action>() },
                { PeerStage.DownloadingWorld, new Queue<Action>() },
                { PeerStage.NotReady, new Queue<Action>() },
                { PeerStage.Ready, new Queue<Action>() }
            };

            public PeerData(PeerStage peerStage, Guid userId)
            {
                PeerStage = peerStage;
                UserId = userId;
            }
        }

        public static PeerData GetData(this NetPeer peer)
        {
            return peer.Tag as PeerData;
        }

        public static string LocalAddress => NetUtils.GetLocalIp(LocalAddrType.IPv4);
        public static NetManager Manager { get; private set; }
        public static EventBasedNetListener Listener { get; private set; }

        public static event Action<NetPeer> PeerStateChanged;

        private static PeerStage clientStage_ = PeerStage.NotReady;
        private static PeerInfoPacket CreatePeerInfoPackt() => new PeerInfoPacket
        {
            PeerStage = (int)clientStage_,
            UserId = ClientId
        };

        public static PeerStage ClientStage
        {
            get => clientStage_;
            set
            {
                if (clientStage_ != value)
                {
                    Log.Information("Client stage changed to: " + value);
                    clientStage_ = value;
                    SendPacketToAll(CreatePeerInfoPackt(), DeliveryMethod.ReliableOrdered, PeerStage.Invalid);
                }
            }
        }

        public static IEnumerable<PeerData> ReadyPeers
        {
            get
            {
                foreach (NetPeer p in Manager.ConnectedPeerList)
                {
                    var data = p.Tag as PeerData;
                    if (data.PeerStage == PeerStage.Ready)
                    {
                        yield return data;
                    }
                }
            }
        }

        private static Guid clientId_ = Guid.Empty;
        public static Guid ClientId
        {
            get
            {
                if (clientId_ == Guid.Empty)
                {
                    if (Storage.FileExists(ClientIdLocation))
                    {
                        clientId_ = Guid.Parse(Storage.ReadAllText(ClientIdLocation));
                    }
                    else
                    {
                        clientId_ = Guid.NewGuid();
                        Storage.WriteAllText(ClientIdLocation, clientId_.ToString());
                    }
                }
                return clientId_;
            }
        }

        public static void Start()
        {
            Listener = new EventBasedNetListener();
            Manager = new NetManager(Listener);
            packetProcessor_.RegisterNestedType<LJPeers>();
            packetProcessor_.RegisterNestedType<Guid>((w, g) =>
            {
                w.Put(g.ToByteArray());
            }, (r) =>
            {
                var buf = new byte[16];
                r.GetBytes(buf, 16);
                return new Guid(buf);
            });

            Listener.NetworkReceiveEvent += OnReciveData;
            Listener.ConnectionRequestEvent += OnConnectionRequest;
            Listener.PeerDisconnectedEvent += OnPeerDisconnected;

            SubscribeReusablePacket<PeerInfoPacket>(OnPeerInfoPacket);

            if (!Manager.Start(DEFAULT_PORT))
            {
                Manager.Start(0);
            }

            Log.Information("starting server at " + LocalAddress + ":" + Manager.LocalPort);
            Window.Frame += Update;
        }

        private static void OnPeerDisconnected(NetPeer peer, DisconnectInfo disconnectInfo)
        {
            SetPeerState(peer, PeerStage.Invalid, (peer.Tag as PeerData).UserId);
        }

        public static void SendConnectionRequest(IPEndPoint endpoint)
        {
            var w = new NetDataWriter();
            packetProcessor_.Write(w, CreatePeerInfoPackt());
            var peer = Manager.Connect(endpoint, w);
            peer.Tag = new PeerData(PeerStage.Invalid, Guid.Empty);
        }

        private static void OnConnectionRequest(ConnectionRequest request)
        {
            Log.Information("Connection request from: " + request.RemoteEndPoint);
            NetPeer peer = null;
            try
            {
                peer = request.Accept();
                packetProcessor_.ReadPacket(request.Data, peer);
                SendPacket(peer, CreatePeerInfoPackt(), DeliveryMethod.ReliableOrdered, PeerStage.Invalid);
            }
            catch (ParseException)
            {
                peer?.Disconnect();
            }
        }

        private static void OnPeerInfoPacket(PeerInfoPacket packet, NetPeer peer)
        {
            PeerData data = peer.Tag as PeerData;
            if (data == null)
            {
                data = new PeerData((PeerStage)packet.PeerStage, packet.UserId);
                peer.Tag = data;
                PeerStateChanged?.Invoke(peer);
            }
            else
            {
                SetPeerState(peer, (PeerStage)packet.PeerStage, packet.UserId);
            }
        }

        private static void SetPeerState(NetPeer peer, PeerStage peerStage, Guid userId)
        {
            var data = peer.Tag as PeerData;
            if (data.PeerStage != peerStage)
            {
                data.PeerStage = peerStage;
                data.UserId = userId;
                PeerStateChanged?.Invoke(peer);

                var q = data.PendingPackets[peerStage];
                for (int i = 0; i < q.Count; i++)
                {
                    q.Dequeue().Invoke();
                }
            }
        }

        public static void Stop()
        {
            Manager.Stop();
            Window.Frame -= Update;
        }

        public static void Update()
        {
            Manager.PollEvents();
        }
        
        private static void OnReciveData(NetPeer peer, NetPacketReader reader, DeliveryMethod method)
        {
            try
            {
                packetProcessor_.ReadAllPackets(reader, peer);
                reader.Recycle();
            }
            catch (ParseException e)
            {
                Log.Error("error reading packet: " + e.Message);
            }
        }

        public static bool RegisterPacketData<T>() where T : struct, INetSerializable
        {
            return packetProcessor_.RegisterNestedType<T>();
        }

        public static bool RegisterPacketClass<T>() where T : class, INetSerializable, new()
        {
            return packetProcessor_.RegisterNestedType<T>(() => new T());
        }

        public static bool RegisterPacket<T>(Action<NetDataWriter, T> writer, Func<NetDataReader, T> reader)
        {
            return packetProcessor_.RegisterNestedType(writer, reader);
        }

        public static bool RegisterStructPacket<T>() where T : struct
        {
            return packetProcessor_.RegisterNestedType((w, p) => NetworkSerializer.Write(w, p), (r) => NetworkSerializer.Read<T>(r));
        }

        public static void SendPacket<T>(NetPeer peer, T packet, DeliveryMethod method, PeerStage stage) where T : class, new()
        {
            //Log.Information("Sending packet: " + typeof(T));
            var data = peer.Tag as PeerData;
            if (data.PeerStage >= stage)
            {
                peer.Send(packetProcessor_.Write(packet), method);
            }
            else if (method == DeliveryMethod.ReliableOrdered)
            {
                Log.Information("add pending: " + packet.GetType());
                data.PendingPackets[stage].Enqueue(() => peer.Send(packetProcessor_.Write(packet), method));
            }
        }

        public static void SendPacketToAll<T>(T packet, DeliveryMethod method, PeerStage stage) where T : class, new()
        {
            foreach (NetPeer p in Manager.ConnectedPeerList)
            {
                SendPacket(p, packet, method, stage);
            }
        }

        public static void SubscribePacket<T>(Action<T, NetPeer> action) where T : class, new()
        {
            packetProcessor_.Subscribe(action, () => new T());
        }

        public static void SubscribeReusablePacket<T>(Action<T, NetPeer> action) where T : class, new()
        {
            packetProcessor_.SubscribeReusable(action);
        }

        public static bool RemoveSubscribtion<T>()
        {
            if (packetProcessor_.RemoveSubscription<T>())
            {
                return true;
            }
            return false;
        }
    }
}
