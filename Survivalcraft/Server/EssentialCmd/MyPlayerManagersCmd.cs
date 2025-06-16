#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using Engine;
using Game;
using Game.NetWork;
using Game.NetWork.Packages;
using Game.Server;
using GameEntitySystem;

namespace Game.Plugin.MyPlayerManager
{
    public class MyPlayerManagersCmd : AbstractProcessCmd
    {
        public override string Cmd => "mpm";

        public override string Introduce => "/mpm    -查看玩家管理系统指令[PseEssPlugin]";

        public override int AuthLevel => 100;

        public override DisplayType Display => (DisplayType)0;

        public void SendMsgPack(ComponentPlayer componentPlayer, string text)
        {
            MessagePackage val = new MessagePackage((string)null, text, (byte)0, (List<byte>)null);
            val.To = componentPlayer.PlayerData.Client;
            CommonLib.Net.QueuePackage((IPackage)(object)val);
        }

        private void OpenCreativeModeForPlayer(string playerName)
        {
            Log.Information($"OpenCreativeModeForPlayer: 开始处理玩家 {playerName}");

            SubsystemPlayers val = GameManager.Project.FindSubsystem<SubsystemPlayers>();
            var playerData = val.PlayersData.FirstOrDefault(pd => pd.Name == playerName);
            if (playerData == null)
            {
                Log.Error($"OpenCreativeModeForPlayer: 玩家 {playerName} 不存在");
                SendMsgPack(base.m_client.PlayerData.ComponentPlayer, $"<c=red>错误</c>: 玩家 {playerName} 不存在");
                return;
            }

            var client = playerData.Client;
            if (client == null || client.State != ClientState.Playing)
            {
                Log.Error($"OpenCreativeModeForPlayer: 玩家 {playerName} 不在线");
                SendMsgPack(base.m_client.PlayerData.ComponentPlayer, $"<c=red>错误</c>: 玩家 {playerName} 不在线");
                return;
            }

            Log.Information($"OpenCreativeModeForPlayer: 发送 OpenCreativeModePackage 到玩家 {playerName}，客户端 GUID: {client.GUID}");
            var package = new OpenCreativeModePackage("open", client.GUID);
            CommonLib.Net.QueuePackage(package);
            SendMsgPack(base.m_client.PlayerData.ComponentPlayer, $"已为玩家 {playerName} 打开创造模式界面");
        }

        public override void ProcessCmd()
        {
            if (GameManager.Project == null)
            {
                SendMsgPack(base.m_client.PlayerData.ComponentPlayer, "你需要先开始游戏");
                return;
            }

            if (base.m_messageDatas.Length == 3 && base.m_messageDatas[1].ToLower() == "creative")
            {
                string playerName = base.m_messageDatas[2];
                OpenCreativeModeForPlayer(playerName);
            }
            else
            {
                SendMsgPack(base.m_client.PlayerData.ComponentPlayer, "无效的指令格式。使用方法：/mpm creative <玩家名字>");
            }
        }
    }
}

#endif
