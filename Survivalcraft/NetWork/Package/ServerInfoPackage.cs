using Engine;
using System;
using System.Net;
using static Game.NetPlayScreen;

namespace Game.NetWork.Packages
{
    /// <summary>
    /// 基础包模板复制
    /// </summary>
    public class ServerInfoPackage : IPackage
    {
        public byte ID => (byte)PackageType.ServerInfo;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }

        public ClientState MinNeedState => ClientState.ProjectLoaded;

        public string m_version;
        public ushort m_clientCount;
        public ushort m_maxPlayerCount;
        public GameMode m_gameMode;
        public bool m_needPasswd;
        public bool m_needLogin;
        public float m_timeOfDay;
        public bool m_requestInfo;
        public int Ping;
        public string m_modServerAddress;
        public Season Season { get; set; } // 添加季节字段
        public float TimeOfSeason { get; set; } // 添加季节进度字段
        public ServerInfoPackage() { }


        public ServerInfoPackage(bool requestInfo)
        {
            m_requestInfo = requestInfo;
            if (!m_requestInfo)
            {
                m_version = ProjectNet.Server_Version;
                m_clientCount = (ushort)CommonLib.Net.ClientCount;
                m_maxPlayerCount = ProjectNet.subsystemGameInfo.WorldSettings.MaxOnlinePlayerCount;
                m_gameMode = ProjectNet.subsystemGameInfo.WorldSettings.GameMode;
                m_needLogin = ProjectNet.subsystemGameInfo.WorldSettings.IsNeedCommunityLogin;
                m_needPasswd = (string.IsNullOrEmpty(ProjectNet.subsystemGameInfo.WorldSettings.Password) == false);
                m_timeOfDay = ProjectNet.subsystemTimeOfDay.CalculateTimeOfDay();
                m_modServerAddress = SettingsManager.ModServerAddress;
            }
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            // 处理服务器信息
            Log.Debug($"收到服务器信息  季节: {Season}, 季节进度: {TimeOfSeason}");
            if (m_requestInfo)
            {
                netNode.SendWriterFromPackage(new ServerInfoPackage(false), From.IPPoint);
            }
            else
            {
                var p = ScreensManager.FindScreen<NetPlayScreen>("NetPlay");
                var c = new Connect();
                c.state = ConnectState.Avaliable;
                c.ip = From.IPPoint.ToString();
                c.name = c.ip;
                c.gameMode = m_gameMode;
                c.HasPassword = m_needPasswd;
                c.IsNeedLoginCommunity = m_needLogin;
                c.maxCount = m_maxPlayerCount;
                c.playerCount = m_clientCount;
                c.fromBroadcast = From.IsLocalRemote;
                c.fromLocal = false;
                c.fromCommunity = false;
                c.usedTime = Ping;
                c.version = m_version;
                c.TimeOfDay = m_timeOfDay;
                c.modServerAddress = m_modServerAddress;
                if (IpToDNS.TryGetValue(c.ip, out string dns))
                {
                    c.ip = dns;
                }
                if (DNSToName.TryGetValue(c.ip, out string name))
                {
                    c.name = name;
                }
                if (p.CheckConnectExists(c, out var found))
                {
                    found.state = c.state;
                    found.ip = string.IsNullOrEmpty(dns) ? found.ip : c.ip;
                    found.name = string.IsNullOrEmpty(name) ? found.name : c.name;
                    found.gameMode = c.gameMode;
                    found.HasPassword = c.HasPassword;
                    found.IsNeedLoginCommunity = c.IsNeedLoginCommunity;
                    found.maxCount = c.maxCount;
                    found.playerCount = c.playerCount;
                    found.fromBroadcast = c.fromBroadcast;
                    found.usedTime = c.usedTime;
                    found.version = c.version;
                    found.TimeOfDay = c.TimeOfDay;
                    found.modServerAddress = m_modServerAddress;
                }
                else
                {
                    if (From.IsLocalRemote) //局域网
                    {
                        if (p.CheckSaveConnectExists(c, out Connect f))
                        {
                            ModsManager.SaveConnects.Remove(f);
                        }
                        ModsManager.SaveConnects.Add(c);
                    }
                }
                p.UpdateList();
            }
        }

        public void ReadData(PackageStreamReader reader)
        {
            m_requestInfo = reader.ReadBoolean();
            if (!m_requestInfo)
            {
                m_version = reader.ReadString();
                m_clientCount = reader.ReadUInt16();
                m_maxPlayerCount = reader.ReadUInt16();
                m_gameMode = reader.ReadEnum<GameMode>();
                m_needLogin = reader.ReadBoolean();
                m_needPasswd = reader.ReadBoolean();
                m_timeOfDay = reader.ReadSingle();

                // 如果不考虑兼容03.04版本可以删掉try-catch语句
                try
                {
                    m_modServerAddress = reader.ReadString();
                }
                catch
                {
                    m_modServerAddress = string.Empty;
                }
                Season = (Season)reader.ReadInt32(); // 读取季节
                TimeOfSeason = reader.ReadSingle(); // 读取季节进度
            }                                      
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_requestInfo);
            if (!m_requestInfo)
            {
                writer.Write(m_version);
                writer.Write(m_clientCount);
                writer.Write(m_maxPlayerCount);
                writer.WriteEnum(m_gameMode);
                writer.Write(m_needLogin);
                writer.Write(m_needPasswd);
                writer.Write(m_timeOfDay);
                writer.Write(m_modServerAddress);
                writer.Write((int)Season); // 写入季节
                writer.Write(TimeOfSeason); // 写入季节进度
            }
        }

    }
}
