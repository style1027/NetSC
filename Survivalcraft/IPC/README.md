# IPC (Inter-Process Communication) 机制

## 概述

本项目实现了一套基于Named Pipes的双向IPC通信机制，专门为多维度进程管理设计。该机制支持：

- 双向异步通信
- 多客户端连接
- 结构化消息协议
- 请求-响应模式
- 维度管理集成
- 跨平台支持（Windows/Linux）

## 核心组件

### 1. 消息协议 (`IpcMessage.cs`)

```csharp
// 基本消息类型
public enum IpcCommandType
{
    Message,        // 普通消息
    Execute,        // 执行命令
    Shutdown,       // 关闭进程
    Heartbeat,      // 心跳检测
    DimensionCommand, // 维度管理
    PlayerDataSync, // 玩家数据同步
    WorldDataSync,  // 世界数据同步
    Error,          // 错误报告
    Response        // 响应消息
}

// 基本消息结构
public class IpcMessage
{
    public string MessageId { get; set; }
    public IpcCommandType Type { get; set; }
    public string Content { get; set; }
    public string? Data { get; set; }
    public string SenderId { get; set; }
    public string? ReceiverId { get; set; }
    public DateTime Timestamp { get; set; }
    public bool RequiresResponse { get; set; }
    public string? ResponseToMessageId { get; set; }
}
```

### 2. IPC服务器 (`IpcServer.cs`)

负责管理多个客户端连接，提供消息路由和广播功能。

```csharp
// 创建和启动服务器
var server = new IpcServer("MyPipeName");
await server.StartAsync();

// 处理客户端连接
server.ClientConnected += (clientId, client) => {
    Console.WriteLine($"客户端已连接: {clientId}");
};

// 处理消息
server.MessageReceived += async (clientId, message) => {
    Console.WriteLine($"收到消息: {message.Content}");
    
    // 发送回复
    var reply = new IpcMessage {
        Type = IpcCommandType.Message,
        Content = "已收到消息",
        SenderId = "Server"
    };
    await server.SendMessageAsync(clientId, reply);
};
```

### 3. IPC客户端 (`IpcClient.cs`)

用于连接到IPC服务器，支持发送消息和接收响应。

```csharp
// 创建和连接客户端
var client = new IpcClient("MyPipeName_Client_0", "MyClientId");
await client.ConnectAsync();

// 发送消息
var message = new IpcMessage {
    Type = IpcCommandType.Message,
    Content = "Hello Server!",
    SenderId = "MyClientId"
};
await client.SendMessageAsync(message);

// 发送请求并等待响应
var request = new IpcMessage {
    Type = IpcCommandType.Execute,
    Content = "ProcessData",
    RequiresResponse = true
};
var response = await client.SendRequestAsync(request, 5000);
```

### 4. 维度管理器 (`DimensionManager.cs`)

集成了IPC机制的维度管理器，支持多维度进程通信。

```csharp
// 初始化维度管理器
var dimensionManager = DimensionManager.Instance;
await dimensionManager.InitializeAsync();

// 创建维度
await dimensionManager.CreateDimensionAsync("dimension1", "测试维度");

// 向维度发送消息
var message = IpcHelper.CreateDimensionMessage(
    "MainProcess", 
    DimensionOperation.Query, 
    "dimension1"
);
await dimensionManager.SendMessageToDimensionAsync("dimension1", message);
```

## 使用示例

### 基本服务器-客户端通信

```csharp
// 服务器端
var server = new IpcServer("TestPipe");
server.MessageReceived += async (clientId, message) => {
    Console.WriteLine($"收到: {message.Content}");
    var reply = message.CreateResponse("处理完成");
    await server.SendMessageAsync(clientId, reply);
};
await server.StartAsync();

// 客户端
var client = new IpcClient("TestPipe_Client_0");
await client.ConnectAsync();
await client.SendMessageAsync(new IpcMessage {
    Type = IpcCommandType.Message,
    Content = "Hello World!"
});
```

### 维度管理示例

```csharp
// 初始化维度管理器
var dm = DimensionManager.Instance;
await dm.InitializeAsync();

// 监听维度事件
dm.DimensionCreated += (id, process) => {
    Console.WriteLine($"维度已创建: {id}");
};

// 创建新维度
await dm.CreateDimensionAsync("world1", "主世界");

// 向维度发送数据同步消息
var syncMessage = IpcHelper.CreateWorldDataMessage(
    "MainServer", 
    "world1", 
    "ChunkUpdate", 
    "0,0"
);
await dm.SendMessageToDimensionAsync("world1", syncMessage);
```

## 最佳实践

### 1. 错误处理

```csharp
try {
    await client.SendMessageAsync(message);
} catch (Exception ex) {
    var errorMsg = IpcHelper.CreateErrorMessage("ClientId", ex);
    // 记录错误或发送错误报告
}
```

### 2. 资源管理

```csharp
// 使用using语句确保资源释放
using var server = new IpcServer("PipeName");
using var client = new IpcClient("PipeName_Client_0");

// 或者手动释放
try {
    // 使用IPC对象
} finally {
    server?.Dispose();
    client?.Dispose();
}
```

### 3. 消息验证

```csharp
server.MessageReceived += async (clientId, message) => {
    if (!IpcHelper.ValidateMessage(message)) {
        Console.WriteLine("收到无效消息");
        return;
    }
    
    // 处理有效消息
};
```

### 4. 超时处理

```csharp
// 连接超时
await client.ConnectAsync(timeoutMs: 10000);

// 请求超时
var response = await client.SendRequestAsync(request, timeoutMs: 5000);
if (response == null) {
    Console.WriteLine("请求超时");
}
```

## 配置选项

### 管道命名

```csharp
// 使用辅助方法生成管道名称
string pipeName = IpcHelper.GeneratePipeName("MyApp", "Dimension1");
// 结果: "SurvivalCraft_IPC_MyApp_Dimension1"
```

### 消息大小限制

- 最大消息大小: 1MB
- 消息头部大小: 4字节
- 支持的编码: UTF-8

## 故障排除

### 常见问题

1. **连接失败**
   - 检查管道名称是否正确
   - 确保服务器已启动
   - 验证权限设置

2. **消息丢失**
   - 检查网络连接状态
   - 验证消息大小是否超限
   - 确认消息格式正确

3. **性能问题**
   - 避免发送过大的消息
   - 使用异步方法
   - 合理设置超时时间

### 调试技巧

```csharp
// 启用详细日志
Log.Information("IPC消息发送: " + message.ToJson());

// 监控连接状态
client.Connected += () => Log.Information("客户端已连接");
client.Disconnected += () => Log.Information("客户端已断开");
```

## 扩展功能

### 自定义消息类型

```csharp
public class CustomMessage : IpcMessage
{
    public string CustomData { get; set; }
    
    public CustomMessage()
    {
        Type = IpcCommandType.Execute; // 或自定义类型
    }
}
```

### 消息中间件

```csharp
// 可以在消息处理前后添加中间件逻辑
server.MessageReceived += async (clientId, message) => {
    // 前置处理
    LogMessage(message);
    ValidateMessage(message);
    
    // 业务处理
    await ProcessMessage(message);
    
    // 后置处理
    UpdateStatistics();
};
```

## 性能考虑

- Named Pipes在本地通信中性能优异
- 异步操作避免阻塞主线程
- 消息池化可以减少GC压力
- 批量发送可以提高吞吐量

## 安全注意事项

- 验证消息来源
- 限制消息大小和频率
- 使用安全的序列化方法
- 定期清理过期连接
