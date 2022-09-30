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
            public Vector2 LookAngles;
            public Vector3? FlyOrder;
            public ModelType modelType;
        }

        public ushort CreatureId;
        public Vector3 m_Impulse;
        public EventType m_eventType;

        public ComponentModel CreatureModel;

        public enum ModelType
        {
            None,
            FourLegged,
            Fish,
            Bird,
            FightlessBird,
            SneakFlag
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
            bodyItem.Rotation = body.Rotation;
            bodyItem.Velocity = body.Velocity;
            if (body.IsSneaking) bodyItem.modelType |= ModelType.SneakFlag;
            if (body.Locomotion != null)
            {
                bodyItem.LookAngles = body.Locomotion.LookAngles;
                bodyItem.modelType |= ModelType.FourLegged;
            }
            if (body.BirdModel != null)
            {
                bodyItem.FlyOrder = body.Locomotion.LastFlyOrder;
                bodyItem.modelType |= ModelType.Bird;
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
            bodyItem.Rotation = reader.ReadQuaternion();
            bodyItem.Velocity = reader.ReadVector3();
            bodyItem.modelType = reader.ReadEnum<ModelType>();
            if (bodyItem.modelType.HasFlag(ModelType.FourLegged))
            {
                bodyItem.LookAngles = reader.ReadVector2();
            }
            if (bodyItem.modelType.HasFlag(ModelType.Bird))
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
            writer.Write(bodyItem.Position);
            writer.Write(bodyItem.Rotation);
            writer.Write(bodyItem.Velocity);
            writer.WriteEnum(bodyItem.modelType);
            if (bodyItem.modelType.HasFlag(ModelType.FourLegged))
            {
                writer.Write(bodyItem.LookAngles);
            }
            if (bodyItem.modelType.HasFlag(ModelType.Bird))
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
                            body.netPosition.SetNext(item.Position);
                            body.netRotation.SetNext(item.Rotation);
                            body.netVelocity.SetNext(item.Velocity);
                            if (item.modelType.HasFlag(ModelType.SneakFlag)) body.IsSneaking = true;
                            else body.IsSneaking = false;
                            if (body.Locomotion != null && item.modelType.HasFlag(ModelType.FourLegged))
                            {
                                body.Locomotion.NetLookAngles.SetNext(item.LookAngles);
                            }
                            if (body.BirdModel != null && item.modelType.HasFlag(ModelType.Bird))
                            {
                                body.Locomotion.LastFlyOrder = item.FlyOrder;
                            }
                        });
                    }
                    break;
                case EventType.ApplyImpulse:
                    projectNet.FindSubsystem<SubsystemBodies>().FindBodyByCreatureID(CreatureId, (body) => {
                        body.ApplyImpulseNet(m_Impulse);
                    });
                    break;
            }

        }
    }
}
