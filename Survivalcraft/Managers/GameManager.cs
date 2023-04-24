using Engine;
using GameEntitySystem;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using TemplatesDatabase;
using XmlUtilities;
using Game.NetWork;
namespace Game
{
	public static class GameManager
	{
		public static WorldInfo m_worldInfo;
		public static double m_lastAutoBackupTime;
		public static Project m_project;
		public static SubsystemUpdate m_subsystemUpdate;
		public static ManualResetEvent m_saveCompleted = new ManualResetEvent(initialState: true);
		public static Project Project => m_project;
		public static WorldInfo WorldInfo => m_worldInfo;
		public static event Action<Project> ProjectDisposed;

        public static void LoadProject(WorldInfo worldInfo, ContainerWidget gamesWidget, bool useNetProj = true)
        {
            DisposeProject();
            WorldsManager.RepairWorldIfNeeded(worldInfo.DirectoryName);
            VersionsManager.UpgradeWorld(worldInfo.DirectoryName);
            string xmlFile = Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml");
            string mpkFile = Storage.CombinePaths(worldInfo.DirectoryName, "Project.mpk");

            if (Storage.FileExists(xmlFile))
            {
                using (Stream stream = Storage.OpenFile(xmlFile, OpenFileMode.Read))
                {
                    var valuesDictionary = new ValuesDictionary();
                    var valuesDictionary2 = new ValuesDictionary();
                    valuesDictionary.SetValue("GameInfo", valuesDictionary2);
                    valuesDictionary2.SetValue("WorldDirectoryName", worldInfo.DirectoryName);
                    var valuesDictionary3 = new ValuesDictionary();
                    valuesDictionary.SetValue("Views", valuesDictionary3);
                    valuesDictionary3.SetValue("GamesWidget", gamesWidget);
                    XElement projectNode = XmlUtils.LoadXmlFromStream(stream, null, throwOnError: true);
                    Project.OnProjectLoad += delegate (Project project)
                    {
                        ModsManager.HookAction("OnProjectLoaded", loader => { loader.OnProjectLoaded(project); return false; });
                    };
                    Project.EntityAdded += new EventHandler<EntityAddRemoveEventArgs>((s, arg) => {
                        ModsManager.HookAction("OnEntityAdd", loader => {
                            loader.OnEntityAdd(arg.Entity);
                            return false;
                        });
                    });
                    Project.EntityRemoved += new EventHandler<EntityAddRemoveEventArgs>((s, arg) => {
                        ModsManager.HookAction("OnEntityRemove", loader => {
                            loader.OnEntityRemove(arg.Entity);
                            return false;
                        });
                    });
                    var projectData = new ProjectData(DatabaseManager.GameDatabase, projectNode, valuesDictionary, ignoreInvalidEntities: true);
                    if (useNetProj) m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
                    else m_project = new Project(DatabaseManager.GameDatabase, projectData);
                    m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
                }
                Storage.DeleteFile(xmlFile);
            }
            else if (Storage.FileExists(mpkFile))
            {
                using (Stream stream = Storage.OpenFile(mpkFile, OpenFileMode.Read))
                {
                    var data = new byte[stream.Length];
                    stream.Read(data, 0, data.Length);
                    var rootNode = new ValuesDictionary();
                    rootNode.ApplyOverridesUseMessagePack(data);
                    var valuesDictionary = new ValuesDictionary();
                    var valuesDictionary2 = new ValuesDictionary();
                    valuesDictionary.SetValue("GameInfo", valuesDictionary2);
                    valuesDictionary2.SetValue("WorldDirectoryName", worldInfo.DirectoryName);
                    var valuesDictionary3 = new ValuesDictionary();
                    valuesDictionary.SetValue("Views", valuesDictionary3);
                    valuesDictionary3.SetValue("GamesWidget", gamesWidget);
                    var projectData = new ProjectData(DatabaseManager.GameDatabase, data, valuesDictionary, ignoreInvalidEntities: true);
                    if (useNetProj) m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
                    else m_project = new Project(DatabaseManager.GameDatabase, projectData);
                    m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
                }

            }
            if (m_project == null) throw new Exception("未能加载Project");
            m_worldInfo = worldInfo;
            Log.Information("Loaded world, GameMode={0}, StartingPosition={1}, WorldName={2}, VisibilityRange={3}, Resolution={4}", worldInfo.WorldSettings.GameMode, worldInfo.WorldSettings.StartingPositionMode, worldInfo.WorldSettings.Name, SettingsManager.VisibilityRange.ToString(), SettingsManager.ResolutionMode.ToString());
            GC.Collect();
#if NOGUI
            Game.Server.ServerManager.Load();
#endif
        }

        public static void LoadProject(byte[] messagePackData, ContainerWidget gamesWidget, bool useNetProj = true)
        {
            DisposeProject();
            var valuesDictionary = new ValuesDictionary();
            var valuesDictionary2 = new ValuesDictionary();
            valuesDictionary.SetValue("GameInfo", valuesDictionary2);
            valuesDictionary2.SetValue("WorldDirectoryName", "NetWorld");
            var valuesDictionary3 = new ValuesDictionary();
            valuesDictionary.SetValue("Views", valuesDictionary3);
            valuesDictionary3.SetValue("GamesWidget", gamesWidget);
            var projectData = new ProjectData(DatabaseManager.GameDatabase, messagePackData, valuesDictionary, ignoreInvalidEntities: true);
            if (useNetProj) m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
            else m_project = new Project(DatabaseManager.GameDatabase, projectData);
            m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
            m_worldInfo = new WorldInfo();
            Log.Information("加载NetProject");
            GC.Collect();
        }
        /// <summary>
        /// 使用MessagePack保存为mpk文件
        /// </summary>
        /// <param name="waitForCompletion"></param>
        /// <param name="showErrorDialog"></param>
        public static void SaveProject(bool waitForCompletion, bool showErrorDialog)
		{
			if (m_project != null && CommonLib.WorkType != WorkType.Client)
			{
				double realTime = Time.RealTime;
				ProjectData projectData = m_project.Save();
				m_saveCompleted.WaitOne();
				m_saveCompleted.Reset();
				SubsystemGameInfo subsystemGameInfo = m_project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
				string projectFileName = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.mpk");
				Exception e = default;
				Task.Run(delegate
				{
					try
					{
						if (!string.IsNullOrEmpty(subsystemGameInfo.DirectoryName))
						{
							ValuesDictionary rootNode = new ValuesDictionary();
							rootNode.SetValue("Version", VersionsManager.SerializationVersion);
							projectData.Save(rootNode);
							Storage.CreateDirectory(subsystemGameInfo.DirectoryName);
							using (Stream stream = Storage.OpenFile(projectFileName, OpenFileMode.Create))
							{
                                var data = rootNode.ToMessagePack();
                                stream.Write(data, 0, data.Length);
                            }
                        }

#if NOGUI
						Game.Server.ServerManager.Save();
#endif

                        if (realTime - m_lastAutoBackupTime > 1200)
                        {
                            m_lastAutoBackupTime = realTime;
                            WorldsManager.MakeQuickWorldBackup(m_worldInfo.DirectoryName);
                        }
                    }
                    catch (Exception ex)
					{
						e = ex;
						if (showErrorDialog)
						{
							Dispatcher.Dispatch(delegate
							{
								Log.Error(e);
								DialogsManager.ShowDialog(null, new MessageDialog("Error saving game", e.Message, "OK", null, null));
							});
						}
					}
					finally
					{
						m_saveCompleted.Set();
					}
				});
				if (waitForCompletion)
				{
					m_saveCompleted.WaitOne();
				}
				double realTime2 = Time.RealTime;
				Log.Verbose($"Saved project, {MathUtils.Round((realTime2 - realTime) * 1000.0)}ms");
			}
		}

		public static void UpdateProject()
		{
			if (m_project != null)
			{
				m_subsystemUpdate.Update();
			}
		}

		public static void DisposeProject()
		{
			if (m_project != null)
			{
				ProjectDisposed?.Invoke(m_project);
				m_project.Dispose();
				m_project = null;
				m_subsystemUpdate = null;
				m_worldInfo = null;
                ModsManager.HookAction("OnProjectDisposed", loader => { loader.OnProjectDisposed(); return false; });
                GC.Collect();
			}
		}
	}
}
