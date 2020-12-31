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
					Package package = new Package();
					package.packageData.flag = CommonLib.PackageFlag.SubsystemTerrain;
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
					if (p.packageData.flag == CommonLib.PackageFlag.SubsystemTerrain)
					{
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						subsystemTerrain.Terrain = new Terrain();
						subsystemTerrain.TerrainSerializer = new TerrainSerializerNet(subsystemTerrain.Terrain, p.packageData.data);
						Package package = new Package();
						package.packageData.flag = CommonLib.PackageFlag.GetPlayer;
						CommonLib.NetWorkClient.SendPackage(package);
					} else if (p.packageData.flag==CommonLib.PackageFlag.GetPlayer){
						PlayerData playerData = new PlayerData(this);
						playerData.SpawnsCount = 1;
						playerData.PlayerClass = PlayerClass.Male;
						playerData.Name = "玩家";
						playerData.PlayerGUID = p.packageData.GUID;
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						playerData.PlayerIndex = subsystemPlayers.PlayersData.Count;
						playerData.SpawnPosition = p.packageData.vector3;
						subsystemPlayers.AddPlayerData(playerData);
						PlayNet();
					}else if (p.packageData.flag == CommonLib.PackageFlag.PlayerInput)
					{
						//处理接收到的输入操作
						SubsystemPlayers subsystemPlayers = FindSubsystem<SubsystemPlayers>();
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.packageData.GUID).FirstOrDefault();
						if (componentPlayer != null)
						{
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.packageData.data);
							componentPlayer.ComponentInput.HandleNetInput(playerInput);
						}
					}
				}
			}
			else if (CommonLib.NetWorkServer.isServer)
			{//服务端处理客户端发过来的包
				while (CommonLib.NetWorkServer.NextPackage(out Package p, out Client con))
				{
					Package package1 = new Package();
					con.GUID = p.packageData.GUID;
					if (p.packageData.flag == CommonLib.PackageFlag.Hello)
					{ //发送ProjectXML
						package1.packageData.flag = CommonLib.PackageFlag.Hello;
						package1.packageData.msg = CommonLib.GetNowProject(this);
						NetWorkServer.ClientRemoved = (Guid) => {
							ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa => pa.PlayerData.PlayerGUID == p.packageData.GUID).FirstOrDefault();
							if (componentPlayer != null) {
								subsystemPlayers.RemovePlayerData(componentPlayer.PlayerData);
								Log.Information(componentPlayer.DisplayName + "退出游戏");
							}
						};
						CommonLib.NetWorkServer.SendPackage(package1, con);
					}
					else if (p.packageData.flag == CommonLib.PackageFlag.SubsystemTerrain)
					{//发送terrainStream
						SubsystemTerrain subsystemTerrain = FindSubsystem<SubsystemTerrain>();
						package1.packageData.flag = CommonLib.PackageFlag.SubsystemTerrain;
						package1.packageData.data = subsystemTerrain.TerrainSerializer.m_buffer;
						CommonLib.NetWorkServer.SendPackage(package1, con);
					}
					else if (p.packageData.flag == CommonLib.PackageFlag.GetPlayer)
					{//生成玩家数据并发送到客户端
						PlayerData playerData = new PlayerData(this);
						playerData.SpawnsCount = 1;
						playerData.PlayerClass = PlayerClass.Male;
						playerData.Name = "玩家";
						playerData.PlayerGUID = p.packageData.GUID;						
						playerData.PlayerIndex = subsystemPlayers.PlayersData.Count;
						playerData.SpawnPosition = subsystemPlayers.PlayersData[0].SpawnPosition + new Vector3(3, 0, 3);
						subsystemPlayers.AddPlayerData(playerData);
						package1.packageData.flag = CommonLib.PackageFlag.GetPlayer;
						package1.packageData.vector3 = playerData.SpawnPosition;
						Log.Information(playerData.Name + "加入游戏");
						CommonLib.NetWorkServer.SendPackage(package1, con);
					}
					else if (p.packageData.flag == CommonLib.PackageFlag.PlayerInput) {
						//处理接收到的输入操作
						con.isReady = true;
						ComponentPlayer componentPlayer = subsystemPlayers.ComponentPlayers.Where(pa=>pa.PlayerData.PlayerGUID==p.packageData.GUID).FirstOrDefault();
						if (componentPlayer != null) {
							PlayerInput playerInput = CommonLib.DeSerializePlayerInput(p.packageData.data);
							componentPlayer.ComponentInput.HandleNetInput(playerInput);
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
