## 1. MQTT — 最常用的轻量消息协议

> NuGet: `dotnet add package Snet.Mqtt -v 26.357.1`
> 三种操作类：`MqttClientOperate`（连接外部 Broker，继承 MqAbstract）/ `MqttServiceOperate`（内置 Broker）/ `MqttWebSocketServiceOperate`（浏览器 WebSocket）

### 1.1 MQTT Client（连接外部 Broker）

```csharp
using Snet.Mqtt.client;
using MQTTnet.Protocol;   // MqttQualityOfServiceLevel 枚举所在命名空间
using Snet.Model.@enum;  // ResponseType 枚举

var config = new MqttClientData.Basics
{
    SN = "my-mqtt",              // 重要：用于 ISns 匹配
    IpAddress = "127.0.0.1",     // ← 属性名是 IpAddress，不是 Ip！
    Port = 1883,                  // 库默认 6688，需改标准端口
    UserName = "admin",           // 默认 "shunnet"
    Password = "password",        // 默认 "shunnet"
    ClientID = null,              // 客户端ID，null 则自动生成随机
    MessageExpirationTime = 86400000,  // 消息过期时间(ms)，默认 24h
    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce, // ⚠️ 该值仅用于遗嘱(Will)消息；IMq 生产/消费固定 QoS0（ProduceAsync→PublishAsync 硬编码 QoSLevel 默认 0）
    ResponseType = ResponseType.Content,  // Content/Bytes/ContentWithTopic
};
using var mq = await MqttClientOperate.InstanceAsync(config);
await mq.OnAsync();

// 生产（字符串）
await mq.ProduceAsync("topic/hello", "hello world");

// 生产（字节）
await mq.ProduceAsync("topic/hello", new byte[] { 0x01, 0x02, 0x03 });

// 消费（异步事件）
mq.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    string content = e.GetSource<string>();
    Console.WriteLine($"收到: {content}");
    await Task.CompletedTask;
};
await mq.ConsumeAsync("topic/hello");

Console.ReadKey();
await mq.OffAsync();
```

### 1.2 MQTT Service（内置 Broker — 无需外部 MQTT 服务器）

```csharp
using Snet.Mqtt.service;

var config = new MqttServiceData.Basics
{
    Port = 6688,          // 监听端口
    MaxNumber = 10000,    // TCP 连接积压数（backlog，非客户端数量上限）
};
using (var mqttService = await MqttServiceOperate.InstanceAsync(config))
{
    await mqttService.OnAsync();
    // 内置 MQTT Broker 已启动，客户端可连接 mqtt://127.0.0.1:6688
}
```

> **注意：** `MqttServiceOperate` 继承 `CoreUnify`（非 MqAbstract），只有 `On/Off/GetStatus`，**没有** `Produce/Consume`——它是 Broker 服务端，不是客户端。

### 1.3 MQTT WebSocket Service（浏览器 WebSocket 连接）

```csharp
using Snet.Mqtt.service.websocket;

var config = new MqttWebSocketServiceData.Basics
{
    Port = 6688,          // MQTT 端口
    WsPort = 8866,        // WebSocket 端口
};
using (var wsService = await MqttWebSocketServiceOperate.InstanceAsync(config))
{
    await wsService.OnAsync();
    // 浏览器连接地址: ws://127.0.0.1:8866/shun（Uri 默认 "shun"）
}
```

> **📌 WebSocket 连接路径：** `MqttWebSocketServiceData.Basics.Uri` 默认 `"shun"`，浏览器必须连 `ws://{IpAddress}:{WsPort}/{Uri}`（如 `ws://127.0.0.1:8866/shun`），连根路径会 404。
> 当前源码中 WebSocket 代理按实例配置认证和端口。为每个实例分配不同的 TCP 和 WebSocket 端口，两个端口均成功绑定后才算启动成功。

### 1.4 MQTT 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `SN` | `string` | 随机 GUID | 实例标识（ISns 匹配用） |
| `IpAddress` | `string` | `"127.0.0.1"` | Broker 地址 |
| `Port` | `int` | `6688` | Broker 端口（标准 1883） |
| `UserName` / `Password` | `string?` | `"shunnet"` | 认证凭据 |
| `ClientID` | `string?` | `null` | 客户端 ID（null 自动生成） |
| `MessageExpirationTime` | `int` | `86400000` | 消息过期(ms) |
| `QualityOfServiceLevel` | `MqttQualityOfServiceLevel` | `AtMostOnce` | ⚠️ 仅用于**遗嘱(Will)消息** QoS；IMq 生产/消费固定 QoS0（源码硬编码），设 QoS2 对收发无效果 |
| `ResponseType` | `ResponseType` | `Content` | 消费数据格式 |

> **需要 QoS1/2 的订阅？** IMq 的 `ConsumeAsync` 固定 QoS0，需更高级别时用 `MqttClientOperate` 直连 API：`await mq.AddSubscribeAsync(topic, qosLevel)` / `await mq.RemoveSubscribeAsync(topic)`（QoSLevel 默认 0）。

## MqOperate 编排边界

此处区别于各中间件自己的IMq实现。`Snet.Core.mq.MqOperate` 按topic固定分片，TaskNumber默认5并钳制1–256，每分片容量max(256,65535/workers)。同topic按入队顺序处理，不保证跨topic全局顺序。满分片TryWrite失败会返回入队失败，ProduceAsync成功只表示入队。worker最多等初始化30秒；启动返回失败后每秒扫描，连续失败再按 2、4、8 秒退避，上限 60 秒；Remove 从同一注册表移除实例并撤销异步转发，Dispose丢弃残留队列。Watcher.Error只报告可能丢失事件，不承诺自动全量重扫。

管理器转发活动插件的异步数据事件，并保留原事件参数。入队时复制字节正文和实例列表。注意空列表在 ProduceAsync 中广播，在 ConsumeAsync、UnConsumeAsync 中不选中任何实例。

> **当前源码晚于 26.357.1。** 客户端在意外断线后最多尝试 5 次，首次立即执行，后四次分别等待 5、10、15、20 秒。每次 CleanSession 重连后按原 QoS 恢复仍有效的订阅，同一连接只重试失败项。一个主题被拒绝不影响其他已恢复的主题。后台握手和单次恢复订阅各限时 10 秒。主动关闭会中断等待。
