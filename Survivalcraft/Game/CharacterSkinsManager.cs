using Engine;
using Engine.Graphics;
using Engine.Media;
using System;
using System.Collections.Generic;
using System.IO;
using TemplatesDatabase;
using Game.NetWork;
namespace Game
{
	public static class CharacterSkinsManager
	{

		public class NetCharacterSkin {
			public Dictionary<string, Image> Cache = new Dictionary<string, Image>();
			public int status;
		}

		public static List<string> m_characterSkinNames = new List<string>();

		public static Dictionary<PlayerClass, Model> m_playerModels = new Dictionary<PlayerClass, Model>();

		public static Dictionary<PlayerClass, Model> m_outerClothingModels = new Dictionary<PlayerClass, Model>();
		
		public static Dictionary<Client, NetCharacterSkin> NetCharacterSkinsCache = new Dictionary<Client, NetCharacterSkin>();

		public static List<string> NetRequests = new List<string>();

		public static ReadOnlyList<string> CharacterSkinsNames => new ReadOnlyList<string>(m_characterSkinNames);
#if DESKTOP
		public static string CharacterSkinsDirectoryName => "app:/CharacterSkins";
#endif
#if ANDROID
		public static string CharacterSkinsDirectoryName => "config:/CharacterSkins";
#endif

		public static event Action<string> CharacterSkinDeleted;

		public static void Initialize()
		{
			Storage.CreateDirectory(CharacterSkinsDirectoryName);
		}

		public static bool IsBuiltIn(string name)
		{
			return name.StartsWith("$");
		}

		public static bool IsNetSkinContainsKey(string name,out Image image) {
			foreach (NetCharacterSkin netCharacterSkin in NetCharacterSkinsCache.Values) {
				if (netCharacterSkin.Cache.ContainsKey(name))
				{
					image = netCharacterSkin.Cache[name];
					return true;
				}
			}
			image = null;
			return false;
		}
		public static void AddNetSkin(Client client,string name,Image image) {
			if (IsNetSkinContainsKey(name, out Image image1))
			{
				image1 = image;
			}
			NetCharacterSkin netCharacterSkin = new NetCharacterSkin();
			netCharacterSkin.Cache.Add(name, image);
			NetCharacterSkinsCache.Add(client, netCharacterSkin);
		}

		public static void RemoveNetSkin(Client client) {
			NetCharacterSkinsCache.Remove(client);
		}

		public static PlayerClass? GetPlayerClass(string name)
		{
			name = name.ToLower();
			if (name.Contains("female") || name.Contains("girl") || name.Contains("woman"))
			{
				return PlayerClass.Female;
			}
			if (name.Contains("male") || name.Contains("boy") || name.Contains("man"))
			{
				return PlayerClass.Male;
			}
			return null;
		}
		/// <summary>
		/// 返回文件的绝对路径
		/// </summary>
		/// <param name="name"></param>
		/// <param name="filename"></param>
		/// <returns></returns>
		public static bool GetFileName(string name,out string filename)
		{
			if (IsBuiltIn(name))
			{
				filename = null;
				return false;
			}
			filename = Storage.CombinePaths(CharacterSkinsDirectoryName, name);
			if (Storage.FileExists(filename)) {
				return true;
			}
			if (IsNetSkinContainsKey(name,out Image image))
			{
				filename = name;
				return true;
			}
			return false;
		}

		public static string GetDisplayName(string name)
		{
			if (IsBuiltIn(name))
			{
				if (name.Contains("Female"))
				{
					if (name.Contains("1"))
					{
						return "Doris";
					}
					if (name.Contains("2"))
					{
						return "Mabel";
					}
					if (name.Contains("3"))
					{
						return "Ada";
					}
					return "Shirley";
				}
				if (name.Contains("1"))
				{
					return "Walter";
				}
				if (name.Contains("2"))
				{
					return "Basil";
				}
				if (name.Contains("3"))
				{
					return "Geoffrey";
				}
				return "Zachary";
			}
			return Storage.GetFileNameWithoutExtension(name);
		}

		public static DateTime GetCreationDate(string name)
		{
			try
			{
				if (GetFileName(name,out string fileName))
				{
					return Storage.GetFileLastWriteTime(fileName);
				}
			}
			catch
			{
			}
			return new DateTime(2000, 1, 1);
		}

		public static bool GetChatacterSkinImage(string name,out Texture2D image) {
			image = null;
			try
			{

				if (GetFileName(name, out string fileName))
				{
					if (IsNetSkinContainsKey(name, out Image image1))
					{
						image = Texture2D.Load(image1);
					}
					else if (Storage.FileExists(fileName))
					{
						using (Stream stream = Storage.OpenFile(fileName, OpenFileMode.Read))
						{
							ValidateCharacterSkin(stream);
							stream.Position = 0L;
							image = Texture2D.Load(stream);
						}
					}
					else return false;
				}
				else
				{
					image = (Texture2D)ContentManager.Get("Textures/Creatures/Human" + name.Substring(1).Replace(" ", ""));
				}
				return true;
			}
			catch (Exception ex)
			{
				return false;
			}
		}

		public static Texture2D LoadTexture(string name)
		{
			if (GetChatacterSkinImage(name, out Texture2D image))
			{

			}else {
				if (NetRequests.Contains(name) == false && Time.PeriodicEvent(3.0,1.5))
				{
					if (CommonLib.WorkType == WorkType.Client)
					{
						CommonLib.Net.SendPackage(PackageFlag.SetCharacterSkinsRequest, w => w.Put(name));
					}
					if (CommonLib.WorkType == WorkType.Server)
					{
						CommonLib.Net.SendPackage(PackageFlag.SetCharacterSkinsReply, w => { w.Put(false); w.Put(name); });
					}
					Log.Information(CommonLib.WorkType + " Request Skin " + name);
				}
			}
			return image;
		}

		public static string ImportCharacterSkin(string name, Stream stream)
		{
			Exception ex = ExternalContentManager.VerifyExternalContentName(name);
			if (ex != null)
			{
				throw ex;
			}
			if (Storage.GetExtension(name) != ".scskin")
			{
				name += ".scskin";
			}
			ValidateCharacterSkin(stream);
			stream.Position = 0L;
			if (GetFileName(name, out string fileName)) {
				using (Stream destination = Storage.OpenFile(fileName, OpenFileMode.Create))
				{
					stream.CopyTo(destination);
				}
			}
			return name;
		}

		public static void DeleteCharacterSkin(string name)
		{
			try
			{
				if (GetFileName(name, out string fileName))
				{
					Storage.DeleteFile(fileName);
                    CharacterSkinDeleted?.Invoke(name);
				}
			}
			catch (Exception e)
			{
				ExceptionManager.ReportExceptionToUser($"Unable to delete character skin \"{name}\"", e);
			}
		}

		public static void UpdateCharacterSkinsList()
		{
			m_characterSkinNames.Clear();
			m_characterSkinNames.Add("$Male1");
			m_characterSkinNames.Add("$Male2");
			m_characterSkinNames.Add("$Male3");
			m_characterSkinNames.Add("$Male4");
			m_characterSkinNames.Add("$Female1");
			m_characterSkinNames.Add("$Female2");
			m_characterSkinNames.Add("$Female3");
			m_characterSkinNames.Add("$Female4");
			foreach (string item in Storage.ListFileNames(CharacterSkinsDirectoryName))
			{
				if (Storage.GetExtension(item).ToLower() == ".scskin")
				{
					m_characterSkinNames.Add(item);
				}
			}
		}

		public static Model GetPlayerModel(PlayerClass playerClass)
		{
			if (!m_playerModels.TryGetValue(playerClass, out Model value))
			{
				ValuesDictionary valuesDictionary;
				switch (playerClass)
				{
				case PlayerClass.Male:
					valuesDictionary = DatabaseManager.FindEntityValuesDictionary("MalePlayer", throwIfNotFound: true);
					break;
				case PlayerClass.Female:
					valuesDictionary = DatabaseManager.FindEntityValuesDictionary("FemalePlayer", throwIfNotFound: true);
					break;
				default:
					throw new InvalidOperationException("Unknown player class.");
				}
				value = ContentManager.Get<Model>(valuesDictionary.GetValue<ValuesDictionary>("HumanModel").GetValue<string>("ModelName"));
				m_playerModels.Add(playerClass, value);
			}
			return value;
		}

		public static Model GetOuterClothingModel(PlayerClass playerClass)
		{
			if (!m_outerClothingModels.TryGetValue(playerClass, out Model value))
			{
				ValuesDictionary valuesDictionary;
				switch (playerClass)
				{
				case PlayerClass.Male:
					valuesDictionary = DatabaseManager.FindEntityValuesDictionary("MalePlayer", throwIfNotFound: true);
					break;
				case PlayerClass.Female:
					valuesDictionary = DatabaseManager.FindEntityValuesDictionary("FemalePlayer", throwIfNotFound: true);
					break;
				default:
					throw new InvalidOperationException("Unknown player class.");
				}
				value = ContentManager.Get<Model>(valuesDictionary.GetValue<ValuesDictionary>("OuterClothingModel").GetValue<string>("ModelName"));
				m_outerClothingModels.Add(playerClass, value);
			}
			return value;
		}

		public static void ValidateCharacterSkin(Stream stream)
		{
			var image = Image.Load(stream);
			if (image.Width > 256 || image.Height > 256)
			{
				throw new InvalidOperationException($"Character skin is larger than 256x256 pixels (size={image.Width}x{image.Height})");
			}
			if (!MathUtils.IsPowerOf2(image.Width) || !MathUtils.IsPowerOf2(image.Height))
			{
				throw new InvalidOperationException($"Character skin does not have power-of-two size (size={image.Width}x{image.Height})");
			}
		}
	}
}
