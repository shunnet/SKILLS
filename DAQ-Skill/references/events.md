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

```csharp
public class EventDataResult : ResultModel
{
    public bool Status { get; set; }      // 状态
    public string Message { get; set; }   // 消息
    public object ResultData { get; set; } // 结果数据

    // 获取泛型数据
    public T? GetSource<T>();

    // 获取详情
    public bool GetDetails<T>(out T? resultData);
}
```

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

> 异步事件处理器由框架通过 `EventingWrapperAsync<T>` 顺序 `await` 执行，每个处理器异常被独立捕获，不会影响其他订阅者或轮询循环。

---

## 13. 最佳实践

### 13.1 错误处理模板

```csharp
using var operate = await XxxOperate.InstanceAsync(config);
OperateResult result = await operate.OnAsync();
if (!result.Status)
{
    LogHelper.Fatal($"连接失败: {result.Message}");
    return;
}

try
{
    result = await operate.ReadAsync(address);
    if (result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
        {
            if (kv.Value.Quality == QualityType.Normal)
                ProcessData(kv.Key, kv.Value.ResultValue);
            else
                LogHelper.Warning($"数据异常: {kv.Key} Q={kv.Value.Quality}");
        }
    }

    operate.OnDataEventAsync += async (sender, e) =>
    {
        if (!e.Status) return;
        var d = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
        if (d != null)
        {
            foreach (var kv in d)
                ProcessData(kv.Key, kv.Value.ResultValue);
        }
        await Task.CompletedTask;
    };
    await operate.SubscribeAsync(address);
}
finally
{
    await operate.OffAsync();
}
```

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
