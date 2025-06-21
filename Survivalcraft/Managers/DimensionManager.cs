using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Engine;
using Game.IPC;

namespace Game
{
    /// <summary>
    /// 维度管理器，负责管理多个维度的进程间通信
    /// </summary>
    public class DimensionManager
    {
        public static bool UseDimension = true;
    }
}
