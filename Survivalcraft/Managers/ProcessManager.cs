using Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    /// <summary>
    /// 进程管理器 - 兼容旧版本API并集成新的多维度进程管理器
    /// </summary>
    public class ProcessManager
    {
        /// <summary>
        /// 启动多个维度进程
        /// </summary>
        /// <param name="worldIndices">要启动的维度索引列表</param>
        /// <param name="maxConcurrency">最大并发数</param>
        /// <returns>启动结果</returns>
        public static async Task<Dictionary<int, bool>> StartMultipleWorldsAsync(
            IEnumerable<int> worldIndices,
            int maxConcurrency = 3)
        {

            // 确保多维度进程管理器已初始化
            if (DimensionProcessManager.RunningProcessCount == 0 &&
                DimensionProcessManager.WorldProcesses.Count == 0)
            {
                DimensionProcessManager.Initialize();
                await Task.Delay(500);
            }

            return await DimensionProcessManager.StartMultipleWorldsAsync(worldIndices, maxConcurrency);
        }

        /// <summary>
        /// 停止所有维度进程
        /// </summary>
        /// <returns>停止是否成功</returns>
        public static async Task<bool> StopAllWorldsAsync()
        {
            try
            {
                var runningWorlds = DimensionProcessManager.GetRunningWorldIndices();
                if (runningWorlds.Count == 0)
                {
                    Log.Information("没有运行中的维度进程");
                    return true;
                }

                var stopResults = await DimensionProcessManager.StopMultipleWorldsAsync(runningWorlds);
                int successCount = stopResults.Values.Count(success => success);

                Log.Information($"停止维度进程结果: {successCount}/{runningWorlds.Count} 成功");
                return successCount == runningWorlds.Count;
            }
            catch (Exception ex)
            {
                Log.Error($"停止所有维度进程时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取进程管理器状态信息
        /// </summary>
        /// <returns>状态信息字符串</returns>
        public static string GetStatusInfo()
        {
            var stats = DimensionProcessManager.GetResourceStatistics();
            return $"多维度进程管理器: {stats}";
        }

        /// <summary>
        /// 清理资源
        /// </summary>
        public static async Task CleanupAsync()
        {
            Log.Information("清理多维度进程管理器资源...");
            await DimensionProcessManager.ShutdownAsync();
        }
    }
}
