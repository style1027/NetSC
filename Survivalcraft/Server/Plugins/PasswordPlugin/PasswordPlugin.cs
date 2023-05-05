/*改用外部插件实现
#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.Plugins
{
    public class PasswordPlugin : ServerPlugin
    {
        public override int Version => 10000;

        public override string Name => "玩家密码验证";

        public override void Initialize()
        {
            PasswordCore.Initialize();
            CmdManager.AddProcessCmdObject(new CmdPassword());
        }

        public override void Save()
        {
            PasswordCore.SaveConfig();
        }
        public override void Load()
        {
            
        }
    }
}

#endif
*/