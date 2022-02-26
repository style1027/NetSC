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
            Restart,
            PlayerStat
        }

        public byte ID => (byte)PacketType.ComponentPlayer;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client.State RequireState => Client.State.Playing;

        public PlayerData m_playerData;
        public PlayerAction m_type;

        public int m_ActiveSlot;

        public Vector3 Position = default;
        public Vector3 Velocity = default;
        public Quaternion Rotation = default;
        public Vector2 LookOrder;
        public Vector2 LookAngles;

        public bool m_hasParentBody;
        public bool m_hasLocomotion;

        public ushort bodyId;
        public Vector3 m_hitPosition;
        public Vector3 m_hitDirection;

        public ComponentPlayer.InteractEvent m_interactEvent;
        public ComponentPlayer.AimEvent m_aimEvent;
        public ComponentPlayer.DigEvent m_digEvent;

        public TerrainRaycastResult? m_netInteractRaycast;
        public Ray3 m_netInteractRay;
        public Ray3? m_netAimRay;
        public TerrainRaycastResult? m_netDigRaycast;
        public Ray3? m_netDigRay;

        public float m_level;

        public ComponentPlayerPackage()
        {

        }
        public ComponentPlayerPackage(ComponentPlayer player, PlayerAction type)
        {
            m_type = type;
            m_playerData = player.PlayerData;
            switch (type)
            {
                case PlayerAction.BodyUpdate:
                    m_hasParentBody = player.ComponentBody.ParentBody != null;
                    if (m_hasParentBody)
                    {
                        var body = player.ComponentBody.ParentBody;
                        var loco = player.Entity.FindComponent<ComponentLocomotion>();
                        LookAngles = loco.LookAngles;
                        LookOrder = loco.LookOrder;
                        Position = body.Position;
                        Velocity = body.Velocity;
                        Rotation = body.Rotation;
                    }
                    else
                    {
                        Position = player.ComponentBody.Position;
                        Velocity = player.ComponentBody.Velocity;
                        Rotation = player.ComponentBody.Rotation;
                    }
                    break;
                case PlayerAction.DigEvent:
                    m_digEvent = player.digEvent;
                    m_netDigRay = player.NetDigRay;
                    m_netDigRaycast = player.NetDigRaycast;
                    break;
                case PlayerAction.AimEvent:
                    m_aimEvent = player.aimEvent;
                    m_netAimRay = player.NetAim;
                    break;
                case PlayerAction.InteractEvent:
                    m_interactEvent = player.interactEvent;
                    m_netInteractRay = player.NetInteract;
                    m_netInteractRaycast = player.NetPlaceRaycast;
                    break;
                case PlayerAction.PlayerStat:
                    m_level = m_playerData.Level;
                    break;
            }
        }
        //Restart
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
            if (m_playerData.ClientId.HasValue)
            {
                writer.Write(m_playerData.ClientId.Value);
            }
            else writer.Write(0);
            writer.WriteEnum(m_type);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    writer.Write(m_hasParentBody);
                    if (m_hasParentBody)
                    {
                        writer.Write(LookAngles);
                        writer.Write(LookOrder);
                    }
                    writer.Write(Position);
                    writer.Write(Velocity);
                    writer.Write(Rotation);
                    break;
                case PlayerAction.InteractEvent:
                    writer.WriteEnum(m_interactEvent);
                    writer.Write(m_netInteractRay);
                    writer.Write(m_netInteractRaycast);
                    break;
                case PlayerAction.AimEvent:
                    writer.WriteEnum(m_aimEvent);
                    writer.Write(m_netAimRay);
                    break;
                case PlayerAction.DigEvent:
                    writer.WriteEnum(m_digEvent);
                    writer.Write(m_netDigRay);
                    writer.Write(m_netDigRaycast);
                    break;
                case PlayerAction.Hit:
                    writer.Write(bodyId);
                    writer.Write(m_hitPosition);
                    writer.Write(m_hitDirection);
                    break;
                case PlayerAction.PlayerStat:
                    writer.Write(m_level);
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
                    m_hasParentBody = reader.ReadBoolean();
                    if (m_hasParentBody)
                    {
                        LookAngles = reader.ReadVector2();
                        LookOrder = reader.ReadVector2();
                    }
                    Position = reader.ReadVector3();
                    Velocity = reader.ReadVector3();
                    Rotation = reader.ReadQuaternion();
                    PlayerEvent((player) => {
                        if (m_hasParentBody && player.ComponentBody.ParentBody != null)
                        {
                            var body = player.ComponentBody.ParentBody;
                            var loco = player.Entity.FindComponent<ComponentLocomotion>();
                            loco.m_lookAngles = LookAngles;
                            loco.m_lookOrder = LookOrder;
                            body.Position = Position;
                            body.Velocity = Velocity;
                            body.Rotation = Rotation;
                        }
                        else
                        {
                            player.ComponentBody.Position = Position;
                            player.ComponentBody.Velocity = Velocity;
                            player.ComponentBody.Rotation = Rotation;
                        }
                    });
                    break;
                case PlayerAction.InteractEvent:
                    m_interactEvent = reader.ReadEnum<ComponentPlayer.InteractEvent>();
                    m_netInteractRay = reader.ReadRay3();
                    m_netInteractRaycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent((player) => {
                        player.interactEvents.Add(m_interactEvent);
                        player.NetInteract = m_netInteractRay;
                        player.NetPlaceRaycast = m_netInteractRaycast;
                    });
                    break;
                case PlayerAction.AimEvent:
                    m_aimEvent = reader.ReadEnum<ComponentPlayer.AimEvent>();
                    m_netAimRay = reader.ReadRay3Nullable();
                    PlayerEvent((player) => {
                        player.aimEvents.Add(m_aimEvent);
                        player.NetAim = m_netAimRay;
                    });
                    break;
                case PlayerAction.DigEvent:
                    m_digEvent = reader.ReadEnum<ComponentPlayer.DigEvent>();
                    m_netDigRay = reader.ReadRay3Nullable();
                    m_netDigRaycast = reader.ReadTerrainRaycastResultNullable();
                    PlayerEvent((player) => {
                        player.digEvents.Add(m_digEvent);
                        player.NetDigRaycast = m_netDigRaycast;
                        player.NetDigRay = m_netDigRay;
                    });
                    break;
                case PlayerAction.CreativeFlyChange:
                    PlayerEvent((player) => {
                        player.ComponentLocomotion.IsCreativeFlyEnabled = !player.ComponentLocomotion.IsCreativeFlyEnabled;
                    });
                    break;
                case PlayerAction.Hit:
                    bodyId = reader.ReadUInt16();
                    m_hitPosition = reader.ReadVector3();
                    m_hitDirection = reader.ReadVector3();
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
                case PlayerAction.PlayerStat:
                    m_level = reader.ReadSingle();
                    if (m_playerData != null) m_playerData.Level = m_level;
                    break;
            }
        }
        public void PlayerEvent(Action<ComponentPlayer> action)
        {
            if (m_playerData != null && !m_playerData.IsMainPlayer &&m_playerData.ComponentPlayer!=null)
            {
                action?.Invoke(m_playerData.ComponentPlayer);
            }
        }
    }
}
