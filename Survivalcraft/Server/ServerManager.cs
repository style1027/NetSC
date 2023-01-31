#if NOGUI

using Engine;
using Game.Server.PlayerEvent;
using Game.Server.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server
{
    public static class ServerManager
    {
        private static List<ServerPlugin> serverPluginList = new List<ServerPlugin>();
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
            serverPluginList.Add(new BlockRecordPlugin());
            serverPluginList.Add(new InventoryRecordPlugin());
            serverPluginList.Add(new PasswordPlugin());
            serverPluginList.Add(new LimitPlugin());
            serverPluginList.Add(new MatchRecordPlugin());



            foreach (var plugin in serverPluginList)
            {
                InitializePlugin(plugin);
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