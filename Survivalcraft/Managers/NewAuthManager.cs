using System;
using System.IO;
using Engine;

namespace Game
{
    /// <summary>
    /// 新账号认证系统的管理器，与老系统完全分离
    /// 使用SettingsManager持久化，但使用独立的字段名
    /// </summary>
    public static class NewAuthManager
    {
        // 认证状态
        public static bool IsLoggedIn { get; private set; }
        public static string CurrentUser { get; private set; } = string.Empty;
        public static string AccessToken { get; private set; } = string.Empty;
        public static string NickName { get; private set; } = string.Empty;
        public static DateTime LoginTime { get; private set; }

        static NewAuthManager()
        {
            LoadAuthData();
        }
        
        /// <summary>
        /// 从SettingsManager加载认证数据
        /// </summary>
        private static void LoadAuthData()
        {
            try
            {
                // 从SettingsManager读取新账号系统的字段
                CurrentUser = SettingsManager.NewAuthUser ?? string.Empty;
                AccessToken = SettingsManager.NewAuthToken ?? string.Empty;
                NickName = SettingsManager.NewAuthNickName ?? string.Empty;

                // 解析登录时间
                if (!string.IsNullOrEmpty(SettingsManager.NewAuthLoginTime))
                {
                    DateTime.TryParse(SettingsManager.NewAuthLoginTime, out DateTime loginTime);
                    LoginTime = loginTime;
                }
                else
                {
                    LoginTime = DateTime.MinValue;
                }

                // 检查登录状态
                IsLoggedIn = !string.IsNullOrEmpty(CurrentUser) && !string.IsNullOrEmpty(AccessToken);

                Log.Information($"新认证系统加载完成，登录状态: {IsLoggedIn}");
            }
            catch (Exception ex)
            {
                Log.Error($"加载新认证数据失败: {ex.Message}");
                ClearAuthData();
            }
        }

        /// <summary>
        /// 清空认证数据
        /// </summary>
        private static void ClearAuthData()
        {
            CurrentUser = string.Empty;
            AccessToken = string.Empty;
            NickName = string.Empty;
            LoginTime = DateTime.MinValue;
            IsLoggedIn = false;
        }
        
        /// <summary>
        /// 保存认证数据到SettingsManager
        /// </summary>
        private static void SaveAuthData()
        {
            try
            {
                // 保存到SettingsManager的新字段
                SettingsManager.NewAuthUser = CurrentUser;
                SettingsManager.NewAuthToken = AccessToken;
                SettingsManager.NewAuthNickName = NickName;
                SettingsManager.NewAuthLoginTime = LoginTime.ToString("yyyy-MM-dd HH:mm:ss");

                // 保存设置
                SettingsManager.SaveSettings();

                Log.Information("新认证数据已保存到SettingsManager");
            }
            catch (Exception ex)
            {
                Log.Error($"保存新认证数据失败: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 设置登录信息
        /// </summary>
        public static void SetLoginInfo(string user, string token, string nickname = null)
        {
            CurrentUser = user;
            AccessToken = token;
            NickName = nickname ?? user.Split('@')[0];
            LoginTime = DateTime.Now;
            IsLoggedIn = true;

            SaveAuthData();
            Log.Information($"用户 {CurrentUser} 登录成功");
        }
        
        /// <summary>
        /// 清除登录信息
        /// </summary>
        public static void ClearLoginInfo()
        {
            ClearAuthData();
            SaveAuthData();
            Log.Information("用户已退出登录");
        }
        
        /// <summary>
        /// 获取用户信息摘要
        /// </summary>
        public static string GetUserInfoSummary()
        {
            if (!IsLoggedIn)
                return "未登录";
                
            return $"昵称：{NickName}\n账号：{CurrentUser}\n登录时间：{LoginTime:yyyy-MM-dd HH:mm:ss}";
        }
        
        /// <summary>
        /// 检查token是否有效（可以添加过期检查等逻辑）
        /// </summary>
        public static bool IsTokenValid()
        {
            if (!IsLoggedIn)
                return false;
                
            // 这里可以添加token过期检查等逻辑
            // 例如：检查登录时间是否超过一定期限
            
            return !string.IsNullOrEmpty(AccessToken);
        }
    }
}
