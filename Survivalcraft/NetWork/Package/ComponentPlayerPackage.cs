using System;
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
            AddExperience,
            Drop,
            DragDrop,
            SyncStat
        }
        public enum ChangFlag :byte
        {
            HasParentBody = 1,
            HasLocomotion = 2,
            hasLadder = 4,
            PositionChange = 8,
            RoationChange = 16,
            VelocityChange = 32,
            LookAnglesChange = 64,
            ChildAnglesChange = 128,

        }
        public byte ID => (byte)PacketType.ComponentPlayer;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public ClientState RequireState => ClientState.Playing;
        public bool sendProjectNotLoaded => false;
        public IClient From { get; set; }

        public PlayerData m_playerData;
        public PlayerAction m_type;

        public int m_ActiveSlot;

        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector2 LookOrder;
        public Vector2 LookAngles;
        public Vector2 ChildLookAngles;
        public int m_inventory_id;
        public ChangFlag changFlag;

        public byte m_fromPlayerId;
        public ushort bodyId;
        public Vector3 m_hitPosition;
        public int m_count;
        public Vector3 m_hitDirection;

        public ComponentPlayer.InteractEvent m_interactEvent;
        public ComponentPlayer.AimEvent m_aimEvent;
        public ComponentPlayer.DigEvent m_digEvent;

        public TerrainRaycastResult? m_netInteractRaycast;
        public Ray3 m_netInteractRay;
        public Ray3? m_netAimRay;
        public TerrainRaycastResult? m_netDigRaycast;
        public Ray3? m_netDigRay;
        public int m_ladderValue;

        public bool m_isCreativeFly;
        public bool m_playSound;
        public TemplatesDatabase.ValuesDictionary m_stat;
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
                    var body = player.ComponentBody.ParentBody;
                    if (body != null) changFlag |= ChangFlag.HasParentBody;
                    if (changFlag.HasFlag(ChangFlag.HasParentBody))
                    {
                        if (body.Locomotion != null) changFlag |= ChangFlag.HasLocomotion;
                        if (changFlag.HasFlag(ChangFlag.HasLocomotion))
                        {
                            if (body.Locomotion.LookAnglesChange)
                            {
                                changFlag |= ChangFlag.LookAnglesChange;
                                LookAngles = body.Locomotion.LookAngles;
                                body.Locomotion.LookAnglesChange = false;
                            }
                        }
                        if (player.ComponentLocomotion.LookAnglesChange)
                        {
                            changFlag |= ChangFlag.ChildAnglesChange;
                            player.ComponentLocomotion.LookAnglesChange = false;
                            ChildLookAngles = player.ComponentLocomotion.LookAngles;
                        }
                        if (body.IsPositionChanged)
                        {
                            changFlag |= ChangFlag.PositionChange;
                            Position = body.Position;
                            body.IsPositionChanged = false;
                        }
                        if (body.VelocityChanged)
                        {
                            changFlag |= ChangFlag.VelocityChange;
                            Velocity = body.Velocity;
                            body.VelocityChanged = false;
                        }
                        if (body.IsRotationChanged)
                        {
                            changFlag |= ChangFlag.RoationChange;
                            Rotation = body.Rotation;
                            body.IsRotationChanged = false;
                        }
                    }
                    else
                    {
                        if (player.ComponentLocomotion.LadderValue.HasValue)
                        {
                            changFlag |= ChangFlag.hasLadder;
                            m_ladderValue = player.ComponentLocomotion.LadderValue.Value;
                        }
                        if (player.ComponentLocomotion.LookAnglesChange)
                        {
                            player.ComponentLocomotion.LookAnglesChange = false;
                            changFlag |= ChangFlag.LookAnglesChange;
                            LookAngles = player.ComponentLocomotion.LookAngles;
                        }
                        body = player.ComponentBody;
                        if (body.IsPositionChanged)
                        {
                            changFlag |= ChangFlag.PositionChange;
                            Position = body.Position;
                            body.IsPositionChanged = false;
                        }
                        if (body.VelocityChanged)
                        {
                            changFlag |= ChangFlag.VelocityChange;
                            Velocity = body.Velocity;
                            body.VelocityChanged = false;
                        }
                        if (body.IsRotationChanged)
                        {
                            changFlag |= ChangFlag.RoationChange;
                            Rotation = body.Rotation;
                            body.IsRotationChanged = false;
                        }
                    }
                    break;
                case PlayerAction.DigEvent:
                    m_digEvent = player.digEvent.digEvent;
                    m_netDigRay = player.digEvent.NetDigRay;
                    m_netDigRaycast = player.digEvent.NetDigRaycast;
                    break;
                case PlayerAction.AimEvent:
                    m_aimEvent = player.aimEvent.aimEvent;
                    m_netAimRay = player.aimEvent.NetAim;
                    break;
                case PlayerAction.InteractEvent:
                    m_interactEvent = player.interactEvent.interactEvent;
                    m_netInteractRay = player.interactEvent.NetInteractRay;
                    m_netInteractRaycast = player.interactEvent.NetPlaceRaycast;
                    break;
                case PlayerAction.CreativeFlyChange:
                    m_isCreativeFly = player.ComponentLocomotion.IsCreativeFlyEnabled;
                    break;
                case PlayerAction.SyncStat:
                    m_stat = new TemplatesDatabase.ValuesDictionary();
                    player.PlayerStats.Save(m_stat);
                    break;
            }
        }
        //Restart
        public ComponentPlayerPackage(PlayerData playerData, PlayerAction type)
        {
            m_type = type;
            m_playerData = playerData;
        }
        public ComponentPlayerPackage(PlayerData playerData, int count,bool playSound)
        {
            m_playerData = playerData;
            m_type = PlayerAction.AddExperience;
            m_count = count;
            m_playSound = playSound;
        }
        public ComponentPlayerPackage(PlayerData playerData, int inventory_id, int slotIndex, Vector3 postion, int count)
        {
            m_playerData = playerData;
            m_type = PlayerAction.DragDrop;
            m_inventory_id = inventory_id;
            m_ActiveSlot = slotIndex;
            m_hitPosition = postion;
            m_count = count;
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
            else writer.Write((byte)0);
            writer.WriteEnum(m_type);
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    writer.WriteEnum(changFlag);
                    if (changFlag.HasFlag(ChangFlag.HasParentBody))
                    {
                        if (changFlag.HasFlag(ChangFlag.HasLocomotion)) if (changFlag.HasFlag(ChangFlag.LookAnglesChange))
                            {
                                writer.Write(LookAngles);
                            }
                        if (changFlag.HasFlag(ChangFlag.ChildAnglesChange)) writer.Write(ChildLookAngles);
                    }
                    else
                    {
                        if (changFlag.HasFlag(ChangFlag.LookAnglesChange)) writer.Write(LookAngles);
                    }
                    if (changFlag.HasFlag(ChangFlag.PositionChange)) writer.Write(Position);
                    if (changFlag.HasFlag(ChangFlag.VelocityChange)) writer.Write(Velocity);
                    if (changFlag.HasFlag(ChangFlag.RoationChange)) writer.Write(Rotation);
                    if (changFlag.HasFlag(ChangFlag.hasLadder)) writer.Write(m_ladderValue);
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
                case PlayerAction.AddExperience:
                    writer.Write(m_count);
                    writer.Write(m_playSound);
                    break;
                case PlayerAction.DragDrop:
                    writer.Write(m_inventory_id);
                    writer.Write(m_ActiveSlot);
                    writer.Write(m_hitPosition);
                    writer.Write(m_count);
                    break;
                case PlayerAction.CreativeFlyChange:
                    writer.Write(m_isCreativeFly);
                    break;
                case PlayerAction.SyncStat:
                    writer.Write(m_stat);
                    break;
            }
        }
        public void ReadData(PackageStreamReader reader)
        {
            m_fromPlayerId = reader.ReadByte();
            m_type = reader.ReadEnum<PlayerAction>();
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    changFlag = reader.ReadEnum<ChangFlag>();
                    if (changFlag.HasFlag(ChangFlag.HasParentBody))
                    {
                        if (changFlag.HasFlag(ChangFlag.HasLocomotion)) if (changFlag.HasFlag(ChangFlag.LookAnglesChange))
                            {
                                LookAngles = reader.ReadVector2();
                            }
                        if (changFlag.HasFlag(ChangFlag.ChildAnglesChange)) ChildLookAngles = reader.ReadVector2();
                    }
                    else
                    {
                        if (changFlag.HasFlag(ChangFlag.LookAnglesChange)) LookAngles = reader.ReadVector2();
                    }
                    if (changFlag.HasFlag(ChangFlag.PositionChange)) Position = reader.ReadVector3();
                    if (changFlag.HasFlag(ChangFlag.VelocityChange)) Velocity = reader.ReadVector3();
                    if (changFlag.HasFlag(ChangFlag.RoationChange)) Rotation = reader.ReadQuaternion();
                    if (changFlag.HasFlag(ChangFlag.hasLadder)) m_ladderValue = reader.ReadInt32();
                    break;
                case PlayerAction.InteractEvent:
                    m_interactEvent = reader.ReadEnum<ComponentPlayer.InteractEvent>();
                    m_netInteractRay = reader.ReadRay3();
                    m_netInteractRaycast = reader.ReadTerrainRaycastResultNullable();
                    break;
                case PlayerAction.AimEvent:
                    m_aimEvent = reader.ReadEnum<ComponentPlayer.AimEvent>();
                    m_netAimRay = reader.ReadRay3Nullable();
                    break;
                case PlayerAction.DigEvent:
                    m_digEvent = reader.ReadEnum<ComponentPlayer.DigEvent>();
                    m_netDigRay = reader.ReadRay3Nullable();
                    m_netDigRaycast = reader.ReadTerrainRaycastResultNullable();
                    break;
                case PlayerAction.Hit:
                    bodyId = reader.ReadUInt16();
                    m_hitPosition = reader.ReadVector3();
                    m_hitDirection = reader.ReadVector3();
                    break;
                case PlayerAction.AddExperience:
                    m_count = reader.ReadInt32();
                    m_playSound = reader.ReadBoolean();
                    break;
                case PlayerAction.DragDrop:
                    m_inventory_id = reader.ReadInt32();
                    m_ActiveSlot = reader.ReadInt32();
                    m_hitPosition = reader.ReadVector3();
                    m_count = reader.ReadInt32();
                    break;
                case PlayerAction.CreativeFlyChange:
                    m_isCreativeFly = reader.ReadBoolean();
                    break;
                case PlayerAction.SyncStat:
                    m_stat = reader.ReadValuesDictionary();
                    break;
            }
        }
        public void PlayerEvent(Action<ComponentPlayer> action)
        {
            if (m_playerData != null && !m_playerData.IsMainPlayer && m_playerData.ComponentPlayer != null)
            {
                action?.Invoke(m_playerData.ComponentPlayer);
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            m_playerData = projectNet.FindSubsystem<SubsystemPlayers>().FindPlayerData((playerData) => { return playerData.ClientId.HasValue && playerData.ClientId.Value == m_fromPlayerId; });
            switch (m_type)
            {
                case PlayerAction.BodyUpdate:
                    PlayerEvent((player) => {
                        if (changFlag.HasFlag(ChangFlag.HasParentBody))
                        {
                            if (player.ComponentBody.ParentBody != null)
                            {
                                var body = player.ComponentBody.ParentBody;
                                if (changFlag.HasFlag(ChangFlag.HasLocomotion))
                                {
                                    if (changFlag.HasFlag(ChangFlag.LookAnglesChange))
                                    {
                                        var loco = body.Locomotion;
                                        loco.LookAngles = LookAngles;
                                    }
                                }
                                if (changFlag.HasFlag(ChangFlag.PositionChange)) body.Position = Position;
                                if (changFlag.HasFlag(ChangFlag.VelocityChange)) body.Velocity = Velocity;
                                if (changFlag.HasFlag(ChangFlag.RoationChange)) body.Rotation = Rotation;
                                if (changFlag.HasFlag(ChangFlag.ChildAnglesChange)) player.ComponentBody.Locomotion.LookAngles = ChildLookAngles;
                            }
                        }
                        else
                        {
                            var body = player.ComponentBody;
                            if (changFlag.HasFlag(ChangFlag.LookAnglesChange)) player.ComponentLocomotion.LookAngles = LookAngles;
                            if (changFlag.HasFlag(ChangFlag.PositionChange)) body.Position = Position;
                            if (changFlag.HasFlag(ChangFlag.VelocityChange)) body.Velocity = Velocity;
                            if (changFlag.HasFlag(ChangFlag.RoationChange)) body.Rotation = Rotation;
                            if (changFlag.HasFlag(ChangFlag.hasLadder)) player.ComponentLocomotion.LadderValue = m_ladderValue;
                            else player.ComponentLocomotion.LadderValue = null;
                        }
                    });
                    break;
                case PlayerAction.InteractEvent:
                    PlayerEvent((player) => {
                        player.AddInteractEvent(m_interactEvent, m_netInteractRay, m_netInteractRaycast);
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.AimEvent:
                    PlayerEvent((player) => {
                        player.AddAimEvent(m_aimEvent, m_netAimRay);
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.DigEvent:
                    PlayerEvent((player) => {
                        player.AddDigEvent(m_digEvent,m_netDigRay,m_netDigRaycast);
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.CreativeFlyChange:
                    PlayerEvent((player) => {
                        player.ComponentLocomotion.IsCreativeFlyEnabled = m_isCreativeFly;
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.Hit:
                    PlayerEvent((player) => {
                        projectNet.FindEntityById(bodyId, (entity) => {
                            var body = entity.FindComponent<ComponentBody>();
                            player.ComponentMiner.Hit(body, m_hitPosition, m_hitDirection);
                            if (isServer)
                            {
                                Except = From;
                                netNode.QueuePackage(this);
                            }
                        });
                    });
                    break;
                case PlayerAction.IntoPlaying:
                    PlayerEvent((player) => {
                        player.ComponentHealth.IsInvulnerable = false;
                    });
                    break;
                case PlayerAction.Restart:
                    PlayerEvent((player)=> {
                        player.PlayerData.readyToRestart = true;
                    });
                    break;
                case PlayerAction.AddExperience:
                    PlayerEvent((player) => {
                        player.ComponentLevel.NetAddExperience(m_count,m_playSound);
                    });
                    break;
                case PlayerAction.Drop:
                    PlayerEvent((player) => {
                        player.DoDrop();
                    });
                    break;
                case PlayerAction.DragDrop:
                    PlayerEvent((player) => {
                        projectNet.FindSubsystem<SubsystemInventories>().FindInventoryById(m_inventory_id,(i)=> {
                            player.ViewWidget.NetDragDrop(m_hitPosition, new InventoryDragData() { Inventory = i, SlotIndex = m_ActiveSlot }, m_count);
                        });
                    });
                    break;
                case PlayerAction.SyncStat:
                    PlayerEvent((player) => {
                        player.PlayerStats.Load(m_stat);
                    });
                    break;
            }

        }
    }
}
