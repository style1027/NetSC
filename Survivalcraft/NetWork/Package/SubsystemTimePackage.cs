using System;
using System.Collections.Generic;
using Engine;
using Game.Server;

namespace Game.NetWork.Packages
{
    public class SubsystemTimePackage : IPackage
    {
        public byte ID => (byte)PackageType.SubsystemTime;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.Playing;
        public double m_time;
        public double m_timeOfDayOffset;

        public SubsystemTimePackage()
        {
        }

        public SubsystemTimePackage(double TotalElapsedGameTime, double TimeOfDayOffset)
        {
            m_time = TotalElapsedGameTime;
            m_timeOfDayOffset = TimeOfDayOffset;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(m_time);
            writer.Write(m_timeOfDayOffset);
        }

        public void ReadData(PackageStreamReader reader)
        {
            m_time = reader.ReadDouble();
            m_timeOfDayOffset = reader.ReadDouble();
        }

        // 用于记录玩家在创造模式下修改时间的次数和时间
        private static Dictionary<string, (int Count, DateTime LastTime)> creativeTimeRecords = new Dictionary<string, (int Count, DateTime LastTime)>();

        private static void SendKickMessage(PlayerData playerData, string reason)
        {
            var message = new MessagePackage(
                "kick",
                $"你因{reason}被踢出服务器！",
                0,
                null);
            message.To = playerData.Client;
            CommonLib.Net.QueuePackage(message);
        }

        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            var subsystemGameInfo = projectNet.FindSubsystem<SubsystemGameInfo>();
            var client = From;

            if (client == null || client.PlayerData == null || client.Peer == null)
            {
                Log.Warning("尝试修改时间的玩家数据无效");
                return;
            }

            bool isAdmin = client.PlayerData.ServerManager;
            bool isCreative = subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative;

            // 判断是否允许执行时间修改逻辑
            bool allowExecution = isCreative || !isServer || isAdmin;

            if (allowExecution)
            {
                if (isCreative && !isAdmin)
                {
                    // 获取玩家唯一标识
                    string playerName = client.PlayerData.Name;
                    DateTime currentTime = DateTime.Now;

                    if (creativeTimeRecords.ContainsKey(playerName))
                    {
                        var record = creativeTimeRecords[playerName];
                        TimeSpan timeSpan = currentTime - record.LastTime; // 计算时间差
                        if (timeSpan.TotalSeconds < 300) // 5分钟内
                        {
                            if (record.Count >= 3)
                            {
                                Log.Information($"{playerName} 在创造模式下超过限制次数修改时间 (已阻止并踢出)");

                                // 发送踢出消息给该玩家
                                SendKickMessage(client.PlayerData, "在创造模式下超过限制次数修改时间");

                                // 通知所有玩家
                                SerNotificationHelper.SendToAllPlayers($"玩家 {playerName} 因在创造模式下超过限制次数修改时间已被踢出服务器");

                                // 实际踢出玩家
                                client.Peer.Disconnect();
                                return;
                            }
                            else
                            {
                                creativeTimeRecords[playerName] = (record.Count + 1, currentTime);
                            }
                        }
                        else
                        {
                            creativeTimeRecords[playerName] = (1, currentTime);
                        }
                    }
                    else
                    {
                        creativeTimeRecords[playerName] = (1, currentTime);
                    }
                }

                // 执行时间修改逻辑
                subsystemGameInfo.TotalElapsedGameTime = m_time;
                subsystemGameInfo.TimeOfDay.TimeOfDayOffset = m_timeOfDayOffset;

                // 记录管理员操作日志
                if (isAdmin && !isCreative && isServer)
                {
                    Log.Information($"[管理员操作] {client.PlayerData.Name} 在非创造模式修改时间");
                }
            }
            else if (isServer)
            {
                var playerName = client.PlayerData.Name;
                Log.Information($"{playerName} 试图在非创造模式修改时间 (已阻止并踢出)");

                // 发送踢出消息给该玩家
                SendKickMessage(client.PlayerData, "非法修改时间");

                // 通知所有玩家
                SerNotificationHelper.SendToAllPlayers($"玩家 {playerName} 因非法修改时间已被踢出服务器");

                // 实际踢出玩家
                client.Peer.Disconnect();
            }
        }
    }
}
