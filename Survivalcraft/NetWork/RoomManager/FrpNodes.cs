using System;
using System.Linq;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP节点管理
    /// </summary>
    public static class FrpNodes
    {
        /// <summary>
        /// 测试节点列表
        /// </summary>
        public static readonly FrpNode[] TestNodes = {
            new FrpNode("测试节点1", "110.41.78.61", 47329, "华北", "test_token_1"),
            new FrpNode("测试节点2", "frp2.example.com", 7000, "华东", "test_token_2"),
            new FrpNode("测试节点3", "frp3.example.com", 7000, "华南", "test_token_3"),
            new FrpNode("本地测试", "127.0.0.1", 7000, "本地", "local_test")
        };

        /// <summary>
        /// 获取所有可用节点
        /// </summary>
        public static FrpNode[] GetAvailableNodes()
        {
            return TestNodes.Where(n => n.IsAvailable).ToArray();
        }

        /// <summary>
        /// 根据名称获取节点
        /// </summary>
        public static FrpNode GetNodeByName(string name)
        {
            return TestNodes.FirstOrDefault(n => n.Name == name);
        }

        /// <summary>
        /// 获取最佳节点（延迟最低）
        /// </summary>
        public static FrpNode GetBestNode()
        {
            var availableNodes = GetAvailableNodes();
            if (availableNodes.Length == 0)
                return null;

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
            var tasks = TestNodes.Select(TestNodePing).ToArray();
            await Task.WhenAll(tasks);
            
            Log.Information("节点延迟测试完成:");
            foreach (var node in TestNodes)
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
    }
}
