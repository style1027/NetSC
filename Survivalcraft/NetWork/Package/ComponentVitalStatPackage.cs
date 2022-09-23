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
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public enum EventType
        {
            SyncStat,
            RequestEat,
            Eat,
            SyncStama
        }
        public int m_foodValue;
        public EventType m_eventType;
        public ushort m_entityId;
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
            m_eventType = EventType.SyncStat;
            m_entityId = vitalStats.Entity.EntityId;
            Food = vitalStats.Food;
            Sleep = vitalStats.Sleep;
            Wetness = vitalStats.Wetness;
            Temperature = vitalStats.Temperature;
        }
        public ComponentVitalStatPackage(ComponentVitalStats vitalStats,float stama)
        {
            m_eventType = EventType.SyncStama;
            m_entityId = vitalStats.Entity.EntityId;
            Stamina = stama;
        }

        public ComponentVitalStatPackage(ComponentVitalStats vitalStats, int value, bool isRequest = true)
        {
            m_eventType = isRequest ? EventType.RequestEat : EventType.Eat;
            m_foodValue = value;
            m_entityId = vitalStats.Entity.EntityId;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_entityId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    writer.Write(Food);
                    writer.Write(Sleep);
                    writer.Write(Wetness);
                    writer.Write(Temperature);
                    break;
                case EventType.SyncStama:
                    writer.Write(Stamina);
                    break;
                case EventType.Eat:
                case EventType.RequestEat:
                    writer.Write(m_foodValue);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_entityId = reader.ReadUInt16();
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    Food = reader.ReadSingle();
                    Sleep = reader.ReadSingle();
                    Wetness = reader.ReadSingle();
                    Temperature = reader.ReadSingle();
                    break;
                case EventType.SyncStama:
                    Stamina = reader.ReadSingle();
                    break;
                case EventType.Eat:
                case EventType.RequestEat:
                    m_foodValue = reader.ReadInt32();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    projectNet.FindEntityById(m_entityId, (entity) => {
                        var m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        if (m_vitalStats != null)
                        {
                            m_vitalStats.Food = Food;
                            m_vitalStats.Sleep = Sleep;
                            m_vitalStats.Wetness = Wetness;
                            m_vitalStats.Temperature = Temperature;
                        }
                    });
                    break;
                case EventType.SyncStama:
                    projectNet.FindEntityById(m_entityId, (entity) => {
                        var m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        if (m_vitalStats != null)
                        {
                            m_vitalStats.Stamina = Stamina;
                        }
                    });
                    break;
                case EventType.RequestEat:
                    projectNet.FindEntityById(m_entityId, (entity) => {
                        var m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        if (m_vitalStats != null)
                        {
                            int v = m_vitalStats.m_componentPlayer.ComponentMiner.ActiveBlockValue;
                            if (v == m_foodValue)
                            {
                                m_vitalStats.Eat(m_foodValue);
                            }
                        }
                    });
                    break;
                case EventType.Eat:
                    projectNet.FindEntityById(m_entityId, (entity) => {
                        var m_vitalStats = entity.FindComponent<ComponentVitalStats>();
                        if (m_vitalStats != null)
                        {
                            m_vitalStats.NetEat(m_foodValue);
                        }
                    });
                    break;
            }
        }
    }
}
