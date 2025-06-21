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
        /// 错误信息
        /// </summary>
        Error,

        /// <summary>
        /// 响应消息
        /// </summary>
        Response,

        /// <summary>
        /// 日志消息
        /// </summary>
        Log,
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
