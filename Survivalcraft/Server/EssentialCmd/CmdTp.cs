#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdTp : AbstractProcessCmd
    {
        public override string Cmd => "tp";

        public override string Introduce => "/tp    -查看传送相关的命令帮助";

        public override int AuthLevel => 2;

        public override DisplayType Display => DisplayType.All;

        public override void Close()
        {
        }

        public override void Load()
        {
        }

        private void SendHelpMessage()
        {
            string message = "\n" +
                "/tp to (玩家)    -传送到该玩家的位置上\n" +
                "/tp to (玩家1) (玩家2)    -将玩家1传送到玩家2的位置\n" +
                "/tp to (x) (y) (x)    -传送至对应的位置\n" +
                "/tp to (玩家) (x) (y) (z)    -传送玩家到对应的位置\n" +
                "/tp replace (玩家1) (玩家2)    -玩家1和玩家2替换位置";
            SendMessage("tp",message);
        }

        public override void ProcessCmd()
        {
            if(m_messageDatas.Length <= 1)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "to")
                {

                }
                else if (m_messageDatas[1] == "replace")
                {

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