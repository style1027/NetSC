using System;
using System.IO;
using Engine;

namespace Game.NetWork
{
    /// <summary>
    /// FRP配置文件生成器
    /// </summary>
    public static class FrpConfigGenerator
    {
        /// <summary>
        /// 配置文件目录
        /// </summary>
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Survivalcraft", "FRP"
        );

        /// <summary>
        /// 生成FRP配置内容
        /// </summary>
        public static string GenerateConfig(FrpNode node, int localPort, string roomId)
        {
            // 以后应该考虑token
            var config = $@"[common]
server_addr = {node.ServerAddr}
server_port = {node.ServerPort}
log_level = info
log_max_days = 3

[{roomId}]
type = udp
local_ip = 127.0.0.1
local_port = {localPort}
remote_port = 50000
use_encryption = true
use_compression = true";

            return config;
        }

        /// <summary>
        /// 创建安全的配置文件
        /// </summary>
        public static string CreateSecureConfig(FrpNode node, int localPort, string roomId)
        {
            try
            {
                // 确保配置目录存在
                Directory.CreateDirectory(ConfigDir);

                // 生成唯一的配置文件名
                var fileName = $"frpc_{roomId}_{DateTime.Now.Ticks}.ini";
                var configPath = Path.Combine(ConfigDir, fileName);

                // 生成配置内容
                var configContent = GenerateConfig(node, localPort, roomId);

                // 写入配置文件
                File.WriteAllText(configPath, configContent);

                Log.Information($"FRP配置文件已创建: {configPath}");
                return configPath;
            }
            catch (Exception ex)
            {
                Log.Error($"创建FRP配置文件失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 清理配置文件
        /// </summary>
        public static void CleanupConfig(string configPath)
        {
            try
            {
                if (File.Exists(configPath))
                {
                    File.Delete(configPath);
                    Log.Information($"FRP配置文件已清理: {configPath}");
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"清理FRP配置文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 清理所有旧的配置文件
        /// </summary>
        public static void CleanupOldConfigs()
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                    return;

                var files = Directory.GetFiles(ConfigDir, "frpc_*.ini");
                var cutoffTime = DateTime.Now.AddHours(-1); // 清理1小时前的配置文件

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffTime)
                    {
                        try
                        {
                            File.Delete(file);
                            Log.Information($"清理旧配置文件: {file}");
                        }
                        catch (Exception ex)
                        {
                            Log.Warning($"清理旧配置文件失败 {file}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"清理旧配置文件失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 验证配置文件
        /// </summary>
        public static bool ValidateConfig(string configPath)
        {
            try
            {
                if (!File.Exists(configPath))
                    return false;

                var content = File.ReadAllText(configPath);
                
                // 简单验证：检查必要的配置项
                return content.Contains("[common]") && 
                       content.Contains("server_addr") && 
                       content.Contains("server_port");
            }
            catch (Exception ex)
            {
                Log.Warning($"验证FRP配置文件失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取配置目录路径
        /// </summary>
        public static string GetConfigDirectory()
        {
            return ConfigDir;
        }
    }
}
