## 4. 数据模型 API 速查

### 4.1 OperateResult（所有操作返回值）

```csharp
// 同步调用
OperateResult result = operate.On();

// ✅ 推荐：异步调用
OperateResult result = await operate.OnAsync();

// 检查成功
bool ok = result.Status;         // true=成功, false=失败
string msg = result.Message;     // 状态描述
int ms = result.RunTime;         // 执行耗时(ms)

// 获取泛型结果数据
var data = result.GetSource<ConcurrentDictionary<string, AddressValue>>();

// 获取详情
if (result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var dict))
{
    // dict 包含所有点位数据
}

// 所有 Async 方法都接受 CancellationToken
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
OperateResult result = await operate.ReadAsync(address, cts.Token);
```

### 4.2 AddressValue（单个点位的值）

```csharp
AddressValue av = data["DB1.0"];

object? value = av.ResultValue;   // 解析后的值
object? raw = av.OriginalValue;   // 原始字节
QualityType q = av.Quality;       // 数据质量
string? msg = av.Message;         // 详细信息
DateTime t = av.Time;             // 采集时间

// 类型转换
int i = Convert.ToInt32(av.ResultValue);
float f = Convert.ToSingle(av.ResultValue);
bool b = Convert.ToBoolean(av.ResultValue);
string s = av.ResultValue?.ToString();

// 精简传输模型
AddressValueSimplify sim = av.GetSimplify();
// sim.Add=地址, sim.VAL=值(JSON), sim.Q=质量, sim.Ts=时间戳Ticks
```

### 4.3 QualityType（数据质量）

| 值 | 枚举 | 含义 | 是否可用 |
|----|------|------|----------|
| -1 | `None` | 尚未处理 | ❌ |
| 0 | `Exception` | 异常 | ❌ |
| 1 | `Normal` | **正常**（自动触发 MQ 转发） | ✅ |
| 2 | `DataTypeError` | 数据类型错误 | ❌ |
| 3 | `ParseUnknown` | 解析成功但正确性未知（也会触发 MQ 转发） | ⚠️ |
| 4 | `ParseError` | 解析错误 | ❌ |

### 4.4 AddressDetails（地址配置）

```csharp
new AddressDetails
{
    SN = "唯一标识",                // 机台号/组名/车间/厂（不设置则默认随机 GUID）
    AddressName = "DB1.0",           // PLC 地址（必填！）
    AddressDataType = DataType.Int32,// 数据类型
    AddressType = AddressType.Reality, // Reality=实际, VirtualStatic/DynamicRandom...
    IsEnable = true,                 // false=跳过采集
    Length = 1,                      // 数组长度
    EncodingType = null, // 编码（String时使用；null→UTF8，26.235.x 起构造器默认即 null）
    AddressDescribe = "描述说明",    // 描述
    AddressAnotherName = "别名",     // 别名

    // 消息中间件转发（订阅时自动转发）
    AddressMqParam = new AddressMq { ... },

    // 反射解析（对采集值进行二次加工）
    AddressParseParam = new AddressParse { ... },
}
```

### 4.5 DataType（数据类型）

| 基本类型 | 数组类型 | C# 类型 | 字节 |
|----------|----------|---------|------|
| `Bool` | `BoolArray` | `bool` | 1 |
| `Int16`/`Short` | `Int16Array`/`ShortArray` | `short` | 2 |
| `UInt16`/`Ushort` | `UInt16Array`/`UshortArray` | `ushort` | 2 |
| `Int32`/`Int` | `Int32Array`/`IntArray` | `int` | 4 |
| `UInt32`/`Uint` | `UInt32Array`/`UintArray` | `uint` | 4 |
| `Int64`/`Long` | `Int64Array`/`LongArray` | `long` | 8 |
| `UInt64`/`Ulong` | `UInt64Array`/`UlongArray` | `ulong` | 8 |
| `Float`/`Single` | `FloatArray`/`SingleArray` | `float` | 4 |
| `Double` | `DoubleArray` | `double` | 8 |
| `String` | — | `string` | n×编码宽（ANSI=GBK/GB2312 1 字节 26.235.x 起、ASCII=1、Unicode=2、BigEndianUnicode=2、UTF32=4、BigEndianUTF32=4；默认 UTF8=1） |
| `ByteArray` | — | `byte[]` | n |
| `Char` | — | `char` | 2 |
| `Date` / `Time` / `DateTime` | — | `DateTime` | — |
| `None` | — | `object`（原始值直通） | — |

> **编码自动注册（26.236.x 起）：** `DaqAbstract`/`CoreExtend`/`BytesHandler`/`PackerHandler` 的静态构造函数均注册 `CodePagesEncodingProvider`——GB2312/GBK(936) 与 GB18030(54936) 一经使用即解析，组包/解包 GB2312 编码字符串**无需**手动 `Encoding.RegisterProvider`（`BytesHandler`/`PackerHandler` 单独实例化亦生效）。

### 4.6 DataFormat（字节序）

```csharp
DataFormat.CDAB  // 默认，最常见
DataFormat.ABCD  // 大端序
DataFormat.BADC  // 字节交换
DataFormat.DCBA  // 完全反转
```

---
