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

        /// <summary>
        /// 子进程世界启动完成事件
        /// </summary>
        public static event Action WorldStartedEvent;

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
                string pipeName = IpcHelper.GeneratePipeName("Client_0");
                _client = new IpcClient(pipeName);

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
                            if (message.Content == "StartWorld")
                            {
                                WorldLauncher.StartWorldByIndex(0);
                            }
                            var execReply = message.CreateResponse("命令执行成功");
                            await _client.SendMessageAsync(execReply);
                            break;

                        case IpcCommandType.Shutdown:
                            Log.Information("[客户端] 收到关闭命令");
                            await ShutdownAsync();
                            return;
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
                            Log.Information($"[服务器] 收到子进程消息: {message.Content}");
                            break;

                        case IpcCommandType.Execute:
                            Log.Information($"[服务器] 执行命令: {message.Content}");
                            if (message.Content == "WorldStarted")
                            {
                                // 告诉主进程的UI界面子进程的世界已经加载完了
                                Log.Information("[服务器] 子进程世界启动完成，通知UI界面");
                                WorldStartedEvent?.Invoke();
                            }
                            break;
                        default:
                            Log.Information($"[服务器] 收到未知类型消息: {message.Type} - {message.Content}");
                            break;
                    }
                };

                await _server.StartAsync();
                Log.Information("IPC服务器启动成功");

                // 然后启动子进程
                await StartClientProcessAsync();
            }
            catch (Exception ex)
            {
                Log.Error($"初始化IPC服务器失败: {ex.Message}");
            }
        }

        private static async Task StartClientProcessAsync()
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

                Log.Information("启动客户端进程...");
                clientProcess.Start();

                // 等待一段时间确保进程启动
                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                Log.Error($"启动客户端进程失败: {ex.Message}");
            }
        }

        public static async Task ShutdownAsync()
        {
            try
            {
                if (_server != null)
                {
                    await _server.StopAsync();
                    _server.Dispose();
                    _server = null;
                }

                if (_client != null)
                {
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

        public static void OnWorldLoaded()
        {
            if (IsIPClient)
            {
                // 子进程世界启动完成，通知父进程
                var worldStartedCommand = new IpcMessage()
                {
                    Type = IpcCommandType.Execute,
                    Content = "WorldStarted",
                    SenderId = "ChildServer"
                };

                Log.Information("[子进程] 世界启动完成，发送WorldStarted消息到父进程");
                Task.Run(async () =>
                {
                    try
                    {
                        await SendIPCMessage(worldStartedCommand);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"发送WorldStarted消息失败: {ex.Message}");
                    }
                });
            }
        }
    }
}
