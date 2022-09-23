using Engine;
using System.Collections.Generic;

namespace Game.NetWork.Packages
{
    public class SubsystemBodyPackage : IPackage
    {
        public byte ID => (byte)PacketType.SubsystemBody;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public enum EventType
        {
            BodyUpdate,
            ApplyImpulse
        }
        private struct BodyItem
        {
            public ushort CreatureId;
            public Vector3 Position;
            public Vector3 Velocity;
            public Quaternion Rotation;
            public Vector3? FlyOrder;
            public Vector2 LookAngles;
            public LocomotionFlag m_locomotionFlag;
        }

        public ushort CreatureId;
        public Vector3 m_Impulse;
        public EventType m_eventType;

        public enum LocomotionFlag
        {
            None = 0,
            LookAngleChange = 2,
            FlyOrderChange = 4,
            RotationChange = 8,
            VelocityChange = 16,
            PositionChange = 32
        }
        public ComponentModel CreatureModel;
        public ModelType modelType = default;
        public enum ModelType
        {
            None,
            FourLegged,
            Fish,
            Bird,
            FightlessBird
        }
        private List<BodyItem> m_bodyList = new List<BodyItem>();
        public SubsystemBodyPackage()
        {

        }
        public SubsystemBodyPackage(List<ComponentBody> bodies)
        {
            m_eventType = EventType.BodyUpdate;
            foreach (var b in bodies)
            {
                AddItem(b);
            }
        }
        public void AddItem(ComponentBody body)
        {
            BodyItem bodyItem = new BodyItem();
            bodyItem.CreatureId = body.CreatureID;
            if (body.IsPositionChanged)
            {
                bodyItem.Position = body.Position;
                body.IsPositionChanged = false;
                bodyItem.m_locomotionFlag |= LocomotionFlag.PositionChange;
            }
            if (body.IsRotationChanged)
            {
                bodyItem.Rotation = body.Rotation;
                body.IsRotationChanged = false;
                bodyItem.m_locomotionFlag |= LocomotionFlag.RotationChange;
            }
            if (body.VelocityChanged)
            {
                bodyItem.Velocity = body.Velocity;
                body.VelocityChanged = false;
                bodyItem.m_locomotionFlag |= LocomotionFlag.VelocityChange;
            }
            if (body.Locomotion != null && body.Locomotion.LookAnglesChange)
            {
                body.Locomotion.LookAnglesChange = false;
                bodyItem.m_locomotionFlag |= LocomotionFlag.LookAngleChange;
            }
            if (body.Locomotion != null && body.Locomotion.FlyOrderChange)
            {
                bodyItem.m_locomotionFlag |= LocomotionFlag.FlyOrderChange;
                bodyItem.FlyOrder = body.Locomotion.LastFlyOrder;
            }
            m_bodyList.Add(bodyItem);
        }

        public SubsystemBodyPackage(ComponentBody body, Vector3 vector)
        {
            CreatureId = body.CreatureID;
            m_eventType = EventType.ApplyImpulse;
            m_Impulse = vector;
        }

        private BodyItem ReadItem(PackageStreamReader reader)
        {
            BodyItem bodyItem = new BodyItem();
            bodyItem.CreatureId = reader.ReadUInt16();
            bodyItem.m_locomotionFlag = reader.ReadEnum<LocomotionFlag>();
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.PositionChange))
            {
                bodyItem.Position = reader.ReadVector3();
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.RotationChange))
            {
                bodyItem.Rotation = reader.ReadQuaternion();
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.VelocityChange))
            {
                bodyItem.Velocity = reader.ReadVector3();
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.LookAngleChange))
            {
                bodyItem.LookAngles = reader.ReadVector2();
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.FlyOrderChange))
            {
                bodyItem.FlyOrder = reader.ReadVector3Nullable();
            }
            return bodyItem;
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    ushort cnt = reader.ReadUInt16();
                    for (ushort i = 0; i < cnt; i++)
                    {
                        m_bodyList.Add(ReadItem(reader));
                    }
                    break;
                case EventType.ApplyImpulse:
                    CreatureId = reader.ReadUInt16();
                    m_Impulse = reader.ReadVector3();
                    break;
            }
        }


        private void WriteItem(PackageStreamWriter writer, BodyItem bodyItem)
        {
            writer.Write(bodyItem.CreatureId);
            writer.WriteEnum(bodyItem.m_locomotionFlag);
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.PositionChange))
            {
                writer.Write(bodyItem.Position);
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.RotationChange))
            {
                writer.Write(bodyItem.Rotation);
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.VelocityChange))
            {
                writer.Write(bodyItem.Velocity);
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.LookAngleChange))
            {
                writer.Write(bodyItem.LookAngles);
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.FlyOrderChange))
            {
                writer.Write(bodyItem.FlyOrder);
            }

        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    writer.Write((ushort)m_bodyList.Count);
                    foreach (var i in m_bodyList) WriteItem(writer, i);
                    break;
                case EventType.ApplyImpulse:
                    writer.Write(CreatureId);
                    writer.Write(m_Impulse);
                    break;
            }
        }


        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    foreach (var item in m_bodyList)
                    {
                        projectNet.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(item.CreatureId, (body) => {
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.PositionChange))
                            {
                                body.m_position = item.Position;
                            }
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.RotationChange))
                            {
                                body.Rotation = item.Rotation;
                            }
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.VelocityChange))
                            {
                                body.Velocity = item.Velocity;
                            }
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.LookAngleChange))
                            {
                                body.Locomotion.LookAngles = item.LookAngles;
                            }
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.FlyOrderChange))
                            {
                                body.Locomotion.FlyOrder = item.FlyOrder;
                            }
                        });
                    }
                    break;
                case EventType.ApplyImpulse:
                    projectNet.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(CreatureId, (body) => {
                        body.ApplyImpulse(m_Impulse);
                    });
                    break;
            }

        }
    }
}
