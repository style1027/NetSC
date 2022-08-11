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

        public byte ID => (byte)PacketType.ComponentPlayer;
        public IClient To { get; set; }
        public IClient Except { get; set; }
        public ClientState RequireState => ClientState.Playing;
        public bool sendProjectNotLoaded => false;
        public IClient From { get; set; }

        public PlayerData m_playerData;
        public PlayerAction m_type;

        public int m_ActiveSlot;

        public Vector3 m_viewDirection;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public Vector2 LookOrder;
        public Vector2 LookAngles;
        public Vector2 ChildLookAngles;
        public int m_inventory_id;
        public bool m_hasLadder;
        public bool m_hasParentBody;
        public bool m_hasLocomotion;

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
                    m_hasParentBody = body != null;
                    m_viewDirection = player.GameWidget.ActiveCamera.ViewDirection;
                    if (m_hasParentBody)
                    {
                        m_hasLocomotion = body.Locomotion != null;
                        if (m_hasLocomotion) LookAngles = body.Locomotion.LookAngles;
                        ChildLookAngles = player.ComponentBody.Locomotion.LookAngles;
                        Position = body.Position;
                        Velocity = body.Velocity;
                        Rotation = body.Rotation;
                    }
                    else
                    {
                        m_hasLadder = player.ComponentLocomotion.LadderValue.HasValue;
                        LookAngles = player.ComponentLocomotion.LookAngles;
                        Position = player.ComponentBody.Position;
                        Velocity = player.ComponentBody.Velocity;
                        Rotation = player.ComponentBody.Rotation;
                        if (m_hasLadder) m_ladderValue = player.ComponentLocomotion.LadderValue.Value;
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
                    byte flag = 0;
                    if (m_hasParentBody) flag |= 1;
                    if (m_hasLocomotion) flag |= 2;
                    if (m_hasLadder) flag |= 4;
                    writer.Write(flag);
                    if (m_hasParentBody)
                    {
                        writer.WriteSmallVec2(ChildLookAngles);
                        if (m_hasLocomotion) writer.WriteSmallVec2(LookAngles);
                    }
                    else
                    {
                        writer.WriteSmallVec2(LookAngles);
                    }
                    writer.Write(Position);
                    writer.WriteSmallVec3(Velocity);
                    writer.WriteSmallQuaternion(Rotation);
                    if(m_hasLadder) writer.Write(m_ladderValue);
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
                    byte flag = reader.ReadByte();
                    if ((flag & 1) == 1) m_hasParentBody = true;
                    if ((flag >> 1) == 1) m_hasLocomotion = true;
                    if ((flag >> 2) == 1) m_hasLadder = true;

                    if (m_hasParentBody)
                    {
                        ChildLookAngles = reader.ReadSmallVec2();
                        if (m_hasLocomotion) LookAngles = reader.ReadSmallVec2();
                    }
                    else
                    {
                        LookAngles = reader.ReadSmallVec2();
                    }
                    Position = reader.ReadVector3();
                    Velocity = reader.ReadSmallVec3();
                    Rotation = reader.ReadSmallQuaternion();
                    if (m_hasLadder)
                    {
                        m_ladderValue = reader.ReadInt32();
                    }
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
                        if (m_hasParentBody )
                        {
                            if (player.ComponentBody.ParentBody != null)
                            {
                                var body = player.ComponentBody.ParentBody;
                                var loco = player.ComponentBody.Locomotion;
                                loco.LookAngles = LookAngles;
                                body.Position = Position;
                                body.Velocity = Velocity;
                                body.Rotation = Rotation;
                                player.ComponentBody.Locomotion.LookAngles = ChildLookAngles;
                            }
                        }
                        else
                        {
                            player.ComponentBody.Position = Position;
                            player.ComponentBody.Velocity = Velocity;
                            player.ComponentBody.Rotation = Rotation;
                            player.ComponentLocomotion.LookAngles = LookAngles;
                            if (m_hasLadder) player.ComponentLocomotion.LadderValue = m_ladderValue;
                            else player.ComponentLocomotion.LadderValue = null;
                        }
                    });
                    break;
                case PlayerAction.InteractEvent:
                    PlayerEvent((player) => {
#if DEBUG
                        Log.Information($"处理交互事件{m_interactEvent}");
#endif

                        player.interactEvents.Add(m_interactEvent);
                        player.NetInteract = m_netInteractRay;
                        player.NetPlaceRaycast = m_netInteractRaycast;
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.AimEvent:
                    PlayerEvent((player) => {
#if DEBUG
                        Log.Information($"处理瞄准事件{m_aimEvent}");
#endif
                        player.aimEvents.Add(m_aimEvent);
                        player.NetAim = m_netAimRay;
                        if (isServer)
                        {
                            Except = From;
                            netNode.QueuePackage(this);
                        }
                    });
                    break;
                case PlayerAction.DigEvent:
                    PlayerEvent((player) => {
#if DEBUG
                        Log.Information($"处理挖掘事件{m_digEvent}");
#endif
                        player.digEvents.Add(m_digEvent);
                        player.NetDigRaycast = m_netDigRaycast;
                        player.NetDigRay = m_netDigRay;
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
