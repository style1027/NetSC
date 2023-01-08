#if NOGUI

using Game.NetWork;
using Game.NetWork.Packages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdAuth : AbstractProcessCmd
    {
        public CmdAuth() { }
        public override string Cmd => "auth";

        public override string Introduce => "/auth help    -查看权限相关命令帮助";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;       // 权限够了才能查看

        // 一页显示8条数据
        private const int pageCmdCount = 8;

        public override void Close()
        {
        }

        public override void Load()
        {
        }
        
        private void SendHelpMessage()
        {
            string message = "\n" +
                "/auth set (玩家) (数字)    -设置玩家权限等级\n" +
                "/auth get (玩家)    -查看玩家权限等级\n" +
                "/auth iset (数字) (数字)    -设置对应索引玩家权限等级\n" +
                "/auth iget (数字)    -查看对应索引玩家权限等级";
            SendMessage("auth",message);
        }

        public override void ProcessCmd()
        {
            if(m_messageDatas.Length < 3)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "set")
                {
                    if (m_messageDatas.Length < 4)
                    {
                        SendMessage("auth", "/auth set (玩家) (数字)    -设置玩家权限等级");
                        return;
                    }
                    int level;
                    if (int.TryParse(m_messageDatas[3], out level) == false)
                    {
                        SendMessage("auth", "/auth set (玩家) (数字)    -设置玩家权限等级");
                        return;
                    }
                    AuthLevelManager.SetUserLevel(m_messageDatas[2], level);
                    SendMessage("auth", $"成功设置玩家 {m_messageDatas[2]} 的权限等级为 {level}");
                }
                else if (m_messageDatas[1] == "get")
                {
                    int level = AuthLevelManager.GetUserLevel(m_messageDatas[2]);
                    SendMessage("auth",$"玩家 {m_messageDatas[2]} 的权限等级为 :{level}");
                }
                else if (m_messageDatas[1] == "iset")
                {
                    if (m_messageDatas.Length < 4)
                    {
                        SendMessage("auth", "/auth iset (数字) (数字)   -设置对应索引玩家权限等级");
                        return;
                    }
                    int index, level;
                    if (int.TryParse(m_messageDatas[2], out index) == false || int.TryParse(m_messageDatas[3], out level) == false)
                    {
                        SendMessage("auth", "/auth iset (数字) (数字)    -设置玩家权限等级");
                        return;
                    }
                    if (GameManager.Project != null)
                    {
                        var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                        if (subsystemPlayers != null)
                        {
                            if (subsystemPlayers.PlayersData.Count > index)
                            {
                                string playerName = subsystemPlayers.PlayersData[index].Name;
                                AuthLevelManager.SetUserLevel(playerName, level);
                                SendMessage("auth", $"成功设置玩家 {playerName} 的权限等级为 {level}");
                                return;
                            }
                        }
                    }
                    SendMessage("auth", "设置失败");
                }


                else if (m_messageDatas[1] == "iget")
                {
                    int index;
                    if (int.TryParse(m_messageDatas[2], out index) == false)
                    {
                        SendMessage("auth", "/auth iget (数字)    -查看对应索引玩家权限等级");
                        return;
                    }
                    if (GameManager.Project != null)
                    {
                        var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();
                        if (subsystemPlayers != null)
                        {
                            if (subsystemPlayers.PlayersData.Count > index)
                            {
                                string playerName = subsystemPlayers.PlayersData[index].Name;
                                int level = AuthLevelManager.GetUserLevel(playerName);
                                SendMessage("auth", $"玩家 {playerName} 的权限等级为 :{level}");
                                return;
                            }
                        }
                    }
                    SendMessage("auth", "获取失败");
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