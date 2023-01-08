#if NOGUI

using Engine;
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
        private static string LevelConfigFilePath = Directory.GetCurrentDirectory() + "/Configs/LevelConfig.json";


        public static Dictionary<string,int> UserLevelDictionary= new Dictionary<string, int>();
        public static void Initialize()
        {
            if(Directory.Exists(Directory.GetCurrentDirectory()+"/Configs") == false)
            {
                Directory.CreateDirectory(Directory.GetCurrentDirectory() + "/Configs");
            }
            LoadLevelConfig();
        }

        public static async void LoadLevelConfig()
        {
            if(File.Exists(LevelConfigFilePath) == false)
            {
                return;
            }
            using (StreamReader file = File.OpenText(LevelConfigFilePath))
            {
                string jsonText = await file.ReadToEndAsync();
                UserLevelDictionary = JsonConvert.DeserializeObject<Dictionary<string,int>>(jsonText);
            }
        }

        public static async void SaveLevelConfig()
        {
            string jsonText = JsonConvert.SerializeObject(UserLevelDictionary);

            using (FileStream fileStream = File.Open(LevelConfigFilePath, System.IO.FileMode.Create))
            {
                using (StreamWriter fileWrite = new StreamWriter(fileStream))
                {
                    await fileWrite.WriteAsync(jsonText);
                }
            }
        }

        public static void SetUserLevel(string username, int level)
        {
            UserLevelDictionary[username] = level;
            SaveLevelConfig();
        }

        public static int GetUserLevel(string username)
        {
            if (UserLevelDictionary.ContainsKey(username) == true)
            {
                return UserLevelDictionary[username];
            }
            UserLevelDictionary[username] = 0;
            SaveLevelConfig();
            return 0;
        }
     }
}

#endif