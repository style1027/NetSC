#if NOGUI

using Game.NetWork.Packages;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine;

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
            if(GameManager.Project == null)
            {
                SendMessage("tp","你需要先开始游戏");
                return;
            }
            var subsystemPlayers = GameManager.Project.FindSubsystem<SubsystemPlayers>();

            if (m_messageDatas.Length < 3)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "to")
                {
                    switch(m_messageDatas.Length)
                    {
                        case 3:
                            if(m_isServer == true)
                            {
                                SendMessage("tp","控制台不能使用");
                                return;
                            }
                            foreach (var player in subsystemPlayers.PlayersData)
                            {
                                if (player.Name == m_messageDatas[2])
                                {
                                    var componentPlayer = m_client.PlayerData.ComponentPlayer;
                                    Vector3 position = player.ComponentPlayer.ComponentBody.Position;
                                    componentPlayer.ComponentBody.Position = position;
                                    CommonLib.Net.QueuePackage(new ComponentPlayerPackage(componentPlayer, ComponentPlayerPackage.PlayerAction.PositionSet));
                                    SendMessage("tp", $"成功传送到玩家 {m_messageDatas[2]} 的位置 {position.X},{position.Y},{position.Z}");
                                    return;
                                }
                            }
                            SendMessage("tp",$"找不到玩家 {m_messageDatas[2]} ");
                            break;
                        case 4:
                            {
                                if (m_messageDatas[2] == m_messageDatas[3])
                                {
                                    SendMessage("tp","两个名称一样，有意思么？");
                                    return;
                                }

                                ComponentPlayer componentPlayer1 = null;
                                ComponentPlayer componentPlayer2 = null;
                                foreach (var player in subsystemPlayers.PlayersData)
                                {
                                    if(player.Name == m_messageDatas[2])
                                    {
                                        componentPlayer1 = player.ComponentPlayer;
                                    }
                                    else if(player.Name == m_messageDatas[3])
                                    {
                                        componentPlayer2 = player.ComponentPlayer;
                                    }
                                    if(componentPlayer1 != null && componentPlayer2 != null)
                                    {
                                        componentPlayer1.ComponentBody.Position = componentPlayer2.ComponentBody.Position;
                                        CommonLib.Net.QueuePackage(new ComponentPlayerPackage(componentPlayer1, ComponentPlayerPackage.PlayerAction.PositionSet));
                                        SendMessage("tp", $"成功将玩家 {m_messageDatas[2]} 传送到玩家 {m_messageDatas[3]} 的位置");
                                        return;
                                    }
                                }
                                SendMessage("tp", $"将玩家 {m_messageDatas[2]} 传送到玩家 {m_messageDatas[3]} 的位置失败");
                            }
                            break; 
                        case 5:
                            if (m_isServer == true)
                            {
                                SendMessage("tp", "控制台不能使用");
                                return;
                            }
                            {
                                int x, y, z;
                                if (int.TryParse(m_messageDatas[2], out x) == false || int.TryParse(m_messageDatas[3], out y) == false || int.TryParse(m_messageDatas[4], out z) == false)
                                {
                                    SendMessage("tp", "/tp to (x) (y) (x)    -传送至对应的位置");
                                    return;
                                }
                                Vector3 position = new Vector3(x, y, z);
                                var componentPlayer = m_client.PlayerData.ComponentPlayer;
                                componentPlayer.ComponentBody.Position = position;
                                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(componentPlayer, ComponentPlayerPackage.PlayerAction.PositionSet));
                                SendMessage("tp", $"成功传送到 {x},{y},{z}");
                            }
                            break;
                        case 6:
                            {
                                int x, y, z;
                                if (int.TryParse(m_messageDatas[3], out x) == false || int.TryParse(m_messageDatas[4], out y) == false || int.TryParse(m_messageDatas[5], out z) == false)
                                {
                                    SendMessage("tp", "/tp to (玩家) (x) (y) (z)    -传送玩家到对应的位置");
                                    return;
                                }
                                Vector3 position = new Vector3(x, y, z);
                                foreach (var player in subsystemPlayers.PlayersData)
                                {
                                    if (player.Name == m_messageDatas[2])
                                    {
                                        player.ComponentPlayer.ComponentBody.Position = position;
                                        CommonLib.Net.QueuePackage(new ComponentPlayerPackage(player.ComponentPlayer, ComponentPlayerPackage.PlayerAction.PositionSet));
                                        SendMessage("tp", $"成功传送到玩家 {m_messageDatas[2]} 传送到 {x},{y},{z}");
                                        return;
                                    }
                                }
                                SendMessage("tp",$"没有找到玩家 {m_messageDatas[2]}");
                            }
                            break;
                        default:
                            SendHelpMessage();
                            break;
                    }
                }
                else if (m_messageDatas[1] == "replace")
                {
                    if (m_messageDatas.Length >= 4)
                    {
                        if (m_messageDatas[2] == m_messageDatas[3])
                        {
                            SendMessage("tp", "两个名称一样，有意思么？");
                            return;
                        }

                        ComponentPlayer componentPlayer1 = null;
                        ComponentPlayer componentPlayer2 = null;
                        foreach (var player in subsystemPlayers.PlayersData)
                        {
                            if (player.Name == m_messageDatas[2])
                            {
                                componentPlayer1 = player.ComponentPlayer;
                            }
                            else if (player.Name == m_messageDatas[3])
                            {
                                componentPlayer2 = player.ComponentPlayer;
                            }
                            if (componentPlayer1 != null && componentPlayer2 != null)
                            {
                                Vector3 position = componentPlayer1.ComponentBody.Position;
                                componentPlayer1.ComponentBody.Position = componentPlayer2.ComponentBody.Position;
                                componentPlayer2.ComponentBody.Position = position;
                                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(componentPlayer1, ComponentPlayerPackage.PlayerAction.PositionSet));
                                CommonLib.Net.QueuePackage(new ComponentPlayerPackage(componentPlayer2, ComponentPlayerPackage.PlayerAction.PositionSet));
                                SendMessage("tp", $"成功将玩家 {m_messageDatas[2]} 和玩家 {m_messageDatas[3]} 替换位置");
                                return;
                            }
                        }
                        SendMessage("tp", $"将玩家 {m_messageDatas[2]} 和玩家 {m_messageDatas[3]} 替换位置失败");
                    }
                    else
                    {
                        SendMessage("tp", "/tp replace (玩家1) (玩家2)    -玩家1和玩家2替换位置");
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