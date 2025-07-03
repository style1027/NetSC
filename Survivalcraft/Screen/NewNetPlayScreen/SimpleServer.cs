using System;

namespace Game
{
    /// <summary>
    /// 服务器状态枚举
    /// </summary>
    public enum ServerState
    {
        Unknown,
        Checking,
        Online,
        Offline
    }

    /// <summary>
    /// 简化的服务器信息类
    /// </summary>
    public class SimpleServer
    {
        public string Name { get; set; }
        public string Address { get; set; }
        public ServerState State { get; set; } = ServerState.Unknown;
        public string Version { get; set; } = "";
        public ushort PlayerCount { get; set; } = 0;
        public ushort MaxPlayerCount { get; set; } = 0;
        public GameMode GameMode { get; set; } = GameMode.Survival;
        public float TimeOfDay { get; set; } = 0.5f;
        public Season Season { get; set; } = Season.Summer;
        public float TimeOfSeason { get; set; } = 0.5f;
        public bool IsNeedLoginCommunity { get; set; } = false;
        public bool HasPassword { get; set; } = false;
        public long Ping { get; set; } = 0;
        public bool IsFavorite { get; set; } = false;  // 是否为收藏服务器
        public bool IsLocalDiscovered { get; set; } = false;  // 是否为本地发现的服务器
        public bool IsCloudServer { get; set; } = false;  // 是否为云端服务器

        public override string ToString()
        {
            return Name; // 只显示名称，不显示IP地址
        }

        /// <summary>
        /// 创建一个新的服务器实例
        /// </summary>
        public static SimpleServer Create(string name, string address, bool isFavorite = false)
        {
            return new SimpleServer
            {
                Name = name,
                Address = address,
                State = ServerState.Unknown,
                IsFavorite = isFavorite
            };
        }

        /// <summary>
        /// 重置服务器状态为未知
        /// </summary>
        public void ResetState()
        {
            State = ServerState.Unknown;
            Ping = 0;
            PlayerCount = 0;
            MaxPlayerCount = 0;
            Version = "";
            HasPassword = false;
            IsNeedLoginCommunity = false;
        }

        /// <summary>
        /// 检查服务器地址是否相等
        /// </summary>
        public bool HasSameAddress(string address)
        {
            return Address.Equals(address, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 检查服务器地址是否相等
        /// </summary>
        public bool HasSameAddress(SimpleServer other)
        {
            return other != null && HasSameAddress(other.Address);
        }
    }
}
