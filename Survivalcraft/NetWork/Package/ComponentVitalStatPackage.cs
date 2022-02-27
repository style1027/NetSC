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

        public enum EventType
        {
            SyncStat,
            Eat
        }
        public ComponentVitalStats m_vitalStats;
        public int m_foodValue;
        public EventType m_eventType;
        public float Food = default;
        public float Stamina = default;
        public float Sleep = default;
        public float Wetness = default;
        public float Temperature = default;

        public ComponentVitalStatPackage()
        {

        }
        public ComponentVitalStatPackage(ComponentVitalStats vitalStats)
        {
            m_vitalStats = vitalStats;
            m_eventType = EventType.SyncStat;
        }
        public ComponentVitalStatPackage(ComponentVitalStats vitalStats,int value)
        {
            m_vitalStats = vitalStats;
            m_eventType = EventType.Eat;
            m_foodValue = value;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_vitalStats.Entity.EntityId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    writer.Write(m_vitalStats.Food);
                    writer.Write(m_vitalStats.Stamina);
                    writer.Write(m_vitalStats.Sleep);
                    writer.Write(m_vitalStats.Wetness);
                    writer.Write(m_vitalStats.Temperature);
                    break;
                case EventType.Eat:
                    writer.Write(m_foodValue);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            ushort id = reader.ReadUInt16();
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType) {
                case EventType.SyncStat:
                    Food = reader.ReadSingle();
                    Stamina = reader.ReadSingle();
                    Sleep = reader.ReadSingle();
                    Wetness = reader.ReadSingle();
                    Temperature = reader.ReadSingle();
                    reader.Project.FindEntityById(id, (entity) => {
                        m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        m_vitalStats.Food = Food;
                        m_vitalStats.Stamina = Stamina;
                        m_vitalStats.Sleep = Sleep;
                        m_vitalStats.Wetness = Wetness;
                        m_vitalStats.Temperature = Temperature;
                    });
                    break;
                case EventType.Eat:
                    m_foodValue = reader.ReadInt32();
                    reader.Project.FindEntityById(id, (entity) => {
                        m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        m_vitalStats.Eat(m_foodValue);
                    });
                    break;
            }
        }
    }
}
