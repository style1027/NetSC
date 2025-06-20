using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Game.IPC
{
    /// <summary>
    /// IPC通信辅助类
    /// </summary>
    public static class IpcHelper
    {
        private const int MESSAGE_HEADER_SIZE = 4; // 消息长度头部大小（4字节）
        private const int MAX_MESSAGE_SIZE = 1024 * 1024; // 最大消息大小（1MB）

        /// <summary>
        /// 发送IPC消息
        /// </summary>
        public static async Task SendMessageAsync(Stream stream, IpcMessage message)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            try
            {
                // 序列化消息
                string jsonMessage = message.ToJson();
                byte[] messageBytes = Encoding.UTF8.GetBytes(jsonMessage);

                // 检查消息大小
                if (messageBytes.Length > MAX_MESSAGE_SIZE)
                {
                    throw new InvalidOperationException($"消息大小超过限制: {messageBytes.Length} > {MAX_MESSAGE_SIZE}");
                }

                // 发送消息长度头部
                byte[] lengthBytes = BitConverter.GetBytes(messageBytes.Length);
                await stream.WriteAsync(lengthBytes, 0, MESSAGE_HEADER_SIZE);

                // 发送消息内容
                await stream.WriteAsync(messageBytes, 0, messageBytes.Length);
                await stream.FlushAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"发送IPC消息失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 接收IPC消息
        /// </summary>
        public static async Task<IpcMessage> ReceiveMessageAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            try
            {
                // 读取消息长度头部
                byte[] lengthBytes = new byte[MESSAGE_HEADER_SIZE];
                int totalRead = 0;
                
                while (totalRead < MESSAGE_HEADER_SIZE)
                {
                    int read = await stream.ReadAsync(lengthBytes, totalRead, MESSAGE_HEADER_SIZE - totalRead, cancellationToken);
                    if (read == 0)
                    {
                        // 流已关闭
                        return null;
                    }
                    totalRead += read;
                }

                // 解析消息长度
                int messageLength = BitConverter.ToInt32(lengthBytes, 0);
                
                // 验证消息长度
                if (messageLength <= 0 || messageLength > MAX_MESSAGE_SIZE)
                {
                    throw new InvalidOperationException($"无效的消息长度: {messageLength}");
                }

                // 读取消息内容
                byte[] messageBytes = new byte[messageLength];
                totalRead = 0;
                
                while (totalRead < messageLength)
                {
                    int read = await stream.ReadAsync(messageBytes, totalRead, messageLength - totalRead, cancellationToken);
                    if (read == 0)
                    {
                        throw new InvalidOperationException("流在读取消息内容时意外关闭");
                    }
                    totalRead += read;
                }

                // 反序列化消息
                string jsonMessage = Encoding.UTF8.GetString(messageBytes);
                return IpcMessage.FromJson(jsonMessage);
            }
            catch (OperationCanceledException)
            {
                // 正常取消
                return null;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"接收IPC消息失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 创建心跳消息
        /// </summary>
        public static IpcMessage CreateHeartbeatMessage(string senderId)
        {
            return new IpcMessage
            {
                Type = IpcCommandType.Heartbeat,
                Content = "Heartbeat",
                SenderId = senderId,
                Timestamp = DateTime.UtcNow
            };
        }

        /// <summary>
        /// 创建错误消息
        /// </summary>
        public static ErrorMessage CreateErrorMessage(string senderId, Exception exception)
        {
            return new ErrorMessage(exception)
            {
                SenderId = senderId
            };
        }

        /// <summary>
        /// 创建维度操作消息
        /// </summary>
        public static DimensionMessage CreateDimensionMessage(string senderId, DimensionOperation operation, string dimensionId, string dimensionName = null)
        {
            return new DimensionMessage
            {
                SenderId = senderId,
                Operation = operation,
                DimensionId = dimensionId,
                DimensionName = dimensionName,
                Content = $"Dimension {operation}: {dimensionId}"
            };
        }

        /// <summary>
        /// 创建玩家数据消息
        /// </summary>
        public static PlayerDataMessage CreatePlayerDataMessage(string senderId, string playerGuid, string playerName, string action)
        {
            return new PlayerDataMessage
            {
                SenderId = senderId,
                PlayerGuid = playerGuid,
                PlayerName = playerName,
                Action = action,
                Content = $"Player {action}: {playerName} ({playerGuid})"
            };
        }

        /// <summary>
        /// 创建世界数据消息
        /// </summary>
        public static WorldDataMessage CreateWorldDataMessage(string senderId, string worldName, string action, string chunkCoordinates = null)
        {
            return new WorldDataMessage
            {
                SenderId = senderId,
                WorldName = worldName,
                Action = action,
                ChunkCoordinates = chunkCoordinates,
                Content = $"World {action}: {worldName}"
            };
        }

        /// <summary>
        /// 验证消息完整性
        /// </summary>
        public static bool ValidateMessage(IpcMessage message)
        {
            if (message == null)
                return false;

            // 基本验证
            if (string.IsNullOrEmpty(message.MessageId) || 
                string.IsNullOrEmpty(message.SenderId))
                return false;

            // 时间戳验证（不能太旧或太新）
            var now = DateTime.UtcNow;
            var timeDiff = Math.Abs((now - message.Timestamp).TotalMinutes);
            if (timeDiff > 60) // 超过60分钟认为无效
                return false;

            return true;
        }

        /// <summary>
        /// 生成管道名称
        /// </summary>
        public static string GeneratePipeName(string baseName, string suffix = null)
        {
            var pipeName = $"SurvivalCraft_IPC_{baseName}";
            if (!string.IsNullOrEmpty(suffix))
            {
                pipeName += $"_{suffix}";
            }
            return pipeName;
        }

        /// <summary>
        /// 检查管道名称是否有效
        /// </summary>
        public static bool IsValidPipeName(string pipeName)
        {
            if (string.IsNullOrWhiteSpace(pipeName))
                return false;

            // Windows管道名称限制
            if (pipeName.Length > 256)
                return false;

            // 不能包含某些特殊字符
            char[] invalidChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
            return pipeName.IndexOfAny(invalidChars) == -1;
        }
    }
}
