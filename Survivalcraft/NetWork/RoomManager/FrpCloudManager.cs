using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Engine;
using Newtonsoft.Json;

namespace Game.NetWork
{
    /// <summary>
    /// FRP云端节点管理器
    /// 负责从云端获取FRP节点列表
    /// </summary>
    public class FrpCloudManager
    {
        /// <summary>
        /// 云端FRP节点数据结构
        /// </summary>
        public class CloudFrpNodeInfo
        {
            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("server_addr")]
            public string ServerAddr { get; set; }

            [JsonProperty("server_port")]
            public int ServerPort { get; set; }

            [JsonProperty("region")]
            public string Region { get; set; }

            [JsonProperty("token")]
            public string Token { get; set; }
        }



        /// <summary>
        /// 是否正在加载中
        /// </summary>
        private bool _isLoading = false;

        /// <summary>
        /// 是否已完成加载（成功或失败）
        /// </summary>
        private bool _loadCompleted = false;

        /// <summary>
        /// 异步加载云端FRP节点列表
        /// </summary>
        public void LoadCloudNodesAsync()
        {
            Log.Information("开始从云端刷新FRP节点列表...");

            if (_isLoading)
            {
                Log.Verbose("FRP云端节点正在加载中，跳过重复请求");
                return;
            }

            _isLoading = true;
            _loadCompleted = false;

            try
            {
                // 直接从云端加载最新数据
                LoadFromCloudAsync();
            }
            catch (Exception ex)
            {
                Log.Error($"加载FRP云端节点失败: {ex.Message}");
                _isLoading = false;
                _loadCompleted = true;
            }
        }

        /// <summary>
        /// 从云端异步加载节点列表
        /// </summary>
        private void LoadFromCloudAsync()
        {
            // 使用CloudServerConfig的URL配置
            string apiUrl = Game.CloudServerConfig.GetSelectedApiUrl();
            string frpNodesUrl = apiUrl + "/frp/nodes";

            Log.Information($"CloudServerConfig.GetSelectedApiUrl(): {apiUrl}");
            Log.Information($"从云端加载FRP节点列表: {frpNodesUrl}");

            try
            {
                WebManager.Get(frpNodesUrl, null, null, new CancellableProgress(),
                    (data) =>
                    {
                        try
                        {
                            var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
                            string jsonContent = streamReader.ReadToEnd();

                            Log.Information($"收到云端FRP节点数据: {jsonContent.Length} 字符");

                            // 解析JSON数据
                            var cloudNodes = JsonConvert.DeserializeObject<List<CloudFrpNodeInfo>>(jsonContent);

                            if (cloudNodes != null && cloudNodes.Count > 0)
                            {
                                var frpNodes = ConvertToFrpNodes(cloudNodes);

                                // 更新节点列表
                                FrpNodes.UpdateCloudNodes(frpNodes);

                                Log.Information($"成功刷新 {frpNodes.Count} 个云端FRP节点");
                            }
                            else
                            {
                                Log.Warning("云端API返回空的FRP节点列表");
                                // 即使返回空列表也要更新，这样UI可以知道加载已完成
                                FrpNodes.UpdateCloudNodes(new List<FrpNode>());
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"解析云端FRP节点数据失败: {ex.Message}");
                        }
                        finally
                        {
                            _isLoading = false;
                            _loadCompleted = true;
                        }
                    },
                    (error) =>
                    {
                        Log.Error($"获取云端FRP节点失败: {error.Message}");
                        _isLoading = false;
                        _loadCompleted = true;
                    });
            }
            catch (Exception ex)
            {
                Log.Error($"请求云端FRP节点异常: {ex.Message}");
                _isLoading = false;
                _loadCompleted = true;
            }
        }

        /// <summary>
        /// 将云端节点数据转换为FrpNode对象
        /// </summary>
        private List<FrpNode> ConvertToFrpNodes(List<CloudFrpNodeInfo> cloudNodes)
        {
            var frpNodes = new List<FrpNode>();

            foreach (var cloudNode in cloudNodes)
            {
                try
                {
                    var frpNode = new FrpNode(
                        cloudNode.Name ?? "未知节点",
                        cloudNode.ServerAddr ?? "",
                        cloudNode.ServerPort > 0 ? cloudNode.ServerPort : 7000,
                        cloudNode.Region ?? "未知地区",
                        cloudNode.Token ?? ""
                    );

                    frpNodes.Add(frpNode);
                    Log.Verbose($"转换云端FRP节点: {frpNode.Name} ({frpNode.ServerAddr}:{frpNode.ServerPort})");
                }
                catch (Exception ex)
                {
                    Log.Warning($"转换云端FRP节点失败: {cloudNode?.Name}, 错误: {ex.Message}");
                }
            }

            return frpNodes;
        }

        /// <summary>
        /// 检查是否正在加载中
        /// </summary>
        public bool IsLoading()
        {
            return _isLoading;
        }

        /// <summary>
        /// 检查是否已完成加载
        /// </summary>
        public bool IsLoadCompleted()
        {
            return _loadCompleted;
        }
    }
}
