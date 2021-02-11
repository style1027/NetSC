using System.Collections.Generic;
using System.Net.Sockets;

using LiteNetLib;

namespace Game.NetWork
{
    public class Client
    {
        public readonly Queue<Package> _packages = new Queue<Package>();// 数据包

        public byte ID;
        public string GUID;
        public bool isReady = false;
        public bool knowsClients = false;

        public NetPeer peer;

        public Client(byte id, string guid)
        {
            ID = id;
            GUID = guid;
        }
    }
}
