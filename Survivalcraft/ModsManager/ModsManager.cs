// Game.ModsManager
using Engine;
using Game;
using SimpleJson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using XmlUtilities;
using System.IO.Compression;
public static class ModsManager
{
#if DESKTOP
    public static string ModsPath = "app:/NetMods";
    public static string userDataPath = "app:UserId.dat";
    public static string CharacterSkinsDirectoryName = "app:/CharacterSkins";
    public static string FurniturePacksDirectoryName = "app:/FurniturePacks";
    public static string BlockTexturesDirectoryName = "app:/TexturePacks";
    public static string WorldsDirectoryName = "app:/Worlds";
    public static string communityContentCachePath = "app:CommunityContentCache.xml";
    public static string ModsSetPath = "app:ModSettings.xml";
    public static string SettingPath = "app:Settings.xml";
    public static string logPath = "app:/Logs";
#endif
#if ANDROID
    public static string baseDir = EngineActivity.basePath;
    public static string screenCapturePath = Storage.CombinePaths(baseDir , "ScreenCapture");
    public static string ModsPath = baseDir + "/NetMods";
    public static string userDataPath = "config:UserId.dat";
    public static string FurniturePacksDirectoryName => "config:/FurniturePacks";
    public static string CharacterSkinsDirectoryName => "config:/CharacterSkins";
    public static string BlockTexturesDirectoryName => "config:/TexturePacks";
    public static string WorldsDirectoryName = "config:/Worlds";
    public static string communityContentCachePath = "config:CommunityContentCache.xml";
    public static string ModsSetPath = "config:ModSettings.xml";
    public static string SettingPath = "android:Settings.xml";
    public static string logPath = "android:/Logs";
#endif
	public static string path;//移动端mods数据文件夹

	public class ModSettings
	{
		public LanguageControl.LanguageType languageType;
		public List<NetPlayScreen.Connect> connects = new List<NetPlayScreen.Connect>();
	}
	public static ModSettings modSettings=new ModSettings();
	public static Dictionary<string, ZipArchive> Archives = new Dictionary<string, ZipArchive>();
	public static List<FileEntry> quickAddModsFileList = new List<FileEntry>();

	public static void SaveSettings()
	{
		var xElement = new XElement("Settings");
		XElement la = XmlUtils.AddElement(xElement, "Set");
		la.SetAttributeValue("Name", "Language");
		la.SetAttributeValue("Value", (int)modSettings.languageType);
		foreach (NetPlayScreen.Connect connect in modSettings.connects)
		{
			XElement lc = XmlUtils.AddElement(xElement, "Server");
			lc.SetAttributeValue("IP",connect.ip);
			lc.SetAttributeValue("NAME", connect.name);
			lc.SetAttributeValue("PASS", connect.savedPassword);
		}
		using (Stream stream = Storage.OpenFile("app:/ModSettings.xml", OpenFileMode.Create))
		{
			XmlUtils.SaveXmlToStream(xElement, stream, null, throwOnError: true);
		}
	}

	public static void GetSetting()
	{
		var mmodSettings = new ModSettings();
		if (Storage.FileExists(ModsSetPath))
		{
			using (Stream stream = Storage.OpenFile(ModsSetPath, OpenFileMode.Read))
			{
				try
				{
					foreach (XElement item in XmlUtils.LoadXmlFromStream(stream, null, throwOnError: true).Elements())
					{

						if (item.Attribute("Name")!=null && item.Attribute("Name").Value == "Language")
						{
							mmodSettings.languageType = (LanguageControl.LanguageType)int.Parse(item.Attribute("Value").Value);
						}
						if (item.Attribute("IP") != null)
						{
							mmodSettings.connects.Add(new NetPlayScreen.Connect() { ip = item.Attribute("IP")?.Value, name = item.Attribute("NAME")?.Value, savedPassword = item.Attribute("PASS")?.Value });
						}
					}

				}
				catch { }
			}
		}
		else
		{
			mmodSettings.languageType = LanguageControl.LanguageType.zh_CN;
		}
		modSettings = mmodSettings;
	}

	public static object JsonObjectToT(Type t, JsonObject obj)
	{
		Type outtype = t;
		object res = Activator.CreateInstance(t);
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
						string tn = types[0].Name.ToLower();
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
								if (item is JsonObject) methodInfo.Invoke(list1, new object[] { JsonObjectToT(types[0],(JsonObject)item) });
								break;
						}
					}
				}
				if (list1 != null)
				{
					field.SetValue(res, list1);
				}
			}
			else
			{
				field.SetValue(res, c.Value);
			}
		}
		return res;
	}
	public static T DeserializeJson<T>(string text) where T : class
	{
		object obj = SimpleJson.SimpleJson.DeserializeObject(text);
		if (obj is JsonObject)
		{
			return JsonObjectToT(typeof(T), obj as JsonObject) as T;
		}
		else {//暂不支持jsonarray的解析
			return obj as T;
		}
	}

    public static void Initialize()
	{
		if (!Storage.DirectoryExists(ModsPath)) Storage.CreateDirectory(ModsPath);
		GetAllFiles(ModsPath);//获取zip列表
		GetSetting();//初始化设置
		Log.AddLogMsg("初始化Setting");
		LanguageControl.Initialize(modSettings.languageType);
	}
	public static void GetAllFiles(string path) {//获取zip包列表，变成ZipArchive
		foreach (string item in Storage.ListFileNames(path)) {
			string ms = Storage.GetExtension(item);
			string ks = Storage.CombinePaths(path, item);
			Stream stream = Storage.OpenFile(ks,OpenFileMode.Read);
			quickAddModsFileList.Add(new FileEntry() { Stream=stream , Filename=item });
			try
			{
				if (ms == ".zip" || ms == ".scmod")
				{
					var zipArchive = ZipArchive.Open(stream, true);
					Archives.Add(item, zipArchive);
				}
			}
			catch (Exception e) {
				Log.Error("load file ["+ks+"] error."+e.ToString());
			}
		}
		foreach (string dir in Storage.ListDirectoryNames(path)) {
			GetAllFiles(Storage.CombinePaths(path,dir));
		}
	}
	public static List<FileEntry> GetEntries(string ext) {//获取制定后缀的文件集
		var fileEntries = new List<FileEntry>();
		foreach (FileEntry fileEntry1 in quickAddModsFileList) {
			if(Storage.GetExtension(fileEntry1.Filename)==ext)fileEntries.Add(fileEntry1);
		}
		if (Archives.Count > 0) {
			foreach (ZipArchive zipArchive in Archives.Values)
			{
				foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.ReadCentralDir())
				{
					string fn = zipArchiveEntry.FilenameInZip;
					if (Storage.GetExtension(fn) == ext)
					{
						var stream = new MemoryStream();
						zipArchive.ExtractFile(zipArchiveEntry, stream);
                        var fileEntry = new FileEntry
                        {
                            Filename = fn
                        };
                        stream.Position = 0L;
						fileEntry.Stream = stream;
						fileEntries.Add(fileEntry);
					}
				}
			}

		}
		return fileEntries;	
	}
	public static void LogException(FileEntry file, Exception ex)
	{
		Log.Warning("Loading \"" + file.Filename.Substring(path.Length + 1) + "\" failed: " + ex.ToString());
		file.Stream.Close();
	}
	/// <summary> 
	/// 将 Stream 转成 byte[] 
	/// </summary> 
	public static byte[] StreamToBytes(Stream stream)
	{
		byte[] bytes = new byte[stream.Length];
		// 设置当前流的位置为流的开始 
		stream.Seek(0, SeekOrigin.Begin);
		stream.Read(bytes, 0, bytes.Length);
		return bytes;
	}

	/// <summary> 
	/// 将 byte[] 转成 Stream 
	/// </summary> 
	public static Stream BytesToStream(byte[] bytes)
	{
		Stream stream = new MemoryStream(bytes);
		return stream;
	}
	public static void DeleteDirectory(string fixPath, string filename)
	{
		foreach (string diritem in Storage.ListDirectoryNames(filename))
		{
			DeleteDirectory(fixPath, Storage.CombinePaths(filename, diritem));
		}
		foreach (string f in Storage.ListFileNames(filename))
		{
			string name = Storage.CombinePaths(filename, f);
			Storage.DeleteFile(name);
		}
		Storage.DeleteDirectory(fixPath);
	}

	/// <summary> 
	/// 将 Stream 写入文件 
	/// </summary> 
	public static void StreamToFile(Stream stream, string fileName)
	{
		// 把 Stream 转换成 byte[] 
		byte[] bytes = new byte[stream.Length];
		stream.Read(bytes, 0, bytes.Length);
		// 设置当前流的位置为流的开始 
		stream.Seek(0, SeekOrigin.Begin);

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

	public static string GetMd5(string input)
	{
		var md5Hasher = MD5.Create();
		byte[] data = md5Hasher.ComputeHash(Encoding.Default.GetBytes(input));
		var sBuilder = new StringBuilder();
		for (int i = 0; i < data.Length; i++)
		{
			sBuilder.Append(data[i].ToString("x2"));
		}
		return sBuilder.ToString();
	}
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
}
