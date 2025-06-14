
using System;
using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using Game.Server;
namespace Game.Server
{
    public static class SerNotificationHelper
    {
        /// <summary>
        /// 向所有在线玩家发送系统消息
        /// </summary>
        /// <param name="message">要发送的消息内容</param>
        public static void SendToAllPlayers(string message)
        {
            try
            {
                // 1. 获取玩家子系统
                var playersSubsystem = GameManager.Project?.FindSubsystem<SubsystemPlayers>();
                if (playersSubsystem == null)
                {
                    Log.Error("[通知系统] 无法获取玩家子系统");
                    return;
                }

                // 2. 遍历所有玩家
                foreach (PlayerData player in playersSubsystem.PlayersData)
                {
                    var component = player.ComponentPlayer;
                    if (component?.PlayerData?.Client != null)
                    {
                        // 3. 创建消息包
                        // File: NotificationHelper.cs
                        var msg = new MessagePackage(
                            playerName: null,     // 发送者为系统（null表示系统消息）
                            Message: message,     // 消息内容
                            type: 0,              // 消息类型（0=系统消息）
                            toClients: null       // null表示发送给所有客户端
                        );

                        // 4. 设置接收客户端并发送
                        msg.To = component.PlayerData.Client;
                        CommonLib.Net.QueuePackage(msg);
                    }
                }

                Log.Information($"[通知系统] 已发送全局消息: {message}");
            }
            catch (Exception ex)
            {
                Log.Error($"[通知系统] 消息发送失败: {ex}");
            }
        }
    }
}
