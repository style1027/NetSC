using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;

namespace SurvivalcraftServer.LogSink;

/// <summary>
/// Fifo 命令监视器, 由于 Fifo 是 Linux 中的工具，该监控器只能在 Linux 上生效
/// </summary>
public abstract class FifoCommandMonitor
{
    /// <summary>
    /// 命令队列
    /// </summary>
    private static readonly ConcurrentQueue<string> Commands = new();

    /// <summary>
    /// 输入命令的 fifo 路径
    /// </summary>
    private const string CommandFifoPath = "command-fifo";

    /// <summary>
    /// 是否启动
    /// </summary>
    public static bool Start { get; private set; } = false;

    /// <summary>
    /// 开始监控命令
    /// </summary>
    public static void StartMonitor()
    {
        // 如果 Fifo 文件不存在，则不启动监控
        if (!File.Exists(CommandFifoPath))
        {
            return;
        }

        Start = true;

        Task.Run(() =>
        {
            using var reader = new StreamReader(CommandFifoPath);
            while (true)
            {
                var command = reader.ReadLine();
                if (command == null)
                {
                    break;
                }

                Commands.Enqueue(command);
            }

            Start = false;
        });
    }

    /// <summary>
    /// 获取命令
    /// </summary>
    public static bool TryDequeue(out string key)
    {
        return Commands.TryDequeue(out key);
    }
}
