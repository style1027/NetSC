using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Engine;

namespace Game
{
    /// <summary>
    /// 控制台管理器，负责控制台的创建、附加和日志输出
    /// </summary>
    public static class ConsoleManager
    {
        // Windows API 声明
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleTitle(string lpConsoleTitle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        // 常量
        private const int ATTACH_PARENT_PROCESS = -1;
        private const int STD_OUTPUT_HANDLE = -11;
        private const int STD_ERROR_HANDLE = -12;
        private const int STD_INPUT_HANDLE = -10;

        // 状态变量
        private static bool m_isConsoleAttached = false;
        private static bool m_isConsoleAllocated = false;
        private static ConsoleLogSink m_consoleLogSink = null;
        private static StreamWriter m_consoleOut = null;
        private static StreamWriter m_consoleError = null;

        /// <summary>
        /// 是否有可用的控制台
        /// </summary>
        public static bool HasConsole => m_isConsoleAttached || m_isConsoleAllocated;

        /// <summary>
        /// 初始化控制台管理器
        /// </summary>
        public static void Initialize()
        {
            try
            {
                // 检查是否已经有控制台窗口
                bool hasExistingConsole = GetConsoleWindow() != IntPtr.Zero;

                if (!hasExistingConsole)
                {
                    // 尝试附加到父进程的控制台（命令行启动场景）
                    if (AttachConsole(ATTACH_PARENT_PROCESS))
                    {
                        m_isConsoleAttached = true;

                        // 重新初始化控制台流
                        InitializeConsoleStreams();

                        // 输出一个换行，将输出与命令提示符分开
                        Console.WriteLine();
                        Console.WriteLine("=== Survivalcraft 2.4 控制台日志 ===");
                        Console.WriteLine($"启动时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        Console.WriteLine("已附加到父进程控制台");

                        // 启用控制台日志输出
                        if (SettingsManager.DisplayLogInConsole)
                        {
                            EnableConsoleLogging();
                            Console.WriteLine("控制台日志已启用");
                        }

                        Console.WriteLine("=====================================");
                    }
                    else
                    {
                        // 如果附加失败，说明不是从命令行启动
                        // 只有在用户明确启用控制台日志且希望强制创建控制台时才创建新窗口
                        // 这避免了在双击启动时弹出额外的控制台窗口
                        System.Diagnostics.Debug.WriteLine("未从命令行启动，不创建额外的控制台窗口");
                    }
                }
                else
                {
                    // 已有控制台，直接使用
                    m_isConsoleAttached = true;
                    InitializeConsoleStreams();

                    if (SettingsManager.DisplayLogInConsole)
                    {
                        EnableConsoleLogging();
                    }
                }

            }
            catch (Exception ex)
            {
                // 使用Debug输出避免递归
                System.Diagnostics.Debug.WriteLine($"初始化控制台时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 初始化控制台输入输出流
        /// </summary>
        private static void InitializeConsoleStreams()
        {
            try
            {
                // 设置控制台编码
                Console.OutputEncoding = Encoding.UTF8;
                Console.InputEncoding = Encoding.UTF8;

                // 重新创建标准输出流
                var stdout = Console.OpenStandardOutput();
                m_consoleOut = new StreamWriter(stdout, Encoding.UTF8) { AutoFlush = true };
                Console.SetOut(m_consoleOut);

                // 重新创建标准错误流
                var stderr = Console.OpenStandardError();
                m_consoleError = new StreamWriter(stderr, Encoding.UTF8) { AutoFlush = true };
                Console.SetError(m_consoleError);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"初始化控制台流时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 启用控制台日志输出
        /// </summary>
        public static void EnableConsoleLogging()
        {
            if (!HasConsole)
            {
                Log.Warning("没有可用的控制台，无法启用控制台日志");
                return;
            }

            // 检查是否已经有ConsoleLogSink，避免重复添加
            if (m_consoleLogSink == null && !HasExistingConsoleLogSink())
            {
                m_consoleLogSink = new ConsoleLogSink();
                Log.AddLogSink(m_consoleLogSink);
                Log.Information("控制台日志输出已启用");
            }
            else if (HasExistingConsoleLogSink())
            {
                // 如果已经有ConsoleLogSink，就不需要再添加了
                System.Diagnostics.Debug.WriteLine("检测到已有ConsoleLogSink，跳过重复添加");
            }
        }

        /// <summary>
        /// 检查是否已经存在ConsoleLogSink
        /// </summary>
        private static bool HasExistingConsoleLogSink()
        {
            try
            {
                // 通过反射检查Log类中是否已经有ConsoleLogSink
                var logType = typeof(Log);
                var sinksField = logType.GetField("m_logSinks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

                if (sinksField != null)
                {
                    var sinks = sinksField.GetValue(null) as System.Collections.IList;
                    if (sinks != null)
                    {
                        foreach (var sink in sinks)
                        {
                            if (sink is ConsoleLogSink)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"检查现有ConsoleLogSink时发生错误: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// 禁用控制台日志输出
        /// </summary>
        public static void DisableConsoleLogging()
        {
            if (m_consoleLogSink != null)
            {
                Log.RemoveLogSink(m_consoleLogSink);
                m_consoleLogSink = null;
                Log.Information("控制台日志输出已禁用");
            }
        }

        /// <summary>
        /// 更新控制台日志状态
        /// </summary>
        public static void UpdateConsoleLogging()
        {
            if (SettingsManager.DisplayLogInConsole)
            {
                // 如果还没有控制台，尝试创建一个（仅在设置中明确启用时）
                if (!HasConsole && GetConsoleWindow() == IntPtr.Zero)
                {
                    // 只有在用户明确要求时才创建新控制台窗口
                    // 这通常发生在用户在设置中启用控制台日志时
                    if (AllocConsole())
                    {
                        m_isConsoleAllocated = true;
                        InitializeConsoleStreams();
                        SetConsoleTitle("Survivalcraft 2.4 - 控制台日志");

                        Console.WriteLine("=== Survivalcraft 2.4 控制台日志 ===");
                        Console.WriteLine($"启动时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        Console.WriteLine("用户启用控制台日志，已创建控制台窗口");
                        Console.WriteLine("=====================================");
                    }
                }

                EnableConsoleLogging();
            }
            else
            {
                DisableConsoleLogging();
            }
        }

        /// <summary>
        /// 设置控制台属性
        /// </summary>
        private static void SetupConsole()
        {
            try
            {
                // 设置控制台输出编码
                var encoding = Encoding.UTF8;
                Console.OutputEncoding = encoding;
                Console.InputEncoding = encoding;

                // 对于附加到父控制台的情况，重新设置输出流
                if (m_isConsoleAttached)
                {
                    try
                    {
                        m_consoleOut = new StreamWriter(Console.OpenStandardOutput(), encoding) { AutoFlush = true };
                        Console.SetOut(m_consoleOut);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"设置标准输出流失败: {ex.Message}");
                    }

                    try
                    {
                        m_consoleError = new StreamWriter(Console.OpenStandardError(), encoding) { AutoFlush = true };
                        Console.SetError(m_consoleError);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"设置标准错误流失败: {ex.Message}");
                    }
                }

                // 只有在分配新控制台时才设置标题和显示初始化信息
                if (m_isConsoleAllocated)
                {
                    SetConsoleTitle("Survivalcraft 2.4 - 控制台日志");
                    Console.WriteLine("=== Survivalcraft 2.4 控制台日志 ===");
                    Console.WriteLine($"初始化时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    Console.WriteLine("控制台已准备就绪，日志将在此显示。");
                    Console.WriteLine("=====================================");
                }

            }
            catch (Exception ex)
            {
                Log.Error($"设置控制台属性时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 写入消息到控制台
        /// </summary>
        public static void WriteToConsole(string message, bool isError = false)
        {
            if (!HasConsole) return;

            try
            {
                if (isError)
                {
                    Console.Error.WriteLine(message);
                }
                else
                {
                    Console.WriteLine(message);
                }
            }
            catch (Exception ex)
            {
                // 避免递归日志错误
                System.Diagnostics.Debug.WriteLine($"控制台写入错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 清理控制台资源
        /// </summary>
        public static void Cleanup()
        {
            try
            {
                DisableConsoleLogging();

                // 如果是附加到父控制台，输出结束信息
                if (m_isConsoleAttached && !m_isConsoleAllocated)
                {
                    Console.WriteLine();
                    Console.WriteLine("=== Survivalcraft 2.4 程序结束 ===");
                    Console.WriteLine($"结束时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    Console.WriteLine("程序已正常退出");
                    Console.WriteLine("=====================================");

                    // 刷新输出确保消息被显示
                    Console.Out.Flush();
                    Console.Error.Flush();
                }

                // 清理输出流
                try
                {
                    m_consoleOut?.Flush();
                    m_consoleOut?.Dispose();
                    m_consoleError?.Flush();
                    m_consoleError?.Dispose();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"清理输出流时发生错误: {ex.Message}");
                }

                // 只释放我们自己分配的控制台，不要释放父进程的控制台
                if (m_isConsoleAllocated)
                {
                    Console.WriteLine("程序即将退出，控制台将关闭...");
                    System.Threading.Thread.Sleep(1500); // 给用户时间看到消息
                    FreeConsole();
                    m_isConsoleAllocated = false;
                }

                m_isConsoleAttached = false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清理控制台时发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 显示控制台窗口（如果是分配的控制台）
        /// </summary>
        public static void ShowConsole()
        {
            if (m_isConsoleAllocated)
            {
                var consoleWindow = GetConsoleWindow();
                if (consoleWindow != IntPtr.Zero)
                {
                    // 可以在这里调用ShowWindow API来显示控制台窗口
                    // 但为了简单起见，我们只记录日志
                    Log.Information("控制台窗口已可见");
                }
            }
        }

        /// <summary>
        /// 输出测试日志到控制台
        /// </summary>
        public static void OutputTestLogs()
        {
            if (!HasConsole) return;

            try
            {
                Console.WriteLine();
                Console.WriteLine("=== 控制台日志测试开始 ===");
                Console.WriteLine($"测试时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine($"控制台状态: 附加={m_isConsoleAttached}, 分配={m_isConsoleAllocated}");
                Console.WriteLine($"日志输出器状态: {(m_consoleLogSink != null ? "已启用" : "未启用")}");
                Console.WriteLine();

                // 直接输出测试
                Console.WriteLine("[直接输出] 这是直接写入控制台的消息");

                // 通过Log系统输出测试
                if (m_consoleLogSink != null)
                {
                    Console.WriteLine("[Log系统] 以下是通过Log系统输出的消息:");
                    Log.Information("这是一条信息日志");
                    Log.Warning("这是一条警告日志");
                    Log.Error("这是一条错误日志（仅用于测试）");
                    Log.Verbose("这是一条详细日志");
                }
                else
                {
                    Console.WriteLine("[Log系统] 控制台日志输出器未启用");
                }

                Console.WriteLine();
                Console.WriteLine("=== 控制台日志测试完成 ===");
                Console.WriteLine();

                // 确保输出被刷新
                Console.Out.Flush();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"输出测试日志时发生错误: {ex.Message}");
            }
        }
    }
}
