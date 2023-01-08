#if NOGUI

using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdKick : AbstractProcessCmd
    {
        public override string Cmd => "kick";

        public override string Introduce => "/kick    -查看踢出玩家相关的命令";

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
                "/kick user (玩家) (原因)    -将玩家踢出服务器\n" +
                "/kick ip (玩家) (原因)    -将该ip下的玩家全部踢出服务器\n" +
                "/kick index (数字) (原因)    -将该索引的玩家踢掉";
            SendMessage("kick", message);
        }

        public override void ProcessCmd()
        {
            if (m_messageDatas.Length < 3)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "user")
                {
                    if(GameManager.Project != null)
                    {
                        var playersData = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                        foreach(var player in playersData)
                        {
                            if(player.Name == m_messageDatas[2])
                            {
                                string message = "你已被踢出服务器";
                                if (m_messageDatas.Length >= 4)
                                {
                                    message = m_messageDatas[3];
                                }
                                CommonLib.Net.RemoveClient(player.Client, message);
                                SendMessage("kick",$"成功踢出玩家 {m_messageDatas[2]}");
                                return;
                            }
                        }
                    }
                    SendMessage("kick","踢出失败");
                    return;
                }
                else if (m_messageDatas[1] == "ip")
                {
                    if (GameManager.Project != null)
                    {
                        var playersData = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                        int num = 0;
                        foreach (var player in playersData)
                        {
                            if (player.Client.Peer.EndPoint.Address.ToString() == m_messageDatas[2])
                            {
                                string message = "你已被踢出服务器";
                                if (m_messageDatas.Length >= 4)
                                {
                                    message = m_messageDatas[3];
                                }
                                CommonLib.Net.RemoveClient(player.Client, message);
                                num++;
                            }
                        }
                        SendMessage("kick", $"成功 {num} 个玩家");
                        return;
                    }
                    SendMessage("kick", "踢出失败");
                    return;
                }
                else if (m_messageDatas[1] == "index")
                {
                    int index;
                    if (int.TryParse(m_messageDatas[2], out index) == false)
                    {
                        SendMessage("kick", "/kick index (数字) (原因)    -将该索引的玩家踢掉");
                        return;
                    }
                    if (GameManager.Project != null)
                    {
                        var playersData = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                        if(playersData.Count > index)
                        {
                            string message = "你已被踢出服务器";
                            if (m_messageDatas.Length >= 4)
                            {
                                message = m_messageDatas[3];
                            }
                            CommonLib.Net.RemoveClient(playersData[index].Client, message);
                            SendMessage("kick", $"成功踢出玩家 {playersData[index].Name}");
                            return;
                        }
                    }
                    SendMessage("kick", "踢出失败");
                    return;
                }    
                else
                {
                    SendHelpMessage();
                }

            }
        }


    }
}

#endif