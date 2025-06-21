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
                                WorldsManager.StartWorldByIndex(0);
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
                    Log.Information($"[服务器] 收到消息: {message.Content}");

                    // 根据消息类型处理
                    switch (message.Type)
                    {
                        case IpcCommandType.Log:
                            Log.Information($"[客户端日志]: {message.Content}");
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
                        Arguments = "--IPCLIENT",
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

        public static async Task SendIPCMessage(IpcMessage ipcMessage)
        {
            if (IsIPClient)
            {
                await _client.SendMessageAsync(ipcMessage);
            }
            else
            {
                foreach (string clientId in _server.GetClients().Keys)
                {
                    await _server.SendMessageAsync(clientId, ipcMessage);
                }
            }
        }
    }
}
