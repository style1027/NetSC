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
            HasLookAngle = 2,
            HasFlyOrder = 4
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
            bodyItem.Position = body.Position;
            bodyItem.Velocity = body.Velocity;
            bodyItem.Rotation = body.Rotation;
            if (body.Locomotion != null)
            {
                bodyItem.m_locomotionFlag |= LocomotionFlag.HasLookAngle;
                bodyItem.LookAngles = body.Locomotion.LookAngles;
                if (body.Entity.FindComponent<ComponentBirdModel>() != null)
                {
                    bodyItem.m_locomotionFlag |= LocomotionFlag.HasFlyOrder;
                    bodyItem.FlyOrder = body.Locomotion.LastFlyOrder;
                }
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
            bodyItem.Position = reader.ReadVector3();
            bodyItem.Velocity = reader.ReadSmallVec3();
            bodyItem.Rotation = reader.ReadSmallQuaternion();
            bodyItem.m_locomotionFlag = reader.ReadEnum<LocomotionFlag>();
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
            {
                bodyItem.LookAngles = reader.ReadSmallVec2();
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
            {
                bodyItem.FlyOrder = reader.ReadSmallVector3Nullable();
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
            writer.Write(bodyItem.Position);
            writer.WriteSmallVec3(bodyItem.Velocity);
            writer.WriteSmallQuaternion(bodyItem.Rotation);
            writer.WriteEnum(bodyItem.m_locomotionFlag);
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
            {
                writer.WriteSmallVec2(bodyItem.LookAngles);
            }
            if (bodyItem.m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
            {
                writer.WriteSmallVector3Nuallable(bodyItem.FlyOrder);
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
                            body.m_position = item.Position;
                            body.m_velocity = item.Velocity;
                            body.m_rotation = item.Rotation;
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
                            {
                                body.Locomotion.LookAngles = item.LookAngles;
                            }
                            if (item.m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
                            {
                                body.Locomotion.LastFlyOrder = item.FlyOrder;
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
