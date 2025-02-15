/* 改用外部插件实现
#if NOGUI

using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public static class PasswordCore
    {

        public class PasswordData
        {
            public bool IsUse { get; set; }
            public string DefaultPassword { get; set; }
            public Dictionary<string, string> PlayerPassword { get; set; }
            public PasswordData()
            {
                IsUse = false;
                DefaultPassword = "123456";
                PlayerPassword = new Dictionary<string, string>();
            }
        }

        public const string Version = "1.0.0";
        private static string ConfigFilePath = Directory.GetCurrentDirectory() + "/Plugins/Password.json";
        public static PasswordData DataDictionary = new PasswordData();

        public static void Initialize()
        {
            if (Directory.Exists(Directory.GetCurrentDirectory() + "/Plugins") == false)
            {
                Directory.CreateDirectory(Directory.GetCurrentDirectory() + "/Plugins");
            }
            LoadConfig();
        }

        public static void LoadConfig()
        {
            if (File.Exists(ConfigFilePath) == false)
            {
                return;
            }
            using (StreamReader file = File.OpenText(ConfigFilePath))
            {
                string jsonText = file.ReadToEnd();
                DataDictionary = JsonConvert.DeserializeObject<PasswordData>(jsonText);
            }
        }

        public static void SaveConfig()
        {
            string jsonText = JsonConvert.SerializeObject(DataDictionary);

            using (FileStream fileStream = File.Open(ConfigFilePath, System.IO.FileMode.Create))
            {
                using (StreamWriter fileWrite = new StreamWriter(fileStream))
                {
                    fileWrite.Write(jsonText);
                }
            }
        }

        public static string GetPassword(string username)
        {
            if (DataDictionary.PlayerPassword.ContainsKey(username) == true)
            {
                return DataDictionary.PlayerPassword[username];
            }
            return DataDictionary.DefaultPassword;
        }

        public static void SetPassword(string username, string password)
        {
            DataDictionary.PlayerPassword[username] = password;
        }

        public static bool IsUse
        {
            get
            {
                return DataDictionary.IsUse;
            }
            set
            {
                DataDictionary.IsUse = value;
            }
        }

        public static string DefaultPassword
        {
            get
            {
                return DataDictionary.DefaultPassword;
            }
            set
            {
                DataDictionary.DefaultPassword = value;
            }
        }

    }
}

#endif
*/