using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentModelPackage : IPackage
    {
        public byte ID => (byte)PacketType.ComponentModel;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;

        public ushort m_entityId;

        public enum EventType
        {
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

        public ComponentModelPackage()
        {

        }
        public ComponentModelPackage(ComponentModel componentModel, EventType eventType)
        {
            this.eventType = eventType;
            m_entityId = componentModel.Entity.EntityId;

            if (componentModel is ComponentFourLeggedModel flm)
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
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            projectNet.FindEntityById(m_entityId, (entity) => {
            ComponentModel model = entity.FindComponent<ComponentModel>();
            switch (modelType)
            {
                case ModelType.FourLegged:
                    ComponentFourLeggedModel leggedModel = model as ComponentFourLeggedModel;
                        switch (eventType)
                        {
                            case EventType.AttackOrder:
                                leggedModel.waitAttackList.Add(true);
                                break;
                            case EventType.FeedOrder:
                                leggedModel.waitFeedList.Add(true);
                                break;
                        }
                        break;
                    case ModelType.Bird:
                        ComponentBirdModel birdModel = model as ComponentBirdModel;
                        switch (eventType)
                        {
                            case EventType.FeedOrder:
                                birdModel.waitFeedList.Add(true);
                                break;
                        }
                        break;
                    case ModelType.Fish:
                        ComponentFishModel fishModel = model as ComponentFishModel;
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
                        break;
                    case ModelType.FlightlessBird:
                        ComponentFlightlessBirdModel flightlessBirdModel = model as ComponentFlightlessBirdModel;
                        switch (eventType)
                        {
                            case EventType.AttackOrder:
                                flightlessBirdModel.waitAttackList.Add(true);
                                break;
                            case EventType.FeedOrder:
                                flightlessBirdModel.waitFeedList.Add(true);
                                break;
                        }
                        break;
                }
            });
        }
    }
}
