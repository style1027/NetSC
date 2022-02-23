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
            m_entity = entity;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum<EventType>(m_type);
            switch (m_type)
            {
                case EventType.Add:
                    writer.Write(m_entity);
                    Console.WriteLine("Send AddEntity:" + m_entity.ValuesDictionary.DatabaseObject.Name);
                    break;
                case EventType.Remove:
                    writer.Write(m_entity.EntityId);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            switch (m_type)
            {
                case EventType.Add:
                    m_entity = reader.ReadEntity();
                    if (m_entity.ValuesDictionary.DatabaseObject.Name.Contains("Player"))
                    {

                    }
                    reader.Project.AddEntity(m_entity);
                    Console.WriteLine("AddEntity:" + m_entity.ValuesDictionary.DatabaseObject.Name);
                    break;
                case EventType.Remove:
                    ushort entityId = reader.ReadUInt16();
                    reader.Project.FindEntityById(entityId, (entity) => {
                        reader.Project.RemoveEntity(entity, true);
                    });
                    break;
            }
        }
    }
}
