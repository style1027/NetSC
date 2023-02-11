using System;
using LiteNetLib.Utils;

namespace Game.NetWork
{
    public class Package
    {
        public readonly PackageFlag Flag;
        public readonly IClient FromClient;
        public byte FromClientID => FromClient != null ? FromClient.ID : (byte)0;
        public Guid Guid => FromClient != null ? FromClient.GUID : CommonLib.UserId;
        public bool IsReadOnly => Reader != null;

        public NetDataReader Reader { get; private set; }
        public NetDataWriter Writer { get; private set; }

		public int PackageSize => Writer == null ? (Reader == null ? 0 : Reader.RawDataSize) : Writer.Data.Length;

        //解包的构造
        public Package(IClient sender, NetDataReader reader)
        {
            Flag = (PackageFlag)reader.GetByte();
            FromClient = sender;
            Reader = reader;
        }

        //创建包的构造
        public Package(IClient sender, PackageFlag flag)
        {
            Flag = flag;
            FromClient = sender;
            Writer = new NetDataWriter();
            Writer.Put((byte)flag);
        }

        public Package GetReadOnly()
        {
            return new Package(FromClient, new NetDataReader(Writer));
        }
    }
}
