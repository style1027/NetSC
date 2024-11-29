using Engine;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    }
}
