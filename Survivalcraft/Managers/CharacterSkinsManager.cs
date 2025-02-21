using Engine;
using Engine.Graphics;
using Engine.Media;
using System;
using System.Collections.Generic;
using System.IO;
using TemplatesDatabase;
using Game.NetWork;
namespace Game;

public static class CharacterSkinsManager
{

    public class NetCharacterSkin
    {
        public Dictionary<string, Image> Cache = new Dictionary<string, Image>();
    }

    public static List<string> m_characterSkinNames = new List<string>();

    public static Dictionary<PlayerClass, Model> m_playerModels = new Dictionary<PlayerClass, Model>();

    public static Dictionary<PlayerClass, Model> m_outerClothingModels = new Dictionary<PlayerClass, Model>();
    
    public static ReadOnlyList<string> CharacterSkinsNames => new ReadOnlyList<string>(m_characterSkinNames);

    public static event Action<string> CharacterSkinDeleted;

    public static List<string> waitReplyList = new List<string>();

    public static void Initialize()
    {
        Storage.CreateDirectory(ModsManager.CharacterSkinsDirectoryName);
    }
    /// <summary>
    /// 是否为Pak资源
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static bool IsBuiltIn(string name)
    {
        return name.StartsWith("$");
    }
    /// <summary>
    /// 是否具有皮肤资源
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public static bool HasSkinRes(string name)
    {
        if (IsBuiltIn(name)) return true;
        else if (GetFileName(name, out string filename)) return true;
        return false;
    }
    /// <summary>
    /// 保存bytes皮肤数据为文件
    /// </summary>
    /// <param name="name"></param>
    /// <param name="skinData"></param>
    public static void SaveSkinToFile(string name, byte[] skinData)
    {
        string path = Path.Combine(ModsManager.CharacterSkinsDirectoryName, name);
        using (Stream s = Storage.OpenFile(path, OpenFileMode.CreateOrOpen))
        {
            s.Write(skinData, 0, skinData.Length);
        }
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
    /// 获取Storage中的皮肤文件路径
    /// </summary>
    /// <param name="name"></param>
    /// <param name="filename"></param>
    /// <returns>皮肤文件的绝对路径</returns>
    public static bool GetFileName(string name, out string filename)
    {
        filename = null;
        if (IsBuiltIn(name))
        {
            return false;
        }
        if (string.IsNullOrEmpty(name)) return false;
        filename = Storage.CombinePaths(ModsManager.CharacterSkinsDirectoryName, name);
        if (Storage.FileExists(filename))
        {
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
    /// <summary>
    /// 根据名称返回皮肤的Image资源
    /// </summary>
    /// <param name="name"></param>
    /// <param name="image"></param>
    /// <returns></returns>
    public static bool GetChatacterSkinImage(string name, out Texture2D image)
    {
        image = null;
        try
        {
            if (GetFileName(name, out string fileName))
            {//在Storage里面
                if (Storage.FileExists(fileName))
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
            {//在Pak里面
                image = ContentManager.Get<Texture2D>("Textures/Creatures/Human" + name.Substring(1).Replace(" ", ""));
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
        GetChatacterSkinImage(name, out Texture2D image);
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
        GetFileName(name, out string fileName);
        using (Stream destination = Storage.OpenFile(fileName, OpenFileMode.Create))
        {
            stream.CopyTo(destination);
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
        foreach (string item in Storage.ListFileNames(ModsManager.CharacterSkinsDirectoryName))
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
        if (image.Width > 1024 || image.Height > 1024)
        {
            throw new InvalidOperationException($"Character skin is larger than 1024x1024 pixels (size={image.Width}x{image.Height})");
        }
        if (!MathUtils.IsPowerOf2(image.Width) || !MathUtils.IsPowerOf2(image.Height))
        {
            throw new InvalidOperationException($"Character skin does not have power-of-two size (size={image.Width}x{image.Height})");
        }
    }
}
