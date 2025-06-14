using System;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP下载功能测试类
    /// </summary>
    public static class FrpDownloadTest
    {
        /// <summary>
        /// 测试下载功能
        /// </summary>
        public static async Task TestDownloadAsync()
        {
            try
            {
                Log.Information("=== 开始测试FRP下载功能 ===");
                
                // 1. 检查缓存状态
                Log.Information($"缓存目录: {FrpDownloadManager.CacheDirectory}");
                Log.Information($"缓存可用: {FrpDownloadManager.IsCacheAvailable()}");
                
                // 2. 检查是否需要下载
                bool needsDownload = FrpResourceManager.NeedsDownload();
                Log.Information($"需要下载: {needsDownload}");
                
                if (needsDownload)
                {
                    Log.Information("开始下载测试...");
                    
                    // 绑定事件监听
                    FrpDownloadManager.DownloadProgressChanged += OnProgressChanged;
                    FrpDownloadManager.DownloadStatusChanged += OnStatusChanged;
                    FrpDownloadManager.DownloadDetailChanged += OnDetailChanged;
                    
                    try
                    {
                        // 开始下载
                        var result = await FrpDownloadManager.DownloadWithRetryAsync();
                        
                        if (result.IsSuccess)
                        {
                            Log.Information($"下载成功! 文件路径: {result.FilePath}");
                        }
                        else
                        {
                            Log.Error($"下载失败: {result.ErrorMessage}");
                        }
                    }
                    finally
                    {
                        // 解绑事件
                        FrpDownloadManager.DownloadProgressChanged -= OnProgressChanged;
                        FrpDownloadManager.DownloadStatusChanged -= OnStatusChanged;
                        FrpDownloadManager.DownloadDetailChanged -= OnDetailChanged;
                    }
                }
                else
                {
                    Log.Information("无需下载，frpc.exe已可用");
                }
                
                // 3. 测试获取路径
                try
                {
                    string frpcPath = await FrpResourceManager.GetFrpcPathAsync();
                    Log.Information($"最终frpc.exe路径: {frpcPath}");
                    
                    if (System.IO.File.Exists(frpcPath))
                    {
                        var fileInfo = new System.IO.FileInfo(frpcPath);
                        Log.Information($"文件大小: {fileInfo.Length:N0} bytes");
                        Log.Information($"文件修改时间: {fileInfo.LastWriteTime}");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"获取frpc.exe路径失败: {ex.Message}");
                }
                
                Log.Information("=== FRP下载功能测试完成 ===");
            }
            catch (Exception ex)
            {
                Log.Error($"测试过程异常: {ex.Message}");
            }
        }
        
        private static void OnProgressChanged(int percentage)
        {
            Log.Information($"下载进度: {percentage}%");
        }
        
        private static void OnStatusChanged(string status)
        {
            Log.Information($"下载状态: {status}");
        }
        
        private static void OnDetailChanged(long bytesReceived, long totalBytes, double speed)
        {
            string speedText = speed > 0 ? $" ({FormatBytes((long)speed)}/s)" : "";
            Log.Information($"下载详情: {FormatBytes(bytesReceived)} / {FormatBytes(totalBytes)}{speedText}");
        }
        
        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024)
                return $"{bytes} B";
            else if (bytes < 1024 * 1024)
                return $"{bytes / 1024.0:F1} KB";
            else if (bytes < 1024 * 1024 * 1024)
                return $"{bytes / (1024.0 * 1024.0):F1} MB";
            else
                return $"{bytes / (1024.0 * 1024.0 * 1024.0):F1} GB";
        }
    }
}
