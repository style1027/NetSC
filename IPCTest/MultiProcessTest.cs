using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Game.IPC;

namespace IPCTest
{
    /// <summary>
    /// 真正的多进程IPC测试
    /// </summary>
    public static class MultiProcessTest
    {
        /// <summary>
        /// 运行服务器进程测试
        /// </summary>
        public static async Task RunServerProcess()
        {
            Console.WriteLine("=== IPC服务器进程 ===");
            Console.WriteLine($"进程ID: {Process.GetCurrentProcess().Id}");
            
            string pipeName = IpcHelper.GeneratePipeName("MultiProcessTest");
            
            using (var server = new IpcServer(pipeName))
            {
                Console.WriteLine($"服务器启动，管道名称: {pipeName}");
                
                // 设置消息处理
                server.ClientConnected += (clientId, client) =>
                {
                    Console.WriteLine($"[服务器] 客户端已连接: {clientId}");
                };
                
                server.ClientDisconnected += (clientId) =>
                {
                    Console.WriteLine($"[服务器] 客户端已断开: {clientId}");
                };
                
                server.MessageReceived += async (clientId, message) =>
                {
                    Console.WriteLine($"[服务器] 收到消息: {message.Content}");
                    
                    // 根据消息类型处理
                    switch (message.Type)
                    {
                        case IpcCommandType.Message:
                            var reply = message.CreateResponse($"服务器回复: 已处理消息 '{message.Content}'");
                            await server.SendMessageAsync(clientId, reply);
                            break;
                            
                        case IpcCommandType.Execute:
                            Console.WriteLine($"[服务器] 执行命令: {message.Content}");
                            var execReply = message.CreateResponse("命令执行成功");
                            await server.SendMessageAsync(clientId, execReply);
                            break;
                            
                        case IpcCommandType.Shutdown:
                            Console.WriteLine("[服务器] 收到关闭命令");
                            return;
                    }
                };
                
                await server.StartAsync();
                Console.WriteLine("服务器已启动，等待客户端连接...");
                Console.WriteLine("按 'q' 退出服务器");
                
                // 等待用户输入或客户端连接
                while (true)
                {
                    var key = Console.ReadKey(true);
                    if (key.KeyChar == 'q' || key.KeyChar == 'Q')
                    {
                        break;
                    }
                    
                    // 显示连接状态
                    if (key.KeyChar == 's' || key.KeyChar == 'S')
                    {
                        var clients = server.GetConnectedClients();
                        Console.WriteLine($"当前连接的客户端数量: {clients.Count}");
                        foreach (var client in clients)
                        {
                            Console.WriteLine($"  - {client.Key}");
                        }
                    }
                    
                    await Task.Delay(100);
                }
                
                Console.WriteLine("正在关闭服务器...");
                await server.StopAsync();
            }
            
            Console.WriteLine("服务器进程结束");
        }
        
        /// <summary>
        /// 运行客户端进程测试
        /// </summary>
        public static async Task RunClientProcess(string clientId = null)
        {
            clientId = clientId ?? $"Client_{Process.GetCurrentProcess().Id}";
            
            Console.WriteLine("=== IPC客户端进程 ===");
            Console.WriteLine($"进程ID: {Process.GetCurrentProcess().Id}");
            Console.WriteLine($"客户端ID: {clientId}");
            
            string pipeName = IpcHelper.GeneratePipeName("MultiProcessTest") + "_Client_0";
            
            using (var client = new IpcClient(pipeName, clientId))
            {
                // 设置事件处理
                client.Connected += () =>
                {
                    Console.WriteLine("[客户端] 已连接到服务器");
                };
                
                client.Disconnected += () =>
                {
                    Console.WriteLine("[客户端] 已断开连接");
                };
                
                client.MessageReceived += (message) =>
                {
                    Console.WriteLine($"[客户端] 收到消息: {message.Content}");
                };
                
                // 尝试连接到服务器
                Console.WriteLine("正在连接到服务器...");
                bool connected = await client.ConnectAsync(10000); // 10秒超时
                
                if (!connected)
                {
                    Console.WriteLine("连接失败！请确保服务器进程正在运行。");
                    return;
                }
                
                Console.WriteLine("连接成功！");
                Console.WriteLine("可用命令:");
                Console.WriteLine("  1 - 发送普通消息");
                Console.WriteLine("  2 - 发送执行命令");
                Console.WriteLine("  3 - 发送请求并等待响应");
                Console.WriteLine("  q - 退出客户端");
                
                // 交互式命令处理
                while (client.IsConnected)
                {
                    Console.Write("\n请输入命令: ");
                    var input = Console.ReadLine();
                    
                    try
                    {
                        switch (input?.ToLower())
                        {
                            case "1":
                                var message = new IpcMessage
                                {
                                    Type = IpcCommandType.Message,
                                    Content = $"来自 {clientId} 的普通消息 - {DateTime.Now:HH:mm:ss}",
                                    SenderId = clientId
                                };
                                await client.SendMessageAsync(message);
                                break;
                                
                            case "2":
                                var execMessage = new IpcMessage
                                {
                                    Type = IpcCommandType.Execute,
                                    Content = "ProcessData",
                                    SenderId = clientId
                                };
                                await client.SendMessageAsync(execMessage);
                                break;
                                
                            case "3":
                                var request = new IpcMessage
                                {
                                    Type = IpcCommandType.Execute,
                                    Content = "GetServerInfo",
                                    SenderId = clientId,
                                    RequiresResponse = true
                                };
                                
                                Console.WriteLine("发送请求并等待响应...");
                                var response = await client.SendRequestAsync(request, 5000);
                                
                                if (response != null)
                                {
                                    Console.WriteLine($"收到响应: {response.Content}");
                                }
                                else
                                {
                                    Console.WriteLine("请求超时或失败");
                                }
                                break;
                                
                            case "q":
                                Console.WriteLine("正在断开连接...");
                                await client.DisconnectAsync();
                                return;
                                
                            default:
                                Console.WriteLine("无效命令");
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"操作失败: {ex.Message}");
                    }
                }
            }
            
            Console.WriteLine("客户端进程结束");
        }
        
        /// <summary>
        /// 启动多进程测试
        /// </summary>
        public static async Task StartMultiProcessTest()
        {
            Console.WriteLine("=== 多进程IPC测试启动器 ===");
            Console.WriteLine("选择运行模式:");
            Console.WriteLine("1. 启动服务器进程");
            Console.WriteLine("2. 启动客户端进程");
            Console.WriteLine("3. 自动启动服务器和客户端进程");
            Console.WriteLine("0. 返回主菜单");
            
            Console.Write("请选择 (0-3): ");
            var choice = Console.ReadLine();
            
            switch (choice)
            {
                case "1":
                    await RunServerProcess();
                    break;
                    
                case "2":
                    await RunClientProcess();
                    break;
                    
                case "3":
                    await StartServerAndClientProcesses();
                    break;
                    
                case "0":
                    return;
                    
                default:
                    Console.WriteLine("无效选择");
                    break;
            }
        }
        
        /// <summary>
        /// 自动启动服务器和客户端进程
        /// </summary>
        private static async Task StartServerAndClientProcesses()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                
                // 启动服务器进程
                var serverProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = "--server",
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };
                
                Console.WriteLine("启动服务器进程...");
                serverProcess.Start();
                
                // 等待服务器启动
                await Task.Delay(2000);
                
                // 启动客户端进程
                var clientProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = "--client",
                        UseShellExecute = true,
                        CreateNoWindow = false
                    }
                };
                
                Console.WriteLine("启动客户端进程...");
                clientProcess.Start();
                
                Console.WriteLine("多进程测试已启动！");
                Console.WriteLine("服务器和客户端进程正在独立运行。");
                Console.WriteLine("按任意键返回主菜单...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"启动多进程测试失败: {ex.Message}");
            }
        }
    }
}
