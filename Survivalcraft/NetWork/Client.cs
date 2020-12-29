using System.Collections.Generic;
using System.Net.Sockets;

namespace Game.NetWork
{
    public struct Client
    {
        public TcpClient client;
        public byte[] buffer;// 接收缓冲区
        public List<byte> pendingData;// 还未处理的数据
    }
}
