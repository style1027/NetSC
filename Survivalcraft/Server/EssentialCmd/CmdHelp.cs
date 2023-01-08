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
    public class CmdHelp : AbstractProcessCmd
    {
        public override string Cmd => "help";

        public override string Introduce => "/help (数字)    -查找命令帮助";

        public override int AuthLevel => 0;

        public override DisplayType Display => DisplayType.All;

        // 一页显示8条命令
        private const int pageCmdCount = 5;


        public override void ProcessCmd()
        {
            int userAuthLevel = AuthLevelManager.GetUserLevel(m_username);

            // 只有 /help 没有后面的数字，默认查找第0页指令
            int page = 0;
            if (m_messageDatas.Length > 1)
            {
                if (int.TryParse(m_messageDatas[1], out page) == false)
                {
                    page = 0;
                }
            }
            var processCmdList = CmdManager.GetProcessCmdList();
            int allPage = processCmdList.Count / pageCmdCount;
            // 选择的页数超过总命令的页数
            if (allPage < page)
            {
                SendMessage("help", "没有命令啦");
            }
            else
            {
                // 遍历并发包
                string message = "";
                for (int num = 0; num < pageCmdCount; num++)
                {
                    int index = page * pageCmdCount + num;
                    // 后面没指令了，那么就应该跳过
                    if (index >= processCmdList.Count)
                    {
                        break;
                    }
                    var processObj = processCmdList[index];
                    if (processObj.Display == DisplayType.All || (processObj.Display == DisplayType.Authority && processObj.AuthLevel <= userAuthLevel) || m_isServer == true)
                    {
                        message += "\n" + processCmdList[index].Introduce;
                    }

                }
                SendMessage($"help {page} - {allPage}", message);
            }
        }

        public override void Load()
        {
        }

        public override void Close()
        {
        }
    }
}

#endif