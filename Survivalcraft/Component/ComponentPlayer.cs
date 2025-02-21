using Engine;
using GameEntitySystem;
using System.Collections.Generic;
using System.Linq;
using TemplatesDatabase;
using System;
using Game.NetWork;
using Game.NetWork.Packages;

namespace Game;

public class ComponentPlayer : ComponentCreature, IUpdateable
{
    public SubsystemGameInfo m_subsystemGameInfo;

    public SubsystemTime m_subsystemTime;

    public SubsystemAudio m_subsystemAudio;

    public SubsystemPickables m_subsystemPickables;

    public SubsystemTerrain m_subsystemTerrain;

    public bool m_aimHintIssued;

    public static string fName = "ComponentPlayer";

    public double m_lastActionTime;

    public bool m_speedOrderBlocked;

    public Ray3? m_aim;

    public bool m_isAimBlocked;

    public bool m_isDigBlocked;

    public PlayerData PlayerData
    {
        get;
        set;
    }

    public GameWidget GameWidget => PlayerData.GameWidget;

    public ContainerWidget GuiWidget => PlayerData.GameWidget.GuiWidget;

    public ViewWidget ViewWidget => PlayerData.GameWidget.ViewWidget;

    public ComponentGui ComponentGui
    {
        get;
        set;
    }

    public ComponentInput ComponentInput
    {
        get;
        set;
    }

    public ComponentBlockHighlight ComponentBlockHighlight
    {
        get;
        set;
    }

    public ComponentScreenOverlays ComponentScreenOverlays
    {
        get;
        set;
    }

    public ComponentAimingSights ComponentAimingSights
    {
        get;
        set;
    }

    public ComponentMiner ComponentMiner
    {
        get;
        set;
    }

    public ComponentRider ComponentRider
    {
        get;
        set;
    }

    public ComponentSleep ComponentSleep
    {
        get;
        set;
    }

    public ComponentVitalStats ComponentVitalStats
    {
        get;
        set;
    }

    public ComponentSickness ComponentSickness
    {
        get;
        set;
    }

    public ComponentFlu ComponentFlu
    {
        get;
        set;
    }

    public ComponentLevel ComponentLevel
    {
        get;
        set;
    }

    public ComponentClothing ComponentClothing
    {
        get;
        set;
    }

    public ComponentOuterClothingModel ComponentOuterClothingModel
    {
        get;
        set;
    }

    public UpdateOrder UpdateOrder => UpdateOrder.Default;

    public Guid PlayerGuid;

    public enum InteractEvent
    {
        None,
        Start,
        Place
    }

    public enum AimEvent
    {
        None,
        InProgress,
        Cancel,
        Complete
    }

    public enum DigEvent
    {
        None,
        Start,
        Cancel,
        End
    }

    public struct DigEventItem
    {
        public DigEvent digEvent;
        public Ray3? NetDigRay;
        public TerrainRaycastResult? NetDigRaycast;
    }

    public struct AimEventItem
    {
        public AimEvent aimEvent;
        public Ray3? NetAim;
    }

    public struct InteractEventItem
    {
        public InteractEvent interactEvent;
        public Ray3 NetInteractRay;
        public TerrainRaycastResult? NetPlaceRaycast;
    }


    public InteractEventItem interactEvent;

    public AimEventItem aimEvent;

    public DigEventItem digEvent;

    public InteractEventItem last_interactEvent;

    public AimEventItem last_aimEvent;

    public DigEventItem last_digEvent;

    public DragHostWidget m_dragHostWidget;

    public DragHostWidget DragHostWidget
    {
        get
        {
            if (m_dragHostWidget == null)
            {
                m_dragHostWidget = ((GameWidget != null) ? GameWidget.Children.Find<DragHostWidget>(throwIfNotFound: false) : null);
            }
            return m_dragHostWidget;
        }
    }

    public List<AimEventItem> aimEvents = new List<AimEventItem>();

    public List<DigEventItem> digEvents = new List<DigEventItem>();

    public List<InteractEventItem> interactEvents = new List<InteractEventItem>();

    public byte LastActiveSlot;

    public void AddDigEvent(DigEvent digEvent, Ray3? digRay, TerrainRaycastResult? raycastResult)
    {
        digEvents.Add(new DigEventItem() { digEvent = digEvent, NetDigRay = digRay, NetDigRaycast = raycastResult });
    }
    public void AddAimEvent(AimEvent aimEvent, Ray3? aimRay)
    {
        aimEvents.Add(new AimEventItem() { aimEvent = aimEvent, NetAim = aimRay});
    }
    public void AddInteractEvent(InteractEvent interactEvent, Ray3 digRay, TerrainRaycastResult? raycastResult)
    {
        interactEvents.Add(new InteractEventItem() { interactEvent = interactEvent, NetInteractRay = digRay, NetPlaceRaycast = raycastResult });
    }

    public void DoDrop()
    {
        IInventory inventory = ComponentMiner.Inventory;
        int slotValue = inventory.GetSlotValue(inventory.ActiveSlotIndex);
        int num3 = inventory.RemoveSlotItems(count: inventory.GetSlotCount(inventory.ActiveSlotIndex), slotIndex: inventory.ActiveSlotIndex);
        Vector3 value2 = 8f * Matrix.CreateFromQuaternion(base.ComponentCreatureModel.EyeRotation).Forward;
        if (slotValue != 0 && num3 != 0)
        {
            Vector3 position = ComponentBody.Position + new Vector3(0f, ComponentBody.BoxSize.Y * 0.66f, 0f) + 0.25f * ComponentBody.Matrix.Forward;
            m_subsystemPickables.AddPickable(slotValue, num3, position, value2, null);
        }
    }

    public void Update(float dt)
    {
        if (PlayerData.IsMainPlayer && LastActiveSlot != ComponentMiner.Inventory.ActiveSlotIndex)
        {
            LastActiveSlot = (byte)ComponentMiner.Inventory.ActiveSlotIndex;
            CommonLib.Net.QueuePackage(new ComponentInventoryPackage(ComponentMiner.Inventory, ComponentMiner.Inventory.ActiveSlotIndex));
        }
        PlayerInput playerInput = ComponentInput.PlayerInput;
        if (ComponentInput.IsControlledByTouch && m_aim.HasValue)
        {
            playerInput.Look = Vector2.Zero;
        }
        if (ComponentMiner.Inventory != null)
        {
            ComponentMiner.Inventory.ActiveSlotIndex += playerInput.ScrollInventory;
            if (playerInput.SelectInventorySlot.HasValue)
            {
                ComponentMiner.Inventory.ActiveSlotIndex = MathUtils.Clamp(playerInput.SelectInventorySlot.Value, 0, 9);
            }
        }
        ComponentSteedBehavior componentSteedBehavior = null;
        ComponentBoat componentBoat = null;
        ComponentMount mount = ComponentRider.Mount;
        if (mount != null)
        {
            componentSteedBehavior = mount.Entity.FindComponent<ComponentSteedBehavior>();
            componentBoat = mount.Entity.FindComponent<ComponentBoat>();
        }
        if (componentSteedBehavior != null)
        {
            if (playerInput.Move.Z > 0.5f && !m_speedOrderBlocked)
            {
                if (PlayerData.PlayerClass == PlayerClass.Male)
                {
                    m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellFast", 0.75f, 0f, base.ComponentBody.Position, 2f, autoDelay: false);
                }
                else
                {
                    m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellFast", 0.75f, 0f, base.ComponentBody.Position, 2f, autoDelay: false);
                }
                componentSteedBehavior.SpeedOrder = 1;
                m_speedOrderBlocked = true;
            }
            else if (playerInput.Move.Z < -0.5f && !m_speedOrderBlocked)
            {
                if (PlayerData.PlayerClass == PlayerClass.Male)
                {
                    m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellSlow", 0.75f, 0f, base.ComponentBody.Position, 2f, autoDelay: false);
                }
                else
                {
                    m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellSlow", 0.75f, 0f, base.ComponentBody.Position, 2f, autoDelay: false);
                }
                componentSteedBehavior.SpeedOrder = -1;
                m_speedOrderBlocked = true;
            }
            else if (MathUtils.Abs(playerInput.Move.Z) <= 0.25f)
            {
                m_speedOrderBlocked = false;
            }
            componentSteedBehavior.TurnOrder = playerInput.Move.X;
            componentSteedBehavior.JumpOrder = (playerInput.Jump ? 1 : 0);
            ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
        }
        else if (componentBoat != null)
        {
            componentBoat.TurnOrder = playerInput.Move.X;
            componentBoat.MoveOrder = playerInput.Move.Z;
            ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
            ComponentCreatureModel.RowLeftOrder = (playerInput.Move.X < -0.2f || playerInput.Move.Z > 0.2f);
            ComponentCreatureModel.RowRightOrder = (playerInput.Move.X > 0.2f || playerInput.Move.Z > 0.2f);
        }
        else
        {
            ComponentLocomotion.WalkOrder = (base.ComponentBody.IsSneaking ? (0.66f * new Vector2(playerInput.SneakMove.X, playerInput.SneakMove.Z)) : new Vector2(playerInput.Move.X, playerInput.Move.Z));
            ComponentLocomotion.FlyOrder = new Vector3(0f, playerInput.Move.Y, 0f);
            ComponentLocomotion.TurnOrder = playerInput.Look * new Vector2(1f, 0f);
            ComponentLocomotion.JumpOrder = MathUtils.Max(playerInput.Jump ? 1 : 0, base.ComponentLocomotion.JumpOrder);
        }
        ComponentLocomotion.LookOrder += playerInput.Look * (SettingsManager.FlipVerticalAxis ? new Vector2(0f, -1f) : new Vector2(0f, 1f));
        int num = Terrain.ExtractContents(ComponentMiner.ActiveBlockValue);
        Block block = BlocksManager.Blocks[num];

        if (Time.PeriodicEvent(0.1f, 0.0))
        {
            if (CommonLib.WorkType != WorkType.Client)
            {
                //服务器广播玩家数据
                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.BodyUpdate) { Except = PlayerData.Client });
            }
            else if (PlayerData.IsMainPlayer)
            {
                //客户端广播自己的数据
                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.BodyUpdate));
            }
        }


        #region 服务器处理Interact，Aim，Dig事件
        if (CommonLib.WorkType != WorkType.Local && !PlayerData.IsMainPlayer)
        {
            if (digEvents.Count > 0)
            {
                digEvent = digEvents[0];
                digEvents.RemoveAt(0);
            }
            if (digEvent.digEvent == DigEvent.Start)
            {
                if (digEvent.NetDigRay.HasValue)
                {
                    if (digEvent.NetDigRaycast.HasValue) ComponentMiner.Dig(digEvent.NetDigRaycast.Value);
                }
            }
            else if (digEvent.digEvent == DigEvent.Cancel)
            {
                digEvent = default;
                digEvent.NetDigRaycast = null;
                digEvent.NetDigRay = null;
                ComponentMiner.DigCellFace = null;
                ComponentMiner.m_digProgress = 0f;
            }
            else if (digEvent.digEvent == DigEvent.End)
            {
                if (digEvent.NetDigRay.HasValue)
                {
                    ComponentMiner.m_digProgress = 1f;
                    if (digEvent.NetDigRaycast.HasValue)
                    {
                        ComponentMiner.Dig(digEvent.NetDigRaycast.Value, true);
                    }
                }
                digEvent = default;
                digEvent.NetDigRaycast = null;
                digEvent.NetDigRay = null;
                ComponentMiner.DigCellFace = null;
            }

            if (aimEvents.Count > 0)
            {
                aimEvent = aimEvents[0];
                aimEvents.RemoveAt(0);
            }
            if (aimEvent.aimEvent == AimEvent.InProgress)
            {
                if (aimEvent.NetAim.HasValue) ComponentMiner.Aim(aimEvent.NetAim.Value, AimState.InProgress);
            }
            else if (aimEvent.aimEvent == AimEvent.Cancel)
            {
                if (aimEvent.NetAim.HasValue) ComponentMiner.Aim(aimEvent.NetAim.Value, AimState.Cancelled);
                aimEvent.NetAim = null;
                aimEvent = default;
            }
            else if (aimEvent.aimEvent == AimEvent.Complete)
            {
                if (aimEvent.NetAim.HasValue) ComponentMiner.Aim(aimEvent.NetAim.Value, AimState.Completed);
                m_isAimBlocked = false;
                aimEvent.NetAim = null;
                aimEvent = default;

            }

            if (interactEvents.Count > 0)
            {
                interactEvent = interactEvents[0];
                interactEvents.RemoveAt(0);
            }
            if (interactEvent.interactEvent == InteractEvent.Start)
            {
                if (!ComponentMiner.Use(interactEvent.NetInteractRay))
                {
                    if(interactEvent.NetPlaceRaycast.HasValue) ComponentMiner.Interact(interactEvent.NetPlaceRaycast.Value);
                }
                interactEvent = default;
            }
            else if (interactEvent.interactEvent == InteractEvent.Place)
            {
                if (interactEvent.NetPlaceRaycast.HasValue) ComponentMiner.Place(interactEvent.NetPlaceRaycast.Value);
                interactEvent = default;
            }

        }
        #endregion

        #region 本地处理Interact，Aim，Dig事件
        if (CommonLib.WorkType == WorkType.Local || (CommonLib.WorkType != WorkType.Local && PlayerData.IsMainPlayer))
        {
            digEvent = default;
            interactEvent = default;
            aimEvent = default;
            bool flag = false;
            if (playerInput.Interact.HasValue && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
            {
                interactEvent.interactEvent = InteractEvent.Start;
                interactEvent.NetInteractRay = playerInput.Interact.Value;
                if (!ComponentMiner.Use(interactEvent.NetInteractRay))
                {
                    TerrainRaycastResult? terrainRaycastResult = ComponentMiner.Raycast<TerrainRaycastResult>(playerInput.Interact.Value, RaycastMode.Interaction);
                    if (terrainRaycastResult.HasValue)
                    {
                        interactEvent.NetPlaceRaycast = terrainRaycastResult.Value;
                        if (!ComponentMiner.Interact(terrainRaycastResult.Value))
                        {
                            interactEvent.interactEvent = InteractEvent.Place;
                            if (ComponentMiner.Place(terrainRaycastResult.Value))
                            {
                                m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
                                flag = true;
                                m_isAimBlocked = true;
                            }
                        }
                        else
                        {
                            m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
                            flag = true;
                            m_isAimBlocked = true;
                        }
                    }
                }
                else
                {
                    m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
                    flag = true;
                    m_isAimBlocked = true;
                }
            }
            float num2 = (m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative) ? 0.1f : 1.4f;
            if (playerInput.Aim.HasValue && block.IsAimable && m_subsystemTime.GameTime - m_lastActionTime > (double)num2)
            {
                if (!m_isAimBlocked)
                {
                    Ray3 value = playerInput.Aim.Value;
                    Vector3 vector = GameWidget.ActiveCamera.WorldToScreen(value.Position + value.Direction, Matrix.Identity);
                    Point2 size = Window.Size;
                    if (ComponentInput.IsControlledByVr || (vector.X >= (float)size.X * 0.02f && vector.X < (float)size.X * 0.98f && vector.Y >= (float)size.Y * 0.02f && vector.Y < (float)size.Y * 0.98f))
                    {
                        m_aim = value;
                        aimEvent.aimEvent = AimEvent.InProgress;
                        aimEvent.NetAim = value;
                        if (ComponentMiner.Aim(value, AimState.InProgress))
                        {
                            aimEvent.aimEvent = AimEvent.Cancel;
                            ComponentMiner.Aim(m_aim.Value, AimState.Cancelled);
                            m_aim = null;
                            m_isAimBlocked = true;
                        }
                        else if (!m_aimHintIssued && Time.PeriodicEvent(1.0, 0.0))
                        {
                            Time.QueueTimeDelayedExecution(Time.RealTime + 3.0, delegate
                            {
                                if (!m_aimHintIssued && m_aim.HasValue && !base.ComponentBody.IsSneaking)
                                {
                                    m_aimHintIssued = true;
                                    ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 1), Color.White, blinking: true, playNotificationSound: true);
                                }
                            });
                        }
                    }
                    else if (m_aim.HasValue)
                    {
                        aimEvent.NetAim = m_aim;
                        aimEvent.aimEvent = AimEvent.Cancel;
                        ComponentMiner.Aim(m_aim.Value, AimState.Cancelled);
                        m_aim = null;
                        m_isAimBlocked = true;
                    }
                }
            }
            else
            {
                m_isAimBlocked = false;
                if (m_aim.HasValue)
                {
                    aimEvent.NetAim = m_aim;
                    aimEvent.aimEvent = AimEvent.Complete;
                    ComponentMiner.Aim(m_aim.Value, AimState.Completed);
                    m_aim = null;
                    m_lastActionTime = m_subsystemTime.GameTime;
                }
            }
            flag |= m_aim.HasValue;

            if (playerInput.Dig.HasValue && !flag && !m_isDigBlocked && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
            {
                TerrainRaycastResult? terrainRaycastResult2 = ComponentMiner.Raycast<TerrainRaycastResult>(playerInput.Dig.Value, RaycastMode.Digging);
                digEvent.digEvent = DigEvent.Start;
                digEvent.NetDigRay = playerInput.Dig;
                digEvent.NetDigRaycast = terrainRaycastResult2;
                if (terrainRaycastResult2.HasValue)
                {
                    if (ComponentMiner.Dig(terrainRaycastResult2.Value))
                    {
                        digEvent.digEvent = DigEvent.End;
                        m_lastActionTime = m_subsystemTime.GameTime;
                        m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
                    }
                }
            }
            if (last_digEvent.digEvent == DigEvent.Start && digEvent.digEvent == DigEvent.None) digEvent.digEvent = DigEvent.Cancel;

            #region 玩家攻击事件
            if (playerInput.Hit.HasValue && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
            {
                BodyRaycastResult? bodyRaycastResult = ComponentMiner.Raycast<BodyRaycastResult>(playerInput.Hit.Value, RaycastMode.Interaction);
                if (bodyRaycastResult.HasValue)
                {
                    flag = true;
                    m_isDigBlocked = true;
                    if (Vector3.Distance(bodyRaycastResult.Value.HitPoint(), base.ComponentCreatureModel.EyePosition) <= 2f)
                    {
                        Vector3 hitPosition = bodyRaycastResult.Value.HitPoint();
                        Vector3 hitDirection = playerInput.Hit.Value.Direction;
                        ComponentMiner.Hit(bodyRaycastResult.Value.ComponentBody, hitPosition, hitDirection);
                        if (CommonLib.WorkType == WorkType.Client)
                        {
                            CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, bodyRaycastResult.Value.ComponentBody, hitPosition, hitDirection));
                        }
                    }
                }
            }
            #endregion
            if (!playerInput.Dig.HasValue)
            {
                m_isDigBlocked = false;
            }
            if (playerInput.Drop && ComponentMiner.Inventory != null)
            {
                if (CommonLib.WorkType != WorkType.Client)
                {
                    DoDrop();
                }
                else
                {
                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.Drop));
                }
            }
            if (last_digEvent.digEvent != digEvent.digEvent || ComponentMiner.DigFaceChange)
            {
                ComponentMiner.DigFaceChange = false;
                last_digEvent = digEvent;
                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.DigEvent));
            }
            if (last_interactEvent.interactEvent != interactEvent.interactEvent)
            {
                last_interactEvent = interactEvent;
                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.InteractEvent));
            }

            if (last_aimEvent.aimEvent != aimEvent.aimEvent)
            {
                last_aimEvent = aimEvent;
                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(this, ComponentPlayerPackage.PlayerAction.AimEvent));
            }

            if (!playerInput.PickBlockType.HasValue || flag)
            {
                return;
            }
            ComponentCreativeInventory componentCreativeInventory = ComponentMiner.Inventory as ComponentCreativeInventory;
            if (componentCreativeInventory == null)
            {
                return;
            }
            TerrainRaycastResult? terrainRaycastResult3 = ComponentMiner.Raycast<TerrainRaycastResult>(playerInput.PickBlockType.Value, RaycastMode.Digging, raycastTerrain: true, raycastBodies: false, raycastMovingBlocks: false);
            if (!terrainRaycastResult3.HasValue)
            {
                return;
            }
            int value3 = terrainRaycastResult3.Value.Value;
            value3 = Terrain.ReplaceLight(value3, 0);
            int num4 = Terrain.ExtractContents(value3);
            Block block2 = BlocksManager.Blocks[num4];
            int num5 = 0;
            IEnumerable<int> creativeValues = block2.GetCreativeValues();
            if (block2.GetCreativeValues().Contains(value3))
            {
                num5 = value3;
            }
            if (num5 == 0 && !block2.IsNonDuplicable)
            {
                List<BlockDropValue> list = new List<BlockDropValue>();
                block2.GetDropValues(m_subsystemTerrain, value3, 0, int.MaxValue, list, out bool _);
                if (list.Count > 0 && list[0].Count > 0)
                {
                    num5 = list[0].Value;
                }
            }
            if (num5 == 0)
            {
                num5 = creativeValues.FirstOrDefault();
            }
            if (num5 == 0)
            {
                return;
            }
            int num6 = -1;
            for (int i = 0; i < 10; i++)
            {
                if (componentCreativeInventory.GetSlotCapacity(i, num5) > 0 && componentCreativeInventory.GetSlotCount(i) > 0 && componentCreativeInventory.GetSlotValue(i) == num5)
                {
                    num6 = i;
                    break;
                }
            }
            if (num6 < 0)
            {
                for (int j = 0; j < 10; j++)
                {
                    if (componentCreativeInventory.GetSlotCapacity(j, num5) > 0 && (componentCreativeInventory.GetSlotCount(j) == 0 || componentCreativeInventory.GetSlotValue(j) == 0))
                    {
                        num6 = j;
                        break;
                    }
                }
            }
            if (num6 < 0)
            {
                num6 = componentCreativeInventory.ActiveSlotIndex;
            }
            componentCreativeInventory.RemoveSlotItems(num6, int.MaxValue);
            componentCreativeInventory.AddSlotItems(num6, num5, 1);
            componentCreativeInventory.ActiveSlotIndex = num6;
            ComponentGui.DisplaySmallMessage(block2.GetDisplayName(m_subsystemTerrain, value3), Color.White, blinking: false, playNotificationSound: false);
            m_subsystemAudio.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f, 0f);

        }
        #endregion            
    }

    public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
    {
        base.Load(valuesDictionary, idToEntityMap);
        m_subsystemGameInfo = base.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
        m_subsystemTime = base.Project.FindSubsystem<SubsystemTime>(throwOnError: true);
        m_subsystemAudio = base.Project.FindSubsystem<SubsystemAudio>(throwOnError: true);
        m_subsystemPickables = base.Project.FindSubsystem<SubsystemPickables>(throwOnError: true);
        m_subsystemTerrain = base.Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
        ComponentGui = base.Entity.FindComponent<ComponentGui>(throwOnError: true);
        ComponentInput = base.Entity.FindComponent<ComponentInput>(throwOnError: true);
        ComponentScreenOverlays = base.Entity.FindComponent<ComponentScreenOverlays>(throwOnError: true);
        ComponentBlockHighlight = base.Entity.FindComponent<ComponentBlockHighlight>(throwOnError: true);
        ComponentAimingSights = base.Entity.FindComponent<ComponentAimingSights>(throwOnError: true);
        ComponentMiner = base.Entity.FindComponent<ComponentMiner>(throwOnError: true);
        ComponentRider = base.Entity.FindComponent<ComponentRider>(throwOnError: true);
        ComponentSleep = base.Entity.FindComponent<ComponentSleep>(throwOnError: true);
        ComponentVitalStats = base.Entity.FindComponent<ComponentVitalStats>(throwOnError: true);
        ComponentSickness = base.Entity.FindComponent<ComponentSickness>(throwOnError: true);
        ComponentFlu = base.Entity.FindComponent<ComponentFlu>(throwOnError: true);
        ComponentLevel = base.Entity.FindComponent<ComponentLevel>(throwOnError: true);
        ComponentClothing = base.Entity.FindComponent<ComponentClothing>(throwOnError: true);
        ComponentOuterClothingModel = base.Entity.FindComponent<ComponentOuterClothingModel>(throwOnError: true);            
        int playerIndex = valuesDictionary.GetValue<int>("PlayerIndex");
        PlayerGuid = valuesDictionary.GetValue("PlayerGuid", CommonLib.Net.Self.GUID);
        SubsystemPlayers subsystemPlayers = Project.FindSubsystem<SubsystemPlayers>();
        PlayerData = subsystemPlayers.PlayersData.Find((PlayerData d) => d.PlayerGUID == PlayerGuid);
        if (PlayerData == null)
        {
            throw new Exception($"Player data not found for guid {PlayerGuid}");
            //subsystemPlayers.MakePlayerOnline(PlayerGuid, out Game.PlayerData playerData, out Entity entity);
            //if (playerData == null)
            //{
            //    throw new Exception($"Player data not found for guid {PlayerGuid}");
            //}
            //PlayerData = playerData;
        }
    }

    public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
    {
        base.Save(valuesDictionary, entityToIdMap);
        valuesDictionary.SetValue("PlayerIndex", PlayerData.PlayerIndex);
        valuesDictionary.SetValue("PlayerGuid", PlayerData.PlayerGUID);

    }
}
