using System;
using System.Collections.Generic;
using LiteNetLib.Utils;
using Game.NetWork;
using LiteNetLib;

namespace Game.NetWork
{
    public interface IPackage
    {
        byte ID { get; }
        Client To { get; set; }
        Client Except { get; set; }
        Client.State RequireState { get; }//需要的状态
        void WriteData(PackageStreamWriter writer);
        void ReadData(PackageStreamReader reader);
    }
}
