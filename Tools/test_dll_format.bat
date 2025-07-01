@echo off
echo === DLL格式测试脚本 ===
echo.

REM 设置路径
set TOOL_DIR=%~dp0DllProtectionTool
set BIN_DIR=%TOOL_DIR%\bin\Debug
set TOOL_EXE=%BIN_DIR%\DllProtectionTool.exe
set TEST_DIR=%~dp0TestFiles

REM 创建测试目录
if not exist "%TEST_DIR%" mkdir "%TEST_DIR%"

echo 1. 编译DLL保护工具...
cd /d "%TOOL_DIR%"
msbuild DllProtectionTool.csproj /p:Configuration=Debug /p:Platform=AnyCPU /verbosity:minimal

if not exist "%TOOL_EXE%" (
    echo 错误：工具编译失败，找不到 %TOOL_EXE%
    pause
    exit /b 1
)

echo 工具编译成功！
echo.

echo 2. 查找测试用的DLL文件...
set SOURCE_DLL=
for %%f in (
    "..\ASurvivalcraft\bin\Debug\Survivalcraft.dll"
    "..\ASurvivalcraft\bin\Release\Survivalcraft.dll"
    "..\Survivalcraft\bin\Debug\Survivalcraft.dll"
    "..\Survivalcraft\bin\Release\Survivalcraft.dll"
) do (
    if exist "%%f" (
        set SOURCE_DLL=%%f
        goto :found_dll
    )
)

echo 警告：未找到Survivalcraft.dll，将创建一个测试文件
echo This is a test DLL file > "%TEST_DIR%\TestDll.dll"
set SOURCE_DLL=%TEST_DIR%\TestDll.dll

:found_dll
echo 使用DLL文件: %SOURCE_DLL%
echo.

echo 3. 测试文件格式分析...
"%TOOL_EXE%" analyze "%SOURCE_DLL%"
echo.

echo 4. 测试转换为受保护格式...
"%TOOL_EXE%" protect "%SOURCE_DLL%" "%TEST_DIR%\Protected.dll"
echo.

echo 5. 分析受保护文件...
"%TOOL_EXE%" analyze "%TEST_DIR%\Protected.dll"
echo.

echo 6. 测试转换回普通格式...
"%TOOL_EXE%" unprotect "%TEST_DIR%\Protected.dll" "%TEST_DIR%\Restored.dll"
echo.

echo 7. 比较文件大小...
for %%f in ("%SOURCE_DLL%") do set ORIGINAL_SIZE=%%~zf
for %%f in ("%TEST_DIR%\Protected.dll") do set PROTECTED_SIZE=%%~zf
for %%f in ("%TEST_DIR%\Restored.dll") do set RESTORED_SIZE=%%~zf

echo 原始文件大小: %ORIGINAL_SIZE% 字节
echo 受保护文件大小: %PROTECTED_SIZE% 字节
echo 恢复文件大小: %RESTORED_SIZE% 字节

if %ORIGINAL_SIZE%==%RESTORED_SIZE% (
    echo ✓ 文件大小一致，测试通过！
) else (
    echo ✗ 文件大小不一致，可能存在问题
)

echo.
echo 8. 测试完成，生成的文件位于: %TEST_DIR%
echo    - Protected.dll: 受保护格式的DLL
echo    - Restored.dll: 恢复的普通格式DLL
echo.

pause
