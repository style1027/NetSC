# SC.Android 构建说明

## 构建流程概述

SC.Android项目的构建流程已经集成了DLL保护功能，构建步骤如下：

```
1. 编译ASurvivalcraft项目 → 生成Survivalcraft.dll
2. 复制ASurvivalcraft输出到SC.Android输出目录
3. [可选] 编译DLL保护工具
4. 处理热更新文件 → 转换DLL格式或直接复制
5. 编译SC.Android项目
```

## DLL保护配置

### 配置文件

DLL保护的配置在 `DllProtection.props` 文件中：

```xml
<!-- 是否启用DLL保护 -->
<EnableDllProtection>true</EnableDllProtection>

<!-- Debug模式下默认禁用保护 -->
<EnableDllProtection Condition="'$(Configuration)' == 'Debug'">false</EnableDllProtection>
```

### 默认行为

- **Debug模式**: 禁用DLL保护，直接复制原始DLL文件
- **Release模式**: 启用DLL保护，将DLL转换为受保护格式

### 手动控制

可以通过命令行参数覆盖默认设置：

```bash
# 强制启用保护（即使在Debug模式）
msbuild SC.Android.csproj /p:EnableDllProtection=true

# 强制禁用保护（即使在Release模式）
msbuild SC.Android.csproj /p:EnableDllProtection=false

# 启用详细日志
msbuild SC.Android.csproj /p:DllProtectionVerbose=true
```

## 构建命令

### 标准构建

```bash
# Debug构建（不启用DLL保护）
msbuild SC.Android.csproj /p:Configuration=Debug

# Release构建（启用DLL保护）
msbuild SC.Android.csproj /p:Configuration=Release
```

### 清理构建

```bash
# 清理所有输出
msbuild SC.Android.csproj /t:Clean

# 重新构建
msbuild SC.Android.csproj /t:Rebuild
```

### Visual Studio

在Visual Studio中：
1. 选择配置（Debug/Release）
2. 右键点击SC.Android项目
3. 选择"生成"或"重新生成"

## 构建输出

### HotUpdate目录

构建完成后，`Assets\HotUpdate\` 目录包含：

**Debug模式:**
- `Survivalcraft.dll` - 原始DLL文件
- `Survivalcraft.pdb` - 调试符号文件（如果存在）

**Release模式（启用保护）:**
- `Survivalcraft.dll` - 受保护格式的DLL文件
- `Survivalcraft.pdb` - 受保护格式的PDB文件（如果存在）

### 文件格式识别

可以使用DLL保护工具分析文件格式：

```bash
cd Tools\DllProtectionTool\bin\Release
DllProtectionTool.exe analyze "..\..\..\..\Assets\HotUpdate\Survivalcraft.dll"
```

## 故障排除

### 常见问题

1. **DLL保护工具编译失败**
   - 检查 `Tools\DllProtectionTool\` 目录是否存在
   - 确保.NET Framework 4.7.2已安装

2. **DLL转换失败**
   - 检查源DLL文件是否存在
   - 查看构建日志中的错误信息
   - 尝试手动运行DLL保护工具

3. **Android应用加载失败**
   - 检查日志中的DLL格式识别信息
   - 确认MainActivity中的DLL保护代码正确集成

### 调试步骤

1. **启用详细日志**
   ```bash
   msbuild SC.Android.csproj /p:DllProtectionVerbose=true /verbosity:detailed
   ```

2. **手动测试DLL保护工具**
   ```bash
   cd Tools\DllProtectionTool\bin\Release
   DllProtectionTool.exe protect "源文件.dll" "目标文件.dll"
   DllProtectionTool.exe analyze "目标文件.dll"
   ```

3. **检查文件完整性**
   ```bash
   # 转换为受保护格式
   DllProtectionTool.exe protect original.dll protected.dll
   
   # 转换回普通格式
   DllProtectionTool.exe unprotect protected.dll restored.dll
   
   # 比较文件大小
   dir original.dll restored.dll
   ```

## 开发建议

### 开发阶段

- 使用Debug配置进行日常开发
- DLL保护会自动禁用，便于调试
- 可以正常使用断点和调试功能

### 测试阶段

- 使用Release配置测试DLL保护功能
- 验证Android应用能正确加载受保护的DLL
- 检查性能影响

### 发布阶段

- 确保使用Release配置
- 验证DLL保护已启用
- 测试应用在目标设备上的运行情况

## 配置选项参考

| 属性 | 默认值 | 说明 |
|------|--------|------|
| `EnableDllProtection` | `true` (Release), `false` (Debug) | 是否启用DLL保护 |
| `DllProtectionVerbose` | `true` | 是否显示详细日志 |
| `DllProtectionToolProject` | `Tools\DllProtectionTool\DllProtectionTool.csproj` | 保护工具项目路径 |
| `DllProtectionToolExe` | `Tools\DllProtectionTool\bin\Release\DllProtectionTool.exe` | 保护工具可执行文件路径 |

## 版本信息

- DLL保护格式版本: 1.0
- 支持的.NET Framework: 4.7.2+
- 支持的MSBuild版本: 15.0+
