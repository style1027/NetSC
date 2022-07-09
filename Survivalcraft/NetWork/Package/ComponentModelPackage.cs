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
        public ushort m_entityId;

        public enum EventType
        {
            AttackOrder,
            FeedOrder,
            Gait
        }

        public enum ModelType
        {
            FourLegged, Bird, FlightlessBird, Fish, Human
        }
        public ModelType modelType;
        public EventType eventType;
        public float m_buttPhase;
        public float m_buttFactor;
        public float m_feedFactor;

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
                switch (eventType)
                {
                    case EventType.AttackOrder:
                        m_buttFactor = flm.m_buttFactor;
                        m_buttPhase = flm.m_buttPhase;
                        break;
                    case EventType.FeedOrder:
                        m_feedFactor = flm.m_feedFactor;
                        break;
                }
            }
            else if (componentModel is ComponentBirdModel) {
                modelType = ModelType.Bird;
                switch (eventType)
                {
                    case EventType.FeedOrder:
                        
                        break;
                }
            }
        }
        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(modelType);
            writer.WriteEnum(eventType);
            writer.Write(m_entityId);
            switch (modelType)
            {
                case ModelType.FourLegged:
                    switch (eventType)
                    {
                        case EventType.AttackOrder:
                            writer.Write(m_buttFactor);
                            writer.Write(m_buttPhase);
                            break;
                        case EventType.FeedOrder:
                            writer.Write(m_feedFactor);
                            break;
                    }
                    break;
                case ModelType.Bird:
                    switch (eventType)
                    {
                        case EventType.FeedOrder: break;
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
                case ModelType.FourLegged:
                    switch (eventType)
                    {
                        case EventType.AttackOrder:
                            m_buttFactor = reader.ReadSingle();
                            m_buttPhase = reader.ReadSingle();
                            break;
                        case EventType.FeedOrder:
                            m_feedFactor = reader.ReadSingle();
                            break;
                    }
                    break;
                case ModelType.Bird:
                    switch (eventType)
                    {
                        case EventType.FeedOrder: break;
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
                                leggedModel.waitAttackList.Add(new ComponentFourLeggedModel.AttackItem() { m_buttFactor = m_buttFactor, m_buttPhase = m_buttPhase });
                                break;
                            case EventType.FeedOrder:
                                leggedModel.waitFeedList.Add(m_feedFactor);
                                break;
                        }
                        break;
                    case ModelType.Bird:
                        ComponentBirdModel birdModel = model as ComponentBirdModel;
                        birdModel.waitFeedList.Add(true);
                        break;
                }

            });
        }
    }
}
