using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 云端服务器管理器
    /// 统一管理云端服务器的加载、缓存和与主服务器列表的集成
    /// </summary>
    public class CloudServerManager
    {
        // 云端服务器缓存管理器
        private CloudServerCacheManager m_cacheManager;

        // 是否已初始化
        private bool m_isInitialized = false;

        public CloudServerManager()
        {
            m_cacheManager = new CloudServerCacheManager();
            m_isInitialized = true;
            Log.Information("云端服务器管理器已初始化");
        }

        /// <summary>
        /// 是否已加载云端服务器
        /// </summary>
        public bool IsCloudServersLoaded => m_cacheManager.IsCloudServersLoaded;

        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public string GetCacheStats() => m_cacheManager.GetCacheStats();

        /// <summary>
        /// 初始化云端服务器到主服务器列表
        /// </summary>
        /// <param name="mainServerList">主服务器列表</param>
        /// <param name="onSuccess">成功回调</param>
        /// <param name="onError">错误回调</param>
        public void InitializeCloudServers(List<SimpleServer> mainServerList, Action onSuccess, Action<string> onError)
        {
            if (!m_isInitialized)
            {
                onError?.Invoke("云端服务器管理器未初始化");
                return;
            }

            Log.Information("开始初始化云端服务器...");

            m_cacheManager.LoadCloudServersToCache(
                onSuccess: (cloudServers) =>
                {
                    try
                    {
                        // 合并云端服务器到主列表
                        m_cacheManager.MergeCloudServersToMainList(mainServerList);

                        Log.Information($"云端服务器初始化完成，主列表现有 {mainServerList.Count} 个服务器");
                        Log.Information(GetCacheStats());

                        onSuccess?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"合并云端服务器失败: {ex.Message}");
                        onError?.Invoke($"合并失败: {ex.Message}");
                    }
                },
                onError: onError
            );
        }

        /// <summary>
        /// 刷新云端服务器缓存
        /// </summary>
        /// <param name="mainServerList">主服务器列表</param>
        /// <param name="onSuccess">成功回调</param>
        /// <param name="onError">错误回调</param>
        public void RefreshCloudServers(List<SimpleServer> mainServerList, Action onSuccess, Action<string> onError)
        {
            if (!m_isInitialized)
            {
                onError?.Invoke("云端服务器管理器未初始化");
                return;
            }

            Log.Information("开始刷新云端服务器缓存...");

            m_cacheManager.RefreshCloudServerCache(
                onSuccess: (cloudServers) =>
                {
                    try
                    {
                        // 重新合并云端服务器到主列表
                        m_cacheManager.MergeCloudServersToMainList(mainServerList);

                        Log.Information($"云端服务器刷新完成，主列表现有 {mainServerList.Count} 个服务器");
                        Log.Information(GetCacheStats());

                        onSuccess?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"刷新云端服务器失败: {ex.Message}");
                        onError?.Invoke($"刷新失败: {ex.Message}");
                    }
                },
                onError: onError
            );
        }

        /// <summary>
        /// 检查指定地址是否为云端服务器
        /// </summary>
        public bool IsCloudServer(string address)
        {
            return m_cacheManager.IsCloudServer(address);
        }

        /// <summary>
        /// 获取云端服务器信息
        /// </summary>
        public SimpleServer GetCloudServerInfo(string address)
        {
            return m_cacheManager.GetCloudServerInfo(address);
        }

        /// <summary>
        /// 确保云端服务器在主列表中存在
        /// 用于处理取消收藏后重新添加云端服务器的情况
        /// </summary>
        /// <param name="mainServerList">主服务器列表</param>
        /// <param name="address">服务器地址</param>
        /// <returns>是否成功添加或已存在</returns>
        public bool EnsureCloudServerInMainList(List<SimpleServer> mainServerList, string address)
        {
            if (!m_isInitialized || !IsCloudServer(address))
            {
                return false;
            }

            // 检查主列表中是否已存在
            var existingServer = mainServerList.FirstOrDefault(s => s.HasSameAddress(address));
            if (existingServer != null)
            {
                // 确保标记为云端服务器
                existingServer.IsCloudServer = true;
                return true;
            }

            // 从缓存获取云端服务器信息并添加到主列表
            var cloudServerInfo = GetCloudServerInfo(address);
            if (cloudServerInfo != null)
            {
                var newCloudServer = SimpleServer.Create(cloudServerInfo.Name, cloudServerInfo.Address, false);
                newCloudServer.IsCloudServer = true;
                mainServerList.Add(newCloudServer);

                Log.Information($"重新添加云端服务器到主列表: {newCloudServer.Name} ({newCloudServer.Address})");
                return true;
            }

            return false;
        }

        /// <summary>
        /// 清理资源
        /// </summary>
        public void Dispose()
        {
            if (m_isInitialized)
            {
                m_cacheManager?.ClearCache();
                Log.Information("云端服务器管理器已清理");
            }
        }

        /// <summary>
        /// 获取云端服务器统计信息
        /// </summary>
        public CloudServerStats GetStats()
        {
            return new CloudServerStats
            {
                CachedServerCount = m_cacheManager.CloudServerCache.Count,
                IsLoaded = IsCloudServersLoaded,
                IsInitialized = m_isInitialized
            };
        }
    }

    /// <summary>
    /// 云端服务器统计信息
    /// </summary>
    public class CloudServerStats
    {
        public int CachedServerCount { get; set; }
        public bool IsLoaded { get; set; }
        public bool IsInitialized { get; set; }

        public override string ToString()
        {
            return $"云端服务器统计: 缓存 {CachedServerCount} 个, 已加载: {IsLoaded}, 已初始化: {IsInitialized}";
        }
    }
}
