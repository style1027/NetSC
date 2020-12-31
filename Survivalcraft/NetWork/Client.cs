using System.Collections.Generic;
using System.Net.Sockets;

namespace Game.NetWork
{
    public class Client
    {
        public TcpClient client;
        public int packagesize;
        public int ID;
        public string GUID;
        public bool isReady = false;
        public byte[] buffer;// 接收缓冲区
        public List<byte> pendingData;// 还未处理的数据
        public Package LastPackage;//上一个数据包
        public List<Package> _packages;// 数据包
    }
}
