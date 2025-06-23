using Engine;
using Game.IPC;
using System;
using System.Threading.Tasks;

namespace Game
{
    public class DimensionLauncher
    {
        public static void OnWorldLoaded()
        {
            if (IPCManager.IsIPClient)
            {
                // 子进程维度启动完成，通知父进程
                var worldStartedCommand = new IpcMessage()
                {
                    Type = IpcCommandType.Execute,
                    Content = "DimensionStarted",
                    SenderId = "ChildServer"
                };

                Log.Information("[子进程] 维度启动完成，发送DimensionStarted消息到父进程");
                Task.Run(async () =>
                {
                    try
                    {
                        await IPCManager.SendIPCMessage(worldStartedCommand);
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"发送DimensionStarted消息失败: {ex.Message}");
                    }
                });
            }
        }

        public static void StartDimensionByIndex(int index)
        {
            try
            {
                // 检查是否为子进程模式，如果是则使用命令行参数中的维度索引
                if (IPCManager.IsIPClient && Program.ArgumentParser != null)
                {
                    int dimensionIndex = Program.ArgumentParser.DimensionIndex;
                    if (dimensionIndex > 0)
                    {
                        index = dimensionIndex;
                        Log.Information($"[子进程] 使用命令行参数指定的维度索引: {index}");
                    }
                }

                // 先进入PlayScreen
                ScreensManager.SwitchScreen("Play");
                PlayScreen playScreen =
                    ScreensManager.FindScreen<PlayScreen>();
                // 更新worldlist
                WorldsManager.UpdateWorldsList();

                // 验证维度索引有效性
                if (index < 0 || index >= WorldsManager.WorldInfos.Count)
                {
                    Log.Error($"无效的世界索引: {index}，可用世界数量: {WorldsManager.WorldInfos.Count}");
                    return;
                }

                Log.Information($"启动世界维度索引 {index}: {WorldsManager.WorldInfos[0].WorldSettings.Name}");
                playScreen.Play(WorldsManager.WorldInfos[0]);
            }
            catch (Exception ex)
            {
                Log.Error($"启动维度索引 {index} 时发生异常: {ex.Message}");
                Log.Error(ex);
            }
        }
    }
}
