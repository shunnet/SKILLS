## 3. RabbitMQ — AMQP 协议

> NuGet: `dotnet add package Snet.RabbitMQ -v 26.357.1`（RabbitMQ.Client 7.3.1）
> Operate: `RabbitMQOperate`（继承 MqAbstract）| Config: `RabbitMQData.Basics`
> **注意：RabbitMQ 有 `ExChangeName`（交换机名称）+ `Publish/Consume` 用 `Type` 参数指定交换机类型（direct/topic/fanout/headers）**

```csharp
using Snet.RabbitMQ;
using Snet.Model.@enum;   // ResponseType

var config = new RabbitMQData.Basics
{
    SN = "my-rabbit",
    ExChangeName = "exchang",      // 交换机名称
    IpAddress = "127.0.0.1",
    Port = 5672,                    // 库默认 6688，需改 AMQP 标准端口 5672
    UserName = "shunnet",           // 默认 "shunnet"
    Password = "shunnet",
    MessageExpirationTime = 86400000,
    ResponseType = ResponseType.Content,
};
using var rabbit = await RabbitMQOperate.InstanceAsync(config);
await rabbit.OnAsync();

// 生产（Publish 方法，Type 参数 = 交换机类型）
await rabbit.PublishAsync("hello content", Topic: "my.topic", Type: "topic");

// 消费
rabbit.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    Console.WriteLine($"收到: {e.GetSource<string>()}");
    await Task.CompletedTask;
};
await rabbit.ConsumeAsync(Topic: "my.topic", Type: "topic");

Console.ReadKey();
await rabbit.OffAsync();
```

### RabbitMQ 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `ExChangeName` | `string` | `"exchang"` | 交换机名称 |
| `IpAddress` / `Port` | `string` / `int` | `"127.0.0.1"` / `6688` | Broker 地址（AMQP 标准端口 5672） |
| `UserName` / `Password` | `string?` | `"shunnet"` | 认证凭据 |
| `MessageExpirationTime` | `int` | `86400000` | 消息过期(ms) |
| `ResponseType` | `ResponseType` | `Content` | 消费数据格式 |

**Publish/Consume 参数：** `Topic`（主题）/ `Queue`（队列）/ `RoutingKey`（路由键）/ `Type`（交换机类型：`"direct"`/`"topic"`/`"fanout"`/`"headers"`，默认 `"topic"`）/ `Durable`/`Exclusive`/`AutoDelete`（队列属性）/ `AutoAck`（消费自动确认）。

---

> **当前源码晚于 26.357.1。** 手动确认时每个消费者的预取上限为 128 条。处理异常且原通道可用时拒绝并重新入队。处理成功后只在原投递通道确认，ACK 失败通过信息事件报告，不再补发拒绝。自动恢复后的退订使用最新消费标签。回调内关闭会先摘除连接，等当前投递结束再释放资源。
