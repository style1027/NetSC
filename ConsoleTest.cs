using System;
using System.Runtime.InteropServices;
using System.Text;

class ConsoleTest
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetConsoleWindow();

    private const int ATTACH_PARENT_PROCESS = -1;

    static void Main(string[] args)
    {
        Console.WriteLine("测试开始...");

        // 尝试附加到父进程控制台
        if (AttachConsole(ATTACH_PARENT_PROCESS))
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine();
            Console.WriteLine("=== 控制台附加测试成功 ===");
            Console.WriteLine($"当前时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine("成功附加到父进程控制台！");
            Console.WriteLine("这条消息应该显示在启动程序的命令行窗口中。");
            Console.WriteLine("===========================");
        }
        else
        {
            Console.WriteLine("无法附加到父进程控制台");
            
            if (GetConsoleWindow() == IntPtr.Zero)
            {
                if (AllocConsole())
                {
                    Console.WriteLine("成功分配新控制台");
                }
                else
                {
                    Console.WriteLine("无法分配新控制台");
                }
            }
            else
            {
                Console.WriteLine("检测到现有控制台");
            }
        }

        Console.WriteLine("按任意键退出...");
        Console.ReadKey();
    }
}
