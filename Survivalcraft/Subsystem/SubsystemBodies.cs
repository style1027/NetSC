using Engine;
using Game.NetWork;
using GameEntitySystem;
using System;
using System.Linq;
using System.Collections.Generic;

namespace Game
{
	public class SubsystemBodies : Subsystem, IUpdateable
	{
		public const float MinPlayerUpdatePeriod = 2.0f;

		public const float m_areaSize = 8f;

		public static List<int> NotExistsBodies = new List<int>();

		public DynamicArray<ComponentBody> m_componentBodies = new DynamicArray<ComponentBody>();

		public Dictionary<ComponentBody, Point2> m_areaByComponentBody = new Dictionary<ComponentBody, Point2>();

		public Dictionary<Point2, DynamicArray<ComponentBody>> m_componentBodiesByArea = new Dictionary<Point2, DynamicArray<ComponentBody>>();

		public Dictionary<ComponentBody, Point2>.KeyCollection Bodies => m_areaByComponentBody.Keys;

		public UpdateOrder UpdateOrder => UpdateOrder.Default;

		private Dictionary<int, ComponentBody> m_idToBodyMap = new Dictionary<int, ComponentBody>();

		private Random m_random = new Random();

		public static float GetNetUpdateFrequency(float distanceSqr)
        {
			if (distanceSqr > 56 * 56)
            {
				return 0.8f;
            }
			else if (distanceSqr > 24 * 24)
            {
				return 0.4f;
            }
			else if (distanceSqr > 8 * 8)
            {
				return 0.2f;
            }
			else
            {
				return 0.1f;
            }
		}

		public byte GenerateCreatureId()
        {
			if (m_idToBodyMap.Count == byte.MaxValue)
				throw new Exception("动物数量达到上限（" + byte.MaxValue + "）");
			byte result = (byte) m_random.Int(1, byte.MaxValue);
			while (m_idToBodyMap.ContainsKey(result) || result == 0)
				result++;
			return result;
        }

		public void FindBodiesAroundPoint(Vector2 point, float radius, DynamicArray<ComponentBody> result)
		{
			int num = (int)MathUtils.Floor((point.X - radius) / 8f);
			int num2 = (int)MathUtils.Floor((point.Y - radius) / 8f);
			int num3 = (int)MathUtils.Floor((point.X + radius) / 8f);
			int num4 = (int)MathUtils.Floor((point.Y + radius) / 8f);
			for (int i = num; i <= num3; i++)
			{
				for (int j = num2; j <= num4; j++)
				{
					if (m_componentBodiesByArea.TryGetValue(new Point2(i, j), out DynamicArray<ComponentBody> value))
					{
						for (int k = 0; k < value.Count; k++)
						{
							result.Add(value.Array[k]);
						}
					}
				}
			}
		}
		
		public ComponentBody FindBodyByCreatureID(byte id)
		{
			if (m_idToBodyMap.TryGetValue(id, out ComponentBody b))
			{
				return b;
			}
			return null;
		}

		public void FindBodiesInArea(Vector2 corner1, Vector2 corner2, DynamicArray<ComponentBody> result)
		{
			var point = new Point2((int)MathUtils.Floor(corner1.X / 8f), (int)MathUtils.Floor(corner1.Y / 8f));
			var point2 = new Point2((int)MathUtils.Floor(corner2.X / 8f), (int)MathUtils.Floor(corner2.Y / 8f));
			int num = MathUtils.Min(point.X, point2.X) - 1;
			int num2 = MathUtils.Min(point.Y, point2.Y) - 1;
			int num3 = MathUtils.Max(point.X, point2.X) + 1;
			int num4 = MathUtils.Max(point.Y, point2.Y) + 1;
			for (int i = num; i <= num3; i++)
			{
				for (int j = num2; j <= num4; j++)
				{
					if (m_componentBodiesByArea.TryGetValue(new Point2(i, j), out DynamicArray<ComponentBody> value))
					{
						for (int k = 0; k < value.Count; k++)
						{
							result.Add(value.Array[k]);
						}
					}
				}
			}
		}

		public BodyRaycastResult? Raycast(Vector3 start, Vector3 end, float inflateAmount, Func<ComponentBody, float, bool> action)
		{
			float num = Vector3.Distance(start, end);
			var ray = new Ray3(start, (num > 0f) ? ((end - start) / num) : Vector3.UnitX);
			var corner = new Vector2(start.X, start.Z);
			var corner2 = new Vector2(end.X, end.Z);
			BodyRaycastResult bodyRaycastResult = default;
			bodyRaycastResult.Ray = ray;
			bodyRaycastResult.Distance = float.MaxValue;
			BodyRaycastResult value = bodyRaycastResult;
			m_componentBodies.Clear();
			FindBodiesInArea(corner, corner2, m_componentBodies);
			for (int i = 0; i < m_componentBodies.Count; i++)
			{
				ComponentBody componentBody = m_componentBodies.Array[i];
				float? num2;
				if (inflateAmount > 0f)
				{
					BoundingBox boundingBox = componentBody.BoundingBox;
					boundingBox.Min -= new Vector3(inflateAmount);
					boundingBox.Max += new Vector3(inflateAmount);
					num2 = ray.Intersection(boundingBox);
				}
				else
				{
					num2 = ray.Intersection(componentBody.BoundingBox);
				}
				if (num2.HasValue && num2.Value <= num && num2.Value < value.Distance && action(componentBody, num2.Value))
				{
					value.Distance = num2.Value;
					value.ComponentBody = componentBody;
				}
			}
			if (value.ComponentBody == null)
			{
				return null;
			}
			return value;
		}

		public override void OnEntityAdded(Entity entity)
		{
			foreach (ComponentBody item in entity.FindComponents<ComponentBody>())
			{
				AddBody(item);
			}
		}

		public override void OnEntityRemoved(Entity entity)
		{
			foreach (ComponentBody item in entity.FindComponents<ComponentBody>())
			{
				RemoveBody(item);
			}
		}

		public static byte AddGeneration(byte gen1, byte gen2)
        {
			return (byte)((gen1 + gen2) & 0xff);
        }

		public static bool IsGenerationLessThan(byte gen1, byte gen2)
        {
			return gen1 < gen2 && gen2 - gen1 < byte.MaxValue / 2 ||
				gen2 < gen1 && gen1 - gen2 > byte.MaxValue / 2;
        }

		private static Package MakeBodyPackage(ComponentBody cb)
        {
			var creature = cb.Entity.FindComponent<ComponentCreature>();
			if (creature != null)
			{
				var player = creature as ComponentPlayer;
				if (player != null)
				{
					if (player.PlayerData.IsMainPlayer)
						cb.Generation = AddGeneration(cb.Generation, 1);
					return CommonLib.Net.MakePackage(PackageFlag.ChangeBody,
						w =>
						{
							w.Put(cb.Generation);
							w.Put(player.ComponentBody.CreatureID);
							ProjectNet.WritePlayer(w, player);
						});
				}
				else
				{
					cb.Generation = AddGeneration(cb.Generation, 1);
					return CommonLib.Net.MakePackage(PackageFlag.ChangeBody,
						w =>
						{
							w.Put(cb.Generation);
							w.Put(cb.CreatureID);
							ProjectNet.WriteCreature(w, creature);
						});
				}
			}
			else
			{
				cb.Generation = AddGeneration(cb.Generation, 1);
				return CommonLib.Net.MakePackage(PackageFlag.ChangeBody,
					w =>
					{
						w.Put(cb.Generation);
						w.Put(cb.CreatureID);
						ProjectNet.WriteBody(w, cb);
					});
			}
		}

        private class SendBodyUpdate : IUpdateable
        {
			private SubsystemBodies bodies;

			public UpdateOrder UpdateOrder => UpdateOrder.Locomotion;

			public SendBodyUpdate(SubsystemBodies bodies)
            {
				this.bodies = bodies;
            }

            public void Update(float dt)
			{
				var visibilityDistSqr = bodies.Project.FindSubsystem<SubsystemSky>().VisibilityRange;
				visibilityDistSqr *= visibilityDistSqr;
				foreach (var cb in bodies.Bodies)
				{
					var players = bodies.Project.FindSubsystem<SubsystemPlayers>();
					foreach (var peer in CommonLib.Net.Peers)
					{
						if (peer.state != Client.State.Playing) continue;
						var cp = players.ComponentPlayers.FirstOrDefault(p => p.Guid == peer.GUID);
						if (cp != null)
						{
							//这个实体对玩家可见
							if (cp.GameWidget.ActiveCamera.ViewFrustum.Intersection(cb.Position))
							{
								var playerPos = cp.ComponentBody.Position;
								var distSqr = Vector3.DistanceSquared(cp.ComponentBody.Position, cb.Position);
								//小于视野范围，快更新
								if (distSqr < visibilityDistSqr)
								{
									if (ProjectNet.subsystemTime.PeriodicGameTimeEvent(GetNetUpdateFrequency(distSqr), 0) &&
										cb.Entity.FindComponent<ComponentPlayer>()?.Guid != peer.GUID &&
										cb != cp.ComponentBody.ParentBody)
									{
										var pack = MakeBodyPackage(cb);
										CommonLib.Net.Send(pack, peer);
									}
								}
								//大于视野范围，慢更新
								else
								{
									if (players.IsPlayer(cb.Entity) &&
										ProjectNet.subsystemTime.PeriodicGameTimeEvent(MinPlayerUpdatePeriod, 0) &&
										cb.Entity.FindComponent<ComponentPlayer>()?.Guid != peer.GUID &&
										cb != cp.ComponentBody.ParentBody)
									{
										var pack = MakeBodyPackage(cb);
										CommonLib.Net.Send(pack, peer);
									}
								}
							}
						}
					}
				}
			}
        }

		private IUpdateable m_sendBodyUpdatable;

		public IUpdateable SendBodyUpdatable
        {
			get
            {
				if (m_sendBodyUpdatable == null)
					m_sendBodyUpdatable = new SendBodyUpdate(this);
				return m_sendBodyUpdatable;
            }
        }

        public void Update(float dt)
		{
			foreach (ComponentBody body in Bodies)
			{
				//发送非玩家生物的非骑乘Body
				//if (body.ChildBodies.Count == 0) tmp.Add(body);
				//服务器更新所有Body，客户端只更新玩家的Body
				//if (CommonLib.MType < 2 || (CommonLib.MType == 2 && body.IsPlayer)) UpdateBody(body);
				UpdateBody(body);
			}
        }

		public void AddBody(ComponentBody componentBody)
		{
			Vector3 position = componentBody.Position;
			var point = new Point2((int)MathUtils.Floor(position.X / 8f), (int)MathUtils.Floor(position.Z / 8f));
			m_areaByComponentBody.Add(componentBody, point);
			if (!m_componentBodiesByArea.TryGetValue(point, out DynamicArray<ComponentBody> value))
			{
				value = new DynamicArray<ComponentBody>();
				m_componentBodiesByArea.Add(point, value);
			}
			value.Add(componentBody);
			if (m_idToBodyMap.ContainsKey(componentBody.CreatureID) || componentBody.CreatureID == 0)
            {
				componentBody.CreatureID = GenerateCreatureId();
            }
			m_idToBodyMap[componentBody.CreatureID] = componentBody;
			componentBody.PositionChanged += ComponentBody_PositionChanged;
		}

		public void RemoveBody(ComponentBody componentBody)
		{
			Point2 key = m_areaByComponentBody[componentBody];
			m_areaByComponentBody.Remove(componentBody);
			m_componentBodiesByArea[key].Remove(componentBody);
			m_idToBodyMap.Remove(componentBody.CreatureID);
			componentBody.PositionChanged -= ComponentBody_PositionChanged;
		}

		public void UpdateBody(ComponentBody componentBody)
		{
			Vector3 position = componentBody.Position;
			var point = new Point2((int)MathUtils.Floor(position.X / 8f), (int)MathUtils.Floor(position.Z / 8f));
			Point2 point2 = m_areaByComponentBody[componentBody];
			if (point != point2)
			{
				m_areaByComponentBody[componentBody] = point;
				m_componentBodiesByArea[point2].Remove(componentBody);
				if (!m_componentBodiesByArea.TryGetValue(point, out DynamicArray<ComponentBody> value))
				{
					value = new DynamicArray<ComponentBody>();
					m_componentBodiesByArea.Add(point, value);
				}
				value.Add(componentBody);
			}
		}

		public void ComponentBody_PositionChanged(ComponentFrame componentFrame)
		{
			UpdateBody((ComponentBody)componentFrame);
		}
	}
}
