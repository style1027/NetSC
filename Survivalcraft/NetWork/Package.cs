using System;
using Engine;
using System.Collections.Generic;
using System.IO;
namespace Game.NetWork
{
    public class Package
    {
        public readonly CommonLib.PackageFlag Flag;
        public readonly byte[] Data;
        public readonly Client FromClient;
        public byte FromClientID => FromClient != null ? FromClient.ID : (byte)0;
        public string Guid => FromClient != null ? FromClient.GUID : SettingsManager.UserId;

        public Package(CommonLib.PackageFlag flag, byte[] data, Client fromClient)
        {
            Flag = flag;
            Data = data;
            FromClient = fromClient;
        }

        public LiteNetLib.Utils.NetDataWriter Serialize()
        {
            var w = new LiteNetLib.Utils.NetDataWriter(false, (Data == null ? 0 : Data.Length) + 2);
            if (CommonLib.MType == 1) w.Put(FromClientID);
            w.Put((byte)Flag);
            if (Data != null) w.Put(Data);
            return w;
        }

        public static Package MakePackage(CommonLib.PackageFlag flag, byte[] data = null)
        {
            if (CommonLib.MType == 1)
            {
                return new Package(flag, data, CommonLib.NetWorkServer.Self);
            }
            else if (CommonLib.MType == 2)
            {
                return new Package(flag, data, CommonLib.NetWorkClient.Self);
            }
            return new Package(flag, data, null);
        }
        public static Package MakePackage(Client sender, LiteNetLib.Utils.NetDataReader reader)
        {
            var f = (CommonLib.PackageFlag)reader.GetByte();
            var data = reader.GetRemainingBytes();
            return new Package(f, data, sender);
        }
        public bool MatchFlag(CommonLib.PackageFlag flag) {
            if (flag == Flag) return true;
            return false;
        }
    }
}
