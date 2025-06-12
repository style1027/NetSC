# NewNetPlayScreen 重命名和创建房间功能实现

## 概述
完成了 MinimalNetPlayScreen 到 NewNetPlayScreen 的重命名，并实现了创建房间功能的世界选择界面。

## 1. 重命名操作

### 文件重命名
- **C# 文件**: `MinimalNetPlayScreen.cs` → `NewNetPlayScreen.cs`
- **XML 布局**: `MinimalNetPlayScreen.xml` → `NewNetPlayScreen.xml`
- **类名**: `MinimalNetPlayScreen` → `NewNetPlayScreen`

### 项目文件更新
- **ASurvivalcraft.csproj**: 更新了文件引用路径
- **Survivalcraft.csproj**: 更新了编译包含项

### 代码更新
```csharp
// 类名更新
public class NewNetPlayScreen : Screen

// 构造函数更新
public NewNetPlayScreen()

// XML 引用更新
XElement node = ContentManager.Get<XElement>("Screens/NewNetPlayScreen");
```

## 2. 创建房间功能实现

### 新增文件
1. **CreateRoomWorldSelectScreen.cs**: 世界选择界面逻辑
2. **CreateRoomWorldSelectScreen.xml**: 世界选择界面布局

### 功能特性

#### 世界列表显示
- **异步加载**: 使用 Task.Run 异步加载世界列表，避免界面卡顿
- **排序显示**: 按最后保存时间降序排列
- **世界信息**: 显示世界名称、游戏模式、环境行为、文件大小
- **版本兼容**: 显示不兼容版本的世界信息

#### 界面布局
```xml
<Screen xmlns="runtime-namespace:Game">
  <PanoramaWidget />
  <StackPanelWidget Direction="Horizontal">
    <CanvasWidget Style="{Widgets/TopBarContents}">
      <LabelWidget Name="TopBar.Label" Text="选择世界创建房间" />
    </CanvasWidget>
    <StackPanelWidget Direction="Vertical" HorizontalAlignment="Center">
      <ListPanelWidget Name="WorldsList" Direction="Vertical" ItemSize="56" />
      <StackPanelWidget Direction="Horizontal">
        <BevelledButtonWidget Name="CreateRoom" Text="创建房间" />
        <BevelledButtonWidget Name="NewWorld" Text="新建世界" />
        <BevelledButtonWidget Name="Properties" Text="世界属性" />
        <BevelledButtonWidget Name="Back" Text="返回" />
      </StackPanelWidget>
    </StackPanelWidget>
  </StackPanelWidget>
</Screen>
```

#### 按钮功能
- **创建房间**: 使用选中世界启动服务器
- **新建世界**: 跳转到新建世界界面
- **世界属性**: 查看/修改世界设置
- **返回**: 返回到网络游戏界面

### 核心功能实现

#### 世界选择逻辑
```csharp
private void CreateRoom(object item)
{
    var worldInfo = (WorldInfo)item;
    
    // 显示确认对话框
    var alertDialog = new AlertDialog(
        "创建房间", 
        $"是否使用世界 \"{worldInfo.WorldSettings.Name}\" 创建房间？\n\n服务器将在端口 {SettingsManager.ServerPort} 上运行",
        "创建", 
        "取消", 
        () => StartServer(worldInfo), 
        DialogsManager.HideAllDialogs
    );
    
    DialogsManager.ShowDialog(null, alertDialog);
}
```

#### 服务器启动逻辑
```csharp
private void StartServer(WorldInfo worldInfo)
{
    try
    {
        // 设置世界为服务器模式
        worldInfo.WorldSettings.RunServer = true;
        
        // 启动服务器
        if (CommonLib.StartServer())
        {
            // 跳转到游戏加载界面
            ScreensManager.SwitchScreen("GameLoading", worldInfo, null);
        }
        else
        {
            // 服务器启动失败处理
            DialogsManager.ShowDialog(this, new MessageDialog(
                "错误", 
                "创建房间失败：端口被占用或网络错误", 
                "确定", 
                null, 
                (txt) => {
                    CommonLib.Net.StopImmediate();
                    DialogsManager.HideAllDialogs();
                }
            ));
        }
    }
    catch (Exception ex)
    {
        Log.Error($"创建房间失败: {ex.Message}");
        // 错误处理...
    }
}
```

### 用户体验优化

#### 异步加载
- **加载对话框**: 显示"正在加载世界列表..."
- **后台处理**: 世界列表加载在后台线程进行
- **UI更新**: 使用 Dispatcher.Dispatch 在主线程更新界面

#### 状态管理
- **按钮状态**: 根据是否选中世界动态启用/禁用按钮
- **标题更新**: 动态显示世界数量
- **选择保持**: 重新加载时保持之前的选择

#### 错误处理
- **端口占用**: 提示端口被占用错误
- **网络错误**: 处理网络连接失败
- **异常捕获**: 完整的异常处理和日志记录

## 3. 界面流程

### 导航流程
```
主菜单 → 网络游戏(NewNetPlayScreen) → 创建房间 → 选择世界(CreateRoomWorldSelectScreen) → 游戏加载 → 游戏界面
```

### 按钮映射
| 原功能 | 新功能 | 目标界面 |
|--------|--------|----------|
| 连接 | 创建房间 | CreateRoomWorldSelectScreen |
| 刷新 | 添加房间 | 待实现 |
| 返回 | 刷新 | 当前界面 |
| - | 退出 | MainMenu |

## 4. 技术实现细节

### 异步编程
```csharp
// 异步加载世界列表
Task.Run(() =>
{
    var selectedItem = (WorldInfo)m_worldsListWidget.SelectedItem;
    WorldsManager.UpdateWorldsList();
    var worldInfos = new List<WorldInfo>(WorldsManager.WorldInfos);
    
    // 在主线程中更新UI
    Dispatcher.Dispatch(() =>
    {
        m_worldsListWidget.ClearItems();
        foreach (WorldInfo worldInfo in worldInfos)
        {
            m_worldsListWidget.AddItem(worldInfo);
        }
        DialogsManager.HideDialog(dialog);
    });
});
```

### 服务器集成
- **复用 PlayScreen 逻辑**: 使用与单人游戏相同的服务器启动机制
- **端口配置**: 使用 SettingsManager.ServerPort 配置
- **错误处理**: 完整的服务器启动失败处理

### 界面一致性
- **样式复用**: 使用与 PlayScreen 相同的界面样式
- **布局结构**: 保持与其他界面一致的布局结构
- **交互模式**: 双击选择，按钮确认的交互模式

## 5. 后续扩展

### 待实现功能
1. **添加房间**: 手动输入服务器地址
2. **服务器配置**: 端口、密码等高级设置
3. **房间管理**: 查看当前房间状态、踢出玩家等
4. **连接历史**: 记录最近连接的服务器

### 优化方向
1. **性能优化**: 世界列表缓存机制
2. **用户体验**: 添加加载进度条
3. **错误恢复**: 自动重试机制
4. **多语言**: 完整的本地化支持

这个实现提供了完整的创建房间功能，用户可以选择现有世界或创建新世界来启动多人游戏服务器，为后续的网络游戏功能奠定了基础。
