using System;
using System.IO;
using System.Reflection;
using Android.Content;
using SC.Android.DllProtection;

namespace SC.Android.HotUpdate
{
    /// <summary>
    /// 热更新DLL加载器 - 支持从外部存储加载DLL文件
    /// </summary>
    public class HotUpdateLoader
    {
        private const string TAG = "HotUpdateLoader";
        private const string HOT_UPDATE_DIR = "HotUpdate";
        private const string DLL_FILE = "Survivalcraft.dll";
        private const string PDB_FILE = "Survivalcraft.pdb";
        private const string VERSION_FILE = "version.txt";

        private readonly Context _context;
        private readonly string _externalHotUpdatePath;
        private readonly string _assetsHotUpdatePath;

        public HotUpdateLoader(Context context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));

            // 外部存储路径：/Android/data/package_name/files/HotUpdate/
            _externalHotUpdatePath = Path.Combine(
                context.GetExternalFilesDir(null)?.AbsolutePath ?? "",
                HOT_UPDATE_DIR);

            // Assets路径
            _assetsHotUpdatePath = HOT_UPDATE_DIR;

            Log($"外部热更新路径: {_externalHotUpdatePath}");
            Log($"Assets热更新路径: {_assetsHotUpdatePath}");
        }

        /// <summary>
        /// 加载程序集，优先从外部存储加载，失败时回退到Assets
        /// </summary>
        /// <param name="assemblyName">程序集名称（不含扩展名）</param>
        /// <returns>加载的程序集，失败返回null</returns>
        public Assembly LoadAssembly(string assemblyName)
        {
            if (string.IsNullOrEmpty(assemblyName))
            {
                LogError("程序集名称不能为空");
                return null;
            }

            // 1. 尝试从外部存储加载
            var assembly = LoadFromExternal(assemblyName);
            if (assembly != null)
            {
                Log($"成功从外部存储加载程序集: {assemblyName}");
                return assembly;
            }

            // 2. 回退到Assets加载
            assembly = LoadFromAssets(assemblyName);
            if (assembly != null)
            {
                Log($"成功从Assets加载程序集: {assemblyName}");
                return assembly;
            }

            LogError($"无法加载程序集: {assemblyName}");
            return null;
        }

        /// <summary>
        /// 从外部存储加载程序集
        /// </summary>
        private Assembly LoadFromExternal(string assemblyName)
        {
            try
            {
                var dllPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".dll");
                var pdbPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".pdb");

                if (!File.Exists(dllPath))
                {
                    Log($"外部存储中未找到DLL文件: {dllPath}");
                    return null;
                }

                Log($"正在从外部存储加载DLL: {dllPath}");

                // 加载DLL
                byte[] dllBytes = LoadDllFile(dllPath);
                if (dllBytes == null)
                {
                    LogError("加载外部DLL文件失败");
                    return null;
                }

                // 尝试加载PDB
                byte[] pdbBytes = null;
                if (File.Exists(pdbPath))
                {
                    pdbBytes = LoadPdbFile(pdbPath);
                    if (pdbBytes != null)
                    {
                        Log("成功加载外部PDB文件");
                    }
                }

                // 加载程序集
                Assembly assembly = pdbBytes != null
                    ? Assembly.Load(dllBytes, pdbBytes)
                    : Assembly.Load(dllBytes);

                return assembly;
            }
            catch (Exception ex)
            {
                LogError($"从外部存储加载程序集失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 从Assets加载程序集（原有逻辑）
        /// </summary>
        private Assembly LoadFromAssets(string assemblyName)
        {
            try
            {
                using (var stream = _context.Assets.Open($"{_assetsHotUpdatePath}/{assemblyName}.dll"))
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        stream.CopyTo(memoryStream);
                        memoryStream.Position = 0;

                        // 处理受保护的DLL格式
                        byte[] dllBytes = ProcessProtectedDll(memoryStream);
                        if (dllBytes == null)
                        {
                            LogError("处理Assets中的DLL文件失败");
                            return null;
                        }

                        // 尝试加载PDB文件
                        byte[] pdbBytes = null;
                        try
                        {
                            using (var pdbStream = _context.Assets.Open($"{_assetsHotUpdatePath}/{assemblyName}.pdb"))
                            {
                                using (var pdbMemoryStream = new MemoryStream())
                                {
                                    pdbStream.CopyTo(pdbMemoryStream);
                                    pdbMemoryStream.Position = 0;
                                    pdbBytes = ProcessProtectedPdb(pdbMemoryStream);
                                }
                            }
                        }
                        catch
                        {
                            Log("Assets中未找到PDB文件或加载失败");
                        }

                        // 加载程序集
                        Assembly assembly = pdbBytes != null
                            ? Assembly.Load(dllBytes, pdbBytes)
                            : Assembly.Load(dllBytes);

                        return assembly;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"从Assets加载程序集失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 加载DLL文件并处理保护格式
        /// </summary>
        private byte[] LoadDllFile(string filePath)
        {
            try
            {
                using (var fileStream = File.OpenRead(filePath))
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        fileStream.CopyTo(memoryStream);
                        memoryStream.Position = 0;
                        return ProcessProtectedDll(memoryStream);
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"加载DLL文件失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 加载PDB文件并处理保护格式
        /// </summary>
        private byte[] LoadPdbFile(string filePath)
        {
            try
            {
                using (var fileStream = File.OpenRead(filePath))
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        fileStream.CopyTo(memoryStream);
                        memoryStream.Position = 0;
                        return ProcessProtectedPdb(memoryStream);
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"加载PDB文件失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 处理受保护的DLL格式
        /// </summary>
        private byte[] ProcessProtectedDll(MemoryStream stream)
        {
            try
            {
                if (ProtectedDllFormat.IsProtectedDll(stream))
                {
                    Log("检测到受保护的DLL格式，正在解析...");
                    
                    var header = ProtectedDllFormat.ReadHeader(stream);
                    if (header != null)
                    {
                        Log($"DLL格式信息:\n{ProtectedDllFormat.GetFormatInfo(header)}");
                    }

                    byte[] dllBytes = ProtectedDllFormat.ExtractOriginalData(stream);
                    if (dllBytes == null)
                    {
                        LogError("从受保护格式中提取DLL数据失败");
                        return null;
                    }
                    
                    Log($"成功提取DLL数据，大小: {dllBytes.Length} 字节");
                    return dllBytes;
                }
                else
                {
#if DEBUG
                    // Debug模式下允许加载未加密的DLL
                    Log("加载普通DLL文件（Debug模式）");
                    return stream.ToArray();
#else
                    // Release模式下拒绝未加密的DLL
                    LogError("安全错误：Release模式下不允许加载未加密的DLL文件");
                    return null;
#endif
                }
            }
            catch (Exception ex)
            {
                LogError($"处理DLL格式失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 处理受保护的PDB格式
        /// </summary>
        private byte[] ProcessProtectedPdb(MemoryStream stream)
        {
            try
            {
                if (ProtectedDllFormat.IsProtectedDll(stream))
                {
                    byte[] pdbBytes = ProtectedDllFormat.ExtractOriginalData(stream);
                    if (pdbBytes != null)
                    {
                        Log("成功提取受保护的PDB数据");
                        return pdbBytes;
                    }
                }
                else
                {
#if DEBUG
                    // Debug模式下允许加载未加密的PDB
                    Log("加载普通PDB文件（Debug模式）");
                    return stream.ToArray();
#else
                    // Release模式下忽略未加密的PDB文件
                    Log("Release模式下忽略未加密的PDB文件");
                    return null;
#endif
                }
            }
            catch (Exception ex)
            {
                LogError($"处理PDB格式失败: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// 检查外部存储中是否存在热更新文件
        /// </summary>
        public bool HasExternalUpdate(string assemblyName)
        {
            try
            {
                var dllPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".dll");
                return File.Exists(dllPath);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 获取外部热更新目录路径
        /// </summary>
        public string GetExternalHotUpdatePath()
        {
            return _externalHotUpdatePath;
        }

        /// <summary>
        /// 确保外部热更新目录存在
        /// </summary>
        public bool EnsureExternalDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_externalHotUpdatePath))
                {
                    Directory.CreateDirectory(_externalHotUpdatePath);
                    Log($"创建外部热更新目录: {_externalHotUpdatePath}");
                }
                return true;
            }
            catch (Exception ex)
            {
                LogError($"创建外部热更新目录失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 将Assets中的DLL复制到外部存储
        /// </summary>
        /// <param name="assemblyName">程序集名称</param>
        /// <param name="overwrite">是否覆盖已存在的文件</param>
        /// <returns>复制是否成功</returns>
        public bool CopyDllToExternal(string assemblyName, bool overwrite = false)
        {
            try
            {
                if (!EnsureExternalDirectoryExists())
                {
                    LogError("无法创建外部热更新目录");
                    return false;
                }

                var externalDllPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".dll");
                var externalPdbPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".pdb");

                // 检查是否需要复制DLL
                if (!overwrite && File.Exists(externalDllPath))
                {
                    Log($"外部DLL文件已存在，跳过复制: {externalDllPath}");
                }
                else
                {
                    // 复制DLL文件
                    if (CopyAssetToExternal($"{_assetsHotUpdatePath}/{assemblyName}.dll", externalDllPath))
                    {
                        Log($"成功复制DLL到外部存储: {externalDllPath}");
                    }
                    else
                    {
                        LogError($"复制DLL文件失败: {assemblyName}.dll");
                        return false;
                    }
                }

                // 检查是否需要复制PDB
                if (!overwrite && File.Exists(externalPdbPath))
                {
                    Log($"外部PDB文件已存在，跳过复制: {externalPdbPath}");
                }
                else
                {
                    // 尝试复制PDB文件（可选）
                    if (CopyAssetToExternal($"{_assetsHotUpdatePath}/{assemblyName}.pdb", externalPdbPath))
                    {
                        Log($"成功复制PDB到外部存储: {externalPdbPath}");
                    }
                    else
                    {
                        Log($"PDB文件不存在或复制失败，继续执行: {assemblyName}.pdb");
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                LogError($"复制DLL到外部存储失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 将Assets文件复制到外部存储
        /// </summary>
        private bool CopyAssetToExternal(string assetPath, string externalPath)
        {
            try
            {
                using (var assetStream = _context.Assets.Open(assetPath))
                {
                    using (var fileStream = File.Create(externalPath))
                    {
                        assetStream.CopyTo(fileStream);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                LogError($"复制Asset文件失败 {assetPath} -> {externalPath}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取外部DLL文件的版本信息
        /// </summary>
        public string GetExternalDllVersion(string assemblyName)
        {
            try
            {
                var dllPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".dll");
                if (!File.Exists(dllPath))
                {
                    return null;
                }

                var fileInfo = new FileInfo(dllPath);
                return fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch (Exception ex)
            {
                LogError($"获取外部DLL版本信息失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 删除外部存储中的DLL文件
        /// </summary>
        public bool DeleteExternalDll(string assemblyName)
        {
            try
            {
                var dllPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".dll");
                var pdbPath = Path.Combine(_externalHotUpdatePath, assemblyName + ".pdb");

                bool success = true;

                if (File.Exists(dllPath))
                {
                    File.Delete(dllPath);
                    Log($"删除外部DLL文件: {dllPath}");
                }

                if (File.Exists(pdbPath))
                {
                    File.Delete(pdbPath);
                    Log($"删除外部PDB文件: {pdbPath}");
                }

                return success;
            }
            catch (Exception ex)
            {
                LogError($"删除外部DLL文件失败: {ex.Message}");
                return false;
            }
        }

        private void Log(string message)
        {
            global::Android.Util.Log.Info(TAG, message);
        }

        private void LogError(string message)
        {
            global::Android.Util.Log.Error(TAG, message);
        }
    }
}
