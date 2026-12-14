## 3. 数据类契约

### 3.1 基础数据类

> **异步兼容：** Basics 字段同时支持同步和异步事件处理模式，`HandleInterval` 等字段在 async 订阅轮询中同样生效。

```csharp
public class XxxData
{
    public class Basics : SubscribeData.SCData   // ← 必须继承
    {
        // ── 必须：唯一标识符 ──
        [Category("基础数据")]
        [Description("唯一标识符")]
        public string SN { get; set; } = Guid.NewGuid().ToUpperNString();

        // ── 连接参数（AI 根据协议自行定义）──
        [Description("Ip地址")]
        [Verify(@"正则", "提示")]
        [Display(true, true, true, ParamModel.dataCate.text)]
        public string? IpAddress { get; set; } = "127.0.0.1";

        // ── 必须：协议类型 ──
        [Description("协议类型")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        [AutoAllocatingTag(typeof(ProtocolType))]  // ← 用此属性标注
        [Display(true, true, true, ParamModel.dataCate.select)]
        public ProtocolType ProtocolType { get; set; } = ProtocolType.XxxProtocol;
    }

    // ── 必须：协议枚举 ──
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProtocolType
    {
        [Description("协议中文描述")]
        [AutoAllocating(new string[] {
            "SN",              // 必须
            "HandleInterval",  // 必须
            "ChangeOut",       // 必须
            "AllOut",          // 必须
            "TaskNumber",      // 必须
            // ... AI 定义的连接参数
        })]
        XxxProtocol,
    }
}
```

### 3.2 继承得来的字段（无需声明）

`SubscribeData.SCData` 自动提供（**位于 `Snet.Core.subscription.SubscribeData.SCData`，不在 Snet.Model**）：

| 字段 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `HandleInterval` | `int`（**`virtual`**） | 1000 | 订阅轮询间隔(ms)；**已改为 virtual 可被你的 Basics 覆写**（如数据库插件 override 为 10000 实现 10 秒采集一次） |
| `ChangeOut` | `bool` | true | 仅变化时输出；true=只抛变化项，false=实时全量输出 |
| `AllOut` | `bool` | false | 变化项与未变项一同抛出；当 ChangeOut 为 true 时生效，确保此批数据完整性 |
| `TaskNumber` | `int` | 5 | 并行任务数，一个任务属于一个队列 |

**HandleInterval 重写示例（你的 Basics 中）：**
```csharp
[Description("采集间隔")]
[Unit("ms")]
public override int HandleInterval { get; set; } = 10000;  // 覆写默认 1000ms
```

### 3.3 属性标注速查

| Attribute | 用途 | 示例 |
|-----------|------|------|
| `[Category("分类")]` | Daq UI 分组 | `[Category("基础数据")]` |
| `[Description("描述")]` | 字段标签+提示 | `[Description("Ip地址")]` |
| `[Display(use, show, mustFillIn, cate)]` | UI 显示控制（**参数顺序：Use, Show, MustFillIn, DataCate**） | `[Display(true,true,true,text)]` |
| `[Unit("单位")]` | 字段单位 | `[Unit("ms")]` |
| `[Verify(@"正则","提示")]` | 输入验证 | `[Verify(@"^\d+$","必须为数字")]` |
| `[AutoAllocatingTag(typeof(Enum))]` | 协议类型标记 | 仅 ProtocolType 用 |
| `[AutoAllocating(string[])]` | 协议参数列表 | 协议枚举每个值用 |
| `[JsonConverter(typeof(JsonStringEnumConverter))]` | JSON枚举序列化 | 枚举类型用 |

---

## 4. SubscribeOperate — 订阅管理

由 `Snet.Core.subscription.SubscribeOperate` 提供：

```csharp
private SubscribeOperate? subscribeOperate;

// 异步启动订阅时（⚠️ 必须传 SubscribeData.Basics 并绑定 FunctionAsync，不能传插件 Basics！）
subscribeOperate = await SubscribeOperate.InstanceAsync(new SubscribeData.Basics()
{
    Address = address,
    ChangeOut = basics.ChangeOut,
    FunctionAsync = ReadAsync,       // 把插件的 ReadAsync 绑定为轮询读取函数
    AllOut = basics.AllOut,
    HandleInterval = basics.HandleInterval,
    SN = basics.SN,
    TaskNumber = basics.TaskNumber
});
subscribeOperate.OnDataEventAsync += OnDataEventHandlerAsync;
subscribeOperate.OnInfoEventAsync += OnInfoEventHandlerAsync;
await subscribeOperate.OnAsync();   // SubscribeOperate 自带轮询循环，无需自写 Task.Run

// 停止订阅时
subscribeOperate?.Off();
subscribeOperate = null;
```

---

## 5. VirtualAddressManage — 虚拟地址

```csharp
private VirtualAddressManage VAM = new VirtualAddressManage();

// Read 中使用
bool IsVA = false;
VAM.InitVirtualAddress(item, out IsVA);
if (IsVA)
{
    value = VAM.Read(item);  // 读取虚拟地址值
}
else
{
    // 读取实际设备
}

// Write 中使用
if (VAM.IsVirtualAddress(addressName))
    VAM.Write(addressName, value);
```

---
