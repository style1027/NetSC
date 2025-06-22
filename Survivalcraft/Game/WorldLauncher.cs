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
                // 检查是否为子进程模式，如果是则使用命令行参数中的世界索引
                if (IPCManager.IsIPClient && Program.ArgumentParser != null)
                {
                    int worldIndex = Program.ArgumentParser.WorldIndex;
                    if (worldIndex > 0)
                    {
                        index = worldIndex;
                        Log.Information($"[子进程] 使用命令行参数指定的世界索引: {index}");
                    }
                }

                // 先进入PlayScreen
                ScreensManager.SwitchScreen("Play");
                PlayScreen playScreen =
                    ScreensManager.FindScreen<PlayScreen>();
                // 更新worldlist
                WorldsManager.UpdateWorldsList();

                // 验证世界索引有效性
                if (index < 0 || index >= WorldsManager.WorldInfos.Count)
                {
                    Log.Error($"无效的世界索引: {index}，可用世界数量: {WorldsManager.WorldInfos.Count}");
                    return;
                }

                Log.Information($"启动世界索引 {index}: {WorldsManager.WorldInfos[index].WorldSettings.Name}");
                playScreen.Play(WorldsManager.WorldInfos[index]);
            }
            catch (Exception ex)
            {
                Log.Error($"启动世界索引 {index} 时发生异常: {ex.Message}");
                Log.Error(ex);
            }
        }
    }
}
