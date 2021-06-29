using System.Collections.Generic;
using System.Net.Sockets;

using LiteNetLib;

namespace Game.NetWork
{
    public class Client
    {
        public enum State : byte
        {
            NotConnected,
            Joining,
            Connected,
            Playing
        }

        public byte ID;

        public string GUID;

        public double lastRecived = 0;
        public State state = State.Joining;
        public bool knowsClients = false;

        public NetPeer peer;

        private HashSet<string> m_recievedPlayers = new HashSet<string>();

        public Client(byte id, string guid)
        {
            ID = id;
            GUID = guid;
        }

		public override bool Equals(object obj) => obj is Client c && c.GUID == GUID;

		public override int GetHashCode() => GUID.GetHashCode();

		public static bool operator ==(Client a, Client b)
        {
            return a is object && b is object && a.GUID == b.GUID || a is null && b is null;
        }

		public static bool operator !=(Client a, Client b) => !(a == b);

		public override string ToString() => $"Client : {{ID : {ID}, GUID : {GUID}}}";

        public void UpdateKnowsPlayer(string guid)
        {
            m_recievedPlayers.Add(guid);
        }

        public bool KnowsPlayer(string guid)
        {
            return m_recievedPlayers.Contains(guid);
        }
	}
}
