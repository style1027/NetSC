#if NOGUI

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
        public static void Initialize()
        {
            AuthLevelManager.Initialize();
            CmdManager.Initialize();
            BanManager.Initialize();

            PlayerBreakAndPlaceBlockEventManager.AddObject(new PlayerBreakPlaceRecord());
        }
    }
}


#endif