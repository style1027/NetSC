using Engine;
using Game.IPC;
using Game.NetWork;
using System;
using System.Net;
using System.Threading.Tasks;

namespace Game
{
    /// <summary>
    /// 维度加载管理器 - 独立处理维度启动和加载逻辑
    /// </summary>
    public static class DimensionLoadingManager
    {
        private static BusyDialog s_currentBusyDialog;
        private static ContainerWidget s_parentWidget;
        private static bool s_isLoading = false;

        /// <summary>
        /// 启动维度加载过程
        /// </summary>
        /// <param name="parentWidget">父窗口部件，用于显示对话框</param>
        /// <param name="onSuccess">成功回调</param>
        /// <param name="onError">错误回调</param>
        public static void StartDimensionLoading(ContainerWidget parentWidget = null, Action onSuccess = null, Action<string> onError = null)
        {
            if (s_isLoading)
            {
                Log.Warning("维度加载已在进行中，忽略重复请求");
                return;
            }

            s_isLoading = true;
            s_parentWidget = parentWidget;

            try
            {
                // 显示等待对话框
                s_currentBusyDialog = new BusyDialog("正在启动世界服务器", "请等待子进程加载世界...");
                DialogsManager.ShowDialog(parentWidget, s_currentBusyDialog);

                Log.Information("[父进程] 开始启动维度加载过程");

                // 使子服务端进程启动世界
                var startDimensionCommand = new IpcMessage()
                {
                    Type = IpcCommandType.Execute,
                    Content = "StartDimension",
                    SenderId = "ParentProcess"
                };

                Task.Run(async () =>
                {
                    try
                    {
                        await IPCManager.SendIPCMessage(startDimensionCommand);
                        Log.Information("[父进程] 已发送StartDimension命令到子进程");
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"发送StartDimension命令失败: {ex.Message}");
                        
                        // 如果发送失败，隐藏对话框并显示错误
                        Dispatcher.Dispatch(() =>
                        {
                            HideBusyDialog();
                            s_isLoading = false;
                            
                            string errorMessage = "启动子进程失败";
                            onError?.Invoke(errorMessage);
                            
                            // 如果没有自定义错误处理，显示默认错误对话框
                            if (onError == null)
                            {
                                DialogsManager.ShowDialog(parentWidget, new MessageDialog("错误", errorMessage, "确定", null, null));
                            }
                        });
                    }
                });

                // 设置成功回调
                s_onSuccessCallback = onSuccess;
                s_onErrorCallback = onError;
            }
            catch (Exception ex)
            {
                Log.Error($"启动维度加载过程时发生异常: {ex.Message}");
                s_isLoading = false;
                HideBusyDialog();
                
                string errorMessage = $"启动维度加载失败: {ex.Message}";
                onError?.Invoke(errorMessage);
                
                if (onError == null)
                {
                    DialogsManager.ShowDialog(parentWidget, new MessageDialog("错误", errorMessage, "确定", null, null));
                }
            }
        }

        private static Action s_onSuccessCallback;
        private static Action<string> s_onErrorCallback;

        /// <summary>
        /// 当维度启动完成时调用（由IPCManager调用）
        /// </summary>
        public static void OnDimensionStarted()
        {
            if (!s_isLoading)
            {
                Log.Warning("OnDimensionStarted called but no loading process is active");
                return;
            }

            try
            {
                // 隐藏等待对话框
                HideBusyDialog();
                s_isLoading = false;

                // 父进程收到启动完成信息
                Log.Information("[父进程] 收到子进程世界启动完成通知");

                // 调用成功回调
                s_onSuccessCallback?.Invoke();

                // 如果没有自定义成功处理，执行默认行为（进入服务器）
                if (s_onSuccessCallback == null)
                {
                    ConnectToLocalServer();
                }
            }
            catch (Exception ex)
            {
                Log.Error($"处理维度启动完成时发生异常: {ex.Message}");
                
                string errorMessage = $"连接本地服务器失败: {ex.Message}";
                s_onErrorCallback?.Invoke(errorMessage);
                
                if (s_onErrorCallback == null)
                {
                    DialogsManager.ShowDialog(s_parentWidget, new MessageDialog("错误", errorMessage, "确定", null, null));
                }
            }
            finally
            {
                // 清理回调
                s_onSuccessCallback = null;
                s_onErrorCallback = null;
            }
        }

        /// <summary>
        /// 连接到本地服务器
        /// </summary>
        private static void ConnectToLocalServer()
        {
            try
            {
                if (CommonLib.Resolve("127.0.0.1", out IPEndPoint endpoint))
                {
                    ScreensManager.SwitchScreen("GameLoading", null, null, endpoint, null);
                }
                else
                {
                    throw new InvalidOperationException("无法解析本地服务器地址");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"连接本地服务器失败: {ex.Message}");
                DialogsManager.ShowDialog(s_parentWidget, new MessageDialog("错误", $"连接本地服务器失败: {ex.Message}", "确定", null, null));
            }
        }

        /// <summary>
        /// 隐藏忙碌对话框
        /// </summary>
        private static void HideBusyDialog()
        {
            if (s_currentBusyDialog != null)
            {
                DialogsManager.HideDialog(s_currentBusyDialog);
                s_currentBusyDialog = null;
            }
        }

        /// <summary>
        /// 取消当前的维度加载过程
        /// </summary>
        public static void CancelDimensionLoading()
        {
            if (s_isLoading)
            {
                Log.Information("取消维度加载过程");
                HideBusyDialog();
                s_isLoading = false;
                s_onSuccessCallback = null;
                s_onErrorCallback = null;
            }
        }

        /// <summary>
        /// 检查是否正在加载维度
        /// </summary>
        public static bool IsLoading => s_isLoading;
    }
}
