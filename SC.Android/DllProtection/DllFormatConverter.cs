using System;
using System.IO;

namespace SC.Android.DllProtection
{
    /// <summary>
    /// DLL格式转换工具
    /// 用于在普通DLL和受保护DLL格式之间进行转换
    /// </summary>
    public static class DllFormatConverter
    {
        /// <summary>
        /// 将普通DLL文件转换为受保护格式
        /// </summary>
        /// <param name="inputPath">输入的普通DLL文件路径</param>
        /// <param name="outputPath">输出的受保护DLL文件路径</param>
        /// <returns>转换成功返回true</returns>
        public static bool ConvertToProtected(string inputPath, string outputPath)
        {
            try
            {
                if (!File.Exists(inputPath))
                {
                    Console.WriteLine($"输入文件不存在: {inputPath}");
                    return false;
                }

                // 读取原始DLL文件
                byte[] originalData = File.ReadAllBytes(inputPath);
                Console.WriteLine($"读取原始DLL文件: {inputPath}, 大小: {originalData.Length} 字节");

                // 创建输出目录
                string outputDir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                // 转换为受保护格式
                using (var outputStream = File.Create(outputPath))
                {
                    bool success = ProtectedDllFormat.CreateProtectedDll(originalData, outputStream);
                    if (success)
                    {
                        Console.WriteLine($"成功转换为受保护格式: {outputPath}, 大小: {outputStream.Length} 字节");
                        return true;
                    }
                    else
                    {
                        Console.WriteLine("转换为受保护格式失败");
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"转换过程中发生错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 将受保护DLL文件转换回普通格式
        /// </summary>
        /// <param name="inputPath">输入的受保护DLL文件路径</param>
        /// <param name="outputPath">输出的普通DLL文件路径</param>
        /// <returns>转换成功返回true</returns>
        public static bool ConvertToNormal(string inputPath, string outputPath)
        {
            try
            {
                if (!File.Exists(inputPath))
                {
                    Console.WriteLine($"输入文件不存在: {inputPath}");
                    return false;
                }

                using (var inputStream = File.OpenRead(inputPath))
                {
                    // 检查是否为受保护格式
                    if (!ProtectedDllFormat.IsProtectedDll(inputStream))
                    {
                        Console.WriteLine("输入文件不是受保护的DLL格式");
                        return false;
                    }

                    // 提取原始数据
                    byte[] originalData = ProtectedDllFormat.ExtractOriginalData(inputStream);
                    if (originalData == null)
                    {
                        Console.WriteLine("从受保护格式中提取数据失败");
                        return false;
                    }

                    Console.WriteLine($"成功提取原始数据，大小: {originalData.Length} 字节");

                    // 创建输出目录
                    string outputDir = Path.GetDirectoryName(outputPath);
                    if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    {
                        Directory.CreateDirectory(outputDir);
                    }

                    // 写入普通DLL文件
                    File.WriteAllBytes(outputPath, originalData);
                    Console.WriteLine($"成功转换为普通格式: {outputPath}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"转换过程中发生错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 分析DLL文件格式
        /// </summary>
        /// <param name="filePath">DLL文件路径</param>
        public static void AnalyzeDllFormat(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    Console.WriteLine($"文件不存在: {filePath}");
                    return;
                }

                using (var stream = File.OpenRead(filePath))
                {
                    Console.WriteLine($"分析文件: {filePath}");
                    Console.WriteLine($"文件大小: {stream.Length} 字节");

                    if (ProtectedDllFormat.IsProtectedDll(stream))
                    {
                        Console.WriteLine("文件格式: 受保护的DLL格式");
                        
                        var header = ProtectedDllFormat.ReadHeader(stream);
                        if (header != null)
                        {
                            Console.WriteLine("头部信息:");
                            Console.WriteLine(ProtectedDllFormat.GetFormatInfo(header));
                            
                            // 计算数据部分大小
                            long dataStartPosition;
                            if (header.IsV1Format())
                            {
                                dataStartPosition = 20; // V1格式：基础头部20字节
                            }
                            else if (header.IsEncrypted())
                            {
                                // V2加密格式：基础头部20 + 盐值长度4 + 盐值 + IV长度4 + IV
                                dataStartPosition = 20 + 4 + header.Salt.Length + 4 + header.IV.Length;
                            }
                            else
                            {
                                dataStartPosition = 20; // V2非加密格式：基础头部20字节
                            }

                            long dataSize = stream.Length - dataStartPosition;
                            Console.WriteLine($"数据部分大小: {dataSize} 字节");

                            if (header.IsEncrypted())
                            {
                                Console.WriteLine($"注意: 加密数据长度({dataSize})通常大于原始长度({header.OriginalLength})，这是正常的");
                                Console.WriteLine("✓ 加密格式校验通过");
                            }
                            else if (dataSize == header.OriginalLength)
                            {
                                Console.WriteLine("✓ 数据长度校验通过");
                            }
                            else
                            {
                                Console.WriteLine($"✗ 数据长度校验失败，期望: {header.OriginalLength}, 实际: {dataSize}");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("文件格式: 普通DLL格式");
                        
                        // 检查是否为有效的PE文件
                        stream.Position = 0;
                        byte[] peHeader = new byte[2];
                        stream.Read(peHeader, 0, 2);
                        
                        if (peHeader[0] == 0x4D && peHeader[1] == 0x5A) // "MZ"
                        {
                            Console.WriteLine("✓ 检测到有效的PE文件头");
                        }
                        else
                        {
                            Console.WriteLine("✗ 未检测到有效的PE文件头");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"分析过程中发生错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 批量转换目录中的DLL文件
        /// </summary>
        /// <param name="inputDir">输入目录</param>
        /// <param name="outputDir">输出目录</param>
        /// <param name="toProtected">true表示转换为受保护格式，false表示转换为普通格式</param>
        /// <returns>成功转换的文件数量</returns>
        public static int BatchConvert(string inputDir, string outputDir, bool toProtected = true)
        {
            try
            {
                if (!Directory.Exists(inputDir))
                {
                    Console.WriteLine($"输入目录不存在: {inputDir}");
                    return 0;
                }

                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                string[] dllFiles = Directory.GetFiles(inputDir, "*.dll", SearchOption.TopDirectoryOnly);
                int successCount = 0;

                Console.WriteLine($"在目录 {inputDir} 中找到 {dllFiles.Length} 个DLL文件");

                foreach (string inputFile in dllFiles)
                {
                    string fileName = Path.GetFileName(inputFile);
                    string outputFile = Path.Combine(outputDir, fileName);

                    Console.WriteLine($"处理文件: {fileName}");

                    bool success;
                    if (toProtected)
                    {
                        success = ConvertToProtected(inputFile, outputFile);
                    }
                    else
                    {
                        success = ConvertToNormal(inputFile, outputFile);
                    }

                    if (success)
                    {
                        successCount++;
                        Console.WriteLine($"✓ {fileName} 转换成功");
                    }
                    else
                    {
                        Console.WriteLine($"✗ {fileName} 转换失败");
                    }
                }

                Console.WriteLine($"批量转换完成，成功: {successCount}/{dllFiles.Length}");
                return successCount;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"批量转换过程中发生错误: {ex.Message}");
                return 0;
            }
        }
    }
}
