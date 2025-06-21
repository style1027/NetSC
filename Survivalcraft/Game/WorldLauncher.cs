using Engine;
using Game.IPC;
using System;
using System.Threading.Tasks;

namespace Game
{
    public class WorldLauncher
    {
        public static void OnWorldLoaded()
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

        public static void StartWorldByIndex(int index)
        {
            try
            {
                // 先进入PlayScreen
                ScreensManager.SwitchScreen("Play");
                PlayScreen playScreen =
                    ScreensManager.FindScreen<PlayScreen>();
                // 更新worldlist
                WorldsManager.UpdateWorldsList();
                playScreen.Play(WorldsManager.WorldInfos[index]);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }
}
