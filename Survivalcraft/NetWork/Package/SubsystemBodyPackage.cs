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
        public EventType m_eventType;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector3 m_Impulse;

        public bool hasModel;
        public ComponentModel CreatureModel;
        public ModelType modelType = default;

        public float m_feedFator;
        public Vector2 m_lookAngle;
        public float m_headAngleY;
        public float m_buttFactor;
        public float m_buttPhase;

        public float m_tailWagPhase;
        public float m_bitingPhase;
        public float m_digInTailPhase;
        public float m_kickFactor;
        public float m_footstepsPhase;

        public float m_peckPhase;
        public float m_flyPhase;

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
            CreatureModel = body.Model;
            hasModel = CreatureModel != null;
            if (hasModel)
            {
                if (CreatureModel is ComponentFourLeggedModel cfl)
                {
                    modelType = ModelType.FourLegged;
                    m_feedFator = cfl.m_feedFactor;
                    m_buttFactor = cfl.m_buttFactor;
                    m_buttPhase = cfl.m_buttPhase;
                    m_footstepsPhase = cfl.m_footstepsPhase;
                    m_lookAngle = cfl.m_componentCreature.ComponentLocomotion.LookAngles;
                }
                else if (CreatureModel is ComponentFishModel fm)
                {
                    modelType = ModelType.Fish;
                    m_tailWagPhase = fm.m_tailWagPhase;
                    m_bitingPhase = fm.m_bitingPhase;
                    m_digInTailPhase = fm.m_digInTailPhase;
                }
                else if (CreatureModel is ComponentFlightlessBirdModel flm)
                {
                    modelType = ModelType.FightlessBird;
                    m_feedFator = flm.m_feedFactor;
                    m_footstepsPhase = flm.m_footstepsPhase;
                    m_kickFactor = flm.m_kickFactor;
                }
                else if (CreatureModel is ComponentBirdModel cbm)
                {
                    modelType = ModelType.Bird;
                    m_peckPhase = cbm.m_peckPhase;
                    m_flyPhase = cbm.FlyPhase;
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
            switch (m_eventType) {
                case EventType.BodyUpdate:
                    writer.Write(Position);
                    writer.Write(Velocity);
                    writer.Write(Rotation);
                    writer.WriteEnum(modelType);
                    if (modelType > ModelType.None)
                    {
                        switch (modelType)
                        {
                            case ModelType.FourLegged:
                                writer.Write(m_feedFator);
                                writer.Write(m_buttFactor);
                                writer.Write(m_buttPhase);
                                writer.Write(m_footstepsPhase);
                                writer.Write(m_lookAngle);
                                break;
                            case ModelType.Fish:
                                writer.Write(m_tailWagPhase);
                                writer.Write(m_bitingPhase);
                                writer.Write(m_digInTailPhase);
                                break;
                            case ModelType.FightlessBird:
                                writer.Write(m_feedFator);
                                writer.Write(m_kickFactor);
                                writer.Write(m_footstepsPhase);
                                break;
                            case ModelType.Bird:
                                writer.Write(m_peckPhase);
                                writer.Write(m_flyPhase);
                                break;
                        }
                    }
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
                    modelType = reader.ReadEnum<ModelType>();
                    if (modelType > ModelType.None)
                    {
                        switch (modelType)
                        {
                            case ModelType.FourLegged:
                                m_feedFator = reader.ReadSingle();
                                m_buttFactor = reader.ReadSingle();
                                m_buttFactor = reader.ReadSingle();
                                m_footstepsPhase = reader.ReadSingle();
                                m_lookAngle = reader.ReadVector2();
                                break;
                            case ModelType.Fish:
                                m_tailWagPhase = reader.ReadSingle();
                                m_bitingPhase = reader.ReadSingle();
                                m_digInTailPhase = reader.ReadSingle();
                                break;
                            case ModelType.FightlessBird:
                                m_feedFator = reader.ReadSingle();
                                m_kickFactor = reader.ReadSingle();
                                m_footstepsPhase = reader.ReadSingle();
                                break;
                            case ModelType.Bird:
                                m_peckPhase = reader.ReadSingle();
                                m_flyPhase = reader.ReadSingle();
                                break;
                        }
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
                        if (hasModel)
                        {
                            switch (modelType)
                            {
                                case ModelType.FourLegged:
                                    ComponentFourLeggedModel fourLeggedModel = body.Model as ComponentFourLeggedModel;
                                    fourLeggedModel.m_feedFactor = m_feedFator;
                                    fourLeggedModel.m_buttFactor = m_buttFactor;
                                    fourLeggedModel.m_buttPhase = m_buttPhase;
                                    fourLeggedModel.m_footstepsPhase = m_footstepsPhase;
                                    fourLeggedModel.m_componentCreature.ComponentLocomotion.LookAngles = m_lookAngle;
                                    break;
                                case ModelType.Fish:
                                    ComponentFishModel fishModel = body.Model as ComponentFishModel;
                                    fishModel.m_tailWagPhase = m_tailWagPhase;
                                    fishModel.m_bitingPhase = m_bitingPhase;
                                    fishModel.m_digInTailPhase = m_digInTailPhase;
                                    break;
                                case ModelType.FightlessBird:
                                    ComponentFlightlessBirdModel flightlessBirdModel = body.Model as ComponentFlightlessBirdModel;
                                    flightlessBirdModel.m_feedFactor = m_feedFator;
                                    flightlessBirdModel.m_footstepsPhase = m_footstepsPhase;
                                    flightlessBirdModel.m_kickFactor = m_kickFactor;
                                    break;
                                case ModelType.Bird:
                                    ComponentBirdModel birdModel = body.Model as ComponentBirdModel;
                                    birdModel.m_peckPhase = m_peckPhase;
                                    birdModel.FlyPhase = m_flyPhase;
                                    break;
                            }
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
