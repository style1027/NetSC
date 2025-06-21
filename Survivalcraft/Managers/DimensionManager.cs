using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Engine;
using Game.IPC;

namespace Game
{
    /// <summary>
    /// 维度管理器，负责管理多个维度的进程间通信
    /// </summary>
    public class DimensionManager
    {
        public static bool UseDimension = true;

        public static void OnServerStarted()
        {
            if (IPCManager.IsIPClient)
            {
                // 子进程世界启动完成，通知父进程
                var worldStartedCommand = new IpcMessage()
                {
                    Type = IpcCommandType.Execute,
                    Content = "WorldStarted",
                    SenderId = "ChildServer"
                };

                Log.Information("[子进程] 世界启动完成，发送WorldStarted消息到父进程");
                Task.Run(async () =>
                {
                    try
                    {
                        await IPCManager.SendIPCMessage(worldStartedCommand);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"发送WorldStarted消息失败: {ex.Message}");
                    }
                });
            }
        }
    }
}
