## ⚡ 异步架构（重要！v1.0.0.5+）

> **Snet 框架底层已全面切换为异步实现。** 所有核心方法（On/Off/Read/Write/Subscribe/UnSubscribe/GetStatus/GetBaseObject）的真实实现均为 `*Async` 版本，同步方法仅是 `.GetAwaiter().GetResult()` 的薄封装。

### 异步优先原则

| 层级 | 异步方法（真实实现） | 同步方法（薄封装） |
|------|---------------------|-------------------|
| **接口** | `Task<OperateResult> XxxAsync(CancellationToken)` | `OperateResult Xxx()` |
| **抽象基类** | `abstract Task<OperateResult> XxxAsync(...)` | `Xxx()` → `XxxAsync().GetAwaiter().GetResult()` |
| **协议实现** | `override async Task<OperateResult> XxxAsync(...)` | 继承自基类 |
| **消息中间件** | `override async Task<OperateResult> XxxAsync(...)` | 继承自基类 |

### 关键方法对照表

| Sync（旧，不推荐） | Async（新，推荐） | 新增参数 |
|---------------------|-------------------|----------|
| `operate.On()` | `await operate.OnAsync()` | `CancellationToken` |
| `operate.Off()` | `await operate.OffAsync()` | `CancellationToken` |
| `operate.Off(true)` | `await operate.OffAsync(true)` | `CancellationToken` |
| `operate.Read(address)` | `await operate.ReadAsync(address)` | `CancellationToken` |
| `operate.Write(values)` | `await operate.WriteAsync(values)` | `CancellationToken` |
| `operate.Subscribe(address)` | `await operate.SubscribeAsync(address)` | `CancellationToken` |
| `operate.UnSubscribe(address)` | `await operate.UnSubscribeAsync(address)` | `CancellationToken` |
| `operate.GetStatus()` | `await operate.GetStatusAsync()` | `CancellationToken` |
| `mq.Produce(topic, content)` | `await mq.ProduceAsync(topic, content)` | `CancellationToken` |
| `mq.Consume(topic)` | `await mq.ConsumeAsync(topic)` | `CancellationToken` |
| `operate.WAOn(model)` | `await operate.WAOnAsync(model)` | `CancellationToken` |
| `operate.WAOff()` | `await operate.WAOffAsync()` | `CancellationToken` |

### 代码风格选择

```csharp
// ✅ 推荐：async/await（控制台/Web/服务端）
await operate.OnAsync();
var result = await operate.ReadAsync(address);
await operate.OffAsync();

// ⚠️ 可用但不推荐：同步包装（仅适合简单脚本）
operate.On();
var result = operate.Read(address);
operate.Off();

// ❌ 禁止：Task.Run 包裹同步方法（使用同步包装器即可）
```

> **生成代码默认使用 async/await 模式**，除用户明确要求同步代码外。

---
