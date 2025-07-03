using Engine;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 云端服务器列表加载器
    /// 负责从云端 API 获取服务器列表数据
    /// </summary>
    public static class CloudServerListLoader
    {
        // 云端 API 配置通过 CloudServerConfig 管理

        /// <summary>
        /// 简化的云端服务器数据结构（只包含名称和地址）
        /// </summary>
        public class CloudServerInfo
        {
            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("address")]
            public string Address { get; set; }
        }

        /// <summary>
        /// 从云端加载服务器列表
        /// </summary>
        /// <param name="onSuccess">成功回调</param>
        /// <param name="onError">错误回调</param>
        public static void LoadCloudServerList(Action<List<SimpleServer>> onSuccess, Action<string> onError)
        {
            // 检查是否启用云端服务器
            if (!CloudServerConfig.IsCloudServerEnabled)
            {
                Log.Information("云端服务器列表已禁用");
                onSuccess?.Invoke(new List<SimpleServer>());
                return;
            }

            // 使用选中的地址
            string selectedUrl = CloudServerConfig.GetSelectedServerUrl();
            Log.Information($"从云端加载服务器列表: {selectedUrl}");
            LoadFromUrl(selectedUrl, onSuccess, onError);
        }

        /// <summary>
        /// 从 URL 加载服务器列表
        /// </summary>
        private static void LoadFromUrl(string url, Action<List<SimpleServer>> onSuccess, Action<string> onError)
        {
            Log.Information($"从云端加载服务器列表: {url}");

            try
            {
                WebManager.Get(url, null, null, new CancellableProgress(), (data) =>
                {
                    try
                    {
                        var streamReader = new StreamReader(new MemoryStream(data) { Position = 0L });
                        string jsonContent = streamReader.ReadToEnd();

                        Log.Information($"收到云端服务器数据: {jsonContent.Length} 字符");

                        // 使用 Newtonsoft.Json 解析简化的 JSON 数组格式
                        var cloudServers = JsonConvert.DeserializeObject<List<CloudServerInfo>>(jsonContent);

                        if (cloudServers != null && cloudServers.Count > 0)
                        {
                            var servers = ConvertToSimpleServers(cloudServers);
                            Log.Information($"成功解析 {servers.Count} 个云端服务器");
                            onSuccess?.Invoke(servers);
                        }
                        else
                        {
                            Log.Warning("云端 API 返回空的服务器列表");
                            onError?.Invoke("云端服务器列表为空");
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"解析云端服务器数据失败: {ex.Message}");
                        onError?.Invoke($"解析服务器数据失败: {ex.Message}");
                    }
                }, (exp) =>
                {
                    Log.Warning($"从 {url} 加载失败: {exp.Message}");
                    onError?.Invoke($"加载失败: {exp.Message}");
                });
            }
            catch (Exception ex)
            {
                Log.Error($"请求云端服务器列表失败: {ex.Message}");
                onError?.Invoke($"请求失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 将云端服务器数据转换为 SimpleServer 对象
        /// </summary>
        private static List<SimpleServer> ConvertToSimpleServers(List<CloudServerInfo> cloudServers)
        {
            var servers = new List<SimpleServer>();

            foreach (var cloudServer in cloudServers)
            {
                try
                {
                    // 创建云端服务器，标记为云端来源
                    var server = SimpleServer.Create(cloudServer.Name, cloudServer.Address, false);
                    server.IsCloudServer = true; // 标记为云端服务器

                    servers.Add(server);
                    Log.Verbose($"转换云端服务器: {server.Name} ({server.Address})");
                }
                catch (Exception ex)
                {
                    Log.Warning($"转换云端服务器失败: {cloudServer.Name}, 错误: {ex.Message}");
                }
            }

            return servers;
        }


    }
}
