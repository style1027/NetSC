#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
using Game.Server.EssentialCmd;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    public static class CmdManager
    {
        private static List<AbstractProcessCmd> ProcessCmdList = new List<AbstractProcessCmd>();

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



            ProcessCmdList.Add(new CmdTest());
            // ProcessCmdList.Add(new CmdTp());
        }

        public static void AddProcessCmdFunction(AbstractProcessCmd processCmdObj)
        {
            if(ProcessCmdList.Contains(processCmdObj) == false)
            {
                ProcessCmdList.Add(processCmdObj);
            }
        }

        public static bool ContainsProcessCmdFunction(AbstractProcessCmd processCmdObj)
        {
            return ProcessCmdList.Contains(processCmdObj);
        }

        public static void RemoveProcessCmdFunction(AbstractProcessCmd processCmdObj)
        {
            if (ProcessCmdList.Contains(processCmdObj) == true)
            {
                ProcessCmdList.Remove(processCmdObj);
            }
        }

        public static ReadOnlyList<AbstractProcessCmd> GetProcessCmdList() => new ReadOnlyList<AbstractProcessCmd>(ProcessCmdList);

        public static bool HandleMessage(string username, NetNode netNode, IClient client, string message, bool isTerminal = false)
        {
            if (message[0] == '/')
            {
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
                            else if (AuthLevelManager.GetUserLevel(username) >= processCmdObj.AuthLevel)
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
                if(isProcess == false)
                {
                    var messagePackget = new MessagePackage(null, "命令不存在", 0, null);
                    messagePackget.To = client;
                    netNode.QueuePackage(messagePackget);
                }
                return true;
            }
            return false;
        }

        public static void Load()
        {
            foreach(var processCmdObj in ProcessCmdList)
            {
                processCmdObj.Load();
            }
        }

        public static void Close()
        {
            foreach (var processCmdObj in ProcessCmdList)
            {
                processCmdObj.Close();
            }
        }

    }
}

#endif