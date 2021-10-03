using Engine;
using Game.NetWork;
using GameEntitySystem;
using System.Collections.Generic;
using System.Linq;
using System;
using TemplatesDatabase;

namespace Game
{
	public class ComponentPlayer : ComponentCreature, IUpdateable
	{
		public const float NetUpdateFrequency = 0.1f;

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

		public Guid Guid;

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

		private (InteractType, Ray3) pendingInteract;

		private int endDigValue;

		private Point3? endDigCell;

		private Point2 endDigChunk;

		public UpdateOrder UpdateOrder => UpdateOrder.Default;

		public void RecieveAimAxisAngle(Package p)
        {
			var r = p.Reader;
			if (r.EndOfData)
            {
				ComponentCreatureModel.AimHandAngleOrder = 0;
				ComponentCreatureModel.InHandItemOffsetOrder = Vector3.Zero;
				ComponentCreatureModel.InHandItemRotationOrder = Vector3.Zero;
			}
			else
            {
				ComponentCreatureModel.AimHandAngleOrder = r.GetFloat();
				ComponentCreatureModel.InHandItemOffsetOrder = r.GetVector3();
				ComponentCreatureModel.InHandItemRotationOrder = r.GetVector3();
			}
        }

		public void RecieveInteract(Package p)
		{
			pendingInteract.Item1 = (InteractType)p.Reader.GetByte();
			if ((pendingInteract.Item1 & (InteractType.Interact | InteractType.Hit | InteractType.Aim | InteractType.Dig | InteractType.EndAim)) != 0)
			{
				pendingInteract.Item2 = p.Reader.GetRay3();
				if (pendingInteract.Item1.HasFlag(InteractType.Dig | InteractType.EndDig))
                {
					endDigValue = p.Reader.GetInt();
					endDigChunk = p.Reader.GetPoint2();
                }
			}
		}

		public void ResetInteract(InteractType type)
        {
			pendingInteract.Item1 &= ~type;
			if (type.HasFlag(InteractType.Dig))
            {
				ComponentMiner.DigCellFace = null;
			}
		}

		public void Update(float dt)
		{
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
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellFast", 0.75f, 0f, ComponentBody.Position, 2f, autoDelay: false);
					}
					else
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellFast", 0.75f, 0f, ComponentBody.Position, 2f, autoDelay: false);
					}
					componentSteedBehavior.SpeedOrder = 1;
					m_speedOrderBlocked = true;
				}
				else if (playerInput.Move.Z < -0.5f && !m_speedOrderBlocked)
				{
					if (PlayerData.PlayerClass == PlayerClass.Male)
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellSlow", 0.75f, 0f, ComponentBody.Position, 2f, autoDelay: false);
					}
					else
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellSlow", 0.75f, 0f, ComponentBody.Position, 2f, autoDelay: false);
					}
					componentSteedBehavior.SpeedOrder = -1;
					m_speedOrderBlocked = true;
				}
				else if (MathUtils.Abs(playerInput.Move.Z) <= 0.25f)
				{
					m_speedOrderBlocked = false;
				}
				componentSteedBehavior.TurnOrder = playerInput.Move.X;
				componentSteedBehavior.JumpOrder = playerInput.Jump ? 1 : 0;
                ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
			}
			else if (componentBoat != null)
			{
				componentBoat.TurnOrder = playerInput.Move.X;
				componentBoat.MoveOrder = playerInput.Move.Z;
                ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
                ComponentCreatureModel.RowLeftOrder = playerInput.Move.X < -0.2f || playerInput.Move.Z > 0.2f;
                ComponentCreatureModel.RowRightOrder = playerInput.Move.X > 0.2f || playerInput.Move.Z > 0.2f;
			}
			else
			{
                ComponentLocomotion.WalkOrder = ComponentBody.IsSneaking ? (0.66f * new Vector2(playerInput.SneakMove.X, playerInput.SneakMove.Z)) : new Vector2(playerInput.Move.X, playerInput.Move.Z);
                ComponentLocomotion.FlyOrder = new Vector3(0f, playerInput.Move.Y, 0f);
                ComponentLocomotion.TurnOrder = playerInput.Look * new Vector2(1f, 0f);
                ComponentLocomotion.JumpOrder = MathUtils.Max(playerInput.Jump ? 1 : 0, ComponentLocomotion.JumpOrder);
			}
            ComponentLocomotion.LookOrder += playerInput.Look * (SettingsManager.FlipVerticalAxis ? new Vector2(0f, -1f) : new Vector2(0f, 1f));
            ComponentLocomotion.VrLookOrder = playerInput.VrLook;
            ComponentLocomotion.VrMoveOrder = playerInput.VrMove;

			int num = Terrain.ExtractContents(ComponentMiner.ActiveBlockValue);
			Block block = BlocksManager.Blocks[num];
			bool flag = false;
			var interact = PlayerData.IsMainPlayer ? playerInput.Interact : (pendingInteract.Item1.HasFlag(InteractType.Interact) ? (Ray3?)pendingInteract.Item2 : null);
			if (interact.HasValue && !flag && (m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185 || !PlayerData.IsMainPlayer))
			{
				if (!ComponentMiner.Use(interact.Value))
				{
					TerrainRaycastResult? terrainRaycastResult = ComponentMiner.Raycast<TerrainRaycastResult>(interact.Value, RaycastMode.Interaction);
					if (terrainRaycastResult.HasValue)
					{
						if (!ComponentMiner.Interact(terrainRaycastResult.Value))
						{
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

			var aim = PlayerData.IsMainPlayer ? playerInput.Aim : (pendingInteract.Item1.HasFlag(InteractType.Aim) ? (Ray3?)pendingInteract.Item2 : null);
			float num2 = (m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative) ? 0.1f : 1.4f;
			if (aim.HasValue && block.IsAimable && m_subsystemTime.GameTime - m_lastActionTime > num2)
			{
				if (!m_isAimBlocked)
				{
					Ray3 value = aim.Value;
					Vector3 vector = GameWidget.ActiveCamera.WorldToScreen(value.Position + value.Direction, Matrix.Identity);
					Point2 size = Window.Size;
					if (ComponentInput.IsControlledByVr || !PlayerData.IsMainPlayer || (vector.X >= size.X * 0.02f && vector.X < size.X * 0.98f && vector.Y >= size.Y * 0.02f && vector.Y < size.Y * 0.98f))
					{
						if (!m_aim.HasValue)
                        {
							ComponentMiner.Event = ComponentMiner.DigEvent.BeginAim;
                        }
						m_aim = value;
						if (ComponentMiner.Aim(value, AimState.InProgress))
						{
							ComponentMiner.Aim(m_aim.Value, AimState.Cancelled);
							m_aim = null;
							m_isAimBlocked = true;
							ComponentMiner.Event = ComponentMiner.DigEvent.CancelAim;
						}
						else if (!m_aimHintIssued && Time.PeriodicEvent(1.0, 0.0))
						{
							Time.QueueTimeDelayedExecution(Time.RealTime + 3.0, delegate
							{
								if (!m_aimHintIssued && m_aim.HasValue && !ComponentBody.IsSneaking)
								{
									m_aimHintIssued = true;
									ComponentGui.DisplaySmallMessage(LanguageControl.Get(fName, 1), Color.White, blinking: true, playNotificationSound: true);
								}
							});
						}
					}
					else if (m_aim.HasValue)
					{
						ComponentMiner.Aim(m_aim.Value, AimState.Cancelled);
						m_aim = null;
						m_isAimBlocked = true;
						ComponentMiner.Event = ComponentMiner.DigEvent.CancelAim;
					}
				}
			}
			else
			{
				m_isAimBlocked = false;
				if (m_aim.HasValue)
				{
					playerInput.Aim = m_aim.Value;
                    if (PlayerData.IsMainPlayer)
					{
						if (ComponentMiner.Aim(m_aim.Value, AimState.Completed))
							ComponentMiner.Event = ComponentMiner.DigEvent.EndAim;
						else
							ComponentMiner.Event = ComponentMiner.DigEvent.CancelAim;
					}
                    else
                    {
						if (pendingInteract.Item1.HasFlag(InteractType.CancelAim))
                        {
							ComponentMiner.Aim(pendingInteract.Item2, AimState.Cancelled);
							ComponentMiner.Event = ComponentMiner.DigEvent.CancelAim;
							ResetInteract(InteractType.CancelAim);
						}
						else
                        {
							ComponentMiner.Aim(pendingInteract.Item2, AimState.Completed);
							ComponentMiner.Event = ComponentMiner.DigEvent.EndAim;
							ResetInteract(InteractType.EndAim);
						}
					}
					m_aim = null;
					m_lastActionTime = m_subsystemTime.GameTime;
				}
			}
			flag |= m_aim.HasValue;

			var hit = PlayerData.IsMainPlayer ? playerInput.Hit : (pendingInteract.Item1.HasFlag(InteractType.Hit) ? (Ray3?)pendingInteract.Item2 : null);
			if (hit.HasValue && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			{
				BodyRaycastResult? bodyRaycastResult = ComponentMiner.Raycast<BodyRaycastResult>(hit.Value, RaycastMode.Interaction);
				if (bodyRaycastResult.HasValue)
				{
					flag = true;
					m_isDigBlocked = true;
					if (Vector3.Distance(bodyRaycastResult.Value.HitPoint(), ComponentCreatureModel.EyePosition) <= 2f)
					{
						ComponentMiner.Hit(bodyRaycastResult.Value.ComponentBody, bodyRaycastResult.Value.HitPoint(), hit.Value.Direction);
					}
				}
			}

			bool endDig = false;
			Ray3? dig;
			if (PlayerData.IsMainPlayer)
            {
				dig = playerInput.Dig;
            }
			else
            {
				endDig = pendingInteract.Item1.HasFlag(InteractType.Dig | InteractType.EndDig);
				dig = pendingInteract.Item1.HasFlag(InteractType.Dig) ? (Ray3?)pendingInteract.Item2 : null;
				ComponentInput.IsControlledByTouch = false;
			}
			if (endDig)
            {
				TerrainRaycastResult? terrainRaycastResult2 = ComponentMiner.Raycast<TerrainRaycastResult>(dig.Value, RaycastMode.Digging);
				if (terrainRaycastResult2.HasValue)
				{
					if (terrainRaycastResult2.Value.Value == endDigValue)
                    {
						ComponentMiner.EndDig(terrainRaycastResult2.Value);
						m_lastActionTime = m_subsystemTime.GameTime;
						m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
					}
					else
                    {
						Log.Information("out of sync chunk detected at " + endDigChunk);
						ProjectNet.SendChunk(endDigChunk, m_subsystemTerrain.Terrain.GetChunkAtCoords(endDigChunk.X, endDigChunk.Y), PlayerData.Client);
                    }
				}
			}
			else if (dig.HasValue && !flag && !m_isDigBlocked && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			{
				TerrainRaycastResult? terrainRaycastResult2 = ComponentMiner.Raycast<TerrainRaycastResult>(dig.Value, RaycastMode.Digging);
				if (terrainRaycastResult2.HasValue)
				{
					if (ComponentMiner.Dig(terrainRaycastResult2.Value))
					{
						m_lastActionTime = m_subsystemTime.GameTime;
						m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
					}
					if (ComponentMiner.Event == ComponentMiner.DigEvent.EndDig)
                    {
						if (!endDigCell.HasValue || endDigCell.Value != terrainRaycastResult2.Value.CellFace.Point || endDigValue != terrainRaycastResult2.Value.Value)
                        {
							endDigValue = terrainRaycastResult2.Value.Value;
							endDigCell = terrainRaycastResult2.Value.CellFace.Point;
							endDigChunk = Terrain.ToChunk(terrainRaycastResult2.Value.CellFace.X, terrainRaycastResult2.Value.CellFace.Z);
						}
						else
                        {
							ComponentMiner.Event = ComponentMiner.DigEvent.CancelDig;
                        }
                    }
				}
			}
			if (!dig.HasValue)
			{
				m_isDigBlocked = false;
			}
			if (playerInput.Drop && ComponentMiner.Inventory != null)
			{
				//电脑按Q键扔出 不会导致重复发送
				IInventory inventory = ComponentMiner.Inventory;
				int slotValue = inventory.GetSlotValue(inventory.ActiveSlotIndex);
				int count = inventory.GetSlotCount(inventory.ActiveSlotIndex);
				if (CommonLib.WorkType != WorkType.Client)
				{
					int num3 = inventory.RemoveSlotItems(inventory.ActiveSlotIndex, inventory.GetSlotCount(inventory.ActiveSlotIndex));
					if (slotValue != 0 && num3 != 0)
					{
						Vector3 position = ComponentBody.Position + new Vector3(0f, ComponentBody.BoxSize.Y * 0.66f, 0f) + 0.25f * ComponentBody.Matrix.Forward;
						Vector3 value2 = 8f * Matrix.CreateFromQuaternion(ComponentCreatureModel.EyeRotation).Forward;
						m_subsystemPickables.AddPickable(slotValue, num3, position, value2, null);
					}
				}
				else if (slotValue != 0 && count != 0)
                {
					Vector3 value2 = 8f * Matrix.CreateFromQuaternion(ComponentCreatureModel.EyeRotation).Forward;
					CommonLib.Net.SendPackage(PackageFlag.DragDropRequest, w =>
					{
						w.Put(ComponentMiner.Inventory.Id);
						w.Put(count);
						w.Put(ComponentMiner.Inventory.ActiveSlotIndex);
						w.PutVector3(value2);
					});
				}
			}

			if (CommonLib.WorkType == WorkType.Server)
			{
				switch (ComponentMiner.Event)
                {
					case ComponentMiner.DigEvent.BeginAim:
                        {
							var cid = PlayerData.ClientId;
							if (cid != null)
							{
								CommonLib.Net.SendPackage(PackageFlag.AimHandAngle, w =>
								{
									w.Put(cid.Value);
									w.Put(ComponentCreatureModel.AimHandAngleOrder);
									w.PutVector3(ComponentCreatureModel.InHandItemOffsetOrder);
									w.PutVector3(ComponentCreatureModel.InHandItemRotationOrder);
								});
							}
							break;
						}
					case ComponentMiner.DigEvent.EndAim:
					case ComponentMiner.DigEvent.CancelAim:
						{
							var cid = PlayerData.ClientId;
							if (cid != null)
							{
								CommonLib.Net.SendPackage(PackageFlag.AimHandAngle, w =>
								{
									w.Put(cid.Value);
								});
							}
							break;
						}
                }
			}

			if (CommonLib.WorkType == WorkType.Client && PlayerData.IsMainPlayer)
			{
				InteractType type = InteractType.None;
				Ray3? value = null;
				if (playerInput.Interact.HasValue)
				{
					type |= InteractType.Interact;
					value = playerInput.Interact.Value;
				}
				if (playerInput.Hit.HasValue)
				{
					type |= InteractType.Hit;
					if (value == null) value = playerInput.Hit.Value;
				}
				switch (ComponentMiner.Event)
                {
					case ComponentMiner.DigEvent.BeginDig:
						type |= InteractType.Dig;
						value = playerInput.Dig.Value;
						break;
					case ComponentMiner.DigEvent.EndDig:
						type |= InteractType.Dig | InteractType.EndDig;
						value = playerInput.Dig.Value;
						break;
					case ComponentMiner.DigEvent.CancelDig:
						type |= InteractType.EndDig;
						break;
					case ComponentMiner.DigEvent.BeginAim:
						type |= InteractType.Aim;
						value = playerInput.Aim.Value;
						break;
					case ComponentMiner.DigEvent.EndAim:
						type |= InteractType.Aim | InteractType.EndAim;
						value = playerInput.Aim.Value;
						break;
                    case ComponentMiner.DigEvent.CancelAim:
                        type |= InteractType.Aim | InteractType.CancelAim;
                        value = playerInput.Aim.Value;
                        break;
                }
				if (flag && type != InteractType.None || ComponentMiner.Event != ComponentMiner.DigEvent.None)
				{
					CommonLib.Net.SendPackage(PackageFlag.Interact, w =>
					{
						w.Put((byte)type);
						if (value.HasValue) w.PutRay3(value.Value);
						if (type.HasFlag(InteractType.Dig | InteractType.EndDig))
						{
							w.Put(endDigValue);
							w.PutPoint2(endDigChunk);
						}
					});
				}
			}
			ComponentMiner.ResetEvent();

			ResetInteract(InteractType.Hit | InteractType.Interact);
			if (pendingInteract.Item1.HasFlag(InteractType.EndDig))
            {
				ResetInteract(InteractType.Dig | InteractType.EndDig);
            }
			if ((pendingInteract.Item1 & (InteractType.EndAim | InteractType.CancelAim)) != 0)
            {
				ResetInteract(InteractType.Aim);
            }

			if (!playerInput.PickBlockType.HasValue || flag)
			{
				return;
			}
			var componentCreativeInventory = ComponentMiner.Inventory as ComponentCreativeInventory;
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
				var list = new List<BlockDropValue>();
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
			//手机端扔出物品 不会导致重复发送
			componentCreativeInventory.RemoveSlotItems(num6, int.MaxValue);
			componentCreativeInventory.AddSlotItems(num6, num5, 1);
			componentCreativeInventory.ActiveSlotIndex = num6;
			ComponentGui.DisplaySmallMessage(block2.GetDisplayName(m_subsystemTerrain, value3), Color.White, blinking: false, playNotificationSound: false);
			m_subsystemAudio.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f, 0f);
		}

		public override void Load(ValuesDictionary valuesDictionary, IdToEntityMap idToEntityMap)
		{
			base.Load(valuesDictionary, idToEntityMap);
            Project.FindSubsystem<SubsystemMovingBlocks>().Stopped += imset => {
				if (CommonLib.WorkType != WorkType.Client) return;
				if (endDigCell.HasValue && imset is SubsystemMovingBlocks.MovingBlockSet mset) {
					endDigCell = null;
				}
			};
			m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_subsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
			m_subsystemAudio = Project.FindSubsystem<SubsystemAudio>(throwOnError: true);
			m_subsystemPickables = Project.FindSubsystem<SubsystemPickables>(throwOnError: true);
			m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
			ComponentGui = Entity.FindComponent<ComponentGui>(throwOnError: true);
			ComponentInput = Entity.FindComponent<ComponentInput>(throwOnError: true);
			ComponentScreenOverlays = Entity.FindComponent<ComponentScreenOverlays>(throwOnError: true);
			ComponentBlockHighlight = Entity.FindComponent<ComponentBlockHighlight>(throwOnError: true);
			ComponentAimingSights = Entity.FindComponent<ComponentAimingSights>(throwOnError: true);
			ComponentMiner = Entity.FindComponent<ComponentMiner>(throwOnError: true);
			ComponentRider = Entity.FindComponent<ComponentRider>(throwOnError: true);
			ComponentSleep = Entity.FindComponent<ComponentSleep>(throwOnError: true);
			ComponentVitalStats = Entity.FindComponent<ComponentVitalStats>(throwOnError: true);
			ComponentSickness = Entity.FindComponent<ComponentSickness>(throwOnError: true);
			ComponentFlu = Entity.FindComponent<ComponentFlu>(throwOnError: true);
			ComponentLevel = Entity.FindComponent<ComponentLevel>(throwOnError: true);
			ComponentClothing = Entity.FindComponent<ComponentClothing>(throwOnError: true);
			ComponentOuterClothingModel = Entity.FindComponent<ComponentOuterClothingModel>(throwOnError: true);
			int playerIndex = valuesDictionary.GetValue<int>("PlayerIndex");
			try {
				Guid = valuesDictionary.GetValue("PlayerGuid", Guid.Empty);
			}
			catch {
				Guid = Guid.Empty;
			}
			SubsystemPlayers subsystemPlayers = Project.FindSubsystem<SubsystemPlayers>();
			if (CommonLib.WorkType == WorkType.Client)
            {
				subsystemPlayers.MakePlayerOnline(Guid);
            }
			if (ProjectNet.subsystemGameInfo.WorldSettings.RunServer)
			{
				PlayerData = subsystemPlayers.PlayersData.FirstOrDefault((PlayerData d) => d.PlayerGUID == Guid);
			}
			else {
				PlayerData = subsystemPlayers.PlayersData.FirstOrDefault((PlayerData d) => d.PlayerIndex == playerIndex);
				Guid = PlayerData.PlayerGUID;
			}
			if (PlayerData == null)
				throw new Exception($"Player data not found for guid {Guid}");

		}

		public override void Save(ValuesDictionary valuesDictionary, EntityToIdMap entityToIdMap)
		{
			base.Save(valuesDictionary, entityToIdMap);
			valuesDictionary.SetValue("PlayerIndex", PlayerData.PlayerIndex);
			valuesDictionary.SetValue("PlayerGuid", PlayerData.PlayerGUID);
		}
	}
}
