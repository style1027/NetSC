using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork.Packages
{
    public class ComponentLocomotionPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentLocomotion;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }


        public ComponentLocomotion.PropertyType propertyType;
        public ushort m_entityId;
        public Vector3? FlyOrder;
        public Vector3? SwimOrder;
        public Vector2? WalkOrder;
        public Vector2 TurnOrder;
        public Vector2 LookAngles;
        public Vector2 LookOrder;
        public float JumpOrder;
        public bool IsCreativeFlyEnabled;
        public ComponentLocomotion m_Locomotion;

        public ComponentLocomotionPackage()
        {
        }
        public ComponentLocomotionPackage(ComponentLocomotion locomotion)
        {
            m_Locomotion = locomotion;
            propertyType = locomotion.ChangeType;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.FlyOrder)) FlyOrder = m_Locomotion.FlyOrder;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.JumpOrder)) JumpOrder = m_Locomotion.JumpOrder;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookAngle)) LookAngles = m_Locomotion.LookAngles;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookOrder)) LookOrder = m_Locomotion.LookOrder;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.SwimOrder)) SwimOrder = m_Locomotion.SwimOrder;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.TurnOrder)) TurnOrder = m_Locomotion.TurnOrder;
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.WalkOrder)) WalkOrder = m_Locomotion.WalkOrder;
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_Locomotion.Entity.EntityId);
            writer.Write((byte)propertyType);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.FlyOrder)) writer.Write(FlyOrder);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.JumpOrder)) writer.Write(JumpOrder);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookAngle)) writer.Write(LookAngles);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookOrder)) writer.Write(LookOrder);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.SwimOrder)) writer.Write(SwimOrder);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.TurnOrder)) writer.Write(TurnOrder);
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.WalkOrder)) writer.Write(WalkOrder);
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_entityId = reader.ReadUInt16();
            propertyType = (ComponentLocomotion.PropertyType)reader.ReadByte();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.FlyOrder)) FlyOrder = reader.ReadVector3Nullable();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.JumpOrder)) JumpOrder = reader.ReadSingle();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookAngle)) LookAngles = reader.ReadVector2();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookOrder)) LookOrder = reader.ReadVector2();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.SwimOrder)) SwimOrder = reader.ReadVector3Nullable();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.TurnOrder)) TurnOrder = reader.ReadVector2();
            if (propertyType.HasFlag(ComponentLocomotion.PropertyType.WalkOrder)) WalkOrder = reader.ReadVector2Nullable();

        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId, (entity) => {
                m_Locomotion = entity.FindComponent<ComponentLocomotion>();
                if (m_Locomotion.allowSet) return;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.FlyOrder))
                {
                    m_Locomotion.LastFlyOrder = m_Locomotion.m_flyOrder;
                    m_Locomotion.m_flyOrder = FlyOrder;
                }
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.JumpOrder)) m_Locomotion.m_jumpOrder = JumpOrder;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookAngle)) m_Locomotion.m_lookAngles = LookAngles;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.LookOrder)) m_Locomotion.m_lookOrder = LookOrder;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.SwimOrder)) m_Locomotion.m_swimOrder = SwimOrder;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.TurnOrder)) m_Locomotion.m_turnOrder = TurnOrder;
                if (propertyType.HasFlag(ComponentLocomotion.PropertyType.WalkOrder)) m_Locomotion.m_walkOrder = WalkOrder;
            });
        }
    }
}
