using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Xml.Linq;
namespace Game.NetWork.Packages
{
    public class EntityPackage : IPackage
    {

        public byte ID => (byte)PacketType.Entity;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public List<Entity> m_entities;
        public enum EventType
        {
            Remove,
            LoadList,
            LoadOne
        }

        public EventType m_type;
        public ushort m_entityId;

        public EntityPackage()
        {
        }
        public EntityPackage(ushort id)
        {
            m_type = EventType.Remove;
            m_entityId = id;
        }
        public EntityPackage(Entity entity)
        {
            m_type = EventType.LoadOne;
            m_entities = new List<Entity>();
            m_entities.Add(entity);
        }

        public EntityPackage(List<Entity> entities)
        {
            m_type = EventType.LoadList;
            m_entities = new List<Entity>();
            m_entities.AddRange(entities);
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            switch (m_type)
            {
                case EventType.LoadOne:
                case EventType.LoadList:
#if DEBUG
                    Log.Information($"发送添加实体包[{m_entities.Count}]");
#endif
                    writer.WriteEntityLoadList(m_entities);
                    break;
                case EventType.Remove:
                    writer.Write(m_entityId);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            switch (m_type)
            {
                case EventType.LoadOne:
                case EventType.LoadList:
                    m_entities = reader.ReadEntityLoadList();
#if DEBUG
                    Log.Information($"接收到添加实体包[{m_type}]，数量[{m_entities.Count}]");
#endif
                    break;
                case EventType.Remove:
                    m_entityId = reader.ReadUInt16();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            switch (m_type)
            {
                case EventType.LoadOne:
                case EventType.LoadList:
#if DEBUG
                    Log.Information($"处理添加实体包，数量[{m_entities.Count}]");
#endif
                    projectNet.AddEntities(m_entities);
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
