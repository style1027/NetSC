using System;
using System.Collections.Generic;
using System.Linq;
using LiteNetLib;

namespace Game.NetWork
{
    public class Client : IClient
    {
        private byte m_id;

        private Guid m_guid;

        private bool m_granted = false;

        private ProjectNet m_project;

        private HashSet<Guid> m_recievedPlayers = new HashSet<Guid>();

        private NetPeer m_peer;

        public byte ID => m_id;

        public Guid GUID => m_guid;

        public bool Granted => m_granted;

        public bool IsConnected => m_peer != null && m_peer.ConnectionState != ConnectionState.Disconnected;

        public NetPeer Peer => m_peer;

        public ProjectNet ProjectNet => m_project;

        public ClientState State { get; set; }

        public bool ClientIsKnown { get; set; }

        public PlayerData PlayerData{ get { return m_project.FindSubsystem<SubsystemPlayers>().PlayersData.Find(w => w.PlayerGUID == GUID); } }

        public Client(byte id, Guid guid, ProjectNet projectNet)
        {
            m_id = id;
            m_guid = guid;
            m_project = projectNet;
        }
       
        public void OnGranteStateChange(bool state)
        {
            m_granted = state;
        }

        public void SetPeer(NetPeer peer)
        {
            m_peer = peer;
        }

        public override bool Equals(object obj) => obj is Client c && c.ID == ID;

		public override int GetHashCode() => GUID.GetHashCode();

		public static bool operator ==(Client a, Client b)
        {
            return a is null && b is null || !(a is null) && !(b is null) && a.ID == b.ID;
        }

		public static bool operator !=(Client a, Client b) => !(a == b);

		public override string ToString() => $"Client : {{ID : {ID}, GUID : {GUID}}}";

        public void UpdateKnowsPlayer(Guid guid)
        {
            m_recievedPlayers.Add(guid);
        }

        public bool KnowsPlayer(Guid guid)
        {
            return m_recievedPlayers.Contains(guid);
        }
	}
}
