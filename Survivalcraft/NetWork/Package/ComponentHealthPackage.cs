using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;
using Engine;

namespace Game.NetWork.Packages
{
    public class ComponentHealthPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentHealth;
        public Client To { get; set; }
        public Client Except { get; set; }
        
        public float m_amount;
        public ushort m_attackerId;
        public string m_cuase;
        public ushort m_targetId;

        public Vector3 m_position;
        public Vector3 m_velocity;
        public Color m_color;
        public string m_text;

        public float m_health;

        public enum EventType
        {
            HitResult,
            Injure,
            SyncHealth,
            RequestInjure
        }
        public EventType m_type;
        public ComponentHealthPackage()
        {
        }
        public ComponentHealthPackage(ComponentHealth target, ComponentCreature attacker,float amount, string cuase,bool isRequest=false)
        {
            m_type = isRequest ? EventType.RequestInjure : EventType.Injure;
            m_amount = amount;
            m_attackerId = attacker == null ? (ushort)0 : attacker.Entity.EntityId;
            m_health = target.Health;
            m_targetId = target.Entity.EntityId;
            m_cuase = cuase;
        }
        public ComponentHealthPackage(ComponentHealth target, float Health)
        {
            m_type = EventType.SyncHealth;
            m_health = Health;
            m_targetId = target.Entity.EntityId;
        }

        public ComponentHealthPackage(Vector3 position, Vector3 velocity, Color color, string text)
        {
            m_position = position;
            m_velocity = velocity;
            m_color = color;
            m_text = text;
            m_type = EventType.HitResult;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum<EventType>(m_type);
            switch (m_type)
            {
                case EventType.RequestInjure:
                case EventType.Injure:
                    writer.Write(m_targetId);
                    writer.Write(m_attackerId);
                    writer.Write(m_health);
                    writer.Write(m_amount);
                    writer.Write(m_cuase);
                    break;
                case EventType.HitResult:
                    writer.Write(m_position);
                    writer.Write(m_velocity);
                    writer.Write(m_color);
                    writer.Write(m_text);
                    break;
                case EventType.SyncHealth:
                    writer.Write(m_targetId);
                    writer.Write(m_health);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            switch (m_type)
            {
                case EventType.RequestInjure:
                    m_targetId = reader.ReadUInt16();
                    m_attackerId = reader.ReadUInt16();
                    m_health = reader.ReadSingle();
                    m_amount = reader.ReadSingle();
                    m_cuase = reader.ReadString();
                    reader.Project.FindEntityById(m_targetId, (entity) => {
                        var health = entity.FindComponent<ComponentHealth>();
                        if (m_attackerId == 0)
                        {
                            health.Injure(m_amount, null, false, m_cuase);
                        }
                        else
                        {
                            reader.Project.FindEntityById(m_attackerId, (entity2) => {
                                var attacker = entity2.FindComponent<ComponentCreature>();
                                health.Injure(m_amount, attacker, false, m_cuase);
                            });
                        }
                    });

                    break;
                case EventType.Injure:
                    m_targetId = reader.ReadUInt16();
                    m_attackerId = reader.ReadUInt16();
                    m_health = reader.ReadSingle();
                    m_amount = reader.ReadSingle();
                    m_cuase = reader.ReadString();
                    reader.Project.FindEntityById(m_targetId, (entity) => {
                        var health = entity.FindComponent<ComponentHealth>();
                        ComponentCreature attacker = null;
                        if (m_attackerId == 0)
                        {
                            health.NetInjure(m_amount, null, m_cuase);

                        }
                        else
                        {
                            reader.Project.FindEntityById(m_attackerId, (entity2) => {
                                attacker = entity2.FindComponent<ComponentCreature>();
                                health.NetInjure(m_amount, attacker, m_cuase);
                            });
                        }
                        health.Health = m_health;
                    });
                    break;
                case EventType.HitResult:
                    m_position = reader.ReadVector3();
                    m_velocity = reader.ReadVector3();
                    m_color = reader.ReadColor();
                    m_text = reader.ReadString();
                    HitValueParticleSystem particleSystem = new HitValueParticleSystem(m_position, m_velocity, m_color, m_text);
                    float pitch = new Random().Float(-0.2f, 0.2f);
                    reader.Project.FindSubsystem<SubsystemParticles>(throwOnError: true).AddParticleSystem(particleSystem);
                    reader.Project.FindSubsystem<SubsystemAudio>().PlaySound("Audio/Swoosh", 1f, pitch, m_position, 3f, false);
                    break;
                case EventType.SyncHealth:
                    m_targetId = reader.ReadUInt16();
                    m_health = reader.ReadSingle();
                    reader.Project.FindEntityById(m_targetId, (entity) => {
                        var health = entity.FindComponent<ComponentHealth>();
                        health.Health = m_health;
                    });
                    break;
            }
        }
    }
}
