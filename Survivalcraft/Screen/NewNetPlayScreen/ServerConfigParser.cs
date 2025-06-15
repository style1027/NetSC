using Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Game
{
    /// <summary>
    /// 服务器配置解析器
    /// </summary>
    public static class ServerConfigParser
    {
        // 硬编码的服务器配置（JSON格式数据）
        private static readonly string[] HardcodedServerConfigs = new string[]
        {
            "{\"name\":\"[34] 原版无序2服\",\"address\":\"mc7.rhymc.com:43164\"}",
            "{\"name\":\"[34] 原版生存1服\",\"address\":\"202.189.7.167\"}",
            "{\"name\":\"[34] 假红包起床战争服务器\",\"address\":\"202.189.7.167:29000\"}",
            "{\"name\":\"[34] 原版无序1服\",\"address\":\"110.41.78.61:28907\"}",
            "{\"name\":\"[34] 变迁生存1服\",\"address\":\"103.40.14.239:28897\"}",
            "{\"name\":\"[simple][有序]高性能变迁服\",\"address\":\"1733646126:34188\"}"
        };

        /// <summary>
        /// 获取硬编码服务器列表
        /// </summary>
        public static List<SimpleServer> GetHardcodedServers()
        {
            var servers = new List<SimpleServer>();

            foreach (string configJson in HardcodedServerConfigs)
            {
                try
                {
                    var config = ParseServerConfig(configJson);
                    if (config != null)
                    {
                        var server = SimpleServer.Create(config.Item1, config.Item2, false);
                        servers.Add(server);
                        Log.Information($"成功解析硬编码服务器: {server.Name} ({server.Address})");
                    }
                    else
                    {
                        Log.Error($"解析硬编码配置失败: {configJson}");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error($"解析硬编码服务器配置失败: {ex.Message}, 配置: {configJson}");
                }
            }

            return servers;
        }

        /// <summary>
        /// 解析单个服务器配置JSON
        /// </summary>
        public static Tuple<string, string> ParseServerConfig(string json)
        {
            try
            {
                // 简单的JSON解析，提取name和address
                json = json.Trim();
                if (!json.StartsWith("{") || !json.EndsWith("}"))
                {
                    Log.Error($"JSON格式错误: {json}");
                    return null;
                }

                // 移除大括号
                json = json.Substring(1, json.Length - 2);
                string name = "";
                string address = "";

                // 更精确的JSON解析
                string[] pairs = json.Split(',');
                foreach (string pair in pairs)
                {
                    string trimmedPair = pair.Trim();
                    int colonIndex = trimmedPair.IndexOf(':');

                    if (colonIndex > 0)
                    {
                        string key = trimmedPair.Substring(0, colonIndex).Trim().Trim('"');
                        string value = trimmedPair.Substring(colonIndex + 1).Trim().Trim('"');

                        if (key == "name")
                            name = value;
                        else if (key == "address")
                            address = value;
                    }
                }

                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(address))
                {
                    return new Tuple<string, string>(name, address);
                }
                else
                {
                    Log.Error($"解析失败: name='{name}', address='{address}'");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"JSON解析错误: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// 检查服务器地址是否在硬编码列表中
        /// </summary>
        public static bool IsServerInHardcodedList(string address)
        {
            foreach (string configJson in HardcodedServerConfigs)
            {
                try
                {
                    var config = ParseServerConfig(configJson);
                    if (config != null && config.Item2.Equals(address, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"检查硬编码服务器配置失败: {ex.Message}");
                }
            }
            return false;
        }

        /// <summary>
        /// 解析收藏服务器JSON数组
        /// </summary>
        public static List<Tuple<string, string>> ParseFavoriteServersJson(string json)
        {
            var result = new List<Tuple<string, string>>();

            try
            {
                // 移除首尾的方括号
                if (json.StartsWith("[") && json.EndsWith("]"))
                {
                    json = json.Substring(1, json.Length - 2);
                }

                // 简单的JSON对象分割（假设没有嵌套的逗号）
                var serverJsons = SplitJsonArray(json);

                foreach (var serverJson in serverJsons)
                {
                    var config = ParseServerConfig(serverJson);
                    if (config != null)
                    {
                        result.Add(config);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"解析收藏服务器JSON失败: {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// 分割JSON数组中的对象
        /// </summary>
        private static List<string> SplitJsonArray(string json)
        {
            var result = new List<string>();
            var current = "";
            var braceCount = 0;
            var inQuotes = false;
            var escapeNext = false;

            foreach (char c in json)
            {
                if (escapeNext)
                {
                    current += c;
                    escapeNext = false;
                    continue;
                }

                if (c == '\\')
                {
                    current += c;
                    escapeNext = true;
                    continue;
                }

                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }

                if (!inQuotes)
                {
                    if (c == '{')
                    {
                        braceCount++;
                    }
                    else if (c == '}')
                    {
                        braceCount--;
                    }
                    else if (c == ',' && braceCount == 0)
                    {
                        if (!string.IsNullOrWhiteSpace(current))
                        {
                            result.Add(current.Trim());
                        }
                        current = "";
                        continue;
                    }
                }

                current += c;
            }

            if (!string.IsNullOrWhiteSpace(current))
            {
                result.Add(current.Trim());
            }

            return result;
        }
    }
}
