using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentSicknessPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentSickness;
        public Client To { get; set; }
        public Client Except { get; set; }

        public enum EventType
        {
            SyncStat,
            NauseaEffect
        }

        public float m_sicknessDuration;

        public bool m_isNausea;

        public EventType m_eventType;

        public ushort entityId;

        public ComponentSicknessPackage()
        {

        }
        public ComponentSicknessPackage(ComponentSickness sickness)
        {
            entityId = sickness.Entity.EntityId;
            m_eventType = EventType.SyncStat;
            m_sicknessDuration = sickness.m_sicknessDuration;
        }
        public ComponentSicknessPackage(ComponentSickness sickness,bool isNausea)
        {
            entityId = sickness.Entity.EntityId;
            m_eventType = EventType.NauseaEffect;
            m_isNausea = isNausea;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(entityId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    writer.Write(m_sicknessDuration);
                    break;                    
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            entityId = reader.ReadUInt16();
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    m_sicknessDuration = reader.ReadSingle();
                    reader.Project.FindEntityById(entityId, (entity) => {
                        var sickness = entity.FindComponent<ComponentSickness>();
                        sickness.m_sicknessDuration = m_sicknessDuration;
                    });
                    break;
                case EventType.NauseaEffect:
                    m_isNausea = true;
                    reader.Project.FindEntityById(entityId, (entity) => {
                        var sickness = entity.FindComponent<ComponentSickness>();
                        sickness.NauseaEffect();
                    });
                    break;
            }
        }
    }
}
