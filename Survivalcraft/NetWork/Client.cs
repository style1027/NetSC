using System;
using System.Collections.Generic;
using GameEntitySystem;
using LiteNetLib;

namespace Game.NetWork
{
    public class Client : IClient
    {
        private byte m_id;

        private Guid m_guid;

        private bool m_granted = false;

        private string m_dataId;

        private ProjectNet m_project;

        private HashSet<Guid> m_recievedPlayers = new HashSet<Guid>();

        private NetPeer m_peer;

        public string Nickname { get; set; }

        public byte ID => m_id;

        public Guid GUID => m_guid;

        public bool Granted => m_granted;

        public bool IsConnected => m_peer != null && m_peer.ConnectionState != ConnectionState.Disconnected;

        public NetPeer Peer => m_peer;

        public ProjectNet ProjectNet => m_project;

        public string dataId => m_dataId;

        public ClientState State { get; set; }

        public PlayerData PlayerData { get { return m_project.FindSubsystem<SubsystemPlayers>().MainPlayerData; } }

        public PlayerData CachePlayerData { get; set; }

        public Entity CachePlayerEntity { get; set; }


        public Client(byte id, Guid guid, ProjectNet projectNet, string dataId)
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
