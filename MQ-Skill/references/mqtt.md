## 1. MQTT — 最常用的轻量消息协议

> NuGet: `dotnet add package Snet.Mqtt -v 26.357.1`
> 三种操作类：`MqttClientOperate`（连接外部 Broker，继承 MqAbstract）/ `MqttServiceOperate`（内置 Broker）/ `MqttWebSocketServiceOperate`（浏览器 WebSocket）

### 1.1 MQTT Client（连接外部 Broker）

把[消费探针](interface.md)中的 `MqttProbe` 和下列类放在同一项目里。用两个不同的客户端验证一次收发。先挂回调并等订阅成功，再发送带本轮标记的消息。若提前订阅失败，立刻结束，发布失败则取消等待。这里用具体的 `PublishAsync` 明确关闭保留。要核对应用中 `IMq.ProduceAsync` 的实际行为，在隔离的临时 Broker 另测第 1.5 节。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Snet.Mqtt.client;

public static class MqttRoundTrip
{
    /// <summary>配置工厂每次返回新的实例，两个客户端连接同一隔离 Broker。</summary>
    public static async Task RunAsync(Func<MqttClientData.Basics> create, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(20));
        var ct = limit.Token;
        string topic = $"probe/{Guid.NewGuid():N}";
        string expected = Guid.NewGuid().ToString("N");
        await using var publisher = new MqttClientOperate(create());
        var opened = await publisher.OnAsync(ct);
        ct.ThrowIfCancellationRequested();
        if (!opened.Status) throw new InvalidOperationException(opened.Message);

        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var read = MqttProbe.VerifyAsync(create(), topic, expected, () => ready.TrySetResult(), ct);
        async Task PublishOnceAsync()
        {
            try
            {
                // 订阅失败时 read 已结束，由 WhenAll 传递失败原因。
                if (await Task.WhenAny(ready.Task, read).WaitAsync(ct) == read) return;
                var sent = await publisher.PublishAsync(topic, expected, Retain: false, token: ct);
                ct.ThrowIfCancellationRequested();
                if (!sent.Status) throw new InvalidOperationException(sent.Message);
            }
            catch
            {
                limit.Cancel();
                throw;
            }
        }
        await Task.WhenAll(read, PublishOnceAsync());
    }
}
```

在引入 `System` 和 `Snet.Mqtt.client` 的异步方法中调用。`port`、`userName`、`password` 来自隔离测试环境。两个客户端各有自己的 `ClientID`，避免互相顶下线。`ContentWithTopic` 让回调同时校验主题和文本。字节载荷另按 `ResponseType` 与实际回调类型处理。

```csharp
await MqttRoundTrip.RunAsync(() => new MqttClientData.Basics
{
    IpAddress = "127.0.0.1",
    Port = port,
    UserName = userName,
    Password = password,
    ClientID = Guid.NewGuid().ToString("N"),
    ResponseType = Snet.Model.@enum.ResponseType.ContentWithTopic
}, token);
```

### 1.2 MQTT Service（内置 Broker — 无需外部 MQTT 服务器）

在已隔离网络的测试宿主内运行。传入已配置认证和空闲端口的 `settings`。`verify` 负责在监听期间完成客户端验证并释放客户端。不要把日志里的回环地址当作只监听本机的保证。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Snet.Mqtt.service;

public static class MqttServiceTest
{
    /// <summary>作用域覆盖整个收发过程，启动失败、取消和回调失败均释放服务。</summary>
    public static async Task RunAsync(MqttServiceData.Basics settings,
        Func<CancellationToken, Task> verify, CancellationToken token)
    {
        await using var broker = new MqttServiceOperate(settings);
        var opened = await broker.OnAsync(token);
        token.ThrowIfCancellationRequested();
        if (!opened.Status) throw new InvalidOperationException(opened.Message);
        await verify(token);
    }
}
```

`MqttServiceData.Basics.Port` 指定监听端口，`MaxNumber` 传给 `WithConnectionBacklog`，表示待处理连接的队列长度，不能用来统计在线客户端。

> **注意：** `MqttServiceOperate` 继承 `CoreUnify`（非 MqAbstract），只有 `On/Off/GetStatus`，**没有** `Produce/Consume`——它是 Broker 服务端，不是客户端。

### 1.3 MQTT WebSocket Service（浏览器 WebSocket 连接）

在已隔离网络的测试宿主内运行。传入已配置认证和空闲端口的 `settings`。`verify` 负责在监听期间完成客户端验证并释放客户端。不要把日志里的回环地址当作只监听本机的保证。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Snet.Mqtt.service.websocket;

public static class MqttWebSocketServiceTest
{
    /// <summary>作用域覆盖整个收发过程，启动失败、取消和回调失败均释放服务。</summary>
    public static async Task RunAsync(MqttWebSocketServiceData.Basics settings,
        Func<CancellationToken, Task> verify, CancellationToken token)
    {
        await using var broker = new MqttWebSocketServiceOperate(settings);
        var opened = await broker.OnAsync(token);
        token.ThrowIfCancellationRequested();
        if (!opened.Status) throw new InvalidOperationException(opened.Message);
        await verify(token);
    }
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
| `QualityOfServiceLevel` | `MqttQualityOfServiceLevel` | `AtMostOnce` | 检查当前包的发布与订阅处理，见下方回环验证 |
| `ResponseType` | `ResponseType` | `Content` | 消费数据格式 |

### 1.5 分清配置、请求与实际投递

- **Debug 引用的包**。在本机隔离 MQTTnet Broker 上用 `Snet.Mqtt 26.357.1` 设置 `AtLeastOnce`。通过 `IMq.ConsumeAsync` 和 `IMq.ProduceAsync` 收发，服务端观测到订阅请求和发布均为 `AtMostOnce`，发布的 `Retain=true`。重新订阅也能收到旧值。不能靠面板已选 QoS 1 或仅收到一条消息认定设置生效。
- **源码差异**。Shunnet `a9531c0` 的 `Snet/Snet.Mqtt/client/MqttClientOperate.cs` 已将 `basics.QualityOfServiceLevel` 分别传入 `PublishAsync` 和 `AddSubscribeAsync`。接入时先核对 `obj/project.assets.json` 实际解析的版本，再查对应实现。不要把某次检出的源码行为套到所有包。
- **复验**。需要显式指定 QoS 时用 `MqttClientOperate` 的 `AddSubscribeAsync(topic, qosLevel, token)`、`PublishAsync(topic, content, qosLevel, Retain: false, token: token)`。分别核对订阅请求、授予的 QoS、进入 Broker 的发布与消费端实际接收。用本轮唯一标记配合[客户端探针](interface.md)，明确区分新消息、保留消息和重投。

## MqOperate 编排边界

此处区别于各中间件自己的IMq实现。`Snet.Core.mq.MqOperate` 按topic固定分片，TaskNumber默认5并钳制1–256，每分片容量max(256,65535/workers)。同topic按入队顺序处理，不保证跨topic全局顺序。满分片TryWrite失败会返回入队失败，ProduceAsync成功只表示入队。worker最多等初始化30秒；启动返回失败后每秒扫描，连续失败再按 2、4、8 秒退避，上限 60 秒；Remove 从同一注册表移除实例并撤销异步转发，Dispose丢弃残留队列。Watcher.Error只报告可能丢失事件，不承诺自动全量重扫。

管理器转发活动插件的异步数据事件，并保留原事件参数。入队时复制字节正文和实例列表。注意空列表在 ProduceAsync 中广播，在 ConsumeAsync、UnConsumeAsync 中不选中任何实例。

> **当前源码晚于 26.357.1。** 客户端在意外断线后最多尝试 5 次，首次立即执行，后四次分别等待 5、10、15、20 秒。每次 CleanSession 重连后按原 QoS 恢复仍有效的订阅，同一连接只重试失败项。一个主题被拒绝不影响其他已恢复的主题。后台握手和单次恢复订阅各限时 10 秒。主动关闭会中断等待。
