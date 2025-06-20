using System;
using System.Threading.Tasks;
using Engine;
using Game.IPC;

namespace Game.IPC.Examples
{
    /// <summary>
    /// 简单的IPC使用示例
    /// </summary>
    public static class SimpleIpcExample
    {
        /// <summary>
        /// 演示如何在游戏中使用IPC进行维度通信
        /// </summary>
        public static async Task DemonstrateGameIpcUsage()
        {
            Log.Information("=== 游戏IPC使用示例 ===");

            try
            {
                // 1. 初始化维度管理器
                var dimensionManager = DimensionManager.Instance;
                await dimensionManager.InitializeAsync();

                // 2. 设置事件监听
                dimensionManager.DimensionCreated += (dimensionId, process) =>
                {
                    Log.Information($"新维度已创建: {dimensionId} - {process.DimensionName}");
                };

                dimensionManager.DimensionMessageReceived += (dimensionId, message) =>
                {
                    Log.Information($"收到来自维度 {dimensionId} 的消息: {message.Content}");
                };

                // 3. 创建多个维度
                await dimensionManager.CreateDimensionAsync("overworld", "主世界");
                await dimensionManager.CreateDimensionAsync("nether", "下界");
                await dimensionManager.CreateDimensionAsync("end", "末地");

                // 4. 向维度发送不同类型的消息
                
                // 发送玩家数据同步消息
                var playerMessage = IpcHelper.CreatePlayerDataMessage(
                    "GameServer",
                    "player123",
                    "TestPlayer",
                    "Join"
                );
                await dimensionManager.SendMessageToDimensionAsync("overworld", playerMessage);

                // 发送世界数据同步消息
                var worldMessage = IpcHelper.CreateWorldDataMessage(
                    "GameServer",
                    "overworld",
                    "ChunkUpdate",
                    "0,0"
                );
                await dimensionManager.SendMessageToDimensionAsync("overworld", worldMessage);

                // 发送维度查询消息
                var queryMessage = IpcHelper.CreateDimensionMessage(
                    "GameServer",
                    DimensionOperation.Query,
                    "nether"
                );
                await dimensionManager.SendMessageToDimensionAsync("nether", queryMessage);

                // 5. 广播消息到所有维度
                var broadcastMessage = new IpcMessage
                {
                    Type = IpcCommandType.Message,
                    Content = "服务器即将重启，请保存数据",
                    SenderId = "GameServer"
                };
                await dimensionManager.BroadcastMessageAsync(broadcastMessage);

                // 6. 等待一段时间让消息处理完成
                await Task.Delay(2000);

                // 7. 清理资源
                await dimensionManager.ShutdownAsync();

                Log.Information("=== 游戏IPC使用示例完成 ===");
            }
            catch (Exception ex)
            {
                Log.Error($"游戏IPC使用示例失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 演示如何创建自定义IPC客户端
        /// </summary>
        public static async Task DemonstrateCustomIpcClient()
        {
            Log.Information("=== 自定义IPC客户端示例 ===");

            try
            {
                // 创建自定义管道名称
                string pipeName = IpcHelper.GeneratePipeName("CustomGame", "ModSystem");
                
                // 创建服务器（模拟游戏主进程）
                using (var server = new IpcServer(pipeName))
                {
                    // 设置服务器消息处理
                    server.MessageReceived += async (clientId, message) =>
                    {
                        Log.Information($"游戏主进程收到消息: {message.Content}");
                        
                        // 根据消息类型进行不同处理
                        switch (message.Type)
                        {
                            case IpcCommandType.Execute:
                                // 处理执行命令
                                var response = message.CreateResponse("命令执行成功");
                                await server.SendMessageAsync(clientId, response);
                                break;
                                
                            case IpcCommandType.PlayerDataSync:
                                if (message is PlayerDataMessage playerMsg)
                                {
                                    Log.Information($"处理玩家数据: {playerMsg.PlayerName} - {playerMsg.Action}");
                                }
                                break;
                                
                            case IpcCommandType.WorldDataSync:
                                if (message is WorldDataMessage worldMsg)
                                {
                                    Log.Information($"处理世界数据: {worldMsg.WorldName} - {worldMsg.Action}");
                                }
                                break;
                        }
                    };

                    await server.StartAsync();

                    // 创建客户端（模拟Mod进程）
                    using (var client = new IpcClient(pipeName + "_Client_0", "ModSystem"))
                    {
                        client.MessageReceived += (message) =>
                        {
                            Log.Information($"Mod系统收到响应: {message.Content}");
                        };

                        if (await client.ConnectAsync())
                        {
                            // 发送各种类型的消息
                            
                            // 1. 发送执行命令
                            var executeMessage = new IpcMessage
                            {
                                Type = IpcCommandType.Execute,
                                Content = "LoadMod MyAwesomeMod",
                                SenderId = "ModSystem",
                                RequiresResponse = true
                            };
                            var response = await client.SendRequestAsync(executeMessage);
                            if (response != null)
                            {
                                Log.Information($"收到执行结果: {response.Content}");
                            }

                            // 2. 发送玩家数据
                            var playerData = IpcHelper.CreatePlayerDataMessage(
                                "ModSystem",
                                "player456",
                                "ModPlayer",
                                "Update"
                            );
                            await client.SendMessageAsync(playerData);

                            // 3. 发送世界数据
                            var worldData = IpcHelper.CreateWorldDataMessage(
                                "ModSystem",
                                "custom_world",
                                "BlockUpdate",
                                "100,64,200"
                            );
                            await client.SendMessageAsync(worldData);

                            await Task.Delay(1000);
                            await client.DisconnectAsync();
                        }
                    }

                    await server.StopAsync();
                }

                Log.Information("=== 自定义IPC客户端示例完成 ===");
            }
            catch (Exception ex)
            {
                Log.Error($"自定义IPC客户端示例失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 演示错误处理和重连机制
        /// </summary>
        public static async Task DemonstrateErrorHandling()
        {
            Log.Information("=== IPC错误处理示例 ===");

            try
            {
                string pipeName = IpcHelper.GeneratePipeName("ErrorTest");
                
                using (var client = new IpcClient(pipeName + "_Client_0", "ErrorTestClient"))
                {
                    // 尝试连接到不存在的服务器
                    bool connected = await client.ConnectAsync(2000); // 2秒超时
                    
                    if (!connected)
                    {
                        Log.Warning("连接失败，这是预期的结果");
                    }

                    // 创建服务器
                    using (var server = new IpcServer(pipeName))
                    {
                        server.MessageReceived += async (clientId, message) =>
                        {
                            // 模拟处理错误
                            try
                            {
                                if (message.Content.Contains("error"))
                                {
                                    throw new InvalidOperationException("模拟的处理错误");
                                }
                                
                                var response = message.CreateResponse("处理成功");
                                await server.SendMessageAsync(clientId, response);
                            }
                            catch (Exception ex)
                            {
                                var errorMessage = IpcHelper.CreateErrorMessage("Server", ex);
                                await server.SendMessageAsync(clientId, errorMessage);
                            }
                        };

                        await server.StartAsync();

                        // 重新尝试连接
                        if (await client.ConnectAsync())
                        {
                            Log.Information("重连成功");

                            // 发送正常消息
                            var normalMessage = new IpcMessage
                            {
                                Type = IpcCommandType.Message,
                                Content = "正常消息",
                                SenderId = "ErrorTestClient"
                            };
                            await client.SendMessageAsync(normalMessage);

                            // 发送会导致错误的消息
                            var errorMessage = new IpcMessage
                            {
                                Type = IpcCommandType.Message,
                                Content = "这是一个error消息",
                                SenderId = "ErrorTestClient"
                            };
                            await client.SendMessageAsync(errorMessage);

                            await Task.Delay(1000);
                            await client.DisconnectAsync();
                        }

                        await server.StopAsync();
                    }
                }

                Log.Information("=== IPC错误处理示例完成 ===");
            }
            catch (Exception ex)
            {
                Log.Error($"IPC错误处理示例失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 运行所有示例
        /// </summary>
        public static async Task RunAllExamples()
        {
            await DemonstrateGameIpcUsage();
            await Task.Delay(1000);
            
            await DemonstrateCustomIpcClient();
            await Task.Delay(1000);
            
            await DemonstrateErrorHandling();
        }
    }
}
