#if NOGUI

using Game.Server.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdBan : AbstractProcessCmd
    {
        public override string Cmd => "ban";

        public override string Introduce => "/ban    -查看封禁相关的命令帮助";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;

        // 一页显示5条被封禁的数据
        private const int pageCount = 8;

        private void SendHelpMessage()
        {
            string message = "\n" +
                "/ban add (玩家社区id)    -封禁玩家\n" +
                "/ban remove (玩家社区id)   -解除玩家封禁\n" +
                "/ban list (数字)    -查看封禁的玩家列表\n" +
                "/ban ip add (ip地址)    -封禁某个ip，不要带端口号\n" +
                "/ban ip remove (ip地址)    -解除某个ip的封禁\n" +
                "/ban ip user (玩家社区id)    -通过玩家社区id封禁玩家所有ip\n" +
                "/ban ip ruser (玩家社区id)    -通过玩家社区id解除被封禁所有ip的玩家\n" +
                "/ban ip list (数字)    -查看封禁的ip列表\n" +
                "/ban ip user list (数字)    -查看被封禁所有ip玩家列表\n"+
                "/ban indexi (数字)    -通过索引封禁登录玩家所有ip\n" +
                "/ban indexu (数字)    -通过索引封禁玩家";
            SendMessage("ban", message);
        }

        public override void ProcessCmd()
        {
            if(m_messageDatas.Length <= 1)
            {
                SendHelpMessage();
            }
            else
            {
                if (m_messageDatas[1] == "add")
                {
                    if (m_messageDatas.Length < 3)
                    {
                        SendMessage("ban", "/ban add (玩家社区id)    -封禁玩家");
                        return;
                    }
                    if (BanUserPlugin.AddUser(m_messageDatas[2]) == true)
                    {
                        SendMessage("ban", "社区id为" + m_messageDatas[2] + "的玩家封禁成功");
                    }
                    else
                    {
                        SendMessage("ban", "社区id为" + m_messageDatas[2] + "的玩家已经在封禁列表里面了");
                    }
                }
                // ======================================================================================
                else if (m_messageDatas[1] == "remove")
                {
                    if (m_messageDatas.Length < 3)
                    {
                        SendMessage("ban", "/ban remove (玩家社区id)   -解除玩家封禁");
                        return;
                    }
                    if (BanUserPlugin.RemoveUser(m_messageDatas[2]) == true)
                    {
                        SendMessage("ban", "社区id为" + m_messageDatas[2] + "的玩家解除封禁成功");
                    }
                    else
                    {
                        SendMessage("ban", "社区id为" + m_messageDatas[2] + "的玩家没在封禁列表里面");
                    }
                }
                // ======================================================================================
                else if (m_messageDatas[1] == "list")
                {
                    int page = 0;
                    if (m_messageDatas.Length >= 3)
                    {
                        if (int.TryParse(m_messageDatas[2], out page) == false)
                        {
                            page = 0;
                        }
                    }
                    int allPage = BanUserPlugin.banJsonClass.BanUserList.Count / pageCount;
                    if (allPage < page)
                    {
                        SendMessage("ban", "没有数据了");
                    }
                    else
                    {
                        // 遍历并发包
                        string message = "";
                        for (int num = 0; num < pageCount; num++)
                        {
                            int index = page * pageCount + num;
                            // 后面没数据了，那么就应该跳过
                            if (index >= BanUserPlugin.banJsonClass.BanUserList.Count)
                            {
                                break;
                            }
                            message += "\n" + BanUserPlugin.banJsonClass.BanUserList[index];
                        }
                        SendMessage($"被封禁的玩家 {page} - {allPage}", message);
                    }
                }
                // ======================================================================================
                else if (m_messageDatas[1] == "ip")
                {
                    if (m_messageDatas.Length < 4)
                    {
                        SendMessage("ban ip", "\n" +
                            "/ban ip add (ip地址)    -封禁某个ip，不要带端口号\n" +
                            "/ban ip remove (ip地址)    -解除某个ip的封禁\n" +
                            "/ban ip user (玩家社区id)    -通过玩家社区id封禁玩家所有ip\n" +
                            "/ban ip ruser (玩家社区id)    -通过玩家社区id解除被封禁所有ip的玩家\n" +
                            "/ban ip list (数字)    -查看封禁的ip列表\n" +
                            "/ban ip user list (数字)    -查康被封禁所有ip玩家列表");
                        return;
                    }
                    if (m_messageDatas[2] == "add")
                    {
                        if (BanUserPlugin.AddIP(m_messageDatas[3]) == true)
                        {
                            SendMessage("ban", "封禁IP " + m_messageDatas[3] + " 成功");
                        }
                        else
                        {
                            SendMessage("ban", "IP " + m_messageDatas[3] + " 已经在封禁列表里面了");
                        }
                    }
                    else if (m_messageDatas[2] == "remove")
                    {
                        if (BanUserPlugin.RemoveIP(m_messageDatas[3]) == true)
                        {
                            SendMessage("ban", "解除封禁IP " + m_messageDatas[3] + " 成功");
                        }
                        else
                        {
                            SendMessage("ban", "IP " + m_messageDatas[3] + " 不在封禁列表里面");
                        }
                    }
                    else if (m_messageDatas[2] == "user")
                    {
                        if (m_messageDatas[3] == "list" && m_messageDatas.Length > 4)
                        {
                            int page;
                            if (int.TryParse(m_messageDatas[4], out page) == false)
                            {
                                page = 0;
                            }
                            int allPage = BanUserPlugin.banJsonClass.BanUserIpList.Count / pageCount;
                            if (allPage < page)
                            {
                                SendMessage("ban", "没有数据了");
                            }
                            else
                            {
                                // 遍历并发包
                                string message = "";
                                for (int num = 0; num < pageCount; num++)
                                {
                                    int index = page * pageCount + num;
                                    // 后面没数据了，那么就应该跳过
                                    if (index >= BanUserPlugin.banJsonClass.BanUserIpList.Count)
                                    {
                                        break;
                                    }
                                    message += "\n" + BanUserPlugin.banJsonClass.BanUserIpList[index];
                                }
                                SendMessage($"被封禁所有IP的玩家 {page} - {allPage}", message);
                            }
                        }
                        else
                        {
                            if (BanUserPlugin.AddBanIPUser(m_messageDatas[3]) == true)
                            {
                                SendMessage("ban", "社区id为" + m_messageDatas[3] + "的玩家的所有ip封禁成功");
                            }
                            else
                            {
                                SendMessage("ban", "社区id为" + m_messageDatas[3] + "的玩家已经在封禁所有ip的玩家列表里面");
                            }
                        }
                    }
                    else if (m_messageDatas[2] == "list")
                    {
                        int page;
                        if (int.TryParse(m_messageDatas[3], out page) == false)
                        {
                            page = 0;
                        }
                        int allPage = BanUserPlugin.banJsonClass.BanIpList.Count / pageCount;
                        if (allPage < page)
                        {
                            SendMessage("ban", "没有数据了");
                        }
                        else
                        {
                            // 遍历并发包
                            string message = "";
                            for (int num = 0; num < pageCount; num++)
                            {
                                int index = page * pageCount + num;
                                // 后面没数据了，那么就应该跳过
                                if (index >= BanUserPlugin.banJsonClass.BanIpList.Count)
                                {
                                    break;
                                }
                                message += "\n" + BanUserPlugin.banJsonClass.BanIpList[index];
                            }
                            SendMessage($"被封禁的IP {page} - {allPage}", message);
                        }
                    }
                    else if (m_messageDatas[2] == "ruser")
                    {
                        if (BanUserPlugin.RemoveBanIPUser(m_messageDatas[3]) == true)
                        {
                            SendMessage("ban", "社区id为" + m_messageDatas[3] + "的玩家的所有ip解除成功");
                        }
                        else
                        {
                            SendMessage("ban", "社区id为" + m_messageDatas[3] + "的玩家不在封禁所有ip的玩家列表里面");
                        }
                    }
                    else
                    {
                        SendMessage("ban ip", "\n" +
                            "/ban ip add (ip地址)    -封禁某个ip，不要带端口号\n" +
                            "/ban ip remove (ip地址)    -解除某个ip的封禁\n" +
                            "/ban ip user (玩家社区id)    -通过社区id封禁玩家所有ip\n" +
                            "/ban ip ruser (玩家社区id)    -通过社区id解除被封禁所有ip的玩家\n" +
                            "/ban ip list (数字)    -查看封禁的ip列表\n" +
                            "/ban ip user list (数字)    -查康被封禁所有ip玩家列表");
                    }
                }
                // ======================================================================================
                else if (m_messageDatas[1] == "indexi")
                {
                    if (m_messageDatas.Length < 3)
                    {
                        SendMessage("ban", "/ban indexi (数字)    -通过索引封禁登录玩家所有ip");
                        return;
                    }
                    int index;
                    if (int.TryParse(m_messageDatas[2], out index) == false)
                    {
                        SendMessage("ban", "/ban indexi (数字)    -通过索引封禁登录玩家所有ip");
                        return;
                    }
                    if (BanUserPlugin.AddBanIPUserIndex(index) == true)
                    {
                        SendMessage("ban", "封禁对应的玩家成功");
                    }
                    else
                    {
                        SendMessage("ban", "封禁失败，该玩家可能已经在封禁列表里面了");
                    }
                }
                // ======================================================================================
                else if (m_messageDatas[1] == "indexu")
                {
                    if (m_messageDatas.Length < 3)
                    {
                        SendMessage("ban", "/ban indexu (数字)    -通过索引封禁玩家");
                        return;
                    }
                    int index;
                    if (int.TryParse(m_messageDatas[2], out index) == false)
                    {
                        SendMessage("ban", "/ban indexu (数字)    -通过索引封禁玩家");
                        return;
                    }
                    if (BanUserPlugin.AddUserIndex(index) == true)
                    {
                        SendMessage("ban", "封禁对应的玩家所有IP成功");
                    }
                    else
                    {
                        SendMessage("ban", "封禁失败，该玩家可能已经在封禁列表里面了");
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