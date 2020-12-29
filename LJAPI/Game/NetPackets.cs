using System;
using System.Collections.Generic;
using System.Net;

using LiteNetLib.Utils;

namespace Game
{
    public class WorldFilePacket
    {
        public LJPeers Peers { get; set; }
        public byte[] WorldFile { get; set; }
    }

    public struct LJPeers : INetSerializable
    {
        public IPEndPoint[] endpoints;

        public static implicit operator LJPeers(IPEndPoint[] endpoints)
        {
            return new LJPeers { endpoints = endpoints };
        }

        public void Deserialize(NetDataReader reader)
        {
            endpoints = new IPEndPoint[reader.GetInt()];
            for (int i = 0; i < endpoints.Length; i++)
            {
                endpoints[i] = reader.GetNetEndPoint();
            }
        }

        public void Serialize(NetDataWriter writer)
        {
            writer.Put(endpoints.Length);
            foreach (var ep in endpoints)
            {
                writer.Put(ep);
            }
        }
    }

    //public class PlayerJoinPacket
    //{
    //    public string DisplayName { get; set; }
    //    public string CharacterSkinName { get; set; }
    //}

    //public class PlayerJoinAckPacket
    //{
    //}
}
