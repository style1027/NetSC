using System;
using System.Diagnostics;
using Engine;
using Game;

namespace Game.NetWork
{
    /// <summary>
    /// FRP安全助手
    /// </summary>
    public static class FrpSecurityHelper
    {
        /// <summary>
        /// 获取杀毒软件白名单指导
        /// </summary>
        public static string GetWhitelistGuide()
        {
            return @"请将frpc.exe添加到杀毒软件白名单:

1. Windows Defender:
   - 打开 Windows 安全中心
   - 选择 病毒和威胁防护
   - 点击 排除项 -> 添加或删除排除项
   - 添加文件: C:\Users\trk\Desktop\frp\bin\frpc.exe

2. 360安全卫士:
   - 打开 360安全卫士
   - 选择 信任与阻止 -> 信任区
   - 添加信任文件

3. 火绒安全:
   - 打开 火绒安全软件
   - 选择 信任区管理
   - 添加信任文件

4. 腾讯电脑管家:
   - 打开 腾讯电脑管家
   - 选择 病毒查杀 -> 信任区
   - 添加信任文件

添加完成后请重启游戏。";
        }

        /// <summary>
        /// 获取权限指导
        /// </summary>
        public static string GetPermissionGuide()
        {
            return @"FRP工具需要网络访问权限:

1. 以管理员身份运行游戏
2. 确保Windows防火墙允许frpc.exe访问网络
3. 检查网络代理设置

如果问题仍然存在，请联系技术支持。";
        }

        /// <summary>
        /// 准备安全环境
        /// </summary>
        public static bool PrepareSecurityEnvironment()
        {
#if DESKTOP
            var status = WindowsFrpManager.DetectFrpcStatus();
            
            switch (status)
            {
                case FrpcStatus.Available:
                    Log.Information("FRPC可用");
                    return true;
                    
                case FrpcStatus.Missing:
                    Log.Error("FRPC文件不存在");
                    ShowMissingFileDialog();
                    return false;
                    
                case FrpcStatus.Blocked:
                    Log.Warning("FRPC被杀毒软件阻止");
                    ShowAntivirusDialog();
                    return false;
                    
                case FrpcStatus.PermissionDenied:
                    Log.Warning("FRPC权限不足");
                    ShowPermissionDialog();
                    return false;
                    
                default:
                    Log.Error($"未知的FRPC状态: {status}");
                    return false;
            }
#else
            return false;
#endif
        }

        /// <summary>
        /// 显示文件缺失对话框
        /// </summary>
        private static void ShowMissingFileDialog()
        {
#if DESKTOP
            DialogsManager.ShowDialog(null, new MessageDialog(
                "FRP工具缺失",
                $"未找到FRP工具文件:\n{WindowsFrpManager.FrpcPath}\n\n请确保文件存在后重试。",
                "确定",
                null,
                null
            ));
#else
            DialogsManager.ShowDialog(null, new MessageDialog(
                "FRP工具缺失",
                "当前平台不支持FRP功能。",
                "确定",
                null,
                null
            ));
#endif
        }

        /// <summary>
        /// 显示杀毒软件对话框
        /// </summary>
        private static void ShowAntivirusDialog()
        {
            DialogsManager.ShowDialog(null, new MessageDialog(
                "FRP工具被阻止",
                "检测到frpc.exe被杀毒软件阻止。\n\n请将其添加到白名单后重试。",
                "查看指导",
                "我知道了",
                (button) => {
                    if (button == MessageDialogButton.Button1)
                    {
                        ShowWhitelistGuide();
                    }
                }
            ));
        }

        /// <summary>
        /// 显示权限对话框
        /// </summary>
        private static void ShowPermissionDialog()
        {
            DialogsManager.ShowDialog(null, new MessageDialog(
                "权限不足",
                "FRP工具权限不足。\n\n请以管理员身份运行游戏或检查防火墙设置。",
                "查看指导",
                "我知道了",
                (button) => {
                    if (button == MessageDialogButton.Button1)
                    {
                        ShowPermissionGuideDialog();
                    }
                }
            ));
        }

        /// <summary>
        /// 显示白名单指导
        /// </summary>
        private static void ShowWhitelistGuide()
        {
            DialogsManager.ShowDialog(null, new MessageDialog(
                "杀毒软件白名单设置",
                GetWhitelistGuide(),
                "我知道了",
                null,
                null
            ));
        }

        /// <summary>
        /// 显示权限指导对话框
        /// </summary>
        private static void ShowPermissionGuideDialog()
        {
            DialogsManager.ShowDialog(null, new MessageDialog(
                "权限设置指导",
                GetPermissionGuide(),
                "我知道了",
                null,
                null
            ));
        }
    }

    /// <summary>
    /// FRP错误处理器
    /// </summary>
    public static class FrpErrorHandler
    {
        /// <summary>
        /// 处理FRP错误
        /// </summary>
        public static void HandleFrpError(FrpError error)
        {
            string title = "FRP连接错误";
            string message = GetErrorMessage(error);

            DialogsManager.ShowDialog(null, new MessageDialog(
                title, 
                message, 
                "确定", 
                GetSecondaryButton(error.Type),
                (button) => {
                    if (button == MessageDialogButton.Button2)
                    {
                        HandleSecondaryAction(error.Type);
                    }
                }
            ));
        }

        /// <summary>
        /// 获取错误消息
        /// </summary>
        private static string GetErrorMessage(FrpError error)
        {
            switch (error.Type)
            {
                case FrpErrorType.ProcessBlocked:
                    return "frpc.exe被杀毒软件阻止，请添加到白名单后重试。";
                case FrpErrorType.NetworkError:
                    return "网络连接失败，请检查网络设置或选择其他节点。";
                case FrpErrorType.ServerFull:
                    return "当前节点已满，请选择其他节点重试。";
                case FrpErrorType.AuthFailed:
                    return "认证失败，请检查节点配置或联系管理员。";
                case FrpErrorType.ConfigError:
                    return "配置文件错误，请重试或联系技术支持。";
                case FrpErrorType.PermissionDenied:
                    return "权限不足，请以管理员身份运行游戏。";
                default:
                    return $"未知错误: {error.Message}";
            }
        }

        /// <summary>
        /// 获取次要按钮文本
        /// </summary>
        private static string GetSecondaryButton(FrpErrorType errorType)
        {
            switch (errorType)
            {
                case FrpErrorType.ProcessBlocked:
                case FrpErrorType.PermissionDenied:
                    return "查看指导";
                default:
                    return null;
            }
        }

        /// <summary>
        /// 处理次要操作
        /// </summary>
        private static void HandleSecondaryAction(FrpErrorType errorType)
        {
            switch (errorType)
            {
                case FrpErrorType.ProcessBlocked:
                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "杀毒软件白名单设置",
                        FrpSecurityHelper.GetWhitelistGuide(),
                        "我知道了",
                        null,
                        null
                    ));
                    break;
                    
                case FrpErrorType.PermissionDenied:
                    DialogsManager.ShowDialog(null, new MessageDialog(
                        "权限设置指导",
                        FrpSecurityHelper.GetPermissionGuide(),
                        "我知道了",
                        null,
                        null
                    ));
                    break;
            }
        }
    }
}
