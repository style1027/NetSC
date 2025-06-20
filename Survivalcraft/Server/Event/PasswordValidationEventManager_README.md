# 密码验证事件管理器 (PasswordValidationEventManager)

## 概述

`PasswordValidationEventManager` 是一个自定义密码验证接口系统，允许开发者实现自定义的密码验证逻辑，而不需要修改核心的连接请求处理代码。

## 设计模式

该系统遵循与其他服务端事件管理器相同的设计模式（如 `BanEventManager`、`ExplodeEventManager` 等）：

1. **接口定义**: `IPasswordValidationEventHandle` 定义了密码验证处理器需要实现的方法
2. **事件管理器**: `PasswordValidationEventManager` 管理所有注册的密码验证处理器
3. **优先级系统**: 支持通过 `FirstLevel` 属性设置处理器优先级（数值越小优先级越高）

## 接口说明

### IPasswordValidationEventHandle

```csharp
public interface IPasswordValidationEventHandle
{
    byte FirstLevel { get; }
    bool ValidatePassword(string inputPassword, string serverPassword, bool useExternalPassword, 
        string nickname, string communityAccountId, string ipAddress, NetNode netNode, Client client, 
        out string errorMessage);
}
```

#### 参数说明

- `inputPassword`: 用户输入的密码
- `serverPassword`: 服务器设置的密码
- `useExternalPassword`: 是否使用外部密码验证
- `nickname`: 用户昵称
- `communityAccountId`: 社区账户ID
- `ipAddress`: 客户端IP地址
- `netNode`: 网络节点
- `client`: 客户端信息
- `errorMessage`: 输出参数，自定义错误消息

#### 返回值

- `true`: 验证通过
- `false`: 验证失败（需要设置 errorMessage）

## 使用方法

### 1. 创建自定义验证插件

```csharp
public class MyPasswordPlugin : ServerPlugin, IPasswordValidationEventHandle
{
    public byte FirstLevel => 0; // 优先级

    public bool ValidatePassword(string inputPassword, string serverPassword, bool useExternalPassword,
        string nickname, string communityAccountId, string ipAddress, NetNode netNode, Client client,
        out string errorMessage)
    {
        errorMessage = string.Empty;
        
        // 实现自定义验证逻辑
        if (nickname == "admin" && inputPassword == "admin123")
        {
            return true; // 管理员特殊密码
        }
        
        // 其他验证逻辑...
        
        return false; // 让默认验证处理
    }

    public override void Initialize()
    {
        PasswordValidationEventManager.AddObject(this);
    }

    public override void Dispose()
    {
        PasswordValidationEventManager.RemoveObject(this);
        base.Dispose();
    }
}
```

### 2. 注册处理器

在插件的 `Initialize()` 方法中注册：

```csharp
PasswordValidationEventManager.AddObject(this);
```

### 3. 卸载处理器

在插件的 `Dispose()` 方法中移除：

```csharp
PasswordValidationEventManager.RemoveObject(this);
```

## 验证流程

1. 当用户尝试连接服务器时，系统会按优先级顺序调用所有注册的密码验证处理器
2. 如果任何一个处理器返回 `false` 并设置了错误消息，验证失败
3. 如果所有处理器都返回 `true`，验证通过
4. 如果没有注册任何处理器，使用默认的密码验证逻辑

## 示例场景

### 1. VIP用户免密码

```csharp
var vipUsers = new List<string> { "admin", "moderator", "vip" };
if (vipUsers.Contains(nickname?.ToLower()))
{
    return true; // VIP用户免密码
}
```

### 2. IP白名单

```csharp
var whitelistIPs = new List<string> { "127.0.0.1", "192.168.1.100" };
if (whitelistIPs.Contains(ipAddress))
{
    return true; // 白名单IP免密码
}
```

### 3. 多密码支持

```csharp
var validPasswords = new List<string> { serverPassword, "admin123", "guest" };
if (validPasswords.Contains(inputPassword))
{
    return true; // 支持多个有效密码
}
```

### 4. 时间段限制

```csharp
var currentHour = DateTime.Now.Hour;
if (currentHour >= 22 || currentHour <= 6)
{
    errorMessage = "服务器在夜间时段(22:00-06:00)暂停开放";
    return false;
}
```

### 5. 密码尝试次数限制

```csharp
// 实现密码尝试次数限制逻辑
if (attemptCount[key] >= maxAttempts)
{
    errorMessage = "密码尝试次数过多，请稍后重试";
    return false;
}
```

## 注意事项

1. **优先级**: 数值越小优先级越高，建议为不同类型的验证器设置不同的优先级
2. **异常处理**: 系统会自动捕获验证器中的异常，不会影响其他验证器的执行
3. **性能**: 避免在验证方法中执行耗时操作，以免影响连接性能
4. **线程安全**: 验证方法可能在多线程环境中被调用，注意线程安全
5. **日志记录**: 建议在验证方法中添加适当的日志记录，便于调试和监控

## 集成位置

该接口已集成到 `ConnectionRequestPackage.AcceptAclient` 方法中的密码验证逻辑中，位置在第213-235行。

## 兼容性

- 该系统仅在服务端（`#if NOGUI`）环境中可用
- 与现有的密码验证逻辑完全兼容
- 不会影响客户端的连接流程
