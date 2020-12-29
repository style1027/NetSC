using Engine;
using GameEntitySystem;

namespace Game
{
	// for server to update world state based on client inputs
	// client side only show animations, but no real update
	public class PlayerBrain
	{
		private SubsystemTerrain m_subsystemTerrain;
		private TerrainRaycastResult? DiggingValue;
		private (Vector3 pos, Vector3 dir)? AimmingValue;
		public readonly ComponentPlayer Player;

		public PlayerBrain(ComponentPlayer player, Project project)
		{
			Player = player;
			m_subsystemTerrain = project.FindSubsystem<SubsystemTerrain>();
		}

		public void Use(Vector3 viewPosition, Vector3 direction)
		{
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
						}
					}
					else
					{
						m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
					}
				}
			}
			else
			{
				m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
			}
		}

		public void Hit(ComponentBody body, Vector3 dir)
		{
			Player.ComponentMiner.Hit(body, dir);
		}

		public void BeginDig(Vector3 pos, Vector3 dir)
		{
			DiggingValue = Player.ComponentMiner.PickTerrainForDigging(pos, dir);
		}

		public void EndDig()
		{
			DiggingValue = null;
		}

		public void BeginAim(Vector3 pos, Vector3 dir)
		{
			AimmingValue = (pos, dir);
		}

		public void EndAim()
		{
			if (AimmingValue.HasValue)
			{
				var aim = AimmingValue.Value;
				Player.ComponentMiner.Aim(aim.pos, aim.dir, AimState.Completed);
			}
		}

		public void Update(float dt)
		{
			if (DiggingValue.HasValue)
			{
				if (Player.ComponentMiner.Dig(DiggingValue.Value))
				{
					DiggingValue = null;
					m_subsystemTerrain.TerrainUpdater.RequestSynchronousUpdate();
				}
			}
			if (AimmingValue.HasValue)
			{
				var aim = AimmingValue.Value;
				Player.ComponentMiner.Aim(aim.pos, aim.dir, AimState.InProgress);
			}
		}
	}
}
