using System;

namespace Game.NetWork
{
    /// <summary>
    /// FRP节点信息
    /// </summary>
    public class FrpNode
    {
        /// <summary>
        /// 节点名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 服务器地址
        /// </summary>
        public string ServerAddr { get; set; }

        /// <summary>
        /// 服务器端口
        /// </summary>
        public int ServerPort { get; set; }

        /// <summary>
        /// 地区
        /// </summary>
        public string Region { get; set; }

        /// <summary>
        /// 延迟（毫秒）
        /// </summary>
        public int Ping { get; set; } = -1;

        /// <summary>
        /// 认证令牌
        /// </summary>
        public string Token { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsAvailable { get; set; } = true;

        public FrpNode()
        {
        }

        public FrpNode(string name, string serverAddr, int serverPort, string region, string token = "")
        {
            Name = name;
            ServerAddr = serverAddr;
            ServerPort = serverPort;
            Region = region;
            Token = token;
        }

        public override string ToString()
        {
            return $"{Name} ({Region}) - {(Ping > 0 ? $"{Ping}ms" : "未测试")}";
        }
    }

    /// <summary>
    /// FRP连接状态
    /// </summary>
    public enum FrpConnectionStatus
    {
        Disconnected,   // 未连接
        Connecting,     // 连接中
        Connected,      // 已连接
        Failed,         // 连接失败
        Blocked         // 被阻止
    }

    /// <summary>
    /// FRP错误类型
    /// </summary>
    public enum FrpErrorType
    {
        ProcessBlocked,     // 进程被阻止
        NetworkError,       // 网络错误
        ServerFull,         // 服务器已满
        AuthFailed,         // 认证失败
        ConfigError,        // 配置错误
        PermissionDenied,   // 权限不足
        NotSupported,       // 不支持
        Unknown             // 未知错误
    }

    /// <summary>
    /// FRP错误信息
    /// </summary>
    public class FrpError
    {
        public FrpErrorType Type { get; set; }
        public string Message { get; set; }
        public Exception Exception { get; set; }

        public FrpError(FrpErrorType type, string message, Exception exception = null)
        {
            Type = type;
            Message = message;
            Exception = exception;
        }
    }

    /// <summary>
    /// FRP连接结果
    /// </summary>
    public class FrpConnectionResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 公网访问地址
        /// </summary>
        public string PublicAddress { get; set; }

        /// <summary>
        /// 公网端口
        /// </summary>
        public int PublicPort { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public FrpError Error { get; set; }

        /// <summary>
        /// 隧道ID
        /// </summary>
        public string TunnelId { get; set; }

        /// <summary>
        /// 使用的FRP节点
        /// </summary>
        public FrpNode Node { get; set; }

        public static FrpConnectionResult CreateSuccess(string publicAddress, int publicPort, string tunnelId, FrpNode node)
        {
            return new FrpConnectionResult
            {
                Success = true,
                PublicAddress = publicAddress,
                PublicPort = publicPort,
                TunnelId = tunnelId,
                Node = node
            };
        }

        public static FrpConnectionResult CreateFailure(FrpError error)
        {
            return new FrpConnectionResult
            {
                Success = false,
                Error = error
            };
        }
    }

    /// <summary>
    /// FRPC状态
    /// </summary>
    public enum FrpcStatus
    {
        Available,          // 可用
        Blocked,            // 被阻止
        Missing,            // 不存在
        PermissionDenied    // 权限不足
    }
}
