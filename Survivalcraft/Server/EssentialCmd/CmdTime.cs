#if NOGUI

using Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    // 这是设置时间的指令
    public class CmdTime : AbstractProcessCmd
    {
        public override string Cmd => "time";

        public override string Introduce => "/time    -查看时间控制";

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
                "/time 1    -设置时间为黎明\n" +
                "/time 2    -设置时间为中午\n" +
                "/time 3    -设置时间为黄昏\n" +
                "/time 4    -设置时间为午夜";
            SendMessage("tp", message);
        }

        public override void ProcessCmd()
        {
            if(GameManager.Project == null)
            {
                SendMessage("time","游戏还没有开始");
                return;
            }

            var subsystemTimeOfDay = GameManager.Project.FindSubsystem<SubsystemTimeOfDay>();
            if (m_messageDatas.Length < 2)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "1")
                {
                    subsystemTimeOfDay.TimeOfDayOffset += MathUtils.Remainder(subsystemTimeOfDay.SunriseOffset - subsystemTimeOfDay.TimeOfDay, 1f);
                    SendMessage("time", "成功设置游戏时间为黎明");
                }
                else if (m_messageDatas[1] == "2")
                {
                    subsystemTimeOfDay.TimeOfDayOffset += MathUtils.Remainder(subsystemTimeOfDay.DayOffset - subsystemTimeOfDay.TimeOfDay, 1f); ;
                    SendMessage("time", "成功设置游戏时间为中午");
                }
                else if (m_messageDatas[1] == "3")
                {
                    subsystemTimeOfDay.TimeOfDayOffset += MathUtils.Remainder(subsystemTimeOfDay.SunsetOffset - subsystemTimeOfDay.TimeOfDay, 1f);
                    SendMessage("time", "成功设置游戏时间为黄昏");
                }
                else if (m_messageDatas[1] == "4")
                {
                    subsystemTimeOfDay.TimeOfDayOffset += MathUtils.Remainder(subsystemTimeOfDay.NightOffset - subsystemTimeOfDay.TimeOfDay, 1f);
                    SendMessage("time", "成功设置游戏时间为午夜");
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