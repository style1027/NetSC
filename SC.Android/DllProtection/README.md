# DLL保护系统 - 第一步实现

## 概述

这是DLL保护系统的第一步实现，主要目标是设计和实现自定义的文件格式，为后续的加密和校验功能打下基础。

## 文件格式设计

### 格式结构

```
[魔数: 8字节] [版本: 4字节] [原始长度: 4字节] [保留字段: 4字节] [数据: 变长]
```

### 详细说明

- **魔数 (8字节)**: "SC2ENCRY" (0x53 0x43 0x32 0x45 0x4E 0x43 0x52 0x59)
  - 用于快速识别文件是否为我们的受保护格式
  
- **版本 (4字节)**: 0x00000001 (小端序)
  - 格式版本号，便于后续升级和兼容性处理
  
- **原始长度 (4字节)**: 原始DLL文件的字节长度 (小端序)
  - 用于验证数据完整性
  
- **保留字段 (4字节)**: 0x00000000 (小端序)
  - 为后续扩展预留，当前填充为0
  
- **数据 (变长)**: 当前阶段直接存储原始DLL数据
  - 第一步不进行加密，直接存储原始数据

## 实现的类

### 1. ProtectedDllFormat.cs

核心的文件格式处理类，提供以下功能：

- `IsProtectedDll()`: 检查文件是否为受保护格式
- `ReadHeader()`: 读取文件头部信息
- `ExtractOriginalData()`: 提取原始DLL数据
- `CreateProtectedDll()`: 创建受保护格式文件
- `GetFormatInfo()`: 获取格式信息的字符串表示

### 2. DllFormatConverter.cs

格式转换工具类，提供以下功能：

- `ConvertToProtected()`: 将普通DLL转换为受保护格式
- `ConvertToNormal()`: 将受保护DLL转换回普通格式
- `AnalyzeDllFormat()`: 分析DLL文件格式
- `BatchConvert()`: 批量转换目录中的DLL文件

## 集成到MainActivity

修改了`MainActivity.cs`中的`LoadAssembly()`方法：

1. 检测DLL文件是否为受保护格式
2. 如果是受保护格式，提取原始数据
3. 如果是普通格式，直接使用
4. 支持PDB文件的相同处理逻辑
5. 添加详细的日志记录

## 测试工具

### DllProtectionTool

创建了独立的控制台工具用于测试和使用格式转换功能：

**命令行模式:**
```bash
DllProtectionTool.exe protect input.dll output.dll
DllProtectionTool.exe unprotect input.dll output.dll
DllProtectionTool.exe analyze file.dll
DllProtectionTool.exe batch inputDir outputDir
```

**交互模式:**
直接运行程序，按提示操作

### 测试脚本

`test_dll_format.bat` - 自动化测试脚本：
1. 编译工具
2. 查找测试DLL
3. 分析原始文件
4. 转换为受保护格式
5. 分析受保护文件
6. 转换回普通格式
7. 比较文件大小验证正确性

## 使用方法

### 1. 编译工具

```bash
cd Tools\DllProtectionTool
msbuild DllProtectionTool.csproj /p:Configuration=Debug
```

### 2. 转换DLL文件

```bash
# 转换为受保护格式
DllProtectionTool.exe protect Survivalcraft.dll Survivalcraft_protected.dll

# 分析文件格式
DllProtectionTool.exe analyze Survivalcraft_protected.dll

# 转换回普通格式
DllProtectionTool.exe unprotect Survivalcraft_protected.dll Survivalcraft_restored.dll
```

### 3. 运行测试

```bash
cd Tools
test_dll_format.bat
```

## 验证方法

1. **文件大小验证**: 原始文件和恢复文件大小应该相同
2. **格式识别**: 工具能正确识别受保护格式和普通格式
3. **数据完整性**: 转换后的数据与原始数据完全一致
4. **Android加载**: MainActivity能正确加载受保护格式的DLL

## 下一步计划

第一步完成后，接下来将实现：

1. **第二步**: 加入AES加密/解密功能
2. **第三步**: 加入SHA256哈希校验功能

## 注意事项

- 当前版本不包含加密，数据以明文存储
- 文件格式设计考虑了后续扩展的需要
- 所有操作都包含错误处理和日志记录
- 支持调试和发布两种模式的处理
