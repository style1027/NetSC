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

        public Vector2? WalkOrder;
        public Vector2 LookOrder;
        public Vector2 LookAngles;

        public bool hasLocomo;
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
            hasLocomo = body.Locomotion != null;
            if (hasLocomo)
            {
                LookOrder = body.Locomotion.LookOrder;
                LookAngles = body.Locomotion.LookAngles;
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
                    writer.Write(hasLocomo);
                    if (hasLocomo)
                    {
                        writer.Write(LookOrder);
                        writer.Write(LookAngles);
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
                    hasLocomo = reader.ReadBoolean();
                    if (hasLocomo)
                    {
                        LookOrder = reader.ReadVector2();
                        LookAngles = reader.ReadVector2();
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
                        if (hasLocomo)
                        {
                            body.Locomotion.LookOrder = LookOrder;
                            body.Locomotion.LookAngles = LookAngles;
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
