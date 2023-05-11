#if NOGUI

using Engine;
using Game.NetWork;
using Newtonsoft.Json;
using SimpleJson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    // 权限等级管理
    public static class AuthLevelManager
    {
        private static string ConfigPath => Storage.GetSystemPath("app:/Configs");

        private static string LevelConfigFilePath => ConfigPath + "/LevelConfig.json";

        public static Dictionary<string,int> UserLevelDictionary = new Dictionary<string, int>();
        public static void Initialize()
        {
            if(Directory.Exists(ConfigPath) == false)
            {
                Directory.CreateDirectory(ConfigPath);
            }
            LoadLevelConfig();
        }

        public static void LoadLevelConfig()
        {
            if(File.Exists(LevelConfigFilePath) == false)
            {
                return;
            }
            using (StreamReader file = File.OpenText(LevelConfigFilePath))
            {
                string jsonText = file.ReadToEnd();
                UserLevelDictionary = JsonConvert.DeserializeObject<Dictionary<string,int>>(jsonText);
            }
        }

        public static void SaveLevelConfig()
        {
            string jsonText = JsonConvert.SerializeObject(UserLevelDictionary);

            using (FileStream fileStream = File.Open(LevelConfigFilePath, System.IO.FileMode.Create))
            {
                using (StreamWriter fileWrite = new StreamWriter(fileStream))
                {
                    fileWrite.Write(jsonText);
                }
            }
        }

        public static void SetUserLevel(string id, int level)
        {
            UserLevelDictionary[id] = level;
            // SaveLevelConfig();
        }

        public static int GetUserLevel(Client client)
        {
            if (client == null) return -1;
            string id = client.CommunityAccountId;
            if(string.IsNullOrEmpty(id)) return -1;
            if (!UserLevelDictionary.TryGetValue(id, out int level))
            {
                UserLevelDictionary[id] = 0;
                level = 0;
            }
            if(level == 0 && client.PlayerData.ServerManager)
            {
                level = 10000; //如果为服管理，默认10000
            }
            // SaveLevelConfig();
            return level;
        }

        public static int GetUserLevel(string id)
        {
            if (!UserLevelDictionary.TryGetValue(id, out int level))
            {
                UserLevelDictionary[id] = 0;
                level = 0;
            }
            // SaveLevelConfig();
            return level;
        }
    }
}

#endif