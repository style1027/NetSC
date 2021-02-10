using System;
using Engine;
using System.Collections.Generic;
using System.IO;
namespace Game.NetWork
{
    public class Package {
        public readonly CommonLib.PackageFlag Flag;
        public readonly byte[] Data;
        public readonly Client FromClient;
        public int FromClientID => FromClient != null ? FromClient.ID : -1;
        public string Guid => FromClient != null ? FromClient.GUID : SettingsManager.UserId;
        public Package(CommonLib.PackageFlag flag, byte[] data, Client fromClient)
        {
            Flag = flag;
            Data = data;
            FromClient = fromClient;
        }
        public static Package MakePackage(CommonLib.PackageFlag flag, byte[] data = null)
        {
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
