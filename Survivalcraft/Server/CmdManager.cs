#if NOGUI

using Engine;
using Game.NetWork;
using Game.NetWork.Packages;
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

        public const string CmdsPath = ModsManager.ExternelPath + "/Plugins";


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
            LoadCmdsDll();
        }

        public static void LoadCmdsDll()
        {
            Dlls.Clear();
            if (Storage.DirectoryExists(CmdsPath))
            {
                foreach (string item in Storage.ListFileNames(CmdsPath))
                {
                    string ms = Storage.GetExtension(item);
                    string ks = Storage.CombinePaths(CmdsPath, item);
                    using (Stream stream = Storage.OpenFile(ks, OpenFileMode.Read))
                    {
                        try
                        {
                            if (ms == ".dll")
                            {
                                MemoryStream keepOpenStream = new MemoryStream();
                                byte[] buff = new byte[stream.Length];
                                stream.Read(buff, 0, buff.Length);
                                stream.Position = 0L;
                                stream.CopyTo(keepOpenStream);
                                var assembly = Assembly.Load(ModsManager.StreamToBytes(keepOpenStream));
                                Dlls.Add(assembly.FullName, assembly);
                                Type[] types = assembly.GetTypes();
                                for (int i = 0; i < types.Length; i++)
                                {
                                    Type type = types[i];
                                    if (type.IsSubclassOf(typeof(AbstractProcessCmd)) && !type.IsAbstract)
                                    {
                                        var cmd = Activator.CreateInstance(types[i]) as AbstractProcessCmd;
                                        ProcessCmdList.Add(cmd);
                                    }
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Log.Error(" LoadCmdsDll:" + e.Message);
                        }
                    }
                }
            }
            if (Dlls.Count > 0)
            {
                AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(CurrentDomain_AssemblyResolve);
            }
        }

        static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            try
            {
                if (Dlls.TryGetValue(args.Name, out var dll))
                {
                    return dll;
                }
                return null;
            }
            catch (Exception e)
            {
                Log.Information($"加载指令程序集{args.Name}失败:{e.Message}");
                throw;
            }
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
            if(!GameManager.Project.FindSubsystem<SubsystemGameInfo>().WorldSettings.IsNeedCommunityLogin) return false; //不需要社区登录不能用功能指令
            if (netNode == null) netNode = CommonLib.Net;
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