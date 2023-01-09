#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Server.EssentialCmd
{
    // 这是设置白名单的指令
    public class CmdWhite : AbstractProcessCmd
    {
        public override string Cmd => throw new NotImplementedException();

        public override string Introduce => throw new NotImplementedException();

        public override int AuthLevel => throw new NotImplementedException();

        public override DisplayType Display => throw new NotImplementedException();

        public override void Close()
        {
            throw new NotImplementedException();
        }

        public override void Load()
        {
            throw new NotImplementedException();
        }

        public override void ProcessCmd()
        {
            throw new NotImplementedException();
        }
    }
}

#endif
