using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 云端服务器缓存管理器
    /// 负责管理云端服务器的缓存，确保云端服务器在取消收藏时不会消失
    /// </summary>
    public class CloudServerCacheManager
    {
        // 云端服务器缓存列表（独立于主服务器列表）
        private List<SimpleServer> m_cloudServerCache = new List<SimpleServer>();

        // 是否已加载云端服务器
        private bool m_isCloudServersLoaded = false;

        /// <summary>
        /// 获取云端服务器缓存
        /// </summary>
        public List<SimpleServer> CloudServerCache => m_cloudServerCache;

        /// <summary>
        /// 是否已加载云端服务器
        /// </summary>
        public bool IsCloudServersLoaded => m_isCloudServersLoaded;

        /// <summary>
        /// 加载云端服务器到缓存
        /// </summary>
        /// <param name="onSuccess">成功回调</param>
        /// <param name="onError">错误回调</param>
        public void LoadCloudServersToCache(Action<List<SimpleServer>> onSuccess, Action<string> onError)
        {
            // 如果已经加载过，直接返回缓存
            if (m_isCloudServersLoaded)
            {
                Log.Information("云端服务器缓存已存在，直接返回缓存数据");
                onSuccess?.Invoke(GetCloudServersFromCache());
                return;
            }

            Log.Information("开始加载云端服务器到缓存...");

            CloudServerListLoader.LoadCloudServerList(
                onSuccess: (cloudServers) =>
                {
                    try
                    {
                        // 清空旧缓存
                        m_cloudServerCache.Clear();

                        // 添加到缓存
                        m_cloudServerCache.AddRange(cloudServers);
                        m_isCloudServersLoaded = true;

                        Log.Information($"云端服务器缓存加载完成，缓存 {m_cloudServerCache.Count} 个服务器");

                        // 返回缓存副本
                        onSuccess?.Invoke(GetCloudServersFromCache());
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"处理云端服务器缓存失败: {ex.Message}");
                        onError?.Invoke($"处理缓存失败: {ex.Message}");
                    }
                },
                onError: (errorMessage) =>
                {
                    Log.Warning($"加载云端服务器到缓存失败: {errorMessage}");
                    onError?.Invoke(errorMessage);
                }
            );
        }

        /// <summary>
        /// 从缓存获取云端服务器列表（返回副本）
        /// </summary>
        public List<SimpleServer> GetCloudServersFromCache()
        {
            var cloudServers = new List<SimpleServer>();

            foreach (var cachedServer in m_cloudServerCache)
            {
                // 创建服务器副本，保持云端服务器标识
                var serverCopy = SimpleServer.Create(cachedServer.Name, cachedServer.Address, false);
                serverCopy.IsCloudServer = true;
                cloudServers.Add(serverCopy);
            }

            Log.Verbose($"从缓存返回 {cloudServers.Count} 个云端服务器");
            return cloudServers;
        }

        /// <summary>
        /// 检查指定地址是否为云端服务器
        /// </summary>
        public bool IsCloudServer(string address)
        {
            return m_cloudServerCache.Any(s => s.HasSameAddress(address));
        }

        /// <summary>
        /// 获取云端服务器信息（如果存在）
        /// </summary>
        public SimpleServer GetCloudServerInfo(string address)
        {
            return m_cloudServerCache.FirstOrDefault(s => s.HasSameAddress(address));
        }

        /// <summary>
        /// 重新加载云端服务器缓存
        /// </summary>
        public void RefreshCloudServerCache(Action<List<SimpleServer>> onSuccess, Action<string> onError)
        {
            Log.Information("重新加载云端服务器缓存...");
            m_isCloudServersLoaded = false;
            LoadCloudServersToCache(onSuccess, onError);
        }

        /// <summary>
        /// 清空云端服务器缓存
        /// </summary>
        public void ClearCache()
        {
            m_cloudServerCache.Clear();
            m_isCloudServersLoaded = false;
            Log.Information("云端服务器缓存已清空");
        }

        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public string GetCacheStats()
        {
            return $"云端服务器缓存: {m_cloudServerCache.Count} 个服务器, 已加载: {m_isCloudServersLoaded}";
        }

        /// <summary>
        /// 合并云端服务器到主服务器列表
        /// 避免重复，优先保持收藏状态
        /// </summary>
        public void MergeCloudServersToMainList(List<SimpleServer> mainServerList)
        {
            if (!m_isCloudServersLoaded)
            {
                Log.Warning("云端服务器缓存未加载，无法合并");
                return;
            }

            int addedCount = 0;
            int updatedCount = 0;

            foreach (var cloudServer in m_cloudServerCache)
            {
                // 检查主列表中是否已存在相同地址的服务器
                var existingServer = mainServerList.FirstOrDefault(s => s.HasSameAddress(cloudServer.Address));

                if (existingServer != null)
                {
                    // 服务器已存在，更新名称但保持收藏和本地发现状态
                    existingServer.Name = cloudServer.Name;
                    existingServer.IsCloudServer = true; // 确保标记为云端服务器
                    updatedCount++;
                }
                else
                {
                    // 服务器不存在，添加新的云端服务器
                    var newCloudServer = SimpleServer.Create(cloudServer.Name, cloudServer.Address, false);
                    newCloudServer.IsCloudServer = true;
                    mainServerList.Add(newCloudServer);
                    addedCount++;
                }
            }

            Log.Information($"云端服务器合并完成: 新增 {addedCount} 个，更新 {updatedCount} 个");
        }
    }
}
