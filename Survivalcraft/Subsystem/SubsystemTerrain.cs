using Engine;
using GameEntitySystem;
using System;
using System.Collections.Generic;
using TemplatesDatabase;
using Game.NetWork;
using System.Linq;
using Engine.Graphics;
namespace Game
{
	public class SubsystemTerrain : Subsystem, IDrawable, IUpdateable
	{

		public class UserOwnChunk
		{
			public string owner;
			public Point2 chunk;
			public UserOwnChunk(string a,Point2 b) { owner = a;chunk = b; }
		}

		public static bool TerrainRenderingEnabled = true;

		public static Dictionary<string, List<Point2>> UserChunks = new Dictionary<string, List<Point2>>();

		public static int MaxCanOwnChunkNum = 9;

		public Dictionary<Point3, bool> m_modifiedCells = new Dictionary<Point3, bool>();

		public DynamicArray<Point3> m_modifiedList = new DynamicArray<Point3>();

		public static Point3[] m_neighborOffsets = new Point3[7]
		{
			new Point3(0, 0, 0),
			new Point3(-1, 0, 0),
			new Point3(1, 0, 0),
			new Point3(0, -1, 0),
			new Point3(0, 1, 0),
			new Point3(0, 0, -1),
			new Point3(0, 0, 1)
		};

		public SubsystemGameWidgets m_subsystemViews;

		public SubsystemParticles m_subsystemParticles;

		public SubsystemPickables m_subsystemPickables;

		public SubsystemBlockBehaviors m_subsystemBlockBehaviors;

		public List<BlockDropValue> m_dropValues = new List<BlockDropValue>();

		public PrimitivesRenderer3D primitivesRenderer = new PrimitivesRenderer3D();

		public static int[] m_drawOrders = new int[2]
		{
			0,
			100
		};

		public SubsystemGameInfo SubsystemGameInfo
		{
			get;
			set;
		}

		public SubsystemAnimatedTextures SubsystemAnimatedTextures
		{
			get;
			set;
		}

		public SubsystemFurnitureBlockBehavior SubsystemFurnitureBlockBehavior
		{
			get;
			set;
		}

		public SubsystemPalette SubsystemPalette
		{
			get;
			set;
		}

		public Terrain Terrain
		{
			get;
			set;
		}

		public TerrainUpdater TerrainUpdater
		{
			get;
			set;
		}

		public TerrainRenderer TerrainRenderer
		{
			get;
			set;
		}

		public TerrainSerializer22 TerrainSerializer
		{
			get;
			set;
		}

		public ITerrainContentsGenerator TerrainContentsGenerator
		{
			get;
			set;
		}

		public BlockGeometryGenerator BlockGeometryGenerator
		{
			get;
			set;
		}

		public int[] DrawOrders => m_drawOrders;

		public UpdateOrder UpdateOrder => UpdateOrder.Terrain;

		private (Point2, int) FindMajority(IEnumerable<Point2> list)
        {
			Point2 current = default;
			int count = 0;
			foreach (Point2 p in list)
            {
				if (count == 0)
                {
					current = p;
					count++;
                }
				else if (p == current)
                {
					count++;
                }
				else
                {
					count--;
                }
            }
			return (current, count);
        }

		// 数据包大小：13 * 方块数量 （bytes）
		private void SendCell(Point3 b)
        {
			int value = Terrain.GetCellValueFast(b.X, b.Y, b.Z);
			CommonLib.Net.SendPackage(PackageFlag.ChangeCell, w =>
			{
				w.Put(b.X);
				w.Put((byte)b.Y);
				w.Put(b.Z);
				w.Put(value);
			});
        }

		public void RecieveCell(Package p)
        {
			var r = p.Reader;
			int x = r.GetInt();
			int y = r.GetByte();
			int z = r.GetInt();

			if (Terrain.GetChunkAtCell(x, z) != null)
            {
				int value = r.GetInt();
				ChangeCellNet(x, y, z, value, false);
			}
			else
            {
				(TerrainSerializer as TerrainSerializerNet).InvalidateChunk(x >> 4, z >> 4);
			}
		}

		// 数据包大小：8 + 6 * 方块数量 （bytes）
		// 需要所有方块在一个区块里
		private int SendCellMulti(Point2 chunk, IEnumerable<Point3> blocks)
        {
			var pack = CommonLib.Net.MakePackage(PackageFlag.ChangeCellMulti, w =>
			{
				w.PutPoint2(chunk);
				foreach (var b in blocks)
                {
					w.Put((byte)((b.X & 0xF) | ((b.Z & 0xF) << 4)));
					w.Put((byte)b.Y);
					w.Put(Terrain.GetCellValueFast(b.X, b.Y, b.Z));
                }
			});
			CommonLib.Net.SendPackage(pack);
			return pack.Writer.Length;
		}

		public void RecieveCellMulti(Package p)
        {
			var r = p.Reader;
			var chunk = r.GetPoint2();
			if (Terrain.GetChunkAtCoords(chunk.X, chunk.Y) != null)
			{
				while (!r.EndOfData)
				{
					int xz = r.GetByte();
					int y = r.GetByte();
					int value = r.GetInt();

					ChangeCellNet((chunk.X << 4) | (xz & 0xF), y, (chunk.Y << 4) | ((xz >> 4) & 0xF), value, false);
				}
			}
			else
            {
				(TerrainSerializer as TerrainSerializerNet).InvalidateChunk(chunk.X, chunk.Y);
            }
        }

		public void ProcessModifiedCells()
		{
			m_modifiedList.Clear();
			foreach (Point3 key in m_modifiedCells.Keys)
			{
				m_modifiedList.Add(key);
			}
			m_modifiedCells.Clear();

			if (CommonLib.WorkType != WorkType.Client)
            {
				for (int i = 0; i < m_modifiedList.Count; i++)
				{
					Point3 point = m_modifiedList.Array[i];
					for (int j = 0; j < m_neighborOffsets.Length; j++)
					{
						Point3 point2 = m_neighborOffsets[j];
						int cellContents = Terrain.GetCellContents(point.X + point2.X, point.Y + point2.Y, point.Z + point2.Z);
						SubsystemBlockBehavior[] blockBehaviors = m_subsystemBlockBehaviors.GetBlockBehaviors(cellContents);
						for (int k = 0; k < blockBehaviors.Length; k++)
						{
							blockBehaviors[k].OnNeighborBlockChanged(point.X + point2.X, point.Y + point2.Y, point.Z + point2.Z, point.X, point.Y, point.Z);
						}
					}
				}
			}

			if (CommonLib.WorkType == WorkType.Server && m_modifiedList.Count > 0)
            {
				(Point2 chunk, int count) = FindMajority(m_modifiedList.Select(b => Terrain.ToChunk(b.X, b.Z)));
				if (count > 1)
                {
					SendCellMulti(chunk, m_modifiedList.Where(b => Terrain.ToChunk(b.X, b.Z) == chunk));
					foreach (var b in m_modifiedList.Where(b => Terrain.ToChunk(b.X, b.Z) != chunk))
                    {
						SendCell(b);
                    }
                }
				else
                {
					foreach (var b in m_modifiedList)
                    {
						SendCell(b);
                    }
                }
            }
		}

		public TerrainRaycastResult? Raycast(Vector3 start, Vector3 end, bool useInteractionBoxes, bool skipAirBlocks, Func<int, float, bool> action)
		{
			float num = Vector3.Distance(start, end);
			if (num > 1000f)
			{
				Log.Warning("Terrain raycast too long, trimming.");
				end = start + 1000f * Vector3.Normalize(end - start);
			}
			Ray3 ray = new Ray3(start, Vector3.Normalize(end - start));
			float x = start.X;
			float y = start.Y;
			float z = start.Z;
			float x2 = end.X;
			float y2 = end.Y;
			float z2 = end.Z;
			int num2 = Terrain.ToCell(x);
			int num3 = Terrain.ToCell(y);
			int num4 = Terrain.ToCell(z);
			int num5 = Terrain.ToCell(x2);
			int num6 = Terrain.ToCell(y2);
			int num7 = Terrain.ToCell(z2);
			int num8 = (x < x2) ? 1 : ((x > x2) ? (-1) : 0);
			int num9 = (y < y2) ? 1 : ((y > y2) ? (-1) : 0);
			int num10 = (z < z2) ? 1 : ((z > z2) ? (-1) : 0);
			float num11 = MathUtils.Floor(x);
			float num12 = num11 + 1f;
			float num13 = ((x > x2) ? (x - num11) : (num12 - x)) / Math.Abs(x2 - x);
			float num14 = MathUtils.Floor(y);
			float num15 = num14 + 1f;
			float num16 = ((y > y2) ? (y - num14) : (num15 - y)) / Math.Abs(y2 - y);
			float num17 = MathUtils.Floor(z);
			float num18 = num17 + 1f;
			float num19 = ((z > z2) ? (z - num17) : (num18 - z)) / Math.Abs(z2 - z);
			float num20 = 1f / Math.Abs(x2 - x);
			float num21 = 1f / Math.Abs(y2 - y);
			float num22 = 1f / Math.Abs(z2 - z);
			while (true)
			{
				BoundingBox boundingBox = default;
				int collisionBoxIndex = 0;
				float? num23 = null;
				int cellValue = Terrain.GetCellValue(num2, num3, num4);
				int num24 = Terrain.ExtractContents(cellValue);
				if (num24 != 0 || !skipAirBlocks)
				{
					Ray3 ray2 = new Ray3(ray.Position - new Vector3(num2, num3, num4), ray.Direction);
                    float? num25 = BlocksManager.Blocks[num24].Raycast(ray2, this, cellValue, useInteractionBoxes, out int nearestBoxIndex, out BoundingBox nearestBox);
                    if (num25.HasValue && (!num23.HasValue || num25.Value < num23.Value))
					{
						num23 = num25;
						collisionBoxIndex = nearestBoxIndex;
						boundingBox = nearestBox;
					}
				}
				if (num23.HasValue && num23.Value <= num && (action == null || action(cellValue, num23.Value)))
				{
					int face = 0;
					Vector3 vector = start - new Vector3(num2, num3, num4) + num23.Value * ray.Direction;
					float num26 = float.MaxValue;
					float num27 = MathUtils.Abs(vector.X - boundingBox.Min.X);
					if (num27 < num26)
					{
						num26 = num27;
						face = 3;
					}
					num27 = MathUtils.Abs(vector.X - boundingBox.Max.X);
					if (num27 < num26)
					{
						num26 = num27;
						face = 1;
					}
					num27 = MathUtils.Abs(vector.Y - boundingBox.Min.Y);
					if (num27 < num26)
					{
						num26 = num27;
						face = 5;
					}
					num27 = MathUtils.Abs(vector.Y - boundingBox.Max.Y);
					if (num27 < num26)
					{
						num26 = num27;
						face = 4;
					}
					num27 = MathUtils.Abs(vector.Z - boundingBox.Min.Z);
					if (num27 < num26)
					{
						num26 = num27;
						face = 2;
					}
					num27 = MathUtils.Abs(vector.Z - boundingBox.Max.Z);
					if (num27 < num26)
					{
						num26 = num27;
						face = 0;
					}
					TerrainRaycastResult value = default;
					value.Ray = ray;
					value.Value = cellValue;
					value.CellFace = new CellFace
					{
						X = num2,
						Y = num3,
						Z = num4,
						Face = face
					};
					value.CollisionBoxIndex = collisionBoxIndex;
					value.Distance = num23.Value;
					return value;
				}
				if (num13 <= num16 && num13 <= num19)
				{
					if (num2 == num5)
					{
						break;
					}
					num13 += num20;
					num2 += num8;
				}
				else if (num16 <= num13 && num16 <= num19)
				{
					if (num3 == num6)
					{
						break;
					}
					num16 += num21;
					num3 += num9;
				}
				else
				{
					if (num4 == num7)
					{
						break;
					}
					num19 += num22;
					num4 += num10;
				}
			}
			return null;
		}

		public static List<Point2> GetAllUserOwnChunks(string Guid) {
			if (UserChunks.TryGetValue(Guid,out List<Point2> chunks)) {
				return chunks;
			}
			return new List<Point2>();
		}
		public static bool IsChunkHasOwner(Point2 coords,out string owner) {
			foreach (KeyValuePair<string, List<Point2>> item in UserChunks) {
				List<Point2> chunks = item.Value;
				if (chunks.Contains(coords)) {
					owner = item.Key;
					return true;
				}
			}
			owner = "";
			return false;
		}
		public List<TerrainChunk> GetVisibleChunks(Vector3 viewPosition, Vector3 viewDirection)
		{
			Vector3 vector = Vector3.Normalize(Vector3.Cross(viewDirection, Vector3.UnitY));
			Vector3 v = Vector3.Normalize(Vector3.Cross(viewDirection, vector));
			Vector3[] obj = new Vector3[6]
			{
				viewPosition,
				viewPosition + 6f * viewDirection,
				viewPosition + 6f * viewDirection - 6f * vector,
				viewPosition + 6f * viewDirection + 6f * vector,
				viewPosition + 6f * viewDirection - 2f * v,
				viewPosition + 6f * viewDirection + 2f * v
			};
			List<TerrainChunk> list = new List<TerrainChunk>();
			Vector3[] array = obj;
			for (int i = 0; i < array.Length; i++)
			{
				Vector3 vector2 = array[i];
				TerrainChunk chunkAtCell = Terrain.GetChunkAtCell(Terrain.ToCell(vector2.X), Terrain.ToCell(vector2.Z));
				if (chunkAtCell != null && chunkAtCell.State == TerrainChunkState.Valid && !list.Contains(chunkAtCell))
				{
					list.Add(chunkAtCell);
				}
			}
			return list;
		}
		
		public List<UserOwnChunk> GetVisibleUserOwnChunks(PlayerData playerData)
		{
			List<UserOwnChunk> userOwnChunks = new List<UserOwnChunk>();
			List<TerrainChunk> terrainChunks = GetVisibleChunks(playerData.GameWidget.ActiveCamera.ViewPosition, playerData.GameWidget.ActiveCamera.ViewPosition);
			foreach (KeyValuePair<string,List<Point2>> items in UserChunks) {
				List<Point2> points = items.Value;
				for (int j=0;j<terrainChunks.Count;j++) {
					if (points.Contains(terrainChunks[j].Coords)) { userOwnChunks.Add(new UserOwnChunk( items.Key,terrainChunks[j].Origin)); break; }
				}
			}
			return userOwnChunks;
		}
		
		public static bool IsChunkAllowToModify(Vector3 vector, string fromPlayer = "")
		{
			Point2 point = Terrain.ToChunk(new Vector2(vector.X, vector.Z));
			bool flag = IsChunkHasOwner(point, out string owner);
			if (flag && owner != fromPlayer) return false;
			return true;
		}

		public void ChangeCellNet(int x, int y, int z, int value, bool updateModificationCounter = true)
        {
			int cellValueFast = Terrain.GetCellValueFast(x, y, z);
			value = Terrain.ReplaceLight(value, 0);
			cellValueFast = Terrain.ReplaceLight(cellValueFast, 0);
			if (value == cellValueFast)
			{
				return;
			}
			Terrain.SetCellValueFast(x, y, z, value);
			TerrainChunk chunkAtCell = Terrain.GetChunkAtCell(x, z);
			if (chunkAtCell != null)
			{
				if (updateModificationCounter)
				{
					chunkAtCell.ModificationCounter++;
				}
				TerrainUpdater.DowngradeChunkNeighborhoodState(chunkAtCell.Coords, 1, TerrainChunkState.InvalidLight, forceGeometryRegeneration: false);
			}
			m_modifiedCells[new Point3(x, y, z)] = true;
			int num = Terrain.ExtractContents(cellValueFast);
			int num2 = Terrain.ExtractContents(value);
			if (num2 != num)
			{
				SubsystemBlockBehavior[] blockBehaviors = m_subsystemBlockBehaviors.GetBlockBehaviors(num);
				for (int i = 0; i < blockBehaviors.Length; i++)
				{
					blockBehaviors[i].OnBlockRemoved(cellValueFast, value, x, y, z);
				}
				SubsystemBlockBehavior[] blockBehaviors2 = m_subsystemBlockBehaviors.GetBlockBehaviors(num2);
				for (int j = 0; j < blockBehaviors2.Length; j++)
				{
					blockBehaviors2[j].OnBlockAdded(value, cellValueFast, x, y, z);
				}
			}
			else
			{
				SubsystemBlockBehavior[] blockBehaviors3 = m_subsystemBlockBehaviors.GetBlockBehaviors(num2);
				for (int k = 0; k < blockBehaviors3.Length; k++)
				{
					blockBehaviors3[k].OnBlockModified(value, cellValueFast, x, y, z);
				}
			}
		}

		public void ChangeCell(int x, int y, int z, int value, bool updateModificationCounter = true)
		{
			if (CommonLib.WorkType == WorkType.Client) return;

			ChangeCellNet(x, y, z, value, updateModificationCounter);
		}
		
		public void DestroyCell(int toolLevel, int x, int y, int z, int newValue, bool noDrop, bool noParticleSystem)
		{
			int cellValue = Terrain.GetCellValue(x, y, z);
			int num = Terrain.ExtractContents(cellValue);
			Block block = BlocksManager.Blocks[num];
			if (num != 0)
			{
				bool showDebris = true;
				if (!noDrop)
				{
					m_dropValues.Clear();
					block.GetDropValues(this, cellValue, newValue, toolLevel, m_dropValues, out showDebris);
					for (int i = 0; i < m_dropValues.Count; i++)
					{
						BlockDropValue dropValue = m_dropValues[i];
						if (dropValue.Count > 0)
						{
							SubsystemBlockBehavior[] blockBehaviors = m_subsystemBlockBehaviors.GetBlockBehaviors(Terrain.ExtractContents(dropValue.Value));
							for (int j = 0; j < blockBehaviors.Length; j++)
							{
								blockBehaviors[j].OnItemHarvested(x, y, z, cellValue, ref dropValue, ref newValue);
							}
							if (dropValue.Count > 0 && Terrain.ExtractContents(dropValue.Value) != 0)
							{
								Vector3 position = new Vector3(x, y, z) + new Vector3(0.5f);
								m_subsystemPickables.AddPickable(dropValue.Value, dropValue.Count, position, null, null);
							}
						}
					}
				}
				if (showDebris && !noParticleSystem && m_subsystemViews.CalculateDistanceFromNearestView(new Vector3(x, y, z)) < 16f)
				{
					m_subsystemParticles.AddParticleSystem(block.CreateDebrisParticleSystem(this, new Vector3((float)x + 0.5f, (float)y + 0.5f, (float)z + 0.5f), cellValue, 1f));
				}
			}
			ChangeCell(x, y, z, newValue);
		}

		public void Draw(Camera camera, int drawOrder)
		{
			if (TerrainRenderingEnabled)
			{
				if (drawOrder == m_drawOrders[0])
				{
					TerrainUpdater.PrepareForDrawing(camera);
					TerrainRenderer.PrepareForDrawing(camera);
					TerrainRenderer.DrawOpaque(camera);
					TerrainRenderer.DrawAlphaTested(camera);
				}
				else if (drawOrder == m_drawOrders[1])
				{
					TerrainRenderer.DrawTransparent(camera);
				}
			}
			if (CommonLib.WorkType != WorkType.Local)
			{
				PlayerData playerData = ProjectNet.subsystemPlayers.PlayersData.Where(t => t.IsMainPlayer == true).FirstOrDefault();
				Color color = Color.Red;
				FlatBatch3D flatBatch3D = primitivesRenderer.FlatBatch();
				List<UserOwnChunk> chunks = GetVisibleUserOwnChunks(playerData);
				for (int i = 0; i < chunks.Count; i++)
				{
					Point2 chunk = chunks[i].chunk;
					if (playerData.PlayerGUID==chunks[i].owner) color = Color.Green;
					flatBatch3D.QueueBoundingBox(new BoundingBox(new Vector3(chunk.X, 0, chunk.Y), new Vector3((chunk.X + 16), 256, (chunk.Y + 16))), color);
				}
				primitivesRenderer.Flush(camera.ViewProjectionMatrix);
			}
		}

		public void Update(float dt)
		{
			TerrainUpdater.Update();
			ProcessModifiedCells();
		}

		public override void Load(ValuesDictionary valuesDictionary)
		{
			m_subsystemViews = base.Project.FindSubsystem<SubsystemGameWidgets>(throwOnError: true);
			SubsystemGameInfo = base.Project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
			m_subsystemParticles = base.Project.FindSubsystem<SubsystemParticles>(throwOnError: true);
			m_subsystemPickables = base.Project.FindSubsystem<SubsystemPickables>(throwOnError: true);
			m_subsystemBlockBehaviors = base.Project.FindSubsystem<SubsystemBlockBehaviors>(throwOnError: true);
			SubsystemAnimatedTextures = base.Project.FindSubsystem<SubsystemAnimatedTextures>(throwOnError: true);
			SubsystemFurnitureBlockBehavior = base.Project.FindSubsystem<SubsystemFurnitureBlockBehavior>(throwOnError: true);
			SubsystemPalette = base.Project.FindSubsystem<SubsystemPalette>(throwOnError: true);
			Terrain = new Terrain();
			TerrainRenderer = new TerrainRenderer(this);
			TerrainUpdater = new TerrainUpdater(this);
			if (CommonLib.WorkType != WorkType.Client)
			{
				TerrainSerializer = new TerrainSerializer22(Terrain, SubsystemGameInfo.DirectoryName);
			}
			else
			{
				TerrainSerializer = new TerrainSerializerNet(Terrain);
			}
			BlockGeometryGenerator = new BlockGeometryGenerator(Terrain, this, base.Project.FindSubsystem<SubsystemElectricity>(throwOnError: true), SubsystemFurnitureBlockBehavior, base.Project.FindSubsystem<SubsystemMetersBlockBehavior>(throwOnError: true), SubsystemPalette);
			if (string.CompareOrdinal(SubsystemGameInfo.WorldSettings.OriginalSerializationVersion, "2.1") <= 0)
			{
				TerrainGenerationMode terrainGenerationMode = SubsystemGameInfo.WorldSettings.TerrainGenerationMode;
				if (terrainGenerationMode == TerrainGenerationMode.FlatContinent || terrainGenerationMode == TerrainGenerationMode.FlatIsland)
				{
					TerrainContentsGenerator = new TerrainContentsGeneratorFlat(this);
				}
				else
				{
					TerrainContentsGenerator = new TerrainContentsGenerator21(this);
				}
			}
			else
			{
				TerrainGenerationMode terrainGenerationMode2 = SubsystemGameInfo.WorldSettings.TerrainGenerationMode;
				if (terrainGenerationMode2 == TerrainGenerationMode.FlatContinent || terrainGenerationMode2 == TerrainGenerationMode.FlatIsland)
				{
					TerrainContentsGenerator = new TerrainContentsGeneratorFlat(this);
				}
				else
				{
					TerrainContentsGenerator = new TerrainContentsGenerator22(this);
				}
			}

			//加载用户拥有的区块
			UserChunks.Clear();
			foreach (ValuesDictionary valuePairs in valuesDictionary.GetValue<ValuesDictionary>("UserChunks").Values)
			{
				List<Point2> points = new List<Point2>();
				UserChunks.Add(valuePairs.GetValue<string>("PlayerGuid"), points);
				foreach (Point2 point2 in valuePairs.GetValue<ValuesDictionary>("Chunks").Values)
				{
					points.Add(point2);
				}
			}
		}

		public override void Save(ValuesDictionary valuesDictionary)
		{
			TerrainUpdater.UpdateEvent.WaitOne();
			try
			{
				TerrainChunk[] allocatedChunks = Terrain.AllocatedChunks;
				foreach (TerrainChunk chunk in allocatedChunks)
				{
					TerrainSerializer.SaveChunk(chunk);
				}
			}
			finally
			{
				TerrainUpdater.UpdateEvent.Set();
			}

			ValuesDictionary values1 = new ValuesDictionary();
			int i = 0;
			foreach (KeyValuePair<string, List<Point2>> pairs in UserChunks) {
				ValuesDictionary pairs1 = new ValuesDictionary();
				ValuesDictionary pairs2 = new ValuesDictionary();
				values1.SetValue(i++.ToString(),pairs1);
				pairs1.SetValue("PlayerGuid",pairs.Key);
				for (int j=0;j<pairs.Value.Count;j++) {
					pairs2.SetValue(j.ToString(),pairs.Value[j]);
				}
				pairs1.SetValue("Chunks",pairs2);
			}
			valuesDictionary.SetValue("UserChunks",values1);

		}

		public override void Dispose()
		{
			if(TerrainRenderer!=null)TerrainRenderer.Dispose();
			if(TerrainUpdater!=null)TerrainUpdater.Dispose();
			if(TerrainSerializer!=null)TerrainSerializer.Dispose();
			if(Terrain!=null)Terrain.Dispose();
		}
	}
}
