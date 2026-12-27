## 6. 可选内置组件（按需使用）

以下组件需手动实例化，不是自动提供的。根据插件需求按需使用：

| 方法 | 用途 |
|------|------|
| `BegOperateAsync(token)` | 每个异步方法首行调用，初始化操作上下文 |
| `BegOperate()` | 同步版本（同步封装方法使用） |
| `EndOperateAsync(bool status, string? message=null, object? resultData=null, Exception? exception=null, bool logOutput=true, bool consoleOutput=true, CancellationToken token=default, [CallerFilePath] filePath="", [CallerMemberName] methodName="", [CallerLineNumber] lineNumber=0)` | 异步统一返回 OperateResult，自动记录耗时和日志。`logOutput: false` 完全静默（真实驱动 GetStatusAsync 即用此）；`consoleOutput: false` 仅静默控制台、文件日志仍写。末尾 3 个 `[Caller*]` 参数由编译器自动填充，无需手动传入。**重载：** `EndOperateAsync(OperateResult result, token)` 传递已有结果 |
| `EndOperate(...)` | 同步版本（同步封装方法使用） |
| `Instance(basics)` | 单例模式获取实例 |
| `CreateInstance(basics)` | 创建新实例 |
| `GetArgs()` / `GetArgsAsync(bool getBasicsParam = false)` | 获取配置参数（自动反射读取所有属性） |
| `GetSource<T>()` | 从 OperateResult 获取泛型结果数据 |
| `WAOn(WAModel)` | 启动内置 WebApi |
| `WAOff()` | 停止内置 WebApi |
| `LogOperateGet()` | 获取日志配置 |

### 6.1 进程缓存 ProcessCacheOperate

> 命名空间: `Snet.Core.cache.process`
> 进程内内存缓存，基于 `MemoryCache`，线程安全，自动过期。
> 适用于：插件内数据暂存、采集结果缓存、热点数据加速。

```csharp
using Snet.Core.cache.process;

// 创建（传入配置，可设过期时间）
ProcessCacheOperate cache = new ProcessCacheOperate(new ProcessCacheData
{
    AbsoluteExpiration = 60,   // 绝对过期（分钟），从写入算起
    SlidingExpiration = 20,    // 滑动过期（分钟），每次读取刷新
    Priority = CacheItemPriority.Normal
});

// 写入
var setResult = cache.SetCache("lastTemperature", 25.6f);

// 读取
var getResult = cache.GetCache<float>("lastTemperature");
if (getResult.Status)
{
    float temp = getResult.GetSource<float>();
}

// 删除
var removeResult = cache.RemoveCache("lastTemperature");

// 清空全部
var clearResult = cache.ClearCache();

// 释放（清空缓存 + 释放资源）
cache.Dispose();
```

**API 速查：**

| 方法 | 说明 | 返回 |
|------|------|------|
| `SetCache<T>(key, value)` | 写入/覆盖缓存 | `OperateResult` |
| `GetCache<T>(key)` | 读取缓存，`GetSource<T>()` 取值 | `OperateResult` |
| `RemoveCache(key)` | 删除指定缓存 | `OperateResult` |
| `ClearCache()` | 清空所有缓存 | `OperateResult` |
| `Dispose()` | 清空并释放 | `void` |

### 6.2 共享缓存 ShareCacheOperate

> 命名空间: `Snet.Core.cache.share`
> 跨进程共享内存缓存，基于 `MemoryMappedFile` + 全局 Mutex。
> 适用于：多个插件进程间数据共享、跨进程热数据交换。

```csharp
using Snet.Core.cache.share;

// 创建（指定缓存文件路径和大小）
ShareCacheOperate share = new ShareCacheOperate(new ShareCacheData
{
    Path = System.IO.Path.GetTempPath(),  // 缓存文件目录
    Name = "MyPlugin-Cache.dat",          // 缓存文件名
    MapName = "MyPlugin-Cache",            // 内存映射名称（跨进程标识）
    WholeSize = 1024 * 1024 * 10,         // 总大小 10MB
    IndexSize = 1024 * 1024 / 2,          // 索引区大小 512KB
});

// 写入
byte[] data = System.Text.Encoding.UTF8.GetBytes("共享数据");
share.SetCache("sharedKey", data);

// 读取
var getResult = share.GetCache("sharedKey");
if (getResult.Status)
{
    byte[]? bytes = getResult.GetSource<byte[]>();
}

// 删除 / 清空
share.RemoveCache("sharedKey");
share.ClearCache();

// 释放
share.Dispose();
```

**API 速查：**

| 方法 | 说明 |
|------|------|
| `SetCache(key, byte[])` | 写入字节数据到共享内存 |
| `GetCache(key)` | 读取共享内存中的字节数据 |
| `RemoveCache(key)` | 删除指定缓存项 |
| `ClearCache()` | 清空所有共享缓存 |
| `Dispose()` | 释放内存映射文件 |

**选择指南：**

| 需求 | 选择 |
|------|------|
| 插件内部缓存（单进程） | `ProcessCacheOperate` |
| 多插件进程间数据共享 | `ShareCacheOperate` |

### 6.3 字节处理 BytesHandler / BytesTransformHandler

当前组包按区/地址/类型/Length/EncodingType/DataFormat 完整读取规格去重，地址名区分大小写（`d168` 与 `D168` 各得结果）；解包结果键同名时先追加 `\u0001DataType`，再次冲突追加 `\u0001序号`，保留全部读取规格且 AddressValue.AddressName 不变。调用方不能假定结果键始终等于原地址名。

**为插件接入组包时**，以当前源码（晚于 `26.357.1`）核对这些操作：

1. 确认驱动的 `ByteArray` 读取单位。有的驱动把批次 `Length` 直接当作字数。校验单点最小响应、整段剩余容量、帧起点和命令切换点。单点已越界时保留原点，避免截短读取。新批次从新起点计算偏移。
2. 使用升序、逆序、同坐标不同类型和跨区点表验证还原结果。单区严格单调时生成升序模型，输入顺序保持不变。按地址和读取规格关联，不按列表下标或字典遍历顺序配对。
3. 读取前检查实际请求名。禁用点不占名，启用的虚拟点仍占名。改名冲突时允许受影响的批次恢复原点。原本同名且需独立请求的点应拆成不同调用。
4. 同步和异步解包都要核对部分失败的结果和每点 `Quality`。同名同类型再次冲突时，序号从 2 开始，跳过已被其他模型占用的键。解包后缀无法找回读取阶段被覆盖的结果。

批量字典 UnPacker/UnPackerAsync 对所有子项 Status 做与运算，保留其返回字典（包括失败/部分结果）；任一失败则整体 false。BytesHandler 仅将 ByteArray+List<BytesModel> 识别为字节批，其他值保留原 AddressValue 同对象，状态依原 Quality。坏批生成各模型 Exception 点，越界模型也保留失败项。Status=false 仍可 GetSource 读取部分数据，须逐点检查 Quality；混合批与直接值可统一解包。

> 命名空间: `Snet.Core.handler`
> 将原始字节数组自动转换为 `ConcurrentDictionary<string, AddressValue>`，支持 14 种数据类型和字节序转换。
> 适用于：协议响应为字节流，需要按配置自动解析为结构化数据。

```csharp
using Snet.Core.handler;

// BytesHandler 按 BytesModel 映射把原始字节解析为 ConcurrentDictionary<string, AddressValue>
// 用法 1：从 AddressValue 拆包（自动读取 OriginalValue + AddressExtendParam 中的 List<BytesModel>）
//   —— 适用于读取"地址自动组包"批次后的拆包解析
using var bytesHandler = BytesHandler.Instance(Guid.NewGuid().ToString());
var unpacked = await bytesHandler.TransformAsync(addressValue);   // addressValue.OriginalValue 携带批次字节
var values = unpacked.GetSource<ConcurrentDictionary<string, AddressValue>>();

// 用法 2：低层重载 — 显式传入字节 + 时间 + BytesModel 映射表
var result = await bytesHandler.TransformAsync(response, DateTime.Now, bytesModels);
var dict = result.GetSource<ConcurrentDictionary<string, AddressValue>>();
if (!result.Status) Console.WriteLine("存在失败模型，仍检查保留的部分结果");
if (dict is not null)
{
    foreach (var kv in dict)
        Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}, Quality={kv.Value.Quality}");
}
// BytesHandler 另有同步 Transform 两重载（签名与 Async 一致），
// 同步上下文可直接调用：
var valuesSync = bytesHandler.Transform(byteArray, DateTime.Now, bytesModels);
```

**BytesModel 映射配置：** `new BytesModel(string address, string describe, int startBit, ushort length, DataType dataType, EncodingType encodingType = EncodingType.UTF8, DataFormat dataFormat = DataFormat.ABCD, int boolIndex = -1)` — `startBit` 为字节偏移，`boolIndex` 用于位类型取值；命名参数必须使用源码中的小写参数名。

**BytesTransformHandler** 提供底层的字节↔值转换：
- 支持 ABCD/BADC/CDAB/DCBA 四种字节序
- 覆盖 Bool/Byte/Int16/UInt16/Int32/UInt32/Int64/UInt64/Single/Double/String 全部类型
- 自动处理数组类型的字节切分和重组

### 6.4 数据通道 ChannelOperate

> 命名空间: `Snet.Core.channel`
> 基于 `System.Threading.Channels` 的高性能异步数据管道，支持背压控制。
> 适用于：生产者-消费者模式、数据缓冲队列、异步流水线处理。

```csharp
using Snet.Core.channel;

// 创建通道（支持泛型）
ChannelOperate<AddressValue> channel = new ChannelOperate<AddressValue>(new ChannelData
{
    IsSync = false,  // false=后台自动消费并触发事件, true=手动调用 ReadAsync
});

// 写入数据
channel.TryWrite(new AddressValue { ... });

// 同步模式下手动读取
var result = await channel.ReadAsync(token);

// 通过事件消费（异步模式）
channel.OnDataEvent += (sender, e) =>
{
    var item = e.GetSource<AddressValue>();
    // 处理数据...
};

// 释放
channel.Dispose();
```

### 6.5 反射 ReflectionOperate

> 命名空间: `Snet.Core.reflection`
> 动态加载 DLL、调用方法、注册事件，用于运行时扩展能力。
> 适用于：插件加载外部解析库、动态调用用户自定义函数、数据二次加工。

```csharp
using Snet.Core.reflection;
using static Snet.Core.reflection.ReflectionData;

// ① 构建配置：指定 DLL、命名空间、类、方法
var basics = new Basics
{
    DllDatas = new List<DllData>
    {
        new DllData
        {
            DllPath = "MyParser.dll",   // DLL 路径
            IsAbsolutePath = false,     // false=相对路径（从程序运行目录找）
            NamespaceDatas = new List<NamespaceData>
            {
                new NamespaceData
                {
                    Namespace = "MyParser",
                    ClassDatas = new List<ClassData>
                    {
                        new ClassData
                        {
                            SN = "parser-instance",
                            ClassName = "Parser",
                            MethodDatas = new List<MethodData>
                            {
                                new MethodData
                                {
                                    SN = "parse-temp",
                                    MethodName = "ParseTemperature",
                                    WhetherExecute = false,
                                }
                            },
                            EventDatas = new List<EventData>
                            {
                                new EventData
                                {
                                    SN = "on-data",
                                    EventName = "OnDataChanged"
                                }
                            }
                        }
                    }
                }
            }
        }
    }
};

// ② 初始化
var reflect = new ReflectionOperate(basics);
var initResult = reflect.Init();
if (!initResult.Status)
{
    LogHelper.Error($"反射初始化失败: {initResult.Message}");
    return;
}

// ③ 调用方法（返回 object?，不是 OperateResult）
// 注意：方法容器键 = ClassData.SN + MethodData.SN（"parser-instance"+"parse-temp"），仅传 MethodData.SN 无法命中
object? methodResult = reflect.ExecuteMethod("parser-instanceparse-temp", new object[] { "25.6" });
if (methodResult != null)
{
    // 结果可能是 OperateResult 或直接值，需判断类型
    if (methodResult is OperateResult op && op.Status)
        object? parsed = op.GetSource<object>();
    else
        object? parsed = methodResult;  // 直接返回值
}

// ④ 注册事件（签名：RegisterEvent(SN, Register, P1?, P2?, ..., P6?)）
// 事件键同样为组合键 ClassData.SN + EventData.SN（"parser-instance"+"on-data"）
// Register=true 注册，Register=false 移除；P1~P6 对应 1~6 个参数的 Action
reflect.RegisterEvent("parser-instanceon-data", true,
    P1: (sender) =>
    {
        LogHelper.Info($"反射事件触发: {sender}");
    });

// ⑤ 释放
reflect.Dispose();
```

**配置结构：**

```
ReflectionData.Basics
└─ DllDatas: List<DllData>           # 可同时加载多个 DLL
   ├─ DllPath: string                # DLL 路径
   ├─ IsAbsolutePath: bool           # true=绝对路径, false=相对路径
   └─ NamespaceDatas: List<NamespaceData>
      ├─ Namespace: string           # 命名空间
      └─ ClassDatas: List<ClassData>
         ├─ SN: string               # 实例标识（用于调用时引用）
         ├─ ClassName: string        # 类名
         ├─ ConstructorParam: object[]?  # 构造函数参数（null=无参）
         ├─ MethodDatas: List<MethodData>    # 要加载的方法
         │   ├─ SN: string           # 调用标识
         │   ├─ MethodName: string   # 方法名
         │   └─ WhetherExecute: bool # 初始化时是否自动执行
         └─ EventDatas: List<EventData>      # 要注册的事件
             ├─ SN: string           # 注册标识
             └─ EventName: string    # 事件名
```

**API 速查：**

| 方法 | 说明 |
|------|------|
| `Init()` | 加载 DLL，实例化类，绑定方法/事件 |
| `ExecuteMethod(sn, params)` | 调用方法（sn = MethodData.SN），返回 `object?`（可能是 OperateResult 或直接值） |
| `RegisterEvent(sn, register, P1?, P2?, ..., P6?)` | 注册(`true`)/注销(`false`) 事件处理器（sn = EventData.SN），P1~P6 对应 1~6 个参数的 Action |
| `GetStatus()` | 反射是否已初始化（返回 `bool`，非 `OperateResult`） |
| `ReflectionInstance(sn)` | 获取指定 SN 的实例对象 |
| `GetMethods()` | 获取全部方法；`GetMethod(string SN)` 获取指定 SN 的方法 |
| `GetEvents()` | 获取全部事件；`GetEvent(string SN)` 获取指定 SN 的事件 |
| `Dispose()` | 释放资源 |

**在 Read 方法中使用反射：**

```csharp
// Read 中调用反射方法做数据二次加工
object? rawValue = /* 原始采集值 */;
if (reflect.GetStatus())
{
    object? result = reflect.ExecuteMethod("parser-instanceparse-temp", new object[] { rawValue });
    if (result is OperateResult op && op.Status)
        rawValue = op.GetSource<object>();  // 用解析后的值替换原始值
    else if (result != null)
        rawValue = result;                   // 直接返回值
}
// 然后交给框架
var av = AddressHandler.ExecuteDispose(item, rawValue, "成功");
```

---
