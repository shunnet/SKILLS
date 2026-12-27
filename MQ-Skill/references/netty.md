## 5. Netty — 高性能 TCP 框架

> NuGet: `dotnet add package Snet.Netty -v 26.357.1`
> 两种操作类：`NettyClientOperate`（客户端，继承 MqAbstract）/ `NettyServiceOperate`（服务端）
> **注意：Netty 支持 SSL 加密（SslFilePath/SslFilePassword）**

### 5.1 Netty Client

```csharp
using Snet.Netty.client;

var config = new NettyClientData.Basics
{
    SN = "my-netty",
    IpAddress = "127.0.0.1",
    Port = 6688,
    // SSL（如需要）：
    // SslFilePath = "server.pfx",
    // SslFilePassword = "password",
    TaskNumber = 5,        // 并发消费任务数
};
using var client = await NettyClientOperate.InstanceAsync(config);
await client.OnAsync();

// 生产
await client.ProduceAsync("cmd", new byte[] { 0x01, 0x03, 0x00, 0x00 });

// 消费
client.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    Console.WriteLine($"收到: {e.GetSource<string>()}");
    await Task.CompletedTask;
};
await client.ConsumeAsync("cmd");

Console.ReadKey();
await client.OffAsync();
```

### 5.2 Netty Service（服务端）

```csharp
using Snet.Netty.service;

var config = new NettyServiceData.Basics
{
    Port = 6688,
    // SslFilePath / SslFilePassword（如需要 SSL）
};
using (var service = await NettyServiceOperate.InstanceAsync(config))
{
    await service.OnAsync();
    // TCP 服务端已启动

    byte[] bytes = System.Text.Encoding.UTF8.GetBytes("hello");

    // 定向发送给指定客户端（"IP:Port" 标识，不存在则报"终端不存在"）
    await service.SendAsync(bytes, new[] { "192.168.1.50:5000" });
    // IpPort 传 null 则群发全部已连接客户端
    await service.SendAsync(bytes);

    // 带主题的消息重载（内部组织 JSON {T,C} 发送）
    await service.SendAsync("factory/line1", "hello", new[] { "192.168.1.50:5000" });
}
```

> **注意：** `NettyServiceOperate` 继承 `CoreUnify`（非 MqAbstract），没有 `Produce/Consume`（IMq 生产/消费），但提供 `SendAsync(byte[] Data, string[]? IpPort = null)` 定向/群发与 `SendAsync(string Topic, string Content, string[]? IpPort)` 带主题重载。

### 5.3 Netty 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `IpAddress` / `Port` | `string` / `int` | `"127.0.0.1"` / `6688` | 服务端地址 |
| `SslFilePath` | `string?` | `null` | SSL 证书路径 |
| `SslFilePassword` | `string?` | `null` | SSL 证书密码 |
| `TaskNumber` | `int` | `5` | 并发消费任务数 |

---

> **当前源码晚于 26.357.1。** 客户端在收包时记录订阅版本。退订再订阅同名主题，先前积压的帧不会进入新回调。接收队列满时通过信息事件报告，监控该事件并排查慢处理器。通道关闭会清除客户端连接和服务端路由，重连后重新订阅。
