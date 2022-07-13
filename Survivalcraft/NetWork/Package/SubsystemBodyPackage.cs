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
        public ushort CreatureId;
        public EventType m_eventType;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector3 m_Impulse;
        public Vector3? FlyOrder;

        public Vector2? WalkOrder;
        public Vector2 LookOrder;
        public Vector2 LookAngles;

        public enum LocomotionFlag
        {
            None =0,
            HasLookAngle = 2,
            HasFlyOrder = 4
        }
        public LocomotionFlag m_locomotionFlag;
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

        public SubsystemBodyPackage()
        {

        }
        public SubsystemBodyPackage(ComponentBody body)
        {
            CreatureId = body.CreatureID;
            Position = body.Position;
            Velocity = body.Velocity;
            Rotation = body.Rotation;
            m_eventType = EventType.BodyUpdate;
            if (body.Locomotion != null)
            {
                m_locomotionFlag |= LocomotionFlag.HasLookAngle;
                LookAngles = body.Locomotion.LookAngles;
                if (body.Entity.FindComponent<ComponentBirdModel>() != null)
                {
                    m_locomotionFlag |= LocomotionFlag.HasFlyOrder;
                    FlyOrder = body.Locomotion.LastFlyOrder;
                }
            }
        }
        public SubsystemBodyPackage(ComponentBody body, Vector3 vector)
        {
            CreatureId = body.CreatureID;
            m_eventType = EventType.ApplyImpulse;
            m_Impulse = vector;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(CreatureId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    writer.Write(Position);
                    writer.Write(Velocity);
                    writer.Write(Rotation);
                    writer.WriteEnum(m_locomotionFlag);
                    if (m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
                    {
                        writer.Write(LookAngles);
                    }
                    if (m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
                    {
                        writer.Write(FlyOrder);
                    }
                    break;
                case EventType.ApplyImpulse:
                    writer.Write(m_Impulse);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            CreatureId = reader.ReadUInt16();
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    Position = reader.ReadVector3();
                    Velocity = reader.ReadVector3();
                    Rotation = reader.ReadQuaternion();
                    m_locomotionFlag = reader.ReadEnum<LocomotionFlag>();
                    if (m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
                    {
                        LookAngles = reader.ReadVector2();
                    }
                    if (m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
                    {
                        FlyOrder = reader.ReadVector3Nullable();
                    }
                    break;
                case EventType.ApplyImpulse:
                    m_Impulse = reader.ReadVector3();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    projectNet.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(CreatureId, (body) => {
                        body.m_position = Position;
                        body.m_velocity = Velocity;
                        body.m_rotation = Rotation;
                        if (m_locomotionFlag.HasFlag(LocomotionFlag.HasLookAngle))
                        {
                            body.Locomotion.LookAngles = LookAngles;
                        }
                        if (m_locomotionFlag.HasFlag(LocomotionFlag.HasFlyOrder))
                        {
                            body.Locomotion.LastFlyOrder = FlyOrder;
                        }
                    });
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
