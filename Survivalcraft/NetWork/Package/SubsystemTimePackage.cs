using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class SubsystemTimePackage : IPackage
    {

        public byte ID => (byte)PacketType.SubsystemTime;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public double m_time;

        public SubsystemTimePackage()
        {
        }

        public SubsystemTimePackage(double TotalElapsedGameTime)
        {
            m_time = TotalElapsedGameTime;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_time);
        }
        public void ReadData(PackageStreamReader reader)
        {
            var m_info = reader.Project.FindSubsystem<SubsystemGameInfo>();
            m_time = reader.ReadDouble();
            m_info.TotalElapsedGameTime = m_time;
        }
    }
}
