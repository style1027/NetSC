using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Engine;

namespace Game.IPC
{
    /// <summary>
    /// IPC服务器，用于管理多个客户端连接
    /// </summary>
    public class IpcServer : IDisposable
    {
        private readonly string _basePipeName;
        private readonly ConcurrentDictionary<string, ClientConnection> _clients;
        private readonly CancellationTokenSource _cancellationTokenSource;
        private readonly List<Task> _serverTasks;
        private bool _isRunning;
        private bool _disposed;

        /// <summary>
        /// 客户端连接事件
        /// </summary>
        public event Action<string, ClientConnection> ClientConnected;

        /// <summary>
        /// 客户端断开事件
        /// </summary>
        public event Action<string> ClientDisconnected;

        /// <summary>
        /// 消息接收事件
        /// </summary>
        public event Action<string, IpcMessage> MessageReceived;

        public IpcServer(string basePipeName)
        {
            _basePipeName = basePipeName ?? throw new ArgumentNullException(nameof(basePipeName));
            _clients = new ConcurrentDictionary<string, ClientConnection>();
            _cancellationTokenSource = new CancellationTokenSource();
            _serverTasks = new List<Task>();
        }

        /// <summary>
        /// 启动IPC服务器
        /// </summary>
        public async Task StartAsync()
        {
            if (_isRunning)
                return;

            _isRunning = true;
            Log.Information($"IPC服务器启动，基础管道名称: {_basePipeName}");

            // 启动主服务器任务，监听新的客户端连接
            var serverTask = Task.Run(async () => await ServerLoop(_cancellationTokenSource.Token));
            _serverTasks.Add(serverTask);

            await Task.Delay(100); // 给服务器一点时间启动
        }

        /// <summary>
        /// 停止IPC服务器
        /// </summary>
        public async Task StopAsync()
        {
            if (!_isRunning)
                return;

            Log.Information("正在停止IPC服务器...");
            _isRunning = false;
            _cancellationTokenSource.Cancel();

            // 通知所有客户端关闭
            await NotifyAllClientsShutdown();

            // 等待所有任务完成
            try
            {
                await Task.WhenAll(_serverTasks);
            }
            catch (OperationCanceledException)
            {
                // 正常取消，忽略
            }

            // 关闭所有客户端连接
            foreach (var client in _clients.Values)
            {
                client.Dispose();
            }
            _clients.Clear();

            Log.Information("IPC服务器已停止");
        }

        /// <summary>
        /// 向指定客户端发送消息
        /// </summary>
        public async Task<bool> SendMessageAsync(string clientId, IpcMessage message)
        {
            if (_clients.TryGetValue(clientId, out var client))
            {
                return await client.SendMessageAsync(message);
            }
            return false;
        }

        /// <summary>
        /// 向所有客户端广播消息
        /// </summary>
        public async Task BroadcastMessageAsync(IpcMessage message)
        {
            var tasks = new List<Task>();
            foreach (var client in _clients.Values)
            {
                tasks.Add(client.SendMessageAsync(message));
            }
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// 获取连接的客户端列表
        /// </summary>
        public IReadOnlyDictionary<string, ClientConnection> GetConnectedClients()
        {
            return _clients;
        }

        private async Task ServerLoop(CancellationToken cancellationToken)
        {
            int clientCounter = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    string clientPipeName = $"{_basePipeName}_Client_{clientCounter++}";
                    var pipeServer = new NamedPipeServerStream(clientPipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

                    Log.Information($"等待客户端连接到管道: {clientPipeName}");

                    // 等待客户端连接
                    await pipeServer.WaitForConnectionAsync(cancellationToken);

                    if (cancellationToken.IsCancellationRequested)
                    {
                        pipeServer.Dispose();
                        break;
                    }

                    // 创建客户端连接对象
                    var clientConnection = new ClientConnection(clientPipeName, pipeServer);
                    _clients.TryAdd(clientPipeName, clientConnection);

                    Log.Information($"客户端已连接: {clientPipeName}");
                    ClientConnected?.Invoke(clientPipeName, clientConnection);

                    // 启动客户端消息处理任务
                    var clientTask = HandleClientAsync(clientPipeName, clientConnection, cancellationToken);
                    _serverTasks.Add(clientTask);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error($"服务器循环异常: {ex.Message}");
                    await Task.Delay(1000, cancellationToken); // 等待一秒后重试
                }
            }
        }

        private async Task HandleClientAsync(string clientId, ClientConnection client, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && client.IsConnected)
                {
                    var message = await client.ReceiveMessageAsync(cancellationToken);
                    if (message != null)
                    {
                        message.ReceiverId = clientId; // 设置接收者ID
                        MessageReceived?.Invoke(clientId, message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 正常取消
            }
            catch (Exception ex)
            {
                Log.Error($"处理客户端 {clientId} 消息时发生异常: {ex.Message}");
            }
            finally
            {
                // 清理客户端连接
                _clients.TryRemove(clientId, out _);
                client.Dispose();
                ClientDisconnected?.Invoke(clientId);
                Log.Information($"客户端已断开: {clientId}");
            }
        }

        private async Task NotifyAllClientsShutdown()
        {
            var shutdownMessage = new IpcMessage
            {
                Type = IpcCommandType.Shutdown,
                Content = "Server is shutting down",
                SenderId = "Server"
            };

            await BroadcastMessageAsync(shutdownMessage);
            await Task.Delay(1000); // 给客户端时间处理关闭消息
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                StopAsync().Wait(5000); // 最多等待5秒
                _cancellationTokenSource.Dispose();
                _disposed = true;
            }
        }

        public ConcurrentDictionary<string, ClientConnection> GetClients()
        {
            return _clients;
        }
    }

    /// <summary>
    /// 客户端连接类
    /// </summary>
    public class ClientConnection : IDisposable
    {
        private readonly string _clientId;
        private readonly NamedPipeServerStream _pipeStream;
        private readonly SemaphoreSlim _sendSemaphore;
        private bool _disposed;

        public string ClientId => _clientId;
        public bool IsConnected => _pipeStream.IsConnected && !_disposed;

        public ClientConnection(string clientId, NamedPipeServerStream pipeStream)
        {
            _clientId = clientId;
            _pipeStream = pipeStream;
            _sendSemaphore = new SemaphoreSlim(1, 1);
        }

        public async Task<bool> SendMessageAsync(IpcMessage message)
        {
            if (!IsConnected || _disposed)
                return false;

            try
            {
                await _sendSemaphore.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return false;
            }

            try
            {
                await IpcHelper.SendMessageAsync(_pipeStream, message);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"向客户端 {_clientId} 发送消息失败: {ex.Message}");
                return false;
            }
            finally
            {
                try
                {
                    _sendSemaphore.Release();
                }
                catch (ObjectDisposedException)
                {
                    // 忽略已释放的信号量
                }
            }
        }

        public async Task<IpcMessage> ReceiveMessageAsync(CancellationToken cancellationToken)
        {
            if (!IsConnected)
                return null;

            try
            {
                return await IpcHelper.ReceiveMessageAsync(_pipeStream, cancellationToken);
            }
            catch (Exception ex)
            {
                Log.Error($"从客户端 {_clientId} 接收消息失败: {ex.Message}");
                return null;
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _pipeStream?.Dispose();
                _sendSemaphore?.Dispose();
                _disposed = true;
            }
        }
    }
}
