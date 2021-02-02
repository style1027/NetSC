using System.Collections.Generic;
using System.Net.Sockets;

using LiteNetLib;

namespace Game.NetWork
{
    public class Client
    {
        public readonly Queue<Package> _packages = new Queue<Package>();// 数据包

        public NetPeer peer;
        public int packagesize;
        public string GUID;
        public bool isReady = false;
        public int ID => peer.Id;
    }
}
