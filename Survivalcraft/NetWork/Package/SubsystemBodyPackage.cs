using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork.Packages
{
    public class SubsystemBodyPackage:IPackage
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
        public byte CreatureId;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector3 m_Impulse;

        public EventType m_eventType;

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
        }
        public SubsystemBodyPackage(ComponentBody body,Vector3 vector)
        {
            CreatureId = body.CreatureID;
            m_eventType = EventType.ApplyImpulse;
            m_Impulse = vector;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(CreatureId);
            writer.WriteEnum(m_eventType);
            switch (m_eventType) {
                case EventType.BodyUpdate:
                    writer.Write(Position);
                    writer.Write(Velocity);
                    writer.Write(Rotation);
                    break;
                case EventType.ApplyImpulse:
                    writer.Write(m_Impulse);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            CreatureId = reader.ReadByte();
            m_eventType = reader.ReadEnum<EventType>();
            switch (m_eventType)
            {
                case EventType.BodyUpdate:
                    Position = reader.ReadVector3();
                    Velocity = reader.ReadVector3();
                    Rotation = reader.ReadQuaternion();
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
