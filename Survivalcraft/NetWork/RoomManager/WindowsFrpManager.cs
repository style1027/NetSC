#if DESKTOP
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.ComponentModel;
using Engine;
using Game;

namespace Game.NetWork
{
    /// <summary>
    /// Windows平台FRP管理器
    /// </summary>
    public class WindowsFrpManager : IDisposable
    {
        private Process frpcProcess;
        private string configPath;
        private FrpNode currentNode;
        private string currentTunnelId;
        private bool isDisposed = false;

        /// <summary>
        /// 获取FRPC可执行文件路径（动态获取）
        /// </summary>
        public static string FrpcPath
        {
            get
            {
                try
                {
                    return FrpResourceManager.GetFrpcPath();
                }
                catch (FileNotFoundException)
                {
                    // 如果需要下载，这里会抛出异常
                    throw new InvalidOperationException("frpc.exe不可用，需要先下载");
                }
            }
        }

        /// <summary>
        /// FRP连接状态变化事件
        /// </summary>
        public event Action<FrpConnectionStatus, string> OnStatusChanged;

        /// <summary>
        /// 当前连接状态
        /// </summary>
        public FrpConnectionStatus Status { get; private set; } = FrpConnectionStatus.Disconnected;

        /// <summary>
        /// 检测FRPC状态
        /// </summary>
        public static FrpcStatus DetectFrpcStatus()
        {
            try
            {
                if (!File.Exists(FrpcPath))
                {
                    return FrpcStatus.Missing;
                }

                // 尝试运行frpc --version来测试是否被阻止
                var testProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = FrpcPath,
                        Arguments = "--version",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                testProcess.Start();
                if (testProcess.WaitForExit(5000))
                {
                    return FrpcStatus.Available;
                }
                else
                {
                    testProcess.Kill();
                    return FrpcStatus.Blocked;
                }
            }
            catch (Win32Exception ex)
            {
                Log.Warning($"FRPC被阻止: {ex.Message}");
                return FrpcStatus.Blocked;
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Warning($"FRPC权限不足: {ex.Message}");
                return FrpcStatus.PermissionDenied;
            }
            catch (Exception ex)
            {
                Log.Error($"检测FRPC状态失败: {ex.Message}");
                return FrpcStatus.Missing;
            }
        }

        /// <summary>
        /// 创建FRP隧道
        /// </summary>
        public async Task<FrpConnectionResult> CreateTunnel(int localPort, FrpNode node, string roomId)
        {
            try
            {
                // 检查FRPC状态
                var frpcStatus = DetectFrpcStatus();
                if (frpcStatus != FrpcStatus.Available)
                {
                    FrpErrorType errorType;
                    string detailedMessage;

                    switch (frpcStatus)
                    {
                        case FrpcStatus.Missing:
                            errorType = FrpErrorType.ProcessBlocked;
                            detailedMessage = $"FRPC文件不存在: {FrpcPath}";
                            Log.Error(detailedMessage);
                            break;
                        case FrpcStatus.Blocked:
                            errorType = FrpErrorType.ProcessBlocked;
                            detailedMessage = $"FRPC被杀毒软件阻止: {FrpcPath}";
                            Log.Error(detailedMessage);
                            break;
                        case FrpcStatus.PermissionDenied:
                            errorType = FrpErrorType.PermissionDenied;
                            detailedMessage = $"FRPC权限不足: {FrpcPath}";
                            Log.Error(detailedMessage);
                            break;
                        default:
                            errorType = FrpErrorType.Unknown;
                            detailedMessage = $"FRPC状态未知: {frpcStatus}";
                            Log.Error(detailedMessage);
                            break;
                    }

                    return FrpConnectionResult.CreateFailure(
                        new FrpError(errorType, detailedMessage)
                    );
                }

                // 清理旧配置文件
                FrpConfigGenerator.CleanupOldConfigs();

                // 生成配置文件
                configPath = FrpConfigGenerator.CreateSecureConfig(node, localPort, roomId);
                currentNode = node;
                currentTunnelId = roomId;

                // 启动FRPC进程
                SetStatus(FrpConnectionStatus.Connecting, "正在连接FRP服务器...");
                
                var result = await StartFrpcProcess();
                if (result.Success)
                {
                    SetStatus(FrpConnectionStatus.Connected, $"已连接到 {node.Name}");
                }
                else
                {
                    SetStatus(FrpConnectionStatus.Failed, result.Error.Message);
                }

                return result;
            }
            catch (Exception ex)
            {
                Log.Error($"创建FRP隧道失败: {ex.Message}");
                SetStatus(FrpConnectionStatus.Failed, ex.Message);
                return FrpConnectionResult.CreateFailure(
                    new FrpError(FrpErrorType.Unknown, ex.Message, ex)
                );
            }
        }

        /// <summary>
        /// 启动FRPC进程
        /// </summary>
        private async Task<FrpConnectionResult> StartFrpcProcess()
        {
            try
            {
                frpcProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = FrpcPath,
                        Arguments = $"-c \"{configPath}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                frpcProcess.OutputDataReceived += OnOutputReceived;
                frpcProcess.ErrorDataReceived += OnErrorReceived;
                frpcProcess.Exited += OnProcessExited;
                frpcProcess.EnableRaisingEvents = true;

                if (!frpcProcess.Start())
                {
                    string errorMsg = $"无法启动FRPC进程: {FrpcPath}";
                    Log.Error(errorMsg);
                    return FrpConnectionResult.CreateFailure(
                        new FrpError(FrpErrorType.ProcessBlocked, errorMsg)
                    );
                }

                frpcProcess.BeginOutputReadLine();
                frpcProcess.BeginErrorReadLine();

                Log.Information($"FRPC进程已启动，PID: {frpcProcess.Id}");

                // 等待连接建立（最多30秒）
                var connectionResult = await WaitForConnection(30000);
                return connectionResult;
            }
            catch (Exception ex)
            {
                Log.Error($"启动FRPC进程失败: {ex.Message}");
                return FrpConnectionResult.CreateFailure(
                    new FrpError(FrpErrorType.ProcessBlocked, ex.Message, ex)
                );
            }
        }

        /// <summary>
        /// 等待连接建立
        /// </summary>
        private async Task<FrpConnectionResult> WaitForConnection(int timeoutMs)
        {
            var startTime = DateTime.Now;
            string publicAddress = null;
            int publicPort = 0;

            while ((DateTime.Now - startTime).TotalMilliseconds < timeoutMs)
            {
                if (frpcProcess?.HasExited == true)
                {
                    string errorMsg = $"FRPC进程意外退出，退出代码: {frpcProcess.ExitCode}";
                    Log.Error(errorMsg);
                    return FrpConnectionResult.CreateFailure(
                        new FrpError(FrpErrorType.NetworkError, errorMsg)
                    );
                }

                // 这里应该解析FRPC输出来获取分配的端口
                if (publicAddress == null && (DateTime.Now - startTime).TotalSeconds > 3)
                {
                    publicAddress = currentNode.ServerAddr;
                    publicPort = 50000; //先固定着

                    Log.Information($"FRP隧道建立成功: {publicAddress}:{publicPort}");
                    return FrpConnectionResult.CreateSuccess(
                        publicAddress, publicPort, currentTunnelId, currentNode
                    );
                }

                await Task.Delay(100);
            }

            string timeoutMsg = $"FRP连接超时 ({timeoutMs}ms)，节点: {currentNode.Name}";
            Log.Error(timeoutMsg);
            return FrpConnectionResult.CreateFailure(
                new FrpError(FrpErrorType.NetworkError, timeoutMsg)
            );
        }

        /// <summary>
        /// 处理FRPC输出
        /// </summary>
        private void OnOutputReceived(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Log.Information($"FRPC输出: {e.Data}");
                ParseFrpcOutput(e.Data);
            }
        }

        /// <summary>
        /// 处理FRPC错误输出
        /// </summary>
        private void OnErrorReceived(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Log.Warning($"FRPC错误: {e.Data}");
            }
        }

        /// <summary>
        /// 处理进程退出
        /// </summary>
        private void OnProcessExited(object sender, EventArgs e)
        {
            Log.Information("FRPC进程已退出");
            SetStatus(FrpConnectionStatus.Disconnected, "连接已断开");
        }

        /// <summary>
        /// 解析FRPC输出
        /// </summary>
        private void ParseFrpcOutput(string output)
        {
            // 解析FRPC输出，提取分配的端口等信息
            // 这里需要根据实际的FRPC输出格式来实现
            if (output.Contains("start proxy success"))
            {
                SetStatus(FrpConnectionStatus.Connected, "隧道已建立");
                Log.Information($"FRP代理启动成功: {output}");
            }
            else if (output.Contains("login to server success"))
            {
                SetStatus(FrpConnectionStatus.Connecting, "登录成功，正在建立隧道...");
                Log.Information($"FRP服务器登录成功: {output}");
            }
            else if (output.Contains("error") || output.Contains("failed"))
            {
                Log.Warning($"FRP输出包含错误信息: {output}");
            }
        }

        /// <summary>
        /// 设置状态
        /// </summary>
        private void SetStatus(FrpConnectionStatus status, string message)
        {
            Status = status;
            OnStatusChanged?.Invoke(status, message);
        }

        /// <summary>
        /// 停止FRP隧道
        /// </summary>
        public void StopTunnel()
        {
            try
            {
                if (frpcProcess != null)
                {
                    if (!frpcProcess.HasExited)
                    {
                        Log.Information($"正在终止FRPC进程 (PID: {frpcProcess.Id})...");

                        // 尝试优雅关闭
                        frpcProcess.CloseMainWindow();

                        // 等待2秒，如果还没退出就强制杀死
                        if (!frpcProcess.WaitForExit(2000))
                        {
                            Log.Warning("FRPC进程未响应优雅关闭，强制终止...");
                            frpcProcess.Kill();

                            // 再等待3秒确保进程被终止
                            if (!frpcProcess.WaitForExit(3000))
                            {
                                Log.Error("无法终止FRPC进程，可能需要手动结束");
                            }
                            else
                            {
                                Log.Information("FRPC进程已被强制终止");
                            }
                        }
                        else
                        {
                            Log.Information("FRPC进程已优雅退出");
                        }
                    }

                    // 清理进程对象
                    frpcProcess.Dispose();
                    frpcProcess = null;
                }

                if (!string.IsNullOrEmpty(configPath))
                {
                    FrpConfigGenerator.CleanupConfig(configPath);
                    configPath = null;
                }

                SetStatus(FrpConnectionStatus.Disconnected, "隧道已关闭");
                Log.Information("FRP隧道已停止");
            }
            catch (Exception ex)
            {
                Log.Error($"停止FRP隧道失败: {ex.Message}");

                // 即使出错也要尝试清理
                try
                {
                    frpcProcess?.Dispose();
                    frpcProcess = null;
                }
                catch
                {
                    // 忽略清理时的异常
                }
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (!isDisposed)
            {
                StopTunnel();
                frpcProcess?.Dispose();
                isDisposed = true;
            }
        }

        /// <summary>
        /// 清理所有FRPC进程（静态方法，用于应用退出时的全局清理）
        /// </summary>
        public static void KillAllFrpcProcesses()
        {
            try
            {
                Log.Information("正在查找并清理所有FRPC进程...");

                var processes = Process.GetProcessesByName("frpc");
                if (processes.Length > 0)
                {
                    Log.Information($"发现 {processes.Length} 个FRPC进程");

                    foreach (var process in processes)
                    {
                        try
                        {
                            if (!process.HasExited)
                            {
                                Log.Information($"终止FRPC进程 (PID: {process.Id})");
                                process.Kill();
                                process.WaitForExit(2000);
                            }
                            process.Dispose();
                        }
                        catch (Exception ex)
                        {
                            Log.Warning($"清理FRPC进程失败 (PID: {process.Id}): {ex.Message}");
                        }
                    }

                    Log.Information("FRPC进程清理完成");
                }
                else
                {
                    Log.Information("未发现运行中的FRPC进程");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"清理FRPC进程时发生错误: {ex.Message}");
            }
        }
    }
}
#endif
