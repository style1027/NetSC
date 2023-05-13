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
using System.Collections.Generic;
using SimpleJson;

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
        public static string Code = string.Empty;
        public static string Token = string.Empty;
        private static bool ForceCheckCode = false; //强制检测验证码
        public static string VerifyPath => Storage.GetSystemPath("app:Verify.txt");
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
            CheckCode(delegate (string msg)
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    Log.Information(msg + ",已终止程序");
                    CheckCodeFail();
                }
            });
            Game.Server.ServerManager.Load();
#else
            ClientCheck();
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

// 测试用的
#if NOGUI
                            using (Stream stream = Storage.OpenFile(Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.json"), OpenFileMode.Create))
                            {
                                StreamWriter streamWriter = new StreamWriter(stream);
                                streamWriter.Write(rootNode.ToJsonText());
                                streamWriter.Dispose();
                            }

#endif

                        }

#if NOGUI
						Game.Server.ServerManager.Save();
#endif

                        if (realTime - m_lastAutoBackupTime > 1200)
                        {
                            m_lastAutoBackupTime = realTime;
                            try
                            {
                                WorldsManager.MakeQuickWorldBackup(m_worldInfo.DirectoryName);
                            }
                            catch
                            {
                                Log.Information("存档备份失败：" + m_worldInfo.DirectoryName);
                            }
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
#if NOGUI
            CheckCode(delegate (string msg)
            {
                if (!string.IsNullOrEmpty(msg))
                {
                    Log.Information(msg + ",已终止程序");
                    CheckCodeFail();
                }
            });
#else
            ClientCheck();
#endif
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

        public static void CheckCodeFail()
        {
            if (File.Exists(VerifyPath))
            {
                File.Delete(VerifyPath);
            }
            System.Environment.Exit(0);
        }

        public static void CheckCode(Action<string> action)
        {
            if (action == null) return;
            IsForceCheck();
            if (!ProjectNet.IsReleaseVersion && !ForceCheckCode)
            {
                action(string.Empty);
                return;
            }
            var header = new Dictionary<string, string>();
            header.Add("Content-Type", "application/x-www-form-urlencoded");
            var dictionary = new Dictionary<string, string>();
            dictionary.Add("code", Code);
            dictionary.Add("token", Token);
            try
            {
                WebManager.Post("https://m.schub.top/com/api/zh/checkcode", null, header, WebManager.UrlParametersToStream(dictionary), new CancellableProgress(), delegate (byte[] data)
                {
                    var result = (JsonObject)WebManager.JsonFromBytes(data);
                    if(result["code"].ToString() == "200")
                    {
                        action(string.Empty);
                    }
                    else
                    {
                        action(result["msg"].ToString());
                    }
                }, delegate (Exception e)
                {
                    Log.Error(e.Message);
                    action(string.Empty);
                });
            }
            catch (Exception e2)
            {
                Log.Error(e2.Message);
                action("验证程序发生异常");
            }
        }

        private static void IsForceCheck()
        {
            try
            {
                var header = new Dictionary<string, string>();
                header.Add("Content-Type", "application/x-www-form-urlencoded");
                var dictionary = new Dictionary<string, string>();
                dictionary.Add("version", ProjectNet.Server_Version);
                WebManager.Post("https://m.schub.top/com/api/zh/forceCheckCode", null, header, WebManager.UrlParametersToStream(dictionary), new CancellableProgress(), delegate (byte[] data)
                {
                    var result = (JsonObject)WebManager.JsonFromBytes(data);
                    if (result["code"].ToString() == "200")
                    {
                        if (result["msg"].ToString() == "Force")
                        {
                            ForceCheckCode = true;
                        }
                        else if (result["msg"].ToString() == "Bomb")
                        {
                            Log.Warning("当前服务端版本已过期，请等待新版本");
                            System.Environment.Exit(0);
                        }
                    }
                }, delegate (Exception ex)
                {
                });
            }
            catch
            {
            }
        }

        public static void ClientCheck()
        {
            try
            {
                var header = new Dictionary<string, string>();
                header.Add("Content-Type", "application/x-www-form-urlencoded");
                var dictionary = new Dictionary<string, string>();
                dictionary.Add("version", ProjectNet.Server_Version);
                WebManager.Post("https://m.schub.top/com/api/zh/forceCheckCode", null, header, WebManager.UrlParametersToStream(dictionary), new CancellableProgress(), delegate (byte[] data)
                {
                    var result = (JsonObject)WebManager.JsonFromBytes(data);
                    if (result["code"].ToString() == "200")
                    {
                        if (result["msg"].ToString() == "Bomb")
                        {
                            Log.Warning("当前版本已过期，请等待新版本");
                            System.Environment.Exit(0);
                        }
                    }
                }, delegate (Exception ex)
                {
                });
            }
            catch
            {
            }
        }
    }
}
