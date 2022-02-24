using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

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
            CreativeFlyChange,
            IntoPlaying,
            Restart
        }

        public byte ID => (byte)PacketType.ComponentPlayer;
        public Client To { get; set; }
        public Client Except { get; set; }

        public PlayerData m_playerData;
        public PlayerAction m_type;

        public int m_ActiveSlot;

        public ushort bodyId;
        public Vector3 m_hitPosition;
        public Vector3 m_hitDirection;

        public ComponentPlayerPackage()
        {

        }
        public ComponentPlayerPackage(ComponentPlayer player, PlayerAction type)
        {
            m_type = type;
            m_playerData = player.PlayerData;
        }
        public ComponentPlayerPackage(PlayerData playerData, PlayerAction type)
        {
            m_type = type;
            m_playerData = playerData;
        }

        public ComponentPlayerPackage(ComponentPlayer player, ComponentBody body, Vector3 hitPosition, Vector3 hitDirection)
        {
            m_playerData = player.PlayerData;
            bodyId = body.Entity.EntityId;
            m_hitPosition = hitPosition;
            m_hitDirection = hitDirection;
            m_type = PlayerAction.Hit;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_playerData.ClientId.Value);
            writer.WriteEnum<PlayerAction>(m_type);
            var m_player = m_playerData.ComponentPlayer;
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
                case PlayerAction.Hit:
                    writer.Write(bodyId);
                    writer.Write(m_hitPosition);
                    writer.Write(m_hitDirection);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            byte clientId = reader.ReadByte();
            m_type = reader.ReadEnum<PlayerAction>();
            m_playerData = reader.Project.FindSubsystem<SubsystemPlayers>().FindPlayerData((playerData) => { return playerData.ClientId.HasValue && playerData.ClientId.Value == clientId; });
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    var Position = reader.ReadVector3();
                    var Velocity = reader.ReadVector3();
                    var Rotation = reader.ReadQuaternion();
                    PlayerEvent((player) => {
                        player.ComponentBody.Position = Position;
                        player.ComponentBody.Velocity = Velocity;
                        player.ComponentBody.Rotation = Rotation;
                    });
                    break;
                case PlayerAction.InteractEvent:
                    ComponentPlayer.InteractEvent interactEvent = reader.ReadEnum<ComponentPlayer.InteractEvent>();
                    var interact = reader.ReadRay3();
                    var raycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent((player) => {
                        player.interactEvent = interactEvent;
                        player.NetInteract = interact;
                        player.NetPlaceRaycast = raycast;
                    });
                    break;
                case PlayerAction.AimEvent:
                    var aimEvent = reader.ReadEnum<ComponentPlayer.AimEvent>();
                    var aim = reader.ReadRay3Nullable();
                    PlayerEvent((player) => {
                        player.aimEvent = aimEvent;
                        player.NetAim = aim;
                    });
                    break;
                case PlayerAction.DigEvent:
                    var digEvent = reader.ReadEnum<ComponentPlayer.DigEvent>();
                    Engine.Ray3? dig = null;
                    TerrainRaycastResult? terrainRaycast = null;
                    dig = reader.ReadRay3Nullable();
                    terrainRaycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent((player) => {
                        player.digEvent = digEvent;
                        player.NetDigRay = dig;
                        player.NetDigRaycast = terrainRaycast;
                    });
                    break;
                case PlayerAction.CreativeFlyChange:
                    PlayerEvent((player) => {
                        player.ComponentLocomotion.IsCreativeFlyEnabled = !player.ComponentLocomotion.IsCreativeFlyEnabled;
                    });
                    break;
                case PlayerAction.Hit:
                    bodyId = reader.ReadUInt16();
                    PlayerEvent((player) => {
                        reader.Project.FindEntityById(bodyId, (entity) => {
                            var body = entity.FindComponent<ComponentBody>();
                            player.ComponentMiner.Hit(body, m_hitPosition, m_hitDirection);
                        });
                    });
                    break;
                case PlayerAction.IntoPlaying:
                    PlayerEvent((player)=> {
                        player.ComponentHealth.IsInvulnerable = false;
                    });
                    break;
                case PlayerAction.Restart:
                    if (m_playerData != null) m_playerData.readyToRestart = true;
                    break;
            }
        }
        public void PlayerEvent(Action<ComponentPlayer> action)
        {
            if (m_playerData != null && !m_playerData.IsMainPlayer)
            {
                action?.Invoke(m_playerData.ComponentPlayer);
            }
        }
    }
}
