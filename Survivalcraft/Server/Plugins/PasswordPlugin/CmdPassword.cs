/* 改用外部插件实现
#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class CmdPassword : AbstractProcessCmd
    {
        public override string Cmd => "password";

        public override string Introduce => "/password reset (旧密码) (新密码)    -修改密码";

        public override int AuthLevel => 0;

        public override DisplayType Display => DisplayType.All;

        private void SendHelpMessage()
        {
            string message = "\n" +
                "/password reset (旧密码) (新密码)    -修改密码";

            int userLevel = AuthLevelManager.GetUserLevel(m_username);
            if (m_isTerminal == true)
            {
                userLevel = 100;
            }
            if (userLevel >= 100)
            {
                message += "\n" +
                    "/password set (玩家) (密码)    -强制修改玩家的密码\n" +
                    "/password on    -开启密码验证\n" +
                    "/password off    -关闭密码验证\n" +
                    "/password default (密码)    -修改默认密码";
            }
            SendMessage("password", message);
        }

        public override void ProcessCmd()
        {
            int userLevel = AuthLevelManager.GetUserLevel(m_username);
            if(m_isTerminal == true)
            {
                userLevel = 100;
            }
            if (m_messageDatas.Length > 1)
            {
                if (m_messageDatas[1] == "reset")
                {
                    if (m_isTerminal == true)
                    {
                        SendMessage("password", "控制台不能用这个");
                        return;
                    }
                    if (m_messageDatas.Length == 4)
                    {
                        string oldPassword = m_messageDatas[2];
                        string newPassword = m_messageDatas[3];
                        if (oldPassword == PasswordCore.GetPassword(m_username))
                        {
                            PasswordCore.SetPassword(m_username, newPassword);
                            SendMessage("password", "更改密码成功");
                        }
                        else
                        {
                            SendMessage("password", "旧密码错误");
                        }
                        return;
                    }
                }
                else if (m_messageDatas[1] == "set")
                {
                    if (m_messageDatas.Length == 4 && userLevel >= 100)
                    {
                        PasswordCore.SetPassword(m_messageDatas[2], m_messageDatas[3]);
                        SendMessage("password", "强制更改密码成功");
                        return;
                    }
                }
                else if (m_messageDatas[1] == "on")
                {
                    if (userLevel >= 100)
                    {
                        PasswordCore.IsUse = true;
                        SendMessage("password", "开启密码验证");
                        return;
                    }
                }
                else if (m_messageDatas[1] == "off")
                {
                    if (userLevel >= 100)
                    {
                        PasswordCore.IsUse = false;
                        SendMessage("password", "关闭密码验证");
                        return;
                    }
                }
                else if (m_messageDatas[1] == "default")
                {
                    if (userLevel >= 100)
                    {
                        if (m_messageDatas.Length >= 3)
                        {
                            PasswordCore.DefaultPassword = m_messageDatas[2];
                            SendMessage("password", "设置默认密码成功");
                        }
                        else
                        {
                            SendMessage("password", $"默认密码是 {PasswordCore.DefaultPassword}");
                        }
                        return;
                    }

                }
            }
            SendHelpMessage();

        }
    }
}

#endif
*/