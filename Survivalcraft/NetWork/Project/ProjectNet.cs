using Engine;
using Engine.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TemplatesDatabase;
using GameEntitySystem;
using System.IO;
using System.IO.Compression;

namespace Game.NetWork
{
	public class ProjectNet : Project
	{
		public static bool readyToLoad = false;
		Dictionary<string, Subsystem> dictionary = new Dictionary<string, Subsystem>();
		ProjectData projectData;
		public static SubsystemPlayers subsystemPlayers;
		public GameScreen gameScreen;
		public SpawnDialog spawnDialog = new SpawnDialog();
		public ProjectNet(GameDatabase gameDatabase, ProjectData projectData)
		{
			try
			{
				gameScreen = ScreensManager.FindScreen<GameScreen>("Game");
				dictionary.Clear();
				this.projectData = projectData;
				m_gameDatabase = gameDatabase;
				m_projectTemplate = projectData.ValuesDictionary.DatabaseObject;
				foreach (ValuesDictionary item in from x in projectData.ValuesDictionary.Values
												  select x as ValuesDictionary into x
												  where x != null && x.DatabaseObject != null && x.DatabaseObject.Type == gameDatabase.MemberSubsystemTemplateType
												  select x)
				{
					bool value = item.GetValue<bool>("IsOptional");
					string value2 = item.GetValue<string>("Class");
					Type type = TypeCache.FindType(value2, skipSystemAssemblies: false, !value);
					if (type != null)
					{
						object obj;
						try
						{
							obj = Activator.CreateInstance(type);
						}
						catch (TargetInvocationException ex)
						{
							throw ex.InnerException;
						}
						Subsystem subsystem = obj as Subsystem;
						if (subsystem == null)
						{
							throw new InvalidOperationException($"Type \"{value2}\" cannot be used as a subsystem because it does not inherit from Subsystem class.");
						}
						subsystem.Initialize(this, item);
						dictionary.Add(item.DatabaseObject.Name, subsystem);
						m_subsystems.Add(subsystem);
					}
				}
				if (!CommonLib.NetWorkClient._connected) Load(dictionary, projectData);
				else
				{
					spawnDialog.LargeMessage = "获取服务器存档数据";
					spawnDialog.Progress = 0.2f;
					Package package = new Package(CommonLib.PackageFlag.SubsystemTerrain);
					CommonLib.NetWorkClient.SendPackage(package);
					DialogsManager.ShowDialog(gameScreen, spawnDialog);
				}
			}
			catch (Exception e)
			{

				try
				{
					Dispose();
				}
				catch (Exception)
				{
				}
				throw;
			}

		}
		public void PlayNet()
		{
			Load(dictionary, projectData);
			readyToLoad = true;
		}
		public override void Update()
		{
			if (CommonLib.NetWorkClient._connected)
			{//客户端处理服务器发过来的包
				while (CommonLib.NetWorkClient.NextPackage(out Package p))
				{
					DealServerPackage(p);
				}
			}
			else if (CommonLib.NetWorkServer.isServer)
			{//服务端处理客户端发过来的包
				while (CommonLib.NetWorkServer.NextPackage(out Package p, out Client con))
				{
					DealClientPackage(p, con);
				}
			}
		}

		public void DealServerPackage(Package p)
		{

			switch (p.packageHeader.Flag)
			{
				case CommonLib.PackageFlag.SubsystemTerrain:
					{
						spawnDialog.LargeMessage = "解包服务器存档数据";
						spawnDialog.Progress = 0.25f;
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						subsystemTerrain.Terrain = new Terrain();
						subsystemTerrain.TerrainSerializer = new TerrainSerializerNet(subsystemTerrain.Terrain, CommonLib.Decompress(p.Data));
						Package package = new Package(CommonLib.PackageFlag.GetPlayer);
						CommonLib.NetWorkClient.SendPackage(package);
						spawnDialog.LargeMessage = "获取玩家数据";
						spawnDialog.Progress = 0.3f;
						break;
					}
				case CommonLib.PackageFlag.GetPlayer:
					{
						spawnDialog.LargeMessage = "加载Subsystem";
						spawnDialog.Progress = 0.4f;
						PlayNet();
						CommonLib.DeSerializePlayerData(p.Data, this, p.vector == Vector3.One, p.Guid == SettingsManager.UserId);
						Package package = new Package(CommonLib.PackageFlag.PlayerMsgList);
						CommonLib.NetWorkClient.SendPackage(package);
						break;
					}
				case CommonLib.PackageFlag.PlayerInput:
					{
						//处理接收到的输入操作
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							componentPlayer.ComponentBody.Position = p.packageData.vector3;
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.Data, componentPlayer);
							componentPlayer.ComponentInput.HandleNetInput(ref playerInput);
						}

						break;
					}
				case CommonLib.PackageFlag.PlayerDig:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
						}

						break;
					}
				case CommonLib.PackageFlag.LoadChunkBlocks:
					{


						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						CommonLib.DeSerializeTerrainChunks(p.Data, subsystemTerrain, subsystemSky);
						break;
					}
				case CommonLib.PackageFlag.Place:
					{
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						SubsystemAudio subsystemAudio = FindSubsystem<SubsystemAudio>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializePlace(p.Data, subsystemTerrain, subsystemAudio);
						}
						break;
					}
				case CommonLib.PackageFlag.PlayerAim:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlayerAim(p.Data, componentPlayer);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryAdd:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializeInventoryAdd(p.Data, componentPlayer);
						}

						break;
					}
				case CommonLib.PackageFlag.InventoryRemove:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializeInventoryRemove(p.Data, componentPlayer);
						}

						break;
					}
				case CommonLib.PackageFlag.InventoryDropAll:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							componentPlayer.ComponentMiner.Inventory.DropNetAllItems(p.vector);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryDropItem:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializeInventoryDropItem(p.Data, componentPlayer.ComponentMiner.Inventory);
						}
						break;
					}
				case CommonLib.PackageFlag.Pickable:
					{
						SubsystemPickables subsystemPickables = FindSubsystem<SubsystemPickables>();
						CommonLib.DeSerializePickable(p.Data, subsystemPickables);
						break;
					}
				case CommonLib.PackageFlag.PickableRemove:
					{
						SubsystemPickables subsystemPickables = FindSubsystem<SubsystemPickables>();
						CommonLib.DeSerializePickableRemove(p.Data, subsystemPickables);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsg:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsgList:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsgList(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.ComponentBody:
					{
						SubsystemCreatureSpawn subsystemCreatureSpawn = FindSubsystem<SubsystemCreatureSpawn>();
						CommonLib.DeSerializeComponentbody(p.Data, subsystemCreatureSpawn);
						break;
					}
				case CommonLib.PackageFlag.PlayerHit:
					{
						SubsystemBodies subsystemBodies = FindSubsystem<SubsystemBodies>();
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerHit(p.Data, player, subsystemBodies);
						break;
					}
				case CommonLib.PackageFlag.PlayerUse:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerUse(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.SpawnEntity:
					{
						SubsystemSpawn subsystemSpawn = FindSubsystem<SubsystemSpawn>();
						CommonLib.DeSerializeSpawnEntity(p.Data, subsystemSpawn);
						break;
					}
				case CommonLib.PackageFlag.DeSpawnEntity:
					{
						SubsystemSpawn subsystemSpawn = FindSubsystem<SubsystemSpawn>();
						CommonLib.DeSerializeDeSpawnEntity(p.Data, subsystemSpawn);
						break;
					}
				case CommonLib.PackageFlag.SubsystemGrass:
					{
						SubsystemGrassBlockBehavior subsystemSpawn = FindSubsystem<SubsystemGrassBlockBehavior>();
						subsystemSpawn.NetUpdate();
						break;
					}
				case CommonLib.PackageFlag.SubsystemPlantOnPoll:
					{
						SubsystemPlantBlockBehavior subsystemSpawn = FindSubsystem<SubsystemPlantBlockBehavior>();
						CommonLib.DeSerializeSubssytemPlantOnPoll(p.Data, subsystemSpawn);
						break;
					}
				case CommonLib.PackageFlag.SubsystemPlantUpdate:
					{
						SubsystemPlantBlockBehavior subsystemSpawn = FindSubsystem<SubsystemPlantBlockBehavior>();
						subsystemSpawn.NetUpdate();
						break;
					}
				case CommonLib.PackageFlag.MakeLightningStrike:
					{
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
						break;
					}
				default: break;
			}
		}



		public void DealClientPackage(Package p, Client con)
		{
			switch (p.packageHeader.Flag)
			{
				case CommonLib.PackageFlag.Hello:
					{
						Package package1 = new Package(CommonLib.PackageFlag.Hello);
						con.GUID = p.Guid;
						package1.Data = System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(this));
						PlayerData playerData2 = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault();
						NetWorkServer.ClientRemoved = (Guid) => {
							ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == Guid).FirstOrDefault();
							if (componentPlayer != null)
							{
								componentPlayer.PlayerData.IsOnline = false;
								playerData2.ComponentPlayer.GameWidget.messageWidget.AddMsg(componentPlayer.PlayerData.Name + " 退出游戏");
								componentPlayer.ComponentSpawn.Despawn();
								subsystemPlayers.m_playersData.Remove(componentPlayer.PlayerData);
							}
						};
						CommonLib.NetWorkServer.SendPackage(package1, con);

						break;
					}
				case CommonLib.PackageFlag.SubsystemTerrain:
					{
						Package package1 = new Package(CommonLib.PackageFlag.SubsystemTerrain);
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						package1.Data = CommonLib.Compress(subsystemTerrain.TerrainSerializer.m_stream);
						Log.Information("compress end len:" + package1.Data.Length);
						CommonLib.NetWorkServer.SendPackage(package1, con);
						break;
					}
				case CommonLib.PackageFlag.GetPlayer:
					{
						Package package1 = new Package(CommonLib.PackageFlag.GetPlayer);
						PlayerData playerData = null; bool flag = false;
						foreach (PlayerData playerData1 in subsystemPlayers.PlayersData)
						{
							if (playerData1.PlayerGUID == p.Guid)
							{
								playerData = playerData1;
								flag = true; break;
							}
						}
						if (!flag)
						{
							playerData = new PlayerData(this);
							playerData.SpawnsCount = 1;
							playerData.PlayerClass = PlayerClass.Male;
							playerData.PlayerGUID = p.Guid;
							playerData.PlayerIndex = subsystemPlayers.PlayersData.Count;
							playerData.SpawnPosition = subsystemPlayers.PlayersData[0].SpawnPosition + new Vector3(3, 0, 3);
							subsystemPlayers.AddPlayerData(playerData);
						}
						else package1.packageData.vector3 = Vector3.One;
						package1.Guid = p.packageData.GUID;
						package1.Data = CommonLib.SerializePlayerData(playerData);
						PlayerData playerData2 = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault();
						CommonLib.NetWorkServer.SendPackage(package1, con, true);
						playerData2.ComponentPlayer.GameWidget.messageWidget.AddMsg(playerData.Name + " 加入游戏");
						break;
					}
				case CommonLib.PackageFlag.PlayerInput:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						//处理接收到的输入操作
						con.isReady = true;
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							componentPlayer.ComponentBody.Position = p.packageData.vector3;
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.Data, componentPlayer);
							componentPlayer.ComponentInput.HandleNetInput(ref playerInput);
						}
						break;
					}
				case CommonLib.PackageFlag.PlayerDig:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
						}
						break;
					}
				case CommonLib.PackageFlag.LoadChunkBlocks:
					{
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						List<Point2> points = CommonLib.DeSerialiszePoint2List(p.Data);
						List<TerrainChunk> terrainChunks = new List<TerrainChunk>();
						foreach (Point2 point in points)
						{
							TerrainChunk terrainChunk = subsystemTerrain.Terrain.GetChunkAtCoords(point.X, point.Y);
							terrainChunks.Add(terrainChunk);
						}
						Package package = new Package(CommonLib.PackageFlag.LoadChunkBlocks);
						package.Data = CommonLib.SerializeTerrainChunks(terrainChunks.ToArray());
						CommonLib.NetWorkServer.SendPackage(package, con);
						break;
					}
				case CommonLib.PackageFlag.Place:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemAudio subsystemAudio = FindSubsystem<SubsystemAudio>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlace(p.Data, subsystemTerrain, subsystemAudio);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryAdd:
					{

						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeInventoryAdd(p.Data, componentPlayer);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryRemove:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeInventoryRemove(p.Data, componentPlayer);
						}

						break;
					}
				case CommonLib.PackageFlag.InventoryDropAll:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							componentPlayer.ComponentMiner.Inventory.DropNetAllItems(p.vector);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryDropItem:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeInventoryDropItem(p.Data, componentPlayer.ComponentMiner.Inventory);
						}
						break;
					}
				case CommonLib.PackageFlag.Pickable:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPickables subsystemPickables = FindSubsystem<SubsystemPickables>();
						CommonLib.DeSerializePickable(p.Data, subsystemPickables);
						break;
					}
				case CommonLib.PackageFlag.PlayerAim:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlayerAim(p.Data, componentPlayer);
						}
						break;
					}
				case CommonLib.PackageFlag.PlayerMsg:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsgList:
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().ComponentPlayer;
						Package package = new Package(CommonLib.PackageFlag.PlayerMsgList);
						package.Data = CommonLib.SerializePlayerMsgList(componentPlayer.GameWidget.messageWidget.GetMsgList());
						CommonLib.NetWorkServer.SendPackage(package, con);
						break;
					}
				case CommonLib.PackageFlag.PlayerHit:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemBodies subsystemBodies = FindSubsystem<SubsystemBodies>();
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerHit(p.Data, player, subsystemBodies);
						break;
					}
				case CommonLib.PackageFlag.PlayerUse:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerUse(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.MakeLightningStrike:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
						break;
					}

				default: break;
			}


		}
		public void Load(Dictionary<string, Subsystem> dictionary, ProjectData projectData)
		{
			Dictionary<Subsystem, bool> loadedSubsystems = new Dictionary<Subsystem, bool>();
			foreach (Subsystem value3 in dictionary.Values)
			{
				LoadSubsystem(value3, dictionary, loadedSubsystems, 0);
			}
			if (projectData.EntityDataList != null)
			{
				List<Entity> entities = LoadEntities(projectData.EntityDataList);
				AddEntities(entities);
			}
			subsystemPlayers = FindSubsystem<SubsystemPlayers>();
		}
	}
}
