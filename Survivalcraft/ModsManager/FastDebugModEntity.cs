using Engine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace Game
{
    public class FastDebugModEntity : ModEntity
    {
        public Dictionary<string, FileInfo> FModFiles = new Dictionary<string, FileInfo>();

        public override bool IsSystemMod => true;

        public FastDebugModEntity()
        {
            modInfo = new ModInfo() { Name = "[Debug]", PackageName = "debug" };
            InitResources();
        }

        public override void InitResources()
        {
            ReadDirResouces(ModsManager.ModsPath, "");
            if (!GetFile("modinfo.json", (stream) =>
            {
                modInfo = ModsManager.DeserializeJson<ModInfo>(ModsManager.StreamToString(stream));
                modInfo.Name = $"[Debug]{modInfo.Name}";
            }))
            {
                modInfo = new ModInfo() { Name = "FastDebug", Version = "1.0.0", ApiVersion = ModsManager.APIVersion, Author = "Mod", Description = "调试Mod插件", ScVersion = "2.4.10.6", PackageName = "com.fastdebug" };
            }
            GetFile("icon.png", (stream) => { LoadIcon(stream); });
            foreach (var c in FModFiles)
            {
                GetFile(c.Key, stream => {
                    byte[] data = new byte[stream.Length];
                    stream.Read(data, 0, data.Length);
                    ResourcesMd5 += ModsManager.GetMd5(data);
                });
            }
        }

        public void ReadDirResouces(string basepath, string path)
        {
            if (string.IsNullOrEmpty(path)) path = basepath;
            foreach (string d in Storage.ListDirectoryNames(path)) ReadDirResouces(basepath, path + "/" + d);
            foreach (string f in Storage.ListFileNames(path))
            {
                string abpath = path + "/" + f;
                string FilenameInZip = abpath.Substring(basepath.Length + 1);
                if (FilenameInZip.StartsWith("Assets/"))
                {
                    string name = FilenameInZip.Substring(7);
                    ContentInfo contentInfo = new ContentInfo(name);
                    MemoryStream memoryStream = new MemoryStream();
                    using (Stream stream = Storage.OpenFile(abpath, OpenFileMode.Read))
                    {
                        stream.CopyTo(memoryStream);
                        contentInfo.SetContentStream(memoryStream);
                        ContentManager.Add(contentInfo);
                    }
                }
                FModFiles.Add(FilenameInZip, new FileInfo(Storage.GetSystemPath(abpath)));
            }
        }

        public override void LoadDll()
        {
            foreach (string c in Storage.ListFileNames(ModsManager.ModsPath))
            {
                if (c.EndsWith(".dll") && !(c.StartsWith("EntitySystem") || c.StartsWith("Engine") || c.StartsWith("Survivalcraft") || c.StartsWith("OpenTK")))
                {
                    LoadDllLogic(Storage.OpenFile(Storage.CombinePaths(ModsManager.ModsPath, c), OpenFileMode.Read));
                    break;
                }
            }
        }

        public override void LoadClo(ClothingBlock block, ref XElement xElement)
        {
            foreach (string c in Storage.ListFileNames(ModsManager.ModsPath))
            {
                if (c.EndsWith(".clo")) ModsManager.CombineClo(xElement, Storage.OpenFile(Storage.CombinePaths(ModsManager.ModsPath, c), OpenFileMode.Read));
            }
        }

        public override void LoadCr(ref XElement xElement)
        {
            foreach (string c in Storage.ListFileNames(ModsManager.ModsPath))
			{
				if (c.EndsWith(".cr"))
					ModsManager.CombineCr(xElement, Storage.OpenFile(Storage.CombinePaths(ModsManager.ModsPath, c), OpenFileMode.Read));
			}
		}

        public override void LoadLauguage()
        {
            // 定义语言文件所在的目录路径
            string path = Storage.CombinePaths(ModsManager.ModsPath, "Assets/Lang");

            // 检查目录是否存在
            if (Storage.DirectoryExists(path))
            {
                // 遍历指定目录下的所有文件名
                foreach (string c in Storage.ListFileNames(path))
                {
                    // 获取目标语言文件名
                    string fn = ModsManager.Configs["Language"] + ".json";

                    // 检查文件名是否匹配
                    if (c == fn)
                    {
                        // 拼接完整的文件路径
                        string fpn = Storage.CombinePaths(path, c);

                        // 检查文件是否存在
                        if (Storage.FileExists(fpn))
                        {
                            // 加载语言文件
                            // LanguageControl.loadJson(Storage.OpenFile(fpn, OpenFileMode.Read));
                            // 加载语言文件，并传递语言代码作为第二个参数
                            LanguageControl.loadJson(Storage.OpenFile(fpn, OpenFileMode.Read), ModsManager.Configs["Language"]);
                        }
                    }
                }
            }
        }

        public override void LoadBlocksData()
        {
            foreach (string c in Storage.ListFileNames(ModsManager.ModsPath))
			{
				if (c.EndsWith(".csv"))
					BlocksManager.LoadBlocksData(ModsManager.StreamToString(Storage.OpenFile(Storage.CombinePaths(ModsManager.ModsPath, c), OpenFileMode.Read)));
			}
		}

        public override void LoadXdb(ref XElement xElement)
        {
            foreach (string c in Storage.ListFileNames(ModsManager.ModsPath))
            {
                if (c.EndsWith(".xdb"))
                {
                    ModsManager.CombineDataBase(xElement, Storage.OpenFile(Storage.CombinePaths(ModsManager.ModsPath, c), OpenFileMode.Read));
                }
            }
            Loader?.OnXdbLoad(xElement);
        }

        /// <summary>
        /// 获取指定后缀文件列表，带.
        /// </summary>
        /// <param name="extension"></param>
        /// <returns></returns>
        public override void GetFiles(string extension, Action<string, Stream> action)
        {
            foreach (var item in FModFiles)
            {
                if (item.Key.EndsWith(extension))
                {
                    using (Stream fs = item.Value.OpenRead())
                    {
                        try
                        {
                            action?.Invoke(item.Key, fs);
                        }
                        catch (Exception e)
                        {
                            Log.Error(string.Format("GetFile {0} Error:{1}", item.Key, e.Message));
                        }
                    }
                }
            }
        }
        public override bool GetFile(string filename, Action<Stream> stream)
        {
            if (FModFiles.TryGetValue(filename, out FileInfo fileInfo))
            {
                using (Stream fs = fileInfo.OpenRead())
                {
                    try
                    {
                        stream?.Invoke(fs);
                    }
                    catch (Exception e)
                    {
                        Log.Error(string.Format("GetFile {0} Error:{1}", filename, e.Message));
                    }
                }
                return true;
            }
            return false;
        }
        public override bool GetAssetsFile(string filename, Action<Stream> stream)
        {
            return GetFile("Assets/" + filename, stream);
        }
    }
}
