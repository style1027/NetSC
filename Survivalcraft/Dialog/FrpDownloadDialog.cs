using System;
using System.Threading.Tasks;
using Engine;
using Game.NetWork;

namespace Game
{
    /// <summary>
    /// FRP下载进度对话框 - 简化版本，使用BusyDialog
    /// </summary>
    public static class FrpDownloadDialog
    {
        private static BusyDialog m_busyDialog;
        private static TaskCompletionSource<bool> m_downloadTask;

        /// <summary>
        /// 显示下载对话框并开始下载
        /// </summary>
        public static async Task<bool> ShowAndDownloadAsync()
        {
            try
            {
                // 显示忙碌对话框
                m_busyDialog = new BusyDialog("下载FRP工具", "正在初始化下载...");
                DialogsManager.ShowDialog(null, m_busyDialog);

                // 绑定下载事件
                FrpDownloadManager.DownloadProgressChanged += OnDownloadProgressChanged;
                FrpDownloadManager.DownloadStatusChanged += OnDownloadStatusChanged;
                FrpDownloadManager.DownloadDetailChanged += OnDownloadDetailChanged;

                // 创建下载任务
                m_downloadTask = new TaskCompletionSource<bool>();

                // 开始下载
                Task.Run(async () =>
                {
                    try
                    {
                        Log.Information("开始下载frpc.exe");
                        var result = await FrpDownloadManager.DownloadWithRetryAsync();

                        if (result.IsSuccess)
                        {
                            // 下载成功，显示完成状态
                            Dispatcher.Dispatch(() =>
                            {
                                if (m_busyDialog != null)
                                {
                                    m_busyDialog.LargeMessage = "下载完成！";
                                    m_busyDialog.SmallMessage = "FRP工具已准备就绪";
                                }
                            });

                            // 显示完成状态1秒
                            await Task.Delay(1000);
                        }
                        else
                        {
                            // 下载失败
                            Dispatcher.Dispatch(() =>
                            {
                                if (m_busyDialog != null)
                                {
                                    m_busyDialog.LargeMessage = "下载失败";
                                    m_busyDialog.SmallMessage = result.ErrorMessage ?? "未知错误";
                                }
                            });

                            // 显示错误状态2秒
                            await Task.Delay(2000);
                        }

                        m_downloadTask.SetResult(result.IsSuccess);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"下载过程异常: {ex.Message}");

                        Dispatcher.Dispatch(() =>
                        {
                            if (m_busyDialog != null)
                            {
                                m_busyDialog.LargeMessage = "下载异常";
                                m_busyDialog.SmallMessage = ex.Message;
                            }
                        });

                        await Task.Delay(2000);
                        m_downloadTask.SetResult(false);
                    }
                });

                // 等待下载完成
                bool success = await m_downloadTask.Task;

                return success;
            }
            finally
            {
                // 清理
                try
                {
                    FrpDownloadManager.DownloadProgressChanged -= OnDownloadProgressChanged;
                    FrpDownloadManager.DownloadStatusChanged -= OnDownloadStatusChanged;
                    FrpDownloadManager.DownloadDetailChanged -= OnDownloadDetailChanged;

                    if (m_busyDialog != null)
                    {
                        DialogsManager.HideDialog(m_busyDialog);
                        m_busyDialog = null;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"清理下载对话框失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 下载进度变化
        /// </summary>
        private static void OnDownloadProgressChanged(int percentage)
        {
            if (m_busyDialog != null)
            {
                Dispatcher.Dispatch(() =>
                {
                    m_busyDialog.LargeMessage = $"正在下载FRP工具 {percentage}%";
                });
            }
        }

        /// <summary>
        /// 下载状态变化
        /// </summary>
        private static void OnDownloadStatusChanged(string status)
        {
            if (m_busyDialog != null)
            {
                Dispatcher.Dispatch(() =>
                {
                    m_busyDialog.SmallMessage = status;
                });
            }
        }

        /// <summary>
        /// 下载速度和详细信息变化
        /// </summary>
        private static void OnDownloadDetailChanged(long bytesReceived, long totalBytes, double speed)
        {
            if (m_busyDialog != null)
            {
                Dispatcher.Dispatch(() =>
                {
                    string sizeInfo = $"{FormatBytes(bytesReceived)} / {FormatBytes(totalBytes)}";
                    string speedInfo = speed > 0 ? $" ({FormatBytes((long)speed)}/s)" : "";
                    m_busyDialog.SmallMessage = sizeInfo + speedInfo;
                });
            }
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
}
