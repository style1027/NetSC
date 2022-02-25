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
        public Client To { get; set; }
        public Client Except { get; set; }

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
            SubsystemSky sky = reader.Project.FindSubsystem<SubsystemSky>();
            LightningStrikePosition = reader.ReadVector3();
            sky.NetMakeLightingStrike(LightningStrikePosition);
            if (reader.IsServer)
            {
                reader.SocketNode.QueuePackage(new SubsystemSkyPackage(LightningStrikePosition) { Except = reader.FromClient });
            }
        }
    }
}
