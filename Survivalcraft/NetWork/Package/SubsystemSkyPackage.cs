using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemSkyPackage : IPackage
    {
        public byte ID => (byte)PacketType.SubsystemSky;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public Vector3 LightningStrikePosition;

        public SubsystemSkyPackage()
        {

        }
        public SubsystemSkyPackage(Vector3 position)
        {
            LightningStrikePosition = position;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(LightningStrikePosition);
        }
        public void ReadData(PackageStreamReader reader)
        {
            LightningStrikePosition = reader.ReadVector3();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            SubsystemSky sky = projectNet.FindSubsystem<SubsystemSky>();
            sky.NetMakeLightingStrike(LightningStrikePosition);
            if (isServer)
            {
                Except = From;
                netNode.QueuePackage(this);
            }
        }
    }
}
