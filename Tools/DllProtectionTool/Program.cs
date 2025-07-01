using System;
using System.IO;
using SC.Android.DllProtection;

namespace DllProtectionTool
{
    /// <summary>
    /// DLL保护工具控制台程序
    /// 用于测试和使用DLL格式转换功能
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== DLL保护工具 v1.0 ===");
            Console.WriteLine("支持的操作：");
            Console.WriteLine("1. 转换为受保护格式");
            Console.WriteLine("2. 转换为普通格式");
            Console.WriteLine("3. 分析文件格式");
            Console.WriteLine("4. 批量转换");
            Console.WriteLine("5. 测试当前目录的Survivalcraft.dll");
            Console.WriteLine();

            if (args.Length > 0)
            {
                // 命令行模式
                ProcessCommandLine(args);
            }
            else
            {
                // 交互模式
                RunInteractiveMode();
            }
        }

        static void ProcessCommandLine(string[] args)
        {
            try
            {
                string command = args[0].ToLower();

                switch (command)
                {
                    case "protect":
                        if (args.Length >= 3)
                        {
                            bool success = DllFormatConverter.ConvertToProtected(args[1], args[2]);
                            Environment.Exit(success ? 0 : 1);
                        }
                        else
                        {
                            Console.WriteLine("用法: DllProtectionTool.exe protect <输入文件> <输出文件>");
                            Environment.Exit(1);
                        }
                        break;

                    case "unprotect":
                        if (args.Length >= 3)
                        {
                            bool success = DllFormatConverter.ConvertToNormal(args[1], args[2]);
                            Environment.Exit(success ? 0 : 1);
                        }
                        else
                        {
                            Console.WriteLine("用法: DllProtectionTool.exe unprotect <输入文件> <输出文件>");
                            Environment.Exit(1);
                        }
                        break;

                    case "analyze":
                        if (args.Length >= 2)
                        {
                            DllFormatConverter.AnalyzeDllFormat(args[1]);
                        }
                        else
                        {
                            Console.WriteLine("用法: DllProtectionTool.exe analyze <文件路径>");
                            Environment.Exit(1);
                        }
                        break;

                    case "batch":
                        if (args.Length >= 3)
                        {
                            bool toProtected = args.Length < 4 || args[3].ToLower() != "unprotect";
                            int count = DllFormatConverter.BatchConvert(args[1], args[2], toProtected);
                            Console.WriteLine($"批量转换完成，处理了 {count} 个文件");
                        }
                        else
                        {
                            Console.WriteLine("用法: DllProtectionTool.exe batch <输入目录> <输出目录> [unprotect]");
                            Environment.Exit(1);
                        }
                        break;

                    default:
                        Console.WriteLine("未知命令: " + command);
                        Console.WriteLine("支持的命令: protect, unprotect, analyze, batch");
                        Environment.Exit(1);
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行命令时发生错误: {ex.Message}");
                Environment.Exit(1);
            }
        }

        static void RunInteractiveMode()
        {
            while (true)
            {
                Console.WriteLine();
                Console.Write("请选择操作 (1-5, 0退出): ");
                string input = Console.ReadLine();

                switch (input)
                {
                    case "0":
                        Console.WriteLine("再见！");
                        return;

                    case "1":
                        ConvertToProtectedInteractive();
                        break;

                    case "2":
                        ConvertToNormalInteractive();
                        break;

                    case "3":
                        AnalyzeFileInteractive();
                        break;

                    case "4":
                        BatchConvertInteractive();
                        break;

                    case "5":
                        TestSurvivalcraftDll();
                        break;

                    default:
                        Console.WriteLine("无效的选择，请输入 0-5");
                        break;
                }
            }
        }

        static void ConvertToProtectedInteractive()
        {
            Console.Write("请输入原始DLL文件路径: ");
            string inputPath = Console.ReadLine();

            Console.Write("请输入输出文件路径: ");
            string outputPath = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(inputPath) || string.IsNullOrWhiteSpace(outputPath))
            {
                Console.WriteLine("路径不能为空");
                return;
            }

            bool success = DllFormatConverter.ConvertToProtected(inputPath, outputPath);
            if (success)
            {
                Console.WriteLine("转换成功！");
            }
            else
            {
                Console.WriteLine("转换失败！");
            }
        }

        static void ConvertToNormalInteractive()
        {
            Console.Write("请输入受保护DLL文件路径: ");
            string inputPath = Console.ReadLine();

            Console.Write("请输入输出文件路径: ");
            string outputPath = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(inputPath) || string.IsNullOrWhiteSpace(outputPath))
            {
                Console.WriteLine("路径不能为空");
                return;
            }

            bool success = DllFormatConverter.ConvertToNormal(inputPath, outputPath);
            if (success)
            {
                Console.WriteLine("转换成功！");
            }
            else
            {
                Console.WriteLine("转换失败！");
            }
        }

        static void AnalyzeFileInteractive()
        {
            Console.Write("请输入要分析的文件路径: ");
            string filePath = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(filePath))
            {
                Console.WriteLine("路径不能为空");
                return;
            }

            DllFormatConverter.AnalyzeDllFormat(filePath);
        }

        static void BatchConvertInteractive()
        {
            Console.Write("请输入输入目录路径: ");
            string inputDir = Console.ReadLine();

            Console.Write("请输入输出目录路径: ");
            string outputDir = Console.ReadLine();

            Console.Write("转换类型 (1=转为受保护格式, 2=转为普通格式): ");
            string typeInput = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(inputDir) || string.IsNullOrWhiteSpace(outputDir))
            {
                Console.WriteLine("路径不能为空");
                return;
            }

            bool toProtected = typeInput != "2";
            int count = DllFormatConverter.BatchConvert(inputDir, outputDir, toProtected);
            Console.WriteLine($"批量转换完成，成功处理了 {count} 个文件");
        }

        static void TestSurvivalcraftDll()
        {
            string currentDir = Directory.GetCurrentDirectory();
            string dllPath = Path.Combine(currentDir, "Survivalcraft.dll");

            Console.WriteLine($"测试文件: {dllPath}");

            if (!File.Exists(dllPath))
            {
                Console.WriteLine("当前目录中未找到 Survivalcraft.dll 文件");
                return;
            }

            // 分析原始文件
            Console.WriteLine("\n=== 分析原始文件 ===");
            DllFormatConverter.AnalyzeDllFormat(dllPath);

            // 转换为受保护格式
            string protectedPath = Path.Combine(currentDir, "Survivalcraft_protected.dll");
            Console.WriteLine("\n=== 转换为受保护格式 ===");
            bool success = DllFormatConverter.ConvertToProtected(dllPath, protectedPath);

            if (success)
            {
                // 分析受保护文件
                Console.WriteLine("\n=== 分析受保护文件 ===");
                DllFormatConverter.AnalyzeDllFormat(protectedPath);

                // 转换回普通格式
                string restoredPath = Path.Combine(currentDir, "Survivalcraft_restored.dll");
                Console.WriteLine("\n=== 转换回普通格式 ===");
                bool restoreSuccess = DllFormatConverter.ConvertToNormal(protectedPath, restoredPath);

                if (restoreSuccess)
                {
                    // 比较文件大小
                    var originalInfo = new FileInfo(dllPath);
                    var restoredInfo = new FileInfo(restoredPath);

                    Console.WriteLine("\n=== 文件大小比较 ===");
                    Console.WriteLine($"原始文件: {originalInfo.Length} 字节");
                    Console.WriteLine($"恢复文件: {restoredInfo.Length} 字节");

                    if (originalInfo.Length == restoredInfo.Length)
                    {
                        Console.WriteLine("✓ 文件大小一致，转换成功！");
                    }
                    else
                    {
                        Console.WriteLine("✗ 文件大小不一致，可能存在问题");
                    }
                }
            }
        }
    }
}
