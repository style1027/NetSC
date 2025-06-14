# FRP资源文件说明

## 需要添加的文件

请将以下文件放置在此目录中：

### frpc.exe
- **文件名**: `frpc.exe`
- **来源**: [FRP官方发布页面](https://github.com/fatedier/frp/releases)
- **版本**: 建议使用最新稳定版本
- **架构**: Windows x64
- **大小**: 约 10-15 MB

### 下载步骤

1. 访问 https://github.com/fatedier/frp/releases
2. 下载最新版本的 `frp_x.x.x_windows_amd64.zip`
3. 解压缩文件
4. 将 `frpc.exe` 复制到此目录
5. 重新构建项目

### 项目配置

文件添加后，需要在 `Survivalcraft.csproj` 中添加以下配置：

```xml
<ItemGroup>
  <EmbeddedResource Include="Resources\frpc.exe" />
</ItemGroup>
```

### 验证

添加文件后，可以通过以下方式验证：

1. 构建项目
2. 运行游戏
3. 尝试创建公开房间
4. 检查日志中是否有 "FRPC已提取到: ..." 的信息

### 注意事项

- frpc.exe 可能会被杀毒软件误报，需要添加到白名单
- 文件大小较大，会增加最终程序的体积
- 首次运行时会自动提取到临时目录
- 程序退出时会自动清理临时文件
