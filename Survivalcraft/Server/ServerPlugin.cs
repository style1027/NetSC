#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// 这个只是临时想到，暂时没啥用

namespace Game.Server
{
    public abstract class ServerPlugin
    {
        public abstract int Version { get; }        // 例如 10000表示 : 1.0.0 ，11010表示 : 1.10.10

        public abstract string Name { get; }    // 插件名称
        public abstract void Initialize();

        public abstract void Load();

        public abstract void Save();

    }
}


#endif