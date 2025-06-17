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
namespace Game;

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
    public static void LoadProject(WorldInfo worldInfo, ContainerWidget gamesWidget, bool useNetProj = true)
    {
        DisposeProject();
        WorldsManager.RepairWorldIfNeeded(worldInfo.DirectoryName);
        VersionsManager.UpgradeWorld(worldInfo.DirectoryName);
        string xmlFile = Storage.CombinePaths(worldInfo.DirectoryName, "Project.xml");
        string mpkFile = Storage.CombinePaths(worldInfo.DirectoryName, "Project.mpk");
        string jsonFile = Storage.CombinePaths(worldInfo.DirectoryName, "Project.json");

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
            Storage.DeleteFile(mpkFile);
        }
        else if (Storage.FileExists(jsonFile))
        {
            using (Stream stream = Storage.OpenFile(jsonFile, OpenFileMode.Read))
            {
                StreamReader reader = new StreamReader(stream);
                string jsonText = reader.ReadToEnd();
                reader.Dispose();
                var rootNode = new ValuesDictionary();
                rootNode.ApplyOverridesUseJson(jsonText, out byte[] data);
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
#if SERVER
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

    public static void SaveProject(bool waitForCompletion, bool showErrorDialog)
    {
        if (m_project != null && CommonLib.WorkType != WorkType.Client)
        {
            double realTime = Time.RealTime;
            ProjectData projectData = m_project.Save();
            m_saveCompleted.WaitOne();
            m_saveCompleted.Reset();
            SubsystemGameInfo subsystemGameInfo = m_project.FindSubsystem<SubsystemGameInfo>(throwOnError: true);
            Exception e = default;
            Task.Run(delegate
            {
                try
                {
                    if(subsystemGameInfo.DirectoryName == "NetWorld")
                    {
                        Log.Error("保存失败，存档路径有误，Path：" + subsystemGameInfo.DirectoryName);
                        return;
                    }
                    if (!string.IsNullOrEmpty(subsystemGameInfo.DirectoryName))
                    {
                        ValuesDictionary rootNode = new ValuesDictionary();
                        rootNode.SetValue("Version", VersionsManager.SerializationVersion);
                        projectData.Save(rootNode);
                        Storage.CreateDirectory(subsystemGameInfo.DirectoryName);
                        string path1 = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.json");
                        string path2 = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.temp"); //上次保存
                        string path3 = Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.bak"); //备份文件
                        if (Storage.FileExists(path1)) Storage.CopyFile(path1, path2);
                        //using (Stream stream = Storage.OpenFile(Storage.CombinePaths(subsystemGameInfo.DirectoryName, "Project.mpk"), OpenFileMode.Create))
                        //{
                        //   var data = rootNode.ToMessagePack();
                        //   stream.Write(data, 0, data.Length);
                        //}
                        using (Stream stream = Storage.OpenFile(path1, OpenFileMode.Create))
                        {
                            StreamWriter streamWriter = new StreamWriter(stream);
                            streamWriter.Write(rootNode.ToJsonText());
                            streamWriter.Dispose();
                        }
                        if (Storage.FileExists(path1)) Storage.CopyFile(path1, path3);
                    }
#if SERVER
                    Game.Server.ServerManager.Save();
#endif
                }
                catch (Exception ex)
                {
                    e = ex;
                    if (showErrorDialog)
                    {
                        Dispatcher.Dispatch(delegate
                        {
                            Log.Error(e);
                            if(m_project != null && CommonLib.WorkType != WorkType.Client)
                            {
                                DialogsManager.ShowDialog(null, new MessageDialog("保存存档失败", "请及时做存档还原操作，存档备份文件为\nProject.bak和Project.temp\n" + e.Message, "OK", null, null));
                            }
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

            // 确保FRP进程被清理（如果有的话）
            try
            {
                NetWork.RoomManager.CleanupFrpManager();
            }
            catch (Exception ex)
            {
                Log.Warning($"清理FRP管理器时出错: {ex.Message}");
            }
            m_project.Dispose();
            m_project = null;
            m_subsystemUpdate = null;
            m_worldInfo = null;
            GC.Collect();
        }
    }
}
