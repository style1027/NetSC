using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SC.Android.DllProtection;

namespace AesTest
{
    /// <summary>
    /// AES加密算法测试程序
    /// 独立测试AES加密解密功能，不涉及DLL保护集成
    /// </summary>
    class AesTestProgram
    {
        static void Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine("AES加密算法测试程序");
            Console.WriteLine("========================================");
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
                    case "test":
                        RunBasicTest();
                        break;

                    case "encrypt":
                        if (args.Length >= 4)
                        {
                            string inputFile = args[1];
                            string outputFile = args[2];
                            string password = args[3];
                            EncryptFile(inputFile, outputFile, password);
                        }
                        else
                        {
                            Console.WriteLine("用法: AesTestProgram.exe encrypt <输入文件> <输出文件> <密码>");
                        }
                        break;

                    case "decrypt":
                        if (args.Length >= 4)
                        {
                            string inputFile = args[1];
                            string outputFile = args[2];
                            string password = args[3];
                            DecryptFile(inputFile, outputFile, password);
                        }
                        else
                        {
                            Console.WriteLine("用法: AesTestProgram.exe decrypt <输入文件> <输出文件> <密码>");
                        }
                        break;

                    case "benchmark":
                        RunBenchmark();
                        break;

                    default:
                        Console.WriteLine("未知命令: " + command);
                        Console.WriteLine("支持的命令: test, encrypt, decrypt, benchmark");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行命令时发生错误: {ex.Message}");
            }
        }

        static void RunInteractiveMode()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("请选择测试项目:");
                Console.WriteLine("1. 基础加密解密测试");
                Console.WriteLine("2. 文件加密测试");
                Console.WriteLine("3. 文件解密测试");
                Console.WriteLine("4. 性能基准测试");
                Console.WriteLine("5. 大文件测试");
                Console.WriteLine("6. 错误处理测试");
                Console.WriteLine("0. 退出");
                Console.WriteLine();
                Console.Write("请输入选择 (0-6): ");

                string input = Console.ReadLine();

                switch (input)
                {
                    case "0":
                        Console.WriteLine("再见！");
                        return;

                    case "1":
                        RunBasicTest();
                        break;

                    case "2":
                        RunFileEncryptionTest();
                        break;

                    case "3":
                        RunFileDecryptionTest();
                        break;

                    case "4":
                        RunBenchmark();
                        break;

                    case "5":
                        RunLargeFileTest();
                        break;

                    case "6":
                        RunErrorHandlingTest();
                        break;

                    default:
                        Console.WriteLine("无效的选择，请输入 0-6");
                        break;
                }
            }
        }

        static void RunBasicTest()
        {
            Console.WriteLine("=== 基础加密解密测试 ===");
            AesEncryption.TestEncryption();
        }

        static void RunFileEncryptionTest()
        {
            Console.WriteLine("=== 文件加密测试 ===");

            Console.Write("请输入要加密的文件路径: ");
            string inputFile = Console.ReadLine();

            Console.Write("请输入输出文件路径: ");
            string outputFile = Console.ReadLine();

            Console.Write("请输入密码: ");
            string password = Console.ReadLine();

            EncryptFile(inputFile, outputFile, password);
        }

        static void RunFileDecryptionTest()
        {
            Console.WriteLine("=== 文件解密测试 ===");

            Console.Write("请输入要解密的文件路径: ");
            string inputFile = Console.ReadLine();

            Console.Write("请输入输出文件路径: ");
            string outputFile = Console.ReadLine();

            Console.Write("请输入密码: ");
            string password = Console.ReadLine();

            DecryptFile(inputFile, outputFile, password);
        }

        static void EncryptFile(string inputFile, string outputFile, string password)
        {
            try
            {
                if (!File.Exists(inputFile))
                {
                    Console.WriteLine($"输入文件不存在: {inputFile}");
                    return;
                }

                Console.WriteLine($"正在加密文件: {inputFile}");

                // 读取文件
                byte[] fileData = File.ReadAllBytes(inputFile);
                Console.WriteLine($"文件大小: {fileData.Length} 字节");

                // 生成盐值
                byte[] salt = AesEncryption.GenerateSalt();

                // 加密
                var startTime = DateTime.Now;
                var encryptionResult = AesEncryption.EncryptString(
                    Convert.ToBase64String(fileData), password, salt);
                var endTime = DateTime.Now;

                // 保存加密结果
                byte[] encryptedFileData = encryptionResult.ToBytes();
                File.WriteAllBytes(outputFile, encryptedFileData);

                Console.WriteLine($"加密完成: {outputFile}");
                Console.WriteLine($"原始大小: {fileData.Length} 字节");
                Console.WriteLine($"加密后大小: {encryptedFileData.Length} 字节");
                Console.WriteLine($"加密时间: {(endTime - startTime).TotalMilliseconds:F2} 毫秒");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加密文件时发生错误: {ex.Message}");
            }
        }

        static void DecryptFile(string inputFile, string outputFile, string password)
        {
            try
            {
                if (!File.Exists(inputFile))
                {
                    Console.WriteLine($"输入文件不存在: {inputFile}");
                    return;
                }

                Console.WriteLine($"正在解密文件: {inputFile}");

                // 读取加密文件
                byte[] encryptedData = File.ReadAllBytes(inputFile);
                Console.WriteLine($"加密文件大小: {encryptedData.Length} 字节");

                // 解密
                var startTime = DateTime.Now;
                var encryptionResult = AesEncryption.EncryptionResult.FromBytes(encryptedData);
                string decryptedBase64 = AesEncryption.DecryptString(encryptionResult, password);
                byte[] decryptedData = Convert.FromBase64String(decryptedBase64);
                var endTime = DateTime.Now;

                // 保存解密结果
                File.WriteAllBytes(outputFile, decryptedData);

                Console.WriteLine($"解密完成: {outputFile}");
                Console.WriteLine($"解密后大小: {decryptedData.Length} 字节");
                Console.WriteLine($"解密时间: {(endTime - startTime).TotalMilliseconds:F2} 毫秒");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"解密文件时发生错误: {ex.Message}");
            }
        }

        static void RunBenchmark()
        {
            Console.WriteLine("=== 性能基准测试 ===");

            // 测试不同大小的数据
            int[] testSizes = { 1024, 10240, 102400, 1048576 }; // 1KB, 10KB, 100KB, 1MB
            string password = "BenchmarkPassword123";

            foreach (int size in testSizes)
            {
                Console.WriteLine($"\n测试数据大小: {size} 字节 ({size / 1024.0:F1} KB)");

                // 生成测试数据
                byte[] testData = new byte[size];
                new Random().NextBytes(testData);

                // 生成密钥和IV
                byte[] salt = AesEncryption.GenerateSalt();
                byte[] key = AesEncryption.GenerateKey(password, salt);
                byte[] iv = AesEncryption.GenerateIV();

                // 加密性能测试
                var startTime = DateTime.Now;
                byte[] encryptedData = AesEncryption.Encrypt(testData, key, iv);
                var encryptTime = DateTime.Now - startTime;

                // 解密性能测试
                startTime = DateTime.Now;
                byte[] decryptedData = AesEncryption.Decrypt(encryptedData, key, iv);
                var decryptTime = DateTime.Now - startTime;

                // 验证数据完整性
                bool isValid = testData.Length == decryptedData.Length;
                if (isValid)
                {
                    for (int i = 0; i < testData.Length; i++)
                    {
                        if (testData[i] != decryptedData[i])
                        {
                            isValid = false;
                            break;
                        }
                    }
                }

                Console.WriteLine($"  加密时间: {encryptTime.TotalMilliseconds:F2} 毫秒");
                Console.WriteLine($"  解密时间: {decryptTime.TotalMilliseconds:F2} 毫秒");
                Console.WriteLine($"  加密速度: {(size / 1024.0) / encryptTime.TotalSeconds:F2} KB/s");
                Console.WriteLine($"  解密速度: {(size / 1024.0) / decryptTime.TotalSeconds:F2} KB/s");
                Console.WriteLine($"  数据完整性: {(isValid ? "✓ 通过" : "✗ 失败")}");
            }
        }

        static void RunLargeFileTest()
        {
            Console.WriteLine("=== 大文件测试 ===");

            // 创建一个大文件进行测试
            string testFile = "large_test_file.bin";
            string encryptedFile = "large_test_file.encrypted";
            string decryptedFile = "large_test_file_decrypted.bin";
            string password = "LargeFileTestPassword";

            try
            {
                // 生成10MB的测试文件
                int fileSize = 10 * 1024 * 1024; // 10MB
                Console.WriteLine($"生成 {fileSize / (1024 * 1024)} MB 测试文件...");

                byte[] testData = new byte[fileSize];
                new Random(42).NextBytes(testData); // 使用固定种子确保可重现
                File.WriteAllBytes(testFile, testData);

                // 加密测试
                Console.WriteLine("开始加密大文件...");
                EncryptFile(testFile, encryptedFile, password);

                // 解密测试
                Console.WriteLine("开始解密大文件...");
                DecryptFile(encryptedFile, decryptedFile, password);

                // 验证文件完整性
                Console.WriteLine("验证文件完整性...");
                byte[] originalData = File.ReadAllBytes(testFile);
                byte[] restoredData = File.ReadAllBytes(decryptedFile);

                bool isValid = originalData.Length == restoredData.Length;
                if (isValid)
                {
                    for (int i = 0; i < originalData.Length; i++)
                    {
                        if (originalData[i] != restoredData[i])
                        {
                            isValid = false;
                            break;
                        }
                    }
                }

                Console.WriteLine($"大文件测试结果: {(isValid ? "✓ 成功" : "✗ 失败")}");

                // 清理测试文件
                File.Delete(testFile);
                File.Delete(encryptedFile);
                File.Delete(decryptedFile);
                Console.WriteLine("已清理测试文件");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"大文件测试失败: {ex.Message}");
            }
        }

        static void RunErrorHandlingTest()
        {
            Console.WriteLine("=== 错误处理测试 ===");

            try
            {
                // 测试1: 空数据
                Console.WriteLine("测试1: 空数据加密");
                try
                {
                    AesEncryption.EncryptString("", "password");
                    Console.WriteLine("✗ 应该抛出异常");
                }
                catch (ArgumentException)
                {
                    Console.WriteLine("✓ 正确处理空数据");
                }

                // 测试2: 错误的密钥长度
                Console.WriteLine("测试2: 错误的密钥长度");
                try
                {
                    byte[] wrongKey = new byte[16]; // 应该是32字节
                    byte[] iv = AesEncryption.GenerateIV();
                    byte[] data = Encoding.UTF8.GetBytes("test");
                    AesEncryption.Encrypt(data, wrongKey, iv);
                    Console.WriteLine("✗ 应该抛出异常");
                }
                catch (ArgumentException)
                {
                    Console.WriteLine("✓ 正确处理错误密钥长度");
                }

                // 测试3: 错误的IV长度
                Console.WriteLine("测试3: 错误的IV长度");
                try
                {
                    byte[] key = AesEncryption.GenerateKey("password", AesEncryption.GenerateSalt());
                    byte[] wrongIV = new byte[8]; // 应该是16字节
                    byte[] data = Encoding.UTF8.GetBytes("test");
                    AesEncryption.Encrypt(data, key, wrongIV);
                    Console.WriteLine("✗ 应该抛出异常");
                }
                catch (ArgumentException)
                {
                    Console.WriteLine("✓ 正确处理错误IV长度");
                }

                // 测试4: 错误的密码解密
                Console.WriteLine("测试4: 错误的密码解密");
                try
                {
                    var encryptionResult = AesEncryption.EncryptString("test", "correct_password");
                    AesEncryption.DecryptString(encryptionResult, "wrong_password");
                    Console.WriteLine("✗ 应该抛出异常");
                }
                catch (CryptographicException)
                {
                    Console.WriteLine("✓ 正确处理错误密码");
                }

                Console.WriteLine("错误处理测试完成");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"错误处理测试失败: {ex.Message}");
            }
        }
    }
}
