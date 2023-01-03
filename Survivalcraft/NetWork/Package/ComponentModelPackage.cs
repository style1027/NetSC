namespace Game.NetWork.Packages
{
    public class ComponentModelPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentModel;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public ushort m_entityId;

        public enum EventType
        {
            None,
            AttackOrder,
            FeedOrder,
            BendOrder,
            DigInOrder            
        }

        public enum ModelType
        {
            FourLegged, Bird, FlightlessBird, Fish, Human
        }
        public ModelType modelType;
        public EventType eventType;
        public float? m_bend;
        public float m_digin;
        public bool m_rowLeft;
        public bool m_rowRight;

        public ComponentModelPackage()
        {

        }
        public ComponentModelPackage(ComponentModel componentModel, EventType eventType)
        {
            this.eventType = eventType;
            m_entityId = componentModel.Entity.EntityId;

            if (componentModel is ComponentFourLeggedModel)
            {
                modelType = ModelType.FourLegged;
            }
            else if (componentModel is ComponentBirdModel)
            {
                modelType = ModelType.Bird;
            }
            else if (componentModel is ComponentFishModel fm)
            {
                modelType = ModelType.Fish;
                switch (eventType)
                {
                    case EventType.BendOrder:
                        m_bend = fm.BendOrder;
                        break;
                    case EventType.DigInOrder:
                        m_digin = fm.DigInOrder;
                        break;
                }
            }
            else if (componentModel is ComponentFlightlessBirdModel)
            {
                modelType = ModelType.FlightlessBird;
            }
            else if (componentModel is ComponentHumanModel hm)
            {
                modelType = ModelType.Human;
                m_rowLeft = hm.m_rowLeft;
                m_rowRight = hm.m_rowRight;

            }
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(modelType);
            writer.WriteEnum(eventType);
            writer.Write(m_entityId);
            switch (modelType)
            {
                case ModelType.Fish:
                    switch (eventType)
                    {
                        case EventType.BendOrder:
                            writer.WriteNullable(m_bend);
                            break;
                        case EventType.DigInOrder:
                            writer.Write(m_digin);
                            break;
                    }
                    break;
                case ModelType.Human:
                    writer.Write(m_rowLeft);
                    writer.Write(m_rowRight);
                    break;

            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            modelType = reader.ReadEnum<ModelType>();
            eventType = reader.ReadEnum<EventType>();
            m_entityId = reader.ReadUInt16();
            switch (modelType)
            {
                case ModelType.Fish:
                    switch (eventType)
                    {
                        case EventType.BendOrder:
                            m_bend = reader.ReadSingleNullable();
                            break;
                        case EventType.DigInOrder:
                            m_digin = reader.ReadSingle();
                            break;
                    }
                    break;
                case ModelType.Human:
                    m_rowLeft = reader.ReadBoolean();
                    m_rowRight = reader.ReadBoolean();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId, (entity) => {
            ComponentModel model = entity.FindComponent<ComponentModel>();
            switch (modelType)
            {
                case ModelType.FourLegged:
                        if (model is ComponentFourLeggedModel leggedModel)
                        {
                            switch (eventType)
                            {
                                case EventType.AttackOrder:
                                    leggedModel.waitAttackList.Add(true);
                                    break;
                                case EventType.FeedOrder:
                                    leggedModel.waitFeedList.Add(true);
                                    break;
                            }
                        }
                        break;
                    case ModelType.Bird:
                        if (model is ComponentBirdModel birdModel)
                        {
                            switch (eventType)
                            {
                                case EventType.FeedOrder:
                                    birdModel.waitFeedList.Add(true);
                                    break;
                            }
                        }
                        break;
                    case ModelType.Fish:
                        if (model is ComponentFishModel fishModel)
                        {
                            switch (eventType)
                            {
                                case EventType.AttackOrder:
                                    fishModel.waitAttackList.Add(true);
                                    break;
                                case EventType.FeedOrder:
                                    fishModel.waitFeedList.Add(true);
                                    break;
                                case EventType.BendOrder:
                                    fishModel.waitBendList.Add(m_bend);
                                    break;
                                case EventType.DigInOrder:
                                    fishModel.waitDiginList.Add(m_digin);
                                    break;
                            }
                        }
                        break;
                    case ModelType.FlightlessBird:
                        if (model is ComponentFlightlessBirdModel flightlessBirdModel)
                        {
                            switch (eventType)
                            {
                                case EventType.AttackOrder:
                                    flightlessBirdModel.waitAttackList.Add(true);
                                    break;
                                case EventType.FeedOrder:
                                    flightlessBirdModel.waitFeedList.Add(true);
                                    break;
                            }
                        }
                        break;
                    case ModelType.Human:
                        if (model is ComponentHumanModel humanModel)
                        {
                            humanModel.hasData = true;
                            humanModel.m_rowLeft = m_rowLeft;
                            humanModel.m_rowRight = m_rowRight;
                            var m_random = new Random();
                            projectNet.FindSubsystem<SubsystemAudio>().PlayRandomSound("Audio/Rowing", m_random.Float(0.4f, 0.6f), m_random.Float(-0.3f, 0.2f), humanModel.m_componentCreature.ComponentBody.Position, 3f, autoDelay: true);
                            if (isServer)
                            {
                                Except = From;
                                netNode.QueuePackage(this);
                            }
                        }
                        break;
                }
            });
        }
    }
}
