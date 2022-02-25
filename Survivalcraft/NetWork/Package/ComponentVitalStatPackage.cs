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
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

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
            float Food = reader.ReadSingle();
            float Stamina = reader.ReadSingle();
            float Sleep = reader.ReadSingle();
            float Wetness = reader.ReadSingle();
            float Temperature = reader.ReadSingle();
            if (m_player != null)
            {
                m_vitalStats = m_player.ComponentVitalStats;
                m_vitalStats.Food = Food;
                m_vitalStats.Stamina = Stamina;
                m_vitalStats.Sleep = Sleep;
                m_vitalStats.Wetness = Wetness;
                m_vitalStats.Temperature = Temperature;
            }
        }
    }
}
