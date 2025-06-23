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
        /// 是否使用新的多维度进程管理器
        /// </summary>
        public static bool UseMultiWorldManager { get; set; } = true;

        /// <summary>
        /// 启动客户端进程（兼容旧版本API）
        /// </summary>
        [Obsolete("请使用 MultiWorldProcessManager.StartDimensionProcessAsync 方法")]
        public static async Task StartClientProcessAsync()
        {
            if (UseMultiWorldManager)
            {
                Log.Information("使用新的多维度进程管理器启动维度0");

                // 初始化多维度进程管理器（如果尚未初始化）
                if (DimensionProcessManager.RunningProcessCount == 0 &&
                    DimensionProcessManager.WorldProcesses.Count == 0)
                {
                    DimensionProcessManager.Initialize();
                    await Task.Delay(500); // 等待初始化完成
                }

                // 启动维度0（保持向后兼容）
                bool success = await DimensionProcessManager.StartDimensionProcessAsync(0);
                if (!success)
                {
                    Log.Error("使用多维度进程管理器启动失败，回退到传统方式");
                    await StartClientProcessLegacy();
                }
            }
            else
            {
                await StartClientProcessLegacy();
            }
        }

        /// <summary>
        /// 传统的客户端进程启动方式
        /// </summary>
        private static async Task StartClientProcessLegacy()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;

                // 启动子进程
                var clientProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = "--IPCLIENT --NOGUI",
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };

                Log.Information("启动客户端进程（传统方式）...");
                clientProcess.Start();

                // 等待一段时间确保进程启动
                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                Log.Error($"启动客户端进程失败: {ex.Message}");
            }
        }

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
            if (!UseMultiWorldManager)
            {
                Log.Warning("多维度进程管理器未启用，无法启动多个维度");
                return worldIndices.ToDictionary(i => i, i => false);
            }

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
            if (!UseMultiWorldManager)
            {
                Log.Information("多维度进程管理器未启用，无需停止");
                return true;
            }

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
            if (!UseMultiWorldManager)
            {
                return "使用传统进程管理模式";
            }

            var stats = DimensionProcessManager.GetResourceStatistics();
            return $"多维度进程管理器: {stats}";
        }

        /// <summary>
        /// 清理资源
        /// </summary>
        public static async Task CleanupAsync()
        {
            if (UseMultiWorldManager)
            {
                Log.Information("清理多维度进程管理器资源...");
                await DimensionProcessManager.ShutdownAsync();
            }
        }
    }
}
