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

        public Client(byte id, string guid)
        {
            ID = id;
            GUID = guid;
        }

        public override bool Equals(object obj)
        {
            return obj is Client c && c.GUID == this.GUID;
        }

        public override int GetHashCode()
        {
            return GUID.GetHashCode();
        }

        public static bool operator ==(Client a, Client b)
        {
            return a is object && b is object && a.GUID == b.GUID || a is null && b is null;
        }

        public static bool operator !=(Client a, Client b)
        {
            return !(a == b);
        }

        public override string ToString()
        {
            return $"Client : {{ID : {ID}, GUID : {GUID}}}";
        }
    }
}

