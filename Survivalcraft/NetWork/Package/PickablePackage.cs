using System;
using System.Collections.Generic;
using System.Linq;
using Engine;

using LiteNetLib.Utils;

namespace Game.NetWork.Packages
{
    public class PickablePackage : IPackage
    {
        public byte ID => (byte)PacketType.Pickable;
        public Pickable m_pickable;
        public enum PickType
        {
            Create,
            Update,
            Delete,
            GenerateSplash,
            PlayPickSound,
            PlayerGetPick,
        }
        public PickType m_type;
        public PickablePackage()
        {

        }
        public PickablePackage(Pickable pickable, PickType pickType)
        {
            m_pickable = pickable;
            m_type = pickType;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write((byte)m_type);
            switch (m_type)
            {
                case PickType.Create:
                    writer.Write(m_pickable.Id);
                    writer.Write((byte)m_pickable.Count);
                    writer.Write(m_pickable.Value);
                    writer.Write(m_pickable.Position);
                    writer.Write(m_pickable.Velocity);
                    break;
                case PickType.Update:
                    writer.Write(m_pickable.Id);
                    writer.Write(m_pickable.Position);
                    writer.Write(m_pickable.Velocity);
                    break;
                case PickType.Delete:
                    writer.Write(m_pickable.Id);
                    break;
                case PickType.PlayerGetPick:
                    writer.Write(m_pickable.Id);
                    writer.Write(m_pickable.GetPickPlayer.Value);
                    writer.Write(m_pickable.PostionFix);
                    writer.Write(m_pickable.distance);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            byte flag = reader.ReadByte();
            m_type = (PickType)flag;
            m_pickable = new Pickable();
            var subsystemGameInfo = reader.Project.FindSubsystem<SubsystemGameInfo>();
            var subsystemPickable = reader.Project.FindSubsystem<SubsystemPickables>();
            switch (m_type)
            {
                case PickType.Create:
                    m_pickable.Id = reader.ReadUInt16();
                    m_pickable.Count = reader.ReadByte();
                    m_pickable.Value = reader.ReadInt32();
                    m_pickable.Position = reader.ReadVector3();
                    m_pickable.Velocity = reader.ReadVector3();
                    m_pickable.CreationTime = subsystemGameInfo.TotalElapsedGameTime;
                    subsystemPickable.m_pickables.Add(m_pickable);
                    break;
                case PickType.Update:
                    m_pickable.Id = reader.ReadUInt16();
                    m_pickable.Position = reader.ReadVector3();
                    m_pickable.Velocity = reader.ReadVector3();
                    subsystemPickable.PickableAction(m_pickable.Id, (pick) => {
                        pick.Velocity = m_pickable.Velocity;
                        pick.Position = m_pickable.Position;
                    });
                    break;
                case PickType.Delete:
                    m_pickable.Id = reader.ReadUInt16();
                    subsystemPickable.PickableAction(m_pickable.Id, (pick) => {
                        pick.Net_ToRemove = true;
                    });
                    break;
                case PickType.PlayerGetPick:
                    m_pickable.Id = reader.ReadUInt16();
                    m_pickable.GetPickPlayer = reader.ReadByte();
                    m_pickable.PostionFix = reader.ReadVector3();
                    m_pickable.distance = reader.ReadSingle();
                    subsystemPickable.PickableAction(m_pickable.Id, (pick) => {
                        reader.Project.PlayerAction(m_pickable.GetPickPlayer.Value, (player) => {
                            subsystemPickable.OnPlayerGetPickable(pick, player, m_pickable.PostionFix, m_pickable.distance);
                        });
                    });
                    break;
            }
        }
    }
}
