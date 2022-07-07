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
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }

        public enum PickType
        {
            Create,
            Update,
            Delete,
            PlayerGetPick,
            RequestSync
        }

        public PickType m_type;

        public ushort m_id;
        public int m_value;
        public byte m_count;
        public Vector3 m_position;
        public Vector3 m_velocity;
        public byte? m_getPlayer;
        public Vector3 m_positionFix;
        public float m_distance;
        public Matrix? stuckMatrix;


        public PickablePackage()
        {

        }
        public PickablePackage(Pickable pickable, PickType pickType)
        {
            m_id = pickable.Id;
            m_value = pickable.Value;
            m_count = (byte)pickable.Count;
            m_position = pickable.Position;
            m_velocity = pickable.Velocity;
            m_getPlayer = pickable.GetPickPlayer;
            stuckMatrix = pickable.StuckMatrix;
            m_type = pickType;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.WriteEnum(m_type);
            writer.Write(m_id);
            switch (m_type)
            {
                case PickType.Create:
                    writer.Write(m_count);
                    writer.Write(m_value);
                    writer.Write(m_position);
                    writer.Write(m_velocity);
                    writer.Write(stuckMatrix);
                    break;
                case PickType.Update:
                    writer.Write(m_position);
                    writer.Write(m_velocity);
                    break;
                case PickType.PlayerGetPick:
                    writer.Write(m_getPlayer.HasValue);
                    if (m_getPlayer.HasValue) writer.Write(m_getPlayer.Value);
                    writer.Write(m_positionFix);
                    writer.Write(m_distance);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_type = reader.ReadEnum<PickType>();
            m_id = reader.ReadUInt16();
            switch (m_type)
            {
                case PickType.Create:
                    m_count = reader.ReadByte();
                    m_value = reader.ReadInt32();
                    m_position = reader.ReadVector3();
                    m_velocity = reader.ReadVector3();
                    stuckMatrix = reader.ReadMatrixNullable();
                    break;
                case PickType.Update:
                    m_position = reader.ReadVector3();
                    m_velocity = reader.ReadVector3();
                    break;
                case PickType.PlayerGetPick:
                    m_getPlayer = null;
                    if (reader.ReadBoolean()) m_getPlayer = reader.ReadByte();
                    m_positionFix = reader.ReadVector3();
                    m_distance = reader.ReadSingle();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemGameInfo = projectNet.FindSubsystem<SubsystemGameInfo>();
            var subsystemPickable = projectNet.FindSubsystem<SubsystemPickables>();
            switch (m_type)
            {
                case PickType.Create:
                    subsystemPickable.CreatePickable(m_id, m_value, m_count, m_position, m_velocity, stuckMatrix);
                    break;
                case PickType.Update:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        pick.Velocity = m_velocity;
                        pick.Position = m_position;
                    });
                    break;
                case PickType.Delete:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        subsystemPickable.m_pickables.Remove(pick);
                    });
                    break;
                case PickType.PlayerGetPick:
                    if (m_getPlayer.HasValue)
                    {
                        subsystemPickable.PickableAction(m_id, (pickable) => {
                            projectNet.PlayerAction(m_getPlayer.Value, (player) => {
                                subsystemPickable.OnPlayerGetPickable(pickable, player, m_positionFix, m_distance);
                            });
                        });
                    }
                    break;
                case PickType.RequestSync:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        netNode.QueuePackage(new PickablePackage(pick, PickType.Create));
                    });
                    break;
            }
        }
    }
}
