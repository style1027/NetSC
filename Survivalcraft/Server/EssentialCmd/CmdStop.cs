#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    public class CmdStop : AbstractProcessCmd
    {
        public override string Cmd => "stop";

        public override string Introduce => "/stop    -关闭服务器";

        public override int AuthLevel => 100;

        public override DisplayType Display => DisplayType.Authority;

        public override void Close()
        {
        }

        public override void Load()
        {
        }

        public override void ProcessCmd()
        {
            // 停止服务器
        }


    }
}

#endif