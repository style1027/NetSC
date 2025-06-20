using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Engine;
using Game.IPC;

namespace Game
{
    /// <summary>
    /// 维度管理器，负责管理多个维度的进程间通信
    /// </summary>
    public class DimensionManager : IDisposable
    {
        public static bool UseDimension = true;

        private static DimensionManager _instance;
        private readonly IpcServer _ipcServer;
        private readonly ConcurrentDictionary<string, DimensionProcess> _dimensionProcesses;
        private readonly ConcurrentDictionary<string, string> _dimensionClientMap; // DimensionId -> ClientId
        private bool _isInitialized;
        private bool _disposed;

        /// <summary>
        /// 单例实例
        /// </summary>
        public static DimensionManager Instance => _instance ?? (_instance = new DimensionManager());

        /// <summary>
        /// 维度创建事件
        /// </summary>
        public event Action<string, DimensionProcess> DimensionCreated;

        /// <summary>
        /// 维度销毁事件
        /// </summary>
        public event Action<string> DimensionDestroyed;

        /// <summary>
        /// 维度消息事件
        /// </summary>
        public event Action<string, IpcMessage> DimensionMessageReceived;

        private DimensionManager()
        {
            _dimensionProcesses = new ConcurrentDictionary<string, DimensionProcess>();
            _dimensionClientMap = new ConcurrentDictionary<string, string>();

            if (UseDimension)
            {
                string pipeName = IpcHelper.GeneratePipeName("DimensionManager");
                _ipcServer = new IpcServer(pipeName);
                SetupIpcEventHandlers();
            }
        }

        /// <summary>
        /// 初始化维度管理器
        /// </summary>
        public async Task InitializeAsync()
        {
            if (_isInitialized || !UseDimension)
                return;

            try
            {
                Log.Information("初始化维度管理器...");

                if (_ipcServer != null)
                {
                    await _ipcServer.StartAsync();
                }

                _isInitialized = true;
                Log.Information("维度管理器初始化完成");
            }
            catch (Exception ex)
            {
                Log.Error($"维度管理器初始化失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 关闭维度管理器
        /// </summary>
        public async Task ShutdownAsync()
        {
            if (!_isInitialized)
                return;

            try
            {
                Log.Information("关闭维度管理器...");

                // 关闭所有维度进程
                var shutdownTasks = _dimensionProcesses.Values.Select(dp => dp.ShutdownAsync());
                await Task.WhenAll(shutdownTasks);

                // 关闭IPC服务器
                if (_ipcServer != null)
                {
                    await _ipcServer.StopAsync();
                }

                _dimensionProcesses.Clear();
                _dimensionClientMap.Clear();
                _isInitialized = false;

                Log.Information("维度管理器已关闭");
            }
            catch (Exception ex)
            {
                Log.Error($"关闭维度管理器时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 创建新维度
        /// </summary>
        public async Task<bool> CreateDimensionAsync(string dimensionId, string dimensionName, string worldPath = null)
        {
            if (!_isInitialized || !UseDimension)
                return false;

            if (_dimensionProcesses.ContainsKey(dimensionId))
            {
                Log.Warning($"维度 {dimensionId} 已存在");
                return false;
            }

            try
            {
                Log.Information($"创建维度: {dimensionId} ({dimensionName})");

                var dimensionProcess = new DimensionProcess(dimensionId, dimensionName, worldPath);

                if (await dimensionProcess.StartAsync())
                {
                    _dimensionProcesses.TryAdd(dimensionId, dimensionProcess);
                    DimensionCreated?.Invoke(dimensionId, dimensionProcess);

                    Log.Information($"维度 {dimensionId} 创建成功");
                    return true;
                }
                else
                {
                    Log.Error($"维度 {dimensionId} 启动失败");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"创建维度 {dimensionId} 时发生错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 销毁维度
        /// </summary>
        public async Task<bool> DestroyDimensionAsync(string dimensionId)
        {
            if (!_dimensionProcesses.TryRemove(dimensionId, out var dimensionProcess))
                return false;

            try
            {
                Log.Information($"销毁维度: {dimensionId}");

                await dimensionProcess.ShutdownAsync();
                _dimensionClientMap.TryRemove(dimensionId, out _);

                DimensionDestroyed?.Invoke(dimensionId);
                Log.Information($"维度 {dimensionId} 已销毁");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"销毁维度 {dimensionId} 时发生错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 向指定维度发送消息
        /// </summary>
        public async Task<bool> SendMessageToDimensionAsync(string dimensionId, IpcMessage message)
        {
            if (!_dimensionClientMap.TryGetValue(dimensionId, out var clientId) || _ipcServer == null)
                return false;

            return await _ipcServer.SendMessageAsync(clientId, message);
        }

        /// <summary>
        /// 向所有维度广播消息
        /// </summary>
        public async Task BroadcastMessageAsync(IpcMessage message)
        {
            if (_ipcServer == null)
                return;

            await _ipcServer.BroadcastMessageAsync(message);
        }

        /// <summary>
        /// 获取维度列表
        /// </summary>
        public IReadOnlyDictionary<string, DimensionProcess> GetDimensions()
        {
            return _dimensionProcesses;
        }

        /// <summary>
        /// 获取维度进程
        /// </summary>
        public DimensionProcess GetDimension(string dimensionId)
        {
            _dimensionProcesses.TryGetValue(dimensionId, out var dimension);
            return dimension;
        }

        /// <summary>
        /// 检查维度是否存在
        /// </summary>
        public bool DimensionExists(string dimensionId)
        {
            return _dimensionProcesses.ContainsKey(dimensionId);
        }

        private void SetupIpcEventHandlers()
        {
            if (_ipcServer == null)
                return;

            _ipcServer.ClientConnected += OnClientConnected;
            _ipcServer.ClientDisconnected += OnClientDisconnected;
            _ipcServer.MessageReceived += OnMessageReceived;
        }

        private void OnClientConnected(string clientId, ClientConnection client)
        {
            Log.Information($"维度客户端已连接: {clientId}");
        }

        private void OnClientDisconnected(string clientId)
        {
            Log.Information($"维度客户端已断开: {clientId}");

            // 查找并移除对应的维度映射
            var dimensionToRemove = _dimensionClientMap.FirstOrDefault(kvp => kvp.Value == clientId);
            if (!string.IsNullOrEmpty(dimensionToRemove.Key))
            {
                _dimensionClientMap.TryRemove(dimensionToRemove.Key, out _);
                Log.Information($"移除维度映射: {dimensionToRemove.Key} -> {clientId}");
            }
        }

        private async void OnMessageReceived(string clientId, IpcMessage message)
        {
            try
            {
                // 处理维度相关消息
                if (message is DimensionMessage dimensionMessage)
                {
                    await HandleDimensionMessage(clientId, dimensionMessage);
                }
                else
                {
                    // 转发给事件处理器
                    var dimensionId = _dimensionClientMap.FirstOrDefault(kvp => kvp.Value == clientId).Key;
                    if (!string.IsNullOrEmpty(dimensionId))
                    {
                        DimensionMessageReceived?.Invoke(dimensionId, message);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"处理维度消息时发生错误: {ex.Message}");

                // 发送错误响应
                var errorMessage = IpcHelper.CreateErrorMessage("DimensionManager", ex);
                errorMessage.ReceiverId = clientId;
                await _ipcServer?.SendMessageAsync(clientId, errorMessage);
            }
        }

        private async Task HandleDimensionMessage(string clientId, DimensionMessage message)
        {
            switch (message.Operation)
            {
                case DimensionOperation.Create:
                    await HandleDimensionCreate(clientId, message);
                    break;

                case DimensionOperation.Load:
                    await HandleDimensionLoad(clientId, message);
                    break;

                case DimensionOperation.Unload:
                    await HandleDimensionUnload(clientId, message);
                    break;

                case DimensionOperation.Query:
                    await HandleDimensionQuery(clientId, message);
                    break;

                default:
                    Log.Warning($"未知的维度操作: {message.Operation}");
                    break;
            }
        }

        private async Task HandleDimensionCreate(string clientId, DimensionMessage message)
        {
            var success = await CreateDimensionAsync(message.DimensionId, message.DimensionName ?? message.DimensionId);

            if (success)
            {
                _dimensionClientMap.TryAdd(message.DimensionId, clientId);
            }

            var response = message.CreateResponse(success ? "Dimension created successfully" : "Failed to create dimension");
            await _ipcServer?.SendMessageAsync(clientId, response);
        }

        private async Task HandleDimensionLoad(string clientId, DimensionMessage message)
        {
            // 建立维度和客户端的映射关系
            _dimensionClientMap.TryAdd(message.DimensionId, clientId);

            var response = message.CreateResponse("Dimension loaded successfully");
            await _ipcServer?.SendMessageAsync(clientId, response);
        }

        private async Task HandleDimensionUnload(string clientId, DimensionMessage message)
        {
            _dimensionClientMap.TryRemove(message.DimensionId, out _);

            var response = message.CreateResponse("Dimension unloaded successfully");
            await _ipcServer?.SendMessageAsync(clientId, response);
        }

        private async Task HandleDimensionQuery(string clientId, DimensionMessage message)
        {
            var dimensionExists = DimensionExists(message.DimensionId);
            var responseData = $"{{\"exists\": {dimensionExists.ToString().ToLower()}}}";

            var response = message.CreateResponse($"Dimension {message.DimensionId} query result", responseData);
            await _ipcServer?.SendMessageAsync(clientId, response);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                ShutdownAsync().Wait(5000);
                _ipcServer?.Dispose();
                _disposed = true;
            }
        }
    }

    /// <summary>
    /// 维度进程类
    /// </summary>
    public class DimensionProcess
    {
        public string DimensionId { get; }
        public string DimensionName { get; }
        public string WorldPath { get; }
        public Process Process { get; private set; }
        public bool IsRunning => Process != null && !Process.HasExited;

        public DimensionProcess(string dimensionId, string dimensionName, string worldPath = null)
        {
            DimensionId = dimensionId;
            DimensionName = dimensionName;
            WorldPath = worldPath;
        }

        public async Task<bool> StartAsync()
        {
            try
            {
                // 这里可以启动独立的维度进程
                // 目前作为占位符实现
                Log.Information($"启动维度进程: {DimensionId}");

                // 模拟进程启动
                await Task.Delay(100);

                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"启动维度进程失败: {ex.Message}");
                return false;
            }
        }

        public async Task ShutdownAsync()
        {
            try
            {
                Log.Information($"关闭维度进程: {DimensionId}");

                if (Process != null && !Process.HasExited)
                {
                    Process.Kill();
                    await Task.Run(() => Process.WaitForExit(5000));
                }

                Process?.Dispose();
                Process = null;
            }
            catch (Exception ex)
            {
                Log.Error($"关闭维度进程时发生错误: {ex.Message}");
            }
        }
    }
}
