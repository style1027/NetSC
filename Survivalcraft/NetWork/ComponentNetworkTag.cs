using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using GameEntitySystem;

namespace Game
{
    public class ComponentNetworkTag : Component
    {
        public readonly ushort Id;

        public ComponentNetworkTag()
        {
        }

        public ComponentNetworkTag(ushort id)
        {
            Id = id;
        }
    }
}
