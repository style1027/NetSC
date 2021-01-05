using Engine;
using Engine.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TemplatesDatabase;
using GameEntitySystem;
using System.IO;
namespace Game.NetWork
{
    public class ProjectNet:Project
    {
		public static bool readyToLoad = false;
		Dictionary<string, Subsystem> dictionary = new Dictionary<string, Subsystem>();
		ProjectData projectData;
		public static SubsystemPlayers subsystemPlayers;
		public ProjectNet(GameDatabase gameDatabase, ProjectData projectData) {
			try
			{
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
				else {
					Package package = new Package(CommonLib.PackageFlag.SubsystemTerrain);
					CommonLib.NetWorkClient.SendPackage(package);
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
		public override void Update() {
			if (CommonLib.NetWorkClient._connected)
			{//客户端处理服务器发过来的包
				while (CommonLib.NetWorkClient.NextPackage(out Package p))
				{
					//处理包
					if (p.MatchFlag(CommonLib.PackageFlag.SubsystemTerrain))
					{
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						subsystemTerrain.Terrain = new Terrain();
						subsystemTerrain.TerrainSerializer = new TerrainSerializerNet(subsystemTerrain.Terrain, p.Data);
						Package package = new Package(CommonLib.PackageFlag.GetPlayer);
						CommonLib.NetWorkClient.SendPackage(package);
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.GetPlayer))
					{
						PlayNet();
						if (p.packageData.vector3 != Vector3.One)
						{
							PlayerData playerData = new PlayerData(this);
							playerData.SpawnsCount = 1;
							playerData.PlayerClass = PlayerClass.Male;
							playerData.PlayerGUID = p.packageData.GUID;
							if (p.Guid == SettingsManager.UserId) playerData.IsMainPlayer = true;
							SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
							playerData.PlayerIndex = 2;
							playerData.SpawnPosition = p.packageData.vector3;
							subsystemPlayers.AddPlayerData(playerData);
						}
						CommonLib.ReadyToPlay = true;
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.PlayerInput))
					{
						//处理接收到的输入操作
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							componentPlayer.ComponentBody.Position = p.packageData.vector3;
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.Data, componentPlayer);
							componentPlayer.ComponentInput.HandleNetInput(playerInput);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.PlayerDig))
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.LoadChunkBlocks))
					{//加载chunk数据

						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemSky subsystemSky = FindSubsystem<SubsystemSky>();
						CommonLib.DeSerializeTerrainChunks(p.Data, subsystemTerrain, subsystemSky);
					} else if (p.MatchFlag(CommonLib.PackageFlag.Place)) {
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						SubsystemAudio subsystemAudio = FindSubsystem<SubsystemAudio>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							CommonLib.DeSerializePlace(p.Data, subsystemTerrain,subsystemAudio);
						}

					}
					else if (p.MatchFlag(CommonLib.PackageFlag.ActiveSlotIndexChange))
					{
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null && !componentPlayer.PlayerData.IsMainPlayer)
						{
							componentPlayer.ComponentMiner.Inventory.ActiveSlotIndex = p.point.X;
						}
					}
				}
			}
			else if (CommonLib.NetWorkServer.isServer)
			{//服务端处理客户端发过来的包
				while (CommonLib.NetWorkServer.NextPackage(out Package p, out Client con))
				{
					con.GUID = p.packageData.GUID;
					if (p.MatchFlag(CommonLib.PackageFlag.Hello))
					{ //发送ProjectXML
						Package package1 = new Package(CommonLib.PackageFlag.Hello);
						package1.Data = System.Text.Encoding.UTF8.GetBytes(CommonLib.GetNowProject(this));
						NetWorkServer.ClientRemoved = (Guid) => {
							ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == Guid).FirstOrDefault();
							if (componentPlayer != null)
							{
								componentPlayer.PlayerData.IsOnline = false;
								componentPlayer.ComponentSpawn.Despawn();
								Log.Information(componentPlayer.DisplayName + "退出游戏");
							}
						};
						CommonLib.NetWorkServer.SendPackage(package1, con);
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.SubsystemTerrain))
					{//发送terrainStream
						Package package1 = new Package(CommonLib.PackageFlag.SubsystemTerrain);
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						MemoryStream memoryStream = new MemoryStream();
						subsystemTerrain.TerrainSerializer.m_stream.Position = 0L;
						subsystemTerrain.TerrainSerializer.m_stream.CopyTo(memoryStream);
						package1.Data = memoryStream.ToArray();
						CommonLib.NetWorkServer.SendPackage(package1, con);
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.GetPlayer))
					{//生成玩家数据并发送到客户端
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
						Log.Information(playerData.Name + playerData.PlayerGUID + "加入游戏");
						CommonLib.NetWorkServer.SendPackage(package1, con, true);
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.PlayerInput))
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						//处理接收到的输入操作
						con.isReady = true;
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							componentPlayer.ComponentBody.Position = p.packageData.vector3;
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.Data, componentPlayer);
							componentPlayer.ComponentInput.HandleNetInput(playerInput);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.PlayerDig))
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializeDig(p.Data, componentPlayer.ComponentMiner);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.LoadChunkBlocks))
					{//更新地形
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						List<Point2> points = CommonLib.DeSerialiszePoint2List(p.Data);
						List<TerrainChunk> terrainChunks = new List<TerrainChunk>();
						foreach (Point2 point in points) {
							TerrainChunk terrainChunk = subsystemTerrain.Terrain.GetChunkAtCoords(point.X,point.Y);
							terrainChunks.Add(terrainChunk);						
						}
						Package package = new Package(CommonLib.PackageFlag.LoadChunkBlocks);
						package.Data = CommonLib.SerializeTerrainChunks(terrainChunks.ToArray());
						CommonLib.NetWorkServer.SendPackage(package,con);
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.Place))
					{
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						SubsystemAudio subsystemAudio = FindSubsystem<SubsystemAudio>();
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							CommonLib.DeSerializePlace(p.Data, subsystemTerrain, subsystemAudio);
						}
					}
					else if (p.MatchFlag(CommonLib.PackageFlag.ActiveSlotIndexChange))
					{
						CommonLib.NetWorkServer.SendPackage(p, false);
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.Guid).FirstOrDefault();
						if (componentPlayer != null)
						{
							componentPlayer.ComponentMiner.Inventory.ActiveSlotIndex = p.point.X;
						}
					}

				}
			}
		}
		public void Load(Dictionary<string, Subsystem> dictionary,ProjectData projectData) {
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
