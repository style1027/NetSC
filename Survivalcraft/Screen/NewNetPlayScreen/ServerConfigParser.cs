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
        // 硬编码服务器配置已移除，现在完全从云端获取服务器列表

        /// <summary>
        /// 获取硬编码服务器列表（已废弃，现在从云端获取）
        /// </summary>
        [Obsolete("硬编码服务器列表已废弃，现在完全从云端获取服务器列表")]
        public static List<SimpleServer> GetHardcodedServers()
        {
            // 返回空列表，不再使用硬编码服务器
            Log.Information("硬编码服务器列表已废弃，现在完全从云端获取服务器列表");
            return new List<SimpleServer>();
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
        /// 检查服务器地址是否在硬编码列表中（已废弃）
        /// </summary>
        [Obsolete("硬编码服务器列表已废弃，现在完全从云端获取服务器列表")]
        public static bool IsServerInHardcodedList(string address)
        {
            // 硬编码列表已废弃，始终返回 false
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
