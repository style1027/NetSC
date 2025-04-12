#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class CmdLimit : AbstractProcessCmd
    {
        public override string Cmd => "limit";

        public override string Introduce => "/limit -限制插件";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;

        private void SendHelpMessage()
        {
            string message = "\n" +
                "/limit on    -开启方块限制，不能用活塞卡出石头\n" +
                "/limit off    -关闭方块限制，能用活塞卡出石头\n" +
                "/limit water (数字)    -水流的流动范围\n" +
                "/limit magma (数字)    -岩浆的流动范围\n" +
                "/limit explode on    -允许爆炸产生\n" +
                "/limit explode off    -不允许爆炸产生\n" +
                "/limit view off    -关闭视野限制\n" +
                "/limit view on    -开启视野限制\n" +
                "/limit view (数字)    -设置视野范围，例如:4 就是 4*16=64视野";
            SendMessage("limit", message);
        }

        public override void ProcessCmd()
        {
            if(m_messageDatas.Length == 2)
            {
                if (m_messageDatas[1] == "on")
                {
                    LimitCore.DataDictionary.LimitBlockBreak = true;
                    LimitCore.StartLimit();
                    SendMessage("limit","开启方块限制");
                    return;
                }
                if(m_messageDatas[1] == "off")
                {
                    LimitCore.DataDictionary.LimitBlockBreak = false;
                    LimitCore.StopLimit();
                    SendMessage("limit", "关闭方块限制");
                    return;
                }
            }
            else if(m_messageDatas.Length >= 3)
            {
                int range = 0;
                if (m_messageDatas[1] == "water" && int.TryParse(m_messageDatas[2],out range))
                {
                    LimitCore.SetWaterRange(range);
                    SendMessage("limit",$"成功设置水流动的范围为: {range}");
                    return;
                }
                if (m_messageDatas[1] == "magma" && int.TryParse(m_messageDatas[2], out range))
                {
                    LimitCore.SetMagmaRange(range);
                    SendMessage("limit", $"成功设置岩浆流动的范围为: {range}");
                    return;
                }

                if(m_messageDatas[1] == "explode")
                {
                    if(m_messageDatas[2] == "on")
                    {
                        LimitCore.DataDictionary.LimitExplode = false;
                        SendMessage("limit","现在允许爆炸产生");
                        return;
                    }
                    if (m_messageDatas[2] == "off")
                    {
                        LimitCore.DataDictionary.LimitExplode = true;
                        SendMessage("limit", "现在不允许爆炸产生");
                        return;
                    }
                }

                if (m_messageDatas[1] == "view")
                {
                    if(m_messageDatas[2] == "on")
                    {
                        LimitCore.DataDictionary.LimitView = true;
                        SendMessage("limit", $"视野限制开启，现在限制的视野是 {LimitCore.DataDictionary.LimitViewLength * 16} 格");
                        return;
                    }
                    if(m_messageDatas[2] == "off")
                    {
                        LimitCore.DataDictionary.LimitView = false;
                        SendMessage("limit", $"视野限制关闭");
                        return;
                    }
                    if (int.TryParse(m_messageDatas[2],out range))
                    {
                        LimitCore.DataDictionary.LimitViewLength = range;
                        SendMessage("limit", $"设置限制视野为 {LimitCore.DataDictionary.LimitViewLength * 16} 格");
                        return;
                    }
                }


            }

            SendHelpMessage();
        }
    }
}

#endif
