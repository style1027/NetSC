using Engine;
using Game.IPC;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Game
{
    /// <summary>
    /// 多维度进程管理器，负责管理多个子维度进程的启动、监控和清理
    /// </summary>
    public class DimensionProcessManager
    {
        #region 私有字段

        /// <summary>
        /// 维度进程信息字典，Key为维度索引，Value为进程信息
        /// </summary>
        private static readonly ConcurrentDictionary<int, DimensionProcessInfo> _worldProcesses = new ConcurrentDictionary<int, DimensionProcessInfo>();

        /// <summary>
        /// 端口分配管理器
        /// </summary>
        private static readonly PortAllocator _portAllocator = new PortAllocator();

        /// <summary>
        /// 进程监控取消令牌源
        /// </summary>
        private static CancellationTokenSource _monitoringCancellationTokenSource;

        /// <summary>
        /// 进程监控任务
        /// </summary>
        private static Task _monitoringTask;

        /// <summary>
        /// 是否已初始化
        /// </summary>
        private static bool _isInitialized = false;

        /// <summary>
        /// 同步锁
        /// </summary>
        private static readonly object _lock = new object();

        #endregion

        #region 公共属性

        /// <summary>
        /// 获取当前运行的维度进程数量
        /// </summary>
        public static int RunningProcessCount => _worldProcesses.Count(kvp => kvp.Value.IsRunning);

        /// <summary>
        /// 获取所有维度进程信息
        /// </summary>
        public static IReadOnlyDictionary<int, DimensionProcessInfo> WorldProcesses => _worldProcesses;

        #endregion

        #region 初始化和清理

        /// <summary>
        /// 初始化多维度进程管理器
        /// </summary>
        public static void Initialize()
        {
            lock (_lock)
            {
                if (_isInitialized)
                    return;

                Log.Information("初始化多维度进程管理器...");

                // 初始化作业对象管理器
                bool jobObjectInitialized = JobObjectManager.Initialize();
                if (jobObjectInitialized)
                {
                    Log.Information("作业对象管理器初始化成功 - 父进程退出时将自动销毁所有子进程");
                }
                else
                {
                    Log.Warning("作业对象管理器初始化失败 - 将依赖心跳机制进行进程管理");
                }

                _monitoringCancellationTokenSource = new CancellationTokenSource();
                _monitoringTask = Task.Run(async () => await ProcessMonitoringLoop(_monitoringCancellationTokenSource.Token));

                _isInitialized = true;
                Log.Information("多维度进程管理器初始化完成");
            }
        }

        /// <summary>
        /// 关闭多维度进程管理器
        /// </summary>
        public static async Task ShutdownAsync()
        {
            lock (_lock)
            {
                if (!_isInitialized)
                    return;

                _isInitialized = false;
            }

            Log.Information("关闭多维度进程管理器...");

            // 停止进程监控
            _monitoringCancellationTokenSource?.Cancel();
            if (_monitoringTask != null)
            {
                try
                {
                    await _monitoringTask;
                }
                catch (OperationCanceledException)
                {
                    // 正常取消
                }
            }

            // 停止所有维度进程
            var stopTasks = _worldProcesses.Values
                .Where(info => info.IsRunning)
                .Select(info => StopWorldProcessAsync(info.WorldIndex))
                .ToArray();

            if (stopTasks.Length > 0)
            {
                await Task.WhenAll(stopTasks);
            }

            // 清理资源
            _worldProcesses.Clear();
            _portAllocator.ReleaseAllPorts();

            // 清理作业对象
            JobObjectManager.Cleanup();

            _monitoringCancellationTokenSource?.Dispose();
            _monitoringCancellationTokenSource = null;
            _monitoringTask = null;

            Log.Information("多维度进程管理器已关闭");
        }

        #endregion

        #region 进程启动和停止

        /// <summary>
        /// 启动指定维度的进程
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <param name="port">指定端口，如果为0则自动分配</param>
        /// <returns>启动是否成功</returns>
        public static async Task<bool> StartDimensionProcessAsync(int dimensionIndex, int port = 0)
        {
            if (!_isInitialized)
            {
                Log.Error("多维度进程管理器未初始化");
                return false;
            }

            if (_worldProcesses.ContainsKey(dimensionIndex))
            {
                Log.Warning($"维度 {dimensionIndex} 的进程已存在");
                return false;
            }

            // 验证维度索引是否有效
            var dimensionInfo = DimensionManager.DimensionInfos.FirstOrDefault(d => d.Index == dimensionIndex);
            if (dimensionInfo == null)
            {
                Log.Error($"无效的维度索引: {dimensionIndex}，可用维度: {string.Join(", ", DimensionManager.DimensionInfos.Select(d => d.Index))}");
                return false;
            }

            try
            {
                // 分配端口
                int assignedPort = port > 0 ? port : _portAllocator.AllocatePort();
                if (assignedPort == 0)
                {
                    Log.Error($"无法为维度 {dimensionIndex} 分配端口");
                    return false;
                }

                // 生成进程ID和管道名称
                string processId = GenerateProcessId(dimensionIndex);
                string pipeName = IpcHelper.GeneratePipeName($"Client_{dimensionIndex}");

                // 创建进程信息
                var processInfo = new DimensionProcessInfo
                {
                    WorldIndex = dimensionIndex,
                    ProcessId = processId,
                    Port = assignedPort,
                    PipeName = pipeName,
                    Status = DimensionProcessStatus.Starting,
                    StartTime = DateTime.UtcNow,
                    DimensionInfo = dimensionInfo  // 关联维度信息
                };

                _worldProcesses.TryAdd(dimensionIndex, processInfo);

                // 启动子进程
                bool success = await StartChildProcessAsync(processInfo);
                if (success)
                {
                    processInfo.Status = DimensionProcessStatus.Running;
                    Log.Information($"维度 {dimensionIndex} ({dimensionInfo.Name}) 进程启动成功，端口: {assignedPort}，进程ID: {processId}");
                    return true;
                }
                else
                {
                    // 启动失败，清理资源
                    _worldProcesses.TryRemove(dimensionIndex, out _);
                    _portAllocator.ReleasePort(assignedPort);
                    Log.Error($"维度 {dimensionIndex} ({dimensionInfo.Name}) 进程启动失败");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"启动维度 {dimensionIndex} 进程时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 停止指定维度的进程
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <returns>停止是否成功</returns>
        public static async Task<bool> StopWorldProcessAsync(int dimensionIndex)
        {
            if (!_worldProcesses.TryGetValue(dimensionIndex, out var processInfo))
            {
                Log.Warning($"维度 {dimensionIndex} 的进程不存在");
                return false;
            }

            try
            {
                processInfo.Status = DimensionProcessStatus.Stopping;
                Log.Information($"正在停止维度 {dimensionIndex} 的进程...");

                // 发送关闭命令
                if (processInfo.Process != null && !processInfo.Process.HasExited)
                {
                    // 尝试优雅关闭
                    processInfo.Process.CloseMainWindow();
                    
                    // 等待进程退出
                    bool exited = processInfo.Process.WaitForExit(5000);
                    if (!exited)
                    {
                        // 强制终止
                        processInfo.Process.Kill();
                        processInfo.Process.WaitForExit(2000);
                    }
                }

                // 清理资源
                processInfo.Status = DimensionProcessStatus.Stopped;
                processInfo.StopTime = DateTime.UtcNow;
                _portAllocator.ReleasePort(processInfo.Port);

                // 从字典中移除
                _worldProcesses.TryRemove(dimensionIndex, out _);

                Log.Information($"维度 {dimensionIndex} 进程已停止");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"停止维度 {dimensionIndex} 进程时发生异常: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 生成进程ID
        /// </summary>
        private static string GenerateProcessId(int dimensionIndex)
        {
            return $"World_{dimensionIndex}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
        }

        /// <summary>
        /// 启动子进程
        /// </summary>
        private static async Task<bool> StartChildProcessAsync(DimensionProcessInfo processInfo)
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;

                // 构建命令行参数，包含维度信息
                string arguments = $"--IPCLIENT --NOGUI --DIMENSION={processInfo.WorldIndex} --PORT={processInfo.Port} --PROCESSID={processInfo.ProcessId}";

                // 如果维度有特定的世界路径，添加到参数中
                if (processInfo.DimensionInfo != null && !string.IsNullOrEmpty(processInfo.DimensionInfo.WorldPath))
                {
                    arguments += $" --DIMENSIONPATH=\"{processInfo.DimensionInfo.WorldPath}\"";
                }

                // 创建进程启动信息
                var startInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    UseShellExecute = true,
                    CreateNoWindow = false,
                    WindowStyle = ProcessWindowStyle.Minimized
                };

                string dimensionName = processInfo.DimensionInfo?.Name ?? $"维度{processInfo.WorldIndex}";
                Log.Information($"启动子进程 ({dimensionName}): {exePath} {arguments}");

                // 启动进程
                var process = new Process { StartInfo = startInfo };

                // 设置进程事件处理
                process.EnableRaisingEvents = true;
                process.Exited += (sender, e) =>
                {
                    Log.Warning($"维度 {processInfo.WorldIndex} ({dimensionName}) 进程意外退出");
                    processInfo.SetError("进程意外退出");
                };

                bool started = process.Start();
                if (started)
                {
                    processInfo.Process = process;
                    processInfo.UpdateHeartbeat();

                    // 将子进程添加到作业对象
                    bool addedToJob = JobObjectManager.AddProcessToJob(process);
                    if (addedToJob)
                    {
                        Log.Information($"子进程 {process.Id} ({dimensionName}) 已添加到作业对象 - 父进程退出时将自动销毁");
                    }
                    else
                    {
                        Log.Warning($"子进程 {process.Id} ({dimensionName}) 添加到作业对象失败 - 将依赖心跳机制");
                    }

                    // 等待一段时间确保进程启动
                    await Task.Delay(2000);

                    // 检查进程是否仍在运行
                    if (!process.HasExited)
                    {
                        Log.Information($"子进程启动成功，PID: {process.Id} ({dimensionName})");
                        return true;
                    }
                    else
                    {
                        Log.Error($"子进程启动后立即退出，退出代码: {process.ExitCode} ({dimensionName})");
                        return false;
                    }
                }
                else
                {
                    Log.Error($"无法启动子进程 ({dimensionName})");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"启动子进程时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 进程监控循环
        /// </summary>
        private static async Task ProcessMonitoringLoop(CancellationToken cancellationToken)
        {
            Log.Information("进程监控循环已启动");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // 检查所有进程状态
                    var processesToCheck = _worldProcesses.Values.ToArray();

                    foreach (var processInfo in processesToCheck)
                    {
                        await CheckProcessHealth(processInfo);
                    }

                    // 等待下一次检查
                    await Task.Delay(5000, cancellationToken); // 每5秒检查一次
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error($"进程监控循环发生异常: {ex.Message}");
                    await Task.Delay(1000, cancellationToken);
                }
            }

            Log.Information("进程监控循环已停止");
        }

        /// <summary>
        /// 检查进程健康状态
        /// </summary>
        private static async Task CheckProcessHealth(DimensionProcessInfo processInfo)
        {
            try
            {
                if (processInfo.Status == DimensionProcessStatus.Running)
                {
                    // 检查进程是否仍在运行
                    if (processInfo.Process == null || processInfo.Process.HasExited)
                    {
                        Log.Warning($"维度 {processInfo.WorldIndex} 进程已退出");
                        processInfo.SetError("进程已退出");

                        // 尝试重启
                        if (processInfo.NeedsRestart)
                        {
                            await RestartDimensionProcessAsync(processInfo);
                        }
                        return;
                    }

                    // 检查心跳超时
                    if (processInfo.IsHeartbeatTimeout())
                    {
                        Log.Warning($"维度 {processInfo.WorldIndex} 进程心跳超时");
                        processInfo.SetError("心跳超时");

                        // 尝试重启
                        if (processInfo.NeedsRestart)
                        {
                            await RestartDimensionProcessAsync(processInfo);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"检查进程 {processInfo.WorldIndex} 健康状态时发生异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 重启维度进程
        /// </summary>
        private static async Task RestartDimensionProcessAsync(DimensionProcessInfo processInfo)
        {
            try
            {
                Log.Information($"尝试重启维度 {processInfo.WorldIndex} 进程...");

                processInfo.IncrementRestartCount();

                // 停止当前进程
                await StopWorldProcessAsync(processInfo.WorldIndex);

                // 等待一段时间
                await Task.Delay(2000);

                // 重新启动
                bool success = await StartDimensionProcessAsync(processInfo.WorldIndex, processInfo.Port);
                if (success)
                {
                    Log.Information($"维度 {processInfo.WorldIndex} 进程重启成功");
                }
                else
                {
                    Log.Error($"维度 {processInfo.WorldIndex} 进程重启失败");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"重启维度 {processInfo.WorldIndex} 进程时发生异常: {ex.Message}");
            }
        }

        #endregion

        #region 公共查询方法

        /// <summary>
        /// 获取指定维度的进程信息
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <returns>进程信息，如果不存在返回null</returns>
        public static DimensionProcessInfo GetWorldProcessInfo(int dimensionIndex)
        {
            _worldProcesses.TryGetValue(dimensionIndex, out var processInfo);
            return processInfo;
        }

        /// <summary>
        /// 更新维度心跳时间
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        public static void UpdateDimensionHeartbeat(int dimensionIndex)
        {
            if (_worldProcesses.TryGetValue(dimensionIndex, out var processInfo))
            {
                processInfo.UpdateHeartbeat();

                // 如果之前是错误状态，现在收到心跳，说明恢复正常
                if (processInfo.Status == DimensionProcessStatus.Error)
                {
                    processInfo.Status = DimensionProcessStatus.Running;
                    processInfo.ErrorMessage = null;
                    Log.Information($"维度 {dimensionIndex} 进程恢复正常");
                }
            }
        }

        /// <summary>
        /// 启动所有配置的维度
        /// </summary>
        /// <param name="maxConcurrency">最大并发启动数</param>
        /// <returns>启动结果字典，Key为维度索引，Value为启动是否成功</returns>
        public static async Task<Dictionary<int, bool>> StartAllConfiguredDimensionsAsync(int maxConcurrency = 3)
        {
            var results = new Dictionary<int, bool>();
            var availableDimensions = DimensionManager.DimensionInfos;

            if (availableDimensions.Count == 0)
            {
                Log.Warning("DimensionManager中没有配置任何维度");
                return results;
            }

            Log.Information($"开始启动所有配置的维度，共 {availableDimensions.Count} 个");

            // 使用信号量控制并发数
            using (var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency))
            {
                var tasks = availableDimensions.Select(async dimension =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        Log.Information($"启动维度 {dimension.Index} ({dimension.Name})");
                        bool success = await StartDimensionProcessAsync(dimension.Index);
                        results[dimension.Index] = success;

                        if (success)
                        {
                            Log.Information($"维度 {dimension.Index} ({dimension.Name}) 启动成功");
                        }
                        else
                        {
                            Log.Error($"维度 {dimension.Index} ({dimension.Name}) 启动失败");
                        }

                        return success;
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);
            }

            int successCount = results.Values.Count(success => success);
            Log.Information($"维度启动完成: {successCount}/{availableDimensions.Count} 成功");

            return results;
        }

        /// <summary>
        /// 检查指定维度是否正在运行
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <returns>是否正在运行</returns>
        public static bool IsWorldRunning(int dimensionIndex)
        {
            var processInfo = GetWorldProcessInfo(dimensionIndex);
            return processInfo?.IsRunning ?? false;
        }

        /// <summary>
        /// 获取所有正在运行的维度索引
        /// </summary>
        /// <returns>正在运行的维度索引列表</returns>
        public static List<int> GetRunningWorldIndices()
        {
            return _worldProcesses.Values
                .Where(info => info.IsRunning)
                .Select(info => info.WorldIndex)
                .ToList();
        }

        /// <summary>
        /// 批量启动多个维度
        /// </summary>
        /// <param name="worldIndices">要启动的维度索引列表</param>
        /// <param name="maxConcurrency">最大并发启动数</param>
        /// <returns>启动结果字典</returns>
        public static async Task<Dictionary<int, bool>> StartMultipleWorldsAsync(IEnumerable<int> worldIndices, int maxConcurrency = 3)
        {
            var results = new Dictionary<int, bool>();
            var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);

            var tasks = worldIndices.Select(async dimensionIndex =>
            {
                await semaphore.WaitAsync();
                try
                {
                    bool success = await StartDimensionProcessAsync(dimensionIndex);
                    lock (results)
                    {
                        results[dimensionIndex] = success;
                    }
                    return new { WorldIndex = dimensionIndex, Success = success };
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
            return results;
        }

        /// <summary>
        /// 批量停止多个维度
        /// </summary>
        /// <param name="worldIndices">要停止的维度索引列表</param>
        /// <returns>停止结果字典</returns>
        public static async Task<Dictionary<int, bool>> StopMultipleWorldsAsync(IEnumerable<int> worldIndices)
        {
            var results = new Dictionary<int, bool>();

            var tasks = worldIndices.Select(async dimensionIndex =>
            {
                bool success = await StopWorldProcessAsync(dimensionIndex);
                lock (results)
                {
                    results[dimensionIndex] = success;
                }
                return new { WorldIndex = dimensionIndex, Success = success };
            });

            await Task.WhenAll(tasks);
            return results;
        }

        /// <summary>
        /// 获取系统资源使用统计
        /// </summary>
        /// <returns>资源使用统计信息</returns>
        public static MultiWorldResourceStatistics GetResourceStatistics()
        {
            var statistics = new MultiWorldResourceStatistics
            {
                TotalProcesses = _worldProcesses.Count,
                RunningProcesses = RunningProcessCount,
                PortStatistics = _portAllocator.GetUsageStatistics(),
                ProcessDetails = _worldProcesses.Values.ToList()
            };

            return statistics;
        }

        /// <summary>
        /// 更新指定维度的心跳
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        public static void UpdateWorldHeartbeat(int dimensionIndex)
        {
            if (_worldProcesses.TryGetValue(dimensionIndex, out var processInfo))
            {
                processInfo.UpdateHeartbeat();
            }
        }

        /// <summary>
        /// 强制终止指定维度的进程
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <returns>终止是否成功</returns>
        public static async Task<bool> ForceKillWorldProcessAsync(int dimensionIndex)
        {
            if (!_worldProcesses.TryGetValue(dimensionIndex, out var processInfo))
            {
                Log.Warning($"维度 {dimensionIndex} 的进程不存在");
                return false;
            }

            try
            {
                Log.Warning($"强制终止维度 {dimensionIndex} 的进程...");

                if (processInfo.Process != null && !processInfo.Process.HasExited)
                {
                    processInfo.Process.Kill();
                    processInfo.Process.WaitForExit(5000);
                }

                processInfo.Status = DimensionProcessStatus.Stopped;
                processInfo.StopTime = DateTime.UtcNow;
                _portAllocator.ReleasePort(processInfo.Port);
                _worldProcesses.TryRemove(dimensionIndex, out _);

                Log.Information($"维度 {dimensionIndex} 进程已被强制终止");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"强制终止维度 {dimensionIndex} 进程时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 重启指定维度的进程
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        /// <returns>重启是否成功</returns>
        public static async Task<bool> RestartDimensionProcessAsync(int dimensionIndex)
        {
            Log.Information($"重启维度 {dimensionIndex} 的进程...");

            var processInfo = GetWorldProcessInfo(dimensionIndex);
            int port = processInfo?.Port ?? 0;

            // 停止当前进程
            bool stopSuccess = await StopWorldProcessAsync(dimensionIndex);
            if (!stopSuccess)
            {
                Log.Warning($"停止维度 {dimensionIndex} 进程失败，尝试强制终止");
                await ForceKillWorldProcessAsync(dimensionIndex);
            }

            // 等待一段时间
            await Task.Delay(2000);

            // 重新启动
            bool startSuccess = await StartDimensionProcessAsync(dimensionIndex, port);
            if (startSuccess)
            {
                Log.Information($"维度 {dimensionIndex} 进程重启成功");
                return true;
            }
            else
            {
                Log.Error($"维度 {dimensionIndex} 进程重启失败");
                return false;
            }
        }

        /// <summary>
        /// 检查系统资源是否足够启动新进程
        /// </summary>
        /// <returns>是否有足够资源</returns>
        public static bool HasSufficientResources()
        {
            try
            {
                // 检查端口资源
                if (_portAllocator.AvailablePortCount <= 0)
                {
                    Log.Warning("没有可用端口");
                    return false;
                }

                // 检查进程数量限制
                if (RunningProcessCount >= 20) // 最大20个并发进程
                {
                    Log.Warning($"进程数量已达上限: {RunningProcessCount}/20");
                    return false;
                }

                // 检查内存使用情况（简单检查）
                long availableMemory = GC.GetTotalMemory(false);
                if (availableMemory > 2L * 1024 * 1024 * 1024) // 2GB
                {
                    Log.Warning($"内存使用过高: {availableMemory / 1024 / 1024}MB");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"检查系统资源时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 清理僵尸进程
        /// </summary>
        public static async Task CleanupZombieProcesses()
        {
            Log.Information("开始清理僵尸进程...");

            var processesToCleanup = new List<int>();

            foreach (var kvp in _worldProcesses)
            {
                var processInfo = kvp.Value;

                // 检查进程是否已退出但状态未更新
                if (processInfo.Process != null && processInfo.Process.HasExited &&
                    processInfo.Status == DimensionProcessStatus.Running)
                {
                    Log.Warning($"发现僵尸进程: 维度 {processInfo.WorldIndex}");
                    processesToCleanup.Add(processInfo.WorldIndex);
                }
            }

            // 清理僵尸进程
            foreach (var dimensionIndex in processesToCleanup)
            {
                await StopWorldProcessAsync(dimensionIndex);
            }

            if (processesToCleanup.Count > 0)
            {
                Log.Information($"清理了 {processesToCleanup.Count} 个僵尸进程");
            }
            else
            {
                Log.Information("没有发现僵尸进程");
            }
        }

        #endregion
    }

    /// <summary>
    /// 多维度资源使用统计信息
    /// </summary>
    public class MultiWorldResourceStatistics
    {
        /// <summary>
        /// 总进程数
        /// </summary>
        public int TotalProcesses { get; set; }

        /// <summary>
        /// 运行中的进程数
        /// </summary>
        public int RunningProcesses { get; set; }

        /// <summary>
        /// 端口使用统计
        /// </summary>
        public PortUsageStatistics PortStatistics { get; set; }

        /// <summary>
        /// 进程详细信息列表
        /// </summary>
        public List<DimensionProcessInfo> ProcessDetails { get; set; }

        /// <summary>
        /// 系统负载百分比
        /// </summary>
        public double SystemLoadPercentage => PortStatistics?.UsagePercentage ?? 0;

        public override string ToString()
        {
            return $"多维度统计: {RunningProcesses}/{TotalProcesses} 进程运行中, {PortStatistics}";
        }
    }
}
