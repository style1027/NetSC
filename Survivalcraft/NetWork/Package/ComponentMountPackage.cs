using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GameEntitySystem;

namespace Game.NetWork.Packages
{
    public class ComponentMountPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentMount;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get ; set; }

        public ushort m_targetId;
        public ushort m_fromId;

        public EventType m_type;

        public enum EventType
        {
            Mount,
            Dismount,
            MountRequest,
            DismountRequest
        }

        public ComponentMountPackage()
        {
        }
        public ComponentMountPackage(ComponentRider rider, ComponentMount mount,bool isRequest=false)
        {
            m_type = isRequest ? EventType.MountRequest : EventType.Mount;
            m_fromId = rider.Entity.EntityId;
            m_targetId = mount.Entity.EntityId;
        }
        public ComponentMountPackage(ComponentRider rider, bool isRequest = false)
        {
            m_type = isRequest ? EventType.DismountRequest : EventType.Dismount;
            m_fromId = rider.Entity.EntityId;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            writer.Write(m_fromId);
            writer.Write(m_targetId);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<EventType>();
            m_fromId = reader.ReadUInt16();
            m_targetId = reader.ReadUInt16();
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_fromId, (entity) => {
                var rider = entity.FindComponent<ComponentRider>();
                if (m_type == EventType.DismountRequest) rider.StartDismounting();
                else if (m_type == EventType.Dismount) rider.StartNetDismounting();
                else
                {
                    projectNet.FindEntityById(m_targetId, (entity2) =>
                    {
                        var mount = entity2.FindComponent<ComponentMount>();
                        if (m_type == EventType.MountRequest) rider.StartMounting(mount);
                        else rider.StartNetMounting(mount);
                    });
                }
            });
        }
    }
}
