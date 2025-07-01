@echo off
setlocal enabledelayedexpansion

echo ========================================
echo SC.Android 构建流程测试
echo ========================================
echo.

REM 设置路径
set PROJECT_ROOT=%~dp0..
set SC_ANDROID_PROJECT=%PROJECT_ROOT%\SC.Android\SC.Android.csproj
set HOTUPDATE_DIR=%PROJECT_ROOT%\SC.Android\Assets\HotUpdate
set TOOL_EXE=%PROJECT_ROOT%\Tools\DllProtectionTool\bin\Release\DllProtectionTool.exe

echo 项目根目录: %PROJECT_ROOT%
echo SC.Android项目: %SC_ANDROID_PROJECT%
echo HotUpdate目录: %HOTUPDATE_DIR%
echo.

REM 检查项目文件是否存在
if not exist "%SC_ANDROID_PROJECT%" (
    echo 错误：找不到SC.Android项目文件
    echo 路径: %SC_ANDROID_PROJECT%
    pause
    exit /b 1
)

echo ========================================
echo 1. 测试Debug构建（应该禁用DLL保护）
echo ========================================

echo 清理之前的输出...
msbuild "%SC_ANDROID_PROJECT%" /t:Clean /p:Configuration=Debug /verbosity:minimal

echo.
echo 开始Debug构建...
msbuild "%SC_ANDROID_PROJECT%" /p:Configuration=Debug /verbosity:normal

if %ERRORLEVEL% neq 0 (
    echo 错误：Debug构建失败
    pause
    exit /b 1
)

echo.
echo 检查Debug构建结果...
if exist "%HOTUPDATE_DIR%\Survivalcraft.dll" (
    echo ✓ 找到HotUpdate DLL文件
    
    REM 检查是否为受保护格式
    if exist "%TOOL_EXE%" (
        echo 分析DLL格式...
        "%TOOL_EXE%" analyze "%HOTUPDATE_DIR%\Survivalcraft.dll"
    ) else (
        echo 注意：DLL保护工具尚未编译，无法分析格式
    )
) else (
    echo ✗ 未找到HotUpdate DLL文件
)

echo.
echo ========================================
echo 2. 测试Release构建（应该启用DLL保护）
echo ========================================

echo 清理之前的输出...
msbuild "%SC_ANDROID_PROJECT%" /t:Clean /p:Configuration=Release /verbosity:minimal

echo.
echo 开始Release构建...
msbuild "%SC_ANDROID_PROJECT%" /p:Configuration=Release /verbosity:normal

if %ERRORLEVEL% neq 0 (
    echo 错误：Release构建失败
    pause
    exit /b 1
)

echo.
echo 检查Release构建结果...
if exist "%HOTUPDATE_DIR%\Survivalcraft.dll" (
    echo ✓ 找到HotUpdate DLL文件
    
    REM 检查是否为受保护格式
    if exist "%TOOL_EXE%" (
        echo 分析DLL格式...
        "%TOOL_EXE%" analyze "%HOTUPDATE_DIR%\Survivalcraft.dll"
    ) else (
        echo 注意：DLL保护工具尚未编译，无法分析格式
    )
) else (
    echo ✗ 未找到HotUpdate DLL文件
)

echo.
echo ========================================
echo 3. 测试强制启用保护的Debug构建
echo ========================================

echo 清理之前的输出...
msbuild "%SC_ANDROID_PROJECT%" /t:Clean /p:Configuration=Debug /verbosity:minimal

echo.
echo 开始强制启用保护的Debug构建...
msbuild "%SC_ANDROID_PROJECT%" /p:Configuration=Debug /p:EnableDllProtection=true /verbosity:normal

if %ERRORLEVEL% neq 0 (
    echo 错误：强制启用保护的Debug构建失败
    pause
    exit /b 1
)

echo.
echo 检查强制启用保护的Debug构建结果...
if exist "%HOTUPDATE_DIR%\Survivalcraft.dll" (
    echo ✓ 找到HotUpdate DLL文件
    
    REM 检查是否为受保护格式
    if exist "%TOOL_EXE%" (
        echo 分析DLL格式...
        "%TOOL_EXE%" analyze "%HOTUPDATE_DIR%\Survivalcraft.dll"
    ) else (
        echo 注意：DLL保护工具尚未编译，无法分析格式
    )
) else (
    echo ✗ 未找到HotUpdate DLL文件
)

echo.
echo ========================================
echo 4. 文件大小比较
echo ========================================

if exist "%HOTUPDATE_DIR%\Survivalcraft.dll" (
    for %%f in ("%HOTUPDATE_DIR%\Survivalcraft.dll") do set DLL_SIZE=%%~zf
    echo 当前HotUpdate DLL大小: !DLL_SIZE! 字节
    
    REM 查找原始DLL进行比较
    set ORIGINAL_DLL=
    for %%f in (
        "%PROJECT_ROOT%\ASurvivalcraft\bin\Debug\Survivalcraft.dll"
        "%PROJECT_ROOT%\ASurvivalcraft\bin\Release\Survivalcraft.dll"
    ) do (
        if exist "%%f" (
            set ORIGINAL_DLL=%%f
            goto :found_original
        )
    )
    
    :found_original
    if defined ORIGINAL_DLL (
        for %%f in ("!ORIGINAL_DLL!") do set ORIGINAL_SIZE=%%~zf
        echo 原始DLL大小: !ORIGINAL_SIZE! 字节
        echo 原始DLL路径: !ORIGINAL_DLL!
        
        if !DLL_SIZE! gtr !ORIGINAL_SIZE! (
            set /a SIZE_DIFF=!DLL_SIZE! - !ORIGINAL_SIZE!
            echo 受保护DLL比原始DLL大 !SIZE_DIFF! 字节 ^(+20字节头部^)
        ) else if !DLL_SIZE! equ !ORIGINAL_SIZE! (
            echo 文件大小相同，可能未启用保护
        ) else (
            echo 异常：受保护DLL比原始DLL小
        )
    ) else (
        echo 未找到原始DLL文件进行比较
    )
) else (
    echo 未找到HotUpdate DLL文件
)

echo.
echo ========================================
echo 测试完成
echo ========================================

echo.
echo 总结：
echo - Debug构建应该禁用DLL保护（文件大小相同）
echo - Release构建应该启用DLL保护（文件大小+20字节）
echo - 强制启用保护应该生成受保护格式（文件大小+20字节）
echo.

if exist "%TOOL_EXE%" (
    echo DLL保护工具可用，可以进行格式分析
) else (
    echo 注意：DLL保护工具尚未编译，建议先编译工具：
    echo   cd Tools\DllProtectionTool
    echo   msbuild DllProtectionTool.csproj /p:Configuration=Release
)

echo.
pause
