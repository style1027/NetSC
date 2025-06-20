using System;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using Engine;

namespace Game.IPC
{
    /// <summary>
    /// IPC客户端，用于连接到IPC服务器
    /// </summary>
    public class IpcClient : IDisposable
    {
        private readonly string _pipeName;
        private readonly string _clientId;
        private NamedPipeClientStream _pipeStream;
        private readonly CancellationTokenSource _cancellationTokenSource;
        private Task _messageHandlerTask;
        private bool _isConnected;
        private bool _disposed;

        /// <summary>
        /// 连接建立事件
        /// </summary>
        public event Action Connected;

        /// <summary>
        /// 连接断开事件
        /// </summary>
        public event Action Disconnected;

        /// <summary>
        /// 消息接收事件
        /// </summary>
        public event Action<IpcMessage> MessageReceived;

        public bool IsConnected => _isConnected && _pipeStream != null && _pipeStream.IsConnected;
        public string ClientId => _clientId;

        public IpcClient(string pipeName, string clientId = null)
        {
            _pipeName = pipeName ?? throw new ArgumentNullException(nameof(pipeName));
            _clientId = clientId ?? System.Diagnostics.Process.GetCurrentProcess().Id.ToString();
            _cancellationTokenSource = new CancellationTokenSource();
        }

        /// <summary>
        /// 连接到IPC服务器
        /// </summary>
        public async Task<bool> ConnectAsync(int timeoutMs = 5000)
        {
            if (_isConnected)
                return true;

            try
            {
                _pipeStream = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                
                Log.Information($"IPC客户端尝试连接到管道: {_pipeName}");
                
                using (var cts = new CancellationTokenSource(timeoutMs))
                {
                    await _pipeStream.ConnectAsync(cts.Token);
                }

                _isConnected = true;
                Log.Information($"IPC客户端已连接到服务器，管道: {_pipeName}");

                // 发送初始连接消息
                var connectMessage = new IpcMessage
                {
                    Type = IpcCommandType.Message,
                    Content = $"Client {_clientId} connected",
                    SenderId = _clientId
                };
                await SendMessageAsync(connectMessage);

                // 启动消息处理任务
                _messageHandlerTask = Task.Run(async () => await MessageHandlerLoop(_cancellationTokenSource.Token));

                Connected?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"IPC客户端连接失败: {ex.Message}");
                _pipeStream?.Dispose();
                _pipeStream = null;
                _isConnected = false;
                return false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public async Task DisconnectAsync()
        {
            if (!_isConnected)
                return;

            Log.Information("IPC客户端正在断开连接...");

            // 发送断开连接消息
            try
            {
                var disconnectMessage = new IpcMessage
                {
                    Type = IpcCommandType.Message,
                    Content = $"Client {_clientId} disconnecting",
                    SenderId = _clientId
                };
                await SendMessageAsync(disconnectMessage);
            }
            catch
            {
                // 忽略发送断开消息时的错误
            }

            _isConnected = false;
            _cancellationTokenSource.Cancel();

            // 等待消息处理任务完成
            if (_messageHandlerTask != null)
            {
                try
                {
                    await _messageHandlerTask;
                }
                catch (OperationCanceledException)
                {
                    // 正常取消
                }
            }

            _pipeStream?.Dispose();
            _pipeStream = null;

            Disconnected?.Invoke();
            Log.Information("IPC客户端已断开连接");
        }

        /// <summary>
        /// 发送消息到服务器
        /// </summary>
        public async Task<bool> SendMessageAsync(IpcMessage message)
        {
            if (!IsConnected || _pipeStream == null)
                return false;

            try
            {
                message.SenderId = _clientId; // 确保发送者ID正确
                await IpcHelper.SendMessageAsync(_pipeStream, message);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"IPC客户端发送消息失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 发送请求并等待响应
        /// </summary>
        public async Task<IpcMessage> SendRequestAsync(IpcMessage request, int timeoutMs = 5000)
        {
            if (!IsConnected)
                return null;

            request.RequiresResponse = true;
            request.SenderId = _clientId;

            var responseReceived = new TaskCompletionSource<IpcMessage>();
            var requestId = request.MessageId;

            // 临时订阅响应消息
            void OnMessageReceived(IpcMessage msg)
            {
                if (msg.Type == IpcCommandType.Response && msg.ResponseToMessageId == requestId)
                {
                    responseReceived.SetResult(msg);
                }
            }

            MessageReceived += OnMessageReceived;

            try
            {
                // 发送请求
                if (!await SendMessageAsync(request))
                {
                    return null;
                }

                // 等待响应
                using (var cts = new CancellationTokenSource(timeoutMs))
                {
                    cts.Token.Register(() => responseReceived.TrySetResult(null));

                    return await responseReceived.Task;
                }
            }
            finally
            {
                MessageReceived -= OnMessageReceived;
            }
        }

        private async Task MessageHandlerLoop(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && IsConnected && _pipeStream != null)
                {
                    var message = await IpcHelper.ReceiveMessageAsync(_pipeStream, cancellationToken);
                    if (message != null)
                    {
                        // 处理特殊消息类型
                        if (message.Type == IpcCommandType.Shutdown)
                        {
                            Log.Information("收到服务器关闭通知");
                            break;
                        }

                        MessageReceived?.Invoke(message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 正常取消
            }
            catch (Exception ex)
            {
                Log.Error($"IPC客户端消息处理循环异常: {ex.Message}");
            }
            finally
            {
                if (_isConnected)
                {
                    _isConnected = false;
                    Disconnected?.Invoke();
                }
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                DisconnectAsync().Wait(3000); // 最多等待3秒
                _cancellationTokenSource.Dispose();
                _disposed = true;
            }
        }
    }
}
