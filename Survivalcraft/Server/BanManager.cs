#if NOGUI

using Engine;
using Game.NetWork;
using Newtonsoft.Json;
using SimpleJson;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{

    // 权限等级管理
    public static class BanManager
    {
        public class BanJsonClass
        {
            public List<string> BanUserList = new List<string>();
            public List<string> BanUserIpList = new List<string>();
            public List<string> BanIpList = new List<string>();
        }

        private static string BanConfigFilePath = Directory.GetCurrentDirectory() + "/Configs/BanConfig.json";

        public static BanJsonClass banJsonClass = new BanJsonClass();
        public static void Initialize()
        {
            if (Directory.Exists(Directory.GetCurrentDirectory() + "/Configs") == false)
            {
                Directory.CreateDirectory(Directory.GetCurrentDirectory() + "/Configs");
            }
            LoadBanConfig();
        }

        public static async void LoadBanConfig()
        {
            if (File.Exists(BanConfigFilePath) == false)
            {
                return;
            }
            using (StreamReader file = File.OpenText(BanConfigFilePath))
            {
                string jsonText = await file.ReadToEndAsync();
                banJsonClass = JsonConvert.DeserializeObject<BanJsonClass>(jsonText);
            }
        }

        // 传入玩家名称和IP，查看该玩家是否是封禁对象
        public static bool IsBan(string name, string ipAddress)
        {
            if(banJsonClass.BanUserIpList.Contains(name) == true)
            {
                AddIP(ipAddress);
                return true;
            }
            else if(banJsonClass.BanUserList.Contains(name) == true)
            {
                return true;
            }    
            else if(banJsonClass.BanIpList.Contains(ipAddress) == true)
            {
                return true;
            }
            return false;
        }

        public static bool IsBanIp(string ipAddress)
        {
            if (banJsonClass.BanIpList.Contains(ipAddress) == true)
            {
                return true;
            }
            return false;
        }

        public static async void SaveBanConfig()
        {
            string jsonText = JsonConvert.SerializeObject(banJsonClass);

            using (FileStream fileStream = File.Open(BanConfigFilePath, System.IO.FileMode.Create))
            {
                using (StreamWriter fileWrite = new StreamWriter(fileStream))
                {
                    await fileWrite.WriteAsync(jsonText);
                }
            }
        }

        // 玩家名字太难输入的话就用索引封禁
        public static bool AddUserIndex(int index)
        {
            if(GameManager.Project != null)
            {
                var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                if(subsystemPlayers != null)
                {
                    if(subsystemPlayers.PlayersData.Count > index)
                    {
                        return AddUser(subsystemPlayers.PlayersData[index].Name);
                    }
                }
            }
            return false;
        }

        // 玩家名字太难输入的话就用索引封禁
        public static bool AddBanIPUserIndex(int index)
        {
            if (GameManager.Project != null)
            {
                var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                if (subsystemPlayers != null)
                {
                    if (subsystemPlayers.PlayersData.Count > index)
                    {
                        return AddBanIPUser(subsystemPlayers.PlayersData[index].Name);
                    }
                }
            }
            return false;
        }

        // 通过名称封禁某个玩家，该玩家将不能进入服务器
        public static bool AddUser(string name)
        {
            if(banJsonClass.BanUserList.Contains(name) == false)
            {
                banJsonClass.BanUserList.Add(name);
                SaveBanConfig();

                if(GameManager.Project != null)
                {
                    var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    foreach(var playerData in subsystemPlayers.PlayersData)
                    {
                        if (playerData.Name == name)
                        {
                            CommonLib.Net.RemoveClient(playerData.Client, "你已被封禁");
                            break;
                        }
                    }
                }
                return true;
            }
            return false;
        }

        // 通过名称封禁某个玩家，解除某个玩家的封禁
        public static bool RemoveUser(string name)
        {
            if (banJsonClass.BanUserList.Contains(name) == true)
            {
                banJsonClass.BanUserList.Remove(name);
                SaveBanConfig();
                return true;
            }
            return false;
        }

        // 封禁某个ip，该ip将不能进入服务器
        public static bool AddIP(string ipAddress)
        {
            if(banJsonClass.BanIpList.Contains(ipAddress) == false)
            {
                banJsonClass.BanIpList.Add(ipAddress);
                SaveBanConfig();

                if (GameManager.Project != null)
                {
                    var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    foreach (var playerData in subsystemPlayers.PlayersData)
                    {
                        if (playerData.Client.Peer.EndPoint.Address.ToString() == ipAddress)
                        {
                            CommonLib.Net.RemoveClient(playerData.Client, "你已被封禁");
                        }
                    }
                }
                return true;
            }
            return false;
        }
        // 解除对应ip的封禁
        public static bool RemoveIP(string ipAddress)
        {
            if (banJsonClass.BanIpList.Contains(ipAddress) == true)
            {
                banJsonClass.BanIpList.Remove(ipAddress);
                SaveBanConfig();
                return true;
            }
            return false;
        }

        // 通过名字封禁ip，下次该名字登录的时候ip不在封禁列表内的话，会将其加入进去
        public static bool AddBanIPUser(string name)
        {
            if(banJsonClass.BanUserIpList.Contains(name) == false)
            {
                banJsonClass.BanUserIpList.Add(name);
                SaveBanConfig();
                if (GameManager.Project != null)
                {
                    var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    foreach (var playerData in subsystemPlayers.PlayersData)
                    {
                        if (playerData.Name == name)
                        {
                            AddIP(playerData.Client.Peer.EndPoint.Address.ToString());
                            break;
                        }
                    }
                }
                return true;
            }
            return false;
        }
        // 解除玩家的IP封禁，但是已经添加的IP需要手动去掉
        public static bool RemoveBanIPUser(string name)
        {
            if (banJsonClass.BanUserIpList.Contains(name) == true)
            {
                banJsonClass.BanUserIpList.Remove(name);
                SaveBanConfig();
                return true;
            }
            return false;
        }

    }
}

#endif