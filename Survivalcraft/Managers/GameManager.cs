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

		public static void LoadProject(WorldInfo worldInfo, ContainerWidget gamesWidget)
		{
			DisposeProject();
			WorldsManager.RepairWorldIfNeeded(worldInfo.DirectoryName);
			VersionsManager.UpgradeWorld(worldInfo.DirectoryName);
			using (Stream stream = Storage.OpenFile(Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml"), OpenFileMode.Read))
			{
				var valuesDictionary = new ValuesDictionary();
				var valuesDictionary2 = new ValuesDictionary();
				valuesDictionary.SetValue("GameInfo", valuesDictionary2);
				valuesDictionary2.SetValue("WorldDirectoryName", worldInfo.DirectoryName);
				var valuesDictionary3 = new ValuesDictionary();
				valuesDictionary.SetValue("Views", valuesDictionary3);
				valuesDictionary3.SetValue("GamesWidget", gamesWidget);
				XElement projectNode = XmlUtils.LoadXmlFromStream(stream, null, throwOnError: true);
				var projectData = new ProjectData(DatabaseManager.GameDatabase, projectNode, valuesDictionary, ignoreInvalidEntities: true);
				m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
				m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
			}
			m_worldInfo = worldInfo;
			Log.Information("Loaded world, GameMode={0}, StartingPosition={1}, WorldName={2}, VisibilityRange={3}, Resolution={4}", worldInfo.WorldSettings.GameMode, worldInfo.WorldSettings.StartingPositionMode, worldInfo.WorldSettings.Name, SettingsManager.VisibilityRange.ToString(), SettingsManager.ResolutionMode.ToString());
			AnalyticsManager.LogEvent("[GameManager] Loaded world", new AnalyticsParameter("GameMode", worldInfo.WorldSettings.GameMode.ToString()), new AnalyticsParameter("EnvironmentBehaviorMode", worldInfo.WorldSettings.EnvironmentBehaviorMode.ToString()), new AnalyticsParameter("TerrainGenerationMode", worldInfo.WorldSettings.TerrainGenerationMode.ToString()), new AnalyticsParameter("WorldDirectory", worldInfo.DirectoryName), new AnalyticsParameter("WorldName", worldInfo.WorldSettings.Name), new AnalyticsParameter("WorldSeedString", worldInfo.WorldSettings.Seed), new AnalyticsParameter("VisibilityRange", SettingsManager.VisibilityRange.ToString()), new AnalyticsParameter("Resolution", SettingsManager.ResolutionMode.ToString()));
			GC.Collect();

#if NOGUI
            Game.Server.ServerManager.Load();
#endif
        }
        public static void LoadNetProject(byte[] data, ContainerWidget gameWidget)
		{
			DisposeProject();
			var memoryStream = new MemoryStream(data);
			var valuesDictionary = new ValuesDictionary();
			var valuesDictionary2 = new ValuesDictionary();
			var valuesDictionary3 = new ValuesDictionary();
			valuesDictionary.SetValue("GameInfo", valuesDictionary2);
			valuesDictionary.SetValue("Views", valuesDictionary3);
			valuesDictionary2.SetValue("WorldDirectoryName", "");
			valuesDictionary3.SetValue("GamesWidget", gameWidget);
			XElement projectNode = XmlUtils.LoadXmlFromStream(memoryStream, System.Text.Encoding.UTF8, throwOnError: true);
			var projectData = new ProjectData(DatabaseManager.GameDatabase, projectNode, valuesDictionary, ignoreInvalidEntities: true);
			m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
			m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
			if (CommonLib.WorkType == WorkType.Client)
			{
				foreach (var pd in Project.FindSubsystem<SubsystemPlayers>().AllPlayersData)
				{
					CommonLib.Net.SendPackage(PackageFlag.ClientKnowPlayer, w => w.PutGuid(pd.PlayerGUID));
				}
			}
        }

		public static void LoadMsgPackProject(byte[] msgPack, ContainerWidget gameWidget)
		{
            DisposeProject();
            var valuesDictionary = new ValuesDictionary();
            var valuesDictionary2 = new ValuesDictionary();
            var valuesDictionary3 = new ValuesDictionary();
            valuesDictionary.SetValue("GameInfo", valuesDictionary2);
            valuesDictionary.SetValue("Views", valuesDictionary3);
            valuesDictionary2.SetValue("WorldDirectoryName", "");
            valuesDictionary3.SetValue("GamesWidget", gameWidget);

            var projectData = new ProjectData(DatabaseManager.GameDatabase, msgPack, valuesDictionary);

            m_project = new ProjectNet(DatabaseManager.GameDatabase, projectData);
            m_subsystemUpdate = m_project.FindSubsystem<SubsystemUpdate>(throwOnError: true);
            if (CommonLib.WorkType == WorkType.Client)
            {
                foreach (var pd in Project.FindSubsystem<SubsystemPlayers>().AllPlayersData)
                {
                    CommonLib.Net.SendPackage(PackageFlag.ClientKnowPlayer, w => w.PutGuid(pd.PlayerGUID));
                }
            }
        }

        public static void SaveProject(bool waitForCompletion, bool showErrorDialog)
		{
			if (m_project != null && CommonLib.WorkType != WorkType.Client)
			{
				double realTime = Time.RealTime;
				ProjectData projectData = m_project.Save();
				m_saveCompleted.WaitOne();
				m_saveCompleted.Reset();
				SubsystemGameInfo subsystemGameInfo = m_project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
				string projectFileName = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.xml");
				Exception e = default;
				Task.Run(delegate
				{
					try
					{
						if (!string.IsNullOrEmpty(subsystemGameInfo.DirectoryName))
						{
							var xElement = new XElement("Project");
							projectData.Save(xElement);
							XmlUtils.SetAttributeValue(xElement, "Version", VersionsManager.SerializationVersion);
							Storage.CreateDirectory(subsystemGameInfo.DirectoryName);
							using (Stream stream = Storage.OpenFile(projectFileName, OpenFileMode.Create))
							{
								XmlUtils.SaveXmlToStream(xElement, stream, System.Text.Encoding.UTF8, throwOnError: true);
							}
						}

#if NOGUI
						Game.Server.ServerManager.Save();
#endif

						if (realTime - m_lastAutoBackupTime > 1200) {
							m_lastAutoBackupTime = realTime;
							WorldsManager.MakeQuickWorldBackup(GameManager.m_worldInfo.DirectoryName);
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
				GC.Collect();
			}
		}
	}
}
