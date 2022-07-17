using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.NetWork
{
    public enum ClientState
    {
        NotConnected,
        Joining,
        Connected,
        ProjectLoaded,
        Playing
    }
}
