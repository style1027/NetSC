using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentCreatureModelPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentCreatureModel;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }


        public ushort m_entityId;
        public enum EventType
        {
            FeedOrder,
            AttackOrder,
            FlyPhase
        }

        public EventType m_type;

        public bool AttackOrder;

        public bool FeedOrder;

        public ComponentCreatureModelPackage()
        {
        }

        public ComponentCreatureModelPackage(ComponentCreatureModel creatureModel,EventType eventType)
        {
            m_type = eventType;
            m_entityId = creatureModel.Entity.EntityId;
            AttackOrder = creatureModel.AttackOrder;
            FeedOrder = creatureModel.FeedOrder;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            writer.Write(m_entityId);
            writer.Write(AttackOrder);
            writer.Write(FeedOrder);
        }

        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            m_entityId = reader.ReadUInt16();
            AttackOrder = reader.ReadBoolean();
            FeedOrder = reader.ReadBoolean();
        }
        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId, (entity) => {
                var model = entity.FindComponent<ComponentCreatureModel>();
                if (AttackOrder) model.m_attackOrder = AttackOrder;
                if (FeedOrder) model.m_feedOrder = FeedOrder;
            });
        }
    }
}
