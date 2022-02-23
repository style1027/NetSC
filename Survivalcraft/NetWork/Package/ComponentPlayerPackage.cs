using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork.Packages
{
    public class ComponentPlayerPackage : IPackage
    {
        public enum PlayerAction
        {
            BodyUpdate,
            InteractEvent,
            AimEvent,
            DigEvent,
            Hit,
            CreativeFlyChange
        }

        public byte ID => (byte)PacketType.ComponentPlayer;

        public ComponentPlayer m_player;

        public PlayerAction m_type;

        public int m_ActiveSlot;

        public ComponentPlayerPackage()
        {

        }
        public ComponentPlayerPackage(ComponentPlayer player, PlayerAction type)
        {
            m_type = type;
            m_player = player;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_player.PlayerData.Client.ID);
            writer.WriteEnum<PlayerAction>(m_type);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    writer.Write(m_player.ComponentBody.Position);
                    writer.Write(m_player.ComponentBody.Velocity);
                    writer.Write(m_player.ComponentBody.Rotation);
                    break;
                case PlayerAction.InteractEvent:
                    writer.WriteEnum<ComponentPlayer.InteractEvent>(m_player.interactEvent);
                    writer.Write(m_player.NetInteract);
                    writer.Write(m_player.NetPlaceRaycast);
                    break;
                case PlayerAction.AimEvent:
                    writer.WriteEnum<ComponentPlayer.AimEvent>(m_player.aimEvent);
                    writer.Write(m_player.NetAim);
                    break;
                case PlayerAction.DigEvent:
                    writer.WriteEnum<ComponentPlayer.DigEvent>(m_player.digEvent);
                    writer.Write(m_player.NetDigRay);
                    writer.Write(m_player.NetDigRaycast);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            byte clientId = reader.ReadByte();
            m_type = reader.ReadEnum<PlayerAction>();
            reader.Project.FindSubsystem<SubsystemPlayers>().FindPlayerByClientId(clientId, out m_player);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    var Position = reader.ReadVector3();
                    var Velocity = reader.ReadVector3();
                    var Rotation = reader.ReadQuaternion();
                    PlayerEvent(m_player, (player) => {
                        player.ComponentBody.Position = Position;
                        player.ComponentBody.Velocity = Velocity;
                        player.ComponentBody.Rotation = Rotation;
                    });
                    break;
                case PlayerAction.InteractEvent:
                    ComponentPlayer.InteractEvent interactEvent = reader.ReadEnum<ComponentPlayer.InteractEvent>();
                    var interact = reader.ReadRay3();
                    var raycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent(m_player, (player) => {
                        m_player.interactEvent = interactEvent;
                        m_player.NetInteract = interact;
                        m_player.NetPlaceRaycast = raycast;
                    });
                    break;
                case PlayerAction.AimEvent:
                    var aimEvent = reader.ReadEnum<ComponentPlayer.AimEvent>();
                    var aim = reader.ReadRay3Nullable();
                    PlayerEvent(m_player, (player) => {
                        m_player.aimEvent = aimEvent;
                        m_player.NetAim = aim;
                    });
                    break;
                case PlayerAction.DigEvent:
                    var digEvent = reader.ReadEnum<ComponentPlayer.DigEvent>();
                    Engine.Ray3? dig = null;
                    TerrainRaycastResult? terrainRaycast = null;
                    dig = reader.ReadRay3Nullable();
                    terrainRaycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent(m_player, (player) => {
                        m_player.digEvent = digEvent;
                        m_player.NetDigRay = dig;
                        m_player.NetDigRaycast = terrainRaycast;
                    });
                    break;
                case PlayerAction.CreativeFlyChange:
                    PlayerEvent(m_player, (player) => {
                        m_player.ComponentLocomotion.IsCreativeFlyEnabled = !m_player.ComponentLocomotion.IsCreativeFlyEnabled;
                    });
                    break;
            }
        }
        public void PlayerEvent(ComponentPlayer player, Action<ComponentPlayer> action)
        {
            if (m_player != null && !m_player.PlayerData.IsMainPlayer)
            {
                action?.Invoke(m_player);
            }
        }
    }
}
