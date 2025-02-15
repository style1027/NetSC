#if NOGUI

using Engine;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public static class LimitCore
    {
        public class LimitData
        { 
            public int WaterLength { get; set; }
            public int MagmaLength { get; set; }
            public bool LimitBlockBreak { get; set; }
            public bool LimitExplode { get; set; }
            public bool LimitView { get; set; }
            public int LimitViewLength { get; set; }

            public LimitData()
            {
                WaterLength = WaterBlock.WaterMaxLevel;
                MagmaLength = MagmaBlock.MagmaMaxLevel;
                LimitBlockBreak = true;
                LimitExplode = false;
                LimitView = false;
                LimitViewLength = 4;        // 4 * 16 = 64 视野， 再 x2 就是128 个方块
            }
        }


        public const string Version = "1.0.0";
        private static string ConfigFilePath = Directory.GetCurrentDirectory() + "/Plugins/Limit.json";
        public static LimitData DataDictionary = new LimitData();

        private static bool IsLimit = false;
        public static int[] blockLevel = new int[1024];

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
                try
                {
                    DataDictionary = JsonConvert.DeserializeObject<LimitData>(jsonText);
                }
                catch
                {
                    Log.Error("限制插件数据格式化错误，请重新进行设置即可");
                }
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

        public static void Load()
        {
            StartLimit();
            SetWaterRange(DataDictionary.WaterLength);
            SetMagmaRange(DataDictionary.MagmaLength);
        }

        public static void StartLimit()
        {
            if (DataDictionary.LimitBlockBreak == true && IsLimit == false)
            {
                IsLimit = true;
                blockLevel[3]  = BlocksManager.m_blocks[3].RequiredToolLevel;
                blockLevel[5]  = BlocksManager.m_blocks[5].RequiredToolLevel;
                blockLevel[7]  = BlocksManager.m_blocks[7].RequiredToolLevel;
                blockLevel[67] = BlocksManager.m_blocks[67].RequiredToolLevel;
                BlocksManager.m_blocks[3].RequiredToolLevel = 1;
                BlocksManager.m_blocks[5].RequiredToolLevel = 1;
                BlocksManager.m_blocks[7].RequiredToolLevel = 1;
                BlocksManager.m_blocks[67].RequiredToolLevel = 1;
                Log.Information("开启方块限制");
            }
        }

        public static void StopLimit()
        {
            if (IsLimit == true)
            {
                IsLimit = false;
                BlocksManager.m_blocks[3].RequiredToolLevel  = blockLevel[3] ;
                BlocksManager.m_blocks[5].RequiredToolLevel  = blockLevel[5] ;
                BlocksManager.m_blocks[7].RequiredToolLevel  = blockLevel[7] ;
                BlocksManager.m_blocks[67].RequiredToolLevel = blockLevel[67];
                Log.Information("关闭方块限制");
            }
        }

        public static void SetWaterRange(int length)
        {
            DataDictionary.WaterLength = length;
            WaterBlock waterBlock = BlocksManager.m_blocks[18] as WaterBlock;
            waterBlock.MaxLevel = length;
        }

        public static void SetMagmaRange(int length)
        {
            DataDictionary.MagmaLength = length;
            MagmaBlock magmaBlock = BlocksManager.m_blocks[92] as MagmaBlock;
            magmaBlock.MaxLevel = length;
        }


    }
}

#endif