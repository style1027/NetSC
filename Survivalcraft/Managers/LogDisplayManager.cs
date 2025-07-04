using System;
using System.Collections.Generic;
using System.Linq;
using Engine;
using Engine.Graphics;
using Engine.Media;

namespace Game
{
    public static class LogDisplayManager
    {
        public struct LogEntry
        {
            public string Message;
            public DateTime Timestamp;
            public LogLevel Level;
            public Color Color;
        }

        public enum LogLevel
        {
            Verbose,
            Information,
            Warning,
            Error
        }

        private static readonly Queue<LogEntry> m_logEntries = new Queue<LogEntry>();
        private static readonly object m_lockObject = new object();
        private static PrimitivesRenderer2D m_primitivesRenderer;
        private static string m_displayText = string.Empty;
        private static double m_lastUpdateTime = 0.0;

        // 配置参数
        private static readonly int MaxLogEntries = 50;
        private static readonly int MaxDisplayLines = 15;
        private static readonly float UpdateInterval = 0.1f; // 100ms更新一次显示文本
        private static readonly float LogEntryLifetime = 30.0f; // 日志条目显示30秒

        // 颜色配置
        private static readonly Dictionary<LogLevel, Color> LevelColors = new Dictionary<LogLevel, Color>
        {
            { LogLevel.Verbose, Color.Gray },
            { LogLevel.Information, Color.White },
            { LogLevel.Warning, Color.Yellow },
            { LogLevel.Error, Color.Red }
        };

        static LogDisplayManager()
        {
            m_primitivesRenderer = new PrimitivesRenderer2D();
        }

        /// <summary>
        /// 日志拦截器，实现ILogSink接口
        /// </summary>
        private class ScreenLogSink : ILogSink
        {
            public LogType MinimumLogType { get; set; } = LogType.Verbose;

            public void Log(LogType logType, string message)
            {
                if (logType >= MinimumLogType)
                {
                    LogLevel level = ConvertLogType(logType);
                    AddLogEntry(message, level);
                }
            }

            private LogLevel ConvertLogType(LogType logType)
            {
                switch (logType)
                {
                    case LogType.Debug:
                    case LogType.Verbose:
                        return LogLevel.Verbose;
                    case LogType.Information:
                        return LogLevel.Information;
                    case LogType.Warning:
                        return LogLevel.Warning;
                    case LogType.Error:
                        return LogLevel.Error;
                    default:
                        return LogLevel.Information;
                }
            }
        }

        private static ScreenLogSink m_logSink;

        /// <summary>
        /// 初始化日志拦截器
        /// </summary>
        public static void Initialize()
        {
            if (m_logSink == null)
            {
                m_logSink = new ScreenLogSink();
                Log.AddLogSink(m_logSink);

                // 添加初始化成功的日志
                AddLogEntry("日志显示系统已初始化", LogLevel.Information);
            }
        }

        /// <summary>
        /// 清理日志拦截器
        /// </summary>
        public static void Cleanup()
        {
            if (m_logSink != null)
            {
                Log.RemoveLogSink(m_logSink);
                m_logSink = null;
            }
        }

        /// <summary>
        /// 添加日志条目到显示队列
        /// </summary>
        public static void AddLogEntry(string message, LogLevel level = LogLevel.Information)
        {
            if (string.IsNullOrEmpty(message))
                return;

            var entry = new LogEntry
            {
                Message = message,
                Timestamp = DateTime.Now,
                Level = level,
                Color = LevelColors[level]
            };

            lock (m_lockObject)
            {
                m_logEntries.Enqueue(entry);

                // 限制队列大小
                while (m_logEntries.Count > MaxLogEntries)
                {
                    m_logEntries.Dequeue();
                }
            }
        }

        /// <summary>
        /// 更新显示文本（定期调用以提高性能）
        /// </summary>
        private static void UpdateDisplayText()
        {
            if (Time.RealTime - m_lastUpdateTime < UpdateInterval)
                return;

            m_lastUpdateTime = Time.RealTime;

            lock (m_lockObject)
            {
                // 清理过期的日志条目
                var currentTime = DateTime.Now;
                var tempList = new List<LogEntry>();

                foreach (var entry in m_logEntries)
                {
                    if ((currentTime - entry.Timestamp).TotalSeconds <= LogEntryLifetime)
                    {
                        tempList.Add(entry);
                    }
                }

                m_logEntries.Clear();
                foreach (var entry in tempList)
                {
                    m_logEntries.Enqueue(entry);
                }

                // 构建显示文本
                var displayEntries = m_logEntries.Skip(Math.Max(0, m_logEntries.Count - MaxDisplayLines)).ToArray();
                if (displayEntries.Length > 0)
                {
                    var lines = new List<string>();
                    foreach (var entry in displayEntries)
                    {
                        string timeStr = entry.Timestamp.ToString("HH:mm:ss");
                        string levelStr = GetLevelPrefix(entry.Level);
                        lines.Add($"[{timeStr}] {levelStr} {entry.Message}");
                    }
                    m_displayText = string.Join("\n", lines);
                }
                else
                {
                    m_displayText = string.Empty;
                }
            }
        }

        /// <summary>
        /// 获取日志级别前缀
        /// </summary>
        private static string GetLevelPrefix(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Verbose: return "[V]";
                case LogLevel.Information: return "[I]";
                case LogLevel.Warning: return "[W]";
                case LogLevel.Error: return "[E]";
                default: return "[?]";
            }
        }

        /// <summary>
        /// 绘制日志到屏幕
        /// </summary>
        public static void Draw()
        {
            if (!SettingsManager.DisplayLogOnScreen)
                return;

            UpdateDisplayText();

            if (string.IsNullOrEmpty(m_displayText))
                return;

            var scale = new Vector2(MathUtils.Round(MathUtils.Clamp(ScreensManager.RootWidget.GlobalScale, 1f, 4f)));
            Viewport viewport = Display.Viewport;

            // 计算显示位置（右上角）
            float rightMargin = 10f * scale.X;
            float topMargin = 10f * scale.Y;
            var position = new Vector2(viewport.Width - rightMargin, topMargin);

            // 创建字体批次并绘制文本
            FontBatch2D fontBatch = m_primitivesRenderer.FontBatch(
                BitmapFont.DebugFont, 
                0, 
                null, 
                null, 
                null, 
                SamplerState.PointClamp
            );

            fontBatch.QueueText(
                m_displayText,
                position,
                0f,
                Color.White * 0.9f, // 稍微透明以免过于突出
                TextAnchor.Right | TextAnchor.Top,
                scale,
                Vector2.Zero
            );

            // 刷新渲染器
            m_primitivesRenderer.Flush();
        }

        /// <summary>
        /// 清空所有日志条目
        /// </summary>
        public static void Clear()
        {
            lock (m_lockObject)
            {
                m_logEntries.Clear();
                m_displayText = string.Empty;
            }
        }

        /// <summary>
        /// 获取当前日志条目数量
        /// </summary>
        public static int GetLogCount()
        {
            lock (m_lockObject)
            {
                return m_logEntries.Count;
            }
        }

        /// <summary>
        /// 添加测试日志（用于调试）
        /// </summary>
        public static void AddTestLogs()
        {
            AddLogEntry("这是一条测试信息日志", LogLevel.Information);
            AddLogEntry("这是一条测试警告日志", LogLevel.Warning);
            AddLogEntry("这是一条测试错误日志", LogLevel.Error);
            AddLogEntry("这是一条测试详细日志", LogLevel.Verbose);
        }
    }
}
