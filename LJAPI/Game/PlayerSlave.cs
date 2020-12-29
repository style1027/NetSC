using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

using Engine;
using GameEntitySystem;

namespace Game
{
	public interface IInventoryListener
	{
		void SetActiveSlotIndex(int value);
		void AddSlotItems(int slotIndex, int value, int count);
		void DropAllItems(Vector3 position);
		void ProcessSlotItems(int slotIndex, int value, int count, int processCount);
		void RemoveSlotItems(int slotIndex, int count);
	}

	public interface IPlayerEventListener
	{
		void OnUse(Vector3 viewPosition, Vector3 direction);
		void OnHit(ComponentBody body, Vector3 direction);
		void BeginDig(Vector3 viewPosition, Vector3 direction);
		void EndDig();
		void BeginAim(Vector3 viewPosition, Vector3 direction);
		void EndAim();
	}

    public class PlayerSlave
    {
		private class ListenedInventory : IInventory
		{
			private IInventoryListener listener;

			public IInventory Original { get; private set; }

			public Project Project => Original.Project;

			public int SlotsCount => Original.SlotsCount;

			public int ActiveSlotIndex
			{
				get => Original.ActiveSlotIndex;
				set
				{
					if (Original.ActiveSlotIndex != value)
					{
						Original.ActiveSlotIndex = value;
						listener.SetActiveSlotIndex(value);
					}
				}
			}

			public ListenedInventory(IInventoryListener listener, IInventory original)
			{
				this.listener = listener;
				this.Original = original;
			}

			public void AddSlotItems(int slotIndex, int value, int count)
			{
				Original.AddSlotItems(slotIndex, value, count);
				listener.AddSlotItems(slotIndex, value, count);
			}

			public void DropAllItems(Vector3 position)
			{
				Original.DropAllItems(position);
				listener.DropAllItems(position);
			}

			public int GetSlotCapacity(int slotIndex, int value)
			{
				return Original.GetSlotCapacity(slotIndex, value);
			}

			public int GetSlotCount(int slotIndex)
			{
				return Original.GetSlotCount(slotIndex);
			}

			public int GetSlotProcessCapacity(int slotIndex, int value)
			{
				return Original.GetSlotProcessCapacity(slotIndex, value);
			}

			public int GetSlotValue(int slotIndex)
			{
				return Original.GetSlotValue(slotIndex);
			}

			public void ProcessSlotItems(int slotIndex, int value, int count, int processCount, out int processedValue, out int processedCount)
			{
				Original.ProcessSlotItems(slotIndex, value, count, processCount, out processedValue, out processedCount);
				listener.ProcessSlotItems(slotIndex, value, count, processCount);
			}

			public int RemoveSlotItems(int slotIndex, int count)
			{
				int res = Original.RemoveSlotItems(slotIndex, count);
				listener.RemoveSlotItems(slotIndex, count);
				return res;
			}
		}

		private SubsystemGameInfo m_subsystemGameInfo;

		private SubsystemTime m_subsystemTime;

		private SubsystemAudio m_subsystemAudio;

		private SubsystemPickables m_subsystemPickables;

		private SubsystemTerrain m_subsystemTerrain;

		private double m_lastActionTime;

		private bool m_speedOrderBlocked;

		private Vector3? m_aimDirection;

		private bool m_isAimBlocked;

		private bool m_isDigBlocked;

		private IPlayerEventListener listener;

		private CreativeInventoryData creativeInventoryData;

		public readonly ComponentPlayer Player;

		public IInventory OriginalInventory
		{
			get
			{
				var listened = Player.ComponentMiner.Inventory as ListenedInventory;
				if (listened != null)
				{
					return listened.Original;
				}
				return Player.ComponentMiner.Inventory;
			}
		}

		private class CreativeInventoryData
		{
			public int activeSlotIndex = 0;
			public int[] lastInventoryCounts = new int[6];
			public int[] lastInventoryValues = new int[6];
			public IInventoryListener listener;

			public CreativeInventoryData(IInventoryListener creativeListener)
			{
				this.listener = creativeListener;
			}
		}

        public PlayerSlave(Project project, ComponentPlayer player, IPlayerEventListener listener, IInventoryListener inventoryListener)
        {
			m_subsystemGameInfo = project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_subsystemTime = project.FindSubsystem<SubsystemTime>(throwOnError: true);
			m_subsystemAudio = project.FindSubsystem<SubsystemAudio>(throwOnError: true);
			m_subsystemPickables = project.FindSubsystem<SubsystemPickables>(throwOnError: true);
			m_subsystemTerrain = project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
			var update = project.FindSubsystem<SubsystemUpdate>();
			update.RemoveUpdateable(player);
			update.RemoveUpdateable(player.ComponentInput);

            Player = player;
			this.listener = listener;

			if (player.ComponentMiner.Inventory is ComponentCreativeInventory)
			{
				creativeInventoryData = new CreativeInventoryData(inventoryListener);
			}
			else
			{
				player.ComponentMiner.SetProperty("Inventory", new ListenedInventory(inventoryListener, player.ComponentMiner.Inventory));
			}
		}

		public static implicit operator ComponentPlayer(PlayerSlave slave)
		{
			return slave.Player;
		}

        public void ServerUpdate(float dt)
        {
			if (creativeInventoryData != null)
			{
				var inv = Player.ComponentMiner.Inventory;
				for (int i = 0; i < 6; i++)
				{
					int value = inv.GetSlotValue(i);
					if (value != creativeInventoryData.lastInventoryValues[i])
					{
						int count = creativeInventoryData.lastInventoryCounts[i];
						if (count > 0)
						{
							creativeInventoryData.listener.RemoveSlotItems(i, count);
						}
						count = inv.GetSlotCount(i);
						creativeInventoryData.listener.AddSlotItems(i, value, count);
						creativeInventoryData.lastInventoryCounts[i] = count;
						creativeInventoryData.lastInventoryValues[i] = value;
					}
				}
				if (inv.ActiveSlotIndex != creativeInventoryData.activeSlotIndex)
				{
					creativeInventoryData.listener.SetActiveSlotIndex(inv.ActiveSlotIndex);
					creativeInventoryData.activeSlotIndex = inv.ActiveSlotIndex;
				}
			}

			Player.ComponentInput.Update(dt);
			PlayerInput playerInput = Player.ComponentInput.PlayerInput;
			if (Player.ComponentInput.IsControlledByTouch && m_aimDirection.HasValue)
			{
				playerInput.Look = Vector2.Zero;
			}
			if (Player.ComponentMiner.Inventory != null)
			{
				Player.ComponentMiner.Inventory.ActiveSlotIndex = MathUtils.Clamp(Player.ComponentMiner.Inventory.ActiveSlotIndex + playerInput.ScrollInventory, 0, 5);
				if (playerInput.SelectInventorySlot.HasValue)
				{
					Player.ComponentMiner.Inventory.ActiveSlotIndex = MathUtils.Clamp(playerInput.SelectInventorySlot.Value, 0, 5);
				}
			}
			ComponentSteedBehavior componentSteedBehavior = null;
			ComponentBoat componentBoat = null;
			ComponentMount mount = Player.ComponentRider.Mount;
			if (mount != null)
			{
				componentSteedBehavior = mount.Entity.FindComponent<ComponentSteedBehavior>();
				componentBoat = mount.Entity.FindComponent<ComponentBoat>();
			}
			if (componentSteedBehavior != null)
			{
				if (playerInput.Move.Z > 0.5f && !m_speedOrderBlocked)
				{
					if (Player.PlayerData.PlayerClass == PlayerClass.Male)
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellFast", 0.75f, 0f, Player.ComponentBody.Position, 2f, autoDelay: false);
					}
					else
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellFast", 0.75f, 0f, Player.ComponentBody.Position, 2f, autoDelay: false);
					}
					componentSteedBehavior.SpeedOrder = 1;
					m_speedOrderBlocked = true;
				}
				else if (playerInput.Move.Z < -0.5f && !m_speedOrderBlocked)
				{
					if (Player.PlayerData.PlayerClass == PlayerClass.Male)
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/MaleYellSlow", 0.75f, 0f, Player.ComponentBody.Position, 2f, autoDelay: false);
					}
					else
					{
						m_subsystemAudio.PlayRandomSound("Audio/Creatures/FemaleYellSlow", 0.75f, 0f, Player.ComponentBody.Position, 2f, autoDelay: false);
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
				Player.ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
			}
			else if (componentBoat != null)
			{
				componentBoat.TurnOrder = playerInput.Move.X;
				componentBoat.MoveOrder = playerInput.Move.Z;
				Player.ComponentLocomotion.LookOrder = new Vector2(playerInput.Look.X, 0f);
				Player.ComponentCreatureModel.RowLeftOrder = (playerInput.Move.X < -0.2f || playerInput.Move.Z > 0.2f);
				Player.ComponentCreatureModel.RowRightOrder = (playerInput.Move.X > 0.2f || playerInput.Move.Z > 0.2f);
			}
			else
			{
				Player.ComponentLocomotion.WalkOrder = (Player.ComponentBody.IsSneaking ? (0.66f * new Vector2(playerInput.SneakMove.X, playerInput.SneakMove.Z)) : new Vector2(playerInput.Move.X, playerInput.Move.Z));
				Player.ComponentLocomotion.FlyOrder = new Vector3(0f, playerInput.Move.Y, 0f);
				Player.ComponentLocomotion.TurnOrder = playerInput.Look * new Vector2(1f, 0f);
				Player.ComponentLocomotion.JumpOrder = MathUtils.Max(playerInput.Jump ? 1 : 0, Player.ComponentLocomotion.JumpOrder);
			}
			Player.ComponentLocomotion.LookOrder += playerInput.Look * (SettingsManager.FlipVerticalAxis ? new Vector2(0f, -1f) : new Vector2(0f, 1f));
			int num = Terrain.ExtractContents(Player.ComponentMiner.ActiveBlockValue);
			Block block = BlocksManager.Blocks[num];
			bool flag = false;

			if (playerInput.Interact.HasValue && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			{
				Vector3 viewPosition = Player.View.ActiveCamera.ViewPosition;
				Vector3 direction = Vector3.Normalize(Player.View.ActiveCamera.ScreenToWorld(new Vector3(playerInput.Interact.Value, 1f), Matrix.Identity) - viewPosition);
				if (!Player.ComponentMiner.Use(viewPosition, direction))
				{
					BodyRaycastResult? bodyRaycastResult = Player.ComponentMiner.PickBody(viewPosition, direction);
					TerrainRaycastResult? terrainRaycastResult = Player.ComponentMiner.PickTerrainForInteraction(viewPosition, direction);

					// use block from {viewPosition} in {direction} => interact with block => place block
					if (terrainRaycastResult.HasValue && (!bodyRaycastResult.HasValue || terrainRaycastResult.Value.Distance < bodyRaycastResult.Value.Distance))
					{
						if (!Player.ComponentMiner.Interact(terrainRaycastResult.Value))
						{
							if (Player.ComponentMiner.Place(terrainRaycastResult.Value))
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
					listener.OnUse(viewPosition, direction);
					m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
					flag = true;
					m_isAimBlocked = true;
				}
			}
			float num2 = (m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative) ? 0.1f : 1.4f;
			Vector3 viewPosition2 = Player.View.ActiveCamera.ViewPosition;
			if (playerInput.Aim.HasValue && block.IsAimable && m_subsystemTime.GameTime - m_lastActionTime > (double)num2)
			{
				if (!m_isAimBlocked)
				{
					Vector2 value = playerInput.Aim.Value;
					Vector3 v = Player.View.ActiveCamera.ScreenToWorld(new Vector3(value, 1f), Matrix.Identity);
					Point2 size = Window.Size;
					if (playerInput.Aim.Value.X >= (float)size.X * 0.1f && playerInput.Aim.Value.X < (float)size.X * 0.9f && playerInput.Aim.Value.Y >= (float)size.Y * 0.1f && playerInput.Aim.Value.Y < (float)size.Y * 0.9f)
					{
						m_aimDirection = Vector3.Normalize(v - viewPosition2);
						if (Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.InProgress))
						{
							Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Cancelled);
							m_aimDirection = null;
							m_isAimBlocked = true;
						}
					}
					else if (m_aimDirection.HasValue)
					{
						Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Cancelled);
						m_aimDirection = null;
						m_isAimBlocked = true;
					}
				}
			}
			else
			{
				m_isAimBlocked = false;
				if (m_aimDirection.HasValue)
				{
					Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Completed);
					m_aimDirection = null;
					m_lastActionTime = m_subsystemTime.GameTime;
				}
			}
			flag |= m_aimDirection.HasValue;
			if (playerInput.Hit.HasValue && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			{
				Vector3 viewPosition3 = Player.View.ActiveCamera.ViewPosition;
				Vector3 vector = Vector3.Normalize(Player.View.ActiveCamera.ScreenToWorld(new Vector3(playerInput.Hit.Value, 1f), Matrix.Identity) - viewPosition3);
				TerrainRaycastResult? terrainRaycastResult2 = Player.ComponentMiner.PickTerrainForInteraction(viewPosition3, vector);
				BodyRaycastResult? bodyRaycastResult2 = Player.ComponentMiner.PickBody(viewPosition3, vector);
				if (bodyRaycastResult2.HasValue && (!terrainRaycastResult2.HasValue || terrainRaycastResult2.Value.Distance > bodyRaycastResult2.Value.Distance))
				{
					flag = true;
					m_isDigBlocked = true;
					if (Vector3.Distance(viewPosition3 + vector * bodyRaycastResult2.Value.Distance, Player.ComponentCreatureModel.EyePosition) <= 2f)
					{
						Player.ComponentMiner.Hit(bodyRaycastResult2.Value.ComponentBody, vector);
						listener.OnHit(bodyRaycastResult2.Value.ComponentBody, vector);
					}
				}
			}
			if (playerInput.Dig.HasValue && !flag && !m_isDigBlocked && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			{
				Vector3 viewPosition4 = Player.View.ActiveCamera.ViewPosition;
				Vector3 v2 = Player.View.ActiveCamera.ScreenToWorld(new Vector3(playerInput.Dig.Value, 1f), Matrix.Identity);
				TerrainRaycastResult? terrainRaycastResult3 = Player.ComponentMiner.PickTerrainForDigging(viewPosition4, v2 - viewPosition4);
				if (terrainRaycastResult3.HasValue && Player.ComponentMiner.Dig(terrainRaycastResult3.Value))
				{
					m_lastActionTime = m_subsystemTime.GameTime;
					m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
				}
			}
			if (!playerInput.Dig.HasValue)
			{
				m_isDigBlocked = false;
			}
			if (playerInput.Drop && Player.ComponentMiner.Inventory != null)
			{
				IInventory inventory = Player.ComponentMiner.Inventory;
				int slotValue = inventory.GetSlotValue(inventory.ActiveSlotIndex);
				int num3 = inventory.RemoveSlotItems(count: inventory.GetSlotCount(inventory.ActiveSlotIndex), slotIndex: inventory.ActiveSlotIndex);
				if (slotValue != 0 && num3 != 0)
				{
					Vector3 position = Player.ComponentBody.Position + new Vector3(0f, Player.ComponentBody.BoxSize.Y * 0.66f, 0f) + 0.25f * Player.ComponentBody.Matrix.Forward;
					Vector3 value2 = 8f * Matrix.CreateFromQuaternion(Player.ComponentCreatureModel.EyeRotation).Forward;
					m_subsystemPickables.AddPickable(slotValue, num3, position, value2, null);
				}
			}
			if (playerInput.PickBlockType.HasValue && !flag)
			{
				ComponentCreativeInventory componentCreativeInventory = Player.ComponentMiner.Inventory as ComponentCreativeInventory;
				if (componentCreativeInventory != null)
				{
					Vector3 viewPosition5 = Player.View.ActiveCamera.ViewPosition;
					Vector3 v3 = Player.View.ActiveCamera.ScreenToWorld(new Vector3(playerInput.PickBlockType.Value, 1f), Matrix.Identity);
					TerrainRaycastResult? terrainRaycastResult4 = Player.ComponentMiner.PickTerrainForDigging(viewPosition5, v3 - viewPosition5);
					if (terrainRaycastResult4.HasValue)
					{
						int value3 = terrainRaycastResult4.Value.Value;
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
						if (num5 != 0)
						{
							int num6 = -1;
							for (int i = 0; i < 6; i++)
							{
								if (componentCreativeInventory.GetSlotCount(i) > 0 && componentCreativeInventory.GetSlotValue(i) == num5)
								{
									num6 = i;
									break;
								}
							}
							if (num6 < 0)
							{
								for (int j = 0; j < 6; j++)
								{
									if (componentCreativeInventory.GetSlotCount(j) == 0 || componentCreativeInventory.GetSlotValue(j) == 0)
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
							Player.ComponentGui.DisplaySmallMessage(block2.GetDisplayName(m_subsystemTerrain, value3), blinking: false, playNotificationSound: false);
							m_subsystemAudio.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f, 0f);
						}
					}
				}
			}
			Player.SetProperty("HighlightRaycastResult", Player.ComponentMiner.PickTerrainForDigging(Player.View.ActiveCamera.ViewPosition, Player.View.ActiveCamera.ViewDirection));
		}

		public void ClientUpdate(float dt, RemotePlayerInput playerInput)
		{
			Player.ComponentBody.Position = playerInput.Position;
			Player.ComponentBody.Rotation = playerInput.Rotation;
			Player.ComponentBody.Velocity = playerInput.Velocity;
			Player.ComponentBody.IsSneaking = playerInput.IsSneaking;
			Player.ComponentLocomotion.SetField("m_lookAngles", playerInput.LookAngles);
			Player.ComponentBody.IsGravityEnabled = !playerInput.IsCreativeFlying;
			Player.ComponentLocomotion.IsCreativeFlyEnabled = playerInput.IsCreativeFlying;
			Player.ComponentHealth.SetProperty("Health", playerInput.Health);

			//if (Player.ComponentMiner.Inventory != null)
			//{
			//	Player.ComponentMiner.Inventory.ActiveSlotIndex = MathUtils.Clamp(Player.ComponentMiner.Inventory.ActiveSlotIndex + playerInput.ScrollInventory, 0, 5);
			//	if (playerInput.SelectInventorySlot.HasValue)
			//	{
			//		Player.ComponentMiner.Inventory.ActiveSlotIndex = MathUtils.Clamp(playerInput.SelectInventorySlot.Value, 0, 5);
			//	}
			//}
			
			//int num = Terrain.ExtractContents(Player.ComponentMiner.ActiveBlockValue);
			//Block block = BlocksManager.Blocks[num];
			//bool flag = false;
			//if (playerInput.InteractType.HasFlag(PlayerInteractType.Interact) && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			//{
			//	Vector3 viewPosition = Player.View.ActiveCamera.ViewPosition;
			//	Vector3 direction = playerInput.InteractDirection.Value;

			//	if (!Player.ComponentMiner.Use(viewPosition, direction))
			//	{
			//		BodyRaycastResult? bodyRaycastResult = Player.ComponentMiner.PickBody(viewPosition, direction);
			//		TerrainRaycastResult? terrainRaycastResult = Player.ComponentMiner.PickTerrainForInteraction(viewPosition, direction);
			//		if (terrainRaycastResult.HasValue && (!bodyRaycastResult.HasValue || terrainRaycastResult.Value.Distance < bodyRaycastResult.Value.Distance))
			//		{
			//			if (!Player.ComponentMiner.Interact(terrainRaycastResult.Value))
			//			{
			//				if (Player.ComponentMiner.Place(terrainRaycastResult.Value))
			//				{
			//					m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
			//					flag = true;
			//					m_isAimBlocked = true;
			//				}
			//			}
			//			else
			//			{
			//				m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
			//				flag = true;
			//				m_isAimBlocked = true;
			//			}
			//		}
			//	}
			//	else
			//	{
			//		m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
			//		flag = true;
			//		m_isAimBlocked = true;
			//	}
			//}
			//float num2 = (m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative) ? 0.1f : 1.4f;
			//Vector3 viewPosition2 = Player.View.ActiveCamera.ViewPosition;
			//if (playerInput.InteractType.HasFlag(PlayerInteractType.Aim) && block.IsAimable && m_subsystemTime.GameTime - m_lastActionTime > (double)num2)
			//{
			//	if (!m_isAimBlocked)
			//	{
			//		Vector3 v = playerInput.InteractDirection.Value;
			//		m_aimDirection = Vector3.Normalize(v - viewPosition2);
			//		if (Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.InProgress))
			//		{
			//			Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Cancelled);
			//			m_aimDirection = null;
			//			m_isAimBlocked = true;
			//		}
			//		else if (m_aimDirection.HasValue)
			//		{
			//			Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Cancelled);
			//			m_aimDirection = null;
			//			m_isAimBlocked = true;
			//		}
			//	}
			//}
			//else
			//{
			//	m_isAimBlocked = false;
			//	if (m_aimDirection.HasValue)
			//	{
			//		Player.ComponentMiner.Aim(viewPosition2, m_aimDirection.Value, AimState.Completed);
			//		m_aimDirection = null;
			//		m_lastActionTime = m_subsystemTime.GameTime;
			//	}
			//}
			//flag |= m_aimDirection.HasValue;
			//if (playerInput.InteractType.HasFlag(PlayerInteractType.Hit) && !flag && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			//{
			//	Vector3 viewPosition3 = Player.View.ActiveCamera.ViewPosition;
			//	Vector3 vector = playerInput.InteractDirection.Value;
			//	TerrainRaycastResult? terrainRaycastResult2 = Player.ComponentMiner.PickTerrainForInteraction(viewPosition3, vector);
			//	BodyRaycastResult? bodyRaycastResult2 = Player.ComponentMiner.PickBody(viewPosition3, vector);
			//	if (bodyRaycastResult2.HasValue && (!terrainRaycastResult2.HasValue || terrainRaycastResult2.Value.Distance > bodyRaycastResult2.Value.Distance))
			//	{
			//		flag = true;
			//		m_isDigBlocked = true;
			//		if (Vector3.Distance(viewPosition3 + vector * bodyRaycastResult2.Value.Distance, Player.ComponentCreatureModel.EyePosition) <= 2f)
			//		{
			//			Player.ComponentMiner.Hit(bodyRaycastResult2.Value.ComponentBody, vector);
			//		}
			//	}
			//}
			//if (playerInput.InteractType.HasFlag(PlayerInteractType.Dig) && !flag && !m_isDigBlocked && m_subsystemTime.GameTime - m_lastActionTime > 0.33000001311302185)
			//{
			//	Vector3 viewPosition4 = Player.View.ActiveCamera.ViewPosition;
			//	TerrainRaycastResult? terrainRaycastResult3 = Player.ComponentMiner.PickTerrainForDigging(viewPosition4, playerInput.InteractDirection.Value - viewPosition4);
			//	if (terrainRaycastResult3.HasValue && Player.ComponentMiner.Dig(terrainRaycastResult3.Value))
			//	{
			//		m_lastActionTime = m_subsystemTime.GameTime;
			//		m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
			//	}
			//}
			//if (!playerInput.InteractType.HasFlag(PlayerInteractType.Dig))
			//{
			//	m_isDigBlocked = false;
			//}
			//if (playerInput.Drop && Player.ComponentMiner.Inventory != null)
			//{
			//	IInventory inventory = Player.ComponentMiner.Inventory;
			//	int slotValue = inventory.GetSlotValue(inventory.ActiveSlotIndex);
			//	int num3 = inventory.RemoveSlotItems(count: inventory.GetSlotCount(inventory.ActiveSlotIndex), slotIndex: inventory.ActiveSlotIndex);
			//	if (slotValue != 0 && num3 != 0)
			//	{
			//		Vector3 position = Player.ComponentBody.Position + new Vector3(0f, Player.ComponentBody.BoxSize.Y * 0.66f, 0f) + 0.25f * Player.ComponentBody.Matrix.Forward;
			//		Vector3 value2 = 8f * Matrix.CreateFromQuaternion(Player.ComponentCreatureModel.EyeRotation).Forward;
			//		m_subsystemPickables.AddPickable(slotValue, num3, position, value2, null);
			//	}
			//}
			//if (playerInput.PickBlockType.HasValue && !flag)
			//{
			//	ComponentCreativeInventory componentCreativeInventory = Player.ComponentMiner.Inventory as ComponentCreativeInventory;
			//	if (componentCreativeInventory != null)
			//	{
			//		Vector3 viewPosition5 = Player.View.ActiveCamera.ViewPosition;
			//		Vector3 v3 = Player.View.ActiveCamera.ScreenToWorld(new Vector3(playerInput.PickBlockType.Value, 1f), Matrix.Identity);
			//		TerrainRaycastResult? terrainRaycastResult4 = Player.ComponentMiner.PickTerrainForDigging(viewPosition5, v3 - viewPosition5);
			//		if (terrainRaycastResult4.HasValue)
			//		{
			//			int value3 = terrainRaycastResult4.Value.Value;
			//			value3 = Terrain.ReplaceLight(value3, 0);
			//			int num4 = Terrain.ExtractContents(value3);
			//			Block block2 = BlocksManager.Blocks[num4];
			//			int num5 = 0;
			//			IEnumerable<int> creativeValues = block2.GetCreativeValues();
			//			if (block2.GetCreativeValues().Contains(value3))
			//			{
			//				num5 = value3;
			//			}
			//			if (num5 == 0 && !block2.IsNonDuplicable)
			//			{
			//				List<BlockDropValue> list = new List<BlockDropValue>();
			//				block2.GetDropValues(m_subsystemTerrain, value3, 0, int.MaxValue, list, out bool _);
			//				if (list.Count > 0 && list[0].Count > 0)
			//				{
			//					num5 = list[0].Value;
			//				}
			//			}
			//			if (num5 == 0)
			//			{
			//				num5 = creativeValues.FirstOrDefault();
			//			}
			//			if (num5 != 0)
			//			{
			//				int num6 = -1;
			//				for (int i = 0; i < 6; i++)
			//				{
			//					if (componentCreativeInventory.GetSlotCount(i) > 0 && componentCreativeInventory.GetSlotValue(i) == num5)
			//					{
			//						num6 = i;
			//						break;
			//					}
			//				}
			//				if (num6 < 0)
			//				{
			//					for (int j = 0; j < 6; j++)
			//					{
			//						if (componentCreativeInventory.GetSlotCount(j) == 0 || componentCreativeInventory.GetSlotValue(j) == 0)
			//						{
			//							num6 = j;
			//							break;
			//						}
			//					}
			//				}
			//				if (num6 < 0)
			//				{
			//					num6 = componentCreativeInventory.ActiveSlotIndex;
			//				}
			//				componentCreativeInventory.RemoveSlotItems(num6, int.MaxValue);
			//				componentCreativeInventory.AddSlotItems(num6, num5, 1);
			//				componentCreativeInventory.ActiveSlotIndex = num6;
			//				Player.ComponentGui.DisplaySmallMessage(block2.GetDisplayName(m_subsystemTerrain, value3), blinking: false, playNotificationSound: false);
			//				m_subsystemAudio.PlaySound("Audio/UI/ButtonClick", 1f, 0f, 0f, 0f);
			//			}
			//		}
			//	}
			//}
			//Player.SetProperty("HighlightRaycastResult", Player.ComponentMiner.PickTerrainForDigging(Player.View.ActiveCamera.ViewPosition, Player.View.ActiveCamera.ViewDirection));
		}
	}
}
