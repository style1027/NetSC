#if NOGUI

using Game.NetWork.Packages;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;
using System.Threading;

namespace Game.Server.EssentialCmd
{
    public class CmdTest : AbstractProcessCmd
    {

        public override string Cmd => "test";

        public override string Introduce => "/test    -测试专用2";

        public override int AuthLevel => 999;

        public override DisplayType Display => DisplayType.All;

        public override void Close()
        {
        }

        public override void Load()
        {
        }

        public override void ProcessCmd()
        {
            if(m_isServer == true)
            {
                SendMessage("test","控制台不能使用哦");
                return;
            }

            SendMessage("test", "\n测试001");
            if (m_messageDatas.Length > 1)
            {
                if (m_messageDatas[1] == "1")
                {
                    var player = m_client.PlayerData.ComponentPlayer;
                    player.ComponentBody.Position = new Vector3(0, -10, 0);
                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.BodyUpdate));
                }
                else if (m_messageDatas[1] == "2")
                {
                    var player = m_client.PlayerData.ComponentPlayer;
                    Log.Information("Guid : " + player.PlayerGuid.ToString());
                    player.ComponentBody.Position = new Vector3(0, -10, 0);
                    Log.Information("Set Position");
                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player, ComponentPlayerPackage.PlayerAction.PositionSet));
                    Log.Information("Send pack");
                }
            }



        }

    }
}

#endif