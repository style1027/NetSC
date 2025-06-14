#if NOGUI

using Game.Server.Event;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class LimitPlugin : ServerPlugin, IExplodeEventHandle
    {
        public override int Version => 10100;

        public override string Name => "限制插件";

        public byte FirstLevel => 0;

        public void Explode(int x, int y, int z, ref float pressure, bool isIncendiary, bool noExplosionSound, PlayerData miner)
        {
            if(LimitCore.DataDictionary.LimitExplode == true)
            {
                pressure = 0.0f;
            }
        }

        public override void Initialize()
        {
            LimitCore.Initialize();
            CmdManager.AddProcessCmdObject(new CmdLimit());
            ExplodeEventManager.AddObject(this);
        }

        public override void Load()
        {
            LimitCore.Load();
        }

        public override void Save()
        {
            LimitCore.SaveConfig();
        }
    }
}

#endif
