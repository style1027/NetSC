using Engine;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;

namespace Game.NetWork.ModFileService
{
    public class ModInfoData
    {
        public string modName = string.Empty;
        public string modMd5 = string.Empty;
        public long modSize = 0;
        public string modUrl = string.Empty;
        public int downloadThread = 0;
    }

    public static class Utils
    {
        public static string ModFileDirectory = Engine.Storage.GetSystemPath(ModsManager.ModsPath);
        public static string CacheModDirectory = Engine.Storage.GetSystemPath(ModsManager.ModCachePath);

        public static List<ModInfoData> GetModInfoDatas()
        {
            var modList = ModsManager.ModList;
            var modInfoData = new List<ModInfoData>();
            FastDebugModEntity fastDebugModEntity = (FastDebugModEntity)modList.Find(px => px.modInfo.PackageName == "com.fastdebug");
            foreach (var modFlieInfo in fastDebugModEntity.FModFiles)
            {
                modInfoData.Add(new ModInfoData
                {
                    modName = modFlieInfo.Value.Name,
                    modMd5 = Utils.GetModMd5(modFlieInfo.Value),
                    modSize = modFlieInfo.Value.Length
                });
            }
            return modInfoData;
        }

        public static bool ModInfoListsHaveSameMd5s(List<ModInfoData> list1, List<ModInfoData> list2)
        {
            if (list1.Count != list2.Count)
            {
                return false;
            }
            var sortedList1 = list1.OrderBy(mod => mod.modMd5).ToList();
            var sortedList2 = list2.OrderBy(mod => mod.modMd5).ToList();
            for (int i = 0; i < sortedList1.Count; i++)
            {
                if (sortedList1[i].modMd5 != sortedList2[i].modMd5)
                {
                    return false;
                }
            }
            return true;
        }

        public static string GetModMd5(FileInfo fileInfo)
        {
            using (FileStream fileStream = fileInfo.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] data = new byte[fileStream.Length];
                fileStream.Read(data, 0, data.Length);
                return ModsManager.GetMd5(data);
            }
        }

        public static void RemoveAllModFile()
        {
            if (Directory.Exists(ModFileDirectory))
            {
                Directory.Delete(ModFileDirectory, true);
            }
            Directory.CreateDirectory(ModFileDirectory);
        }

        public static void CacheAllModFile()
        {
            if (!Directory.Exists(CacheModDirectory))
            {
                Directory.CreateDirectory(CacheModDirectory);
            }
            if (!Directory.Exists(ModFileDirectory))
            {
                Directory.CreateDirectory(ModFileDirectory);
            }
            string[] files = Directory.GetFiles(ModFileDirectory);
            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);
                string destinationPath = Path.Combine(CacheModDirectory, fileName);
                File.Copy(file, destinationPath, true);
            }
            RemoveAllModFile();
        }

        public static bool CopyCachedMod(ModInfoData modInfoData)
        {
            foreach (string file in Directory.GetFiles(CacheModDirectory, "*.*", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == modInfoData.modName)
                {
                    if (Utils.GetModMd5(new FileInfo(file)) == modInfoData.modMd5)
                    {
                        string fileName = Path.GetFileName(file);
                        string destinationPath = Path.Combine(ModFileDirectory, fileName);
                        File.Copy(file, destinationPath, true);
                        return true;
                    }
                }
            }
            return false;
        }

        public static void HandleModDataValidationMessage(string message)
        {
            if (message.Contains("资源包") && message.Contains("校验不通过"))
            {
                int serverStartIndex = message.IndexOf("[服务端]") + "[服务端]".Length;
                int serverEndIndex = message.IndexOf("[客户端]");
                if (string.IsNullOrWhiteSpace(message.Substring(serverStartIndex, serverEndIndex - serverStartIndex)))
                {
                    int clientStartIndex = message.IndexOf("[客户端]") + "[客户端]".Length;
                    int clientEndIndex = message.Length;
                    if (!string.IsNullOrWhiteSpace(message.Substring(clientStartIndex, clientEndIndex - clientStartIndex)))
                    {
                        RestartGameDueToInvalidModData();
                    }
                }
            }
            if (message.Contains("The resource package") && message.Contains("verification failed"))
            {
                int serverStartIndex = message.IndexOf("[Server]") + "[Server]".Length;
                int serverEndIndex = message.IndexOf("[Client]");
                if (string.IsNullOrWhiteSpace(message.Substring(serverStartIndex, serverEndIndex - serverStartIndex)))
                {
                    int clientStartIndex = message.IndexOf("[Client]") + "[Client]".Length;
                    int clientEndIndex = message.Length;
                    if (!string.IsNullOrWhiteSpace(message.Substring(clientStartIndex, clientEndIndex - clientStartIndex)))
                    {
                        RestartGameDueToInvalidModData();
                    }
                }
            }
            else if (message.Contains("Mod验证不通过。请去掉多余的mod或添加服务器所需要的mod"))
            {
                if (Directory.GetFiles(ModFileDirectory).Length > 0)
                {
                    RestartGameDueToInvalidModData();
                }
            }
        }

        public static void RestartGameDueToInvalidModData()
        {
            CacheAllModFile();
            var m_gameLoadingScreen = ScreensManager.m_screens["GameLoading"];
            if (m_gameLoadingScreen != null)
            {
                Type type = typeof(GameLoadingScreen);
                BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;

                FieldInfo proEpInfo = type.GetField("m_serverEndPoint", flags);
                FieldInfo proPwdInfo = type.GetField("m_password", flags);

                IPEndPoint serverEp = (IPEndPoint)proEpInfo.GetValue(m_gameLoadingScreen);
                string serverPwd = (string)proPwdInfo.GetValue(m_gameLoadingScreen);

                SettingsManager.WillEnterServer = serverEp.ToString();
                SettingsManager.WillEnterServerPwd = serverPwd ?? string.Empty;
                SettingsManager.SaveSettings();
                GameRestarter.RestartGame();
            }
        }
    }
}
