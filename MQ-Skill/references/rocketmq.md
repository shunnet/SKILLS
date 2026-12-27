## 6. RocketMQ — Apache RocketMQ 5.x 消息队列

> NuGet: `dotnet add package Snet.RocketMQ -v 26.357.1`
> Operate: `RocketMQOperate`（继承 MqAbstract）| Config: `RocketMQData.Basics`
> 底层依赖 RocketMQ.Client 5.2.1（Apache RocketMQ 5.x .NET 客户端，**经 gRPC 协议连接 Proxy**）

```csharp
using Snet.RocketMQ;
using Snet.Model.@enum;   // ResponseType

var config = new RocketMQData.Basics
{
    SN = "my-rocketmq",         // 实例标识（ISns 匹配用）
    IpAddress = "127.0.0.1",
    Port = 8081,                // ⚠️ RocketMQ 5.x 客户端连 Proxy（gRPC），标准端口 8081（库默认 6688 需改）
    ConsumerGroup = "snet",     // 消费组（默认 "snet"）
    SslEnabled = false,         // ⚠️ SDK 默认开启 TLS；本地无 TLS Broker 保持 false
    AccessKey = null,           // ACL 认证（与 SecretKey 必须成对配置）
    SecretKey = null,
    ResponseType = ResponseType.Content,  // Content/Bytes/ContentWithTopic
};
using var rmq = await RocketMQOperate.InstanceAsync(config);
await rmq.OnAsync();

// 消费（异步事件，先绑定再订阅）
rmq.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    string content = e.GetSource<string>();
    Console.WriteLine($"收到: {content}");
    await Task.CompletedTask;
};
await rmq.ConsumeAsync("my/topic");   // 首次订阅懒创建 PushConsumer

// 生产（字节）
await rmq.ProduceAsync("my/topic", System.Text.Encoding.UTF8.GetBytes("hello rocketmq"));

Console.ReadKey();
await rmq.OffAsync();
```

### RocketMQ 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `SN` | `string` | 随机 GUID | 实例标识（ISns 匹配用） |
| `IpAddress` | `string` | `"127.0.0.1"` | Proxy 地址 |
| `Port` | `int` | `6688` | ⚠️ gRPC 连 Proxy——标准 RocketMQ 5.x 部署须设 **8081** |
| `AccessKey` | `string?` | `null` | ACL AccessKey（与 SecretKey 必须成对） |
| `SecretKey` | `string?` | `null` | ACL SecretKey（与 AccessKey 必须成对） |
| `ConsumerGroup` | `string` | `"snet"` | 消费组 |
| `SslEnabled` | `bool` | `false` | 启用 SSL（SDK 默认 TLS，本地 Broker 关） |
| `ResponseType` | `ResponseType` | `Content` | 消费数据格式 |

### RocketMQ 关键行为

| 行为 | 说明 |
|------|------|
| **消费者懒创建** | `OnAsync` 只建 Producer；首个 `ConsumeAsync` 才建 PushConsumer（SDK Build 要求非空初始订阅，以首个主题初始化），后续订阅动态追加 |
| **重复订阅** | 已订阅的主题再次 `ConsumeAsync` → 失败「此主题已订阅」 |
| **取消订阅** | 未订阅的主题 `UnConsumeAsync` → 失败「此主题不存在」；最后一个主题取消后销毁消费者 |
| **消息键** | 使用主题名，不保证同主题严格有序。 |
| **事件推送** | 同步等待异步处理结果，抛出异常时返回 FAILURE。 |

> **故障排查：** 连不上先查 `Port`（库默认 6688 vs 标准 Proxy 8081）与 `SslEnabled` 是否与 Broker 一致；收不到消息查 `ConsumerGroup` 是否与其他消费组冲突。

---

> **当前源码晚于 26.357.1。** 同步监听器等待异步事件处理完成。处理成功返回 `SUCCESS`，抛出异常、订阅已失效或旧消费者迟到的投递返回 `FAILURE`。仅设置 `e.Status = false` 不能触发重投。回调中关闭会推迟释放，避免等待自身。应按业务 ID 幂等处理。
