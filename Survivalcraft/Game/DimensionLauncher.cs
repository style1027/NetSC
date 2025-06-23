using Engine;
using Game.IPC;
using System;
using System.Linq;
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
                    int dimensionIndex = Program.ArgumentParser.WorldIndex; // 兼容旧参数名
                    if (dimensionIndex >= 0)
                    {
                        index = dimensionIndex;
                        Log.Information($"[子进程] 使用命令行参数指定的维度索引: {index}");
                    }
                }

                // 获取维度信息
                var dimensionInfo = DimensionManager.DimensionInfos.FirstOrDefault(d => d.Index == index);
                if (dimensionInfo == null)
                {
                    Log.Error($"无效的维度索引: {index}，可用维度: {string.Join(", ", DimensionManager.DimensionInfos.Select(d => $"{d.Index}({d.Name})"))}");
                    return;
                }

                Log.Information($"启动维度 {index} ({dimensionInfo.Name})，路径: {dimensionInfo.WorldPath}");

                // 先进入PlayScreen
                ScreensManager.SwitchScreen("Play");
                PlayScreen playScreen = ScreensManager.FindScreen<PlayScreen>();

                // 更新世界列表
                WorldsManager.UpdateWorldsList();

                // 根据维度信息确定要加载的世界
                WorldInfo targetWorldInfo = null;

                if (string.IsNullOrEmpty(dimensionInfo.WorldPath))
                {
                    // 主维度，使用第一个可用世界
                    if (WorldsManager.WorldInfos.Count > 0)
                    {
                        targetWorldInfo = WorldsManager.WorldInfos[0];
                    }
                }
                else
                {
                    // 其他维度，查找对应路径的世界或使用默认世界
                    // 这里可以根据维度路径来选择不同的世界文件
                    // 暂时使用第一个可用世界作为基础
                    if (WorldsManager.WorldInfos.Count > 0)
                    {
                        targetWorldInfo = WorldsManager.WorldInfos[0];
                        Log.Information($"维度 {dimensionInfo.Name} 使用基础世界: {targetWorldInfo.WorldSettings.Name}");
                    }
                }

                if (targetWorldInfo == null)
                {
                    Log.Error($"没有可用的世界文件来启动维度 {index} ({dimensionInfo.Name})");
                    return;
                }

                Log.Information($"启动维度 {index} ({dimensionInfo.Name})，使用世界: {targetWorldInfo.WorldSettings.Name}");
                playScreen.Play(targetWorldInfo);
            }
            catch (Exception ex)
            {
                Log.Error($"启动维度索引 {index} 时发生异常: {ex.Message}");
                Log.Error(ex);
            }
        }
    }
}
