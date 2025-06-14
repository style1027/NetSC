using System;
using System.Net;

namespace Game.NetWork
{
    /// <summary>
    /// 房间信息数据结构
    /// </summary>
    public class RoomInfo
    {
        /// <summary>
        /// 房间唯一ID
        /// </summary>
        public string RoomId { get; set; }

        /// <summary>
        /// 房间名称（世界名称）
        /// </summary>
        public string RoomName { get; set; }

        /// <summary>
        /// 房间密码（可选）
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// 是否有密码保护
        /// </summary>
        public bool HasPassword => !string.IsNullOrEmpty(Password);

        /// <summary>
        /// 内网地址
        /// </summary>
        public IPEndPoint LocalEndPoint { get; set; }

        /// <summary>
        /// 公网地址
        /// </summary>
        public IPEndPoint PublicEndPoint { get; set; }

        /// <summary>
        /// 当前人数
        /// </summary>
        public int CurrentPlayers { get; set; }

        /// <summary>
        /// 最大人数
        /// </summary>
        public int MaxPlayers { get; set; }

        /// <summary>
        /// 房间状态
        /// </summary>
        public RoomStatus Status { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>
        /// 最后心跳时间
        /// </summary>
        public DateTime LastHeartbeat { get; set; }

        /// <summary>
        /// 房主信息
        /// </summary>
        public string HostName { get; set; }

        /// <summary>
        /// 延迟（毫秒）
        /// </summary>
        public int Ping { get; set; }

        /// <summary>
        /// 是否对外开放
        /// </summary>
        public bool IsPublic { get; set; }

        /// <summary>
        /// 中转服务器地址
        /// </summary>
        public string RelayServer { get; set; }

        /// <summary>
        /// 端口映射状态
        /// </summary>
        public PortMappingStatus MappingStatus { get; set; }

        /// <summary>
        /// 连接方式
        /// </summary>
        public ConnectionMethod ConnectionMethod { get; set; }

        /// <summary>
        /// 游戏版本
        /// </summary>
        public string GameVersion { get; set; }

        /// <summary>
        /// 世界设置摘要
        /// </summary>
        public string WorldSettings { get; set; }

        public RoomInfo()
        {
            RoomId = Guid.NewGuid().ToString();
            CreatedTime = DateTime.Now;
            LastHeartbeat = DateTime.Now;
            Status = RoomStatus.Creating;
            MappingStatus = PortMappingStatus.Unknown;
            ConnectionMethod = ConnectionMethod.Direct;
            GameVersion = VersionsManager.Version;
        }

        /// <summary>
        /// 更新心跳时间
        /// </summary>
        public void UpdateHeartbeat()
        {
            LastHeartbeat = DateTime.Now;
        }

        /// <summary>
        /// 检查房间是否过期
        /// </summary>
        public bool IsExpired(TimeSpan timeout)
        {
            return DateTime.Now - LastHeartbeat > timeout;
        }

        /// <summary>
        /// 获取显示用的地址
        /// </summary>
        public string GetDisplayAddress()
        {
            if (PublicEndPoint != null && MappingStatus == PortMappingStatus.Success)
            {
                return PublicEndPoint.ToString();
            }
            return LocalEndPoint?.ToString() ?? "未知";
        }

        /// <summary>
        /// 获取连接用的地址
        /// </summary>
        public IPEndPoint GetConnectionEndPoint()
        {
            // 优先使用公网地址
            if (PublicEndPoint != null && MappingStatus == PortMappingStatus.Success)
            {
                return PublicEndPoint;
            }
            return LocalEndPoint;
        }
    }

    /// <summary>
    /// 房间状态枚举
    /// </summary>
    public enum RoomStatus
    {
        Creating,    // 创建中
        Running,     // 运行中
        Full,        // 已满
        Closed,      // 已关闭
        Error        // 错误状态
    }

    /// <summary>
    /// 端口映射状态枚举
    /// </summary>
    public enum PortMappingStatus
    {
        Unknown,     // 未知
        Testing,     // 测试中
        Success,     // 成功
        Failed,      // 失败
        NotSupported // 不支持
    }

    /// <summary>
    /// 连接方式枚举
    /// </summary>
    public enum ConnectionMethod
    {
        Direct,      // 直连
        FRP,         // FRP穿透
        Relay        // 服务器中继（预留）
    }
}
