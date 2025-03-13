# Dotnet 迁移文档

## 迁移说明

1. 原先项目存在的问题

    - SC 联机项目之前使用 .NET framework 开发, C# 语言版本也较低，不能使用部分先进的语法糖;
    - 依赖 Visual Studio 安装和下载依赖, 部分可以通过 NuGet 包管理的依赖也被反编译并保留在项目中;
    - 其中 Android 项目使用的 Xamarin 技术微软官方已不再维护, 最高支持的安卓版本是 Android API 34, 不利于后期的维护;
    - 项目中存在大量内容相同的源代码文件, 部分使用 Link 的方式进行管理, 不方便管理和维护;
    - 项目文件编码和风格不统一，存在 UFT-8 和 GBK 混用, TAB 缩进和空格缩进混用的情况;
    - Content.scpak 资源打包时机不合理, 不应当依赖 Configuration 配置进行打包;

2. 本次迁移做了哪些事情

    - 整体上，将项目往 dotnet 迁移，项目使用 SDK 样式重构，升级了 C# 的语言版本;
    - 删除了大量冗余文件，内容相同的源文件都通过 Link 共享代码;
    - 除了本地 Native 的 dll 依赖 (主要是 openal32.dll)，大部分的托管 dll 文件依赖使用 NuGet 软件包替代并进行管理;
    - Content.scapk 打包通过 Target 进行管理，并且只有声明了才会运行打包的 Target;
    - 统一了大部分的编码和缩进的问题，可以某些角落还存在部分缩进风格不统一的情况;

## Content.scpak 打包

这里为什么要重点说明 Content.scpak 打包的改动呢，因为 Content 打包的逻辑变动较大，我希望在这里集中进行说明。

1. 打包的核心逻辑是通过 Target 进行打包，该 Target 是这个解决方案共享的 Target (在 Directory.Build.targets 中定义)
   ，它只在项目文件中声明了特定的属性时，才会运行。 核心逻辑是检测 Content.scpak 是否存在，如果不存在则直接打包，如果存在，
   则需要检查代码仓库的状态，如果上一次提交有改动 Content 文件夹，或者当前工作目录的仓库状态发生了变化，则进行重新打包，
   具体的代码如下。

   ```xml
    <Project>
        <!-- 检查是否定义了 UsePackResourceTarget 属性 -->
        <PropertyGroup>
            <UsePackResourceTarget Condition="'$(UsePackResourceTarget)' == ''">false</UsePackResourceTarget>
        </PropertyGroup>

        <!-- 只有当 UsePackResourceTarget 为 true 时才导入目标 -->
        <Target Name="PackResource" Condition="'$(UsePackResourceTarget)' == 'true'">
            <!-- 定义 Content 目录和 Content.scpak 文件路径 -->
            <PropertyGroup>
                <ProjectDir>$(MSBuildProjectDirectory)\</ProjectDir>
                <ContentDir>$(ProjectDir)..\Content\</ContentDir>
                <ContentScpakPath>$(ProjectDir)\Content.scpak</ContentScpakPath>
                <GitDiffCommand>git --no-pager diff --name-only HEAD -- $(ContentDir)</GitDiffCommand>
                <GitStatusCommand>git --no-pager status --porcelain -- $(ContentDir)</GitStatusCommand>
            </PropertyGroup>

            <!-- 检查 Content.scpak 文件是否存在 -->
            <Exec Command="if not exist &quot;$(ContentScpakPath)&quot; (exit /b 0) else (exit /b 1)" IgnoreExitCode="true">
                <Output TaskParameter="ExitCode" PropertyName="FileExists"/>
            </Exec>

            <!-- 如果文件不存在，则直接打包 -->
            <ItemGroup>
                <ShouldPack Include="true" Condition="'$(FileExists)' == '0'"/>
            </ItemGroup>

            <Message Text="Content.scpak does not exist, preparing to pack." Condition="'$(FileExists)' == '0'" Importance="high"/>

            <!-- 如果文件存在，则检查是否有改动 -->
            <PropertyGroup Condition="'$(FileExists)' != '0'">
                <HasChanges>false</HasChanges>
            </PropertyGroup>

            <!-- 使用 git diff 检查自上次提交以来的改动 -->
            <Exec Command="$(GitDiffCommand)" ConsoleToMSBuild="true" IgnoreExitCode="true" Condition="'$(FileExists)' != '0'">
                <Output TaskParameter="ConsoleOutput" PropertyName="GitDiffOutput"/>
            </Exec>

            <!-- 更新 HasChanges 属性 -->
            <PropertyGroup Condition="'$(FileExists)' != '0' AND '$(GitDiffOutput)' != ''">
                <HasChanges>true</HasChanges>
            </PropertyGroup>

            <!-- 使用 git status 检查当前工作目录的状态 -->
            <Exec Command="$(GitStatusCommand)" ConsoleToMSBuild="true" IgnoreExitCode="true" Condition="'$(FileExists)' != '0' AND '$(HasChanges)' == 'false'">
                <Output TaskParameter="ConsoleOutput" PropertyName="GitStatusOutput"/>
            </Exec>

            <!-- 更新 HasChanges 属性 -->
            <PropertyGroup Condition="'$(FileExists)' != '0' AND '$(GitStatusOutput)' != ''">
                <HasChanges>true</HasChanges>
            </PropertyGroup>

            <!-- 输出调试信息 -->
            <Message Text="Git Diff Output: $(GitDiffOutput)" Importance="high" Condition="'$(FileExists)' != '0'"/>
            <Message Text="Git Status Output: $(GitStatusOutput)" Importance="high" Condition="'$(FileExists)' != '0'"/>
            <Message Text="Content directory has changes: $(HasChanges)" Importance="high" Condition="'$(FileExists)' != '0'"/>

            <!-- 条件执行打包操作 -->
            <ItemGroup Condition="'$(FileExists)' != '0'">
                <ShouldPack Include="true" Condition="'$(HasChanges)' == 'true'"/>
            </ItemGroup>

            <Message Text="No changes detected in Content directory, skipping packing." Condition="'$(HasChanges)' != 'true' AND '$(FileExists)' != '0'" Importance="high"/>

            <!-- 执行打包操作 -->
            <Exec Command="cd $(ContentDir) &amp;&amp; $(ProjectDir)..\zip.exe -qr9 $(ProjectDir)\Content.zip *" Condition="'@(ShouldPack)' == 'true'"/>
            <Exec Command="cd $(ProjectDir) &amp;&amp; $(ProjectDir)..\scpack.exe" Condition="'@(ShouldPack)' == 'true'"/>
        </Target>

    </Project>
   ```

2. 声明需要打包资源，如果需要打包资源，需要在项目文件中声明需要打包资源，并且将初始 Target 设置为 PackResource, 示例代码如下

   ```xml
   <!--设置初始目标为 PackResource-->
   <Project Sdk="Microsoft.NET.Sdk" InitialTargets="PackResource">
       <PropertyGroup>
           <AssemblyName>Survivalcraft</AssemblyName>
           <GenerateAssemblyInfo>False</GenerateAssemblyInfo>
           <TargetFramework>net472</TargetFramework>
           <OutputType>Exe</OutputType>
           <UseWindowsForms>true</UseWindowsForms>
           <ApplicationIcon>icon.ico</ApplicationIcon>
           <Configurations>Debug;Release;DESKTOP;SERVER;ANDROID</Configurations>
           <Platforms>AnyCPU</Platforms>
       </PropertyGroup>

       <PropertyGroup>
           <LangVersion>12.0</LangVersion>
           <AllowUnsafeBlocks>True</AllowUnsafeBlocks>
       </PropertyGroup>

       <!--声明需要打包资源-->
       <PropertyGroup>
           <UsePackResourceTarget>true</UsePackResourceTarget>
       </PropertyGroup>

   </Project>
   ```

3. 资源目录的变更，现在 Content 目录从 Survivalcraft 目录移动到解决方案根目录，所有项目共享资源目录，如果需要打包资源，
   则需要包含打包资源的 Target 并声明需要打包。

## 如何编译项目

由于迁移到 dotnet, 原先的构建工具链不再适用，需要重新配置编译的环境，具体步骤如下。

1. 安装 dotnet SDK, 推荐安装 dotnet9, 当前 Android 项目使用的是 dotnet9, 下载链接: [下载 Dotnet 9](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)
2. 安装工作负载，dotnet SDK, 如果使用 Visual Studio 进行开发，会发现在安装 VS 时就会让用户选择工作负载，此时下载的工作负载包含量了大量工具包，其中有些我们现在根本用不上，
   但是却会占用大量的磁盘空间，通过 dotnet SDK 安装工作负载可以按需安装，可以节省大量的磁盘空间（VS 安装的工作负载 dotnet SDK 并不能复用，如果想清理 VS 自动安装的 工作负载，
   需要在 VS 的安装程序中进行修改），安装工作负载的操作如下：

   ```bash
   # 首先打开终端，cmd 或者 powershell, 然后执行下面的命令查看 SDK 支持的工作负载
   dotent workload search
   # 你应该会看到 SDK 支持的工作负载，我们需要安装 android 工作负载，因此应当执行
   dotnet workload install android
   ```
3. 安装 Android SDK，如果需要作迁移的话，你的系统中应该已经存在可以使用的 SDK 了，如果你能找到的话，直接看第四步，当前项目使用的 Android API 版本是 35，因此，
   我们需要安装 35 版本的 SDK，可以通过 VS 或者 Rider 自带的 SDK 管理工具进行下载。

4. 如果只需要在 IDE 中构建运行程序，设置 Android SDK 环境变量是可选的，但是如果需要在终端中编译程序，需要设置 SDK 环境变量，我们需要找到 SDK 所在的目录，然后
   使用 `Win + s` 打开搜索，输入 `env`, 点击 `编辑系统环境变量`, 点击 `环境变量`, 点击 `新建`, 变量名输入 `ANDROID_SDK_ROOT`, 点击 `浏览目录` 导航到
   SDK 目录，点击确定，最后保存所有设置。环境变量在 IDE 重启之后才会有效，因此，如果编辑完环境变量，需要重启 VS (或者 Rider)。

5. 现在你应该可以正常编译了，项目有多个编译配置可选，它们的作用各不相同，具体来说： Debug 默认会编译所有项目，DESKTOP 只会编译桌面端，SERVER 只会编译服务端，
   ANDROID 只会编译安卓端。
