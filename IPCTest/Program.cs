using System;
using System.Threading.Tasks;
using Game.IPC;
using Game.IPC.Examples;

namespace IPCTest
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // 检查命令行参数
            if (args.Length > 0)
            {
                switch (args[0].ToLower())
                {
                    case "--server":
                        await MultiProcessTest.RunServerProcess();
                        return;
                    case "--client":
                        await MultiProcessTest.RunClientProcess();
                        return;
                }
            }

            Console.WriteLine("=== IPC机制测试程序 ===");
            Console.WriteLine("请选择测试类型:");
            Console.WriteLine("1. 基本IPC通信测试 (单进程内)");
            Console.WriteLine("2. 请求-响应测试 (单进程内)");
            Console.WriteLine("3. 多客户端测试 (单进程内)");
            Console.WriteLine("4. 维度管理器测试 (单进程内)");
            Console.WriteLine("5. 运行所有测试 (单进程内)");
            Console.WriteLine("6. 多进程IPC测试 (真正的进程间通信)");
            Console.WriteLine("0. 退出");
            
            while (true)
            {
                Console.Write("\n请输入选择 (0-6): ");
                var input = Console.ReadLine();
                
                try
                {
                    switch (input)
                    {
                        case "1":
                            Console.WriteLine("\n--- 开始基本IPC通信测试 ---");
                            await IpcTestExample.RunBasicIpcTest();
                            break;
                            
                        case "2":
                            Console.WriteLine("\n--- 开始请求-响应测试 ---");
                            await IpcTestExample.RunRequestResponseTest();
                            break;
                            
                        case "3":
                            Console.WriteLine("\n--- 开始多客户端测试 ---");
                            await IpcTestExample.RunMultiClientTest();
                            break;
                            
                        case "4":
                            Console.WriteLine("\n--- 开始维度管理器测试 ---");
                            await IpcTestExample.RunDimensionManagerTest();
                            break;
                            
                        case "5":
                            Console.WriteLine("\n--- 开始运行所有测试 ---");
                            await IpcTestExample.RunAllTests();
                            break;

                        case "6":
                            Console.WriteLine("\n--- 开始多进程IPC测试 ---");
                            await MultiProcessTest.StartMultiProcessTest();
                            break;

                        case "0":
                            Console.WriteLine("退出程序...");
                            return;
                            
                        default:
                            Console.WriteLine("无效选择，请重新输入。");
                            continue;
                    }
                    
                    Console.WriteLine("\n测试完成！按任意键继续...");
                    Console.ReadKey();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n测试过程中发生错误: {ex.Message}");
                    Console.WriteLine($"详细信息: {ex}");
                    Console.WriteLine("\n按任意键继续...");
                    Console.ReadKey();
                }
            }
        }
    }
}

// 简单的Log实现，用于测试
namespace Engine
{
    public static class Log
    {
        public static void Information(string message)
        {
            Console.WriteLine($"[INFO] {DateTime.Now:HH:mm:ss} {message}");
        }
        
        public static void Warning(string message)
        {
            Console.WriteLine($"[WARN] {DateTime.Now:HH:mm:ss} {message}");
        }
        
        public static void Error(string message)
        {
            Console.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss} {message}");
        }
    }
}

// DimensionManager的简化实现，用于测试
namespace Game
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Game.IPC;

    public class DimensionManager : IDisposable
    {
        private static DimensionManager _instance;
        public static DimensionManager Instance => _instance ?? (_instance = new DimensionManager());

        public event Action<string, DimensionProcess> DimensionCreated;
        public event Action<string> DimensionDestroyed;
        public event Action<string, IpcMessage> DimensionMessageReceived;

        private readonly ConcurrentDictionary<string, DimensionProcess> _dimensionProcesses;
        private bool _isInitialized;

        private DimensionManager()
        {
            _dimensionProcesses = new ConcurrentDictionary<string, DimensionProcess>();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            Engine.Log.Information("初始化测试版维度管理器...");
            _isInitialized = true;
            await Task.Delay(100); // 模拟初始化过程
        }

        public async Task<bool> CreateDimensionAsync(string dimensionId, string dimensionName, string worldPath = null)
        {
            if (_dimensionProcesses.ContainsKey(dimensionId))
                return false;

            var dimensionProcess = new DimensionProcess(dimensionId, dimensionName, worldPath);
            if (await dimensionProcess.StartAsync())
            {
                _dimensionProcesses.TryAdd(dimensionId, dimensionProcess);
                DimensionCreated?.Invoke(dimensionId, dimensionProcess);
                return true;
            }
            return false;
        }

        public async Task<bool> DestroyDimensionAsync(string dimensionId)
        {
            if (_dimensionProcesses.TryRemove(dimensionId, out var dimensionProcess))
            {
                await dimensionProcess.ShutdownAsync();
                DimensionDestroyed?.Invoke(dimensionId);
                return true;
            }
            return false;
        }

        public async Task<bool> SendMessageToDimensionAsync(string dimensionId, IpcMessage message)
        {
            // 模拟发送消息
            Engine.Log.Information($"模拟发送消息到维度 {dimensionId}: {message.Content}");
            await Task.Delay(50);
            return true;
        }

        public async Task ShutdownAsync()
        {
            Engine.Log.Information("关闭测试版维度管理器...");
            var shutdownTasks = new List<Task>();
            foreach (var dimension in _dimensionProcesses.Values)
            {
                shutdownTasks.Add(dimension.ShutdownAsync());
            }
            await Task.WhenAll(shutdownTasks);
            _dimensionProcesses.Clear();
            _isInitialized = false;
        }

        public void Dispose()
        {
            ShutdownAsync().Wait(3000);
        }
    }

    public class DimensionProcess
    {
        public string DimensionId { get; }
        public string DimensionName { get; }
        public string WorldPath { get; }
        public bool IsRunning { get; private set; }

        public DimensionProcess(string dimensionId, string dimensionName, string worldPath = null)
        {
            DimensionId = dimensionId;
            DimensionName = dimensionName;
            WorldPath = worldPath;
        }

        public async Task<bool> StartAsync()
        {
            Engine.Log.Information($"启动测试维度进程: {DimensionId}");
            await Task.Delay(100); // 模拟启动过程
            IsRunning = true;
            return true;
        }

        public async Task ShutdownAsync()
        {
            Engine.Log.Information($"关闭测试维度进程: {DimensionId}");
            await Task.Delay(50); // 模拟关闭过程
            IsRunning = false;
        }
    }
}
