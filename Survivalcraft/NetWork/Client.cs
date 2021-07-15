using System;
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

        public readonly byte ID;
        public readonly Guid GUID;
        public bool Granted = false;
        public bool IsConnected => peer != null && peer.ConnectionState != ConnectionState.Disconnected;

        public double lastRecived = 0;
        public State state = State.Joining;
        public bool knowsClients = false;

        public NetPeer peer;

        private HashSet<Guid> m_recievedPlayers = new HashSet<Guid>();

        public Client(byte id, Guid guid)
        {
            ID = id;
            GUID = guid;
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
