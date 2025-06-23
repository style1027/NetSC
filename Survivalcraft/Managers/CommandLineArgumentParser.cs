using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 命令行参数解析器
    /// </summary>
    public class CommandLineArgumentParser
    {
        #region 私有字段

        /// <summary>
        /// 解析后的参数字典
        /// </summary>
        private readonly Dictionary<string, string> _arguments = new Dictionary<string, string>();

        /// <summary>
        /// 布尔标志参数集合
        /// </summary>
        private readonly HashSet<string> _flags = new HashSet<string>();

        #endregion

        #region 构造函数

        /// <summary>
        /// 初始化命令行参数解析器
        /// </summary>
        /// <param name="args">命令行参数数组</param>
        public CommandLineArgumentParser(string[] args)
        {
            ParseArguments(args);
        }

        #endregion

        #region 公共属性

        /// <summary>
        /// 是否为IPC客户端模式
        /// </summary>
        public bool IsIPClient => HasFlag("IPCLIENT");

        /// <summary>
        /// 是否为无GUI模式
        /// </summary>
        public bool IsNoGUI => HasFlag("NOGUI");

        /// <summary>
        /// 维度索引（兼容新旧参数名）
        /// </summary>
        public int DimensionIndex => GetIntValue("DIMENSION") >= 0 ? GetIntValue("DIMENSION") : GetIntValue("WORLD", 0);

        /// <summary>
        /// 端口号
        /// </summary>
        public int Port => GetIntValue("PORT", 0);

        /// <summary>
        /// 进程ID
        /// </summary>
        public string ProcessId => GetStringValue("PROCESSID", string.Empty);

        /// <summary>
        /// 管道名称
        /// </summary>
        public string PipeName => GetStringValue("PIPENAME", string.Empty);

        /// <summary>
        /// 是否为调试模式
        /// </summary>
        public bool IsDebugMode => HasFlag("DEBUG");

        /// <summary>
        /// 日志级别
        /// </summary>
        public string LogLevel => GetStringValue("LOGLEVEL", "INFO");

        /// <summary>
        /// 是否启用多维度模式
        /// </summary>
        public bool IsMultiDimensionMode => HasFlag("MULTIDIMENSION") || HasFlag("MULTIWORLD");

        /// <summary>
        /// 要启动的维度数量
        /// </summary>
        public int DimensionCount => GetIntValue("DIMENSIONCOUNT") > 0 ? GetIntValue("DIMENSIONCOUNT") : GetIntValue("WORLDCOUNT", 1);

        /// <summary>
        /// 起始维度索引
        /// </summary>
        public int StartDimensionIndex => GetIntValue("STARTDIMENSION") >= 0 ? GetIntValue("STARTDIMENSION") : GetIntValue("STARTWORLD", 0);

        /// <summary>
        /// 起始端口号
        /// </summary>
        public int StartPort => GetIntValue("STARTPORT", 25000);

        /// <summary>
        /// 最大并发启动数
        /// </summary>
        public int MaxConcurrency => GetIntValue("CONCURRENT", 3);

        /// <summary>
        /// 维度路径（子进程使用）
        /// </summary>
        public string DimensionPath => GetStringValue("DIMENSIONPATH", "");

        /// <summary>
        /// 世界索引（兼容旧参数名）
        /// </summary>
        public int WorldIndex => GetIntValue("WORLD", -1);

        #endregion

        #region 私有方法

        /// <summary>
        /// 解析命令行参数
        /// </summary>
        /// <param name="args">命令行参数数组</param>
        private void ParseArguments(string[] args)
        {
            if (args == null || args.Length == 0)
                return;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                
                if (string.IsNullOrWhiteSpace(arg))
                    continue;

                // 处理以 -- 开头的参数
                if (arg.StartsWith("--"))
                {
                    string paramName = arg.Substring(2).ToUpperInvariant();
                    
                    // 检查是否包含等号（键值对形式）
                    if (paramName.Contains("="))
                    {
                        var parts = paramName.Split(new char[] { '=' }, 2);
                        if (parts.Length == 2)
                        {
                            _arguments[parts[0]] = parts[1];
                        }
                    }
                    else
                    {
                        // 检查下一个参数是否为值
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                        {
                            _arguments[paramName] = args[i + 1];
                            i++; // 跳过下一个参数
                        }
                        else
                        {
                            // 作为布尔标志处理
                            _flags.Add(paramName);
                        }
                    }
                }
                // 处理以 - 开头的参数（单字符标志）
                else if (arg.StartsWith("-") && arg.Length > 1)
                {
                    string paramName = arg.Substring(1).ToUpperInvariant();
                    _flags.Add(paramName);
                }
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 检查是否存在指定标志
        /// </summary>
        /// <param name="flagName">标志名称</param>
        /// <returns>是否存在</returns>
        public bool HasFlag(string flagName)
        {
            return _flags.Contains(flagName.ToUpperInvariant());
        }

        /// <summary>
        /// 获取字符串值
        /// </summary>
        /// <param name="paramName">参数名称</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>参数值</returns>
        public string GetStringValue(string paramName, string defaultValue = "")
        {
            return _arguments.TryGetValue(paramName.ToUpperInvariant(), out string value) ? value : defaultValue;
        }

        /// <summary>
        /// 获取整数值
        /// </summary>
        /// <param name="paramName">参数名称</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>参数值</returns>
        public int GetIntValue(string paramName, int defaultValue = 0)
        {
            string value = GetStringValue(paramName);
            return int.TryParse(value, out int result) ? result : defaultValue;
        }

        /// <summary>
        /// 获取浮点数值
        /// </summary>
        /// <param name="paramName">参数名称</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>参数值</returns>
        public double GetDoubleValue(string paramName, double defaultValue = 0.0)
        {
            string value = GetStringValue(paramName);
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) ? result : defaultValue;
        }

        /// <summary>
        /// 获取布尔值
        /// </summary>
        /// <param name="paramName">参数名称</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>参数值</returns>
        public bool GetBoolValue(string paramName, bool defaultValue = false)
        {
            if (HasFlag(paramName))
                return true;

            string value = GetStringValue(paramName);
            if (string.IsNullOrEmpty(value))
                return defaultValue;

            return bool.TryParse(value, out bool result) ? result : defaultValue;
        }

        /// <summary>
        /// 获取所有参数的字符串表示
        /// </summary>
        /// <returns>参数字符串</returns>
        public string GetArgumentsString()
        {
            var parts = new List<string>();

            // 添加标志
            foreach (var flag in _flags)
            {
                parts.Add($"--{flag}");
            }

            // 添加键值对
            foreach (var kvp in _arguments)
            {
                parts.Add($"--{kvp.Key}={kvp.Value}");
            }

            return string.Join(" ", parts);
        }

        /// <summary>
        /// 验证必需的参数
        /// </summary>
        /// <param name="requiredParams">必需的参数名称列表</param>
        /// <returns>验证结果和错误信息</returns>
        public (bool IsValid, string ErrorMessage) ValidateRequiredParameters(params string[] requiredParams)
        {
            var missingParams = new List<string>();

            foreach (var param in requiredParams)
            {
                string upperParam = param.ToUpperInvariant();
                if (!_flags.Contains(upperParam) && !_arguments.ContainsKey(upperParam))
                {
                    missingParams.Add(param);
                }
            }

            if (missingParams.Count > 0)
            {
                return (false, $"缺少必需的参数: {string.Join(", ", missingParams)}");
            }

            return (true, string.Empty);
        }

        /// <summary>
        /// 获取调试信息
        /// </summary>
        /// <returns>调试信息字符串</returns>
        public string GetDebugInfo()
        {
            var info = new List<string>
            {
                "命令行参数解析结果:",
                $"  标志: [{string.Join(", ", _flags)}]",
                $"  参数: [{string.Join(", ", _arguments.Select(kvp => $"{kvp.Key}={kvp.Value}"))}]",
                "",
                "解析后的属性:",
                $"  IsIPClient: {IsIPClient}",
                $"  IsNoGUI: {IsNoGUI}",
                $"  WorldIndex: {DimensionIndex}",
                $"  Port: {Port}",
                $"  ProcessId: {ProcessId}",
                $"  PipeName: {PipeName}",
                $"  IsDebugMode: {IsDebugMode}",
                $"  LogLevel: {LogLevel}"
            };

            return string.Join(Environment.NewLine, info);
        }

        #endregion
    }
}
