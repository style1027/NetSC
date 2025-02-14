#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using LiteNetLib;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class BanUserPlugin : ServerPlugin, IBanEventHandle
    {
        public class BanJsonClass
        {
            public List<string> BanUserList = new List<string>(); //记录用户id
            public List<string> BanUserIpList = new List<string>(); //记录用户id
            public List<string> BanIpList = new List<string>(); //记录用户ip
        }

        public static BanJsonClass banJsonClass = new BanJsonClass();

        private static string ConfigPath => Storage.GetSystemPath("app:/Configs");

        private static string BanConfigFilePath => ConfigPath  + "/BanConfig.json";

        public override int Version => 10000;

        public override string Name => "用户封禁管理插件";

        public byte FirstLevel => 0;

        public bool IsBan(string nickname, string id, string paw, string ip, NetNode netNode, Client client, out bool UseExPaw)
        {
            bool ban = IsBan(id, ip);
            if (ban)
            {
                if(netNode != null)
                {
                    netNode.SendWriterFromPackage(new ConnectionRejectPackage("不好意思，你已经被封号了"), client.Request, true);
                    Log.Information($"玩家 {nickname} 在封禁列表里面，拒绝其连接请求");
                }
                else
                {
                    //客户端验证
                    CommonLib.Net.RemoveClientImmediate(client, "你被禁止加入该服务器");
                }
            }
            UseExPaw = false;
            return ban;
        }

        public bool IsBanIp(string ip, NetNode netNode, ConnectionRequest request)
        {
            bool ban = IsBanIp(ip);
            if (ban)
            {
                netNode.SendWriterFromPackage(new ConnectionRejectPackage($"不好意思，你已经被封号了"), request, true);
                Log.Information($"ip {request.RemoteEndPoint.Address} 在封禁列表里面，拒绝其连接请求");
            }
            return ban;
        }

        // 传入玩家名称和IP，查看该玩家是否是封禁对象
        public static bool IsBan(string id, string ipAddress)
        {
            if (banJsonClass.BanUserIpList.Contains(id) == true)
            {
                AddIP(ipAddress);
                return true;
            }
            else if (banJsonClass.BanUserList.Contains(id) == true)
            {
                return true;
            }
            else if (banJsonClass.BanIpList.Contains(ipAddress) == true)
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

        // 玩家名字太难输入的话就用索引封禁
        public static bool AddUserIndex(int index)
        {
            if (GameManager.Project != null)
            {
                var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                if (subsystemPlayers != null)
                {
                    if (subsystemPlayers.PlayersData.Count > index)
                    {
                        return AddUser(subsystemPlayers.PlayersData[index].Client.CommunityAccountId);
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
                        return AddBanIPUser(subsystemPlayers.PlayersData[index].Client.CommunityAccountId);
                    }
                }
            }
            return false;
        }

        // 通过id封禁某个玩家，该玩家将不能进入服务器
        public static bool AddUser(string id)
        {
            if (banJsonClass.BanUserList.Contains(id) == false)
            {
                banJsonClass.BanUserList.Add(id);
                // SaveBanConfig();
                if (GameManager.Project != null)
                {
                    var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    foreach (var playerData in subsystemPlayers.PlayersData)
                    {
                        if (playerData.Client.CommunityAccountId == id)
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

        // 通过id解除某个玩家的封禁
        public static bool RemoveUser(string id)
        {
            if (banJsonClass.BanUserList.Contains(id) == true)
            {
                banJsonClass.BanUserList.Remove(id);
                // SaveBanConfig();
                return true;
            }
            return false;
        }

        // 封禁某个ip，该ip将不能进入服务器
        public static bool AddIP(string ipAddress)
        {
            if (banJsonClass.BanIpList.Contains(ipAddress) == false)
            {
                banJsonClass.BanIpList.Add(ipAddress);
                // SaveBanConfig();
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
                // SaveBanConfig();
                return true;
            }
            return false;
        }

        // 通过id封禁ip，下次该用户id登录的时候ip不在封禁列表内的话，会将其加入进去
        public static bool AddBanIPUser(string id)
        {
            if (banJsonClass.BanUserIpList.Contains(id) == false)
            {
                banJsonClass.BanUserIpList.Add(id);
                // SaveBanConfig();
                if (GameManager.Project != null)
                {
                    var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                    foreach (var playerData in subsystemPlayers.PlayersData)
                    {
                        if (playerData.Client.CommunityAccountId == id)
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
        public static bool RemoveBanIPUser(string id)
        {
            if (banJsonClass.BanUserIpList.Contains(id) == true)
            {
                banJsonClass.BanUserIpList.Remove(id);
                // SaveBanConfig();
                return true;
            }
            return false;
        }

        public static void LoadBanConfig()
        {
            if (File.Exists(BanConfigFilePath) == false)
            {
                return;
            }
            using (StreamReader file = File.OpenText(BanConfigFilePath))
            {
                string jsonText = file.ReadToEnd();
                banJsonClass = JsonConvert.DeserializeObject<BanJsonClass>(jsonText);
            }
        }

        public override void Initialize()
        {
            BanEventManager.AddObject(this);
            if (Directory.Exists(ConfigPath) == false)
            {
                Directory.CreateDirectory(ConfigPath);
            }
            LoadBanConfig();
        }

        public override void Save()
        {
            string jsonText = JsonConvert.SerializeObject(banJsonClass);

            using (FileStream fileStream = File.Open(BanConfigFilePath, System.IO.FileMode.Create))
            {
                using (StreamWriter fileWrite = new StreamWriter(fileStream))
                {
                    fileWrite.Write(jsonText);
                    fileWrite.Flush();
                }
            }
        }

        public override void Load()
        {
        }
    }
}

#endif