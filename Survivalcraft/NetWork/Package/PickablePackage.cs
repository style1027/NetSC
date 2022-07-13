using Engine;
using System.Xml.Linq;

namespace Game.NetWork.Packages
{
    public class PickablePackage : IPackage
    {
        public byte ID => (byte)PacketType.Pickable;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public IClient From { get; set; }
        public bool sendProjectNotLoaded => false;
        public enum PickType
        {
            Create,
            Update,
            Delete,
            RequestSync,
            SetFlyToPosition
        }

        public PickType m_type;

        public ushort m_id;
        public int m_value;
        public byte m_count;
        public Vector3 m_position;
        public Vector3 m_velocity;
        public Vector3? m_flyToPosition;
        public byte? m_getPlayer;
        public Vector3 m_positionFix;
        public float m_distance;
        public Matrix? stuckMatrix;
        public bool PlaySound;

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
            m_flyToPosition = pickable.FlyToPosition;
            m_type = pickType;
            PlaySound = pickable.PlaySound;
        }

        public PickablePackage(ushort pickId)
        {
            m_id = pickId;
            m_type = PickType.Delete;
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
                case PickType.SetFlyToPosition:
                    writer.Write(m_flyToPosition.Value);
                    break;
                case PickType.Delete:
                    writer.Write(PlaySound);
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
                case PickType.SetFlyToPosition:
                    m_flyToPosition = reader.ReadVector3();
                    break;
                case PickType.Delete:
                    PlaySound = reader.ReadBoolean();
                    break;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemPickable = projectNet.FindSubsystem<SubsystemPickables>();
            switch (m_type)
            {
                case PickType.Create:
                    bool flag = false;
                    Pickable tmp = null;
                    foreach (var pick in subsystemPickable.Pickables)
                    {
                        if (pick.Id == m_id) { tmp = pick; flag = true; break; }
                    }
                    if (flag)
                    {
                        tmp.Value = m_value;
                        tmp.Count = m_count;
                        tmp.Velocity = m_velocity;
                        tmp.StuckMatrix = stuckMatrix;
                    }
                    else
                    {
                        subsystemPickable.CreatePickable(m_id, m_value, m_count, m_position, m_velocity, stuckMatrix);
                    }
                    break;
                case PickType.Update:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        pick.Velocity = m_velocity;
                        pick.Position = m_position;
                    });
                    break;
                case PickType.Delete:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        if (Terrain.ExtractContents(pick.Value) == ExperienceBlock.Index)
                        {
                            if (pick.GetPickPlayer.HasValue)
                            {
                                if (projectNet.FindSubsystem<SubsystemPlayers>().FindPlayerByClientId(pick.GetPickPlayer.Value, out ComponentPlayer player))
                                {
                                    player.ComponentLevel.NetAddExperience(pick.Count, true);
                                }
                            }
                        }
                        if (PlaySound) subsystemPickable.PlayPickableCollectedSound(pick);
                        subsystemPickable.m_pickables.Remove(pick);
                    });
                    break;
                case PickType.RequestSync:
                    flag = subsystemPickable.PickableAction(m_id, (pick) => {
                        netNode.QueuePackage(new PickablePackage(pick, PickType.Create));
                    });
                    if (!flag)
                    {
                        netNode.QueuePackage(new PickablePackage(m_id));
                    }
                    break;
                case PickType.SetFlyToPosition:
                    subsystemPickable.PickableAction(m_id, (pick) => {
                        pick.FlyToPosition = m_flyToPosition;
                    });
                    break;
            }
        }
    }
}
