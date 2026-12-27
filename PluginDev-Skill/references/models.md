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
| `TaskNumber` | `int` | 5 | 按点位名分片的处理任务数，限制在 1 到 256。读取仍为单个循环 |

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

下面的片段展示首次订阅和整轮释放，`token` 为调用方的取消令牌。先校验非空点表和区分大小写的唯一地址名。轮询器会修改自己的点位列表，传入独立的 `List<AddressDetails>`，保留调用者用于重新订阅的列表。不要复用上一轮的返回字典或原地修改已有的 `AddressValue`。

由 `Snet.Core.subscription.SubscribeOperate` 提供：

```csharp
private SubscribeOperate? subscribeOperate;

// 异步启动订阅时（⚠️ 必须传 SubscribeData.Basics 并绑定 FunctionAsync，不能传插件 Basics！）
subscribeOperate = await SubscribeOperate.InstanceAsync(new SubscribeData.Basics()
{
    Address = new Address(new List<AddressDetails>(address.AddressArray)),
    ChangeOut = basics.ChangeOut,
    FunctionAsync = ReadAsync,       // 把插件的 ReadAsync 绑定为轮询读取函数
    AllOut = basics.AllOut,
    HandleInterval = basics.HandleInterval,
    SN = basics.SN,
    TaskNumber = basics.TaskNumber
}, token);
subscribeOperate.OnDataEventAsync += OnDataEventHandlerAsync;
subscribeOperate.OnInfoEventAsync += OnInfoEventHandlerAsync;
var started = await subscribeOperate.OnAsync(token);
if (!started.Status)
{
    await subscribeOperate.DisposeAsync();
    subscribeOperate = null;
    return;
}

// 停止订阅时
if (subscribeOperate != null) await subscribeOperate.DisposeAsync();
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

### 变化判定与停止

当前源码晚于 `26.357.1`。单字典先在轮询阶段比较。关闭 `ChangeOut` 时每轮通知，开启后按 `AllOut` 选择整字典或逐点变化。字典列表的变化通知始终返回整个列表，比较忽略顺序及旧列表多出的项。`SubscribeAsync` 收到重复名会移除旧同名点并忽略本批重复项，其他有效点仍能加入，返回失败并不等于全部未生效。

只退订部分点位时调用 `UnSubscribeAsync(address, token)`，停止整轮时用 `OffAsync(hardClose: true, token: token)`，不再复用时等待 `DisposeAsync()`。读取委托必须响应自己的运行令牌。停机最多等待后台任务约 5 秒，超时不能说明外部 I/O 已停止。

### 写入边界

`DaqAbstract.WriteAsync` 的 `WriteModel` 字典重载先转换整批，再交给元组重载。任一转换失败都会返回对应点位的错误，驱动不会收到部分批次。数值使用固定区域性。`ByteArray` 字符串按十六进制处理，JSON 数组按字节解析。对象字典默认按 ASCII 构造元组。`/api/write` 请求体是以地址为键的 `WriteModel` 字典。
