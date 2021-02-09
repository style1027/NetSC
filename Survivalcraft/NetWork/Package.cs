using System;
using Engine;
using System.Collections.Generic;
using System.IO;
namespace Game.NetWork
{
    public class Package {
        public PackageHeader packageHeader=new PackageHeader();
        public PackageData packageData=new PackageData();
        public int FromClientID;
        public string Guid { get { return packageData.GUID; }set { packageData.GUID = value; } }
        public byte[] Data { get { return packageData.data; } set { packageData.data = value; } }
        public Package() {
            packageHeader.Flag = default;
        }
        public Package(CommonLib.PackageFlag flag) {
            packageHeader.Flag = flag;
        }
        public bool MatchFlag(CommonLib.PackageFlag flag) {
            if (flag == packageHeader.Flag) return true;
            return false;
        }
    }
    public class PackageHeader {//数据包头部
        public CommonLib.PackageFlag Flag;//标识
    }
    public class PackageData//数据包内容
    {
        public byte[] data;
        //玩家ID
        public string GUID;
    }

}
