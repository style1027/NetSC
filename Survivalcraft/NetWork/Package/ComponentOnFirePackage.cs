using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;
using Engine;

namespace Game.NetWork.Packages
{
    public class ComponentOnFirePackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentOnFire;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public ushort m_entityId;
        public ushort m_attackerEntityId;
        public float m_duration;

        public enum EventType
        {
            HitResult,
            Injure,
            SyncHealth,
            RequestInjure
        }
        public EventType m_type;
        public ComponentOnFirePackage()
        {
        }
        public ComponentOnFirePackage(ComponentOnFire target,ComponentCreature attacker,float duration)
        {
            m_duration = duration;
            if (attacker != null) m_attackerEntityId = attacker.Entity.EntityId;
            m_entityId = target.Entity.EntityId;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_entityId);
            writer.Write(m_attackerEntityId);
            writer.Write(m_duration);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_entityId = reader.ReadUInt16();
            m_attackerEntityId = reader.ReadUInt16();
            m_duration = reader.ReadSingle();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId,(e)=> {
                ComponentOnFire onFire = e.FindComponent<ComponentOnFire>();
                if (m_attackerEntityId == 0) onFire.SetOnFireNet(null, m_duration);
                else
                {
                    projectNet.FindEntityById(m_attackerEntityId, (e2) => {
                        ComponentCreature creature = e2.FindComponent<ComponentCreature>();
                        onFire.SetOnFireNet(creature, m_duration);
                    });
                }
            });
        }
    }
}
