## 12. 事件模型

> 采集设备通过事件机制推送数据，外部通过订阅事件接收数据。
> **每个事件都有同步和异步两个版本**，推荐使用异步事件进行 I/O 密集型处理。

### 12.1 事件类型

| 同步事件 | 异步事件 | 触发时机 | 数据类型 |
|----------|----------|----------|----------|
| `OnDataEvent` | `OnDataEventAsync` | 订阅数据到达时 | `EventDataResult` |
| `OnInfoEvent` | `OnInfoEventAsync` | 状态变化/告警时 | `EventInfoResult` |
| `OnLanguageEvent` | `OnLanguageEventAsync` | 语言切换时 | `EventLanguageResult` |

> **推荐：** 同步事件用于简单日志/打印，异步事件用于数据库写入、HTTP 转发等 I/O 操作。

### 12.2 EventDataResult

`EventDataResult` 继承 `ResultModel`。直接使用 `Snet.Model.data` 的模型，先看 `Status`、`Message`，再检查 `ResultData` 的运行时类型。`GetSource<T>()` 和 `GetDetails<T>(out T? resultData)` 适合已知结果类型的驱动。下方 §12.3–12.4 是单字典订阅片段，混合批次和完整点值校验看 §13.1。

### 12.3 订阅数据示例（异步事件 — 推荐）

```csharp
// ✅ 推荐：异步数据事件（I/O 密集型处理）
siemens.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;

    // 获取数据字典
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data == null) return;

    foreach (var kv in data)
    {
        if (kv.Value.Quality == QualityType.Normal)
        {
            // 异步处理：写数据库、HTTP 转发等
            await SaveToDatabaseAsync(kv.Key, kv.Value.ResultValue);
        }
    }
};

// 异步信息事件
siemens.OnInfoEventAsync += async (sender, e) =>
{
    if (!e.Status)
        await LogHelper.WarningAsync($"告警: {e.Message}");
};
```

### 12.4 同步事件（简单场景）

```csharp
// 同步数据事件（仅适合简单日志/打印）
siemens.OnDataEvent += (sender, e) =>
{
    if (!e.Status) return;

    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data == null) return;

    foreach (var kv in data)
    {
        if (kv.Value.Quality == QualityType.Normal)
        {
            Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}");
        }
    }
};

// 同步信息事件（状态告警）
siemens.OnInfoEvent += (sender, e) =>
{
    if (!e.Status)
        LogHelper.Warning($"告警: {e.Message}");
};
```

### 12.5 异步事件调度机制

`EventingWrapperAsync<T>` 在同一轮通知内依次等待各处理器。普通异常是否继续分发取决于包装器的异常处理配置。检查具体驱动的触发入口，`CoreUnify.OnDataEventHandlerAsync` 会等待异步处理完成，`OnDataEventHandler` 只观察异步任务故障。后者可能与下一批重叠。不要用单次事件的执行顺序推断所有批次串行。高频显示可将必要字段快照交给有界队列，单独统计积压和丢弃。业务入库或确认按交付契约处理。

---

## 13. 最佳实践

### 13.1 独立调试会话的参数、订阅和故障定位

对照 [Debug 的 DaqModel](https://github.com/shunnet/Debug/blob/b3663a9b6ea5efac8fbff06168bb13409af24ecd/Snet.Iot.Debug/viewModel/DaqModel.cs) 中的 `InitBasicsData`、`GetActiveDaqAsync`、`OrganizationAddress` 和 `Daq_OnDataEventAsync`。这里讨论独立持有的驱动，借用 Daq 运行时连接时看[宿主归属](daq-host.md)。

1. **配置和驱动一一对应。** Debug 先创建 `var obj = new SimData.Basics();`，将同一实例交给参数编辑器和 `createDriver = () => new SimOperate(obj);`。首个有效命令才构造驱动，未使用就关闭时无需构造。替换整个参数对象时，旧闭包仍指向旧对象。先停旧会话，再重建工厂和驱动，或按实际驱动契约更新参数并重连。用实际连接的端点或读回结果核实参数生效。Debug 的延迟构造依赖 UI 单线程，多个调用方共享会话时需串行化创建、参数替换和释放。
2. **输入错误先返回。** 读、订阅和退订在创建驱动前检查地址、编码与长度，数组长度先按整数检查再转 `ushort`，协议还有自己的上限。写入走 `WriteModel`，另验值与类型。点位 SN、设备 SN 和协议地址分开，持久身份使用稳定 ID，勿依赖会随语言改变的标题。
3. **接收要早于订阅。** `OnAsync(token)` 成功后挂数据、信息处理器，再等待 `SubscribeAsync(points, token)`。启动期诊断需要更早挂信息事件。区分连接状态、订阅请求结果、首批回调和每点质量。持续采集要保持会话存活，不能在订阅返回后立即退出作用域。

以下是从 Debug 提炼的独立 C# 类，只依赖 `Snet.Model`。读和订阅共用同一套点表与结果检查。调用方传入已连接的 `IDaq`，持有者负责关闭。这里构造的是实际地址，模拟点还需按[模拟库示例](plc-opc.md)指定虚拟地址类型。

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Model.@interface;
using Batch = System.Collections.Concurrent.ConcurrentDictionary<string, Snet.Model.data.AddressValue>;

public static class DaqSamples
{
    // 可在创建驱动前完成。校验通过后才将长度转换为协议字段。
    public static Address Point(string pointId, string name, DataType type, int length, EncodingType encoding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (length is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(length));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (!Enum.IsDefined(encoding)) throw new ArgumentOutOfRangeException(nameof(encoding));
        return new Address(new AddressDetails(name, type, (ushort)length, encoding) { SN = pointId });
    }

    // 一次读返回 OperateResult，数据事件传入 EventDataResult，两者都派生自 ResultModel。
    public static IEnumerable<KeyValuePair<string, AddressValue>> Points(ResultModel result)
    {
        if (!result.Status) throw new InvalidOperationException(result.Message);
        IEnumerable<Batch> batches = result.ResultData switch
        {
            Batch one => new[] { one },
            List<Batch> many => many,
            _ => throw new InvalidOperationException("当前驱动未返回点值字典或批次列表。")
        };
        foreach (var batch in batches)
            foreach (var pair in batch) yield return pair;
    }

    // 单点读取必须找到目标键。保留失败原因，避免把坏质量或缺失值替换为零。
    public static async Task<object?> ReadOneAsync(IDaq driver, Address point, CancellationToken token)
    {
        if (point.AddressArray is not { Count: 1 }) throw new ArgumentException(nameof(point));
        string key = point.AddressArray[0].AddressName;
        var result = await driver.ReadAsync(point, token);
        token.ThrowIfCancellationRequested();
        foreach (var pair in Points(result))
        {
            if (pair.Key != key) continue;
            if (pair.Value.Quality != QualityType.Normal)
                throw new InvalidOperationException($"{key} / {pair.Value.Quality} / {pair.Value.Message}");
            return pair.Value.ResultValue;
        }
        throw new KeyNotFoundException(key);
    }
}
```

#### 用 Sim 验证点表和质量

在引用 `Snet.Sim` 和上述 `DaqSamples` 的项目中，以下可作为独立的顶级程序。先用静态点验证读值与质量。静态表示初始化后保持值，无需假定初始值是某个常数。`OffAsync` 第一位置参数是 `bool hardClose`，传令牌时明确写 `token:`。

```csharp
using System;
using System.Threading;
using Snet.Model.@enum;
using Snet.Model.@interface;
using Snet.Sim;

using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var point = DaqSamples.Point("v1", "sample", DataType.Int32, 1, EncodingType.ANSI);
point.AddressArray[0].AddressType = AddressType.VirtualStatic;
await using IDaq driver = new SimOperate(new SimData.Basics());
var opened = await driver.OnAsync(limit.Token);
limit.Token.ThrowIfCancellationRequested();
if (!opened.Status) throw new InvalidOperationException(opened.Message);
try
{
    Console.WriteLine(await DaqSamples.ReadOneAsync(driver, point, limit.Token));
}
finally
{
    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var stopped = await driver.OffAsync(token: cleanup.Token);
    if (!stopped.Status) Console.Error.WriteLine(stopped.Message);
}
```

动态点由后台任务生成值。`26.357.1` 的 `VirtualDynamic_RandomScope` 首次立即读取可能出现操作成功但单点质量为 `Exception`。复用同一会话和点表，在限时内等有效样本，区分尚无首值、地址非法和持续坏质量。不要将所有异常无限重试，或在每次失败时重建驱动。

| 现象 | 检查与处理 |
| --- | --- |
| 已连接，只有部分批次显示 | `GetDetails<T>` 的返回值代表操作状态，即使返回成功仍要检查输出类型和空值。Debug 同时处理单字典和字典列表。用 `DaqSamples.Points(e)` 遍历时在回调边界记录失败，逐点检查质量。整体失败仍可能附带部分明细，应保留原始结果供诊断。 |
| 重连后日志重复、关闭后仍有回调 | 在同一会话串行执行启停和重绑。对同一委托先解绑再绑定。Debug 的交互日志还持有底层 `LogNet.BeforeSaveToFile`，切换连接时要从**旧日志实例**解绑。不要假定每种驱动都提供 `BinaryCommunication`。 |
| 退订后再次订阅失败 | 保存实际订阅成功的点表，勿从已经修改的输入重新拼出退订目标。用同一驱动等待 `UnSubscribeAsync(points, token)`，检查结果。回归时复用原点表再订阅和试读，确认点表未被清空。 |
| 退出后仍有后台任务 | 停止接收新命令，等在途操作收尾，解绑事件，清理订阅，再等待持有者的 `DisposeAsync()`。可重启场景用 `OffAsync` 并检查状态。清理使用独立的限时令牌，勿把已经取消的令牌一路传到退订。驱动释放失败时仍在 `finally` 收掉消息与图表任务。 |

### 13.2 ISns 格式速查

```
DAQ → MQTT:    "Snet.Mqtt.client.MqttClientOperate.{SN}"
DAQ → Kafka:   "Snet.Kafka.KafkaOperate.{SN}"
DAQ → RabbitMQ:"Snet.RabbitMQ.RabbitMQOperate.{SN}"
DAQ → NetMQ:   "Snet.NetMQ.NetMQOperate.{SN}"
DAQ → Netty:   "Snet.Netty.client.NettyClientOperate.{SN}"
```

### 13.3 性能建议

- 频繁采集用 `IsPersistentConnection = true`（长连接）
- 实时数据用订阅模式优于轮询
- 数据量大时用 `GetSimplify()` 减少序列化开销
- `ContentFormat` 尽量简洁，减少网络传输

---

## 14. 技能关联

> **本技能覆盖不了的协议？** → 用 PluginDev-Skill 开发自定义插件，打包 ZIP 上传 Daq 工具热插拔加载。
>
> **已覆盖 NuGet 包：** 西门子/Modbus/三菱/欧姆龙/东方马达/汇川/OPC UA Client+Server/OPC DA/罗克韦尔/台达/基恩士/科伺(Kossi)/松下/倍福/GE/安川/英威腾/麦格米特/宇电(YuDian)/西蒙(Cimon)/发那科(Fanuc)/永宏(Fatek)/富士(Fuji)/LS产电(LSis)/理化(RKC)/丰田(Toyota)/图尔克(Turck)/丰炜(Vigor)/维控(WeCon)/信捷(XinJE)/山武(Yamatake)/横河(Yokogawa)/数据库/TEP/自由协议/模拟库/PQDIF(电力电表：DLT645/DLT698/CJT188/DTSU6606)。
>
> **Snet.Driver 底层模式（未单列厂商封装包）：** Knx(楼宇自动化)/OpenProtocol(拧紧枪)/Sick(条码扫描)/Geniitek(振动传感器)/IDCard(身份证读卡器)/Toledo(称重)/IEC104(底层电力远动；统一接入另见Snet.PQDIF)/ShineIn Light(光源)/DAM3601(温控)。**不在列表中？** PluginDev-Skill 定义插件开发契约，AI 根据协议描述自动生成插件代码。

---
