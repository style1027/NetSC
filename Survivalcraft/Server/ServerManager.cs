#if NOGUI

using Engine;
using Game.Server.PlayerEvent;
using Game.Server.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    public static class ServerManager
    {
        private static List<ServerPlugin> serverPluginList = new List<ServerPlugin>();

        public static Dictionary<string, Assembly> Dlls = new Dictionary<string, Assembly>();

        public const string PluginsPath = ModsManager.ExternelPath + "/Plugins";

        public static void Initialize()
        {
            /*
            AuthLevelManager.Initialize();
            CmdManager.Initialize();
            BanManager.Initialize();

            PlayerBreakAndPlaceBlockEventManager.AddObject(new PlayerBreakPlaceRecord());
            Game.Plugins.EconomyAPI.EconomyAPI.Initialize();
            */

            serverPluginList.Add(new ServerEssentialPlugin());
            serverPluginList.Add(new LimitPlugin());
            serverPluginList.Add(new BanUserPlugin());
            //serverPluginList.Add(new PasswordPlugin());
            //serverPluginList.Add(new BlockRecordPlugin());
            //serverPluginList.Add(new InventoryRecordPlugin());
            //serverPluginList.Add(new MatchRecordPlugin());
            LoadPluginsDll();
            foreach (var plugin in serverPluginList)
            {
                InitializePlugin(plugin);
            }

        }

        public static void LoadPluginsDll()
        {
            Dlls.Clear();
            if (Storage.DirectoryExists(PluginsPath))
            {
                foreach (string item in Storage.ListFileNames(PluginsPath))
                {
                    string ms = Storage.GetExtension(item);
                    string ks = Storage.CombinePaths(PluginsPath, item);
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
                                    if (type.IsSubclassOf(typeof(ServerPlugin)) && !type.IsAbstract)
                                    {
                                        var plugin = Activator.CreateInstance(types[i]) as ServerPlugin;
                                        serverPluginList.Add(plugin);
                                    }
                                    if (type.IsSubclassOf(typeof(AbstractProcessCmd)) && !type.IsAbstract)
                                    {
                                        var cmd = Activator.CreateInstance(types[i]) as AbstractProcessCmd;
                                        CmdManager.AddProcessCmdObject(cmd);
                                    }
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            Log.Error(" LoadPluginsDll:" + e.Message);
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
                Log.Information($"加载插件程序集{args.Name}失败:{e.Message}");
                throw;
            }
        }

        private static void InitializePlugin(ServerPlugin plugin)
        {
            int mainVersion = plugin.Version / 10000;
            int subVersion = (plugin.Version / 100) % 100;
            int minVersion = plugin.Version % 100;
            Log.Information($" 开始加载插件 {plugin.Name}({plugin.GetType().Name}) 版本: {mainVersion}:{subVersion}:{minVersion}");
            plugin.Initialize();
            Log.Information($" 插件 {plugin.Name}({plugin.GetType().Name})  加载完成");
        }

        public static void AddPlusgin(ServerPlugin plugin)
        {
            if(serverPluginList.Contains(plugin) == false)
            {
                serverPluginList.Add(plugin);
                InitializePlugin(plugin);
            }
        }

        public static T FindServerPlugin<T>() where T : class
        {
            foreach (var plugin in serverPluginList)
            {
                if (plugin is T t)
                {
                    return t;
                }
            }
            return null;
        }

        public static void Save()
        {
            foreach(var plugin in serverPluginList)
            {
                plugin.Save();
            }
        }

        public static void Load()
        {
            foreach (var plugin in serverPluginList)
            {
                plugin.Load();
            }
        }


    }
}


#endif