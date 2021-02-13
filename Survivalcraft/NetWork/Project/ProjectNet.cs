using Engine;
using Engine.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TemplatesDatabase;
using GameEntitySystem;
using System.Diagnostics;
namespace Game.NetWork
{
	public class ProjectNet : Project
	{
		public static bool readyToLoad = false;
		Dictionary<string, Subsystem> dictionary = new Dictionary<string, Subsystem>();
		//任务队列
		public static List<Func<bool>> QueQueList = new List<Func<bool>>();
		ProjectData projectData;
		public static SubsystemPlayers subsystemPlayers;
		public static SubsystemTerrain subsystemTerrain;
		public static SubsystemPlantBlockBehavior subsystemPlantBlockBehavior;
		public static SubsystemGrassBlockBehavior subsystemGrassBlockBehavior;
		public static SubsystemPickables subsystemPickables;
		public static SubsystemTimeOfDay subsystemTimeOfDay;
		public static SubsystemBlockEntities subsystemBlockEntities;
		public static SubsystemSky subsystemSky;
		public static SubsystemAudio subsystemAudio;
		public static SubsystemCreatureSpawn subsystemCreatureSpawn;
		public static SubsystemSpawn subsystemSpawn;
		public static SubsystemGameInfo subsystemGameInfo;
		public static SubsystemBodies subsystemBodies;
		public static SubsystemTime subsystemTime;
		public static SubsystemElectricity subsystemElectricity;
		public static SubsystemBlockBehaviors subsystemBlockBehaviors;
		public static SubsystemParticles subsystemParticles;
		public static SubsystemAnimatedTextures subsystemAnimatedTextures;
		public static SubsystemExplosions subsystemExplosions;
		public static SubsystemProjectiles subsystemProjectiles;
		public static SubsystemInventories inventories;
		public static GameScreen gameScreen;
		public static SpawnDialog spawnDialog;
		public static byte[] ProjectXmlData = null;

		public static ProjectNet project;

		public static string Server_Version = "108udp6";

		public ProjectNet(GameDatabase gameDatabase, ProjectData projectData)
		{
			spawnDialog = new SpawnDialog();
			project = this;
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


				subsystemPlayers = FindSubsystem<SubsystemPlayers>();
				subsystemTerrain = FindSubsystem<SubsystemTerrain>();
				subsystemPlantBlockBehavior = FindSubsystem<SubsystemPlantBlockBehavior>();
				subsystemGrassBlockBehavior = FindSubsystem<SubsystemGrassBlockBehavior>();
				subsystemPickables = FindSubsystem<SubsystemPickables>();
				subsystemTimeOfDay = FindSubsystem<SubsystemTimeOfDay>();
				subsystemSky = FindSubsystem<SubsystemSky>();
				subsystemAudio = FindSubsystem<SubsystemAudio>();
				subsystemCreatureSpawn = FindSubsystem<SubsystemCreatureSpawn>();
				subsystemSpawn = FindSubsystem<SubsystemSpawn>();
				subsystemGameInfo = FindSubsystem<SubsystemGameInfo>();
				subsystemBodies = FindSubsystem<SubsystemBodies>();
				subsystemTime = FindSubsystem<SubsystemTime>();
				subsystemBlockEntities = FindSubsystem<SubsystemBlockEntities>();
				subsystemElectricity = FindSubsystem<SubsystemElectricity>();
				subsystemBlockBehaviors = FindSubsystem<SubsystemBlockBehaviors>();
				subsystemParticles = FindSubsystem<SubsystemParticles>();
				subsystemExplosions = FindSubsystem<SubsystemExplosions>();
				subsystemAnimatedTextures = FindSubsystem<SubsystemAnimatedTextures>();
				subsystemProjectiles = FindSubsystem<SubsystemProjectiles>();
				inventories = FindSubsystem<SubsystemInventories>();
				if (CommonLib.MType<2) Load(dictionary, projectData);
				else
				{
					spawnDialog.LargeMessage = "获取玩家数据";
					spawnDialog.Progress = 0.2f;
					Package package = CommonLib.NetWorkClient.MakePackage(CommonLib.PackageFlag.GetPlayer, CommonLib.SerializeString(Server_Version));
					CommonLib.NetWorkClient.SendPackage(package);
					DialogsManager.ShowDialog(gameScreen, spawnDialog);
				}
				NetWorkServer.ClientRemoved = (c) => {
					QueQueList.Add(()=> {
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == c.GUID).FirstOrDefault();
						ComponentPlayer mainPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.IsMainPlayer == true).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							Package package = new Package(CommonLib.PackageFlag.PlayerQuit, null, c);
							componentPlayer.PlayerData.IsOnline = false;
							componentPlayer.PlayerData.SpawnPosition = componentPlayer.ComponentBody.Position;
							mainPlayer.GameWidget.messageWidget.AddMsg(componentPlayer.PlayerData.Name + " 退出游戏");
                            componentPlayer.PlayerData.slots.Clear();
                            IInventory inventory = componentPlayer.ComponentMiner.Inventory;
                            int count = inventory.SlotsCount;
                            if (inventory is ComponentCreativeInventory) count = 26;
                            for (int j = 0; j < count; j++)
                            {
                                componentPlayer.PlayerData.slots.Add(new ComponentInventoryBase.Slot() { Count = inventory.GetSlotCount(j), Value = inventory.GetSlotValue(j) });
                            }
                            subsystemPlayers.RemovePlayerData(componentPlayer.PlayerData, false);
							subsystemPlayers.offline_players.Add(componentPlayer.PlayerData);
							GameManager.Project.RemoveEntity(componentPlayer.Entity, true);
							CommonLib.NetWorkServer.SendPackage(package, true, false);
						}
						return true;
					});
				};
			}
			catch
			{

				try
				{
					Dispose();
				}
				catch (Exception)
				{
				}
				finally {
					if (CommonLib.MType == 1) CommonLib.NetWorkServer.StopServer();
				}

				throw;
			}

		}
		public new Entity CreateEntity(ValuesDictionary valuesDictionary)
		{
			try
			{
				Entity entity = new Entity(this, valuesDictionary);
				IdToEntityMap idToEntityMap = new IdToEntityMap(new Dictionary<int, Entity>());
				entity.publicLoadEntity(valuesDictionary, idToEntityMap);
				return entity;
			}
			catch (Exception innerException)
			{
				if (CommonLib.MType == 1) CommonLib.NetWorkServer.StopServer();
				throw new Exception($"Error creating entity from template \"{valuesDictionary.DatabaseObject.Name}\".", innerException);
			}
		}
		public void RemoveNetEntity(Entity entity)
		{
			if (entity.Project != this)
			{
				throw new Exception("Entity does not belong to this project.");
			}
			if (entity.IsAddedToProject)
			{
				m_entities.Remove(entity);
				entity.m_isAddedToProject = false;
				FireEntityRemovedEvents(entity);

			}
		}
		public void PlayNet()
		{
			Load(dictionary, projectData);
			readyToLoad = true;
		}

		public static void ExecuteQueue()
        {
			//处理待办事件队列
			if (QueQueList.Count > 0)
			{
				for (int i = 0; i < QueQueList.Count; i++)
				{
					try
					{
						if (QueQueList[i]()) QueQueList.RemoveAt(i);
					}
					catch (Exception e)
					{
						Log.Debug("执行队列时间出错" + e.Message);
					}
				}
			}
		}

		public static void UpdateLogic() {
			ExecuteQueue();
			if (CommonLib.NetWorkClient != null && CommonLib.NetWorkClient._connected)
			{//客户端处理服务器发过来的包
				while (CommonLib.NetWorkClient.NextPackage(out Package p))
				{
					if (CommonLib.MType == 2) DealServerPackage(p);
					else
					{
						CommonLib.NetWorkClient.DisconnectServer();
					}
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

		public static void DealServerPackage(Package p)
		{

			switch (p.Flag)
			{
				case CommonLib.PackageFlag.Hello:
					{
						GameLoadingScreen.spawnDialog.LargeMessage = "加载Project";
						string msg = CommonLib.DeSerializeString(p.Data);
						if (msg != "")
						{
							DialogsManager.ShowDialog(null, new MessageDialog("连接失败", msg, "确定", null, (a) => { CommonLib.NetWorkClient.DisconnectServer(); DialogsManager.HideAllDialogs(); ScreensManager.SwitchScreen("NetPlay"); }));
						}
						else
						{
							GameLoadingScreen.spawnDialog.LargeMessage = "获取服务器材质";
							GameLoadingScreen.spawnDialog.Progress = 0.6f;
							ProjectXmlData = CommonLib.Decompress(p.Data);
							Package package = CommonLib.NetWorkClient.MakePackage(CommonLib.PackageFlag.GetBlockTexture);
							CommonLib.NetWorkClient.SendPackage(package);
						}

						break;
					}
				case CommonLib.PackageFlag.GetBlockTexture: {
						CommonLib.DeSerializeTexture2D(p.Data);
						GameManager.LoadNetProject(ProjectXmlData, ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
						ScreensManager.SwitchScreen("Game");
						break;
					}
				case CommonLib.PackageFlag.TerrainChunk:
					{
						CommonLib.DeSerializeTerrainChunk(CommonLib.Decompress( p.Data));
						break;
					}
				case CommonLib.PackageFlag.GetPlayer:
					{
						spawnDialog.LargeMessage = "加载Subsystem";
						spawnDialog.Progress = 0.9f;
						CommonLib.DeSerializePlayerData(p.Data);
						break;
					}
				case CommonLib.PackageFlag.PlayerInteract:
					{
						CommonLib.DeSerializePlayerInteract(p.Data);
						break;
					}
				case CommonLib.PackageFlag.PlayerInput:
					{
						//处理接收到的输入操作
						CommonLib.DeSerializePlayerInput(p.Data, subsystemTimeOfDay);
						break;
					}
				case CommonLib.PackageFlag.PlayerDig:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
						}
						break;
					}
				case CommonLib.PackageFlag.PlayerRestart:
					{
						PlayerData playerData = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault();
						if (playerData != null) playerData.readyToRestart = true;
						break;
					}

				case CommonLib.PackageFlag.Place:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlace(p.Data,p.Guid);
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
						CommonLib.DeSerializeInventoryAdd(p.Data);
						break;
					}
				case CommonLib.PackageFlag.AcquireItems: {
						CommonLib.DeSerializeAcquireItems(p.Data);
						break;
					}
				case CommonLib.PackageFlag.ProcessSlotItems:
					{
						CommonLib.DeSerializeProcessSlotItems(p.Data);
						break;
					}
				case CommonLib.PackageFlag.InventoryRemove:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						CommonLib.DeSerializeInventoryRemove(p.Data);
						break;
					}
				case CommonLib.PackageFlag.Pickable:
					{
						CommonLib.DeSerializePickableAdd(p.Data, subsystemPickables);
						break;
					}
				case CommonLib.PackageFlag.PickableRemove:
					{
						CommonLib.DeSerializePickableRemove(p.Data, subsystemPickables);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsg:
					{
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsgList:
					{
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsgList(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.ComponentBody:
					{
						CommonLib.DeserializeComponentBody(p.Data, subsystemCreatureSpawn);
						break;
					}
				case CommonLib.PackageFlag.PlayerHit:
					{
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerHit(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.PlayerUse:
					{
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerUse(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.SpawnEntity:
					{
						CommonLib.DeSerializeSpawnEntity(p.Data, subsystemSpawn);
						break;
					}
				case CommonLib.PackageFlag.DeSpawnEntity:
					{
						CommonLib.DeSerializeDeSpawnEntity(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SubsystemGrass:
					{
						subsystemGrassBlockBehavior.NetUpdate();
						break;
					}
				case CommonLib.PackageFlag.SubsystemPlantOnPoll:
					{
						CommonLib.DeSerializeSubssytemPlantOnPoll(p.Data, subsystemPlantBlockBehavior);
						break;
					}
				case CommonLib.PackageFlag.SubsystemPlantUpdate:
					{
						subsystemPlantBlockBehavior.NetUpdate();
						break;
					}
				case CommonLib.PackageFlag.MakeLightningStrike:
					{
						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
						break;
					}
				case CommonLib.PackageFlag.PlayerQuit:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							componentPlayer.PlayerData.IsOnline = false;
							subsystemPlayers.RemovePlayerData(componentPlayer.PlayerData, false);
							subsystemPlayers.offline_players.Add(componentPlayer.PlayerData);
							GameManager.Project.RemoveEntity(componentPlayer.Entity, true);
						}
						break;
					}
				case CommonLib.PackageFlag.Injure:
					{
						CommonLib.DeSerializeInjure(p.Data, subsystemCreatureSpawn);
						break;
					}
				case CommonLib.PackageFlag.EditableItem:
					{

						CommonLib.DeSerializeEditableItem(p.Data);
						break;
					}
				case CommonLib.PackageFlag.StartFlu:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						CommonLib.DeSerializeStartFlu(p.Data, componentPlayer);
						break;
					}
				case CommonLib.PackageFlag.FluEffect:
					{

						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						CommonLib.DeSerializeFluEffect(p.Data, componentPlayer);
						break;
					}
				case CommonLib.PackageFlag.Sneeze:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						CommonLib.DeSerializeSneeze(p.Data, componentPlayer);
						break;
					}
				case CommonLib.PackageFlag.Dispenser:
					{
						CommonLib.DeSerializeDispenser(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SetPlayerData:
					{
						CommonLib.DeSerializeSetPlayerData(p.Data, p.Guid);
						break;
					}
				case CommonLib.PackageFlag.Sleep:
					{
						byte d = p.Data[0];
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.Guid == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							if (d == 0) componentPlayer.ComponentSleep.NetSleep(false);
							else if (d == 1) componentPlayer.ComponentSleep.NetSleep(true);
							else if (d == 10) componentPlayer.ComponentSleep.NetWakeUp();
						}
						break;
					}
				case CommonLib.PackageFlag.AttackBody:
					{
                        CommonLib.DeSerializeAttackBody(p.Data);
                        break;
					}
				case CommonLib.PackageFlag.SetOnFire:
					{
						CommonLib.DeSerializeSetOnFire(p.Data);
						break;
					}
				case CommonLib.PackageFlag.Explode:
					{
						CommonLib.DeSerializeExplode(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SignData:
					{
						CommonLib.DeSerializeSignData(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SetOwnChunk:
					{
						CommonLib.DeSerializeOwnChunk(p.Data);
						break;
					}
				case CommonLib.PackageFlag.FurnitureDesign:
					{
						CommonLib.DeSerializeFurnitureDesign(p.Data);
						break;
					}
				case CommonLib.PackageFlag.ComponentMount:
					{
						CommonLib.DeSerializeComponentMount(p.Data);
						break;
					}
				case CommonLib.PackageFlag.BlockEntity:
					{
						CommonLib.DeSerializeBlockEntity(p.Data);
						break;
					}
				case CommonLib.PackageFlag.DispenserModeChange:
					{
						CommonLib.DeSerializeDispenserModeChange(p.Data);
						break;
					}
				case CommonLib.PackageFlag.RequestEntityResponse:
                    {
						CommonLib.DeserializeEntityResponse(p.Data);
						break;
                    }
				default:
					Log.Information("skipped package: " + p.Flag);
					break;
			}
		}

#if CHUNK_TIMER
		static Stopwatch chunkStopwatch = new Stopwatch();
#endif

		public static void DealClientPackage(Package p, Client con)
		{
			switch (p.Flag)
			{
				case CommonLib.PackageFlag.ServerInfo:
					{
						Package package = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.ServerInfo,
							CommonLib.SerializeServerInfo(Server_Version, subsystemPlayers.PlayersData.Count, subsystemGameInfo.WorldSettings.GameMode));
						CommonLib.NetWorkServer.SendPackage(package, con);
						break;
					}
				case CommonLib.PackageFlag.PlayerRestart:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						PlayerData playerData = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault();
						if (playerData != null) playerData.readyToRestart = true;
						break;
					}
				case CommonLib.PackageFlag.Hello:
					{
						CommonLib.DeSerializeHello(p,con);
						break;
					}
				case CommonLib.PackageFlag.GetBlockTexture: {
						Package package = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.GetBlockTexture, CommonLib.SerializeTexture2D());
						CommonLib.NetWorkServer.SendPackage(package,con);
						break;
					}
				case CommonLib.PackageFlag.TerrainChunk:
					{
#if CHUNK_TIMER
						chunkStopwatch.Restart();
#endif
						CommonLib.DeSerializeTerrainChunk(CommonLib.Decompress(p.Data),con);
#if CHUNK_TIMER
						chunkStopwatch.Stop();
						Log.Debug($"Deserialize chunk time: {chunkStopwatch.ElapsedMilliseconds} ms");
#endif
						break;
					}
				case CommonLib.PackageFlag.GetPlayer:
					{
						PlayerData playerData = null; bool flag = false;
						//在离线的玩家中寻找
						foreach (PlayerData playerData1 in subsystemPlayers.offline_players)
						{
							if (playerData1.PlayerGUID == p.Guid)
							{
								playerData = playerData1;
								flag = true; break;
							}
						}
						if (!flag)
						{
							playerData = new PlayerData(project);
							playerData.SpawnsCount = 1;
							playerData.PlayerClass = PlayerClass.Male;
							playerData.PlayerGUID = p.Guid;
						}
						else
						{
							playerData.offlinePlayerData.IsValid = true;
							playerData.NeedResetPosition = false;
						}
						//重置playerindex
						playerData.PlayerIndex = subsystemPlayers.PlayersData.Count;
						playerData.ResetState();
						subsystemPlayers.AddPlayerData(playerData);

						Package package1 = new Package(CommonLib.PackageFlag.GetPlayer, CommonLib.SerializePlayerData(), con);
						PlayerData playerData2 = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault();
						CommonLib.NetWorkServer.SendPackage(package1, true, true);
						playerData2.ComponentPlayer?.GameWidget.messageWidget.AddMsg(playerData.Name + " 加入游戏");
						break;
					}
				case CommonLib.PackageFlag.PlayerInput:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						//处理接收到的输入操作
						con.isReady = true;
						CommonLib.DeSerializePlayerInput(p.Data, subsystemTimeOfDay);
						break;
					}
				case CommonLib.PackageFlag.PlayerInteract:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializePlayerInteract(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SetOwnChunk:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeOwnChunk(p.Data);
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

				case CommonLib.PackageFlag.Place:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlace(p.Data,p.Guid);
						}
						break;
					}
				case CommonLib.PackageFlag.InventoryAdd:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeInventoryAdd(p.Data);
						break;
					}
				case CommonLib.PackageFlag.ProcessSlotItems:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeProcessSlotItems(p.Data);
						break;
					}
				case CommonLib.PackageFlag.InventoryRemove:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeInventoryRemove(p.Data);
						break;
					}
				case CommonLib.PackageFlag.Pickable:
					{
						CommonLib.NetWorkServer.SendPackage(p, true);
						CommonLib.DeSerializePickableAdd(p.Data, subsystemPickables);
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
						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
						break;
					}
				case CommonLib.PackageFlag.PlayerMsgList:
					{
						ComponentPlayer componentPlayer = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().ComponentPlayer;
						Package package;
						if (componentPlayer != null)
                        {
							package = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.PlayerMsgList,
								CommonLib.SerializePlayerMsgList(componentPlayer.GameWidget.messageWidget.GetMsgList()));
						}
						else
                        {
							package = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.PlayerMsgList,
								CommonLib.SerializePlayerMsgList(new List<string>()));
                        }
						CommonLib.NetWorkServer.SendPackage(package, con);
						break;
					}
				case CommonLib.PackageFlag.PlayerHit:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerHit(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.PlayerUse:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
						CommonLib.DeSerializePlayerUse(p.Data, player);
						break;
					}
				case CommonLib.PackageFlag.MakeLightningStrike:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
						break;
					}
				case CommonLib.PackageFlag.EditableItem:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeEditableItem(p.Data);
						break;
					}
				case CommonLib.PackageFlag.Dispenser:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeDispenser(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SetPlayerData:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeSetPlayerData(p.Data, p.Guid);
						break;
					}
				case CommonLib.PackageFlag.Sleep:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						byte d = p.Data[0];
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.Guid == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							if (d == 0) componentPlayer.ComponentSleep.NetSleep(false);
							else if (d == 1) componentPlayer.ComponentSleep.NetSleep(true);
							else if (d == 10) componentPlayer.ComponentSleep.NetWakeUp();
						}
						break;
					}
				case CommonLib.PackageFlag.AttackBody:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeAttackBody(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SetOnFire:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeSetOnFire(p.Data);
						break;
					}
				case CommonLib.PackageFlag.SignData:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeSignData(p.Data);
						break;
					}
				case CommonLib.PackageFlag.FurnitureDesign:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeFurnitureDesign(p.Data);
						break;
					}
				case CommonLib.PackageFlag.ComponentMount:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeComponentMount(p.Data);
						break;
					}
				case CommonLib.PackageFlag.DispenserModeChange:
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						CommonLib.DeSerializeDispenserModeChange(p.Data);
						break;
					}
				case CommonLib.PackageFlag.RequestPickableRemove:
                    {
						CommonLib.DeserializeRequestPickableRemove(p.Data, subsystemPickables, p.FromClient);
						break;
                    }
				case CommonLib.PackageFlag.DragDrop:
                    {
						CommonLib.DeserializeDragDrop(p.Data);
						break;
                    }
				case CommonLib.PackageFlag.RequestPlayerEntity:
                    {
						var guid = CommonLib.DeSerializeString(p.Data);
						var player = subsystemPlayers.PlayersData.Where(d => d.PlayerGUID == guid).FirstOrDefault();
						if (player != null)
						{
							if (player.IsReadyForPlaying && player.IsDead)
                            {
								player.readyToRestart = true;
                            }
							AsyncDispatcher.Dispatch(DelaySend(player, p.FromClient));
						}
						break;
                    }
				default:
					break;
			}
		}
		private static IEnumerator<bool> DelaySend(PlayerData player, Client c)
        {
			double startTime = Time.FrameStartTime;
			while (!player.IsReadyForPlaying || player.IsDead || player.ComponentPlayer == null)
			{
				if (Time.FrameStartTime - startTime > CommonLib.DISCONNECT_TIMEOUT)
                {
					CommonLib.NetWorkServer.RemoveClient(c);
					yield return true;
				}
				yield return false;
			}
			Package package = CommonLib.NetWorkServer.MakePackage(CommonLib.PackageFlag.RequestEntityResponse,
				CommonLib.SerializeEntityResponse(player.ComponentPlayer.Entity));
			CommonLib.NetWorkServer.SendPackage(package, c);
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
				this.AddEntities(entities);
			}
		}
		public new List<Entity> LoadEntities(EntityDataList entityDataList)
		{
			List<Entity> list = new List<Entity>(entityDataList.EntitiesData.Count);
			List<EntityData> tmpList = new List<EntityData>();
			Dictionary<int, Entity> dictionary = new Dictionary<int, Entity>();
			IdToEntityMap idToEntityMap = new IdToEntityMap(dictionary);
			foreach (EntityData entitiesDatum in entityDataList.EntitiesData)
			{
				if (entitiesDatum.ValuesDictionary.Keys.Contains("Player")&&CommonLib.MType==1) {
					ValuesDictionary valuePairs = entitiesDatum.ValuesDictionary.GetValue<ValuesDictionary>("Player");
					//去掉没有Guid的玩家
					if (valuePairs.GetValue<string>("PlayerGuid")!=SettingsManager.UserId) {
						continue;
					}
				}
				try
				{
					Entity entity = new Entity(this, entitiesDatum.ValuesDictionary);
					list.Add(entity);
					if (entitiesDatum.Id != 0)
					{
						dictionary.Add(entitiesDatum.Id, entity);
					}
					tmpList.Add(entitiesDatum);
				}
				catch (Exception innerException)
				{
					throw new Exception($"Error creating entity from template \"{entitiesDatum.ValuesDictionary.DatabaseObject.Name}\".", innerException);
				}
			}
			int num = 0;
			foreach (EntityData entitiesDatum2 in tmpList)
			{
				list[num].publicLoadEntity(entitiesDatum2.ValuesDictionary, idToEntityMap);
				num++;
			}
			return list;
		}

	}
}
