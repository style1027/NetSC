// Game.ModsManager
using Engine;
using Engine.Graphics;
using Engine.Media;
using Game;
using SimpleJson;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using XmlUtilities;
using static Game.NetPlayScreen;

public static class ModsManager
{
    public const string APIVersion = "1.42";
    public const string SCVersion = "2.3.0.0";
    //1为api1.33 2为api1.4
    public const int Apiv = 3;

#if DESKTOP
    public const string ExternelPath = "app:",
                         UserDataPath = ExternelPath + "/UserId.dat",
                         CharacterSkinsDirectoryName = ExternelPath + "/CharacterSkins",
                         FurniturePacksDirectoryName = ExternelPath + "/FurniturePacks",
                         BlockTexturesDirectoryName = ExternelPath + "/TexturePacks",
                         WorldsDirectoryName = ExternelPath + "/Worlds",
                         CommunityContentCachePath = ExternelPath + "CommunityContentCache.xml",
                         ModsSetPath = ExternelPath + "/ModSettings.xml",
                         SettingPath = ExternelPath + "/Settings.xml",
                         ModCachePath = ExternelPath + "/ModsCache",
                         LogPath = ExternelPath + "/Bugs";
    public const bool IsAndroid = false;

#endif
#if ANDROID
    public static string ExternelPath = EngineActivity.BasePath,
                         ScreenCapturePath = ExternelPath + "/ScreenCapture",
                         UserDataPath = "config:/UserId.dat",
                         FurniturePacksDirectoryName = "config:/FurniturePacks",
                         CharacterSkinsDirectoryName = "config:/CharacterSkins",
                         BlockTexturesDirectoryName = "config:/TexturePacks",
                         WorldsDirectoryName = "config:/Worlds",
                         CommunityContentCachePath = "config:/CommunityContentCache.xml",
                         ModsSetPath = "config:/ModSettings.xml",
                         SettingPath = "config:/Settings.xml",
                         ModCachePath = ExternelPath + "/ModsCache",
                         LogPath = ExternelPath + "/Bugs";
    public const bool IsAndroid = true;

#endif
    public static string ModsPath = ExternelPath + "/NetMods",
                         path;//移动端mods数据文件夹
    internal static ModEntity SurvivalCraftModEntity;
    internal static bool ConfigLoaded = false;
    internal static List<Connect> Connects = new List<Connect>();
    public class ModSettings
    {
        public string languageType;
    }

    public class ModHook
    {
        public string HookName;
        public Dictionary<ModLoader, bool> Loaders = new Dictionary<ModLoader, bool>();
        public Dictionary<ModLoader, string> DisableReason = new Dictionary<ModLoader, string>();
        public ModHook(string name)
        {
            HookName = name;
        }

        public void Add(ModLoader modLoader)
        {
            if (Loaders.TryGetValue(modLoader, out _) == false)
            {
                Loaders.Add(modLoader, true);
            }
        }

        public void Remove(ModLoader modLoader)
        {
            if (Loaders.TryGetValue(modLoader, out _))
            {
                Loaders.Remove(modLoader);
            }
        }

        public void Disable(ModLoader from, ModLoader toDisable, string reason)
        {
            if (Loaders.TryGetValue(toDisable, out _))
            {
                if (DisableReason.TryGetValue(from, out _))
                {
                }
                else
                {
                    DisableReason.Add(from, reason);
                }
            }
        }
    }

    private static bool AllowContinue = true;
    public static Dictionary<string, string> Configs = new Dictionary<string, string>();
    public static List<ModEntity> ModListAll = new List<ModEntity>();
    public static List<ModEntity> ModList = new List<ModEntity>();
    public static List<ModLoader> ModLoaders = new List<ModLoader>();
    public static List<ModInfo> DisabledMods = new List<ModInfo>();
    public static Dictionary<string, ModHook> ModHooks = new Dictionary<string, ModHook>();
    public static Dictionary<string, Assembly> Dlls = new Dictionary<string, Assembly>();

    public static bool GetModEntity(string packagename, out ModEntity modEntity)
    {
        modEntity = ModList.Find(px => px.modInfo.PackageName == packagename);
        return modEntity != null;
    }

    public static bool GetAllowContinue()
    {
        return AllowContinue;
    }
    internal static void Reboot()
    {
        SettingsManager.SaveSettings();
        SettingsManager.LoadSettings();
        foreach (var mod in ModList)
        {
            mod.Dispose();
        }
        ScreensManager.SwitchScreen("Loading");
    }
    /// <summary>
    /// 执行Hook
    /// </summary>
    /// <param name="HookName"></param>
    /// <param name="action"></param>
    public static void HookAction(string HookName, Func<ModLoader, bool> action)
    {
        if (ModHooks.TryGetValue(HookName, out ModHook modHook))
        {
            foreach (ModLoader modLoader in modHook.Loaders.Keys)
            {
                if (action.Invoke(modLoader)) break;
            }
        }
    }

    /// <summary>
    /// 注册Hook
    /// </summary>
    /// <param name="HookName"></param>
    /// <param name="modLoader"></param>
    public static void RegisterHook(string HookName, ModLoader modLoader)
    {
        if (ModHooks.TryGetValue(HookName, out ModHook modHook) == false)
        {
            modHook = new ModHook(HookName);
            ModHooks.Add(HookName, modHook);
        }
        modHook.Add(modLoader);
    }

    public static void DisableHook(ModLoader from, string HookName, string packageName, string reason)
    {
        ModEntity modEntity = ModList.Find(p => p.modInfo.PackageName == packageName);
        if (ModHooks.TryGetValue(HookName, out ModHook modHook))
        {
            modHook.Disable(from, modEntity.Loader, reason);
        }
    }

#if DEBUG
    public static void StreamCompress(Stream input, MemoryStream data)
    {
        byte[] dat = data.ToArray();
        using (var stream = new GZipStream(input, CompressionMode.Compress))
        {
            stream.Write(dat, 0, dat.Length);
        }
    }

    public static Stream StreamDecompress(Stream input)
    {
        var outStream = new MemoryStream();
        using (var zipStream = new GZipStream(input, CompressionMode.Decompress))
        {
            zipStream.CopyTo(outStream);
            zipStream.Close();
            outStream.Seek(0, SeekOrigin.Begin);
            return outStream;
        }
    }
#endif
    public static T GetInPakOrStorageFile<T>(string filepath, string suffix = ".txt") where T : class
    {
        //string storagePath = Storage.CombinePaths(ExternelPath, filepath + prefix);
        return ContentManager.Get<T>(filepath, suffix);
    }

    public static T DeserializeJson<T>(string text) where T : class
    {
        var obj = (JsonObject)SimpleJson.SimpleJson.DeserializeObject(text, typeof(JsonObject));
        var outobj = Activator.CreateInstance(typeof(T)) as T;
        Type outtype = outobj.GetType();
        foreach (var c in obj)
        {
            FieldInfo field = outtype.GetField(c.Key, BindingFlags.Public | BindingFlags.Instance);
            if (field == null) continue;
            if (c.Value is JsonArray)
            {
                var jsonArray = c.Value as JsonArray;
                Type[] types = field.FieldType.GetGenericArguments();
                var list1 = Activator.CreateInstance(typeof(List<>).MakeGenericType(types));
                foreach (var item in jsonArray)
                {
                    Type type = list1.GetType();
                    MethodInfo methodInfo = type.GetMethod("Add");
                    if (types.Length == 1)
                    {
                        Type t = types[0];
                        string tn = t.Name.ToLower();
                        switch (tn)
                        {
                            case "int32":
                                int.TryParse(item.ToString(), out int r);
                                methodInfo.Invoke(list1, new object[] { r });
                                break;
                            case "int64":
                                long.TryParse(item.ToString(), out long r1);
                                methodInfo.Invoke(list1, new object[] { r1 });
                                break;
                            case "single":
                                float.TryParse(item.ToString(), out float r2);
                                methodInfo.Invoke(list1, new object[] { r2 });
                                break;
                            case "double":
                                double.TryParse(item.ToString(), out double r3);
                                methodInfo.Invoke(list1, new object[] { r3 });
                                break;
                            case "bool":
                                bool.TryParse(item.ToString(), out bool r4);
                                methodInfo.Invoke(list1, new object[] { r4 });
                                break;
                            default:
                                if (item is JsonObject jo)
                                {
                                    object o = Activator.CreateInstance(t);
                                    foreach (var f in t.GetFields())
                                    {
                                        if (jo.TryGetValue(f.Name, out object v))
                                        {
                                            f.SetValue(o, v);
                                        }
                                    }
                                    methodInfo.Invoke(list1, new object[] { o });
                                }
                                break;
                        }
                    }
                }
                if (list1 != null)
                {
                    field.SetValue(outobj, list1);
                }
            }
            else
            {
                field.SetValue(outobj, c.Value);
            }
        }
        return outobj;
    }
    public static void SaveModSettings(XElement xElement)
    {
        foreach (ModEntity modEntity in ModList)
        {
            modEntity.SaveSettings(xElement);
        }
        using (Stream stream = Storage.OpenFile(ModsManager.ModsSetPath, OpenFileMode.Create))
        {
            XmlUtils.SaveXmlToStream(xElement, stream, null, throwOnError: true);
        }
    }
    public static void SaveSettings(XElement xElement)
    {
        XElement element = new XElement("Configs");
        XElement servers = new XElement("Servers");
        foreach (var c in Configs)
        {
            element.SetAttributeValue(c.Key, c.Value);
        }
        foreach (Connect connect in Connects)
        {
            XElement lc = XmlUtils.AddElement(servers, "Server");
            lc.SetAttributeValue("IP", connect.ip);
            lc.SetAttributeValue("Name", connect.name);
            lc.SetAttributeValue("Pass", connect.savedPassword);
        }
        xElement.Add(element);
        xElement.Add(servers);
    }
    public static void LoadSettings(XElement xElement)
    {
        Connects.Clear();
        var config = xElement.Element("Configs");
        var servers = xElement.Element("Servers");
        if (config != null)
        {
            foreach (var c in config.Attributes())
            {
                if (!Configs.ContainsKey(c.Name.LocalName)) SetConfig(c.Name.LocalName, c.Value);
            }
            ConfigLoaded = true;
        }
        if (servers != null)
        {
            foreach (var elem in servers.Elements())
            {
                Connects.Add(new Connect() { ip = elem.Attribute("IP").Value, name = elem.Attribute("Name").Value, savedPassword = elem.Attribute("Pass").Value });
            }
        }
    }

    public static void LoadModSettings(XElement xElement)
    {
        foreach (ModEntity modEntity in ModList)
        {
            modEntity.LoadSettings(xElement);
        }
    }

    public static void SetConfig(string key, string value)
    {
        Configs[key] = value;
    }

    public static string ImportMod(string name, Stream stream)
    {
        if (!Storage.DirectoryExists(ModCachePath)) Storage.CreateDirectory(ModCachePath);
        string path = Storage.CombinePaths(ModCachePath, name + ".scmod");
        int num = 1;
        while (Storage.FileExists(path))
        {
            path = Storage.CombinePaths(ModCachePath, name + "(" + num + ").scmod");
            num++;
        }
        using (Stream fileStream = Storage.OpenFile(path, OpenFileMode.CreateOrOpen))
        {
            stream.CopyTo(fileStream);
        }
        DialogsManager.ShowDialog(null, new MessageDialog("Mod下载成功", "请到Mod管理器中进行手动安装，是否跳转", "前往", "返回", delegate (MessageDialogButton result)
        {
            if (result == MessageDialogButton.Button1)
            {
                ScreensManager.SwitchScreen("ModsManageContent");
            }
        }));
        return "Mod下载成功";
    }

    public static void ModListAllDo(Action<ModEntity> entity)
    {
        for (int i = 0; i < ModList.Count; i++)
            entity?.Invoke(ModList[i]);
    }

    public static void Initialize()
    {
        if (!Storage.DirectoryExists(ModsPath)) Storage.CreateDirectory(ModsPath);
        ModHooks.Clear();
        ModListAll.Clear();
        ModLoaders.Clear();
        SurvivalCraftModEntity = new SurvivalCraftModEntity();
        ModEntity FastDebug = new FastDebugModEntity();
        ModListAll.Add(SurvivalCraftModEntity);
        ModListAll.Add(FastDebug);
        GetScmods(ModsPath);
        List<ModInfo> ToDisable = new List<ModInfo>();
        ToDisable.AddRange(DisabledMods);
        DisabledMods.Clear();
        //float api = float.Parse(APIVersion);
        List<ModEntity> ToRemove = new List<ModEntity>();
        //读取SCMOD文件到ModListAll列表
        foreach (ModEntity modEntity1 in ModListAll)
        {
            ModInfo modInfo = modEntity1.modInfo;
            if (modInfo == null)
            {
                LoadingScreen.Info($"[{modEntity1.ModFilePath}]缺少ModInfo文件，忽略加载");
            }
            ModInfo disabledmod = ToDisable.Find(l => l.PackageName == modInfo.PackageName);
            if (disabledmod != null && disabledmod.PackageName != SurvivalCraftModEntity.modInfo.PackageName && disabledmod.PackageName != FastDebug.modInfo.PackageName)
            {
                ToDisable.Add(modInfo);
                ToRemove.Add(modEntity1);
                continue;
            }
            //float.TryParse(modInfo.ApiVersion, out float curr);
            //if (curr < api)
            //{//api版本检测
            //    ToDisable.Add(modInfo);
            //    ToRemove.Add(modEntity1);
            //    AddException(new Exception($"[{modEntity1.modInfo.PackageName}]Target version {modInfo.Version} is less than api version {APIVersion}."), true);
            //}
            List<ModEntity> modEntities = ModListAll.FindAll(px => px.modInfo.PackageName == modInfo.PackageName);
            if (modEntities.Count > 1) AddException(new Exception($"Multiple installed [{modInfo.PackageName}]"));
        }
        DisabledMods.Clear();
        foreach (var item in ToDisable)
        {
            DisabledMods.Add(item);
        }
        foreach (var item in ToRemove)
        {
            ModListAll.Remove(item);
        }
        AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(CurrentDomain_AssemblyResolve);
    }
    static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
    {
        try
        {
            if (Dlls.TryGetValue(args.Name, out var dll))
            {
                return dll;
            }
            return null;
        }
        catch (Exception e)
        {
            Log.Information($"加载程序集{args.Name}失败:{e.Message}");
            throw;
        }
    }

    public static void AddException(Exception e, bool AllowContinue_ = false)
    {
        LoadingScreen.Error(e.Message);
        AllowContinue = SettingsManager.DisplayLog ? AllowContinue_ : true;
    }

    /// <summary>
    /// 获取所有文件
    /// </summary>
    /// <param name="path"></param>
    public static void GetScmods(string path)
    {
        foreach (string item in Storage.ListFileNames(path))
        {
            string ms = Storage.GetExtension(item);
            string ks = Storage.CombinePaths(path, item);
            using (Stream stream = Storage.OpenFile(ks, OpenFileMode.Read))
            {
                try
                {
                    if (ms == ".scmod")
                    {
                        Stream keepOpenStream = GetDecipherStream(stream);
                        var modEntity = new ModEntity(ks, ZipArchive.Open(keepOpenStream, true));
                        if (modEntity.modInfo == null) continue;
                        if (string.IsNullOrEmpty(modEntity.modInfo.PackageName)) continue;
                        ModListAll.Add(modEntity);
                    }
                }
                catch (Exception e)
                {
                    AddException(e);
                }
            }
        }
        foreach (string dir in Storage.ListDirectoryNames(path))
        {
            GetScmods(Storage.CombinePaths(path, dir));
        }
    }

    public static string StreamToString(Stream stream)
    {
        stream.Seek(0, SeekOrigin.Begin);
        return new StreamReader(stream).ReadToEnd();
    }

    /// <summary>
    /// 将 Stream 转成 byte[]
    /// </summary>
    public static byte[] StreamToBytes(Stream stream)
    {
        byte[] bytes = new byte[stream.Length];
        stream.Seek(0, SeekOrigin.Begin);
        stream.Read(bytes, 0, bytes.Length);
        // 设置当前流的位置为流的开始
        return bytes;
    }

#if DEBUG
    /// <summary>
    /// 将 byte[] 转成 Stream
    /// </summary>
    public static Stream BytesToStream(byte[] bytes)
    {
        Stream stream = new MemoryStream(bytes);
        return stream;
    }
    /// <summary>
    /// 将 Stream 写入文件
    /// </summary>
    public static void StreamToFile(Stream stream, string fileName)
    {
        // 把 Stream 转换成 byte[]
        byte[] bytes = new byte[stream.Length];
        stream.Seek(0, SeekOrigin.Begin);
        stream.Read(bytes, 0, bytes.Length);
        // 设置当前流的位置为流的开始
        // 把 byte[] 写入文件
        var fs = new FileStream(fileName, FileMode.Create);
        var bw = new BinaryWriter(fs);
        bw.Write(bytes);
        bw.Close();
        fs.Close();
    }
    /// <summary>
    /// 从文件读取 Stream
    /// </summary>
    public static Stream FileToStream(string fileName)
    {
        // 打开文件
        var fileStream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read);
        // 读取文件的 byte[]
        byte[] bytes = new byte[fileStream.Length];
        fileStream.Read(bytes, 0, bytes.Length);
        fileStream.Close();
        // 把 byte[] 转换成 Stream
        Stream stream = new MemoryStream(bytes);
        return stream;
    }
#endif

    public static string GetMd5(string input)
    {
        return GetMd5(Encoding.Default.GetBytes(input));
    }

    public static string GetMd5(byte[] input)
    {
        var md5Hasher = MD5.Create();
        byte[] data = md5Hasher.ComputeHash(input);
        var sBuilder = new StringBuilder();
        for (int i = 0; i < data.Length; i++)
        {
            sBuilder.Append(data[i].ToString("x2"));
        }
        return sBuilder.ToString();
    }

    public static bool FindElement(XElement xElement, Func<XElement, bool> func, out XElement elementout)
    {
        foreach (XElement element in xElement.Elements())
        {
            if (func(element))
            {
                elementout = element;
                return true;
            }
            if (FindElement(element, func, out XElement element1))
            {
                elementout = element1;
                return true;
            }
        }
        elementout = null;
        return false;
    }

    public static bool FindElementByGuid(XElement xElement, string guid, out XElement elementout)
    {
        foreach (XElement element in xElement.Elements())
        {
            foreach (XAttribute xAttribute in element.Attributes())
            {
                if (xAttribute.Name.ToString() == "Guid" && xAttribute.Value == guid)
                {
                    elementout = element;
                    return true;
                }
            }
            if (FindElementByGuid(element, guid, out XElement element1))
            {
                elementout = element1;
                return true;
            }
        }
        elementout = null;
        return false;
    }

    public static bool HasAttribute(XElement element, Func<string, bool> func, out XAttribute xAttributeout)
    {
        foreach (XAttribute xAttribute in element.Attributes())
        {
            if (func(xAttribute.Name.LocalName))
            {
                xAttributeout = xAttribute;
                return true;
            }
        }
        xAttributeout = null;
        return false;
    }

    public static void CombineClo(XElement xElement, Stream cloorcr)
    {
        XElement MergeXml = XmlUtils.LoadXmlFromStream(cloorcr, Encoding.UTF8, true);
        foreach (XElement element in MergeXml.Elements())
        {
            if (HasAttribute(element, (name) => { return name.StartsWith("new-"); }, out XAttribute attribute))
            {
                if (HasAttribute(element, (name) => { return name == "Index"; }, out XAttribute xAttribute))
                {
                    if (FindElement(xElement, (ele) => { return element.Attribute("Index").Value == xAttribute.Value; }, out XElement element1))
                    {
                        string[] px = attribute.Name.ToString().Split(new string[] { "new-" }, StringSplitOptions.RemoveEmptyEntries);
                        if (px.Length == 1)
                        {
                            element1.SetAttributeValue(px[0], attribute.Value);
                        }
                    }
                }
            }
            else if (HasAttribute(element, (name) => { return name.StartsWith("r-"); }, out var attribute1))
            {
                if (HasAttribute(element, (name) => { return name == "Index"; }, out XAttribute xAttribute))
                {
                    if (FindElement(xElement, (ele) => { return element.Attribute("Index").Value == xAttribute.Value; }, out XElement element1))
                    {
                        element1.Remove();
                        element.Remove();
                    }
                }
            }
            xElement.Add(MergeXml);
        }
    }
    public static void CombineCr(XElement xElement, Stream cloorcr)
    {
        XElement MergeXml = XmlUtils.LoadXmlFromStream(cloorcr, Encoding.UTF8, true);
        CombineCrLogic(xElement, MergeXml);
    }

    public static void CombineCrLogic(XElement xElement, XElement needCombine)
    {
        foreach (XElement element in needCombine.Elements())
        {
            if (HasAttribute(element, (name) => { return name == "Result"; }, out XAttribute xAttribute1))
            {
                if (HasAttribute(element, (name) => { return name.StartsWith("new-"); }, out XAttribute attribute))
                {
                    string[] px = attribute.Name.ToString().Split(new string[] { "new-" }, StringSplitOptions.RemoveEmptyEntries);
                    string editName = "";
                    if (px.Length == 1)
                    {
                        editName = px[0];
                    }
                    if (FindElement(xElement, (ele) =>
                    {//原始标签
                        foreach (XAttribute xAttribute in element.Attributes())//待修改的标签
                        {
                            if (xAttribute.Name == attribute.Name) continue;
                            if (!HasAttribute(ele, (tname) => { return tname == xAttribute.Name; }, out XAttribute attribute1)) { return false; }
                        }
                        return true;
                    }, out XElement element1))
                    {
                        if (px.Length == 1)
                        {
                            element1.SetAttributeValue(px[0], attribute.Value);
                            element1.SetValue(element.Value);
                        }
                    }
                }
                else if (HasAttribute(element, (name) => { return name.StartsWith("r-"); }, out XAttribute attribute1)) {
                    if (FindElement(xElement, (ele) =>
                    {//原始标签
                        foreach (XAttribute xAttribute in element.Attributes())//待修改的标签
                        {
                            if (xAttribute.Name == attribute1.Name) continue;
                            if (!HasAttribute(ele, (tname) => { return tname == xAttribute.Name; }, out XAttribute attribute2)) { return false; }
                        }
                        return true;
                    }, out XElement element1)) {
                        element1.Remove();
                        element.Remove();
                    }
                }
                else
                {
                    xElement.Add(element);
                }
            }
            CombineCrLogic(xElement, element);
        }
    }

    public static void Modify(XElement source, XElement change)
    {
        if (FindElement(source, (item) => { if (item.Name.LocalName == change.Name.LocalName && item.Attribute("Guid") != null && change.Attribute("Guid") != null && item.Attribute("Guid").Value == change.Attribute("Guid").Value) return true; return false; }, out XElement xElement1))
        {            
            foreach (XElement xElement in change.Elements())
            {
                Modify(xElement1, xElement);
            }
        }
        else
        {
            if (change.Name.LocalName.StartsWith("Parameter") || change.Name.LocalName == "MemberComponentTemplate")
            {
                if (FindElement(source, (item) => { if (item.Name.LocalName == change.Name.LocalName && item.Attribute("Name").Name == change.Attribute("Name").Name) return true; return false; }, out var x))
                {
                    Console.WriteLine($"重复的参数{x.Name.LocalName}:{x.Attribute("Name").Value}设置");
                }
                else
                {
                    source.Add(change);
                }
            }
            else source.Add(change);
        }
    }

    public static void CombineDataBase(XElement DataBaseXml, Stream Xdb)
    {
        XElement MergeXml = XmlUtils.LoadXmlFromStream(Xdb, Encoding.UTF8, true);
        XElement DataObjects = DataBaseXml.Element("DatabaseObjects");
        foreach (XElement element in MergeXml.Elements())
        {
            //处理修改
            if (HasAttribute(element, (str) => { return str.Contains("new-"); }, out XAttribute attribute))
            {
                if (HasAttribute(element, (str) => { return str == "Guid"; }, out XAttribute attribute1))
                {
                    if (FindElementByGuid(DataObjects, attribute1.Value, out XElement xElement))
                    {
                        string[] px = attribute.Name.ToString().Split(new string[] { "new-" }, StringSplitOptions.RemoveEmptyEntries);
                        if (px.Length == 1)
                        {
                            xElement.SetAttributeValue(px[0], attribute.Value);
                        }
                    }
                }
            }
            Modify(DataObjects, element);
        }
    }

    private static Stream GetDecipherStream(Stream stream)
    {
        string HeadingCode = "有头有脸天才少年,耍猴表演敢为人先";
        string HeadingCode2 = "修改他人mod请获得原作者授权，否则小心出名！";
        MemoryStream keepOpenStream = new MemoryStream();
        byte[] buff = new byte[stream.Length];
        stream.Read(buff, 0, buff.Length);
        byte[] hc = Encoding.UTF8.GetBytes(HeadingCode);
        bool decipher = true;
        for (int i = 0; i < hc.Length; i++)
        {
            if (hc[i] != buff[i])
            {
                decipher = false;
                break;
            }
        }
        byte[] hc2 = Encoding.UTF8.GetBytes(HeadingCode2);
        bool decipher2 = true;
        for (int i = 0; i < hc2.Length; i++)
        {
            if (hc2[i] != buff[i])
            {
                decipher2 = false;
                break;
            }
        }
        if (decipher)
        {
            byte[] buff2 = new byte[buff.Length - hc.Length];
            for (int i = 0; i < buff2.Length; i++)
            {
                buff2[i] = buff[buff.Length - 1 - i];
            }
            keepOpenStream.Write(buff2, 0, buff2.Length);
            keepOpenStream.Flush();
        }
        else if (decipher2)
        {
            byte[] buff2 = new byte[buff.Length - hc2.Length];
            int k = 0;
            int t = 0;
            int l = (buff2.Length + 1) / 2;
            for (int i = 0; i < buff2.Length; i++)
            {
                if (i % 2 == 0)
                {
                    buff2[i] = buff[hc2.Length + k];
                    k++;
                }
                else
                {
                    buff2[i] = buff[hc2.Length + l + t];
                    t++;
                }
            }
            keepOpenStream.Write(buff2, 0, buff2.Length);
            keepOpenStream.Flush();
        }
        else
        {
            stream.Position = 0L;
            stream.CopyTo(keepOpenStream);
        }
        stream.Dispose();
        keepOpenStream.Position = 0L;
        return keepOpenStream;
    }

    private static bool StrengtheningMod(string path)
    {
        string HeadingCode = "有头有脸天才少年,耍猴表演敢为人先";
        string HeadingCode2 = "修改他人mod请获得原作者授权，否则小心出名！";
        Stream stream = Storage.OpenFile(path, OpenFileMode.Read);
        byte[] buff = new byte[stream.Length];
        stream.Read(buff, 0, buff.Length);
        byte[] hc = Encoding.UTF8.GetBytes(HeadingCode);
        bool decipher = true;
        for (int i = 0; i < hc.Length; i++)
        {
            if (hc[i] != buff[i])
            {
                decipher = false;
                break;
            }
        }
        byte[] hc2 = Encoding.UTF8.GetBytes(HeadingCode2);
        bool decipher2 = true;
        for (int i = 0; i < hc2.Length; i++)
        {
            if (hc2[i] != buff[i])
            {
                decipher2 = false;
                break;
            }
        }
        if (decipher || decipher2) return false;
        byte[] buff2 = new byte[buff.Length + hc2.Length];
        int k = 0;
        int l = hc2.Length;
        for (int i = 0; i < hc2.Length; i++)
        {
            buff2[i] = hc2[i];
        }
        for (int i = 0; i < buff.Length; i++)
        {
            if (i % 2 == 0)
            {
                buff2[k + l] = buff[i];
                k++;
            }
        }
        k = 0;
        l = hc2.Length + ((buff.Length + 1) / 2);
        for (int i = 0; i < buff.Length; i++)
        {
            if (i % 2 != 0)
            {
                buff2[k + l] = buff[i];
                k++;
            }
        }
        string newPath = string.Format("{0}({1}).scmod", path.Substring(0, path.LastIndexOf('.')), LanguageControl.Get(fName, 63));
        FileStream fileStream = new FileStream(Storage.GetSystemPath(newPath), FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
        fileStream.Write(buff2, 0, buff2.Length);
        fileStream.Flush();
        stream.Dispose();
        fileStream.Dispose();
        return true;
    }

    public static bool AddConnect(Connect connect)
    {
        if(connect != null && !Connects.Contains(connect))
        {
            Connects.Add(connect);
            return true;
        }
        return false;
    }

    public static bool RemoveConnect(Connect connect)
    {
        if (connect != null && Connects.Contains(connect))
        {
            Connects.Remove(connect);
            return true;
        }
        return false;
    }


#if DEBUG
    public enum SourceType{
        positions,
        normals,
        map,
        vertices,
        TEXCOORD,
        VERTEX,
        NORMAL
    }
    public static string ObjectsToStr<T>(T[] arr) {
        if (arr == null) return string.Empty;
        var stringBuilder = new StringBuilder();
        for (int i=0;i<arr.Length;i++) 
            stringBuilder.Append(arr[i]+" ");
        string res = stringBuilder.ToString();
        return res.Substring(0,res.Length-1);
    }
    /// <summary>
    /// 计算三点成面的法向量
    /// </summary>
    /// <param name="v1"></param>
    /// <param name="v2"></param>
    /// <param name="v3"></param>
    /// <returns></returns>
    public static Vector3 Cal_Normal_3D(Vector3 v1, Vector3 v2, Vector3 v3)
    {
        float na = (v2.Y - v1.Y) * (v3.Z - v1.Z) - (v2.Z - v1.Z) * (v3.Y - v1.Y);
        float nb = (v2.Z - v1.Z) * (v3.X - v1.X) - (v2.X - v1.Z) * (v3.Z - v1.Z);
        float nc = (v2.X - v1.X) * (v3.Y - v1.Y) - (v2.Y - v1.Y) * (v3.X - v1.X);
        return new Vector3(na, nb, nc);
    }
    public static void SaveToImage(string name, RenderTarget2D renderTarget2D)
    {
        var image = new Image(renderTarget2D.Width, renderTarget2D.Height);
        renderTarget2D.GetData(image.Pixels, 0, new Rectangle(0, 0, renderTarget2D.Width, renderTarget2D.Height));
        try
        {
            Image.Save(image, Storage.CombinePaths("app:", name + ".png"), ImageFileFormat.Png, true);
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }
#endif
}
