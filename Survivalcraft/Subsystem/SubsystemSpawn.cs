using Engine;
using Engine.Serialization;
using Game.NetWork;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;
using TemplatesDatabase;

namespace Game
{
	public class SubsystemSpawn : Subsystem, IUpdateable
	{
		public SubsystemGameInfo m_subsystemGameInfo;

		public SubsystemPlayers m_subsystemPlayers;

		public SubsystemGameWidgets m_subsystemViews;

		public SubsystemTerrain m_subsystemTerrain;

		public SubsystemTime m_subsystemTime;

		public Random m_random = new Random();

		public double m_nextDiscardOldChunksTime = 1.0;

		public double m_nextVisitedTime = 1.0;

		public double m_nextChunkSpawnTime = 1.0;

		public double m_nextDespawnTime = 1.0;

		public Dictionary<Point2, SpawnChunk> m_chunks = new Dictionary<Point2, SpawnChunk>();

		public Dictionary<ComponentSpawn, bool> m_spawns = new Dictionary<ComponentSpawn, bool>();

		public const float MaxChunkAge = 76800f;

		public const float VisitedRadius = 8f;

		public const float SpawnRadius = 40f;

		public const float DespawnRadius = 52f;

		public Dictionary<ComponentSpawn, bool>.KeyCollection Spawns => m_spawns.Keys;

		public UpdateOrder UpdateOrder => UpdateOrder.Default;

		public event Action<SpawnChunk> SpawningChunk;

		public Dictionary<Point2, List<Entity>> ToSaveList = new Dictionary<Point2, List<Entity>>();

		public SpawnChunk GetSpawnChunk(Point2 point)
		{
			m_chunks.TryGetValue(point, out SpawnChunk value);
			return value;
		}

		public void Update(float dt)
		{
            if (CommonLib.WorkType == WorkType.Client) return;

            if (m_subsystemTime.GameTime >= m_nextDiscardOldChunksTime)
			{
				m_nextDiscardOldChunksTime = m_subsystemTime.GameTime + 60.0;
				DiscardOldChunks();
			}
			if (m_subsystemTime.GameTime >= m_nextVisitedTime)
			{
				m_nextVisitedTime = m_subsystemTime.GameTime + 5.0;
				UpdateLastVisitedTime();
			}
			if (m_subsystemTime.GameTime >= m_nextChunkSpawnTime)
			{
				m_nextChunkSpawnTime = m_subsystemTime.GameTime + 4.0;
				SpawnChunks();
			}
			if (m_subsystemTime.GameTime >= m_nextDespawnTime)
			{
				m_nextDespawnTime = m_subsystemTime.GameTime + 2.0;
				DespawnChunks();
			}

        }

        public override void Load(ValuesDictionary valuesDictionary)
		{
			m_subsystemGameInfo = Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_subsystemPlayers = Project.FindSubsystem<SubsystemPlayers>(throwOnError: true);
			m_subsystemViews = Project.FindSubsystem<SubsystemGameWidgets>(throwOnError: true);
			m_subsystemTerrain = Project.FindSubsystem<SubsystemTerrain>(throwOnError: true);
			m_subsystemTime = Project.FindSubsystem<SubsystemTime>(throwOnError: true);
            foreach (KeyValuePair<string, object> item in valuesDictionary.GetValue<ValuesDictionary>("Chunks"))
			{
				var valuesDictionary2 = (ValuesDictionary)item.Value;
                var spawnChunk = new SpawnChunk
                {
                    Point = HumanReadableConverter.ConvertFromString<Point2>(item.Key),
                    IsSpawned = valuesDictionary2.GetValue<bool>("IsSpawned"),
                    LastVisitedTime = valuesDictionary2.GetValue<double>("LastVisitedTime")
                };
				m_chunks[spawnChunk.Point] = spawnChunk;
			}
		}

		public override void Save(ValuesDictionary valuesDictionary)
		{
			var valuesDictionary2 = new ValuesDictionary();
			valuesDictionary.SetValue("Chunks", valuesDictionary2);
			foreach (SpawnChunk value2 in m_chunks.Values)
			{
				if (value2.LastVisitedTime.HasValue)
				{
					var valuesDictionary3 = new ValuesDictionary();
					valuesDictionary2.SetValue(HumanReadableConverter.ConvertToString(value2.Point), valuesDictionary3);
					valuesDictionary3.SetValue("IsSpawned", value2.IsSpawned);
					valuesDictionary3.SetValue("LastVisitedTime", value2.LastVisitedTime.Value);
				}
			}

            if (ToSaveList.Count > 0)
            {
                foreach (var c in ToSaveList)
                {
                    var spawnListFilePath = Storage.CombinePaths(GetEntityDataDir(), $"{c.Key}.dat");
					ValuesDictionary vd = new ValuesDictionary();
                    Project.SaveEntities(c.Value).Save(vd);
                    using (var stream = Storage.OpenFile(spawnListFilePath, OpenFileMode.CreateOrOpen))
                    {
                        stream.SetLength(0);
						var data = vd.ToMessagePack();
                        stream.Write(data, 0, data.Length);
                    }

                    // 测试用的
#if NOGUI
                            using (Stream stream = Storage.OpenFile(Storage.CombinePaths(GetEntityDataDir(), $"{c.Key}.json"), OpenFileMode.Create))
                            {
                                StreamWriter streamWriter = new StreamWriter(stream);
                                streamWriter.Write(vd.ToJsonText());
                                streamWriter.Dispose();
                            }

#endif


                }
                ToSaveList.Clear();
            }
        }
        public string GetEntityDataDir()
        {
            string entityFileDir = Storage.CombinePaths(m_subsystemGameInfo.DirectoryName, $"SpawnEntities/");
            if (!Storage.DirectoryExists(entityFileDir)) Storage.CreateDirectory(entityFileDir);
            return entityFileDir;
        }
        public override void OnEntityAdded(Entity entity)
		{
			foreach (ComponentSpawn item in entity.FindComponents<ComponentSpawn>())
			{
				m_spawns.Add(item, value: true);
			}
		}

		public override void OnEntityRemoved(Entity entity)
		{
			foreach (ComponentSpawn item in entity.FindComponents<ComponentSpawn>())
			{
				m_spawns.Remove(item);
			}
		}

		public SpawnChunk GetOrCreateSpawnChunk(Point2 point)
		{
			SpawnChunk spawnChunk = GetSpawnChunk(point);
			if (spawnChunk == null)
			{
				spawnChunk = new SpawnChunk
				{
					Point = point
				};
				m_chunks.Add(point, spawnChunk);
			}
			return spawnChunk;
		}

		public void DiscardOldChunks()
		{
			var list = new List<Point2>();
			foreach (SpawnChunk value in m_chunks.Values)
			{
				if (!value.LastVisitedTime.HasValue || m_subsystemGameInfo.TotalElapsedGameTime - value.LastVisitedTime.Value > 76800.0)
				{
					list.Add(value.Point);
				}
			}
			foreach (Point2 item in list)
			{
				// Console.WriteLine($"remove chunk {item}");
				m_chunks.Remove(item);
			}
		}

		public void UpdateLastVisitedTime()
		{
			foreach (ComponentPlayer componentPlayer in m_subsystemPlayers.ComponentPlayers)
			{
				var v = new Vector2(componentPlayer.ComponentBody.Position.X, componentPlayer.ComponentBody.Position.Z);
				Vector2 p = v - new Vector2(8f);
				Vector2 p2 = v + new Vector2(8f);
				Point2 point = Terrain.ToChunk(p);
				Point2 point2 = Terrain.ToChunk(p2);
				for (int i = point.X; i <= point2.X; i++)
				{
					for (int j = point.Y; j <= point2.Y; j++)
					{
						SpawnChunk spawnChunk = GetSpawnChunk(new Point2(i, j));
						if (spawnChunk != null)
						{
							spawnChunk.LastVisitedTime = m_subsystemGameInfo.TotalElapsedGameTime;
						}
					}
				}
			}
		}

		public void SpawnChunks()
		{
            var list = new List<SpawnChunk>();
			foreach (GameWidget gameWidget in m_subsystemViews.GameWidgets)
			{
				var v = new Vector2(gameWidget.ActiveCamera.ViewPosition.X, gameWidget.ActiveCamera.ViewPosition.Z);
				Vector2 p = v - new Vector2(40f);
				Vector2 p2 = v + new Vector2(40f);
				Point2 point = Terrain.ToChunk(p);
				Point2 point2 = Terrain.ToChunk(p2);
				for (int i = point.X; i <= point2.X; i++)
				{
					for (int j = point.Y; j <= point2.Y; j++)
					{
						var v2 = new Vector2((i + 0.5f) * 16f, (j + 0.5f) * 16f);
						if (Vector2.DistanceSquared(v, v2) < 1600f)
						{
							TerrainChunk chunkAtCell = m_subsystemTerrain.Terrain.GetChunkAtCell(Terrain.ToCell(v2.X), Terrain.ToCell(v2.Y));
							if (chunkAtCell != null && chunkAtCell.State > TerrainChunkState.InvalidPropagatedLight)
							{
								var point3 = new Point2(i, j);
								SpawnChunk orCreateSpawnChunk = GetOrCreateSpawnChunk(point3);
                                var spawnListFilePath = Storage.CombinePaths(GetEntityDataDir(), $"{point3}.dat");

								if(orCreateSpawnChunk.IsSpawned == true)
								{
									continue;
								}
								// Console.WriteLine($"load chunk entity {point3} ");

                                //加载缓存的生物数据
                                if (Storage.FileExists(spawnListFilePath))
                                {
                                    using (var stream = Storage.OpenFile(spawnListFilePath, OpenFileMode.Read))
                                    {
                                        ValuesDictionary vd = new ValuesDictionary();
                                        var data = new byte[stream.Length];
                                        stream.Read(data, 0, data.Length);
                                        vd.ApplyOverridesUseMessagePack(data);
                                        var enlist = new EntityDataList(GameManager.Project.GameDatabase, vd, true);
                                        var elist = GameManager.Project.LoadEntities(enlist);
										foreach(var entity in elist)
										{
											// Console.WriteLine($"add entity {entity.EntityId}");
											GameManager.Project.AddEntity(entity);
                                        }
                                    }
                                   // GameManager.Project.AddEntities(orCreateSpawnChunk.SpawnsData);
                                }
                                SpawningChunk?.Invoke(orCreateSpawnChunk);
                                orCreateSpawnChunk.SpawnsData.Clear();
                                orCreateSpawnChunk.IsSpawned = true;
							}
						}
					}
				}
			}
		}

        public void SpawnEntity(string templateName, Vector3 position, bool ConstantSpawn)
        {
            if (CommonLib.WorkType == WorkType.Client) return;
            try
            {
                Entity entity = DatabaseManager.CreateEntity(Project, templateName, throwIfNotFound: true);
                ComponentBody componentBody = entity.FindComponent<ComponentBody>(throwOnError: true);
                componentBody.Position = position;
                componentBody.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, m_random.Float(0f, (float)Math.PI * 2f));
                ComponentCreature componentCreature = entity.FindComponent<ComponentCreature>();
                if (componentCreature != null)
                {
                    componentCreature.ConstantSpawn = ConstantSpawn;
                }
                Project.AddEntity(entity);
            }
            catch (Exception ex)
            {
                // Log.Error($"未能生成实体 \"{templateName}\". 原因: {ex.Message}");
            }
        }

        public void DespawnChunks()
		{
            var list = new List<ComponentSpawn>();
			foreach (ComponentSpawn key in m_spawns.Keys)
			{
				if (key.AutoDespawn && !key.IsDespawning)
				{
					bool flag = true;
					Vector3 position = key.ComponentFrame.Position;
					var v = new Vector2(position.X, position.Z);
					foreach (ComponentPlayer componentPlayer in m_subsystemPlayers.ComponentPlayers)
					{
						Vector3 viewPosition = componentPlayer.ComponentBody.Position;
						var v2 = new Vector2(viewPosition.X, viewPosition.Z);
						if (Vector2.DistanceSquared(v, v2) <= 2704f)
						{
							flag = false;
							break;
						}
					}
					if (flag)
					{
						list.Add(key);
					}
				}
			}

            foreach (ComponentSpawn item in list)
            {
                Point2 point = Terrain.ToChunk(item.ComponentFrame.Position.XZ);
				var chunkSpawn = GetOrCreateSpawnChunk(point);
                chunkSpawn.SpawnsData.Add(item.Entity);
				chunkSpawn.IsSpawned = false;

				// Console.WriteLine($"remove chunk {point}");
                item.Despawn();
                item.Despawned += obj => {
                    Vector3 p = obj.ComponentFrame.Position;
                    Point2 cd = Terrain.ToChunk(new Vector2(p.X, p.Z));
                    if (!ToSaveList.TryGetValue(cd, out var elist))
                    {
                        elist = new List<Entity>();
                        ToSaveList.Add(cd, elist);
                    }
                    if(!elist.Contains(obj.Entity))elist.Add(obj.Entity);
                };
            }
        }
	}
}
