using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Engine;
using Game.Server;

namespace Game.NetWork.Packages
{
    public class SubsystemSkyPackage : IPackage
    {

        public byte ID => (byte)PackageType.SubsystemSky;
        public Client To { get; set; }
        public Client Except { get; set; }
        public Client From { get; set; }
        public ClientState MinNeedState => ClientState.Playing;
        public Vector3 LightningStrikePosition;
        public Vector3 m_direction;
        public bool isRequest;

        public SubsystemSkyPackage()
        {

        }
        public SubsystemSkyPackage(Vector3 position)
        {
            LightningStrikePosition = position;
        }
        public SubsystemSkyPackage(Vector3 position,Vector3 direction)
        {
            LightningStrikePosition = position;
            m_direction = direction;
            isRequest = true;
        }

        public void WriteData(PackageStreamWriter writer)
        {
            writer.Write(LightningStrikePosition);
            writer.Write(isRequest);
            writer.Write(m_direction);
        }
        public void ReadData(PackageStreamReader reader)
        {
            LightningStrikePosition = reader.ReadVector3();
            isRequest = reader.ReadBoolean();
            m_direction = reader.ReadVector3();
        }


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
        // 用于记录玩家在创造模式下使用闪电功能的次数和时间
        private static Dictionary<string, (int Count, DateTime LastTime)> creativeLightningRecords = new Dictionary<string, (int Count, DateTime LastTime)>();
        public void Handle(ProjectNet projectNet, NetNode netNode, bool isServer)
        {
            // 获取必要子系统
            var subsystemGameInfo = projectNet.FindSubsystem<SubsystemGameInfo>();
            var subsystemWeather = projectNet.FindSubsystem<SubsystemWeather>();
            var subsystemSky = projectNet.FindSubsystem<SubsystemSky>();

            // 获取客户端信息
            var client = From;
            if (client == null || client.PlayerData == null || client.Peer == null)
            {
                Log.Warning("尝试触发闪电的玩家数据无效");
                return;
            }

            bool isAdmin = client.PlayerData.ServerManager;
            bool isCreative = subsystemGameInfo.WorldSettings.GameMode == GameMode.Creative;

            // 判断是否允许执行闪电逻辑
            bool allowExecution = isCreative || !isServer || isAdmin;

            if (allowExecution)
            {
                if (isCreative && !isAdmin)
                {
                    // 获取玩家唯一标识
                    string playerName = client.PlayerData.Name;
                    DateTime currentTime = DateTime.Now;

                    if (creativeLightningRecords.ContainsKey(playerName))
                    {
                        var record = creativeLightningRecords[playerName];
                        TimeSpan timeSpan = currentTime - record.LastTime; // 计算时间差
                        if (timeSpan.TotalSeconds < 300) // 5分钟内
                        {
                            if (record.Count >= 3)
                            {
                                Log.Information($"{playerName} 在创造模式下超过限制次数使用闪电功能 (已阻止并踢出)");

                                // 发送踢出消息给该玩家
                                SendKickMessage(client.PlayerData, "在创造模式下超过限制次数使用闪电功能");

                                // 通知所有玩家
                                SerNotificationHelper.SendToAllPlayers($"玩家 {playerName} 因在创造模式下超过限制次数使用闪电功能已被踢出服务器");

                                // 实际踢出玩家
                                client.Peer.Disconnect();
                                return;
                            }
                            else
                            {
                                creativeLightningRecords[playerName] = (record.Count + 1, currentTime);
                            }
                        }
                        else
                        {
                            creativeLightningRecords[playerName] = (1, currentTime);
                        }
                    }
                    else
                    {
                        creativeLightningRecords[playerName] = (1, currentTime);
                    }
                }

                // 执行闪电逻辑
                if (isRequest)
                {
                    subsystemWeather.ManualLightingStrike(LightningStrikePosition, m_direction);
                    subsystemSky.MakeLightningStrike(LightningStrikePosition);
                }
                else
                {
                    subsystemSky.NetMakeLightingStrike(LightningStrikePosition);
                }

                // 记录管理员操作日志
                if (isAdmin && !isCreative && isServer)
                {
                    Log.Information($"[管理员操作] {client.PlayerData.Name} 在非创造模式使用闪电");
                }
            }
            else if (isServer)
            {
                var playerName = client.PlayerData.Name;
                Log.Information($"{playerName} 试图在非创造模式使用闪电 (已阻止并踢出)");

                // 发送踢出消息给该玩家
                SendKickMessage(client.PlayerData, "非法使用闪电功能");

                // 通知所有玩家
                SerNotificationHelper.SendToAllPlayers($"玩家 {playerName} 因非法使用闪电功能已被踢出服务器");

                // 实际踢出玩家
                client.Peer.Disconnect();
            }
        }



    }
}
