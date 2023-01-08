#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdClear : AbstractProcessCmd
    {
        public override string Cmd => "clear";

        public override string Introduce => "/clear    -查看清理相关的命令帮助";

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
                "/clear item    -清除所有掉落物\n" +
                "/clear animal    -清除所有动物";
/*                +
                "/clear user (玩家)    -清除某个玩家的数据" +
                "/clear allusers    -清除所有的玩家数据" +
                "/clear entity (实体名称)    -清除对应名称的所有实体";*/
            SendMessage("clear", message);
        }

        public override void ProcessCmd()
        {
            if (m_messageDatas.Length <= 1)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "item")
                {
                    int num = 0;
                    foreach (Pickable item in GameManager.Project.FindSubsystem<SubsystemPickables>(true).Pickables)
                    {
                        item.Count = 0;
                        item.ToRemove = true;
                        num++;
                    }
                    SendMessage("clear",$"清理了{num}个掉落物品");
                }
                else if (m_messageDatas[1] == "animal")
                {
                    int num = 0;
                    foreach (ComponentCreature current in GameManager.Project.FindSubsystem<SubsystemCreatureSpawn>(true).Creatures)
                    {
                        if ((current is ComponentPlayer) == false)
                        {
                            current.ComponentSpawn.Despawn();
                            num++;
                        }
                    }
                    SendMessage("clear",$"清理了{num}只动物");
                }
                else if (m_messageDatas[1] == "user")
                {
                    SendMessage("clear'", "该功能还没完善");
                }
                else if (m_messageDatas[1] == "allusers")
                {
                    SendMessage("clear'", "该功能还没完善");
                }
                else if (m_messageDatas[1] == "entity")
                {
                    SendMessage("clear'", "该功能还没完善");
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