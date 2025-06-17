using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP资源管理器 - 管理frpc.exe的获取（云端下载、嵌入资源、外部文件）
    /// </summary>
    public static class FrpResourceManager
    {
        private static string _extractedFrpcPath = null;
        private static readonly object _lockObject = new object();

        /// <summary>
        /// 获取frpc.exe的路径（优先级：缓存 → 云端下载）
        /// </summary>
        public static async Task<string> GetFrpcPathAsync()
        {
            // 1. 检查已提取的路径是否仍然有效
            if (_extractedFrpcPath != null && File.Exists(_extractedFrpcPath))
            {
                return _extractedFrpcPath;
            }

            // 2. 优先使用云端下载的缓存
            if (FrpDownloadManager.IsCacheAvailable())
            {
                _extractedFrpcPath = FrpDownloadManager.CachedFrpcPath;
                Log.Information($"使用缓存的FRPC: {_extractedFrpcPath}");
                return _extractedFrpcPath;
            }

            // 3. 最后尝试从云端下载
            Log.Information("本地未找到frpc.exe，尝试从云端下载");
            var downloadResult = await FrpDownloadManager.DownloadWithRetryAsync();
            
            if (downloadResult.IsSuccess)
            {
                _extractedFrpcPath = downloadResult.FilePath;
                Log.Information($"FRPC云端下载成功: {_extractedFrpcPath}");
                return _extractedFrpcPath;
            }
            else
            {
                throw new FileNotFoundException($"无法获取frpc.exe: {downloadResult.ErrorMessage}", downloadResult.Exception);
            }
        }

        /// <summary>
        /// 同步获取frpc.exe路径（不包含下载，用于快速检查）
        /// </summary>
        public static string GetFrpcPath()
        {
            lock (_lockObject)
            {
                // 1. 检查已提取的路径
                if (_extractedFrpcPath != null && File.Exists(_extractedFrpcPath))
                {
                    return _extractedFrpcPath;
                }

                // 2. 检查缓存
                if (FrpDownloadManager.IsCacheAvailable())
                {
                    _extractedFrpcPath = FrpDownloadManager.CachedFrpcPath;
                    Log.Information($"使用缓存的FRPC: {_extractedFrpcPath}");
                    return _extractedFrpcPath;
                }

                // 3. 都没找到，抛出异常
                throw new FileNotFoundException("无法找到frpc.exe，需要从云端下载");
            }
        }

        /// <summary>
        /// 检查是否需要下载frpc.exe
        /// </summary>
        public static bool NeedsDownload()
        {
            // 检查缓存
            if (FrpDownloadManager.IsCacheAvailable())
            {
                return false;
            }

            // 需要下载
            return true;
        }
    }
}
