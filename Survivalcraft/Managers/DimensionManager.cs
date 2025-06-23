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
    /// 维度管理器
    /// </summary>
    public class DimensionManager
    {
        public static bool UseDimension = true;

        public static List<DimensionInfo> DimensionInfos = new List<DimensionInfo>()
        {
            new DimensionInfo() { Index = 0, Name = "主世界", WorldPath = "" },
            new DimensionInfo() { Index = 1, Name = "副世界", WorldPath = "/dimension" },
        };
    }

    public class DimensionInfo
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string WorldPath { get; set; }
    }
}
