using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentFluPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentSickness;
        public Client To { get; set; }
        public Client Except { get; set; }

        public enum EventType
        {
            SyncStat,
            FluEffect,
            ApplyImpulse
        }

        public float m_fluDuration;
        public float m_coughDuration;
        public float m_sneezeDuration;
        public Engine.Vector3 m_Impulse;

        public EventType m_eventType;

        public ushort entityId;

        public ComponentFluPackage()
        {

        }
        public ComponentFluPackage(ComponentFlu flu)
        {
            entityId = flu.Entity.EntityId;
            m_eventType = EventType.SyncStat;
            m_fluDuration = flu.m_fluDuration;
            m_coughDuration = flu.m_coughDuration;
            m_sneezeDuration = flu.m_sneezeDuration;
        }
        public ComponentFluPackage(ComponentFlu flu,Engine.Vector3 vector)
        {
            entityId = flu.Entity.EntityId;
            m_eventType = EventType.ApplyImpulse;
            m_Impulse = vector;
        }
        public ComponentFluPackage(ComponentFlu flu, EventType eventType)
        {
            entityId = flu.Entity.EntityId;
            m_eventType = eventType;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(entityId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.SyncStat:
                    writer.Write(m_fluDuration);
                    writer.Write(m_coughDuration);
                    writer.Write(m_sneezeDuration);
                    break;
                case EventType.ApplyImpulse:
                    writer.Write(m_Impulse);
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
                    m_fluDuration = reader.ReadSingle();
                    m_coughDuration = reader.ReadSingle();
                    m_sneezeDuration = reader.ReadSingle();
                    reader.Project.FindEntityById(entityId, (entity) => {
                        var flu = entity.FindComponent<ComponentFlu>();
                        flu.m_sneezeDuration = m_sneezeDuration;
                        flu.m_coughDuration = m_coughDuration;
                        flu.m_fluDuration = m_fluDuration;
                    });
                    break;
                case EventType.ApplyImpulse:
                    m_Impulse = reader.ReadVector3();
                    reader.Project.FindEntityById(entityId, (entity) => {
                        var flu = entity.FindComponent<ComponentFlu>();
                        flu.m_componentPlayer.ComponentBody.ApplyImpulse(m_Impulse);
                    });
                    break;
                case EventType.FluEffect:
                    reader.Project.FindEntityById(entityId, (entity) => {
                        var flu = entity.FindComponent<ComponentFlu>();
                        flu.FluEffect();
                    });
                    break;
            }
        }
    }
}
