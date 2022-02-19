using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentVitalStatPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentVitalStat;
        
        public ComponentVitalStats m_vitalStats;

        public ComponentVitalStatPackage()
        {

        }
        public ComponentVitalStatPackage(ComponentVitalStats vitalStats)
        {
            m_vitalStats = vitalStats;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_vitalStats.Food);
            writer.Write(m_vitalStats.Stamina);
            writer.Write(m_vitalStats.Sleep);
            writer.Write(m_vitalStats.Wetness);
            writer.Write(m_vitalStats.Temperature);
        }
        public void ReadData(PackageStreamReader reader)
        {
            reader.Project.FindSubsystem<SubsystemPlayers>().FindPlayerByClient(reader.FromClient, out var m_player);
            m_vitalStats = m_player.ComponentVitalStats;
            m_vitalStats.Food = reader.ReadSingle();
            m_vitalStats.Stamina = reader.ReadSingle();
            m_vitalStats.Sleep = reader.ReadSingle();
            m_vitalStats.Wetness = reader.ReadSingle();
            m_vitalStats.Temperature = reader.ReadSingle();
        }
    }
}
