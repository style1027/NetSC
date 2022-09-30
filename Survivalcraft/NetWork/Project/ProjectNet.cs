using Engine;
using Engine.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TemplatesDatabase;
using GameEntitySystem;

namespace Game.NetWork
{
	public class ProjectNet : Project
	{
		Dictionary<string, Subsystem> dictionary = new Dictionary<string, Subsystem>();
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

		public static ProjectNet project;

		public const string Server_Version = "x22.09.30";

		//2022-08-11 0:0:0过期
		public static DateTime EndTime = new DateTime(2022, 10, 9, 0, 0, 0);

		public Dictionary<int, Entity> EntityMaps = new Dictionary<int, Entity>();

		public ProjectNet(GameDatabase gameDatabase, ProjectData projectData)
		{
			spawnDialog = new SpawnDialog();
			project = this;
			try
			{
				gameScreen = ScreensManager.FindScreen<GameScreen>("Game");
				dictionary.Clear();
				m_gameDatabase = gameDatabase;
				m_projectTemplate = projectData.ValuesDictionary.DatabaseObject;
				foreach (ValuesDictionary item in from x in projectData.ValuesDictionary.Values select x as ValuesDictionary into x where x != null && x.DatabaseObject != null && x.DatabaseObject.Type == gameDatabase.MemberSubsystemTemplateType select x)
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
						var subsystem = obj as Subsystem;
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
				PackageManager.Initialize();
				if (CommonLib.WorkType == WorkType.Client)
				{
					EntityAdded += (obj, arg) =>
					{
						if (arg.Entity.EntityId > 0)
						{
							EntityMaps[arg.Entity.EntityId] = arg.Entity;
						}
					};
					EntityRemoved += (obj, arg) =>
					{
						EntityMaps.Remove(arg.Entity.EntityId);
					};
					CommonLib.Net.OnRecieve += OnClientRecievePackage;
					CommonLib.Net.OnClientStateChanged += (c) =>
					{

						switch (c.State)
						{
							case ClientState.NotConnected:
								{
									var playerData = subsystemPlayers.PlayersData.FirstOrDefault(pd => pd.PlayerGUID == c.GUID);
									if (playerData != null && !playerData.IsMainPlayer)
									{
										subsystemPlayers.MakePlayerOffline(playerData);
									}
									break;
								}
						}
					};
				}
				else
				{
					//非客户端生成EntityID序号
					EntityAdded += (obj, arg) => {
						if (arg.Entity.EntityId == 0) GenerateEntityId(arg.Entity);
						else EntityMaps.Add(arg.Entity.EntityId, arg.Entity);
					};
					EntityRemoved += (obj, arg) => {
						EntityMaps.Remove(arg.Entity.EntityId);
					};
					if (CommonLib.WorkType == WorkType.Server)
					{
						EntityAdded += (obj, arg) =>
						{
							CommonLib.Net.QueuePackage(new Packages.EntityPackage(arg.Entity));
						};
						EntityRemoved += (obj, arg) =>
						{
							CommonLib.Net.QueuePackage(new Packages.EntityPackage(arg.Entity.EntityId));
						};
						CommonLib.Net.OnRecieve += OnServerRecievePackage;
						CommonLib.Net.OnClientStateChanged += GrantClient;
						CommonLib.Net.OnClientStateChanged += OnClientStateChanged;
					}
				}

				Load(dictionary, projectData);

				if (CommonLib.WorkType == WorkType.Client)
				{
					CommonLib.Net.Send(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => w.Put((byte)ClientState.ProjectLoaded)));
				}
			}
			catch
			{

				try
				{
					Dispose();
				}
				catch (Exception e)
				{
					Log.Error(e);
				}
				finally
				{
					if (CommonLib.WorkType == WorkType.Server) CommonLib.Net.Stop();
				}

				throw;
			}
		}

        public override void GenerateEntityId(Entity entity)
        {
			for (ushort i = 1; i < ushort.MaxValue; i++)
			{
				if (!EntityMaps.ContainsKey(i))
				{
					entity.EntityId = i;
					EntityMaps.Add(i,entity);
					return;
				}
			}
		}

		public override bool FindEntityById(ushort Id, Action<Entity> action = null)
		{
			if (EntityMaps.TryGetValue(Id, out var entity))
			{
				action?.Invoke(entity);
				return true;
			}
			return false;
		}
		/// <summary>
		/// 客户端连接状态变更
		/// </summary>
		/// <param name="c"></param>
		public void OnClientStateChanged(IClient c)
		{
			CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => {
				w.Put(c.ID); w.Put((byte)c.State);
			}), c);
			switch (c.State)
			{

				case ClientState.Connected:
					{
						byte[] data = null;
						if (!string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.BlocksTextureName))
						{
							using (var s = Storage.OpenFile(BlocksTexturesManager.GetFileName(subsystemGameInfo.WorldSettings.BlocksTextureName), OpenFileMode.Read))
							{
								data = ModsManager.StreamToBytes(s);
							}
						}
						CommonLib.Net.SendPackage(PackageFlag.NetProject, w => {
							w.PutBytesWithLength(CommonLib.Compress(System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(this))));
							var pl = subsystemPlayers.m_offlinePlayers.Find(p => p.PlayerGUID == c.GUID);
							w.Put(data != null);
							if (data != null)
							{
								data = CommonLib.Compress(data);
								w.PutBytesWithLength(data, 0, data.Length);
							}
						}, c);
						break;
					}
				case ClientState.NotConnected:
					{
						subsystemPlayers.MakePlayerOffline(c.PlayerData);
						break;
					}
				case ClientState.ProjectLoaded:
					{
						CommonLib.Net.QueuePackage(new Packages.EntityPackage(m_entities.Keys.ToList()) { To = c });
						subsystemPlayers.MakePlayerOnline(c.GUID);
						break;
					}
			}

		}
		/// <summary>
		/// 验证客户端
		/// </summary>
		/// <param name="client"></param>
		public void GrantClient(IClient client)
		{
			if (client.State == ClientState.Playing)
			{
				if (subsystemPlayers.BlackPlayerGuidList.Contains(client.GUID.ToString()))
				{
					CommonLib.Net.RemoveClientImmediate(client, "你被禁止加入该服务器");
				}
				else if (client.Granted == false && string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.Password) == false)
				{
					CommonLib.Net.RemoveClientImmediate(client, "未经验证的客户端");
				}
				else if (string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.Password))
				{
					client.OnGranteStateChange(true);
				}
			}
		}

		public T FindPlayerPanel<T>() where T : class
        {
			var panel = subsystemPlayers.MainPlayer.ComponentGui.ModalPanelWidget;
			if (panel is CreativeInventoryWidget ci)
            {
				var t = ci.m_panelContainer.Children.Find<T>();
				if (t != null) return t;
            }
			return panel as T;
        }

		private void DecodePackage(Package p)
		{
			byte[] Revdata = p.Reader.GetBytesWithLength();
			var pread = new PackageStreamReader(Revdata);
			PackageManager.DecodePackages(pread, p.FromClient);
		}

		private void OnServerRecievePackage(Package p)
        {
			switch (p.Flag)
			{
				case PackageFlag.Package:
					DecodePackage(p);
					break;
				case PackageFlag.ClientKnowPlayer:
                    {
						var guid = p.Reader.GetGuid();
						p.FromClient.UpdateKnowsPlayer(guid);
						break;
                    }
				case PackageFlag.ChangeEditableRequest:
                    {
						CommonLib.RecieveEditItemRequest(p, p.Guid, this);
						break;
                    }
				case PackageFlag.ChangeSignBlockRequest:
                    {
						EditSignDialog.ReadSignData(p.Reader, out Point3 pos, out SignData data);
						FindSubsystem<SubsystemSignBlockBehavior>().SetSignData(pos, data.Lines, data.Colors, data.Url);
						Package reply = CommonLib.Net.MakePackage(PackageFlag.ChangeSignBlock, w =>
						{
							EditSignDialog.WriteSignData(w, pos, data.Lines, data.Colors, data.Url);
						});
						CommonLib.Net.SendToAllExcept(reply, p.FromClientID);
						break;
					}
				case PackageFlag.ChangeDispenserRequest:
                    {
						var point = p.Reader.GetPoint3();
						var flags = p.Reader.GetByte();
						var value = subsystemTerrain.Terrain.GetCellValue(point.X, point.Y, point.Z);
						if (Terrain.ExtractContents(value) == DispenserBlock.Index)
                        {
							var data = Terrain.ExtractData(value);
							data = DispenserBlock.SetMode(data, (flags & 1) != 0 ? DispenserBlock.Mode.Shoot : DispenserBlock.Mode.Dispense);
							data = DispenserBlock.SetAcceptsDrops(data, (flags & (1 << 1)) != 0);
							subsystemTerrain.ChangeCell(point.X, point.Y, point.Z, Terrain.ReplaceData(value, data));
                        }
						break;
                    }
				case PackageFlag.AddFurnitureRequest:
                    {
						var vdict = CommonLib.ReadVDict(p.Reader.GetString());
						Dictionary<Point3, int> vd = new Dictionary<Point3, int>();
						int count = p.Reader.GetInt();
						for (int i = 0; i < count; i++)
						{
							vd.Add(p.Reader.GetPoint3(), p.Reader.GetInt());
						}
						var furniture = new FurnitureDesign(0, subsystemTerrain, vdict);
						furniture = FindSubsystem<SubsystemFurnitureBlockBehavior>().TryAddDesign(furniture);
						if (furniture == null)
						{
							CommonLib.Net.SendPackage(PackageFlag.AddFurniture, w => w.Put(-1), p.FromClient);
						}
						else {
							//解决客户端敲家具不掉落问题
							PlayerAction(p.FromClient.ID, (player) => {
								FindSubsystem<SubsystemFurnitureBlockBehavior>().AddPickable(player, furniture);
								CommonLib.Net.SendPackage(PackageFlag.AddFurniture, w =>
								{
									w.Put(furniture.Index);
									w.Put(CommonLib.SerializeVDict(furniture.Save()));
								});
							});
							//解决客户端敲家具地形不改变问题
						}
						foreach (KeyValuePair<Point3, int> item2 in vd)
						{
							subsystemTerrain.DestroyCell(0, item2.Key.X, item2.Key.Y, item2.Key.Z, 0, noDrop: true, noParticleSystem: true);
						}
						break;
                    }
				case PackageFlag.NewFurnitureSetRequest:
				case PackageFlag.DeleteFurnitureSetRequest:
				case PackageFlag.RenameFurnitureSetRequest:
				case PackageFlag.MoveFurnitureSetRequest:
				case PackageFlag.ImportFurnitureSetRequest:
				case PackageFlag.AddToFurnitureSetRequest:
                    {
						FurnitureInventoryPanel.RecieveFurniturePacket(p, FindSubsystem<SubsystemFurnitureBlockBehavior>(), FindPlayerPanel<FurnitureInventoryPanel>());
						break;
                    }
				case PackageFlag.AddFriendReuqest: {
						bool JoinOrQuit = p.Reader.GetBool();
						byte from = p.Reader.GetByte();
						byte to = p.Reader.GetByte();
						PlayerData main = subsystemPlayers.m_playersData.Find(x => x.IsMainPlayer == true);
						if (main != null && main.ClientId.HasValue && to == main.ClientId.Value)
						{
							PlayerData fromp = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == from);
							PlayerData top = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == to);
							if (fromp != null && top != null&&top.BlackList.Contains(fromp.PlayerGUID)==false)
							{
								if (JoinOrQuit == false)
								{
									CheckboxWidget checkbox = new CheckboxWidget() { Text = "不再接收此消息" ,HorizontalAlignment=WidgetAlignment.Center,Margin=new Vector2(0f,40f)};
									AlertDialog alertDialog = new AlertDialog("提示", "<" + fromp.Name + ">想邀请你加入队伍，是否同意?", "是", "否",  () =>
									 {
										 DialogsManager.HideAllDialogs();
										 if (checkbox.IsChecked)
										 {
											 top.BlackList.Add(fromp.PlayerGUID);
										 }
										 else
										 {
											 fromp.AddFriend(top.PlayerGUID);
											 top.AddFriend(fromp.PlayerGUID);
											 CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(true); w.Put(JoinOrQuit); });
										 }
									 }, () => {
										 DialogsManager.HideAllDialogs();
										 if (checkbox.IsChecked)
										 {
											 top.BlackList.Add(fromp.PlayerGUID);
										 }
										 CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(false); w.Put(JoinOrQuit); });
									 });
									alertDialog.SetContent(checkbox);
									DialogsManager.ShowDialog(null, alertDialog);
								}
								else
								{
									fromp.RemoveFriend(top.PlayerGUID);
									top.RemoveFriend(fromp.PlayerGUID);
									CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => {  w.Put(from); w.Put(to); w.Put(true); w.Put(JoinOrQuit); });
								}
							}
						}
						else {//等待客户端确认
							CommonLib.Net.SendPackage(PackageFlag.AddFriendReuqest, w => {
								w.Put(JoinOrQuit);
								w.Put(from);
								w.Put(to);
							});
						}
						break;
					}
				case PackageFlag.AddFriendReply: {
						//处理结果
						byte from = p.Reader.GetByte();
						byte to = p.Reader.GetByte();
						bool result = p.Reader.GetBool();
						bool JoinOrResult = p.Reader.GetBool();
						PlayerData fromp = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == from);
						PlayerData top = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == to);
						if (fromp != null && top != null)
						{
							if (JoinOrResult == false && result == true)
							{
								fromp.AddFriend(top.PlayerGUID);
								top.AddFriend(fromp.PlayerGUID);
							}
							else
							{
								fromp.RemoveFriend(top.PlayerGUID);
								top.RemoveFriend(fromp.PlayerGUID);
							}
							CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(result);w.Put(JoinOrResult); });
						}
						break;
					}
			}
			PackageManager.HandlePackages(this, CommonLib.Net, true);
		}

		private void OnClientRecievePackage(Package p)
		{
			switch (p.Flag)
			{
				case PackageFlag.Package:
					//先处理UI操作，Inventory序号增加后再处理客户端过来的包
					//发送物品同步数据
					SubsystemInventories.flushSyncItems();
					DecodePackage(p);
					break;
				case PackageFlag.ExplodeCells:
					{
						subsystemExplosions.RecieveExplodeCells(p);
						break;
					}
				case PackageFlag.ChangeEditableItemData:
					{
						CommonLib.RecieveChangeEditableItemData(p, this);
						break;
					}
				case PackageFlag.ChangeSignBlock:
					{
						EditSignDialog.ReadSignData(p.Reader, out Point3 pos, out SignData data);
						FindSubsystem<SubsystemSignBlockBehavior>().SetSignData(pos, data.Lines, data.Colors, data.Url);
						break;
					}
				case PackageFlag.AddFurniture:
					{
						int index = p.Reader.GetInt();
						if (index == -1)
						{
							subsystemPlayers.MainPlayer?.ComponentGui.DisplaySmallMessage(LanguageControl.Get(SubsystemFurnitureBlockBehavior.fName, 3), Color.White, blinking: true, playNotificationSound: false);
						}
						else
						{
							var vdict = CommonLib.ReadVDict(p.Reader.GetString());
							var furniture = new FurnitureDesign(0, subsystemTerrain, vdict);
							FindSubsystem<SubsystemFurnitureBlockBehavior>().AddDesign(index, furniture);
							FindPlayerPanel<FurnitureInventoryPanel>()?.Invalidate();
						}
						break;
					}
				case PackageFlag.NewFurnitureSet:
				case PackageFlag.DeleteFurnitureSet:
				case PackageFlag.RenameFurnitureSet:
				case PackageFlag.MoveFurnitureSet:
				case PackageFlag.AddToFurnitureSet:
					{
						FurnitureInventoryPanel.RecieveFurniturePacket(p, FindSubsystem<SubsystemFurnitureBlockBehavior>(), FindPlayerPanel<FurnitureInventoryPanel>());
						break;
					}
				case PackageFlag.AddFriendReuqest:
					{
						bool JoinOrQuit = p.Reader.GetBool();
						byte from = p.Reader.GetByte();
						byte to = p.Reader.GetByte();
						PlayerData main = subsystemPlayers.m_playersData.Find(x => x.IsMainPlayer == true);
						if (main != null && main.ClientId.HasValue)
						{
							if (to == main.ClientId.Value)
							{
								PlayerData fromp = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == from);
								PlayerData top = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == to);
								if (top != null && fromp != null && top.BlackList.Contains(fromp.PlayerGUID)==false)
								{
									if (JoinOrQuit == false)
									{
										CheckboxWidget checkbox = new CheckboxWidget() {Size=new Vector2(40f), Text = "屏蔽玩家", HorizontalAlignment = WidgetAlignment.Center, Margin = new Vector2(0f, 40f) };
										AlertDialog dialog = new AlertDialog("提示", fromp.Name + " 想邀请你加入队伍，是否同意?", "是", "否", () =>
										{
											DialogsManager.HideAllDialogs();
											if (checkbox.IsChecked)
											{
												top.BlackList.Add(fromp.PlayerGUID);
											}
											else
											{
												CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(true); w.Put(JoinOrQuit); });
											}
										}, () => {
											if (checkbox.IsChecked)
											{
												top.BlackList.Add(fromp.PlayerGUID);
											}
											DialogsManager.HideAllDialogs();
											CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(false); w.Put(JoinOrQuit); });
										});
										dialog.SetContent(checkbox);
										DialogsManager.ShowDialog(null, dialog);
									}
									else
									{
										fromp.Friends.Remove(top.PlayerGUID);
										top.Friends.Remove(fromp.PlayerGUID);
										CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(true); w.Put(JoinOrQuit); });
									}
								}
							}
						}
						break;
					}
				case PackageFlag.AddFriendReply:
					{
						//处理结果
						byte from = p.Reader.GetByte();
						byte to = p.Reader.GetByte();
						bool result = p.Reader.GetBool();
						bool JoinOrQuit = p.Reader.GetBool();
						PlayerData fromp = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == from);
						PlayerData top = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == to);
						if (fromp != null && top != null)
						{
							if (JoinOrQuit == false && result)
							{
								fromp.AddFriend(top.PlayerGUID);
								top.AddFriend(fromp.PlayerGUID);
							}
							else
							{
								fromp.RemoveFriend(top.PlayerGUID);
								top.RemoveFriend(fromp.PlayerGUID);
							}
						}
						break;
					}
			}
			PackageManager.HandlePackages(this, CommonLib.Net, false);
		}

		public void PlayerAction(byte cid, Action<ComponentPlayer> action)
        {
			var guid = CommonLib.Net.GetClientByID(cid)?.GUID;
			if (guid != null) PlayerAction(guid, action);
        }

		public void PlayerAction(Guid? guid, Action<ComponentPlayer> action)
        {
			var pl = subsystemPlayers.ComponentPlayers.FirstOrDefault(pll => pll.PlayerData.PlayerGUID == guid);
			if (pl != null) action(pl);
		}

		public override List<Entity> LoadEntities(EntityDataList entityDataList)
		{
			List<Entity> list = new List<Entity>(entityDataList.EntitiesData.Count);
			Dictionary<int, Entity> dictionary = new Dictionary<int, Entity>();
			IdToEntityMap idToEntityMap = new IdToEntityMap(dictionary);
			var tmpList = new List<EntityData>();
			foreach (EntityData entitiesDatum in entityDataList.EntitiesData)
			{
				try
				{
					Entity entity = new Entity(this, entitiesDatum.ValuesDictionary);
					if (CommonLib.WorkType != WorkType.Local)
					{
						var player = entity.FindComponent<ComponentPlayer>();
						if (player != null)
						{
							//说明：不加载没有对应PlayerData的玩家实体
							var guid = entitiesDatum.ValuesDictionary.GetValue<ValuesDictionary>("Player").GetValue<Guid>("PlayerGuid");
							if (subsystemPlayers.PlayersData.All(pd => pd.PlayerGUID != guid))
							{
								continue;
							}
						}
					}
					list.Add(entity);
					if (entitiesDatum.Id != 0)
					{
						entity.EntityId = (ushort)entitiesDatum.Id;
						dictionary.Add(entitiesDatum.Id, entity);
						tmpList.Add(entitiesDatum);
					}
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

		public override EntityDataList SaveEntities(IEnumerable<Entity> entities)
		{
			Dictionary<Entity, bool> dictionary = DetermineNotOwnedEntities(entities);
			Dictionary<Entity, int> dictionary2 = new Dictionary<Entity, int>();
			EntityToIdMap entityToIdMap = new EntityToIdMap(dictionary2);
			foreach (Entity key in dictionary.Keys)
			{
				dictionary2.Add(key, key.EntityId);
			}
			EntityDataList entityDataList = new EntityDataList();
			entityDataList.EntitiesData = new List<EntityData>(dictionary.Keys.Count);
			foreach (Entity key2 in dictionary.Keys)
			{
				EntityData entityData = new EntityData();
				entityData.Id = entityToIdMap.FindId(key2);
				entityData.ValuesDictionary = new ValuesDictionary();
				entityData.ValuesDictionary.DatabaseObject = key2.ValuesDictionary.DatabaseObject;
				key2.InternalSaveEntity(entityData.ValuesDictionary, entityToIdMap);
				entityDataList.EntitiesData.Add(entityData);
			}
			return entityDataList;
		}

		/// <summary>
		/// Entity包的加载方法
		/// </summary>
		/// <param name="entityDataList"></param>
		/// <returns></returns>
		public List<Entity> LoadEntitiesAll(EntityDataList entityDataList)
		{
			List<Entity> list = new List<Entity>(entityDataList.EntitiesData.Count);
			Dictionary<int, Entity> dictionary = new Dictionary<int, Entity>();
			IdToEntityMap idToEntityMap = new IdToEntityMap(dictionary);
			var tmpList = new List<EntityData>();
			foreach (EntityData entitiesDatum in entityDataList.EntitiesData)
			{
				try
				{
					Entity entity = new Entity(this, entitiesDatum.ValuesDictionary);
					list.Add(entity);
					if (entitiesDatum.Id != 0)
					{
						entity.EntityId = (ushort)entitiesDatum.Id;
						dictionary.Add(entitiesDatum.Id, entity);
						tmpList.Add(entitiesDatum);
					}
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

		/// <summary>
		/// Entity包的保存方法
		/// </summary>
		/// <param name="entities"></param>
		/// <returns></returns>
		public EntityDataList SaveEntitiesAll(IEnumerable<Entity> entities)
		{
			Dictionary<Entity, int> dictionary2 = new Dictionary<Entity, int>();
			EntityToIdMap entityToIdMap = new EntityToIdMap(dictionary2);
			foreach (Entity key in entities)
			{
				dictionary2.Add(key, key.EntityId);
			}
			EntityDataList entityDataList = new EntityDataList();
			entityDataList.EntitiesData = new List<EntityData>(dictionary.Keys.Count);
			foreach (Entity key2 in entities)
			{
				EntityData entityData = new EntityData();
				entityData.Id = entityToIdMap.FindId(key2);
				entityData.ValuesDictionary = new ValuesDictionary();
				entityData.ValuesDictionary.DatabaseObject = key2.ValuesDictionary.DatabaseObject;
				key2.InternalSaveEntity(entityData.ValuesDictionary, entityToIdMap);
				entityDataList.EntitiesData.Add(entityData);
			}
			return entityDataList;
		}
		public void Load(Dictionary<string, Subsystem> dictionary, ProjectData projectData)
		{
			var loadedSubsystems = new Dictionary<Subsystem, bool>();
			foreach (Subsystem value3 in dictionary.Values)
			{
				LoadSubsystem(value3, dictionary, loadedSubsystems, 0);
			}
			if (projectData.EntityDataList != null && CommonLib.WorkType != WorkType.Client)
			{
				List<Entity> entities = LoadEntities(projectData.EntityDataList);
				AddEntities(entities);
			}
		}
	}
}
