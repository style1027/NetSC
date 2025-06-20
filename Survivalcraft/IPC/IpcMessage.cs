using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Game.IPC
{
    /// <summary>
    /// IPC命令类型枚举
    /// </summary>
    public enum IpcCommandType
    {
        /// <summary>
        /// 普通消息
        /// </summary>
        Message,
        
        /// <summary>
        /// 执行命令
        /// </summary>
        Execute,
        
        /// <summary>
        /// 关闭进程
        /// </summary>
        Shutdown,
        
        /// <summary>
        /// 心跳检测
        /// </summary>
        Heartbeat,
        
        /// <summary>
        /// 维度管理相关
        /// </summary>
        DimensionCommand,
        
        /// <summary>
        /// 玩家数据同步
        /// </summary>
        PlayerDataSync,
        
        /// <summary>
        /// 世界数据同步
        /// </summary>
        WorldDataSync,
        
        /// <summary>
        /// 错误报告
        /// </summary>
        Error,
        
        /// <summary>
        /// 响应消息
        /// </summary>
        Response
    }

    /// <summary>
    /// 维度操作类型
    /// </summary>
    public enum DimensionOperation
    {
        Create,
        Load,
        Unload,
        Save,
        Transfer,
        Query
    }

    /// <summary>
    /// IPC消息基类
    /// </summary>
    public class IpcMessage
    {
        /// <summary>
        /// 消息ID，用于请求-响应匹配
        /// </summary>
        public string MessageId { get; set; } = Guid.NewGuid().ToString();
        
        /// <summary>
        /// 命令类型
        /// </summary>
        public IpcCommandType Type { get; set; }
        
        /// <summary>
        /// 消息内容
        /// </summary>
        public string Content { get; set; } = string.Empty;
        
        /// <summary>
        /// 附加数据（JSON格式）
        /// </summary>
        public string Data { get; set; }

        /// <summary>
        /// 发送者标识
        /// </summary>
        public string SenderId { get; set; } = string.Empty;

        /// <summary>
        /// 接收者标识
        /// </summary>
        public string ReceiverId { get; set; }

        /// <summary>
        /// 时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// 是否需要响应
        /// </summary>
        public bool RequiresResponse { get; set; } = false;

        /// <summary>
        /// 响应的原始消息ID
        /// </summary>
        public string ResponseToMessageId { get; set; }

        /// <summary>
        /// 序列化为JSON
        /// </summary>
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.None);
        }

        /// <summary>
        /// 从JSON反序列化
        /// </summary>
        public static IpcMessage FromJson(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<IpcMessage>(json);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 创建响应消息
        /// </summary>
        public IpcMessage CreateResponse(string content, string data = null)
        {
            return new IpcMessage
            {
                Type = IpcCommandType.Response,
                Content = content,
                Data = data,
                SenderId = ReceiverId ?? string.Empty,
                ReceiverId = SenderId,
                ResponseToMessageId = MessageId,
                RequiresResponse = false
            };
        }
    }

    /// <summary>
    /// 维度管理消息
    /// </summary>
    public class DimensionMessage : IpcMessage
    {
        /// <summary>
        /// 维度操作类型
        /// </summary>
        public DimensionOperation Operation { get; set; }
        
        /// <summary>
        /// 维度ID
        /// </summary>
        public string DimensionId { get; set; } = string.Empty;
        
        /// <summary>
        /// 维度名称
        /// </summary>
        public string DimensionName { get; set; }

        public DimensionMessage()
        {
            Type = IpcCommandType.DimensionCommand;
        }
    }

    /// <summary>
    /// 玩家数据同步消息
    /// </summary>
    public class PlayerDataMessage : IpcMessage
    {
        /// <summary>
        /// 玩家GUID
        /// </summary>
        public string PlayerGuid { get; set; } = string.Empty;
        
        /// <summary>
        /// 玩家名称
        /// </summary>
        public string PlayerName { get; set; } = string.Empty;
        
        /// <summary>
        /// 操作类型（Join, Leave, Update等）
        /// </summary>
        public string Action { get; set; } = string.Empty;

        public PlayerDataMessage()
        {
            Type = IpcCommandType.PlayerDataSync;
        }
    }

    /// <summary>
    /// 世界数据同步消息
    /// </summary>
    public class WorldDataMessage : IpcMessage
    {
        /// <summary>
        /// 世界名称
        /// </summary>
        public string WorldName { get; set; } = string.Empty;
        
        /// <summary>
        /// 操作类型
        /// </summary>
        public string Action { get; set; } = string.Empty;
        
        /// <summary>
        /// 区块坐标（如果适用）
        /// </summary>
        public string ChunkCoordinates { get; set; }

        public WorldDataMessage()
        {
            Type = IpcCommandType.WorldDataSync;
        }
    }

    /// <summary>
    /// 错误消息
    /// </summary>
    public class ErrorMessage : IpcMessage
    {
        /// <summary>
        /// 错误代码
        /// </summary>
        public string ErrorCode { get; set; } = string.Empty;
        
        /// <summary>
        /// 错误详情
        /// </summary>
        public string ErrorDetails { get; set; } = string.Empty;
        
        /// <summary>
        /// 堆栈跟踪
        /// </summary>
        public string StackTrace { get; set; }

        public ErrorMessage()
        {
            Type = IpcCommandType.Error;
        }

        public ErrorMessage(Exception ex) : this()
        {
            ErrorCode = ex.GetType().Name;
            ErrorDetails = ex.Message;
            StackTrace = ex.StackTrace;
            Content = $"Error: {ex.Message}";
        }
    }
}
