using Engine;
using Game.IPC;
using Game.NetWork;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game
{
    public class IPCManager
    {
        public static bool IsIPClient;
        private static IpcClient _client;
        private static IpcServer _server;

        public static async Task InitializeAsync()
        {
            if (!DimensionManager.UseDimension)
            {
                // 不启用维度时，禁用IPC交互
                return;
            }

            if (IsIPClient)
            {
                await InitializeClientAsync();
            }
            else
            {
                await InitializeServerAsync();
            }

            // 初始化日志系统 子进程->父进程
            Log.LogSinks.Add(new IpcLogSink());
        }

        private static async Task InitializeClientAsync()
        {
            try
            {
                // 如果是IPC客户端模式，初始化IPC客户端
                // 使用命令行参数中的维度索引来生成唯一的管道名称
                int dimensionIndex = Program.ArgumentParser?.DimensionIndex ?? 0;
                string pipeName = IpcHelper.GeneratePipeName($"Client_{dimensionIndex}");
                _client = new IpcClient(pipeName);

                Log.Information($"[子进程] 初始化IPC客户端，维度索引: {dimensionIndex}，管道名称: {pipeName}");

                // 设置客户端事件处理
                _client.Connected += () =>
                {
                    Log.Information("客户端: 已连接到服务器");
                };

                _client.Disconnected += () =>
                {
                    Log.Information("客户端: 已断开连接");
                };

                _client.MessageReceived += async (message) =>
                {
                    Log.Information($"客户端: 收到消息 - {message.Content}");

                    switch (message.Type)
                    {
                        case IpcCommandType.Execute:
                            Log.Information($"[客户端] 执行命令: {message.Content}");
                            if (message.Content == "StartDimension")
                            {
                                DimensionLauncher.StartDimensionByIndex(0);
                            }
                            var execReply = message.CreateResponse("命令执行成功");
                            await _client.SendMessageAsync(execReply);
                            break;

                        case IpcCommandType.Shutdown:
                            Log.Information("[客户端] 收到关闭命令");
                            await ShutdownAsync();
                            return;

                        case IpcCommandType.Message:
                            // 处理父进程的反向心跳
                            if (message.Content.StartsWith("ParentHeartbeat_World_"))
                            {
                                string dimensionIndexStr = message.Content.Replace("ParentHeartbeat_World_", "");
                                if (int.TryParse(dimensionIndexStr, out int parentWorldIndex))
                                {
                                    UpdateParentHeartbeat();
                                    Log.Information($"[子进程] 收到父进程心跳，维度索引: {parentWorldIndex}");
                                }
                            }
                            else if (message.Content == "ParentHeartbeat_Broadcast")
                            {
                                // 处理父进程广播心跳
                                UpdateParentHeartbeat();
                                Log.Information($"[子进程] 收到父进程广播心跳");
                            }
                            break;
                    }
                };

                // 连接到服务器
                bool connected = await _client.ConnectAsync();
                if (connected)
                {
                    Log.Information("客户端连接成功");

                    // 发送测试消息
                    var testMessage = new IpcMessage
                    {
                        Type = IpcCommandType.Message,
                        Content = "测试客户端启动成功",
                        SenderId = "TestClient"
                    };

                    await _client.SendMessageAsync(testMessage);

                    // 启动心跳发送
                    StartHeartbeatSender(dimensionIndex);
                }
                else
                {
                    Log.Error("客户端连接失败");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"初始化IPC客户端失败: {ex.Message}");
            }
        }

        private static async Task InitializeServerAsync()
        {
            try
            {
                // 否则初始化IPC服务器
                string pipeName = IpcHelper.GeneratePipeName();
                _server = new IpcServer(pipeName);

                // 设置消息处理
                _server.ClientConnected += (clientId, client) =>
                {
                    Log.Information($"[服务器] 客户端已连接: {clientId}");
                };

                _server.ClientDisconnected += (clientId) =>
                {
                    Log.Information($"[服务器] 客户端已断开: {clientId}");
                };

                _server.MessageReceived += async (clientId, message) =>
                {
                    // Log.Information($"[服务器] 收到消息: {message.Content}");

                    // 根据消息类型处理
                    switch (message.Type)
                    {
                        case IpcCommandType.Log:
                            // 处理来自子进程的日志消息
                            if (message is LogMessage logMsg)
                            {
                                // 在父进程中显示子进程的日志，添加前缀标识
                                string formattedLog = $"[子进程-{logMsg.ProcessId}] {logMsg.LogContent}";
                                Log.Information(formattedLog);
                            }
                            break;

                        case IpcCommandType.Message:
                            // 处理普通消息
                            if (message.Content.StartsWith("Heartbeat_World_"))
                            {
                                // 处理子进程心跳消息
                                string dimensionIndexStr = message.Content.Replace("Heartbeat_World_", "");
                                if (int.TryParse(dimensionIndexStr, out int dimensionIndex))
                                {
                                    // 更新对应维度的心跳时间
                                    DimensionProcessManager.UpdateDimensionHeartbeat(dimensionIndex);
                                    Log.Information($"[服务器] 收到维度 {dimensionIndex} 心跳");

                                    // 发送反向心跳响应
                                    var parentHeartbeatResponse = new IpcMessage
                                    {
                                        Type = IpcCommandType.Message,
                                        Content = $"ParentHeartbeat_World_{dimensionIndex}",
                                        SenderId = "ParentProcess"
                                    };
                                    await _server.SendMessageAsync(clientId, parentHeartbeatResponse);
                                }
                            }
                            else
                            {
                                Log.Information($"[服务器] 收到子进程消息: {message.Content}");
                            }
                            break;

                        case IpcCommandType.Execute:
                            Log.Information($"[服务器] 执行命令: {message.Content}");
                            if (message.Content == "DimensionStarted")
                            {
                                // 告诉主进程的UI界面子进程的维度已经加载完了
                                Log.Information("[服务器] 子进程维度启动完成，通知UI界面");
                                DimensionLoadingManager.OnDimensionStarted();
                            }
                            break;
                        default:
                            Log.Information($"[服务器] 收到未知类型消息: {message.Type} - {message.Content}");
                            break;
                    }
                };

                await _server.StartAsync();
                Log.Information("IPC服务器启动成功");

                // 启动父进程心跳发送器
                StartParentHeartbeatSender();

                // 然后启动子进程
                if (DimensionManager.UseDimension)
                {
                    // 使用新的多维度进程管理器
                    Log.Information("使用多维度进程管理器启动子进程");
                    DimensionProcessManager.Initialize();
                    await Task.Delay(500); // 等待初始化完成

                    // 根据DimensionManager配置启动维度
                    var availableDimensions = DimensionManager.DimensionInfos;
                    if (availableDimensions.Count > 0)
                    {
                        Log.Information($"发现 {availableDimensions.Count} 个配置的维度");

                        foreach (var dimension in availableDimensions)
                        {
                            Log.Information($"启动维度 {dimension.Index} ({dimension.Name})");

                            bool success = await DimensionProcessManager.StartDimensionProcessAsync(dimension.Index);
                            if (!success)
                            {
                                Log.Error($"启动维度 {dimension.Index} ({dimension.Name}) 失败");
                            }
                        }
                    }
                    else
                    {
                        Log.Error("DimensionManager中没有配置任何维度信息");
                    }
                }
                else
                {
                    Log.Information("维度管理已禁用，跳过子进程启动");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"初始化IPC服务器失败: {ex.Message}");
            }
        }

        public static async Task ShutdownAsync()
        {
            try
            {
                // 首先关闭多维度进程管理器
                Log.Information("关闭多维度进程管理器...");
                await ProcessManager.CleanupAsync();

                if (_server != null)
                {
                    // 停止父进程心跳发送器
                    StopParentHeartbeatSender();

                    await _server.StopAsync();
                    _server.Dispose();
                    _server = null;
                }

                if (_client != null)
                {
                    // 停止心跳发送器
                    StopHeartbeatSender();

                    await _client.DisconnectAsync();
                    _client.Dispose();
                    _client = null;
                }

                Log.Information("IPCManager已关闭");
            }
            catch (Exception ex)
            {
                Log.Error($"关闭IPCManager时发生错误: {ex.Message}");
            }
        }

        // 保持向后兼容性的同步方法
        public static void Initialize()
        {
            Task.Run(async () => await InitializeAsync());
        }

        /// <summary>
        /// 发送IPC消息
        /// </summary>
        /// <param name="ipcMessage">要发送的IPC消息</param>
        public static async Task SendIPCMessage(IpcMessage ipcMessage)
        {
            try
            {
                if (IsIPClient && _client != null && _client.IsConnected)
                {
                    await _client.SendMessageAsync(ipcMessage);
                }
                else if (!IsIPClient && _server != null)
                {
                    // 向所有连接的客户端发送消息
                    var clients = _server.GetClients();
                    foreach (var clientId in clients.Keys)
                    {
                        await _server.SendMessageAsync(clientId, ipcMessage);
                    }
                }
            }
            catch (Exception ex)
            {
                // 避免在日志发送时引起递归错误
                Debug.WriteLine($"发送IPC消息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送日志消息到父进程（仅子进程可用）
        /// </summary>
        /// <param name="message">日志消息</param>
        public static async Task SendLogMessage(string message)
        {
            if (!IsIPClient)
                return;

            try
            {
                var logMessage = new LogMessage(message);
                await SendIPCMessage(logMessage);
            }
            catch (Exception ex)
            {
                // 避免在日志发送时引起递归错误
                Debug.WriteLine($"发送日志消息失败: {ex.Message}");
            }
        }

        #region 心跳机制

        private static System.Threading.Timer _heartbeatTimer;
        private static System.Threading.Timer _parentHeartbeatMonitor;
        private static System.Threading.Timer _parentHeartbeatSender;
        private static int _currentWorldIndex;
        private static DateTime _lastParentHeartbeat = DateTime.UtcNow;
        private static readonly object _heartbeatLock = new object();

        /// <summary>
        /// 启动心跳发送器
        /// </summary>
        /// <param name="dimensionIndex">维度索引</param>
        private static void StartHeartbeatSender(int dimensionIndex)
        {
            if (!IsIPClient)
                return;

            _currentWorldIndex = dimensionIndex;

            // 每10秒发送一次心跳
            _heartbeatTimer = new System.Threading.Timer(SendHeartbeat, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));

            // 启动父进程心跳监控（每15秒检查一次，60秒超时）
            _parentHeartbeatMonitor = new System.Threading.Timer(CheckParentHeartbeat, null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15));

            Log.Information($"[子进程] 启动心跳发送器和父进程监控，维度索引: {dimensionIndex}");
        }

        /// <summary>
        /// 发送心跳消息
        /// </summary>
        /// <param name="state">定时器状态</param>
        private static async void SendHeartbeat(object state)
        {
            try
            {
                if (_client != null && _client.IsConnected)
                {
                    var heartbeatMessage = new IpcMessage
                    {
                        Type = IpcCommandType.Message,
                        Content = $"Heartbeat_World_{_currentWorldIndex}",
                        SenderId = $"World_{_currentWorldIndex}"
                    };

                    await _client.SendMessageAsync(heartbeatMessage);
                    Log.Information($"[子进程] 发送心跳，维度索引: {_currentWorldIndex}");
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[子进程] 发送心跳失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新父进程心跳时间
        /// </summary>
        private static void UpdateParentHeartbeat()
        {
            lock (_heartbeatLock)
            {
                _lastParentHeartbeat = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// 检查父进程心跳
        /// </summary>
        /// <param name="state">定时器状态</param>
        private static void CheckParentHeartbeat(object state)
        {
            try
            {
                lock (_heartbeatLock)
                {
                    var timeSinceLastHeartbeat = DateTime.UtcNow - _lastParentHeartbeat;

                    // 如果超过60秒没有收到父进程心跳，认为父进程已经异常退出
                    if (timeSinceLastHeartbeat.TotalSeconds > 60)
                    {
                        Log.Warning($"[子进程] 父进程心跳超时 ({timeSinceLastHeartbeat.TotalSeconds:F1}秒)，子进程即将退出");

                        // 异步执行退出操作，避免在定时器回调中阻塞
                        Task.Run(async () =>
                        {
                            try
                            {
                                Log.Information("[子进程] 检测到父进程异常，开始清理并退出");
                                await ShutdownAsync();

                                // 强制退出进程
                                Environment.Exit(0);
                            }
                            catch (Exception ex)
                            {
                                Log.Error($"[子进程] 退出过程中发生异常: {ex.Message}");
                                Environment.Exit(1);
                            }
                        });

                        return;
                    }

                    Log.Information($"[子进程] 父进程心跳正常，距离上次: {timeSinceLastHeartbeat.TotalSeconds:F1}秒");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[子进程] 检查父进程心跳时发生异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 启动父进程心跳发送器（服务器端）
        /// </summary>
        private static void StartParentHeartbeatSender()
        {
            if (IsIPClient)
                return;

            // 每20秒向所有连接的子进程发送心跳
            _parentHeartbeatSender = new System.Threading.Timer(SendParentHeartbeat, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20));

            Log.Information("[父进程] 启动父进程心跳发送器");
        }

        /// <summary>
        /// 发送父进程心跳到所有子进程
        /// </summary>
        /// <param name="state">定时器状态</param>
        private static async void SendParentHeartbeat(object state)
        {
            try
            {
                if (_server != null)
                {
                    var clients = _server.GetClients();
                    foreach (var clientId in clients.Keys)
                    {
                        var parentHeartbeatMessage = new IpcMessage
                        {
                            Type = IpcCommandType.Message,
                            Content = "ParentHeartbeat_Broadcast",
                            SenderId = "ParentProcess"
                        };

                        await _server.SendMessageAsync(clientId, parentHeartbeatMessage);
                    }

                    if (clients.Count > 0)
                    {
                        Log.Information($"[父进程] 发送心跳到 {clients.Count} 个子进程");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[父进程] 发送心跳失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 停止心跳发送器
        /// </summary>
        private static void StopHeartbeatSender()
        {
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;

            _parentHeartbeatMonitor?.Dispose();
            _parentHeartbeatMonitor = null;

            Log.Information("[子进程] 停止心跳发送器和父进程监控");
        }

        /// <summary>
        /// 停止父进程心跳发送器
        /// </summary>
        private static void StopParentHeartbeatSender()
        {
            _parentHeartbeatSender?.Dispose();
            _parentHeartbeatSender = null;

            Log.Information("[父进程] 停止父进程心跳发送器");
        }

        #endregion
    }
}
