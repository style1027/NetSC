using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 云端服务器配置
    /// 管理云端 API 的地址和设置
    /// </summary>
    public static class CloudServerConfig
    {
        /// <summary>
        /// 是否启用云端服务器列表
        /// </summary>
        public static bool IsCloudServerEnabled { get; set; } = true;

        /// <summary>
        /// 云端 API 基础地址
        /// </summary>
        public static string CloudApiBaseUrl = "http://sch.trk34.top:65173/api/v1";

        /// <summary>
        /// 备用 API 地址列表
        /// </summary>
        public static string CloudApiBackupUrls = "http://backup1.survivalcraft.com/api/v1";

        /// <summary>
        /// 当前选中的可用 API 地址（在启动时选择）
        /// </summary>
        private static string _selectedApiUrl = null;

        /// <summary>
        /// 选择状态：0=未开始，1=正在选择，2=已完成
        /// </summary>
        private static int _selectionState = 0;

        /// <summary>
        /// 云端请求超时时间（毫秒）
        /// </summary>
        public static int RequestTimeoutMs { get; set; } = 10000;

        /// <summary>
        /// 快速测试超时时间（毫秒）- 用于启动时选择可用链接
        /// </summary>
        public static int QuickTestTimeoutMs { get; set; } = 3000;

        /// <summary>
        /// 是否在云端加载失败时显示错误消息
        /// </summary>
        public static bool ShowCloudErrorMessages { get; set; } = false;

        /// <summary>
        /// 获取所有可用的 API 地址（主地址 + 备用地址）
        /// </summary>
        public static string[] GetAllApiUrls()
        {
            return new string[] { CloudApiBaseUrl, CloudApiBackupUrls };
        }

        /// <summary>
        /// 获取当前选中的可用 API 地址
        /// 如果还未选择，返回主地址作为默认值
        /// </summary>
        public static string GetSelectedApiUrl()
        {
            return _selectedApiUrl ?? CloudApiBaseUrl;
        }

        /// <summary>
        /// 获取当前选中的服务器列表地址
        /// </summary>
        public static string GetSelectedServerUrl()
        {
            return GetSelectedApiUrl() + "/servers";
        }

        /// <summary>
        /// 获取所有可用的服务器列表地址（主地址 + 备用地址）
        /// </summary>
        public static string[] GetAllServerUrls()
        {
            return Array.ConvertAll(GetAllApiUrls(), apiUrl => apiUrl + "/servers");
        }

        /// <summary>
        /// 在游戏启动时选择可用的 API 地址
        /// 这是一个异步操作，会在后台进行
        /// </summary>
        public static void SelectAvailableApiUrl()
        {
            // 如果已经在选择中或已完成，直接返回
            if (_selectionState != 0) return;

            _selectionState = 1; // 标记为正在选择
            Log.Information("开始并行选择可用的云端 API 地址...");

            var apiUrls = GetAllApiUrls();
            TestApiUrlsParallel(apiUrls);
        }

        /// <summary>
        /// 并行测试所有 API 地址的可用性
        /// </summary>
        private static void TestApiUrlsParallel(string[] urls)
        {
            if (urls.Length == 0)
            {
                _selectedApiUrl = CloudApiBaseUrl;
                _selectionState = 2;
                Log.Warning("没有配置的 API 地址，使用默认地址: " + _selectedApiUrl);
                return;
            }

            int completedCount = 0;
            bool hasSelected = false;

            foreach (string url in urls)
            {
                // 直接测试服务器列表端点
                string testUrl = url;
                Log.Verbose($"并行测试 API 地址: {testUrl}");

                try
                {
                    WebManager.Get(testUrl, null, null, new CancellableProgress(),
                        (data) =>
                        {
                            // 成功响应，如果还没有选择过，就选择这个地址
                            lock (urls) // 简单的线程同步
                            {
                                if (!hasSelected)
                                {
                                    hasSelected = true;
                                    _selectedApiUrl = url;
                                    _selectionState = 2;
                                    Log.Information($"选择可用的云端 API 地址: {_selectedApiUrl}");
                                }
                            }
                        },
                        (error) =>
                        {
                            // 失败，记录并检查是否所有请求都完成了
                            Log.Verbose($"API 地址测试失败: {url}, 错误: {error.Message}");

                            lock (urls)
                            {
                                completedCount++;
                                if (completedCount >= urls.Length && !hasSelected)
                                {
                                    // 所有地址都测试失败，使用默认地址
                                    _selectedApiUrl = CloudApiBaseUrl;
                                    _selectionState = 2;
                                    Log.Warning("所有云端 API 地址测试失败，使用默认地址: " + _selectedApiUrl);
                                }
                            }
                        });
                }
                catch (Exception ex)
                {
                    Log.Verbose($"API 地址测试异常: {url}, 错误: {ex.Message}");

                    lock (urls)
                    {
                        completedCount++;
                        if (completedCount >= urls.Length && !hasSelected)
                        {
                            // 所有地址都测试失败，使用默认地址
                            _selectedApiUrl = CloudApiBaseUrl;
                            _selectionState = 2;
                            Log.Warning("所有云端 API 地址测试失败，使用默认地址: " + _selectedApiUrl);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 检查是否已完成 API 地址选择
        /// </summary>
        public static bool IsApiSelectionComplete()
        {
            return _selectionState == 2;
        }

        /// <summary>
        /// 重置选择状态（用于重新选择）
        /// </summary>
        public static void ResetSelection()
        {
            _selectedApiUrl = null;
            _selectionState = 0;
        }
    }
}
