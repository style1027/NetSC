using System.Collections.Generic;
using System.Net.Sockets;

using LiteNetLib;

namespace Game.NetWork
{
    public class Client
    {
        public NetPeer peer;
        public int packagesize;
        public int ID;
        public string GUID;
        public bool isReady = false;
        public Package LastPackage;//上一个数据包
        public List<Package> _packages;// 数据包
    }
}
