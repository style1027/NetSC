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
using Engine.Graphics;
using LiteNetLib.Utils;
using Engine.Media;
using System.IO;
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

		public const string Server_Version = "x110.6.3";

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
					EntityAdded += (obj, arg) =>
					{
						DisableBehaviors(arg.Entity);
					};
					CommonLib.Net.OnRecieve += OnClientRecievePackage;
					CommonLib.Net.OnClientStateChanged += (c) =>
					{
						switch (c.state)
						{
							case Client.State.NotConnected:
								{
									var playerData = subsystemPlayers.PlayersData.FirstOrDefault(pd => pd.PlayerGUID == c.GUID);
									if (playerData != null && !playerData.IsMainPlayer)
									{
										subsystemPlayers.MakePlayerOffline(playerData);
									}
									CharacterSkinsManager.RemoveNetSkin(c);
									//sentChunks.Remove(c);
									break;
								}
						}
					};
				}

				if (CommonLib.WorkType == WorkType.Server)
                {
					EntityAdded += (obj, arg) =>
					{
						foreach (var p in CommonLib.Net.Peers)
                        {
							if (p.state == Client.State.Playing)
                            {								
								SendEntity(arg.Entity, p);
							}
                        }
					};
					EntityRemoved += (obj, arg) =>
					{
						foreach (var p in CommonLib.Net.Peers)
						{
							if (p.state == Client.State.Playing)
							{
								SendRemoveEntity(arg.Entity, p);
							}
						}
					};
					CommonLib.Net.OnRecieve += OnServerRecievePackage;
					CommonLib.Net.OnClientStateChanged += GrantClient;
					CommonLib.Net.OnClientStateChanged += (c) =>
					{
						switch (c.state)
                        {
							case Client.State.Connected:
                                {
									CommonLib.Net.SendPackage(PackageFlag.NetProject, w => w.Put(CommonLib.Compress(System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(project)))),c);
									CommonLib.Net.SendPackage(PackageFlag.BlockTexture, w =>
									{
										if (!string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.BlocksTextureName))
										{
											using (var s = Storage.OpenFile(BlocksTexturesManager.GetFileName(subsystemGameInfo.WorldSettings.BlocksTextureName), OpenFileMode.Read))
											{
												w.Put(ModsManager.StreamToBytes(s));
											}
										}
									}, c);
									//sentChunks[c] = new HashSet<Point2>();
									break;
								}
							case Client.State.NotConnected:
                                {
									var playerData = subsystemPlayers.PlayersData.FirstOrDefault(pd => pd.PlayerGUID == c.GUID);
									if (playerData != null && !playerData.IsMainPlayer)
									{
										subsystemPlayers.MakePlayerOffline(playerData);
									}
									CharacterSkinsManager.RemoveNetSkin(c);
									//sentChunks.Remove(c);
									break;
								}
							case Client.State.Playing:
                                {
									foreach (Entity e in Entities)
                                    {
										SendEntity(e, c);
									}
									subsystemPlayers.MakePlayerOnline(c.GUID);
									break;
                                }
                        }
					};
				}

				Load(dictionary, projectData);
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
		public void GrantClient(Client client) {
			if (client.state == Client.State.Playing) {
				if (client.Granted == false && string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.Password) == false)
				{
					CommonLib.Net.RemoveClientImmediate(client, "未经验证的客户端");
				}
				else if (string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.Password))
				{
					client.Granted = true;
				}
			}
		}
		public static void DisableBehaviors(Entity e)
        {
			var subUpdate = e.Project.FindSubsystem<SubsystemUpdate>();
			foreach (var c in e.FindComponents<IUpdateable>())
			{
				if (c is ComponentBehavior || c is ComponentBehaviorSelector)
				{
					subUpdate.RemoveUpdateable(c);
				}
			}
		}

		public static void EnableBehaviors(Entity e)
        {
			var subUpdate = e.Project.FindSubsystem<SubsystemUpdate>();
			foreach (var c in e.FindComponents<IUpdateable>())
			{
				if (c is ComponentBehavior || c is ComponentBehaviorSelector)
				{
					subUpdate.AddUpdateable(c);
				}
			}
		}

		public new Entity CreateEntity(ValuesDictionary valuesDictionary)
		{
			try
			{
				var entity = new Entity(this, valuesDictionary);
				var idToEntityMap = new IdToEntityMap(new Dictionary<int, Entity>());
				entity.publicLoadEntity(valuesDictionary, idToEntityMap);
				return entity;
			}
			catch (Exception innerException)
			{
				if (CommonLib.WorkType == WorkType.Server) CommonLib.Net.Stop();
				throw new Exception($"Error creating entity from template \"{valuesDictionary.DatabaseObject.Name}\".", innerException);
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

		public static void SendAddPickable(Pickable pick, Client to)
        {
			CommonLib.Net.SendPackage(PackageFlag.AddPickable, w =>
			{
				w.Put(pick.Id);
				w.Put(pick.Value);
				w.Put(pick.Count);
				w.PutVector3(pick.Position);
				w.PutVector3(pick.Velocity);
			}, to);
        }

		public static Pickable RecieveAddPickable(Package p)
		{
			var r = p.Reader;
			var pick = new Pickable
			{
				Id = r.GetUShort(),
				Value = r.GetInt(),
				Count = r.GetInt(),
				Position = r.GetVector3(),
				Velocity = r.GetVector3(),
				CreationTime = subsystemGameInfo.TotalElapsedGameTime,
				ToRemove = false
			};
			return pick;
		}

		public static void SendRemoveEntity(Entity toRemove, Client to)
        {
			var tag = toRemove.FindComponent<ComponentNetworkTag>();
			if (tag != null)
				CommonLib.Net.SendPackage(PackageFlag.RemoveEntity, w => w.Put(tag.Id), to);
        }

		public static void SendEntity(Entity e, Client to)
        {
			var pl = e.FindComponent<ComponentPlayer>();
			if (pl == null)
            {
				CommonLib.Net.SendPackage(PackageFlag.AddEntity, w => w.PutEntity(e), to);
			}
			else
            {
				AsyncDispatcher.Dispatch(() =>
				{
					if (!e.IsAddedToProject || !to.IsConnected) return true;
					if (to.KnowsPlayer(pl.Guid))
                    {
						CommonLib.Net.SendPackage(PackageFlag.AddEntity, w => w.PutEntity(e), to);
						return true;
					}
					return false;
				});
            }
        }

        public static void SendPlayerInput(ComponentPlayer cp)
        {
			CommonLib.Net.Send(CommonLib.Net.MakePackage(PackageFlag.PlayerInput, w => WritePlayerInput(w, cp)));
        }

		public static void WritePlayerInput(NetDataWriter w, ComponentPlayer cp)
        {
			w.Put(cp.ComponentBody.Generation);
			int flags = 0;
			flags |= cp.ComponentLocomotion.IsCreativeFlyEnabled ? 1 : 0;
			flags |= cp.ComponentMiner.PokingPhase > 0 ? (1 << 1) : 0;
			flags |= cp.ComponentBody.IsSneaking ? (1 << 2) : 0;
			flags |= cp.ComponentBody.ParentBody != null ? (1 << 3) : 0;
			flags |= (cp.ComponentMiner.Inventory.ActiveSlotIndex & 15) << 4;
			w.Put((byte)flags);
			var lookAngles = cp.ComponentLocomotion.LookAngles;
			w.Put((sbyte)(lookAngles.X / MathUtils.DegToRad(280f) * 128f));
			w.Put((sbyte)(lookAngles.Y / MathUtils.DegToRad(164f) * 128f));
			WriteBody(w, cp.ComponentBody.ParentBody ?? cp.ComponentBody);
		}

		public static void ReadPlayerInput(NetDataReader r, ComponentPlayer cp, float dt)
		{
			var gen = r.GetByte();
			if (SubsystemBodies.IsGenerationLessThan(cp.ComponentBody.Generation, gen))
            {
				cp.ComponentBody.Generation = gen;
				var flags = r.GetByte();
				cp.ComponentLocomotion.IsCreativeFlyEnabled = (flags & 1) != 0;
				if ((flags & (1 << 1)) != 0)
				{
					cp.ComponentMiner.Poke(false);
				}
				cp.ComponentBody.IsSneaking = (flags & (1 << 2)) != 0;
				cp.ComponentMiner.Inventory.ActiveSlotIndex = (flags >> 4) & 15;
				var angles = new Vector2
				{
					X = r.GetSByte() * (MathUtils.DegToRad(140f) * 2) / 128f,
					Y = r.GetSByte() * (MathUtils.DegToRad(82f) * 2) / 128f
				};
				cp.ComponentLocomotion.netLookAngles.SetValue(angles);
				if ((flags & (1 << 3)) != 0)
				{
					if (cp.ComponentBody.ParentBody != null)
					{
						ReadBody(r, cp.ComponentBody.ParentBody, dt);
					}
				}
				else
				{
					ReadBody(r, cp.ComponentBody, dt);
				}
			}
		}

        public static void WritePlayer(NetDataWriter w, ComponentPlayer cp)
        {
			int flags = 0;
			flags |= cp.ComponentLocomotion.IsCreativeFlyEnabled ? 1 : 0;
			flags |= cp.ComponentMiner.PokingPhase > 0 ? (1 << 1) : 0;
			flags |= cp.ComponentBody.IsSneaking ? (1 << 2) : 0;
			flags |= (cp.ComponentMiner.Inventory.ActiveSlotIndex & 15) << 4;
			w.Put((byte)flags);
			WriteCreature(w, cp);
		}

		public static void ReadPlayer(NetDataReader r, ComponentPlayer cp, float dt)
        {
			var flags = r.GetByte();
			cp.ComponentLocomotion.IsCreativeFlyEnabled = (flags & 1) != 0;
			if ((flags & (1 << 1)) != 0)
            {
				cp.ComponentMiner.Poke(false);
            }
			cp.ComponentBody.IsSneaking = (flags & (1 << 2)) != 0;
			cp.ComponentMiner.Inventory.ActiveSlotIndex = (flags >> 4) & 15;
			if (cp.ComponentLocomotion.IsCreativeFlyEnabled)
            {
				cp.ComponentBody.netPosition.SetWalkSpeed(cp.ComponentLocomotion.FlySpeed);
            }
            else if (cp.ComponentBody.IsSneaking)
            {
				cp.ComponentBody.netPosition.SetWalkSpeed(cp.ComponentLocomotion.WalkSpeed * 0.66f);
            }
			else
            {
				cp.ComponentBody.netPosition.SetWalkSpeed(cp.ComponentLocomotion.WalkSpeed);
			}
			ReadCreature(r, cp, dt);
		}

		public static void WriteCreature(NetDataWriter w, ComponentCreature c)
		{
			int flag = 0;
			flag |= c.ComponentCreatureModel.LastAttackOrder ? 1 : 0;
			flag |= c.ComponentCreatureModel.LastFeedOrder ? (1 << 1) : 0;
			w.Put((byte)flag);
            var lookAngles = c.ComponentLocomotion.LookAngles;
            w.Put((sbyte)(lookAngles.X / MathUtils.DegToRad(280f) * 128f));
            w.Put((sbyte)(lookAngles.Y / MathUtils.DegToRad(164f) * 128f));
            //w.PutVector2(c.ComponentLocomotion.LookAngles);
            WriteBody(w, c.ComponentBody);
		}

		public static void ReadCreature(NetDataReader r, ComponentCreature c, float dt)
		{
			int flag = r.GetByte();
			c.ComponentCreatureModel.AttackOrder = (flag & 1) != 0;
			c.ComponentCreatureModel.FeedOrder = (flag & (1 << 1)) != 0;
			var angles = new Vector2
			{
				X = r.GetSByte() * (MathUtils.DegToRad(140f) * 2) / 128f,
				Y = r.GetSByte() * (MathUtils.DegToRad(82f) * 2) / 128f
			};
			c.ComponentLocomotion.netLookAngles.SetValue(angles);
			//c.ComponentLocomotion.netLookAngles.SetValue(r.GetVector2());
			ReadBody(r, c.ComponentBody, dt);
		}

		public static void WriteBody(NetDataWriter w, ComponentBody b)
		{
			w.PutVector3(b.Position);
			var rotation = b.Rotation;
			float num2 = MathUtils.Atan2(2f * rotation.Y * rotation.W - 2f * rotation.X * rotation.Z, 1f - 2f * rotation.Y * rotation.Y - 2f * rotation.Z * rotation.Z);
			w.Put((sbyte)(num2 / MathUtils.DegToRad(180f) * 128f));
			//var ypr = b.Rotation.ToYawPitchRoll();
			//w.PutSmallFloat(ypr.X / MathUtils.DegToRad(180f));
			//w.PutSmallFloat(ypr.Y / MathUtils.DegToRad(180f));
			//w.PutSmallFloat(ypr.Z / MathUtils.DegToRad(180f));
			//w.PutQuaternion(b.Rotation);
		}

		public static void ReadBody(NetDataReader r, ComponentBody body, float dt)
		{
			if (body.ParentBody != null) return;
			
			var prev_pos = body.Position;
			var curr_pos = r.GetVector3();
			body.netPosition.SetValue(curr_pos);
            body.Velocity = (curr_pos - prev_pos) / dt;
			body.netRotation.SetValue(r.GetSByte() * MathUtils.DegToRad(180f) / 128f);
			//Vector3 ypr = new Vector3
			//{
				//X = r.GetSmallFloat() * MathUtils.DegToRad(180f),
				//Y = r.GetSmallFloat() * MathUtils.DegToRad(180f),
				//Z = r.GetSmallFloat() * MathUtils.DegToRad(180f)
			//};
			//body.netRotation.SetValue(Quaternion.CreateFromYawPitchRoll(ypr.X, ypr.Y, ypr.Z));
			//body.netRotation.SetValue(r.GetQuaternion());
		}

		private float GetBodyFrequency(ComponentBody cb, Guid guid)
        {
			var cp = subsystemPlayers.ComponentPlayers.FirstOrDefault(p => p.Guid == guid);
			if (cp != null)
            {
				return SubsystemBodies.GetNetUpdateFrequency(Vector3.DistanceSquared(cp.ComponentBody.Position, cb.Position));
            }
			return SubsystemBodies.GetNetUpdateFrequency(float.PositiveInfinity);
        }

		public static void SendChunk(Point2 pos, TerrainChunk chunk, Client client)
        {
			CommonLib.Net.SendPackage(PackageFlag.ChunkReply, w =>
			{
				w.PutPoint2(pos);
				if (chunk != null) w.PutTerrainChunk(chunk);
			}, client);
		}

        private void OnServerRecievePackage(Package p)
        {
			switch (p.Flag)
            {
				// server side
				case PackageFlag.CreatePlayer:
					{
						var pd = CommonLib.DeseralizePlayerData(p.Reader.GetString());
						subsystemPlayers.AddPlayerData(pd);
						var pd2 = subsystemPlayers.FindPlayerData(pdd => pdd.PlayerGUID == pd.PlayerGUID);
						if (pd2 != null)
						{
							CommonLib.Net.SendToAll(
								CommonLib.Net.MakePackage(PackageFlag.AddPlayer, w =>
								{
									w.Put(pd2.PlayerIndex);
									w.Put(CommonLib.SerializePlayerData(pd2));
								}), true);
							if (!string.IsNullOrEmpty(SettingsManager.Notice))
								CommonLib.Net.SendPackage(PackageFlag.AddMessage, w =>
								{
									w.Put(CommonLib.Net.Self.ID);
									w.Put(SettingsManager.Notice);
								}, p.FromClient);
						}
						else
						{
							CommonLib.Net.RemoveClient(p.FromClient);
						}
						break;
					}
				case PackageFlag.ChunkRequest:
                    {
						var pos = p.Reader.GetPoint2();
						//int index = subsystemPlayers.FindPlayerData(pd => pd.PlayerGUID == p.Guid).PlayerIndex;

						var flag = subsystemTerrain.TerrainSerializer.m_chunkOffsets.ContainsKey(pos);
						var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(pos.X, pos.Y);
						if (!flag && (chunk == null || chunk.ModificationCounter == 0))
						{
							//Log.Information("sending null chunk for " + pos);
							SendChunk(pos, null, p.FromClient);
                        }
						else if (chunk != null && chunk.State >= TerrainChunkState.InvalidLight)
						{
                            //Log.Information("sending loaded chunk for " + pos);
                            SendChunk(pos, chunk, p.FromClient);
						}
						else
						{
							subsystemTerrain.TerrainUpdater.QueueChunkToLoad(pos, (c) =>
							{
                                //Log.Information("sending generated chunk for " + pos);
                                SendChunk(pos, c, p.FromClient);
							});
						}
						break;
                    }
				case PackageFlag.Restart:
					{
						var guid = p.Guid;
						var pd = subsystemPlayers.PlayersData.FirstOrDefault(pdd => pdd.PlayerGUID == guid);
						if (pd != null)
                        {
							pd.readyToRestart = true;
							pd.Update();
							//AsyncDispatcher.Dispatch(() =>
							//{
							//	var cp = subsystemPlayers.ComponentPlayers.FirstOrDefault(cpp => cpp.Guid == guid);
							//	if (cp != null && !cp.PlayerData.IsDead && cp.PlayerData.IsReadyForPlaying)
							//	{
							//		SendEntity(pd.ComponentPlayer.Entity, p.FromClient);
							//		return true;
							//	}
							//	return false;
							//});
						}
						break;
                    }
                case PackageFlag.InventoryDragDropRequest:
                    {
                        int sid = p.Reader.GetInt();
                        int sindex = p.Reader.GetUShort();
						byte flag = p.Reader.GetByte();
                        var dragMode = (DragMode)(flag & 127);
						bool processingOnly = (flag & 128) != 0;
                        int tid = p.Reader.GetInt();
                        int tindex = p.Reader.GetUShort();
                        if (inventories.FindInventoryById(sid, out IInventory inventory) && inventories.FindInventoryById(tid, out IInventory inventory1))
                        {
                            InventorySlotWidget.HandleDragDrop(inventory, sindex, dragMode, inventory1, tindex, processingOnly);
                        }
                        break;
                    }
                case PackageFlag.InventoryMoveItemRequest:
                    {
                        int sid = p.Reader.GetInt();
                        int sindex = p.Reader.GetUShort();
                        int count = p.Reader.GetInt();
                        int tid = p.Reader.GetInt();
                        int tindex = p.Reader.GetUShort();
                        if (inventories.FindInventoryById(sid, out IInventory inventory) && inventories.FindInventoryById(tid, out IInventory inventory1))
                        {
                            InventorySlotWidget.HandleMoveItem(inventory, sindex, inventory1, tindex, count);
                        }
                        break;
                    }
                case PackageFlag.DragDropRequest:
					{
						ViewWidget.DragDropRequest(p);
						break;
                    }
				case PackageFlag.PlayerInput:
                    {
						PlayerAction(p.Guid, pl => ReadPlayerInput(p.Reader, pl, ComponentPlayer.NetUpdateFrequency));
						break;
                    }
				case PackageFlag.RemovePickableRequest:
                    {
						subsystemPickables.VerifyPickableRemove(p.Reader.GetUShort(), p.FromClient);
						break;
                    }
				case PackageFlag.ChangeInventorySlotRequest:
                    {
						ComponentInventoryBase.RecieveSlotChange(p);
						break;
                    }
				case PackageFlag.Interact:
                    {
						PlayerAction(p.Guid, pl => pl.RecieveInteract(p));
						break;
                    }
				case PackageFlag.SleepRequest://服务器响应Sleep请求,由于是点击Sleep按钮发生，所以需要判断CanSleep
                    {
						PlayerAction(p.Guid, pl => {
							byte? cid = pl.PlayerData.ClientId;
							if (!pl.ComponentSleep.CanSleep(out string reason))
							{
								if (cid.HasValue)
								{//直接发送睡眠包改为可接收原因的睡眠包
									CommonLib.Net.SendPackage(PackageFlag.SleepAllowWakeUp, w => { w.Put(cid.Value); w.Put(false); w.Put(reason); });
								}
							}
							else {
								if (cid.HasValue) {
									//服务器返回结果
									pl.ComponentSleep.Sleep(true);
									CommonLib.Net.SendPackage(PackageFlag.SleepAllowWakeUp, w => { w.Put(cid.Value); w.Put(true); });
								}
							}
						});
						break;
                    }
				case PackageFlag.WakeUpRequest:
                    {
						PlayerAction(p.Guid, pl => pl.ComponentSleep.WakeUp());
						break;
                    }
				case PackageFlag.ChokeRequest:
                    {
						PlayerAction(p.Guid, pl =>
							pl.ComponentHealth.Injure(0.1f, null, true, LanguageControl.Get(VitalStatsWidget.fName, "Choked")));
						break;
					}
				case PackageFlag.ClientKnowPlayer:
                    {
						var guid = p.Reader.GetGuid();
						p.FromClient.UpdateKnowsPlayer(guid);
						break;
                    }
				case PackageFlag.EatRequest:
					{
						PlayerAction(p.Guid, pl =>
						{
							pl.ComponentVitalStats.Eat(p.Reader.GetInt());
						});
						break;
					}
				case PackageFlag.ChangeEditableRequest:
                    {
						CommonLib.RecieveEditItemRequest(p, p.Guid, this);
						break;
                    }
				case PackageFlag.ClientInjure:
                    {
						PlayerAction(p.Guid, pl =>
						{
							float amount = p.Reader.GetFloat();
							var reason = LanguageControl.Get(ComponentHealth.fName, 2);
							pl.ComponentHealth.NetInjure(amount, null, reason);
							var reply = CommonLib.Net.MakePackage(PackageFlag.Injure, w =>
							{
								w.Put(pl.ComponentBody.CreatureID);
								w.Put((byte)0);
								w.Put(amount);
								w.Put(reason);
							});
							CommonLib.Net.SendToAllExcept(reply, p.FromClientID);
						});
						break;
                    }
				case PackageFlag.ChangePlayerDataRequest:
                    {
						var pd = subsystemPlayers.PlayersData.FirstOrDefault(pdd => pdd.PlayerGUID == p.Guid);
						if (pd != null)
						{
							pd.Name = p.Reader.GetString();
							pd.CharacterSkinName = p.Reader.GetString();
							CommonLib.Net.SendPackage(PackageFlag.ChangePlayerData, w =>
							{
								w.Put(p.FromClientID);
								w.Put(pd.Name);
								w.Put(pd.CharacterSkinName);
							});
						}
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
				case PackageFlag.MountRequest:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentRider>();
						var mount = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentMount>();
						if (rider != null && mount != null)
						{
							rider.StartMounting(mount);
						}
						break;
					}
				case PackageFlag.DismountRequest:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentRider>();
						if (rider != null)
						{
							rider.StartDismounting();
						}
						break;
					}
				case PackageFlag.ClientAddMessage:
                    {
						FindSubsystem<SubsystemGameWidgets>().AddMessage(p.Reader.GetString(), p.FromClientID);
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
				case PackageFlag.ChangeTimeOfDayRequest:
                    {
						byte type = p.Reader.GetByte();
						subsystemTimeOfDay.TimeOfDayOffset += subsystemTimeOfDay.GetTimeOfDayOffset(type);
						var reply = CommonLib.Net.MakePackage(PackageFlag.ChangeTimeOfDay, w => w.Put(type));
						CommonLib.Net.SendToAllExcept(reply, p.FromClientID);
						break;
					}
				case PackageFlag.MakeLightningRequest:
                    {
						var pos = p.Reader.GetVector3();
						subsystemSky.NetMakeLightingStrike(pos);
						var reply = CommonLib.Net.MakePackage(PackageFlag.MakeLightning, w => w.PutVector3(pos));
						CommonLib.Net.SendToAllExcept(reply, p.FromClientID);
						break;
                    }
				case PackageFlag.AddFurnitureRequest:
                    {
						var vdict = CommonLib.ReadVDict(p.Reader.GetString());
						var furniture = new FurnitureDesign(0, subsystemTerrain, vdict);
						furniture = FindSubsystem<SubsystemFurnitureBlockBehavior>().TryAddDesign(furniture);
						if (furniture == null)
						{
							CommonLib.Net.SendPackage(PackageFlag.AddFurniture, w => w.Put(-1), p.FromClient);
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
				case PackageFlag.SetCharacterSkinsRequest: {
						string name = p.Reader.GetString();
						bool check = CharacterSkinsManager.IsNetSkinContainsKey(name, out Image image);
						//如果服务器没有，则向所有客户端请求数据，如果有，则直接返回数据给客户端
						CommonLib.Net.SendPackage(PackageFlag.SetCharacterSkinsReply, w => {
							w.Put(check); w.Put(name); 
							if (check)
							{
								MemoryStream memoryStream = new MemoryStream();
								Image.Save(image, memoryStream, ImageFileFormat.Png, true);
								w.PutBytesWithLength(memoryStream.ToArray());
							}
						});
						break;
					}
				case PackageFlag.SendCharacterSkinsRequest: {
						//服务器接受客户端的皮肤，并进行广播
						string name = p.Reader.GetString();
						byte[] data = p.Reader.GetBytesWithLength();
						if(!CharacterSkinsManager.NetRequests.Contains(name)) CharacterSkinsManager.NetRequests.Add(name);
						Image ic = Image.Load(new MemoryStream(data));
						if (CharacterSkinsManager.IsNetSkinContainsKey(name, out Image image))
						{
							image = ic;
						}else {
							CharacterSkinsManager.AddNetSkin(p.FromClient, name, ic);
						}
						CommonLib.Net.SendToAllExcept(CommonLib.Net.MakePackage(PackageFlag.SendCharacterSkinsReply, w => { w.Put(name); w.PutBytesWithLength(data); }), p.FromClient);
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
				case PackageFlag.AdventureRestart:
					{
						byte cid = p.FromClientID;
						PlayerAction(cid, (player) => { player.ComponentHealth.IsInvulnerable = false; });
						break;
					}
				case PackageFlag.ProcessSlotItemsRequest: {
						int sourceInventoryId = p.Reader.GetInt();
						int sourceSlotIndex = p.Reader.GetInt();
						int targetInventoryId = p.Reader.GetInt();
						int targetSlotIndex = p.Reader.GetInt();
						DragMode dragMode = (DragMode)p.Reader.GetByte();
						if (inventories.FindInventoryById(sourceInventoryId,out IInventory sourceInventory)) {
							if (inventories.FindInventoryById(targetInventoryId, out IInventory targetInventory)) {
								int slotValue = sourceInventory.GetSlotValue(sourceSlotIndex);
								int slotValue2 = targetInventory.GetSlotValue(targetSlotIndex);
								int num = sourceInventory.GetSlotCount(sourceSlotIndex);
								int slotCount = targetInventory.GetSlotCount(targetSlotIndex);
								int slotCapacity = targetInventory.GetSlotCapacity(targetSlotIndex, slotValue);
								int slotProcessCapacity = targetInventory.GetSlotProcessCapacity(targetSlotIndex, slotValue);
								int processCount = sourceInventory.RemoveSlotItems(sourceSlotIndex, MathUtils.Min(num, slotProcessCapacity));
								targetInventory.ProcessSlotItems(targetSlotIndex, slotValue, num, processCount, out int processedValue, out int processedCount);
								if (processedValue != 0 && processedCount != 0)
								{
									CommonLib.Net.SendPackage(PackageFlag.ProcessSlotItemsReply,w=> {
										w.Put(targetInventoryId);
										w.Put(targetSlotIndex);
										w.Put(slotValue);
										w.Put(num);
										w.Put(processCount);
									});
									int count = MathUtils.Min(sourceInventory.GetSlotCapacity(sourceSlotIndex, processedValue), processedCount);
									sourceInventory.AddSlotItems(sourceSlotIndex, processedValue, count);
								}
							}
						}
						break;
					}
			}
		}

		private void OnClientRecievePackage(Package p)
		{
			switch (p.Flag)
			{
				// client side
				case PackageFlag.AddPlayer:
					{
						var index = p.Reader.GetInt();
						var pd = CommonLib.DeseralizePlayerData(p.Reader.GetString());
						pd.PlayerIndex = index;
						subsystemPlayers.AddPlayerData(pd, true);
						CommonLib.Net.SendPackage(PackageFlag.ClientKnowPlayer, w => w.PutGuid(pd.PlayerGUID));
						break;
					}
				case PackageFlag.ChangePlayerData:
					{
						byte cid = p.Reader.GetByte();
						var guid = CommonLib.Net.GetClientByID(cid)?.GUID;
						var pd = subsystemPlayers.PlayersData.FirstOrDefault(pdd => pdd.PlayerGUID == guid);
						if (pd != null)
						{
							pd.Name = p.Reader.GetString();
							pd.CharacterSkinName = p.Reader.GetString();
						}
						break;
					}
				case PackageFlag.AddEntity:
					{
						var e = p.Reader.GetEntity();
#if ENTITY_STAT
						Log.Debug($"recieved {e.ValuesDictionary.DatabaseObject.Name} entity : {e.FindComponent<ComponentNetworkTag>().Id}");
						Log.Debug($"total entities: {Entities.Count + 1}");
#endif
						AddEntity(e);
						break;
					}
				case PackageFlag.RemoveEntity:
					{
						var id = p.Reader.GetUShort();
						var e = inventories.FindEntityById(id);
						if (e != null) RemoveEntity(e, true);
						break;
					}
				case PackageFlag.ChunkReply:
					{
						var pos = p.Reader.GetPoint2();
						var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(pos.X, pos.Y);
						subsystemTerrain.TerrainUpdater.m_recievedChunks.Add(pos);
						if (chunk != null)
						{
							//if (p.Reader.EndOfData) throw new Exception("end of data");
							if (!p.Reader.EndOfData && !chunk.IsLoaded)
							{
								p.Reader.GetTerrainChunk(chunk);
								chunk.IsLoaded = true;
								//chunk.AreBehaviorsNotified = false;
								chunk.ModificationCounter = 1;
								subsystemTerrain.TerrainUpdater.DowngradeChunkNeighborhoodState(pos, 1, TerrainChunkState.InvalidLight, forceGeometryRegeneration: false);
							}
						}
						else
						{
							Log.Information("skipping chunk at: " + pos);
						}
						break;
					}
				case PackageFlag.AddPickable:
					{
						Pickable pick = RecieveAddPickable(p);
						AsyncDispatcher.Dispatch(() =>
						{
							subsystemPickables.AddNetPickable(ref pick, p.FromClient);
						});
						break;
					}
				case PackageFlag.RemovePickable:
					{
						subsystemPickables.RemoveNetPickable(p.Reader.GetUShort());
						break;
					}
				case PackageFlag.ChangeBody:
					{
						var r = p.Reader;
						var gen = r.GetByte();
						var id = r.GetByte();
						var body = subsystemBodies.FindBodyByCreatureID(id);
                        if (body != null && SubsystemBodies.IsGenerationLessThan(body.Generation, gen) && body.ParentBody == null)
                            //if (body != null)
						{
							body.Generation = gen;
							var c = body.Entity.FindComponent<ComponentCreature>();
							var dt = GetBodyFrequency(body, CommonLib.Net.Self.GUID);

							if (c != null)
							{
								if (c is ComponentPlayer player)
								{
									ReadPlayer(r, player, dt);
								}
								else
								{
									ReadCreature(r, c, dt);
								}
							}
							else
							{
								ReadBody(r, body, dt);
							}
						}
						break;
					}
				case PackageFlag.ChangeInventorySlot:
					{
						ComponentInventoryBase.RecieveSlotChange(p);
						break;
					}
				case PackageFlag.ChangeCell:
					{
						subsystemTerrain.RecieveCell(p);
						break;
					}
				case PackageFlag.ChangeCellMulti:
					{
						subsystemTerrain.RecieveCellMulti(p);
						break;
					}
				case PackageFlag.AddProjectile:
					{
						subsystemProjectiles.RecieveAddProjectile(p);
						break;
					}
				case PackageFlag.Injure:
					{
						ComponentHealth.RecieveInjure(p, subsystemBodies);
						break;
					}
				case PackageFlag.AttackResult:
					{
						ComponentMiner.RecieveAttackResult(p, this);
						break;
					}
				case PackageFlag.AttackMissResult:
					{
						ComponentMiner.RecieveAttackMissResult(p, this);
						break;
					}
				case PackageFlag.Sneeze:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentFlu.SneezeNet());
						break;
					}
				case PackageFlag.Cough:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentFlu.CoughNet());
						break;
					}
				case PackageFlag.Puke:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSickness.PukeNet());
						break;
					}
				case PackageFlag.StartSickness:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSickness.StartSicknessNet());
						break;
					}
				case PackageFlag.EndSickness:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSickness.EndSickness());
						break;
					}
				case PackageFlag.StartFlu:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentFlu.StartFluNet());
						break;
					}
				case PackageFlag.Sleep:
					{

						PlayerAction(p.Reader.GetByte(), pl =>
						{

							if (p.Reader.GetBool() == false)
							{
								pl.ComponentGui.DisplaySmallMessage(p.Reader.GetString(), Color.White, blinking: false, playNotificationSound: false);
							}
							else pl.ComponentSleep.NetSleep(false);

						});

						break;
					}
				case PackageFlag.SleepAllowWakeUp:
					{
						PlayerAction(p.Reader.GetByte(), pl =>
						{

							if (p.Reader.GetBool() == false)
							{
								pl.ComponentGui.DisplaySmallMessage(p.Reader.GetString(), Color.White, blinking: false, playNotificationSound: false);
							}
							else pl.ComponentSleep.NetSleep(true);

						});
						break;
					}
				case PackageFlag.WakeUp:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSleep.NetWakeUp());
						break;
					}
				case PackageFlag.ExplodeCells:
					{
						subsystemExplosions.RecieveExplodeCells(p);
						break;
					}
				case PackageFlag.AimHandAngle:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.RecieveAimAxisAngle(p));
						break;
					}
				case PackageFlag.Eat:
					{
						PlayerAction(p.Reader.GetByte(), pl =>
						{
							if (!pl.PlayerData.IsMainPlayer) pl.ComponentVitalStats.Eat(p.Reader.GetInt());
						});
						break;
					}
				case PackageFlag.ChangeEditableItemData:
					{
						CommonLib.RecieveChangeEditableItemData(p, this);
						break;
					}
				case PackageFlag.UpdateElectricBlock:
					{
						CommonLib.RecieveUpdateElectricBlock(p, this);
						break;
					}
				case PackageFlag.PlayerImpulse:
					{
						PlayerAction(CommonLib.Net.Self.GUID, pl => pl.ComponentBody.ApplyImpulse(p.Reader.GetVector3()));
						break;
					}
				case PackageFlag.Sound:
					{
						SoundContentHelper.PlaySoundContent((SoundContent)p.Reader.GetByte(), p.Reader, this);
						break;
					}
				case PackageFlag.ChangeSignBlock:
					{
						EditSignDialog.ReadSignData(p.Reader, out Point3 pos, out SignData data);
						FindSubsystem<SubsystemSignBlockBehavior>().SetSignData(pos, data.Lines, data.Colors, data.Url);
						break;
					}
				case PackageFlag.Mount:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentRider>();
						var mount = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentMount>();
						if (rider != null && mount != null)
						{
							rider.StartNetMounting(mount);
						}
						else
						{
							Log.Information("mount failed");
						}
						break;
					}
				case PackageFlag.Dismount:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentRider>();
						if (rider != null)
						{
							rider.StartNetDismounting();
						}
						break;
					}
				case PackageFlag.SetOnFire:
					{
						var onFire = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentOnFire>();
						var creature = subsystemBodies.FindBodyByCreatureID(p.Reader.GetByte())?.Entity.FindComponent<ComponentCreature>();
						if (onFire != null)
						{
							onFire.SetOnFire(creature, p.Reader.GetFloat());
						}
						break;
					}
				case PackageFlag.AddMessage:
					{
						byte id = p.Reader.GetByte();
						string msg = p.Reader.GetString();
						FindSubsystem<SubsystemGameWidgets>().AddMessage(msg, id);
						break;
					}
				case PackageFlag.ChangeTimeOfDay:
					{
						subsystemTimeOfDay.TimeOfDayOffset += subsystemTimeOfDay.GetTimeOfDayOffset(p.Reader.GetByte());
						break;
					}
				case PackageFlag.MakeLightning:
					{
						var pos = p.Reader.GetVector3();
						subsystemSky.NetMakeLightingStrike(pos);
						break;
					}
				case PackageFlag.AddExperience:
					{
						var cid = p.Reader.GetByte();
						var count = p.Reader.GetInt();
						var playSound = p.Reader.GetBool();
						PlayerAction(cid, pl => pl.ComponentLevel.AddExperience(count, playSound && subsystemPlayers.MainPlayerData?.ClientId == cid));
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
				case PackageFlag.ResetPiston:
					{
						FindSubsystem<SubsystemPistonBlockBehavior>().RecieveResetPiston(p);
						break;
					}
				case PackageFlag.SetCharacterSkinsReply:
					{
						bool stat = p.Reader.GetBool();
						string name = p.Reader.GetString();
						if (CharacterSkinsManager.NetRequests.Contains(name) == false)
						{
							bool check = CharacterSkinsManager.GetFileName(name, out string filename);
							if (stat == false && check)
							{//客户端有且服务器没有，发送皮肤给服务器
								CommonLib.Net.SendPackage(PackageFlag.SendCharacterSkinsRequest, w =>
								{
									using (Stream stream = Storage.OpenFile(filename, OpenFileMode.Read)) {
										byte[] data = ModsManager.StreamToBytes(stream);
										w.Put(name);
										w.PutBytesWithLength(data);
									}
								});
							}
							if (stat && check == false)
							{//客户端没有且服务器有，接受皮肤
								Image image = Image.Load(new MemoryStream(p.Reader.GetBytesWithLength()));
								CharacterSkinsManager.AddNetSkin(p.FromClient, name, image);
							}
						}
						break;
					}
				case PackageFlag.SendCharacterSkinsReply:
					{
						string name = p.Reader.GetString();
						byte[] data = p.Reader.GetBytesWithLength();
						Image ic = Image.Load(new MemoryStream(data));
						if (CharacterSkinsManager.IsNetSkinContainsKey(name, out Image image))
						{
							image = ic;
						}
						else
						{
							CharacterSkinsManager.AddNetSkin(p.FromClient, name, ic);
						}
						CharacterSkinsManager.NetRequests.Remove(name);
						break;
					}
				case PackageFlag.SyncGameTime:
					{
						subsystemGameInfo.TotalElapsedGameTime = p.Reader.GetDouble();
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
				case PackageFlag.ProcessSlotItemsReply:
					{
						int targetInventoryId = p.Reader.GetInt();
						int targetSlotIndex = p.Reader.GetInt();
						int slotValue = p.Reader.GetInt();
						int num = p.Reader.GetInt();
						int processCount = p.Reader.GetInt();
						if (inventories.FindInventoryById(targetInventoryId, out IInventory targetInventory))
						{
							targetInventory.ProcessSlotItems(targetSlotIndex, slotValue, num, processCount, out int processedValue, out int processedCount);
							AudioManager.PlaySound("Audio/UI/ItemMoved", 1f, 0f, 0f);
						}
						break;
					}
			}
		}

		public static void SendPlayerAction(ComponentPlayer cp, PackageFlag flag, Action<NetDataWriter> action = null)
		{
			var cid = cp.PlayerData.ClientId;
			if (cid.HasValue)
			{
				if (action == null)
					CommonLib.Net.SendPackage(flag, w => w.Put(cid.Value));
				else
					CommonLib.Net.SendPackage(flag, w =>
					{
						w.Put(cid.Value);
						action(w);
					});
			}
		}

		public void PlayerAction(byte cid, Action<ComponentPlayer> action)
        {
			var guid = CommonLib.Net.GetClientByID(cid)?.GUID;
			if (guid != null) PlayerAction(guid, action);
        }

		public void PlayerAction(Guid? guid, Action<ComponentPlayer> action)
        {
			var pl = subsystemPlayers.ComponentPlayers.FirstOrDefault(pll => pll.Guid == guid);
			if (pl != null) action(pl);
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

		private class NetPollUpdate : IUpdateable
		{
			public UpdateOrder UpdateOrder => UpdateOrder.Input;

			public void Update(float dt)
			{
				CommonLib.Net.Update();
			}
		}

		private IUpdateable netPollEvent = new NetPollUpdate();

		public void Load(Dictionary<string, Subsystem> dictionary, ProjectData projectData)
		{
			var loadedSubsystems = new Dictionary<Subsystem, bool>();
			foreach (Subsystem value3 in dictionary.Values)
			{
				LoadSubsystem(value3, dictionary, loadedSubsystems, 0);
			}
			if (CommonLib.WorkType != WorkType.Client && projectData.EntityDataList != null)
			{
				List<Entity> entities = LoadEntities(projectData.EntityDataList, FindSubsystem<SubsystemPlayers>().PlayersData);
				AddEntities(entities);
			}

			if (CommonLib.WorkType == WorkType.Client)
			{
				CommonLib.Net.Send(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => w.Put((byte)Client.State.Playing)));
				var sUpdate = FindSubsystem<SubsystemUpdate>();
                sUpdate.AddUpdateable(FindSubsystem<SubsystemPlayers>().SendPlayerInputUpdatable);
                sUpdate.AddUpdateable(netPollEvent);
			}
			else if (CommonLib.WorkType == WorkType.Server)
			{
				var sUpdate = FindSubsystem<SubsystemUpdate>();
				sUpdate.AddUpdateable(FindSubsystem<SubsystemBodies>().SendBodyUpdatable);
				sUpdate.AddUpdateable(netPollEvent);
			}
		}

		public List<Entity> LoadEntities(EntityDataList entityDataList, IEnumerable<PlayerData> playersData)
		{
			var list = new List<Entity>(entityDataList.EntitiesData.Count);
			var tmpList = new List<EntityData>();
			var dictionary = new Dictionary<int, Entity>();
			var idToEntityMap = new IdToEntityMap(dictionary);
			foreach (EntityData entitiesDatum in entityDataList.EntitiesData)
			{
				var entity = new Entity(this, entitiesDatum.ValuesDictionary);
				var player = entity.FindComponent<ComponentPlayer>();
				if (player != null)
				{
					if (CommonLib.WorkType == WorkType.Server)
                    {
						var guid = entitiesDatum.ValuesDictionary.GetValue<ValuesDictionary>("Player").GetValue<Guid>("PlayerGuid");
						if (playersData.All(pd => pd.PlayerGUID != guid))
						{
							continue;
						}
                    }
                    else if (CommonLib.WorkType == WorkType.Client)
                    {
						continue;
					}
				}
				try
				{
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
