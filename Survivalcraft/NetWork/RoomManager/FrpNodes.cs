using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP节点管理
    /// </summary>
    public static class FrpNodes
    {
        /// <summary>
        /// 硬编码备用节点列表（作为最后的备用方案）
        /// </summary>
        public static readonly FrpNode[] HardcodedNodes = {
            new FrpNode("测试节点1", "110.41.78.61", 47329, "华北", "test_token_1"),
            new FrpNode("测试节点2", "frp2.example.com", 7000, "华东", "test_token_2"),
            new FrpNode("测试节点3", "frp3.example.com", 7000, "华南", "test_token_3"),
            new FrpNode("本地测试", "127.0.0.1", 7000, "本地", "local_test")
        };

        /// <summary>
        /// 云端获取的节点列表
        /// </summary>
        private static List<FrpNode> _cloudNodes = new List<FrpNode>();

        /// <summary>
        /// 云端节点管理器
        /// </summary>
        private static FrpCloudManager _cloudManager = new FrpCloudManager();

        /// <summary>
        /// 测试节点列表（保持向后兼容）
        /// </summary>
        public static FrpNode[] TestNodes => GetAllAvailableNodes();

        /// <summary>
        /// 获取所有可用节点（智能合并云端和硬编码节点）
        /// </summary>
        public static FrpNode[] GetAvailableNodes()
        {
            return GetAllAvailableNodes().Where(n => n.IsAvailable).ToArray();
        }

        /// <summary>
        /// 获取所有节点（仅云端节点）
        /// </summary>
        private static FrpNode[] GetAllAvailableNodes()
        {
            lock (_cloudNodes)
            {
                return _cloudNodes.ToArray();
            }
        }

        /// <summary>
        /// 获取所有节点（包含硬编码备用节点，仅在紧急情况下使用）
        /// </summary>
        private static FrpNode[] GetAllNodesWithFallback()
        {
            var allNodes = new List<FrpNode>();

            // 优先使用云端节点
            lock (_cloudNodes)
            {
                if (_cloudNodes.Count > 0)
                {
                    allNodes.AddRange(_cloudNodes);
                }
            }

            // 如果云端节点为空，添加硬编码节点作为最后备用
            if (allNodes.Count == 0)
            {
                allNodes.AddRange(HardcodedNodes);
                Log.Warning("云端节点为空，使用硬编码备用节点");
            }

            // 去重（基于服务器地址和端口）
            var uniqueNodes = allNodes
                .GroupBy(n => $"{n.ServerAddr}:{n.ServerPort}")
                .Select(g => g.First())
                .ToArray();

            return uniqueNodes;
        }

        /// <summary>
        /// 根据名称获取节点
        /// </summary>
        public static FrpNode GetNodeByName(string name)
        {
            return GetAllAvailableNodes().FirstOrDefault(n => n.Name == name);
        }

        /// <summary>
        /// 获取最佳节点（延迟最低）
        /// </summary>
        public static FrpNode GetBestNode()
        {
            var availableNodes = GetAvailableNodes();
            if (availableNodes.Length == 0)
            {
                // 如果云端节点为空，尝试使用备用节点
                var fallbackNodes = GetAllNodesWithFallback();
                if (fallbackNodes.Length == 0)
                    return null;

                var bestFallback = fallbackNodes.Where(n => n.Ping > 0).OrderBy(n => n.Ping).FirstOrDefault();
                return bestFallback ?? fallbackNodes[0];
            }

            // 返回延迟最低的节点，如果没有测试过延迟则返回第一个
            var bestNode = availableNodes.Where(n => n.Ping > 0).OrderBy(n => n.Ping).FirstOrDefault();
            return bestNode ?? availableNodes[0];
        }

        /// <summary>
        /// 测试节点延迟
        /// </summary>
        public static async Task<int> TestNodePing(FrpNode node)
        {
            try
            {
                using (var ping = new Ping())
                {
                    var reply = await ping.SendPingAsync(node.ServerAddr, 5000);
                    if (reply.Status == IPStatus.Success)
                    {
                        node.Ping = (int)reply.RoundtripTime;
                        node.IsAvailable = true;
                        return node.Ping;
                    }
                    else
                    {
                        node.IsAvailable = false;
                        node.Ping = -1;
                        return -1;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"测试节点 {node.Name} 延迟失败: {ex.Message}");
                node.IsAvailable = false;
                node.Ping = -1;
                return -1;
            }
        }

        /// <summary>
        /// 测试所有节点延迟
        /// </summary>
        public static async Task TestAllNodesPing()
        {
            var allNodes = GetAllAvailableNodes();
            var tasks = allNodes.Select(TestNodePing).ToArray();
            await Task.WhenAll(tasks);

            Log.Information("节点延迟测试完成:");
            foreach (var node in allNodes)
            {
                if (node.IsAvailable)
                {
                    Log.Information($"  {node.Name}: {node.Ping}ms");
                }
                else
                {
                    Log.Warning($"  {node.Name}: 不可用");
                }
            }
        }

        /// <summary>
        /// 获取节点显示名称列表
        /// </summary>
        public static string[] GetNodeDisplayNames()
        {
            return GetAvailableNodes().Select(n => n.ToString()).ToArray();
        }

        /// <summary>
        /// 根据显示名称获取节点
        /// </summary>
        public static FrpNode GetNodeByDisplayName(string displayName)
        {
            return GetAvailableNodes().FirstOrDefault(n => n.ToString() == displayName);
        }

        /// <summary>
        /// 初始化云端节点管理器（在游戏启动时调用）
        /// </summary>
        public static void InitializeCloudNodes()
        {
            _cloudManager.LoadCloudNodesAsync();
        }

        /// <summary>
        /// 更新云端节点列表（内部方法，由FrpCloudManager调用）
        /// </summary>
        internal static void UpdateCloudNodes(List<FrpNode> cloudNodes)
        {
            lock (_cloudNodes)
            {
                _cloudNodes.Clear();
                _cloudNodes.AddRange(cloudNodes);
                Log.Information($"已更新云端FRP节点列表，共 {cloudNodes.Count} 个节点");
            }
        }

        /// <summary>
        /// 获取云端节点数量
        /// </summary>
        public static int GetCloudNodeCount()
        {
            lock (_cloudNodes)
            {
                return _cloudNodes.Count;
            }
        }

        /// <summary>
        /// 检查云端节点是否正在加载中
        /// </summary>
        public static bool IsCloudNodesLoading()
        {
            return _cloudManager.IsLoading();
        }

        /// <summary>
        /// 检查云端节点是否已完成加载
        /// </summary>
        public static bool IsCloudNodesLoadCompleted()
        {
            return _cloudManager.IsLoadCompleted();
        }
    }
}
