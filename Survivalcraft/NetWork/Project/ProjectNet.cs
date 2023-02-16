using Engine;
using Engine.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TemplatesDatabase;
using GameEntitySystem;
#if NOGUI
using Game.Server;
#endif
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

		public static ProjectNet project;

		public bool SendToClientMode = false;

		public const string Server_Version = "x23.01.31";

		public Dictionary<int, Entity> EntityMaps = new Dictionary<int, Entity>();

		public ProjectNet(GameDatabase gameDatabase, ProjectData projectData)
		{
			try
			{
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
				if (CommonLib.WorkType == WorkType.Client)
				{
                    BeforeEntityAdded += (obj, arg) =>
                    {
						EntityMaps[arg.Entity.EntityId] = arg.Entity;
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
									var playerData = subsystemPlayers.PlayersData.Find(pd => pd.PlayerGUID == c.GUID);
									if (playerData != null && !playerData.IsMainPlayer)
									{
										subsystemPlayers.MakePlayerOffline(playerData.PlayerGUID);
									}
									break;
								}
						}
					};
                    SettingsManager.VisibilityRange = Math.Min(256, SettingsManager.VisibilityRange);
                }
                else
				{
                    //非客户端生成EntityID序号
                    BeforeEntityAdded += (obj, arg) => {
                        if (arg.Entity.EntityId == 0 || EntityMaps.ContainsKey(arg.Entity.EntityId)) GenerateEntityId(arg.Entity);
                        else
                        {
                            EntityMaps.Add(arg.Entity.EntityId, arg.Entity);
                        }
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
            project = this;
        }

        public override void AddEntity(Entity entity)
        {
#if DEBUG
            if (CommonLib.WorkType == WorkType.Client) Log.Information($"添加实体{entity.EntityId}");
#endif
            base.AddEntity(entity);
        }
        public override void RemoveEntity(Entity entity, bool disposeEntity)
        {
#if DEBUG
            if (CommonLib.WorkType == WorkType.Client) Log.Information($"移出实体{entity.EntityId}");
#endif
            base.RemoveEntity(entity, disposeEntity);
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
#if DEBUG
			Log.Information($"没有找到对应实体{Id}");
#endif
			return false;
		}
		/// <summary>
		/// 客户端连接状态变更
		/// </summary>
		/// <param name="c"></param>
		public void OnClientStateChanged(IClient c)
		{
            if (CommonLib.WorkType == WorkType.Server)
            {
                CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => { w.Put(c.ID); w.Put((byte)c.State); }), c);
                switch (c.State)
                {
                    case ClientState.Connected:
                        {
                            byte[] textureData = null;
                            if (subsystemPlayers.MakePlayerOnline(c.GUID, out PlayerData playerData, out Entity entity))
                            {
                                subsystemPlayers.AddPlayerData(playerData);
								c.CachePlayerData = playerData;
								c.CachePlayerEntity = entity;
                            }
                            if (!string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.BlocksTextureName))
                            {
                                using (var s = Storage.OpenFile(BlocksTexturesManager.GetFileName(subsystemGameInfo.WorldSettings.BlocksTextureName), OpenFileMode.Read))
                                {
                                    textureData = ModsManager.StreamToBytes(s);
                                }
                            }
                            string xmlData = CommonLib.GetNowProject(this);
                            CommonLib.Net.SendPackage(PackageFlag.ClientJoin, w => { w.Put(textureData != null); if (textureData != null) w.PutBytesWithLength(textureData); w.Put(xmlData); }, c);
                            break;
                        }
                    case ClientState.NotConnected:
                        {
                            subsystemPlayers.MakePlayerOffline(c.GUID);
                            break;
                        }
                    case ClientState.ProjectLoaded:
                        {
                            List<Entity> sendList = new List<Entity>();
                            foreach (var obj in m_entities.Keys)
                            {
                                sendList.Add(obj);
                            }
                            //向客户端广播实体列表
                            CommonLib.Net.QueuePackage(new Packages.EntityPackage(sendList) { To = c });
                            //如果创建了PlayerData向其它客户端广播创建PlayerData
                            if (c.CachePlayerData != null)
                            {
                                CommonLib.Net.QueuePackage(new Packages.PlayerDataPackage(c.CachePlayerData, Packages.PlayerDataPackage.DataType.AddPlayer) { Except = c });
                                c.CachePlayerData = null;
                            }
                            //如果有实体，添加到Project中并广播给其它客户端
                            if (c.CachePlayerEntity != null)
                            {
                                AddEntity(c.CachePlayerEntity);
								c.CachePlayerEntity = null;
                            }
                            break;
                        }
                }
            }
            else
            {
                switch (c.State)
                {
                    case ClientState.NotConnected:
                        subsystemPlayers.MakePlayerOffline(c.GUID);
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
#if NOGUI

				if(BanManager.IsBan(client.PlayerData.Name, client.Peer.EndPoint.Address.ToString()) == true)
				{
                    CommonLib.Net.RemoveClientImmediate(client, "你被禁止加入该服务器");
                    return;
				}
#endif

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

		public FurnitureInventoryPanel FindFurnitureInventorPanel(IClient client)
        {
			var player = subsystemPlayers.PlayersData.Find(x => x.Client == client);
            if (player != null && player.ComponentPlayer != null)
            {
				var creativeWidget = new CreativeInventoryWidget(player.ComponentPlayer.Entity);
				return creativeWidget.furnitureInventoryPanel;
				
            }
            return null;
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
						bool JoinOrQuit = p.Reader.GetBool();
						PlayerData fromp = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == from);
						PlayerData top = subsystemPlayers.m_playersData.Find(x => x.ClientId.HasValue && x.ClientId.Value == to);
						if (fromp != null && top != null)
						{
                            if (JoinOrQuit == false && result == true)
                            {
                                //加入队伍
                                if (subsystemPlayers.ServerGroups.TryGetValue(fromp.GroupKey, out var v))
                                {
                                    if (!v.members.Contains(top.PlayerGUID))
                                    {
                                        v.members.Add(top.PlayerGUID);
                                        top.GroupKey = fromp.GroupKey;
                                    }
                                }
                            }
                            else
                            {
                                //退出队伍
                                if (subsystemPlayers.ServerGroups.TryGetValue(fromp.GroupKey, out var v))
                                {
                                    if (v.members.Contains(top.PlayerGUID))
                                    {
                                        v.members.Remove(top.PlayerGUID);
                                        top.GroupKey = string.Empty;
                                    }
                                }
                            }
                            CommonLib.Net.SendPackage(PackageFlag.AddFriendReply, w => { w.Put(from); w.Put(to); w.Put(result);w.Put(JoinOrQuit); });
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
										//退出队伍
                                        fromp.GroupKey = string.Empty;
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
                            if (JoinOrQuit == false && result == true)
                            {
                                //加入队伍
                                if (subsystemPlayers.ServerGroups.TryGetValue(fromp.GroupKey, out var v))
                                {
                                    if (!v.members.Contains(top.PlayerGUID))
                                    {
                                        v.members.Add(top.PlayerGUID);
                                        top.GroupKey = fromp.GroupKey;
                                    }
                                }
                            }
                            else
                            {
                                //退出队伍
                                if (subsystemPlayers.ServerGroups.TryGetValue(fromp.GroupKey, out var v))
                                {
                                    if (v.members.Contains(top.PlayerGUID))
                                    {
                                        v.members.Remove(top.PlayerGUID);
                                        top.GroupKey = string.Empty;
                                    }
                                }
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
                    entity.EntityId = (ushort)entitiesDatum.Id;
                    dictionary.Add(entitiesDatum.Id, entity);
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
