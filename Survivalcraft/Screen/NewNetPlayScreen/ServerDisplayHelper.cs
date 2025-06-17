using Engine;
using System;

namespace Game
{
    /// <summary>
    /// 服务器显示辅助工具 - 负责服务器信息的格式化和显示
    /// </summary>
    public static class ServerDisplayHelper
    {
        /// <summary>
        /// 智能截断服务器名称（考虑全角/半角字符）
        /// </summary>
        public static string TruncateServerName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "";

            int maxLength = 16; // 英文字符最大长度
            int currentLength = 0;
            string result = "";

            foreach (char c in name)
            {
                // 判断是否为全角字符（中文等）
                bool isFullWidth = c > 127;
                int charLength = isFullWidth ? 2 : 1; // 全角字符占2个长度，半角字符占1个长度

                if (currentLength + charLength > maxLength)
                {
                    result += "...";
                    break;
                }

                result += c;
                currentLength += charLength;
            }

            return result;
        }

        /// <summary>
        /// 获取季节文本（与NetPlayScreen保持一致）
        /// </summary>
        public static string GetSeasonText(Season season, float timeOfSeason)
        {
            string seasonName;
            switch (season)
            {
                case Season.Summer:
                    seasonName = timeOfSeason < 0.33f ? "立夏" : (timeOfSeason < 0.67f ? "盛夏" : "末夏");
                    break;
                case Season.Autumn:
                    seasonName = timeOfSeason < 0.33f ? "初秋" : (timeOfSeason < 0.67f ? "桂秋" : "深秋");
                    break;
                case Season.Winter:
                    seasonName = timeOfSeason < 0.33f ? "开冬" : (timeOfSeason < 0.67f ? "仲冬" : "腊冬");
                    break;
                case Season.Spring:
                    seasonName = timeOfSeason < 0.33f ? "新春" : (timeOfSeason < 0.67f ? "春半" : "暮春");
                    break;
                default:
                    seasonName = "未知";
                    break;
            }

            return LanguageControl.Get("SubsystemSeasons", seasonName);
        }

        /// <summary>
        /// 格式化服务器信息字符串
        /// </summary>
        public static string FormatServerInfo(SimpleServer server, bool isNarrowScreen)
        {
            if (server.State == ServerState.Online)
            {
                // 格式化玩家数量，不足10人前面补0 (例如: "03/20", "12/30")
                string playerInfo = $"{server.PlayerCount:D2}/{server.MaxPlayerCount:D2}";
                string gameModeText = LanguageControl.Get("GameMode", server.GameMode.ToString());

                if (isNarrowScreen)
                {
                    // 窄屏模式：不显示时间和季节
                    return $"玩家 {playerInfo} | 模式: {gameModeText} | 延迟: {server.Ping}ms";
                }
                else
                {
                    // 宽屏模式：显示完整信息
                    string timeOfDay = SubsystemTimeOfDay.GetTimeOfDayText(server.TimeOfDay);
                    string seasonText = GetSeasonText(server.Season, server.TimeOfSeason);
                    return $"玩家 {playerInfo} | 模式: {gameModeText} | {timeOfDay} | 季节: {seasonText} | 延迟: {server.Ping}ms";
                }
            }
            else if (server.State == ServerState.Checking)
            {
                return "检查连接中...";
            }
            else if (server.State == ServerState.Offline)
            {
                return "连接失败";
            }
            else
            {
                return "等待检查";
            }
        }

        /// <summary>
        /// 获取服务器状态文本
        /// </summary>
        public static string GetStatusText(SimpleServer server, bool isNarrowScreen)
        {
            // 根据收藏状态和服务器状态显示不同的文本
            if (server.IsFavorite)
            {
                switch (server.State)
                {
                    case ServerState.Online:
                        return "在线";
                    case ServerState.Checking:
                        return "检查中";
                    case ServerState.Offline:
                        return "离线";
                    default:
                        return "收藏";
                }
            }
            else
            {
                switch (server.State)
                {
                    case ServerState.Online:
                        return "在线";
                    case ServerState.Checking:
                        return "检查中";
                    case ServerState.Offline:
                        return "离线";
                    default:
                        return "未知";
                }
            }
        }

        /// <summary>
        /// 获取服务器状态颜色
        /// </summary>
        public static Color GetStatusColor(SimpleServer server)
        {
            if (server.IsFavorite)
            {
                return new Color(255, 215, 0); // 金色
            }
            else if (server.IsLocalDiscovered)
            {
                return new Color(0, 215, 255); // 青蓝色 - 本地发现的服务器
            }
            else
            {
                // 普通服务器
                switch (server.State)
                {
                    case ServerState.Online:
                        return Color.Green;
                    case ServerState.Checking:
                        return Color.Yellow;
                    case ServerState.Offline:
                        return Color.Red;
                    default:
                        return Color.Gray;
                }
            }
        }

        /// <summary>
        /// 格式化玩家数量显示
        /// </summary>
        public static string FormatPlayerCount(ushort playerCount, ushort maxPlayerCount)
        {
            return $"{playerCount:D2}/{maxPlayerCount:D2}";
        }

        /// <summary>
        /// 检查是否为窄屏模式
        /// </summary>
        public static bool IsNarrowScreen(float screenWidth)
        {
            // 可以根据实际需要调整这个阈值
            return screenWidth < 800;
        }

        /// <summary>
        /// 获取游戏模式显示文本
        /// </summary>
        public static string GetGameModeText(GameMode gameMode)
        {
            return LanguageControl.Get("GameMode", gameMode.ToString());
        }

        /// <summary>
        /// 获取时间显示文本
        /// </summary>
        public static string GetTimeOfDayText(float timeOfDay)
        {
            return SubsystemTimeOfDay.GetTimeOfDayText(timeOfDay);
        }
    }
}
