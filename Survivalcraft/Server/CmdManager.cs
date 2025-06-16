#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using Game.Plugin.MyPlayerManager;
using Game.Server.EssentialCmd;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    public static class CmdManager
    {
        private static List<AbstractProcessCmd> ProcessCmdList = new List<AbstractProcessCmd>();

        public static Dictionary<string, Assembly> Dlls = new Dictionary<string, Assembly>();

        public static void Initialize()
        {
            ProcessCmdList.Add(new CmdHelp());
            ProcessCmdList.Add(new CmdAuth());
            ProcessCmdList.Add(new CmdClear());
            ProcessCmdList.Add(new CmdBan());
            ProcessCmdList.Add(new CmdKick());
            ProcessCmdList.Add(new CmdKill());
            ProcessCmdList.Add(new CmdPlayer());
            ProcessCmdList.Add(new CmdTp());
            ProcessCmdList.Add(new CmdTime());
            ProcessCmdList.Add(new CmdItem());
            ProcessCmdList.Add(new CmdTest());
            ProcessCmdList.Add(new MyPlayerManagersCmd());
        }

        public static void AddProcessCmdObject(AbstractProcessCmd processCmdObj)
        {
            if(ProcessCmdList.Contains(processCmdObj) == false)
            {
                ProcessCmdList.Add(processCmdObj);
            }
        }

        public static bool ContainsProcessCmdObject(AbstractProcessCmd processCmdObj)
        {
            return ProcessCmdList.Contains(processCmdObj);
        }

        public static void RemoveProcessCmdObject(AbstractProcessCmd processCmdObj)
        {
            if (ProcessCmdList.Contains(processCmdObj) == true)
            {
                ProcessCmdList.Remove(processCmdObj);
            }
        }

        public static ReadOnlyList<AbstractProcessCmd> GetProcessCmdList() => new ReadOnlyList<AbstractProcessCmd>(ProcessCmdList);

        public static bool HandleMessage(string username, NetNode netNode, Client client, string message, bool isTerminal = false)
        {
            if (GameManager.Project == null) return false;
            //if(!GameManager.Project.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin) return false; //不需要社区登录不能用功能指令
            bool isNeedCommunityLogin = GameManager.Project.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin;
            if (netNode == null) netNode = CommonLib.Net;
            if (message[0] == '/')
            {
                //var messagePackget2 = new MessagePackage(null, "本服不支持指令", 0, null);
                //messagePackget2.To = client;
                //netNode.QueuePackage(messagePackget2);
                //return true;
                message = message.Substring(1);
                string[] messageDatas = message.Split(' ');
                bool isProcess = false;
                if (messageDatas.Length > 0)
                {
                    foreach (var processCmdObj in ProcessCmdList)
                    {
                        if (processCmdObj.Cmd == messageDatas[0])
                        {
                            isProcess = true;
                            if(isTerminal == true)
                            {
                                processCmdObj.Process(username, netNode, client, messageDatas, true);
                            }
                            else if (AuthLevelManager.GetUserLevel(client) >= processCmdObj.AuthLevel)
                            {
                                processCmdObj.Process(username, netNode, client, messageDatas, false);
                            }
                            else
                            {
                                var messagePackget = new MessagePackage(null, "你没有权限使用该命令", 0, null);
                                messagePackget.To = client;
                                netNode.QueuePackage(messagePackget);
                            }
                            // break;
                        }
                    }
                }
                if(isProcess == false && isTerminal == false)
                {
                     var messagePackget = new MessagePackage(null, "命令不存在", 0, null);
                     messagePackget.To = client;
                     netNode.QueuePackage(messagePackget);
                }
                return true;
            }
            return false;
        }



    }
}

#endif
