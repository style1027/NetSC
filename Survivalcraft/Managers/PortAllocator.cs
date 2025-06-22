using Engine;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

namespace Game
{
    /// <summary>
    /// 端口分配管理器，负责动态分配和管理端口资源
    /// </summary>
    public class PortAllocator
    {
        #region 私有字段

        /// <summary>
        /// 已分配的端口集合
        /// </summary>
        private readonly ConcurrentDictionary<int, DateTime> _allocatedPorts = new ConcurrentDictionary<int, DateTime>();

        /// <summary>
        /// 端口分配范围起始值
        /// </summary>
        private readonly int _portRangeStart;

        /// <summary>
        /// 端口分配范围结束值
        /// </summary>
        private readonly int _portRangeEnd;

        /// <summary>
        /// 下一个候选端口
        /// </summary>
        private int _nextCandidatePort;

        /// <summary>
        /// 同步锁
        /// </summary>
        private readonly object _lock = new object();

        #endregion

        #region 构造函数

        /// <summary>
        /// 初始化端口分配器
        /// </summary>
        /// <param name="startPort">起始端口，默认为25000</param>
        /// <param name="endPort">结束端口，默认为26000</param>
        public PortAllocator(int startPort = 25000, int endPort = 26000)
        {
            if (startPort <= 0 || endPort <= 0 || startPort >= endPort)
            {
                throw new ArgumentException("端口范围无效");
            }

            _portRangeStart = startPort;
            _portRangeEnd = endPort;
            _nextCandidatePort = startPort;

            Log.Information($"端口分配器初始化，端口范围: {startPort}-{endPort}");
        }

        #endregion

        #region 公共属性

        /// <summary>
        /// 获取已分配的端口数量
        /// </summary>
        public int AllocatedPortCount => _allocatedPorts.Count;

        /// <summary>
        /// 获取可用端口数量
        /// </summary>
        public int AvailablePortCount => (_portRangeEnd - _portRangeStart + 1) - _allocatedPorts.Count;

        /// <summary>
        /// 获取已分配的端口列表
        /// </summary>
        public ICollection<int> AllocatedPorts => _allocatedPorts.Keys;

        #endregion

        #region 端口分配和释放

        /// <summary>
        /// 分配一个可用端口
        /// </summary>
        /// <returns>分配的端口号，如果分配失败返回0</returns>
        public int AllocatePort()
        {
            lock (_lock)
            {
                // 检查是否还有可用端口
                if (_allocatedPorts.Count >= (_portRangeEnd - _portRangeStart + 1))
                {
                    Log.Warning("没有可用端口可分配");
                    return 0;
                }

                // 从下一个候选端口开始查找
                int candidatePort = _nextCandidatePort;
                int attempts = 0;
                int maxAttempts = _portRangeEnd - _portRangeStart + 1;

                while (attempts < maxAttempts)
                {
                    // 检查端口是否已被分配
                    if (!_allocatedPorts.ContainsKey(candidatePort))
                    {
                        // 检查端口是否真正可用
                        if (IsPortAvailable(candidatePort))
                        {
                            // 分配端口
                            _allocatedPorts.TryAdd(candidatePort, DateTime.UtcNow);
                            
                            // 更新下一个候选端口
                            _nextCandidatePort = candidatePort + 1;
                            if (_nextCandidatePort > _portRangeEnd)
                            {
                                _nextCandidatePort = _portRangeStart;
                            }

                            Log.Information($"分配端口: {candidatePort}");
                            return candidatePort;
                        }
                    }

                    // 尝试下一个端口
                    candidatePort++;
                    if (candidatePort > _portRangeEnd)
                    {
                        candidatePort = _portRangeStart;
                    }
                    attempts++;
                }

                Log.Error("无法找到可用端口");
                return 0;
            }
        }

        /// <summary>
        /// 尝试分配指定端口
        /// </summary>
        /// <param name="port">要分配的端口号</param>
        /// <returns>分配是否成功</returns>
        public bool TryAllocatePort(int port)
        {
            if (port < _portRangeStart || port > _portRangeEnd)
            {
                Log.Warning($"端口 {port} 超出分配范围 {_portRangeStart}-{_portRangeEnd}");
                return false;
            }

            lock (_lock)
            {
                if (_allocatedPorts.ContainsKey(port))
                {
                    Log.Warning($"端口 {port} 已被分配");
                    return false;
                }

                if (!IsPortAvailable(port))
                {
                    Log.Warning($"端口 {port} 不可用");
                    return false;
                }

                _allocatedPorts.TryAdd(port, DateTime.UtcNow);
                Log.Information($"分配指定端口: {port}");
                return true;
            }
        }

        /// <summary>
        /// 释放指定端口
        /// </summary>
        /// <param name="port">要释放的端口号</param>
        /// <returns>释放是否成功</returns>
        public bool ReleasePort(int port)
        {
            lock (_lock)
            {
                if (_allocatedPorts.TryRemove(port, out _))
                {
                    Log.Information($"释放端口: {port}");
                    return true;
                }

                Log.Warning($"端口 {port} 未被分配，无法释放");
                return false;
            }
        }

        /// <summary>
        /// 释放所有端口
        /// </summary>
        public void ReleaseAllPorts()
        {
            lock (_lock)
            {
                int count = _allocatedPorts.Count;
                _allocatedPorts.Clear();
                _nextCandidatePort = _portRangeStart;
                Log.Information($"释放所有端口，共 {count} 个");
            }
        }

        #endregion

        #region 端口检查

        /// <summary>
        /// 检查端口是否可用
        /// </summary>
        /// <param name="port">要检查的端口号</param>
        /// <returns>端口是否可用</returns>
        public bool IsPortAvailable(int port)
        {
            try
            {
                // 检查TCP端口
                var tcpListeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
                if (tcpListeners.Any(listener => listener.Port == port))
                {
                    return false;
                }

                // 检查UDP端口
                var udpListeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners();
                if (udpListeners.Any(listener => listener.Port == port))
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Warning($"检查端口 {port} 可用性时发生异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取端口使用情况统计
        /// </summary>
        /// <returns>端口使用统计信息</returns>
        public PortUsageStatistics GetUsageStatistics()
        {
            lock (_lock)
            {
                return new PortUsageStatistics
                {
                    TotalPorts = _portRangeEnd - _portRangeStart + 1,
                    AllocatedPorts = _allocatedPorts.Count,
                    AvailablePorts = (_portRangeEnd - _portRangeStart + 1) - _allocatedPorts.Count,
                    PortRangeStart = _portRangeStart,
                    PortRangeEnd = _portRangeEnd,
                    AllocationDetails = _allocatedPorts.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                };
            }
        }

        #endregion
    }

    /// <summary>
    /// 端口使用统计信息
    /// </summary>
    public class PortUsageStatistics
    {
        /// <summary>
        /// 总端口数
        /// </summary>
        public int TotalPorts { get; set; }

        /// <summary>
        /// 已分配端口数
        /// </summary>
        public int AllocatedPorts { get; set; }

        /// <summary>
        /// 可用端口数
        /// </summary>
        public int AvailablePorts { get; set; }

        /// <summary>
        /// 端口范围起始
        /// </summary>
        public int PortRangeStart { get; set; }

        /// <summary>
        /// 端口范围结束
        /// </summary>
        public int PortRangeEnd { get; set; }

        /// <summary>
        /// 分配详情（端口号 -> 分配时间）
        /// </summary>
        public Dictionary<int, DateTime> AllocationDetails { get; set; }

        /// <summary>
        /// 使用率百分比
        /// </summary>
        public double UsagePercentage => TotalPorts > 0 ? (double)AllocatedPorts / TotalPorts * 100 : 0;

        public override string ToString()
        {
            return $"端口使用情况: {AllocatedPorts}/{TotalPorts} ({UsagePercentage:F1}%)";
        }
    }
}
