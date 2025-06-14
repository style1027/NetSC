#if NOGUI

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// 一般用于插件的基类，服务端插件介绍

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
