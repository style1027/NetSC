#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdPlayer : AbstractProcessCmd
    {
        public override string Cmd => "player";

        // public override string Introduce => "/player    -查看玩家相关的命令帮助";

        public override string Introduce => "/player list (数字)    -查看玩家列表";
        public override int AuthLevel => 0;

        public override DisplayType Display => DisplayType.All;
        // 一页显示8条数据
        private const int pageCount = 8;

        private void SendHelpMessage()
        {
            string message = "/player list (数字)    -查看玩家列表";
            SendMessage("player", message);
        }

        public override void ProcessCmd()
        {
            if (m_messageDatas.Length < 3)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "list")
                {
                    if(GameManager.Project != null)
                    {
                        int page;
                        if (int.TryParse(m_messageDatas[2], out page) == false)
                        {
                            page = 0;
                        }
                        var players = GameManager.Project.FindSubsystem<SubsystemPlayers>().PlayersData;
                        int allPage = players.Count / pageCount;
                        // 选择的页数超过总命令的页数
                        if (allPage < page)
                        {
                            SendMessage("auth", "没有命令啦");
                        }
                        else
                        {
                            string message = "";
                            for (int num = 0; num < pageCount; num++)
                            {
                                int index = page * pageCount + num;
                                if (index >= players.Count)
                                {
                                    break;
                                }
                                message += $"\n索引:{index} 名称:{players[index].Name}" + (string.IsNullOrEmpty(players[index].Client.CommunityAccountId) ? "" : (" 社区id:" + players[index].Client.CommunityAccountId));
                            }
                            SendMessage($"auth {page} - {allPage}", message);
                        }
                    }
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