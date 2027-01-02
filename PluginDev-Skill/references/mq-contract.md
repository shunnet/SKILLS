## 8. IMq 插件开发契约（消息中间件插件）

> **Daq 工具支持两类插件（`PluginType` 枚举，Snet.Model/enum/PluginType.cs）：**
> - `Daq` — 数据采集插件（第 1-7 章，继承 `DaqAbstract`）
> - `Mq` — **消息队列传输插件（本章，继承 `MqAbstract`）**

### 8.1 继承链契约

```
你的 Mq Operate 类
  └─ 必须继承 MqAbstract<你的Operate类, 你的MqData.Basics>
       └─ MqAbstract 继承 CoreUnify（自动提供：单例、事件、日志、多语言、参数、克隆——CloneThis/UpdateArgs/GetBasicsArgs）
       └─ ⚠️ 无 WebApi：WA* 方法（WAOn/WAOff 等）仅 DaqAbstract 实现，MQ 插件没有 HTTP 接口
            └─ 必须实现 6 个抽象异步方法 + 2 个属性
            └─ 同步方法（On/Off/GetStatus/Produce×2/Consume/UnConsume）是基类薄封装，自动继承
```

```csharp
public class XxxMqOperate : MqAbstract<XxxMqOperate, XxxMqData.Basics>, IMq
{
    // ============ 2 个虚属性（强烈建议重写）============
    protected override string CN => "中文名称";
    protected override string CD => "中文描述";

    // ============ 构造函数（LanguageHandler 可选实现，见第 1 章说明）============
    public XxxMqOperate() : base() { LanguageHandler(); }
    public XxxMqOperate(XxxMqData.Basics basics) : base(basics) { LanguageHandler(); }

    // ============ 6 个抽象异步方法（核心实现）============
    public override async Task<OperateResult> OnAsync(CancellationToken token = default) { ... }
    public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default) { ... }
    public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default) { ... }
    public override async Task<OperateResult> ProduceAsync(string topic, byte[] content, CancellationToken token = default) { ... }
    public override async Task<OperateResult> ConsumeAsync(string topic, CancellationToken token = default) { ... }
    public override async Task<OperateResult> UnConsumeAsync(string topic, CancellationToken token = default) { ... }

    // ProduceAsync(string, string, Encoding?) 是 virtual，基类默认转 UTF8 字节后调用 byte[] 版，
    // 可直接继承（无特殊编码需求时无需覆写）
}
```

### 8.2 IMq 接口

```csharp
// Snet.Model/interface/IMq.cs — 13 个子接口
public interface IMq : IOn, IOff, IProducer, IConsumer, IStatus,
    IEvent, IArgs, IInstance, ILog, ILanguage, IClone, IDisposable, IAsyncDisposable { }
```

| 接口 | 方法 |
|------|------|
| `IProducer` | `Produce(topic, string content, Encoding? = null)` / `Produce(topic, byte[] content)` + Async |
| `IConsumer` | `Consume(topic)` / `UnConsume(topic)` + Async；消费数据经 `OnDataEventAsync` 推送 |
| `IClone` | `CloneThis()` / `CloneThisAsync(token)` — 克隆实例（不入单例池），继承 MqAbstract 自动获得 |
| `IArgs` | `UpdateArgs<T>` / `GetBasicsArgs()` / `GetAutoAllocatingArgs()` — 参数更新/查询，自动获得 |

> **✅ 已知缺陷已修复（26.250 起）：** ① 基类同步 `Off(bool hardClose)` 此前**不透传 hardClose**（MqAbstract.cs:34 直接调 `OffAsync()`），现改为 `OffAsync(hardClose)` 已透传；② `UpdateArgsAsync` 成功路径此前返回 `Status=false`（CoreUnify.cs:882），现返回 `Status=true`——旧缺陷的规避写法（插件内部强制关闭用 `await OffAsync(true)` 绕过同步版、按 `GetDetails` 消息判断成功）不再必要。

### 8.3 方法契约详解

> **核心约束（与 DAQ 插件一致）：** 所有异步方法 `await BegOperateAsync → try → await GetStatusAsync检查 → 实现 → catch`；GetStatusAsync 建议不包 try/catch（简单状态判断）。
>
> **⚠️ 状态检查必须统一走 `GetStatusAsync`** —— Produce/Consume/UnConsume 的入口状态判断一律使用：
> ```csharp
> if (!(await GetStatusAsync(token)).GetDetails(out string? msg))
>     return await EndOperateAsync(false, msg, token: token);
> ```
> **禁止**直接读私有状态字段（如 `IsOpen`/`IsConnected`）替代 —— GetStatusAsync 封装了状态语义（含"关闭中"中间态、日志控制），绕过它会破坏整体一致性。**唯一例外**：持有异步锁（SemaphoreSlim）的临界区内不能调用 GetStatusAsync（会重入等锁 → 死锁），此时允许直接读私有标志做复查（见 §8.7 第 4 条）。

#### 8.3.1 OnAsync — 连接 Broker

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| 状态检查 | 已连接则返回失败 |
| 失败处理 | **必须在 catch 中调用 `await OffAsync(true, token)` 清理** |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> OnAsync(CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);  // 已连接，返回失败

        // AI 自行实现：连接 Broker（创建生产者/消费者客户端）

        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        await OffAsync(true, token);   // ← 必须：失败时清理
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

#### 8.3.2 OffAsync(bool hardClose) — 关闭连接

> **⚠️ 字段类型注意：** 下方片段中 `consumer` / `producer` 字段的声明见 §8.5 完整模板——**必须声明为具体客户端类型或 `IDisposable?`**，否则 `consumer?.Dispose()` 无法编译（`object` 类型没有 Dispose 成员）。

| 约束 | 值 |
|------|-----|
| hardClose=false | 未连接则返回失败 |
| hardClose=true | 跳过状态检查，强制关闭 |
| 必须释放 | 生产者、消费者、底层客户端 |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        if (!hardClose)
        {
            var status = await GetStatusAsync(token);
            if (!status.GetDetails(out string? message))
                return await EndOperateAsync(false, message, token: token);
        }

        // 释放顺序：消费者 → 生产者 → 底层客户端
        consumer?.Dispose();
        producer?.Dispose();

        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

> **★ OffAsync 必须"尽力清理、不中断"（参考实现：KafkaOperate.cs:355 / RocketMQOperate.cs:108）：**
> 关闭是兜底清理路径（OnAsync 失败也会调 `OffAsync(true)`），**任何一步释放异常都不得阻止后续清理与状态复位**——否则连接/消费者残留。
> - **Kafka 模式（逐段清理）**：每段独立 try/catch，异常只记录不中断，全部清理完再统一返回：
> ```csharp
> Exception? disposeException = null;
> producerConfig = null;
> try { producer?.Dispose(); } catch (Exception ex) { disposeException ??= ex; }
> producer = null;
> try { consumer?.Close(); } catch (Exception ex) { disposeException ??= ex; }
> try { consumer?.Dispose(); } catch (Exception ex) { disposeException ??= ex; }
> consumer = null;
> IsOpen = false;
> if (disposeException != null)
>     return await EndOperateAsync(false, disposeException.Message, exception: disposeException, token: token);
> return await EndOperateAsync(true, token: token);
> ```
> - **RocketMQ 模式（长 Dispose 出锁）**：异步锁内只"摘除引用 + 置空字段"，`DisposeAsync()`（长网络等待）**出锁后执行**，避免阻塞其他操作。

#### 8.3.3 GetStatusAsync — 获取状态

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| Status=true | 已连接 |
| Status=false | 未连接 |
| try/catch | **禁止**（简单状态判断） |
| logOutput | 建议 `false`（真实驱动 KafkaOperate.cs:519 即用 logOutput:false 静默——文件日志也不写；`consoleOutput:false` 只静默控制台，文件日志仍写） |

```csharp
public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default)
{
    await BegOperateAsync(token);
    // AI 判断连接状态，直接返回
    bool connected = /* AI：判断连接状态 */ false;
    return await EndOperateAsync(connected, logOutput: false, token: token);
}
```

> **★ GetStatusAsync 建议三态（参考实现 RocketMQOperate.cs:152）：** SDK 关闭是异步长操作，期间应返回"关闭中"而非"未连接"，避免半开状态误报：
> ```csharp
> private bool IsOpen { get; set; }      // 已连接
> private bool IsClosing { get; set; }   // 关闭中（OffAsync 进行中）
> public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default)
>     => await EndOperateAsync(IsOpen, IsOpen ? "已连接" : (IsClosing ? "关闭中" : "未连接"),
>         logOutput: false, methodName: await BegOperateAsync(token), token: token);
> ```
> **★ `BegOperateAsync` 的返回值是 `methodName`（字符串）：** 单行返回写法中 `EndOperateAsync` 的 `[CallerMemberName]` 会取到 `GetStatusAsync` 自身，但若表达式跨方法（或需要精确方法名），可显式传 `methodName: await BegOperateAsync(token)`（参考实现 Kafka/RocketMQ 均此写法）。**`EndOperateAsync` 必须与 `BegOperateAsync` 在同一方法内配对调用**——计时器按 `{TAG}.{methodName}` 查找，逻辑抽到私有辅助方法时禁止在辅助方法内调 `EndOperateAsync`，应返回结果由契约方法统一 End（否则报 ValueStopwatch 未初始化异常）。

#### 8.3.4 ProduceAsync — 生产消息（核心）

| 约束 | 值 |
|------|-----|
| 签名 | `Task<OperateResult> ProduceAsync(string topic, byte[] content, CancellationToken token = default)` |
| 前置检查 | GetStatusAsync |
| 返回 | `EndOperateAsync(true, resultData: message)` 携带发送结果 |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> ProduceAsync(string topic, byte[] content, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        // AI 自行实现：向 topic 发布 content

        return await EndOperateAsync(true, resultData: /* 发送结果 */, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

> **注意：** `ProduceAsync(string topic, string content, Encoding? encoding = null)` 是基类 `virtual` 方法，默认将字符串按指定编码（缺省 UTF-8）转字节后调用 byte[] 版——**无特殊需求时直接继承即可，无需覆写**。实际签名（MqAbstract.cs:54）为 `ProduceAsync(string topic, string content, Encoding? encoding = null, CancellationToken token = default)`，覆写时记得带上 token。

Daq 宿主在单目标 UTF-8 发送前会确认字符串接口来自 SDK 的 `MqAbstract`，字节接口与它共享同一基类的虚方法定义。插件重写字符串入口、单独重实现接口或两端类型身份不同，均保留文本调用。用 `tests/ForwardingUtf8Tests.cs` 验证首发与后续帧、插件保留数组、精简字段和异常 JSON。
>
> **⚠️ 参考实现的状态检查不一致（以本规范为准）：** KafkaOperate.cs:290 的 `ProduceAsync` 直读 `IsOpen` 而非 `GetStatusAsync`（绕开状态语义），RocketMQ/MQTT 则走 `GetStatusAsync`——**请按 §8.7 第 1 条规范统一走 `GetStatusAsync`**。

#### 8.3.5 ConsumeAsync — 消费消息（核心）

| 约束 | 值 |
|------|-----|
| 签名 | `Task<OperateResult> ConsumeAsync(string topic, CancellationToken token = default)` |
| 前置检查 | GetStatusAsync |
| 消费推送 | **必须经 `OnDataEventHandlerAsync(this, new EventDataResult(...))` 推送**，外部经 `OnDataEventAsync` 订阅接收 |
| resultData 约定 | `string`（默认）/ `byte[]`（ResponseType.Bytes）/ `ResponseModel(Topic, Content)`（ContentWithTopic） |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> ConsumeAsync(string topic, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        // AI 自行实现：订阅 topic，启动后台消费循环
        _ = Task.Run(async () =>
        {
            while (!consumeToken.Token.IsCancellationRequested)
            {
                // 收到消息后，按 ResponseType 约定推送（参考 Snet.Kafka/KafkaOperate.cs:109-122）
                byte[] content = /* 收到的消息字节 */;
                await OnDataEventHandlerAsync(this, new EventDataResult(true, $"接收到 ( {topic} ) 主题消息", content));
                // 或推送字符串: new EventDataResult(true, message, Encoding.UTF8.GetString(content))
                // 或推送带主题: new EventDataResult(true, message, new ResponseModel(topic, Encoding.UTF8.GetString(content)))
            }
        }, consumeToken.Token);

        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

> **★ 消费推送三分支统一模板（Kafka/RocketMQ/MQTT 三个参考实现完全一致，直接照抄）：**
> 收到消息后按 `basics.ResponseType` 三态分发（`Snet.Model.@enum.ResponseType`：`Bytes` / `Content` / `ContentWithTopic`）：
> ```csharp
> string message = $"{TAG} 接收到 ( {topic} ) 主题消息";
> switch (basics.ResponseType)
> {
>     case ResponseType.Bytes:
>         await OnDataEventHandlerAsync(this, new EventDataResult(true, message, content));                        // byte[]
>         break;
>     case ResponseType.Content:
>         await OnDataEventHandlerAsync(this, new EventDataResult(true, message, Encoding.UTF8.GetString(content))); // string
>         break;
>     case ResponseType.ContentWithTopic:
>         await OnDataEventHandlerAsync(this, new EventDataResult(true, message, new ResponseModel(topic, Encoding.UTF8.GetString(content)))); // ResponseModel
>         break;
> }
> ```
> 消费方经 `e.GetSource<string>()` / `GetSource<byte[]>()` / `GetSource<ResponseModel>()` 取数（`ResponseModel` 含 `Topic`+`Content`，`ToString()` 为 JSON）。
>
> **★ 幂等语义（参考实现 KafkaOperate.cs:410 / RocketMQOperate.cs:183）：**
> - 重复订阅同一 topic → 返回失败 `"{topic} 此主题已订阅"`（用 `ConcurrentDictionary` 记录已订阅主题）；
> - 消费者**懒创建**：首个 `ConsumeAsync` 时以该 topic 初始化消费者（RocketMQ `PushConsumer.Build()` 强制非空初始订阅；Kafka `Subscribe(多主题)` 会**自动取消之前的订阅**——每次订阅必须传**当前全部主题的快照** `TopicArray.Keys.ToList()`）；
> - 轮询/回调任务只在首次消费时启动一次（锁内判断，防并发重复启动）。
>
> **★ SDK 回调线程模型适配（RocketMQOperate.cs:279）：**
> - **同步回调**（如 RocketMQ `IMessageListener.Consume`）：推送用 fire-and-forget `_ = operate.OnDataEventHandlerAsync(...)`，异常不得逸出回调（返回 `FAILURE` 让 Broker 重投），**不要**同步 `.GetAwaiter().GetResult()` 等待事件（async void 处理器会死锁）；
> - **异步回调/轮询**（MQTT `ApplicationMessageReceivedAsync`、Kafka 轮询）：直接 `await OnDataEventHandlerAsync(...)`；
> - 消费异常（Broker 持续不可达）建议 `Task.Delay(1000)` 退避，避免热点空转（KafkaOperate.cs:138）。

#### 8.3.6 UnConsumeAsync — 取消消费

| 约束 | 值 |
|------|-----|
| 前置检查 | GetStatusAsync |
| 必须操作 | 取消 Token，停止消费循环，释放消费者 |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> UnConsumeAsync(string topic, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        consumeToken?.Cancel();
        consumer?.Dispose();
        consumer = null;
        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

> **★ 幂等与"部分取消"语义（参考实现 KafkaOperate.cs:458 / RocketMQOperate.cs:231）：** 参考模板每取消一个主题就销毁整个消费者，**只适用于单主题场景**；多主题并发消费时必须按参考实现模式：
> - 主题未订阅 → 返回失败 `"{topic} 此主题不存在"`；
> - **先 `Unsubscribe(topic)` 再从集合移除**（SDK 抛异常时集合保留，重试仍可再次取消）；
> - 取消后**仍有其他主题** → 仅重写订阅剩余主题快照（Kafka）或仅移除集合（RocketMQ），**不销毁消费者**；
> - 取消后**无剩余主题** → 停止轮询（Cancel tokenSource）+ 关闭并销毁消费者（`Close()` 后实例不可复用，置 null，由下次 `ConsumeAsync` 幂等重建；RocketMQ 摘除引用后 `DisposeAsync` 出锁执行）；
> - 全程在异步锁内变更状态，`EndOperateAsync` 放锁外。

### 8.4 数据类契约

```csharp
public class XxxMqData
{
    public class Basics   // 注意：MQ 插件 Basics 是独立类（非 SubscribeData.SCData），无 HandleInterval/ChangeOut 等订阅字段
    {
        [Category("基础数据")]
        [Description("唯一标识符")]
        public string SN { get; set; } = Guid.NewGuid().ToUpperNString();   // 必须：用于 ISns 匹配/config 文件名

        [Description("Broker 地址")]
        [Verify(@"正则", "提示")]
        public string? IpAddress { get; set; } = "127.0.0.1";

        [Description("端口")]
        public int Port { get; set; } = 6688;

        /// <summary>
        /// 响应类型（必配！驱动 ConsumeAsync 的推送格式，见 §8.3.5）
        /// </summary>
        [Description("响应类型")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        [Display(true, true, true, ParamModel.dataCate.select)]
        public ResponseType ResponseType { get; set; } = ResponseType.Content;

        // ── AI 定义的连接参数（认证凭据、消费组、SSL 开关等）──
    }
}
```

> **★ `ResponseType` 是 IMq 数据类的必配字段（Kafka/RocketMQ/MQTT 参考实现均有）：** `Snet.Model.@enum.ResponseType` 三值：
> - `Bytes` — 消费推送 `byte[]`；
> - `Content` — 消费推送 `string`（默认）；
> - `ContentWithTopic` — 消费推送 `ResponseModel(Topic, Content)`（`Snet.Model.data`，`ToString()` 为 JSON）。
> 枚举带 `[JsonConverter(typeof(JsonStringEnumConverter))]` + `[Display(true, true, true, ParamModel.dataCate.select)]` 才能在 UI 下拉展示。

> **⚠️ IMq 插件不需要 `ProtocolType` 属性** —— 协议类型标记（`AutoAllocatingTag`/`AutoAllocating`）是 **IDAQ 插件**的概念（见第 3.3 节），用于设备多协议切换；IMq 插件一个类对应一个消息系统，无协议切换需求，参考实现 Snet.Kafka/Snet.RabbitMQ 均无此属性。

### 8.5 完整 IMq 插件模板（AI 填写连接/收发逻辑）

```csharp
using Snet.Core.@abstract;
using Snet.Log;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Model.@interface;
using Snet.Utility;
using System.Collections.Concurrent;  // ConcurrentDictionary（订阅主题集合）
using System.ComponentModel;           // [Category] / [Description]
using System.Text;
using System.Text.Json.Serialization;  // [JsonConverter] / JsonStringEnumConverter
using static XxxNamespace.XxxMqData;
using static Snet.Model.data.ParamModel;   // propertie 类

namespace XxxNamespace
{
    public class XxxMqOperate : MqAbstract<XxxMqOperate, Basics>, IMq
    {
        protected override string CN => "【AI 填写中文名称】";
        protected override string CD => "【AI 填写中文描述】";

        public XxxMqOperate() : base() { LanguageHandler(); }
        public XxxMqOperate(Basics basics) : base(basics) { LanguageHandler(); }

        private void LanguageHandler()
        {
            OnLanguageEventAsync -= LanguageEventAsync;
            OnLanguageEventAsync += LanguageEventAsync;
        }
        private Task LanguageEventAsync(object? sender, EventLanguageResult e)
        {
            switch (e.Language ??= Snet.Model.@enum.LanguageType.zh)
            {
                case Snet.Model.@enum.LanguageType.zh: /* 中文资源切换 */ break;
                case Snet.Model.@enum.LanguageType.en: /* 英文资源切换 */ break;
            }
            return Task.CompletedTask;
        }

        // ═══ 内部字段 ═══
        // 【AI：替换为实际客户端类型（如 IMqttClient/IProducer<Null,string>），object 无法调用其 Dispose】
        private IDisposable? producer;   // 生产者客户端（基类 IDisposable 保证 OffAsync 中的 Dispose 可编译）
        private IDisposable? consumer;   // 消费者客户端
        private CancellationTokenSource? consumeToken;
        private bool IsOpen { get; set; }        // 已连接（SDK 状态不可读时自管标志，§8.7 第 6 条）
        private bool IsClosing { get; set; }     // 关闭中（OffAsync 进行中，GetStatusAsync 三态用）
        private readonly ConcurrentDictionary<string, bool> TopicArray = new();  // 已订阅主题（幂等判断 + 快照重订阅）
        private readonly SemaphoreSlim AsyncLock = new SemaphoreSlim(1, 1);      // 异步锁：消费者/生产者生命周期（§8.7 第 3 条）

        public override async Task<OperateResult> OnAsync(CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                // 【AI 在此实现连接 Broker】

                IsOpen = true;
                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                await OffAsync(true, token);
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                if (!hardClose)
                {
                    var status = await GetStatusAsync(token);
                    if (!status.GetDetails(out string? message))
                        return await EndOperateAsync(false, message, token: token);
                }

                // ★ 尽力清理、不中断（§8.3.2）：每段独立 try/catch，异常只记录；先置空引用再释放
                IsOpen = false;
                IsClosing = true;
                Exception? disposeException = null;
                try { await AsyncLock.WaitAsync(token); }
                catch (Exception ex) { disposeException ??= ex; }
                try
                {
                    consumeToken?.Cancel(); consumeToken?.Dispose(); consumeToken = null;
                    consumer = null;      // 摘除引用
                    producer = null;
                    TopicArray.Clear();
                }
                finally { AsyncLock.Release(); }
                IsClosing = false;
                try { /* consumer?.DisposeAsync(); 长 Dispose 出锁执行 */ }
                catch (Exception ex) { disposeException ??= ex; }
                try { producer?.Dispose(); }
                catch (Exception ex) { disposeException ??= ex; }
                producer = null;

                // 【AI 在此实现断开逻辑】

                if (disposeException != null)
                    return await EndOperateAsync(false, disposeException.Message, exception: disposeException, token: token);
                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default)
        {
            // ★ 三态 + methodName 显式传参写法（§8.3.3）
            return await EndOperateAsync(IsOpen, IsOpen ? "已连接" : (IsClosing ? "关闭中" : "未连接"),
                logOutput: false, methodName: await BegOperateAsync(token), token: token);
        }

        public override async Task<OperateResult> ProduceAsync(string topic, byte[] content, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                // 【AI 在此实现：向 topic 发布 content】

                return await EndOperateAsync(true, resultData: /* 发送结果 */, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        public override async Task<OperateResult> ConsumeAsync(string topic, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                // ★ 幂等 + 懒创建 + 锁内复查（§8.3.5）：消费者在首个 ConsumeAsync 时创建；
                // 已订阅返回失败；轮询任务仅首次启动
                bool success = true;
                string? resultMessage = null;
                await AsyncLock.WaitAsync(token);
                try
                {
                    if (!IsOpen)
                        (success, resultMessage) = (false, "未打开");
                    else if (!TopicArray.TryAdd(topic, true))
                        (success, resultMessage) = (false, $"{topic} 此主题已订阅");
                    else
                    {
                        // 【AI：确保消费者存在并订阅 topic（Kafka 需传全部主题快照）】
                        if (consumeToken == null)
                        {
                            consumeToken = new CancellationTokenSource();
                            _ = Task.Run(async () =>
                            {
                                while (!consumeToken.Token.IsCancellationRequested)
                                {
                                    // 【AI：收到消息后按 §8.3.5 三分支模板推送】
                                }
                            }, consumeToken.Token);
                        }
                    }
                }
                finally
                {
                    AsyncLock.Release();
                }
                return await EndOperateAsync(success, resultMessage, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        public override async Task<OperateResult> UnConsumeAsync(string topic, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                // ★ 幂等 + 部分取消（§8.3.6）：先 Unsubscribe 再移除；仍有主题则保留消费者，无主题才销毁
                bool success = true;
                string? resultMessage = null;
                await AsyncLock.WaitAsync(token);
                try
                {
                    if (!TopicArray.ContainsKey(topic))
                        (success, resultMessage) = (false, $"{topic} 此主题不存在");
                    else
                    {
                        TopicArray.TryRemove(topic, out _);
                        // 【AI：consumer.Unsubscribe(topic)；若 TopicArray 为空 → 停轮询 + 销毁消费者并置 null】
                    }
                }
                finally
                {
                    AsyncLock.Release();
                }
                return await EndOperateAsync(success, resultMessage, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }
    }
}
```

### 8.6 MQ 插件打包与部署

**打包（与 DAQ 插件相同）：**

```bash
dotnet publish -c Release -o ./publish
Compress-Archive -Path ./publish/* -DestinationPath MyMqPlugin.zip
# → Daq 工具 → 插件设置 → 上传 ZIP
```

**部署后配置注册**

> DAQ 的 WPF 和 Web 宿主按 `PluginList.json` 加载程序集，按 `PluginConfig.json` 恢复配置。通过插件设置新增配置并绑定到项目地址后，设备运行时使用 `MqHandler.CreateScoped`，首次操作时按类名和参数创建连接。只复制单个参数文件无法补齐清单和项目绑定，见 [宿主联调](host-integration.md)。

```json
// config/mq/{完整命名空间}.{类名}.{SN}.Mq.Config.json
// 示例：config/mq/XxxNamespace.XxxMqOperate.my-mq.Mq.Config.json
{
  "SN": "my-mq",
  "IpAddress": "127.0.0.1",
  "Port": 6688
}
```

参数文件保存 `Basics` 的 JSON。单独使用 `Snet.Core.mq.MqOperate` 时，按 `MqData.LibFolder` 和 `LibConfigFolder` 检索插件及配置，默认在程序目录的 `lib/mq` 和 `config/mq`。`26.357.1` 的 `MqOperate.Monitor.cs` 初次扫描按 `ConfigFormat` 匹配，新增或变更事件从文件名取首个包含 `Operate` 的点分段作为类名。分别验证首次启动与监听更新。

### 8.7 IMq 插件开发实战要点（踩坑提炼）

> 基于 Snet.RocketMQ（RocketMQ.Client 5.2.1）真实开发总结，适用于所有 Broker 型 MQ 插件（Kafka/RocketMQ/RabbitMQ 等）。

1. **Basics 不需要 `ProtocolType` 属性** —— 协议类型标记是 IDAQ 插件的概念（第 3.3 节），IMq 插件一个类对应一个消息系统，无多协议切换需求（见 8.4 注意事项）。

1. **状态判断统一走 `GetStatusAsync`** —— Produce/Consume/UnConsume 入口一律 `if (!(await GetStatusAsync(token)).GetDetails(out string? msg)) return await EndOperateAsync(false, msg, token: token);`，禁止直接读私有状态字段（绕开 GetStatusAsync 会破坏一致性，且漏掉"关闭中"等中间态）。**仅锁内复查可直读私有标志**（临界区内调 GetStatusAsync 会重入等锁死锁，见第 4 条）。

2. **消费者懒创建** —— 部分 SDK（如 RocketMQ.Client 的 `PushConsumer`）`Build()` 强制要求非空初始订阅集合，无法在 OnAsync 预建消费者。解决：**首个 ConsumeAsync 时以该 topic 初始化消费者**，后续 `Subscribe(topic, filter)` 动态加主题；用 `ConcurrentDictionary<string, FilterExpression>` 记录已订阅主题（含"此主题已订阅/不存在"幂等判断）。

3. **异步锁保护消费者生命周期** —— SDK 的 Build/Subscribe/Dispose 多为异步网络调用，`lock` 不可用。用 `SemaphoreSlim(1,1)` + `await WaitAsync(token)`；**锁内只变更状态，EndOperateAsync 等日志/语言 IO 放锁外**，避免放大锁持有时间。

4. **OffAsync 与 ConsumeAsync 竞态** —— Off 释放消费者与 Consume 重建消费者并发会泄漏消费者。修复模式：OffAsync 开头**先置 `IsOpen=false` 关闭入口** → 锁内释放 consumer/producer → finally 兜底置空字段并复位 IsOpen；ConsumeAsync **锁内复查 `IsOpen`**。

5. **SSL 默认开启陷阱** —— 部分客户端（RocketMQ.Client `ClientConfig`）默认 `EnableSsl(true)`，本地自建无 TLS 的 Broker 连接即失败。Basics 提供 `SslEnabled`（bool）开关，默认 false。

6. **SDK 状态不可读时自管标志** —— RocketMQ `Client.State` 是 internal，插件无法读取；与 Kafka 一致用自管 `IsOpen` 标志，GetStatusAsync 直接返回（禁止 try/catch）。

7. **同步消费回调的异常兜底** —— 部分 SDK 的监听器是同步接口（RocketMQ `IMessageListener.Consume` 返回 `ConsumeResult`）。**推送用 fire-and-forget `_ = operate.OnDataEventHandlerAsync(...)`**（参考实现 RocketMQOperate.cs:298），**不要**同步 `.GetAwaiter().GetResult()` 等待事件处理（async void 处理器会死锁，且阻塞 SDK 消费线程）；**异常不得逸出回调**：外层 catch 返回 `ConsumeResult.FAILURE`（让 Broker 按重试策略重投），通知事件本身再包一层 try/catch。

8. **凭据成对校验** —— 有认证的插件（AccessKey/SecretKey）在 OnAsync 开头校验两者同时为空或同时非空，缺失即 fail-fast。

9. **重试/回滚语义** —— UnConsume 先 `Unsubscribe` 再移除本地集合（SDK 抛异常时集合保留，重试仍可取消）；Consume 的 `Subscribe` 失败发生在路由查询阶段（SDK 订阅集合无变化），重试幂等。

10. **消费推送三分支统一模板** —— Kafka/RocketMQ/MQTT 三个参考实现的消费推送**完全一致**：`switch (basics.ResponseType)` 三分支（`Bytes`→`byte[]` / `Content`→`string` / `ContentWithTopic`→`ResponseModel`），直接照抄（见 §8.3.5）。`Basics.ResponseType` 是**必配字段**（默认 `Content`），驱动推送格式（见 §8.4）。

11. **OffAsync 尽力清理、不中断** —— 关闭是兜底路径（OnAsync 失败也会调 `OffAsync(true)`），任何一步释放异常都不得阻止后续清理与状态复位。参考实现（KafkaOperate.cs:355）逐段独立 try/catch + `disposeException` 收集，末尾统一返回；RocketMQ 锁内只摘引用、长 `DisposeAsync` 出锁执行（见 §8.3.2）。

12. **GetStatusAsync 三态 + Beg/End 方法配对** —— 关闭是异步长操作，期间返回"关闭中"而非"未连接"（RocketMQ `IsClosing`，见 §8.3.3）；单行返回写法用 `methodName: await BegOperateAsync(token)` 显式传方法名。**`EndOperateAsync` 必须与 `BegOperateAsync` 同一方法内配对**：计时器按 `{TAG}.{methodName}` 查找，逻辑抽到私有辅助方法时禁止在辅助方法内 End（否则 ValueStopwatch 未初始化异常），应返回结果由契约方法统一 End。

13. **Kafka `Subscribe` 会取消旧订阅** —— Confluent.Kafka 的 `consumer.Subscribe(集合)` 以新集合整体替换订阅。多主题订阅必须每次传**当前全部主题的快照** `TopicArray.Keys.ToList()`；取消部分主题后同样重写剩余主题快照（见 §8.3.6）。

14. **消费异常退避** —— 消费轮询中 Broker 持续不可达时，异常路径 `Task.Delay(1000)` 退避再继续（KafkaOperate.cs:138），避免热点空转；取消流程中消费者被释放引发的异常在 `IsCancellationRequested` 时静默退出。

---
