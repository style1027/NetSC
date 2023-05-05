#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class ServerEssentialPlugin : ServerPlugin
    {
        public override int Version => 10000;

        public override string Name => "服务器基础插件包";

        public override void Initialize()
        {
            AuthLevelManager.Initialize();
            CmdManager.Initialize();
            //BanManager.Initialize();
        }

        public override void Save()
        {
            AuthLevelManager.SaveLevelConfig();
            //BanManager.SaveBanConfig();
        }
        public override void Load()
        {

        }
    }
}

#endif