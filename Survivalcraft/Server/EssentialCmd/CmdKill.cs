#if NOGUI

using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdKill : AbstractProcessCmd
    {
        public override string Cmd => "kill";

        public override string Introduce => "/kill    -查看杀死玩家的指令";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;

        public override void Close()
        {
        }

        public override void Load()
        {
        }

        private void SendHelpMessage()
        {
            string message = "\n" +
                "/kill user (玩家)    -击杀玩家\n" +
                "/kill index (数字)    -击杀对应索引的玩家";
            SendMessage("kill", message);
        }

        public override void ProcessCmd()
        {
            if (m_messageDatas.Length < 3)
            {
                SendHelpMessage();
                return;
            }

            if (m_messageDatas[1] == "user")
            {
                if (GameManager.Project != null)
                {
                    var playersData = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                    foreach (var player in playersData)
                    {
                        if (player.Name == m_messageDatas[2])
                        {
                            player.ComponentPlayer.ComponentHealth.Injure(1.0f, null, true, " 被幽灵死神带走了");
                            SendMessage("kill", $"成功杀死玩家 {m_messageDatas[2]}");
                            return;
                        }
                    }
                }
                SendMessage("kill", "击杀失败");
            }
            else if (m_messageDatas[1] == "index")
            {
                int index;
                if (int.TryParse(m_messageDatas[2], out index) == false)
                {
                    SendMessage("kick", "/kill index (数字)    -击杀对应索引的玩家");
                    return;
                }
                if (GameManager.Project != null)
                {
                    var playersData = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                    if (playersData.Count > index)
                    {
                        playersData[index].ComponentPlayer.ComponentHealth.Injure(1.0f, null, true, " 被幽灵死神带走了");
                        SendMessage("kill", $"成功杀死玩家 {playersData[index].Name}");
                        return;
                    }
                }
                SendMessage("kill", "击杀失败");
                return;
            }
            else
            {
                SendHelpMessage();
            }


            // 停止服务器
        }



    }
}

#endif