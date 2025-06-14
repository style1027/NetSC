using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP下载管理器 - 负责从云端下载frpc.exe
    /// </summary>
    public static class FrpDownloadManager
    {
        /// <summary>
        /// 云端frpc.exe下载地址
        /// </summary>
        public static readonly string DownloadUrl = "http://111.180.203.160:34340/frpc.exe";

        /// <summary>
        /// 本地缓存目录
        /// </summary>
        public static readonly string CacheDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Survivalcraft", "FrpCache"
        );

        /// <summary>
        /// 缓存的frpc.exe路径
        /// </summary>
        public static readonly string CachedFrpcPath = Path.Combine(CacheDirectory, "frpc.exe");

        /// <summary>
        /// 备份frpc.exe路径
        /// </summary>
        public static readonly string BackupFrpcPath = Path.Combine(CacheDirectory, "frpc_backup.exe");

        /// <summary>
        /// 版本信息文件路径
        /// </summary>
        public static readonly string VersionFilePath = Path.Combine(CacheDirectory, "version.txt");

        /// <summary>
        /// 下载进度事件
        /// </summary>
        public static event Action<int> DownloadProgressChanged;

        /// <summary>
        /// 下载状态事件
        /// </summary>
        public static event Action<string> DownloadStatusChanged;

        /// <summary>
        /// 下载详细信息事件（字节数、总大小、速度）
        /// </summary>
        public static event Action<long, long, double> DownloadDetailChanged;

        /// <summary>
        /// 检查本地缓存是否可用
        /// </summary>
        public static bool IsCacheAvailable()
        {
            try
            {
                if (!File.Exists(CachedFrpcPath))
                {
                    return false;
                }

                // 检查文件大小（frpc.exe通常大于5MB）
                FileInfo fileInfo = new FileInfo(CachedFrpcPath);
                if (fileInfo.Length < 5 * 1024 * 1024)
                {
                    Log.Warning($"缓存的frpc.exe文件过小: {fileInfo.Length} bytes");
                    return false;
                }

                Log.Information($"找到有效的frpc.exe缓存: {CachedFrpcPath}");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error($"检查frpc.exe缓存失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 从云端下载frpc.exe
        /// </summary>
        public static async Task<DownloadResult> DownloadFrpcAsync()
        {
            try
            {
                Log.Information($"开始从云端下载frpc.exe: {DownloadUrl}");
                OnDownloadStatusChanged("正在连接服务器...");
                OnDownloadProgressChanged(0);

                // 确保缓存目录存在
                if (!Directory.Exists(CacheDirectory))
                {
                    Directory.CreateDirectory(CacheDirectory);
                    Log.Information($"创建缓存目录: {CacheDirectory}");
                }

                // 备份现有文件
                if (File.Exists(CachedFrpcPath))
                {
                    try
                    {
                        File.Copy(CachedFrpcPath, BackupFrpcPath, true);
                        Log.Information("已备份现有frpc.exe");
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"备份frpc.exe失败: {ex.Message}");
                    }
                }

                // 创建WebClient进行下载
                using (var webClient = new WebClient())
                {
                    // 设置超时和用户代理
                    webClient.Headers.Add("User-Agent", "Survivalcraft-FRP-Client/1.0");
                    
                    // 下载速度计算变量
                    DateTime startTime = DateTime.Now;
                    long lastBytesReceived = 0;
                    DateTime lastUpdateTime = DateTime.Now;

                    // 绑定进度事件
                    webClient.DownloadProgressChanged += (sender, e) =>
                    {
                        try
                        {
                            DateTime currentTime = DateTime.Now;
                            double elapsedSeconds = (currentTime - lastUpdateTime).TotalSeconds;

                            // 计算下载速度（每秒更新一次）
                            double speed = 0;
                            if (elapsedSeconds >= 1.0)
                            {
                                long bytesDiff = e.BytesReceived - lastBytesReceived;
                                speed = bytesDiff / elapsedSeconds;
                                lastBytesReceived = e.BytesReceived;
                                lastUpdateTime = currentTime;
                            }

                            // 触发进度事件
                            OnDownloadProgressChanged(e.ProgressPercentage);

                            // 计算剩余时间
                            string timeInfo = "";
                            if (speed > 0 && e.TotalBytesToReceive > 0)
                            {
                                long remainingBytes = e.TotalBytesToReceive - e.BytesReceived;
                                double remainingSeconds = remainingBytes / speed;
                                if (remainingSeconds < 60)
                                    timeInfo = $" (剩余 {remainingSeconds:F0}秒)";
                                else if (remainingSeconds < 3600)
                                    timeInfo = $" (剩余 {remainingSeconds / 60:F0}分钟)";
                                else
                                    timeInfo = $" (剩余 {remainingSeconds / 3600:F1}小时)";
                            }

                            // 格式化状态信息
                            string sizeInfo = $"{FormatBytes(e.BytesReceived)} / {FormatBytes(e.TotalBytesToReceive)}";
                            string speedInfo = speed > 0 ? $" ({FormatBytes((long)speed)}/s)" : "";
                            OnDownloadStatusChanged($"{sizeInfo}{speedInfo}{timeInfo}");

                            // 触发详细信息事件
                            OnDownloadDetailChanged(e.BytesReceived, e.TotalBytesToReceive, speed);
                        }
                        catch (Exception ex)
                        {
                            Log.Warning($"更新下载进度失败: {ex.Message}");
                        }
                    };

                    // 临时下载路径
                    string tempPath = CachedFrpcPath + ".tmp";

                    try
                    {
                        // 开始异步下载
                        await webClient.DownloadFileTaskAsync(DownloadUrl, tempPath);

                        // 验证下载的文件
                        if (!File.Exists(tempPath))
                        {
                            throw new FileNotFoundException("下载的文件不存在");
                        }

                        FileInfo downloadedFile = new FileInfo(tempPath);
                        if (downloadedFile.Length < 5 * 1024 * 1024)
                        {
                            throw new InvalidDataException($"下载的文件过小: {downloadedFile.Length} bytes");
                        }

                        // 移动到最终位置
                        if (File.Exists(CachedFrpcPath))
                        {
                            File.Delete(CachedFrpcPath);
                        }
                        File.Move(tempPath, CachedFrpcPath);

                        // 保存版本信息
                        SaveVersionInfo();

                        OnDownloadStatusChanged("下载完成");
                        Log.Information($"frpc.exe下载成功: {CachedFrpcPath} ({downloadedFile.Length:N0} bytes)");

                        return DownloadResult.Success(CachedFrpcPath);
                    }
                    finally
                    {
                        // 清理临时文件
                        if (File.Exists(tempPath))
                        {
                            try
                            {
                                File.Delete(tempPath);
                            }
                            catch (Exception ex)
                            {
                                Log.Warning($"清理临时文件失败: {ex.Message}");
                            }
                        }
                    }
                }
            }
            catch (WebException ex)
            {
                string errorMsg = $"网络下载失败: {ex.Message}";
                Log.Error(errorMsg);
                OnDownloadStatusChanged("下载失败");
                return DownloadResult.Failure(errorMsg, ex);
            }
            catch (Exception ex)
            {
                string errorMsg = $"下载frpc.exe失败: {ex.Message}";
                Log.Error(errorMsg);
                OnDownloadStatusChanged("下载失败");
                return DownloadResult.Failure(errorMsg, ex);
            }
        }

        /// <summary>
        /// 带重试的下载
        /// </summary>
        public static async Task<DownloadResult> DownloadWithRetryAsync(int maxRetries = 3)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    Log.Information($"下载尝试 {attempt}/{maxRetries}");
                    OnDownloadStatusChanged($"下载尝试 {attempt}/{maxRetries}");

                    var result = await DownloadFrpcAsync();
                    if (result.IsSuccess)
                    {
                        return result;
                    }

                    if (attempt < maxRetries)
                    {
                        Log.Information($"下载失败，3秒后重试...");
                        OnDownloadStatusChanged($"下载失败，3秒后重试... (尝试 {attempt}/{maxRetries})");
                        OnDownloadProgressChanged(0);

                        // 倒计时显示
                        for (int i = 3; i > 0; i--)
                        {
                            OnDownloadStatusChanged($"下载失败，{i}秒后重试... (尝试 {attempt}/{maxRetries})");
                            await Task.Delay(1000);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"下载尝试 {attempt} 异常: {ex.Message}");
                    if (attempt == maxRetries)
                    {
                        return DownloadResult.Failure($"下载失败，已重试{maxRetries}次", ex);
                    }
                }
            }

            return DownloadResult.Failure($"下载失败，已重试{maxRetries}次");
        }

        /// <summary>
        /// 恢复备份文件
        /// </summary>
        public static bool RestoreBackup()
        {
            try
            {
                if (File.Exists(BackupFrpcPath))
                {
                    File.Copy(BackupFrpcPath, CachedFrpcPath, true);
                    Log.Information("已恢复frpc.exe备份");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Error($"恢复备份失败: {ex.Message}");
            }
            return false;
        }

        /// <summary>
        /// 清理缓存
        /// </summary>
        public static void CleanCache()
        {
            try
            {
                if (Directory.Exists(CacheDirectory))
                {
                    Directory.Delete(CacheDirectory, true);
                    Log.Information("已清理frpc.exe缓存");
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"清理缓存失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 保存版本信息
        /// </summary>
        private static void SaveVersionInfo()
        {
            try
            {
                string versionInfo = $"Downloaded: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\nSource: {DownloadUrl}";
                File.WriteAllText(VersionFilePath, versionInfo);
            }
            catch (Exception ex)
            {
                Log.Warning($"保存版本信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 触发下载进度事件
        /// </summary>
        private static void OnDownloadProgressChanged(int percentage)
        {
            DownloadProgressChanged?.Invoke(percentage);
        }

        /// <summary>
        /// 触发下载状态事件
        /// </summary>
        private static void OnDownloadStatusChanged(string status)
        {
            DownloadStatusChanged?.Invoke(status);
        }

        /// <summary>
        /// 触发下载详细信息事件
        /// </summary>
        private static void OnDownloadDetailChanged(long bytesReceived, long totalBytes, double speed)
        {
            DownloadDetailChanged?.Invoke(bytesReceived, totalBytes, speed);
        }

        /// <summary>
        /// 格式化字节数为可读格式
        /// </summary>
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

    /// <summary>
    /// 下载结果
    /// </summary>
    public class DownloadResult
    {
        public bool IsSuccess { get; private set; }
        public string FilePath { get; private set; }
        public string ErrorMessage { get; private set; }
        public Exception Exception { get; private set; }

        private DownloadResult(bool success, string filePath, string errorMessage, Exception exception)
        {
            IsSuccess = success;
            FilePath = filePath;
            ErrorMessage = errorMessage;
            Exception = exception;
        }

        public static DownloadResult Success(string filePath)
        {
            return new DownloadResult(true, filePath, null, null);
        }

        public static DownloadResult Failure(string errorMessage, Exception exception = null)
        {
            return new DownloadResult(false, null, errorMessage, exception);
        }
    }
}
