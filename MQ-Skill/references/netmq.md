## 4. NetMQ — ZeroMQ 无 Broker 模式

> NuGet: `dotnet add package Snet.NetMQ -v 26.342.1`
> Operate: `NetMQOperate`（继承 MqAbstract）| Config: `NetMQData.Basics`
> **注意：NetMQ 用 `Address`（ZMQ 地址格式）+ `UModel`（PubModel/SubModel）**

```csharp
using Snet.NetMQ;
using static Snet.NetMQ.NetMQData;   // UseModel 是 NetMQData 的嵌套枚举，必须 using static 才能裸用

// ⚠️ 一个实例一个角色：PubModel 只能生产，SubModel 只能消费。
// socket 类型在 OnAsync 时定型，事后改 UModel 不会重建 socket：消费路径会空引用崩溃
// 或静默收不到消息（GetSource<T> 类型不符返回 null，不抛 InvalidCastException）。
// 正确做法：生产/消费各用一个实例；确需改角色必须 Off→改 UModel→On 重建。

// 发布者（PubModel）
var pubConfig = new NetMQData.Basics
{
    SN = "my-netmq-pub",
    Address = "tcp://127.0.0.1:8866",   // ZMQ 地址格式
    UModel = UseModel.PubModel,          // 发布者
};
using var pub = await NetMQOperate.InstanceAsync(pubConfig);
await pub.OnAsync();
await pub.ProduceAsync("topic1", "hello zeromq");

// 订阅者（SubModel）——需另开进程/实例，同一 Address 两端绑定
var subConfig = new NetMQData.Basics
{
    SN = "my-netmq-sub",
    Address = "tcp://127.0.0.1:8866",
    UModel = UseModel.SubModel,          // 订阅者
};
using var sub = await NetMQOperate.InstanceAsync(subConfig);
await sub.OnAsync();
sub.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    Console.WriteLine($"收到: {e.GetSource<string>()}");
    await Task.CompletedTask;
};
await sub.ConsumeAsync("topic1");

Console.ReadKey();
await sub.OffAsync();
await pub.OffAsync();
```

### NetMQ 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Address` | `string?` | `"tcp://127.0.0.1:8866"` | ZMQ 地址 |
| `UModel` | `UseModel` | `PubModel` | `PubModel`=发布 / `SubModel`=订阅 |
| `TimeOut` | `int` | `1000` | 超时(ms) |

> **注意：** `ConsumeAsync` 要求 `UModel == SubModel`，否则返回"未使用订阅模式"；socket 类型在 `OnAsync` 时定型，事后改 UModel 不会重建 socket（消费路径空引用崩溃或静默收不到消息）——**角色切换需 `OffAsync` → 改 UModel → `OnAsync` 重建**，生产/消费建议各用一个实例。

---
