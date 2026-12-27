## 9. 日志配置

```csharp
// 程序启动时一次性配置
LogHelper.Get().FolderName = "./logs";    // 日志文件目录
LogHelper.Get().ConsoleOut = true;        // 控制台输出（默认 null=跟随全局）
LogHelper.Get().Out = true;               // 日志总开关（默认 true；注意无 FileOut 属性）

// 日志级别
LogHelper.Verbose("详细调试");
LogHelper.Debug("调试");
LogHelper.Info("信息");
LogHelper.Warning("警告");
LogHelper.Error("错误");
LogHelper.Fatal("致命");
```

---

## 10. WebAPI 远程控制

> DaqAbstract 内置 WebAPI 服务端，可通过 HTTP 接口远程控制采集设备。

### 10.1 启动 WebAPI

```csharp
await using (var operate = await XxxOperate.InstanceAsync(config))
{
    await operate.OnAsync();

    // 启动 WebAPI（可选）
    var waResult = await operate.WAOnAsync(new WAModel
    {
        Port = 5000,  // WebAPI 端口
    });

    if (waResult.Status)
        Console.WriteLine("WebAPI 已启动，端口: 5000");
}
```

`WAOnAsync` 只启动本实例的 HTTP 监听器。需要常驻时，保持 `operate` 存活至宿主停止，再等待 `WAOffAsync` 或释放实例。当前源码中重复启动会失败，启动过程中已被关闭也会返回失败。`WAStatusAsync` 反映监听器状态，设备连接另查 `GetStatusAsync`。请求取消令牌会传至驱动，驱动异常的详细信息留在本地。

### 10.2 WebAPI 接口

| 接口 | 方法 | 说明 |
|------|------|------|
| `/api/on` | POST | 打开连接 |
| `/api/off` | POST | 关闭连接 |
| `/api/read` | POST | 读取数据（需传 Address JSON） |
| `/api/write` | POST | 写入数据（JSON 对象以地址为键、`WriteModel` 为值） |
| `/api/getstatus` | GET | 获取连接状态 |
| `/api/switchlanguage` | POST | 切换中英文 |

### 10.3 WebAPI 方法

```csharp
// 启动 WebAPI
OperateResult WAOn(WAModel wAModel);

// 关闭 WebAPI
OperateResult WAOff();

// 获取 WebAPI 状态
OperateResult WAStatus();

// 获取请求示例（返回各接口的请求格式）
OperateResult WARequestExample();

// 异步版本
Task<OperateResult> WAOnAsync(WAModel wAModel, CancellationToken token = default);
Task<OperateResult> WAOffAsync(CancellationToken token = default);
Task<OperateResult> WAStatusAsync(CancellationToken token = default);
Task<OperateResult> WARequestExampleAsync(CancellationToken token = default);
```

---

## 11. 故障排查

### 11.1 编译错误

| 错误 | 正确写法 |
|------|----------|
| `result.IsSuccess` | `result.Status` ✅ |
| `Write(dict<string, (object, EncodingType?)>)` 签名 | 3 个重载都合法：`(object, EncodingType?)` / `object` / `WriteModel` ✅ |
| MQTT `.Ip = ""` | `.IpAddress = ""` ✅ |
| 缺少 `using System.Collections.Concurrent;` | 添加到文件顶部 ✅ |
| 缺少 `using Snet.Driver.Core;` (DataFormat) | 添加到文件顶部 ✅ |

### 11.2 运行时问题

| 症状 | 原因 | 解决 |
|------|------|------|
| 连接超时 | 端口不对（默认 6688） | 显式设置标准端口（西门子=102, Modbus=502） |
| 读取无数据 | AddressName 格式错 | 对照地址格式速查表 |
| 转发不生效 | ISns 格式错 | 格式: `完整命名空间.类名.SN` |
| 转发不生效 | MQ 未设置 SN | MQ Basics.SN 必须设置用于 ISns 匹配 |
| 数据全 0 | AddressStartWithZero | 有些设备从 0 开始，有些从 1 |
| 数据乱码 | DataFormat 字节序 | 尝试 CDAB→ABCD→BADC→DCBA |
| 看不到日志 | ConsoleOut 未开启 | `LogHelper.Get().ConsoleOut = true` |
| 订阅无回调 | IsEnable=false | 设置 `IsEnable = true` |

---
