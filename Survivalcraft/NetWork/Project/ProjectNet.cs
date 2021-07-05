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

		public const string Server_Version = "109udp6";

		//public static Dictionary<Client, HashSet<Point2>> sentChunks = new Dictionary<Client, HashSet<Point2>>();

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

				if (CommonLib.WorkType == WorkType.Client)
				{
					EntityAdded += (obj, arg) =>
					{
						DisableBehaviors(arg.Entity);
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
					CommonLib.Net.OnClientStateChanged += (c) =>
					{
						switch (c.state)
                        {
							case Client.State.Connected:
                                {
									Package projP = CommonLib.Net.MakePackage(PackageFlag.NetProject, w => w.Put(System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(project))));
									CommonLib.Net.SendPackage(projP, c);
									Package blockTexP = CommonLib.Net.MakePackage(PackageFlag.BlockTexture, w =>
									{
										if (!string.IsNullOrEmpty(subsystemGameInfo.WorldSettings.BlocksTextureName))
										{
											using (var s = Storage.OpenFile(BlocksTexturesManager.GetFileName(subsystemGameInfo.WorldSettings.BlocksTextureName), OpenFileMode.Read))
											{
												w.Put(ModsManager.StreamToBytes(s));
											}
										}
									});
									CommonLib.Net.SendPackage(blockTexP, c);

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
				else if (CommonLib.WorkType == WorkType.Client)
				{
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

									//sentChunks.Remove(c);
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
				Entity entity = new Entity(this, valuesDictionary);
				IdToEntityMap idToEntityMap = new IdToEntityMap(new Dictionary<int, Entity>());
				entity.publicLoadEntity(valuesDictionary, idToEntityMap);
				return entity;
			}
			catch (Exception innerException)
			{
				if (CommonLib.WorkType == WorkType.Server) CommonLib.Net.Stop();
				throw new Exception($"Error creating entity from template \"{valuesDictionary.DatabaseObject.Name}\".", innerException);
			}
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
				CreationTime = subsystemGameInfo.TotalElapsedGameTime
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
				CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.AddEntity, w => w.Put(CommonLib.SerializeEntity(e))), to);
			}
			else
            {
				AsyncDispatcher.Dispatch(() =>
				{
					if (!e.IsAddedToProject) return true;
					if (to.KnowsPlayer(pl.Guid))
                    {
						CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.AddEntity, w => w.Put(CommonLib.SerializeEntity(e))), to);
						return true;
					}
					Log.Information($"waiting on {to.GUID} to know player {pl.Guid}");
					return false;
				});
            }
        }

        public static void SendPlayerInput(ComponentPlayer cp)
        {
			CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.PlayerInput, w => WritePlayerInput(w, cp)));
        }

		public static void WritePlayerInput(NetDataWriter w, ComponentPlayer cp)
        {
			int flags = 0;
			flags |= cp.ComponentLocomotion.IsCreativeFlyEnabled ? 1 : 0;
			flags |= cp.ComponentMiner.PokingPhase > 0 ? (1 << 1) : 0;
			flags |= cp.ComponentBody.IsSneaking ? (1 << 2) : 0;
			flags |= cp.ComponentBody.ParentBody != null ? (1 << 3) : 0;
			flags |= (cp.ComponentMiner.Inventory.ActiveSlotIndex & 15) << 4;
			w.Put((byte)flags);
			w.PutVector2(cp.ComponentLocomotion.LookAngles);
			WriteBody(w, cp.ComponentBody.ParentBody ?? cp.ComponentBody);
		}

		public static void ReadPlayerInput(NetDataReader r, ComponentPlayer cp, float dt)
		{
			var flags = r.GetByte();
			cp.ComponentLocomotion.IsCreativeFlyEnabled = (flags & 1) != 0;
			if ((flags & (1 << 1)) != 0)
			{
				cp.ComponentMiner.Poke(false);
			}
			cp.ComponentBody.IsSneaking = (flags & (1 << 2)) != 0;
			cp.ComponentMiner.Inventory.ActiveSlotIndex = (flags >> 4) & 15;
			cp.ComponentLocomotion.netLookAngles.SetValue(r.GetVector2());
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
			ReadCreature(r, cp, dt);
		}

		public static void WriteBody(NetDataWriter w, ComponentBody b)
        {
			w.PutVector3(b.Position);
			w.PutQuaternion(b.Rotation);
		}

		public static void WriteCreature(NetDataWriter w, ComponentCreature c)
		{
			int flag = 0;
			flag |= c.ComponentCreatureModel.LastAttackOrder ? 1 : 0;
			flag |= c.ComponentCreatureModel.LastFeedOrder ? (1 << 1) : 0;
			w.Put((byte)flag);
			w.PutVector2(c.ComponentLocomotion.LookAngles);
			WriteBody(w, c.ComponentBody);
		}

		public static void ReadBody(NetDataReader r, ComponentBody body, float dt)
		{
			if (body.ParentBody != null) return;
			
			var prev_pos = body.Position;
			var curr_pos = r.GetVector3();
			body.netPosition.SetValue(curr_pos);
            body.Velocity = (curr_pos - prev_pos) / dt;
            body.netRotation.SetValue(r.GetQuaternion());
        }

		public static void ReadCreature(NetDataReader r, ComponentCreature c, float dt)
        {
			int flag = r.GetByte();
			c.ComponentCreatureModel.AttackOrder = (flag & 1) != 0;
			c.ComponentCreatureModel.FeedOrder = (flag & (1 << 1)) != 0;
			c.ComponentLocomotion.netLookAngles.SetValue(r.GetVector2());
			ReadBody(r, c.ComponentBody, dt);
		}

		private float GetBodyFrequency(ComponentBody cb, string guid)
        {
			var cp = subsystemPlayers.ComponentPlayers.FirstOrDefault(p => p.Guid == guid);
			if (cp != null)
            {
				return SubsystemBodies.GetNetUpdateFrequency(Vector3.DistanceSquared(cp.ComponentBody.Position, cb.Position));
            }
			return SubsystemBodies.GetNetUpdateFrequency(float.PositiveInfinity);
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
							CommonLib.Net.SendPackageToAll(
								CommonLib.Net.MakePackage(PackageFlag.AddPlayer, w =>
								{
									w.Put(pd2.PlayerIndex);
									w.Put(CommonLib.SerializePlayerData(pd2));
								}), true);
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

						var chunk = subsystemTerrain.Terrain.GetChunkAtCoords(pos.X, pos.Y);
                        if (chunk == null)
                        {
                            chunk = subsystemTerrain.Terrain.AllocateChunk(pos.X, pos.Y);
						}
						if (chunk.State >= TerrainChunkState.InvalidLight)
                        {
							CommonLib.Net.SendPackage(PackageFlag.ChunkReply, w =>
							{
								w.PutPoint2(pos);
								w.PutTerrainChunk(chunk);
							}, p.FromClient);
						}
						else
                        {
							System.Threading.ThreadPool.QueueUserWorkItem((state) =>
							{
								while (chunk.ThreadState < TerrainChunkState.InvalidLight)
								{
									subsystemTerrain.TerrainUpdater.UpdateChunkSingleStepLogic(chunk, subsystemSky.SkyLightValue);
								}
								AsyncDispatcher.Dispatch(() =>
								{
									//sentChunks[p.FromClient].Add(chunk1.Coords);
									CommonLib.Net.SendPackage(PackageFlag.ChunkReply, w =>
									{
										w.PutPoint2(chunk.Coords);
										w.PutTerrainChunk(chunk);
									}, p.FromClient);
								});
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
                        DragMode dragMode = (DragMode)(flag & 127);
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
				case PackageFlag.SleepRequest:
                    {
						PlayerAction(p.Guid, pl => pl.ComponentSleep.Sleep(true));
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
						var guid = p.Reader.GetString();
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
							pl.ComponentHealth.NetInjure(amount, null, "Crushed");
							foreach (var peer in CommonLib.Net.Peers)
                            {
								if (peer.ID == p.FromClientID || peer.state != Client.State.Playing) continue;

								CommonLib.Net.SendPackage(PackageFlag.Injure, w =>
								{
									w.Put(p.FromClientID);
									w.Put((byte)255);
									w.Put(amount);
									w.Put("Crushed");
								});
							}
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
						foreach (var peer in CommonLib.Net.Peers)
                        {
							if (peer.ID == p.FromClientID) return;
							CommonLib.Net.SendPackage(p, peer);
                        }
						break;
					}
				case PackageFlag.MountRequest:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentRider>();
						var mount = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentMount>();
						if (rider != null && mount != null)
						{
							rider.StartMounting(mount);
						}
						break;
					}
				case PackageFlag.DismountRequest:
					{
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentRider>();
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
						CommonLib.Net.SendPackage(PackageFlag.ClientKnowPlayer, w => w.Put(pd.PlayerGUID));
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
						var e = CommonLib.DeserializeEntity(p.Reader.GetString());
                        var frame = e.FindComponent<ComponentFrame>();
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
						if (chunk == null)
                        {
							chunk = subsystemTerrain.Terrain.AllocateChunk(pos.X, pos.Y);
                        }
						if (!chunk.IsLoaded)
						{
							p.Reader.GetTerrainChunk(chunk);
							chunk.IsLoaded = true;
							chunk.ModificationCounter = 1;
							if (chunk.State > TerrainChunkState.InvalidContents1)
                            {
								chunk.State = TerrainChunkState.InvalidContents1;
								chunk.WasDowngraded = true;
                            }
						}
						else
                        {
							Log.Information("skipping chunk at: " + chunk.Coords);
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
						var id = r.GetInt();
						var body = subsystemBodies.FindBodyByCreatureID(id);
						if (body != null)
                        {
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
						var mp = subsystemPlayers.ComponentPlayers.FirstOrDefault(pl => pl.PlayerData.IsMainPlayer);
						if (mp != null) mp.ComponentFlu.SneezeNet();
						break;
					}
				case PackageFlag.Cough:
					{
						var mp = subsystemPlayers.ComponentPlayers.FirstOrDefault(pl => pl.PlayerData.IsMainPlayer);
						if (mp != null) mp.ComponentFlu.CoughNet();
						break;
					}
				case PackageFlag.Puke:
                    {
						var mp = subsystemPlayers.ComponentPlayers.FirstOrDefault(pl => pl.PlayerData.IsMainPlayer);
						if (mp != null) mp.ComponentSickness.PukeNet();
						break;
					}
				case PackageFlag.StartSickness:
                    {
						var mp = subsystemPlayers.ComponentPlayers.FirstOrDefault(pl => pl.PlayerData.IsMainPlayer);
						if (mp != null) mp.ComponentSickness.StartSicknessNet();
						break;
					}
				case PackageFlag.StartFlu:
					{
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentFlu.StartFluNet());
						break;
					}
				case PackageFlag.Sleep:
                    {
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSleep.NetSleep(false));
						break;
                    }
				case PackageFlag.SleepAllowWakeUp:
                    {
						PlayerAction(p.Reader.GetByte(), pl => pl.ComponentSleep.NetSleep(true));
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
							if (!pl.PlayerData.IsMainPlayer)
								pl.ComponentVitalStats.EatNet(p.Reader.GetInt());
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
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentRider>();
						var mount = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentMount>();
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
						var rider = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentRider>();
						if (rider != null)
						{
							rider.StartNetDismounting();
						}
						break;
					}
				case PackageFlag.SetOnFire:
                    {
						var onFire = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentOnFire>();
						var creature = subsystemBodies.FindBodyByCreatureID(p.Reader.GetInt())?.Entity.FindComponent<ComponentCreature>();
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

		public void PlayerAction(string guid, Action<ComponentPlayer> action)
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

		//		public static void DealServerPackage(Package p)
		//		{

		//			switch (p.Flag)
		//			{
		//				case CommonLib.PackageFlag.Hello:
		//					{
		//						GameLoadingScreen.spawnDialog.LargeMessage = "加载Project";
		//						string msg = CommonLib.DeSerializeString(p.Data);
		//						if (msg != "")
		//						{
		//							DialogsManager.ShowDialog(null, new MessageDialog("连接失败", msg, "确定", null, (a) => { CommonLib.Net.Stop(); DialogsManager.HideAllDialogs(); ScreensManager.SwitchScreen("NetPlay"); }));
		//						}
		//						else
		//						{
		//							GameLoadingScreen.spawnDialog.LargeMessage = "获取服务器材质";
		//							GameLoadingScreen.spawnDialog.Progress = 0.6f;
		//							ProjectXmlData = CommonLib.Decompress(p.Data);
		//							Package package = CommonLib.Net.MakePackage(CommonLib.PackageFlag.GetBlockTexture);
		//							CommonLib.Net.SendPackage(package);
		//						}

		//						break;
		//					}
		//				case CommonLib.PackageFlag.GetBlockTexture: {
		//						CommonLib.DeSerializeTexture2D(p.Data);
		//						GameManager.LoadNetProject(ProjectXmlData, ScreensManager.FindScreen<GameScreen>("Game").Children.Find<ContainerWidget>("GamesWidget"));
		//						ScreensManager.SwitchScreen("Game");
		//						break;
		//					}
		//				case CommonLib.PackageFlag.TerrainChunk:
		//					{
		//						CommonLib.DeSerializeTerrainChunk(CommonLib.Decompress( p.Data));
		//						break;
		//					}
		//				case CommonLib.PackageFlag.GetPlayer:
		//					{
		//						spawnDialog.LargeMessage = "加载Subsystem";
		//						spawnDialog.Progress = 0.9f;
		//						CommonLib.DeSerializePlayerData(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerInteract:
		//					{
		//						CommonLib.DeSerializePlayerInteract(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerInput:
		//					{
		//						//处理接收到的输入操作
		//						CommonLib.DeSerializePlayerInput(p.Data, subsystemTimeOfDay);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerDig:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerRestart:
		//					{
		//						PlayerData playerData = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (playerData != null) playerData.readyToRestart = true;
		//						break;
		//					}

		//				case CommonLib.PackageFlag.Place:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializePlace(p.Data,p.Guid);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerAim:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializePlayerAim(p.Data, componentPlayer);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.InventoryAdd:
		//					{
		//						CommonLib.DeSerializeInventoryAdd(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.AcquireItems: {
		//						CommonLib.DeSerializeAcquireItems(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.ProcessSlotItems:
		//					{
		//						CommonLib.DeSerializeProcessSlotItems(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.InventoryRemove:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						CommonLib.DeSerializeInventoryRemove(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Pickable:
		//					{
		//						CommonLib.DeSerializePickableAdd(p.Data, subsystemPickables);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PickableRemove:
		//					{
		//						CommonLib.DeSerializePickableRemove(p.Data, subsystemPickables);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerMsg:
		//					{
		//						GameWidget gameWidget = subsystemPlayers.PlayersData.Where(pa => pa.IsMainPlayer == true).FirstOrDefault().GameWidget;
		//						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerMsgList:
		//					{
		//						GameWidget gameWidget = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.IsMainPlayer == true).GameWidget;
		//						CommonLib.DeSerializePlayerMsgList(p.Data, gameWidget);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.ComponentBody:
		//					{
		//						CommonLib.DeserializeComponentBody(p.Data, subsystemCreatureSpawn);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerHit:
		//					{
		//						ComponentPlayer player = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.PlayerGUID == p.Guid).ComponentPlayer;
		//						CommonLib.DeSerializePlayerHit(p.Data, player);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerUse:
		//					{
		//						ComponentPlayer player = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.PlayerGUID == p.Guid).ComponentPlayer;
		//						CommonLib.DeSerializePlayerUse(p.Data, player);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SpawnEntity:
		//					{
		//						CommonLib.DeSerializeSpawnEntity(p.Data, subsystemSpawn);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.DeSpawnEntity:
		//					{
		//						CommonLib.DeSerializeDeSpawnEntity(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SubsystemGrass:
		//					{
		//						subsystemGrassBlockBehavior.NetUpdate();
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SubsystemPlantOnPoll:
		//					{
		//						CommonLib.DeSerializeSubssytemPlantOnPoll(p.Data, subsystemPlantBlockBehavior);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SubsystemPlantUpdate:
		//					{
		//						subsystemPlantBlockBehavior.NetUpdate();
		//						break;
		//					}
		//				case CommonLib.PackageFlag.MakeLightningStrike:
		//					{
		//						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerQuit:
		//					{
		//						PlayerData pd = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.PlayerGUID == p.Guid);
		//						if (pd != null)
		//						{
		//							subsystemPlayers.RemovePlayerData(pd);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Injure:
		//					{
		//						CommonLib.DeSerializeInjure(p.Data, subsystemCreatureSpawn);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.EditableItem:
		//					{

		//						CommonLib.DeSerializeEditableItem(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.StartFlu:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						CommonLib.DeSerializeStartFlu(p.Data, componentPlayer);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.FluEffect:
		//					{

		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						CommonLib.DeSerializeFluEffect(p.Data, componentPlayer);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Sneeze:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						CommonLib.DeSerializeSneeze(p.Data, componentPlayer);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Dispenser:
		//					{
		//						CommonLib.DeSerializeDispenser(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SetPlayerData:
		//					{
		//						CommonLib.DeSerializeSetPlayerData(p.Data, p.Guid);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Sleep:
		//					{
		//						byte d = p.Data[0];
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.Guid == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							if (d == 0) componentPlayer.ComponentSleep.NetSleep(false);
		//							else if (d == 1) componentPlayer.ComponentSleep.NetSleep(true);
		//							else if (d == 10) componentPlayer.ComponentSleep.NetWakeUp();
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.AttackBody:
		//					{
		//                        CommonLib.DeSerializeAttackBody(p.Data);
		//                        break;
		//					}
		//				case CommonLib.PackageFlag.SetOnFire:
		//					{
		//						CommonLib.DeSerializeSetOnFire(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Explode:
		//					{
		//						CommonLib.DeSerializeExplode(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SignData:
		//					{
		//						CommonLib.DeSerializeSignData(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SetOwnChunk:
		//					{
		//						CommonLib.DeSerializeOwnChunk(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.FurnitureDesign:
		//					{
		//						CommonLib.DeSerializeFurnitureDesign(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.ComponentMount:
		//					{
		//						CommonLib.DeSerializeComponentMount(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.BlockEntity:
		//					{
		//						CommonLib.DeSerializeBlockEntity(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.DispenserModeChange:
		//					{
		//						CommonLib.DeSerializeDispenserModeChange(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.RequestEntityResponse:
		//                    {
		//						CommonLib.DeserializeEntityResponse(p.Data);
		//						break;
		//                    }
		//				default:
		//					Log.Information("skipped package: " + p.Flag);
		//					break;
		//			}
		//		}

		//#if CHUNK_TIMER
		//		static Stopwatch chunkStopwatch = new Stopwatch();
		//#endif

		//		public static void DealClientPackage(Package p, Client con)
		//		{
		//			switch (p.Flag)
		//			{
		//				case CommonLib.PackageFlag.ServerInfo:
		//					{
		//						Package package = CommonLib.Net.MakePackage(CommonLib.PackageFlag.ServerInfo,
		//							CommonLib.SerializeServerInfo());
		//						CommonLib.Net.SendPackage(package, con);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerRestart:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						PlayerData playerData = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (playerData != null) playerData.readyToRestart = true;
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Hello:
		//					{
		//						CommonLib.DeSerializeHello(p,con);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.GetBlockTexture: {
		//						Package package = CommonLib.Net.MakePackage(CommonLib.PackageFlag.GetBlockTexture, CommonLib.SerializeTexture2D());
		//						CommonLib.Net.SendPackage(package,con);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.TerrainChunk:
		//					{
		//#if CHUNK_TIMER
		//						chunkStopwatch.Restart();
		//#endif
		//						CommonLib.DeSerializeTerrainChunk(CommonLib.Decompress(p.Data),con);
		//#if CHUNK_TIMER
		//						chunkStopwatch.Stop();
		//						Log.Debug($"Deserialize chunk time: {chunkStopwatch.ElapsedMilliseconds} ms");
		//#endif
		//						break;
		//					}
		//				case CommonLib.PackageFlag.GetPlayer:
		//					{
		//						PlayerData playerData = subsystemPlayers.FindPlayerData(pd => pd.PlayerGUID == p.Guid);
		//						if (playerData == null)
		//						{
		//							playerData = new PlayerData(project);
		//							playerData.SpawnsCount = 1;
		//							playerData.PlayerClass = PlayerClass.Male;
		//							playerData.PlayerGUID = p.Guid;
		//						}
		//						else
		//						{
		//							playerData.NeedResetPosition = false;
		//						}
		//						//重置playerindex
		//						playerData.PlayerIndex = subsystemPlayers.PlayersData.Count;
		//						playerData.ResetState();
		//						subsystemPlayers.AddPlayerData(playerData);

		//						Package package1 = new Package(CommonLib.PackageFlag.GetPlayer, CommonLib.SerializePlayerData(), con);
		//						PlayerData playerData2 = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.IsMainPlayer);
		//						CommonLib.Net.SendPackageToAll(package1, true);
		//						playerData2.ComponentPlayer?.GameWidget.messageWidget.AddMsg(playerData.Name + " 加入游戏");
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerInput:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						//处理接收到的输入操作
		//						con.isReady = true;
		//						CommonLib.DeSerializePlayerInput(p.Data, subsystemTimeOfDay);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerInteract:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializePlayerInteract(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SetOwnChunk:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeOwnChunk(p.Data);
		//						break;
		//					}

		//				case CommonLib.PackageFlag.PlayerDig:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
		//						}
		//						break;
		//					}

		//				case CommonLib.PackageFlag.Place:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializePlace(p.Data,p.Guid);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.InventoryAdd:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeInventoryAdd(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.ProcessSlotItems:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeProcessSlotItems(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.InventoryRemove:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeInventoryRemove(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Pickable:
		//					{
		//						CommonLib.Net.SendPackageToAll(p);
		//						CommonLib.DeSerializePickableAdd(p.Data, subsystemPickables);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerAim:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							CommonLib.DeSerializePlayerAim(p.Data, componentPlayer);
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerMsg:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						GameWidget gameWidget = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.IsMainPlayer).GameWidget;
		//						CommonLib.DeSerializePlayerMsg(p.Data, gameWidget);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerMsgList:
		//					{
		//						ComponentPlayer componentPlayer = subsystemPlayers.PlayersData.FirstOrDefault(pa => pa.IsMainPlayer).ComponentPlayer;
		//						Package package;
		//						if (componentPlayer != null)
		//                        {
		//							package = CommonLib.Net.MakePackage(CommonLib.PackageFlag.PlayerMsgList,
		//								CommonLib.SerializePlayerMsgList(componentPlayer.GameWidget.messageWidget.GetMsgList()));
		//						}
		//						else
		//                        {
		//							package = CommonLib.Net.MakePackage(CommonLib.PackageFlag.PlayerMsgList,
		//								CommonLib.SerializePlayerMsgList(new List<string>()));
		//                        }
		//						CommonLib.Net.SendPackage(package, con);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerHit:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
		//						CommonLib.DeSerializePlayerHit(p.Data, player);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.PlayerUse:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						ComponentPlayer player = subsystemPlayers.PlayersData.Where(pa => pa.PlayerGUID == p.Guid).FirstOrDefault().ComponentPlayer;
		//						CommonLib.DeSerializePlayerUse(p.Data, player);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.MakeLightningStrike:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeMakeLightningStrike(p.Data, subsystemSky);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.EditableItem:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeEditableItem(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Dispenser:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeDispenser(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SetPlayerData:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeSetPlayerData(p.Data, p.Guid);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.Sleep:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						byte d = p.Data[0];
		//						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.Guid == p.Guid).FirstOrDefault();
		//						if (componentPlayer != null)
		//						{
		//							if (d == 0) componentPlayer.ComponentSleep.NetSleep(false);
		//							else if (d == 1) componentPlayer.ComponentSleep.NetSleep(true);
		//							else if (d == 10) componentPlayer.ComponentSleep.NetWakeUp();
		//						}
		//						break;
		//					}
		//				case CommonLib.PackageFlag.AttackBody:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeAttackBody(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SetOnFire:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeSetOnFire(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.SignData:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeSignData(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.FurnitureDesign:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeFurnitureDesign(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.ComponentMount:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeComponentMount(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.DispenserModeChange:
		//					{
		//						CommonLib.Net.SendPackageToAll(p, false);
		//						CommonLib.DeSerializeDispenserModeChange(p.Data);
		//						break;
		//					}
		//				case CommonLib.PackageFlag.RequestPickableRemove:
		//                    {
		//						CommonLib.DeserializeRequestPickableRemove(p.Data, subsystemPickables, p.FromClient);
		//						break;
		//                    }
		//				case CommonLib.PackageFlag.DragDrop:
		//                    {
		//						CommonLib.DeserializeDragDrop(p.Data);
		//						break;
		//                    }
		//				case CommonLib.PackageFlag.RequestPlayerEntity:
		//                    {
		//						var guid = CommonLib.DeSerializeString(p.Data);
		//						var player = subsystemPlayers.PlayersData.Where(d => d.PlayerGUID == guid).FirstOrDefault();
		//						if (player != null)
		//						{
		//							if (player.IsReadyForPlaying && player.IsDead)
		//                            {
		//								player.readyToRestart = true;
		//                            }
		//							AsyncDispatcher.Dispatch(DelaySend(player, p.FromClient));
		//						}
		//                        else
		//                        {
		//							CommonLib.Net.RemoveClient(p.FromClient);
		//                        }
		//						break;
		//                    }
		//				default:
		//					break;
		//			}
		//		}
		//private static IEnumerator<bool> DelaySend(PlayerData player, Client c)
		//      {
		//	double startTime = Time.FrameStartTime;
		//	while (!player.IsReadyForPlaying || player.IsDead || player.ComponentPlayer == null)
		//	{
		//		if (Time.FrameStartTime - startTime > CommonLib.DISCONNECT_TIMEOUT)
		//              {
		//			CommonLib.Net.RemoveClient(c);
		//			yield return true;
		//		}
		//		yield return false;
		//	}
		//	Package package = CommonLib.Net.MakePackage(PackageFlag.AddEntity, CommonLib.SerializeEntityResponse(player.ComponentPlayer.Entity));
		//	CommonLib.Net.SendPackage(package, c);
		//}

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
			Dictionary<Subsystem, bool> loadedSubsystems = new Dictionary<Subsystem, bool>();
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
				CommonLib.Net.SendPackage(CommonLib.Net.MakePackage(PackageFlag.ClientState, w => w.Put((byte)Client.State.Playing)));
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
			List<Entity> list = new List<Entity>(entityDataList.EntitiesData.Count);
			List<EntityData> tmpList = new List<EntityData>();
			Dictionary<int, Entity> dictionary = new Dictionary<int, Entity>();
			IdToEntityMap idToEntityMap = new IdToEntityMap(dictionary);
			foreach (EntityData entitiesDatum in entityDataList.EntitiesData)
			{
				if (entitiesDatum.ValuesDictionary.Keys.Contains("Player"))
				{
                    if (CommonLib.WorkType == WorkType.Server)
                    {
                        ValuesDictionary valuePairs = entitiesDatum.ValuesDictionary.GetValue<ValuesDictionary>("Player");
                        //去掉没有Guid的玩家
                        if (playersData.All(pd => pd.PlayerGUID != valuePairs.GetValue<string>("PlayerGuid")))
                        {
                            continue;
                        }
                    }
                    else if (CommonLib.WorkType == WorkType.Client)
                    {
						//去掉所有玩家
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
