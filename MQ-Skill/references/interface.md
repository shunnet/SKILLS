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

所有中间件消费到的消息统一经 **`OnDataEventAsync`** 事件推送，`EventDataResult.ResultData` 的类型由 `ResponseType` 配置决定：

```csharp
mq.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    // ResponseType.Content（默认）→ string
    // ResponseType.Bytes → byte[]
    // ResponseType.ContentWithTopic → ResponseModel(Topic, Content)
    Console.WriteLine($"收到: {e.GetSource<string>()}");
    await Task.CompletedTask;
};
await mq.ConsumeAsync("my/topic");
```

| ResponseType | ResultData 类型 | 适用 |
|-------------|----------------|------|
| `Content`（默认） | `string` | 文本消息 |
| `Bytes` | `byte[]` | 二进制消息 |
| `ContentWithTopic` | `ResponseModel(Topic, Content)` | 需要携带主题 |

---

## Redis 消息传输

Snet.Redis 26.357.1 的 RedisOperate 实现 IMq，TransportMode 默认 PubSub。原生 Publish 和 Subscribe 仍走频道。Streams 要求 Redis 6.2+，使用稳定 SN，消费组内共享任务。在回调内用 GetStreamMessageId 取得业务 ID，持久化幂等结果后调用 Acknowledge。ProduceStreamAsync 重试沿用同主题、同 ID 和相同字节。本机待发落盘也可返回成功，不能据此判定消费完成。详见 [消费组与恢复](https://docs.snet.cn/redis/streams)。

晚于 `26.357.1` 的源码新增 `GetStreamLeaseToken(e)`。把令牌传给耗时业务，提交前检查取消，失败或超时时令 `e.Status = false`。处理租期取 `StreamClaimIdleMs`（60000）与 `StreamLeaseProtectionMs`（30000）的较大值。失权后 `StreamTakeoverGraceMs`（15000）与 `StreamCallbackGuardMs`（30000）只保护退出过程，不延长确认资格。时间单位均为毫秒。忽略取消仍可能并发重投，务必按业务 ID 幂等。
