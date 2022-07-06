using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class EntityPackage : IPackage
    {

        public byte ID => (byte)PacketType.Entity;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public ushort m_entityId;
        public Entity m_entity;
        
        public enum EventType
        {
            Add,Remove
        }
        public EventType m_type;

        public EntityPackage()
        {
        }
        public EntityPackage(Entity entity, EventType eventType)
        {
            m_type = eventType;
            m_entityId = entity.EntityId;
            m_entity = entity;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            writer.Write(m_entityId);
            switch (m_type)
            {
                case EventType.Add:
                    writer.Write(m_entity);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            m_entityId = reader.ReadUInt16();
            switch (m_type)
            {
                case EventType.Add:
                    m_entity = reader.ReadEntity();
#if DEBUG
                    Console.WriteLine($"接收到添加实体包{m_entity.ValuesDictionary.DatabaseObject.Name}");
#endif
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            switch (m_type)
            {
                case EventType.Add:
                    if (!projectNet.FindEntityById(m_entityId))
                    {
#if DEBUG
                        Console.WriteLine($"处理添加实体包{m_entity.ValuesDictionary.DatabaseObject.Name}");
#endif
                        projectNet.AddEntity(m_entity);
                    }
                    break;
                case EventType.Remove:
                    projectNet.FindEntityById(m_entityId, (entity) => {
                        projectNet.RemoveEntity(entity, true);
                    });
                    break;
            }
        }
    }
}
