## 2. 方法契约详解

> **按方法执行 §2.1–2.8 契约。** OnAsync、OffAsync 和读写订阅方法按相应模板处理异常并收尾。OffAsync 仅在 hardClose=false 时检查状态。GetStatusAsync 做简单判断，GetBaseObjectAsync 先检查状态，两者不套用通用 try/catch。
>
> **⚠️ 状态检查必须统一走 `GetStatusAsync`** —— Read/Write/Subscribe/UnSubscribe 等方法的入口状态判断一律使用：
> ```csharp
> if (!(await GetStatusAsync(token)).GetDetails(out string? msg))
>     return await EndOperateAsync(false, msg, token: token);
> ```
> **禁止**直接读私有状态字段（如 `IsOpen`/`IsConnected`）替代 —— GetStatusAsync 封装了状态语义（含"关闭中"中间态、日志控制），绕过它会破坏整体一致性。**唯一例外**：持有异步锁（SemaphoreSlim）的临界区内不能调用 GetStatusAsync（会重入等锁 → 死锁），此时允许直接读私有标志做复查（见 §8.7 第 4 条）。

### 2.1 OnAsync — 打开连接

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| 状态检查 | 已连接则返回失败（与其它方法相反） |
| 失败处理 | **必须在 catch 中调用 `await OffAsync(true, CancellationToken.None)` 清理** |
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

        // AI 自行决定如何连接（TCP、文件、HTTP...）

        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        await OffAsync(true, CancellationToken.None);   // ← 必须：失败时清理
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.2 OffAsync(bool hardClose) — 关闭连接

| 约束 | 值 |
|------|-----|
| hardClose=false | 未连接则返回失败 |
| hardClose=true | 跳过状态检查，强制关闭 |
| 必须释放 | SubscribeOperate、VAM、通信对象、日志 |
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

        // 释放顺序：订阅 → 虚拟地址 → 通信对象 → 日志
        if (subscribeOperate != null)
        {
            await subscribeOperate.DisposeAsync();
            subscribeOperate = null;
        }
        VAM?.Dispose();

        // AI 自行决定如何断开连接

        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.3 GetStatusAsync — 获取状态

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| Status=true | 已连接 |
| Status=false | 未连接 |
| try/catch | **禁止**（简单状态判断，无需异常捕获） |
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

### 2.4 GetBaseObjectAsync — 获取底层对象

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| ResultData | 底层连接对象（TcpClient、SerialPort、HttpClient 等） |
| try/catch | **禁止** |
| 前置检查 | 必须先 GetStatusAsync 确认已连接 |

```csharp
public override async Task<OperateResult> GetBaseObjectAsync(CancellationToken token = default)
{
    await BegOperateAsync(token);
    var status = await GetStatusAsync(token);
    if (!status.GetDetails(out string? message))
        return await EndOperateAsync(false, message, token: token);

    return await EndOperateAsync(true, resultData: /* 底层对象 */, token: token);
}
```

### 2.5 ReadAsync(Address address) — 读取数据（核心）

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| ResultData 类型 | **`ConcurrentDictionary<string, AddressValue>`** |
| 前置检查 | GetStatusAsync + `address.CheckAddress()`（部分参考实现省略状态检查，仅限 OnAsync 后订阅模式） |
| 每个点位 | `AddressHandler.ExecuteDispose(item, rawValue, message)` |
| 跳过禁用 | `if (!item.IsEnable) continue` |
| 虚拟地址 | `VAM.InitVirtualAddress(item, out bool IsVA)` |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> ReadAsync(Address address, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        if (!address.CheckAddress())
            return await EndOperateAsync(false, "存在无效点位数据，操作失败", token: token);

        ConcurrentDictionary<string, AddressValue> param = new();
        foreach (var item in address.AddressArray)
        {
            if (!item.IsEnable) continue;

            bool IsVA = false;
            VAM.InitVirtualAddress(item, out IsVA);

            object? value = null;
            string resultMsg = "失败";

            if (IsVA)
            {
                value = VAM.Read(item);
            }
            else
            {
                // ═══ AI 在此实现采集逻辑 ═══
                value = /* AI 自行实现的采集 */;
                resultMsg = value != null ? "成功" : "读取失败";
            }

            AddressValue? av = AddressHandler.ExecuteDispose(item, value, resultMsg);
            if (av != null)
                param.AddOrUpdate(item.AddressName, av, (k, v) => av);
        }
        return param.Count > 0
            ? await EndOperateAsync(true, resultData: param, token: token)
            : await EndOperateAsync(false, "读取失败", token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.6 WriteAsync(values) — 写入数据

| 约束 | 值 |
|------|-----|
| 入参 | `ConcurrentDictionary<string, (object value, EncodingType? encodingType)>` |
| 返回类型 | `Task<OperateResult>` |
| 前置检查 | GetStatusAsync |
| 虚拟地址 | `VAM.IsVirtualAddress(key)` → `VAM.Write(key, value)` |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> WriteAsync(
    ConcurrentDictionary<string, (object value, EncodingType? encodingType)> values,
    CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        foreach (var (addressName, (value, encoding)) in values)
        {
            if (VAM.IsVirtualAddress(addressName))
            {
                VAM.Write(addressName, value);
            }
            else
            {
                // AI 自行实现写入逻辑
            }
        }
        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.7 SubscribeAsync(Address address) — 订阅数据

下面展示轮询型驱动。`address.CheckAddress()` 是 `Snet.Core.extend` 中的扩展方法，初次订阅还应检查同一批次内的点位名是否重复。为每个驱动实例分配独立的订阅标识，串行化订阅、退订和停机时对实例字段的更新，避免重复注册回调。不要在读取委托或事件回调中等待同一把生命周期锁。`EndOperateAsync(bool, string?, object?, ...)` 第三个位置参数是结果对象，应显式写 `token: token`。

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| 前置检查 | GetStatusAsync + `address.CheckAddress()`（部分参考实现省略状态检查，仅限 OnAsync 后订阅模式） |
| 必须创建 | `await SubscribeOperate.InstanceAsync(new SubscribeData.Basics { ..., FunctionAsync = ReadAsync })`（必须传 SubscribeData.Basics 并绑定读取函数）管理订阅生命周期 |
| 数据事件 | 通过 `OnDataEvent?.Invoke` / `OnDataEventAsync?.Invoke` 推送 |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> SubscribeAsync(Address address, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        if (!address.CheckAddress())
            return await EndOperateAsync(false, "存在无效点位数据，操作失败", token: token);

        // 创建 SubscribeOperate（必须传 SubscribeData.Basics + 绑定 FunctionAsync = ReadAsync）
        // SubscribeOperate 自带轮询（HandleInterval 周期调用 FunctionAsync），无需自写 Task.Run 循环！
        if (subscribeOperate != null)
            return await EndOperateAsync(await subscribeOperate.SubscribeAsync(address, token), token: token);

        subscribeOperate = await SubscribeOperate.InstanceAsync(new SubscribeData.Basics()
        {
            Address = new Address(new List<AddressDetails>(address.AddressArray)),
            ChangeOut = basics.ChangeOut,
            FunctionAsync = ReadAsync,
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
        }
        return await EndOperateAsync(started, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.8 UnSubscribeAsync(Address address) — 取消订阅

| 约束 | 值 |
|------|-----|
| 返回类型 | `Task<OperateResult>` |
| 前置检查 | GetStatusAsync |
| 必须操作 | 按名称移除本次指定的点位，保留其他订阅。整轮停止放在关闭驱动时处理 |
| try/catch | **必须** |

```csharp
public override async Task<OperateResult> UnSubscribeAsync(Address address, CancellationToken token = default)
{
    await BegOperateAsync(token);
    try
    {
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out string? message))
            return await EndOperateAsync(false, message, token: token);

        if (subscribeOperate != null)
            return await EndOperateAsync(await subscribeOperate.UnSubscribeAsync(address, token), token: token);
        return await EndOperateAsync(true, token: token);
    }
    catch (Exception ex)
    {
        return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
    }
}
```

### 2.9 事件模型 — OnDataEvent / OnDataEventAsync

`CoreUnify` 提供同步和异步两种数据事件，订阅数据到达时自动触发：

```csharp
// 同步事件（推荐用于简单日志/打印）
operate.OnDataEvent += (sender, e) =>
{
    if (!e.Status) return;
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    // 处理数据...
};

// 异步事件（推荐用于 I/O 密集型处理，如写数据库/HTTP）
operate.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    await SaveToDatabaseAsync(data);
};
```

| 事件 | 触发时机 | 数据类型 | 适用场景 |
|------|----------|----------|----------|
| `OnDataEvent` | 订阅数据到达时 | `EventDataResult` | 同步处理（日志/打印/内存操作） |
| `OnInfoEvent` | 状态变化/告警时 | `EventInfoResult` | 连接状态监控 |
| `OnDataEventAsync` | 订阅数据到达时 | `EventDataResult` | 异步 I/O（数据库写入/HTTP 转发） |

---
