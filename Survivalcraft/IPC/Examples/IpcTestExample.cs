using System;
using System.Linq;
using System.Threading.Tasks;
using Engine;
using Game.IPC;

namespace Game.IPC.Examples
{
    /// <summary>
    /// IPC机制测试示例
    /// </summary>
    public static class IpcTestExample
    {
        /// <summary>
        /// 运行基本的IPC测试
        /// </summary>
        public static async Task RunBasicIpcTest()
        {
            Log.Information("开始IPC基本测试...");

            try
            {
                // 创建服务器
                string pipeName = IpcHelper.GeneratePipeName("Test");
                using (var server = new IpcServer(pipeName))
                {
                    // 设置服务器事件处理
                    server.ClientConnected += (clientId, client) =>
                    {
                        Log.Information($"测试服务器: 客户端已连接 - {clientId}");
                    };

                    server.ClientDisconnected += (clientId) =>
                    {
                        Log.Information($"测试服务器: 客户端已断开 - {clientId}");
                    };

                    server.MessageReceived += async (clientId, message) =>
                    {
                        Log.Information($"测试服务器: 收到消息 - {clientId}: {message.Content}");

                        // 发送回复
                        var reply = new IpcMessage
                        {
                            Type = IpcCommandType.Message,
                            Content = $"服务器回复: 已收到您的消息 '{message.Content}'",
                            SenderId = "TestServer"
                        };
                        await server.SendMessageAsync(clientId, reply);
                    };

                    // 启动服务器
                    await server.StartAsync();
                    Log.Information("测试服务器已启动");

                    // 创建客户端
                    using (var client = new IpcClient(pipeName + "_Client_0", "TestClient"))
                    {
                        // 设置客户端事件处理
                        client.Connected += () =>
                        {
                            Log.Information("测试客户端: 已连接到服务器");
                        };

                        client.Disconnected += () =>
                        {
                            Log.Information("测试客户端: 已断开连接");
                        };

                        client.MessageReceived += (message) =>
                        {
                            Log.Information($"测试客户端: 收到消息 - {message.Content}");
                        };

                        // 连接到服务器
                        if (await client.ConnectAsync())
                        {
                            Log.Information("客户端连接成功");

                            // 发送测试消息
                            var testMessage = new IpcMessage
                            {
                                Type = IpcCommandType.Message,
                                Content = "Hello from test client!",
                                SenderId = "TestClient"
                            };

                            await client.SendMessageAsync(testMessage);

                            // 等待一段时间让消息处理完成
                            await Task.Delay(2000);

                            // 断开连接
                            await client.DisconnectAsync();
                        }
                        else
                        {
                            Log.Error("客户端连接失败");
                        }
                    }

                    // 停止服务器
                    await server.StopAsync();
                    Log.Information("IPC基本测试完成");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"IPC基本测试失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 运行维度管理器测试
        /// </summary>
        public static async Task RunDimensionManagerTest()
        {
            Log.Information("开始维度管理器测试...");

            try
            {
                var dimensionManager = DimensionManager.Instance;
                
                // 设置事件处理
                dimensionManager.DimensionCreated += (dimensionId, process) =>
                {
                    Log.Information($"维度已创建: {dimensionId}");
                };
                
                dimensionManager.DimensionDestroyed += (dimensionId) =>
                {
                    Log.Information($"维度已销毁: {dimensionId}");
                };
                
                dimensionManager.DimensionMessageReceived += (dimensionId, message) =>
                {
                    Log.Information($"收到维度消息 [{dimensionId}]: {message.Content}");
                };

                // 初始化维度管理器
                await dimensionManager.InitializeAsync();
                
                // 创建测试维度
                string testDimensionId = "TestDimension_" + DateTime.Now.Ticks;
                bool created = await dimensionManager.CreateDimensionAsync(testDimensionId, "测试维度");
                
                if (created)
                {
                    Log.Information($"维度创建成功: {testDimensionId}");
                    
                    // 发送测试消息到维度
                    var testMessage = IpcHelper.CreateDimensionMessage(
                        "DimensionManagerTest", 
                        DimensionOperation.Query, 
                        testDimensionId
                    );
                    
                    await dimensionManager.SendMessageToDimensionAsync(testDimensionId, testMessage);
                    
                    // 等待处理
                    await Task.Delay(1000);
                    
                    // 销毁维度
                    await dimensionManager.DestroyDimensionAsync(testDimensionId);
                }
                else
                {
                    Log.Error("维度创建失败");
                }
                
                // 关闭维度管理器
                await dimensionManager.ShutdownAsync();
                Log.Information("维度管理器测试完成");
            }
            catch (Exception ex)
            {
                Log.Error($"维度管理器测试失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 运行请求-响应测试
        /// </summary>
        public static async Task RunRequestResponseTest()
        {
            Log.Information("开始请求-响应测试...");

            try
            {
                string pipeName = IpcHelper.GeneratePipeName("RequestResponse");
                using (var server = new IpcServer(pipeName))
                {
                    // 服务器处理请求
                    server.MessageReceived += async (clientId, message) =>
                    {
                        if (message.RequiresResponse)
                        {
                            Log.Information($"服务器收到请求: {message.Content}");

                            // 创建响应
                            var response = message.CreateResponse("服务器响应: 请求已处理");
                            await server.SendMessageAsync(clientId, response);
                        }
                    };

                    await server.StartAsync();

                    using (var client = new IpcClient(pipeName + "_Client_0", "RequestClient"))
                    {
                        if (await client.ConnectAsync())
                        {
                            // 发送请求并等待响应
                            var request = new IpcMessage
                            {
                                Type = IpcCommandType.Execute,
                                Content = "处理我的请求",
                                SenderId = "RequestClient",
                                RequiresResponse = true
                            };

                            var response = await client.SendRequestAsync(request, 3000);

                            if (response != null)
                            {
                                Log.Information($"收到响应: {response.Content}");
                            }
                            else
                            {
                                Log.Warning("未收到响应或超时");
                            }

                            await client.DisconnectAsync();
                        }
                    }

                    await server.StopAsync();
                    Log.Information("请求-响应测试完成");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"请求-响应测试失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 运行多客户端测试
        /// </summary>
        public static async Task RunMultiClientTest()
        {
            Log.Information("开始多客户端测试...");

            try
            {
                string pipeName = IpcHelper.GeneratePipeName("MultiClient");
                using (var server = new IpcServer(pipeName))
                {
                    int messageCount = 0;
                    server.MessageReceived += async (clientId, message) =>
                    {
                        messageCount++;
                        Log.Information($"服务器收到消息 #{messageCount} 来自 {clientId}: {message.Content}");

                        // 广播消息给所有客户端
                        var broadcast = new IpcMessage
                        {
                            Type = IpcCommandType.Message,
                            Content = $"广播: 消息 #{messageCount} 来自 {clientId}",
                            SenderId = "Server"
                        };
                        await server.BroadcastMessageAsync(broadcast);
                    };

                    await server.StartAsync();

                    // 创建多个客户端
                    var clients = new IpcClient[3];
                    var connectTasks = new Task[3];

                    for (int i = 0; i < 3; i++)
                    {
                        int clientIndex = i;
                        clients[i] = new IpcClient(pipeName + $"_Client_{i}", $"MultiClient_{i}");

                        clients[i].MessageReceived += (message) =>
                        {
                            Log.Information($"客户端 {clientIndex} 收到: {message.Content}");
                        };

                        connectTasks[i] = clients[i].ConnectAsync();
                    }

                    // 等待所有客户端连接
                    await Task.WhenAll(connectTasks);

                    // 每个客户端发送消息
                    for (int i = 0; i < 3; i++)
                    {
                        var message = new IpcMessage
                        {
                            Type = IpcCommandType.Message,
                            Content = $"来自客户端 {i} 的消息",
                            SenderId = $"MultiClient_{i}"
                        };
                        await clients[i].SendMessageAsync(message);
                        await Task.Delay(500); // 间隔发送
                    }

                    // 等待消息处理
                    await Task.Delay(2000);

                    // 断开所有客户端
                    var disconnectTasks = clients.Select(c => c.DisconnectAsync()).ToArray();
                    await Task.WhenAll(disconnectTasks);

                    // 释放客户端
                    foreach (var client in clients)
                    {
                        client.Dispose();
                    }

                    await server.StopAsync();
                    Log.Information("多客户端测试完成");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"多客户端测试失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 运行所有测试
        /// </summary>
        public static async Task RunAllTests()
        {
            Log.Information("=== 开始IPC机制完整测试 ===");
            
            await RunBasicIpcTest();
            await Task.Delay(1000);
            
            await RunRequestResponseTest();
            await Task.Delay(1000);
            
            await RunMultiClientTest();
            await Task.Delay(1000);
            
            await RunDimensionManagerTest();
            
            Log.Information("=== IPC机制完整测试结束 ===");
        }
    }
}
