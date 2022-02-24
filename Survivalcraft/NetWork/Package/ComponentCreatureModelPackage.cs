using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentCreatureModelPackage : IPackage
    {

        public byte ID => (byte)PacketType.ComponentCreatureModel;
        public Client To { get; set; }
        public Client Except { get; set; }

        public ushort m_entityId;
        public enum CreatureType
        {
            Fish,
            FlyBird,
            FourLegged,
            FlightLess
        }
        public CreatureType m_type;
        public float FlyPhase;
        public bool AttackOrder;
        public bool FeedOrder;
        public float DigInOrder;
        public float? BendOrder;
        public ComponentCreatureModel.PropertyType ChangeType;

        public ComponentCreatureModelPackage()
        {
        }

        public ComponentCreatureModelPackage(ComponentCreatureModel creatureModel)
        {
            ChangeType = creatureModel.ChangeType;
            m_entityId = creatureModel.Entity.EntityId;
            if (creatureModel is ComponentFishModel model1)
            {
                m_type = CreatureType.Fish;
                BendOrder = model1.BendOrder;
                DigInOrder = model1.DigInOrder;
            }
            else if (creatureModel is ComponentBirdModel model3)
            {
                m_type = CreatureType.FlyBird;
                FlyPhase = model3.FlyPhase;
            }
            else if (creatureModel is ComponentFourLeggedModel model2)
            {
                m_type = CreatureType.FourLegged;

            }
            else if (creatureModel is ComponentFlightlessBirdModel)
            {
                m_type = CreatureType.FlightLess;
            }
            AttackOrder = creatureModel.AttackOrder;
            FeedOrder = creatureModel.FeedOrder;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum<ComponentCreatureModel.PropertyType>(ChangeType);
            writer.WriteEnum<CreatureType>(m_type);
            writer.Write(m_entityId);
            switch (m_type)
            {
                case CreatureType.FlyBird:
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FlyPhase)) writer.Write(FlyPhase);
                    break;
                case CreatureType.Fish:
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.BendOrder)) writer.WriteSingleNullable(BendOrder);
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.DigInOrder)) writer.Write(DigInOrder);
                    break;
            }
            if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.AttackOrder)) writer.Write(AttackOrder);
            if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FeedOrder)) writer.Write(FeedOrder);
        }

        public void ReadData(PackageStreamReader reader)
        {
            ChangeType = reader.ReadEnum<ComponentCreatureModel.PropertyType>();
            m_type = reader.ReadEnum<CreatureType>();
            m_entityId = reader.ReadUInt16();
            switch (m_type)
            {
                case CreatureType.FlyBird:
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FlyPhase)) FlyPhase = reader.ReadSingle();
                    break;
                case CreatureType.Fish:
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.BendOrder)) BendOrder = reader.ReadSingleNullable();
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.DigInOrder)) DigInOrder = reader.ReadSingle();
                    break;
            }
            if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.AttackOrder)) AttackOrder = reader.ReadBoolean();
            if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FeedOrder)) FeedOrder = reader.ReadBoolean();
            reader.Project.FindEntityById(m_entityId, (entity) => {
                ComponentCreatureModel creatureModel = null;
                switch (m_type)
                {
                    case CreatureType.FlyBird:
                        var m = entity.FindComponent<ComponentBirdModel>();
                        if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FlyPhase)) m.m_flyPhase = FlyPhase;
                        creatureModel = m;
                        break;
                    case CreatureType.Fish:
                        var m2 = entity.FindComponent<ComponentFishModel>();
                        creatureModel = m2;
                        if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.BendOrder)) m2.BendOrder = BendOrder;
                        if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.DigInOrder)) m2.DigInOrder = DigInOrder;

                        break;
                    case CreatureType.FlightLess:
                    case CreatureType.FourLegged:
                        creatureModel = entity.FindComponent<ComponentFourLeggedModel>();
                        break;
                }
                if (creatureModel != null)
                {
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.AttackOrder)) creatureModel.AttackOrder = AttackOrder; ;
                    if (ChangeType.HasFlag(ComponentCreatureModel.PropertyType.FeedOrder)) creatureModel.FeedOrder = FeedOrder;
                }
            });
        }
    }
}
