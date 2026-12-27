## 一句话生成消息代码

本技能支持用户用一句自然语言描述需求，自动生成完整可编译运行的代码：

> "通过MQTT连接到 127.0.0.1:1883，topic为factory/line1，接收温度数据并打印" 或 "把采集的数据通过Kafka发送到集群 192.168.0.1:9092"

→ 自动生成包含：项目创建 + NuGet安装 + 中间件配置 + 生产/消费 + 日志 + 错误处理的完整代码

---

## ⚡ 统一 IMq 接口（所有中间件共享）

Snet 的 7 种消息中间件（MQTT/Kafka/RabbitMQ/RocketMQ/NetMQ/Netty/Redis）全部实现统一 **`IMq`** 接口（Snet.Model/interface/IMq.cs），切换时须核对路由、回执和消费确认：

```csharp
public interface IMq : IOn, IOff, IProducer, IConsumer, IStatus,
    IEvent, IArgs, IInstance, ILog, ILanguage, IClone, IDisposable, IAsyncDisposable { }
```

### 统一 API 对照表

| 操作 | 同步 | 异步 | 说明 |
|------|------|------|------|
| 连接 | `mq.On()` | `await mq.OnAsync()` | 连接 Broker |
| 断开 | `mq.Off()` | `await mq.OffAsync()` | 断开连接 |
| 状态 | `mq.GetStatus()` | `await mq.GetStatusAsync()` | 连接状态 |
| 生产(字符串) | `mq.Produce(topic, content)` | `await mq.ProduceAsync(topic, content)` | 发布字符串消息 |
| 生产(字节) | `mq.Produce(topic, bytes)` | `await mq.ProduceAsync(topic, bytes)` | 发布字节消息 |
| 消费 | `mq.Consume(topic)` | `await mq.ConsumeAsync(topic)` | 订阅主题 |
| 取消消费 | `mq.UnConsume(topic)` | `await mq.UnConsumeAsync(topic)` | 取消订阅 |
| 获取参数 | `mq.GetBasicsArgs()` | `await mq.GetBasicsArgsAsync()` | 获取当前 Basics 配置 |
| 更新参数 | `mq.UpdateArgs(config)` | `await mq.UpdateArgsAsync(config)` | 运行期替换单例参数（原子换键，失败回滚） |
| 克隆实例 | `mq.CloneThis()` | `await mq.CloneThisAsync()` | 克隆新实例（不入单例池，独立连接） |

> **✅ 已知缺陷已修复（26.250 起）：** ① `UpdateArgsAsync` 成功路径此前错误返回 `Status=false`（`EndOperateAsync(false, "参数修改成功")`），现 CoreUnify.cs:882 返回 **`Status=true`**；② 基类同步 `Off(bool hardClose)` 此前不透传 `hardClose`，现 MqAbstract.cs:34 已改为 `OffAsync(hardClose)`——**旧缺陷的规避写法（按 `GetDetails` 消息判断成功、强制关闭用 `OffAsync(true)`）不再必要**，按 `Status` 判断即可。

### 消费数据接收（统一事件）

客户端消费回调通过 `OnDataEventAsync` 提供 `EventDataResult`。先核对具体适配器和 `ResponseType`。以下为 MQTT 客户端常见返回形式，其他中间件按各自的载荷和确认规则处理。

| ResponseType | ResultData 类型 | 适用 |
|-------------|----------------|------|
| `Content`（默认） | `string` | 文本消息 |
| `Bytes` | `byte[]` | 二进制消息 |
| `ContentWithTopic` | `ResponseModel(Topic, Content)` | 需要携带主题 |

### 独立调试会话的客户端与服务端

[Debug 的 MqModel](https://github.com/shunnet/Debug/blob/b3663a9b6ea5efac8fbff06168bb13409af24ecd/Snet.Iot.Debug/viewModel/MqModel.cs) 展示七种客户端共用的命令入口。调用中间件时把**连接状态、命令回执、消费回调**分开记。调试时接收原始事件便于排障，业务代码按配置解码，日志只留脱敏摘要。

| 场景 | 对照代码与处理 |
| --- | --- |
| 改了端口仍连接旧地址 | `InitBasicsData` 把同一份配置交给编辑器和构造工厂，`GetClient` 首次调用才构造。替换整个配置时同步替换工厂。已连接的客户端按驱动契约更新或停旧重建，实测连接目标。 |
| 同时打开两份，启动 B 后 A 断线 | 每个独立会话持有自己的实例和参数。除了 Snet 的 `SN`，还要核对协议身份，例如同一 Broker 上并行 MQTT 会话使用不同的 `ClientID`。Kafka 同消费组分摊分区，不保证每个实例收到相同消息。 |
| 显示在线却没收到数据 | `OnAsync` 只负责打开。先准备好 `OnDataEventAsync`，再等 `ConsumeAsync` 并检查 `Status`。发布、取消消费和状态查询分别检查结果。`OnInfoEventAsync` 记录连接与错误，`OnDataEventAsync` 处理消息。 |
| 重连出现重复数据 | 保存本轮订阅成功的原主题和委托。按适配器重连契约检查自动恢复，再决定是否补订。重连后旧委托要解绑，业务重投另按消息 ID 去重。保留连接仅停订时，调用 `UnConsumeAsync` 传原订阅过滤器，不能拿来信的具体主题代替原通配符。 |
| 服务端首次连接日志丢失、反复启停端口被占用 | 看 [MqServiceTemplateModel.ChangeStateAsync](https://github.com/shunnet/Debug/blob/b3663a9b6ea5efac8fbff06168bb13409af24ecd/Snet.Iot.Debug/template/MqServiceTemplateModel.cs)。MQTT、MQTT WebSocket 和 Netty 服务端用 `IOn`、`IOff`、`IStatus`、`IEvent`，无需假设服务端实现客户端的 `IMq`。同一异步门串行启停，入门后复查释放标志。启动前挂回调，操作后查状态，确认离线再解绑。释放时等在途启停结束，解绑并释放该实例，最后清理消息队列。 |

Debug 的 `GetClient` 依赖单 UI 线程完成实例创建。多线程服务要串行化首次创建、参数替换与释放，避免两个调用方各创建一条连接。不要持有同一把锁等待一个还需取得该锁才能退出的消费回调。

### 用一条新消息验证 MQTT 消费

下面的独立 C# 类依赖 `Snet.Mqtt`。使用获授权的隔离 Broker、独立配置、精确主题和本轮唯一文本。由另一个测试发布端在收到订阅确认后发送同一文本。示例只接收，避免主动发布保留消息。对 `IMq.ProduceAsync` 的字符串重载传取消令牌要写 `token: token`，第三个位置是编码。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Model.@interface;
using Snet.Mqtt.client;

public static class MqttProbe
{
    // 只持有本次新建的客户端。ready 通知测试端可以发送，调用者应提供可取消的等待。
    public static async Task VerifyAsync(MqttClientData.Basics settings, string topic,
        string expected, Action ready, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(expected);
        if (topic.Contains('#') || topic.Contains('+')) throw new ArgumentException(nameof(topic));
        if (settings.ResponseType != ResponseType.ContentWithTopic)
            throw new ArgumentException("本例要求 ContentWithTopic。", nameof(settings));

        var received = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task Receive(object? sender, EventDataResult e)
        {
            if (!e.Status) received.TrySetException(new InvalidOperationException(e.Message));
            else if (e.ResultData is ResponseModel { Content: string text } message
                     && message.Topic == topic && text == expected)
                received.TrySetResult(true);
            return Task.CompletedTask;
        }

        await using IMq client = new MqttClientOperate(settings);
        var opened = await client.OnAsync(token);
        token.ThrowIfCancellationRequested();
        if (!opened.Status) throw new InvalidOperationException(opened.Message);
        client.OnDataEventAsync += Receive;
        try
        {
            var subscribed = await client.ConsumeAsync(topic, token);
            token.ThrowIfCancellationRequested();
            if (!subscribed.Status) throw new InvalidOperationException(subscribed.Message);
            ready();
            token.ThrowIfCancellationRequested();
            await received.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
            token.ThrowIfCancellationRequested();
        }
        finally { client.OnDataEventAsync -= Receive; }
    }
}
```

**避免把保留消息当成本轮发布。** 每轮重新生成主题和正文，例如 `string topic = $"probe/{Guid.NewGuid():N}";` 和 `string expected = Guid.NewGuid().ToString("N");`。在 Debug 采用的 `26.357.1` 包中，`IMq.ProduceAsync` 的 MQTT 适配器使用 Retain。复用相同主题和正文时，新连接可能在本轮发布之前就通过内容匹配。隔离测试要同时等发布任务成功和匹配回调。需要明确关闭保留时使用具体客户端 `PublishAsync(topic, expected, Retain: false, token: token)`。这不会清除同一主题的历史保留值。参见 [MQTT 版本与收发验证](mqtt.md)。

`ready` 只做同步通知，例如完成另一个 `TaskCompletionSource`，让测试端独立等待发布任务，勿传入异步 lambda。10 秒只限制等消息的时间，连接和订阅使用调用者的限时令牌。该探针结束时通过 `await using` 释放一次性客户端，共享客户端由原持有者管理。验证时分别记录订阅回执、发布结果、Broker 证据和匹配消息。用错误文本、先前保留的消息和取消等待检验不会误判成功。需要消费确认或重投时遵循具体适配器契约，不能把这个探针当成生产消费者。

---

## Redis 消息传输

Snet.Redis 26.357.1 的 RedisOperate 实现 IMq，TransportMode 默认 PubSub。原生 Publish 和 Subscribe 仍走频道。Streams 要求 Redis 6.2+，使用稳定 SN，消费组内共享任务。在回调内用 GetStreamMessageId 取得业务 ID，持久化幂等结果后调用 Acknowledge。ProduceStreamAsync 重试沿用同主题、同 ID 和相同字节。本机待发落盘也可返回成功，不能据此判定消费完成。详见 [消费组与恢复](https://docs.snet.cn/redis/streams)。

晚于 `26.357.1` 的源码新增 `GetStreamLeaseToken(e)`。把令牌传给耗时业务，提交前检查取消，失败或超时时令 `e.Status = false`。处理租期取 `StreamClaimIdleMs`（60000）与 `StreamLeaseProtectionMs`（30000）的较大值。失权后 `StreamTakeoverGraceMs`（15000）与 `StreamCallbackGuardMs`（30000）只保护退出过程，不延长确认资格。时间单位均为毫秒。忽略取消仍可能并发重投，务必按业务 ID 幂等。
