using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 收藏服务器管理器 - 负责收藏服务器的持久化和管理
    /// </summary>
    public class FavoriteServerManager
    {
        // 收藏服务器持久化键名
        private const string FAVORITE_SERVERS_CONFIG_KEY = "NewNetPlayScreen_FavoriteServers";

        /// <summary>
        /// 保存收藏服务器到持久化存储
        /// </summary>
        public static void SaveFavoriteServers(List<SimpleServer> servers)
        {
            try
            {
                var favoriteServers = servers.Where(s => s.IsFavorite).ToList();
                var favoriteData = new List<string>();

                foreach (var server in favoriteServers)
                {
                    // 使用JSON格式存储收藏服务器信息
                    var serverJson = $"{{\"name\":\"{server.Name.Replace("\"", "\\\"")}\",\"address\":\"{server.Address}\"}}";
                    favoriteData.Add(serverJson);
                }

                // 将收藏服务器列表序列化为字符串
                var favoriteServersJson = "[" + string.Join(",", favoriteData) + "]";

                // 使用ModsManager的配置系统保存
                ModsManager.SetConfig(FAVORITE_SERVERS_CONFIG_KEY, favoriteServersJson);

                Log.Information($"已保存 {favoriteServers.Count} 个收藏服务器");
            }
            catch (Exception ex)
            {
                Log.Error($"保存收藏服务器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从持久化存储加载收藏服务器
        /// </summary>
        public static List<SimpleServer> LoadFavoriteServers()
        {
            var favoriteServers = new List<SimpleServer>();

            try
            {
                // 从ModsManager的配置系统读取
                if (ModsManager.Configs.TryGetValue(FAVORITE_SERVERS_CONFIG_KEY, out string favoriteServersJson) &&
                    !string.IsNullOrEmpty(favoriteServersJson))
                {
                    // 简单的JSON数组解析
                    var favoriteConfigs = ServerConfigParser.ParseFavoriteServersJson(favoriteServersJson);

                    foreach (var config in favoriteConfigs)
                    {
                        if (config != null)
                        {
                            var server = SimpleServer.Create(config.Item1, config.Item2, true);
                            favoriteServers.Add(server);
                            Log.Information($"加载收藏服务器: {server.Name} ({server.Address})");
                        }
                    }

                    Log.Information($"已加载 {favoriteConfigs.Count} 个收藏服务器");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"加载收藏服务器失败: {ex.Message}");
            }

            return favoriteServers;
        }

        /// <summary>
        /// 添加服务器到收藏
        /// </summary>
        public static bool AddToFavorites(List<SimpleServer> servers, string name, string address)
        {
            try
            {
                Log.Information($"添加收藏服务器: {name} ({address})");

                // 检查是否已存在相同地址的服务器
                var existingServer = servers.FirstOrDefault(s => s.HasSameAddress(address));
                if (existingServer != null)
                {
                    // 如果服务器已存在，将其标记为收藏
                    if (!existingServer.IsFavorite)
                    {
                        existingServer.IsFavorite = true;
                        existingServer.Name = name; // 更新名称
                        SaveFavoriteServers(servers);
                        Log.Information($"服务器 {address} 已添加到收藏");
                        return true;
                    }
                    else
                    {
                        Log.Warning($"服务器地址 {address} 已在收藏列表中");
                        return false;
                    }
                }

                // 创建新的收藏服务器
                var newServer = SimpleServer.Create(name, address, true);

                // 添加到服务器列表的最前面
                servers.Insert(0, newServer);

                // 保存收藏服务器到持久化存储
                SaveFavoriteServers(servers);

                Log.Information($"成功添加收藏服务器: {name}");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"添加收藏服务器失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 从收藏中移除服务器
        /// </summary>
        public static bool RemoveFromFavorites(List<SimpleServer> servers, SimpleServer server)
        {
            try
            {
                Log.Information($"移除收藏服务器: {server.Name} ({server.Address})");

                // 将服务器标记为非收藏
                server.IsFavorite = false;

                // 检查服务器类型来决定是否完全移除
                bool shouldRemoveCompletely = false;

                if (server.IsCloudServer)
                {
                    // 云端服务器：只取消收藏，不删除（保留在列表中）
                    Log.Information($"云端服务器取消收藏，保留在列表中: {server.Name}");
                    shouldRemoveCompletely = false;
                }
                else if (server.IsLocalDiscovered)
                {
                    // 本地发现的服务器：只取消收藏，不删除
                    Log.Information($"本地发现服务器取消收藏，保留在列表中: {server.Name}");
                    shouldRemoveCompletely = false;
                }
                else
                {
                    // 用户手动添加的服务器：完全移除
                    Log.Information($"用户添加的服务器取消收藏，完全移除: {server.Name}");
                    shouldRemoveCompletely = true;
                }

                if (shouldRemoveCompletely)
                {
                    servers.Remove(server);
                }

                // 保存更新后的收藏列表
                SaveFavoriteServers(servers);

                Log.Information($"已移除收藏服务器: {server.Name}");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"移除收藏服务器失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取收藏服务器数量
        /// </summary>
        public static int GetFavoriteCount(List<SimpleServer> servers)
        {
            return servers.Count(s => s.IsFavorite);
        }

        /// <summary>
        /// 获取所有收藏服务器
        /// </summary>
        public static List<SimpleServer> GetFavoriteServers(List<SimpleServer> servers)
        {
            return servers.Where(s => s.IsFavorite).ToList();
        }

        /// <summary>
        /// 检查服务器是否为收藏
        /// </summary>
        public static bool IsFavorite(List<SimpleServer> servers, string address)
        {
            return servers.Any(s => s.HasSameAddress(address) && s.IsFavorite);
        }

        /// <summary>
        /// 清除所有收藏
        /// </summary>
        public static void ClearAllFavorites(List<SimpleServer> servers)
        {
            try
            {
                var favoriteServers = servers.Where(s => s.IsFavorite).ToList();
                var serversToRemove = new List<SimpleServer>();

                foreach (var server in favoriteServers)
                {
                    server.IsFavorite = false;

                    // 根据服务器类型决定是否完全移除
                    if (!server.IsCloudServer && !server.IsLocalDiscovered)
                    {
                        // 只有用户手动添加的服务器才完全移除
                        serversToRemove.Add(server);
                    }
                }

                // 移除用户添加的服务器
                foreach (var server in serversToRemove)
                {
                    servers.Remove(server);
                }

                SaveFavoriteServers(servers);
                Log.Information($"已清除所有收藏服务器，移除 {serversToRemove.Count} 个用户添加的服务器");
            }
            catch (Exception ex)
            {
                Log.Error($"清除收藏服务器失败: {ex.Message}");
            }
        }
    }
}
