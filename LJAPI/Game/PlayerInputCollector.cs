using System;
using System.Collections.Generic;
using System.Linq;

using Engine;
using GameEntitySystem;

namespace Game
{
    // for the client to animate the main player and send inputs
    public class PlayerInputCollector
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

		private float m_lastDigProgress;

		private double m_lastActionTime;

		private bool m_speedOrderBlocked;

		private Vector3? m_aimDirection;

		private bool m_isAimBlocked;

		private bool m_isDigBlocked;

		private Project Project;

		private IPlayerEventListener listener;

		private bool isFirstUpdate = true;

		public readonly ComponentPlayer Player;
        public PlayerInputCollector(ComponentPlayer player, Project project, IPlayerEventListener eventListener, IInventoryListener inventoryListener)
        {
			m_subsystemGameInfo = project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_subsystemTime = project.FindSubsystem<SubsystemTime>(throwOnError: true);
			m_subsystemAudio = project.FindSubsystem<SubsystemAudio>(throwOnError: true);
			m_subsystemPickables = project.FindSubsystem<SubsystemPickables>(throwOnError: true);
			m_subsystemTerrain = project.FindSubsystem<SubsystemTerrain>(throwOnError: true);

			Player = player;
			Project = project;
			listener = eventListener;

			var inv = Player.ComponentMiner.Inventory;
			if (inv is ComponentCreativeInventory)
			{
			}
			else
			{
				Player.ComponentMiner.SetProperty("Inventory", new ListenedInventory(inventoryListener, inv));
			}
        }

        public void Update(float dt)
        {
			if (isFirstUpdate)
			{
				var update = Project.FindSubsystem<SubsystemUpdate>();
				update.RemoveUpdateable(Player);
				update.RemoveUpdateable(Player.ComponentInput);
				isFirstUpdate = false;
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
				listener.OnUse(viewPosition, direction);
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
				if (terrainRaycastResult3.HasValue)
				{
					if (Player.ComponentMiner.Dig(terrainRaycastResult3.Value))
					{
						m_lastActionTime = m_subsystemTime.GameTime;
						m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
					}
					if (m_lastDigProgress < Player.ComponentMiner.DigProgress)
					{
						listener.BeginDig(viewPosition4, v2 - viewPosition4);
					}
				}
			}
			if (!playerInput.Dig.HasValue)
			{
				m_isDigBlocked = false;
				m_lastDigProgress = 0f;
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

		//public bool PossibleDig(TerrainRaycastResult raycastResult, ComponentMiner miner)
		//{
		//	bool result = false;
		//	CellFace cellFace = raycastResult.CellFace;
		//	int cellValue = m_subsystemTerrain.Terrain.GetCellValue(cellFace.X, cellFace.Y, cellFace.Z);
		//	int num = Terrain.ExtractContents(cellValue);
		//	Block block = BlocksManager.Blocks[num];
		//	int activeBlockValue = miner.ActiveBlockValue;
		//	int num2 = Terrain.ExtractContents(activeBlockValue);
		//	Block block2 = BlocksManager.Blocks[num2];
		//	if (!miner.DigCellFace.HasValue || miner.DigCellFace.Value.X != cellFace.X || miner.DigCellFace.Value.Y != cellFace.Y || miner.DigCellFace.Value.Z != cellFace.Z)
		//	{
		//		miner.SetField("m_digStartTime", m_subsystemTime.GameTime);
		//		miner.SetProperty("DigCellFace", cellFace);
		//	}
		//	float num3 = (float)miner.InvokeMethod("CalculateDigTime", cellValue, num2);
		//	miner.SetField("m_digProgress", ((num3 > 0f) ? MathUtils.Saturate((float)(m_subsystemTime.GameTime - (float)miner.GetField("m_digStartTime")) / num3) : 1f));
		//	if (!CanUseTool(activeBlockValue))
		//	{
		//		miner.SetField("m_digProgress", 0f);
		//		if (m_subsystemTime.PeriodicGameTimeEvent(5.0, (float)miner.GetField("m_digStartTime") + 1.0))
		//		{
		//			Player.ComponentGui.DisplaySmallMessage($"Must be level {block2.PlayerLevelRequired} to use {block2.GetDisplayName(m_subsystemTerrain, activeBlockValue)}", blinking: true, playNotificationSound: true);
		//		}
		//	}
		//	bool flag = !Player.ComponentInput.IsControlledByTouch && m_subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative;
		//	if (flag || ((float) miner.GetField("m_lastPokingPhase") <= 0.5f && miner.PokingPhase > 0.5f))
		//	{
		//		if ((float)miner.GetField("m_digProgress") >= 1f)
		//		{
		//			miner.SetProperty("DigCellFace", null);
		//			if (flag)
		//			{
		//				miner.Poke(forceRestart: true);
		//			}
		//			//BlockPlacementData digValue = block.GetDigValue(m_subsystemTerrain, miner, cellValue, activeBlockValue, raycastResult);
		//			//m_subsystemTerrain.DestroyCell(block2.ToolLevel, digValue.CellFace.X, digValue.CellFace.Y, digValue.CellFace.Z, digValue.Value, noDrop: false, noParticleSystem: false);
		//			m_subsystemSoundMaterials.PlayImpactSound(cellValue, new Vector3(cellFace.X, cellFace.Y, cellFace.Z), 2f);
		//			miner.DamageActiveTool(1);
		//			if (miner.ComponentCreature.PlayerStats != null)
		//			{
		//				miner.ComponentCreature.PlayerStats.BlocksDug++;
		//			}
		//			result = true;
		//		}
		//		else
		//		{
		//			m_subsystemSoundMaterials.PlayImpactSound(cellValue, new Vector3(cellFace.X, cellFace.Y, cellFace.Z), 1f);
		//			Vector3 position = raycastResult.RaycastStart + raycastResult.Distance * Vector3.Normalize(raycastResult.RaycastEnd - raycastResult.RaycastStart) + 0.1f * CellFace.FaceToVector3(cellFace.Face);
		//			BlockDebrisParticleSystem particleSystem = block.CreateDebrisParticleSystem(m_subsystemTerrain, position, cellValue, 0.35f);
		//			Project.FindSubsystem<SubsystemParticles>(throwOnError: true).AddParticleSystem(particleSystem);
		//		}
		//	}
		//	return result;
		//}

		//private bool PossibleUse(ComponentMiner miner)
		//{
		//	int num = Terrain.ExtractContents(miner.ActiveBlockValue);
		//	Block block = BlocksManager.Blocks[num];
		//	if (!CanUseTool(miner.ActiveBlockValue))
		//	{
		//		Player.ComponentGui.DisplaySmallMessage($"Must be level {block.PlayerLevelRequired} to use {block.GetDisplayName(m_subsystemTerrain, miner.ActiveBlockValue)}", blinking: true, playNotificationSound: true);
		//		miner.Poke(forceRestart: false);
		//		return false;
		//	}

		//	SubsystemBlockBehavior[] blockBehaviors = m_subsystemBlockBehaviors.GetBlockBehaviors(num);
		//	if (blockBehaviors.Length > 0)
		//	{
		//		return true;
		//	}
		//	return false;
		//}

		//private bool CanUseTool(int toolValue)
		//{
		//	if (m_subsystemGameInfo.WorldSettings.GameMode != 0 && m_subsystemGameInfo.WorldSettings.AreAdventureSurvivalMechanicsEnabled)
		//	{
		//		Block block = BlocksManager.Blocks[Terrain.ExtractContents(toolValue)];
		//		if (Player.PlayerData.Level < (float)block.PlayerLevelRequired)
		//		{
		//			return false;
		//		}
		//	}
		//	return true;
		//}
	}
}
