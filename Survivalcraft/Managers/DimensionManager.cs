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
            new DimensionInfo()
            {
                Index = 0,
                Name = "主世界",
                WorldPath = "",
                Description = "主要游戏世界",
                IsDefault = true,
                Port = 28887
            },
            new DimensionInfo()
            {
                Index = 1,
                Name = "副世界",
                WorldPath = "Dimensions",
                Description = "副维度世界",
                IsDefault = false,
                Port = 28888
            },
        };

        /// <summary>
        /// 获取维度的完整存档路径
        /// </summary>
        /// <param name="dimensionInfo">维度信息</param>
        /// <returns>完整的存档路径</returns>
        public static string GetDimensionSaveDirectory(DimensionInfo dimensionInfo)
        {
            if (dimensionInfo == null)
                return WorldsManager.WorldsDirectoryName;

            // 如果SaveDirectory为空或者是"Worlds"，使用默认的WorldsDirectoryName
            if (string.IsNullOrEmpty(dimensionInfo.WorldPath) ||
                dimensionInfo.WorldPath == "Worlds")
                return WorldsManager.WorldsDirectoryName;

            return dimensionInfo.WorldPath;
        }

        /// <summary>
        /// 根据索引获取维度信息
        /// </summary>
        /// <param name="index">维度索引</param>
        /// <returns>维度信息，如果不存在返回null</returns>
        public static DimensionInfo GetDimensionInfo(int index)
        {
            return DimensionInfos.FirstOrDefault(d => d.Index == index);
        }

        /// <summary>
        /// 获取默认维度
        /// </summary>
        /// <returns>默认维度信息</returns>
        public static DimensionInfo GetDefaultDimension()
        {
            return DimensionInfos.FirstOrDefault(d => d.IsDefault) ?? DimensionInfos.FirstOrDefault();
        }
    }

    public class DimensionInfo
    {
        /// <summary>
        /// 维度索引
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// 维度名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 世界路径（用于游戏内逻辑）
        /// </summary>
        public string WorldPath { get; set; }

        /// <summary>
        /// 维度描述
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// 是否为默认维度
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        /// 维度是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>
        /// 维度的端口号
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 获取维度的完整存档路径
        /// </summary>
        /// <returns>完整的存档路径</returns>
        public string GetFullSaveDirectory()
        {
            return DimensionManager.GetDimensionSaveDirectory(this);
        }

        public override string ToString()
        {
            return $"维度 {Index}: {Name} ({WorldPath})";
        }
    }
}
