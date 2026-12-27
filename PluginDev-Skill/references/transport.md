## 10. 内置通信类（TCP/UDP/WebSocket/Serial/HTTP）

Snet.Core 提供 5 种内置通信类，实现了 `ICommunication` 接口。**开发插件时应使用这些类，不要自己写 Socket。**

### 10.1 统一接口

```csharp
// 所有通信类共享的接口（Snet.Model/interface/ICommunication.cs）
public interface ICommunication : IOn, IOff, ISend, ISendWait, IObject, IStatus,
    IEvent, IInstance, ILog, IArgs, ILanguage, IClone, IDisposable, IAsyncDisposable { }
```

| 方法 | 说明 | 适用 |
|------|------|------|
| `On()` / `Off(bool)` | 打开/关闭连接（同步封装） | 全部 |
| `OnAsync(token)` / `OffAsync(bool, token)` | 打开/关闭连接（异步） | 全部 |
| `GetStatus()` | 连接状态 | 全部 |
| `GetBaseObject()` | 底层对象 | 全部 |
| `Send(byte[])` | 发送字节（自动分包） | TCP/Serial/UDP/WS |
| `SendWaitAsync(byte[], CancellationToken)` | 发送并等待响应（异步） | TCP/Serial/UDP/WS |
| `OnDataEvent` / `OnDataEventAsync` | 收到数据触发 → `e.GetSource<byte[]>()` | TCP/Serial/UDP/WS |
| `OnInfoEvent` | 状态变化触发 | 全部 |

### 10.2 通信类速查

| 类 | 命名空间 | Config | 连接参数 | 特殊属性 |
|----|---------|--------|----------|----------|
| `TcpClientOperate` | `Snet.Core.communication.net.tcp.client` | `TcpClientData.Basics` | `IpAddress`, `Port`, `Timeout` | `InterruptReconnection`, `ReconnectionInterval`, `SendWaitInterval`, `MaxChunkSize`, `RetrySendCount`, `BufferSize` |
| `TcpServiceOperate` | `Snet.Core.communication.net.tcp.service` | `TcpServiceData.Basics` | `IpAddress`, `Port` | 多客户端管理，`Send(byte[], string[])` 定向/广播发送 |
| `UdpClientOperate` | `Snet.Core.communication.net.udp.unicast.client` | `UdpClientData.Basics` | `IpAddress`, `Port` | 单播客户端；`LocalPort`, `InterruptReconnection`, `ReconnectionInterval`, `SendWaitInterval`, `Timeout`, `MaxChunkSize`（自动分包） |
| `UdpServiceOperate` | `Snet.Core.communication.net.udp.unicast.service` | `UdpServiceData.Basics` | `IpAddress`, `Port` | **单播服务端（v26.222.1 新增）**；`SendAsync(byte[], string[]?)` 定向/群发、`RemoveAsync(string[])` 移除客户端；OnDataEvent 的 `ResultData` 是 `ClientMessage(Step/IpPort/Bytes)` 而非 byte[] |
| `UdpBroadcastOperate` | `Snet.Core.communication.net.udp.broadcast` | `UdpBroadcastData.Basics` | `Port`, `BroadcastAddress`, `BroadcastPort` | 广播发送；`Timeout`, `SendWaitInterval`, `MaxChunkSize`, `RetrySendCount`（⚠️ 无 TimeToLive——TTL 仅组播可用） |
| `UdpMulticastOperate` | `Snet.Core.communication.net.udp.multicast` | `UdpMulticastData.Basics` | `Port`, **`MulticastAddress`**（组播地址，必填，如 `239.0.0.99`）, `MulticastPort` | ⚠️ **无 `IpAddress` 属性**；`TimeToLive`, `Timeout`, `SendWaitInterval`, `MaxChunkSize`, `RetrySendCount`；加入/离开组播组由 `OnAsync`/`OffAsync` 自动处理 |
| `SerialOperate` | `Snet.Core.communication.serial` | `SerialData.Basics` | `PortName`, `BaudRate`, `ParityBit`, `DataBit`, `StopBit` | `WriteTimeout`, `ReadTimeout`, `ReceivedBytesThreshold`, `SendWaitInterval`, `MaxChunkSize`, `RetrySendCount`, `BufferSize` |
| `WsClientOperate` | `Snet.Core.communication.net.ws.client` | `WsClientData.Basics` | `Host`（如 `"ws://127.0.0.1:6688/"`） | `InterruptReconnection`, `ReconnectionInterval`, `Timeout` |
| `WsServiceOperate` | `Snet.Core.communication.net.ws.service` | `WsServiceData.Basics` | `Host`（如 `"ws://127.0.0.1:6688/"`） | WebSocket 服务端，管理多客户端连接 |
| `HttpClientOperate` | `Snet.Core.communication.net.http.client` | `HttpClientData.Basics` | 无连接，每次 `RequestAsync(RequestData, token)` | 支持 FormData/Raw/Cookie/Proxy |
| `HttpServiceOperate` | `Snet.Core.communication.net.http.service` | `HttpServiceData.Basics` | `Port` | REST API 服务端，支持 CORS、路由注册、`RequestCompleted` 完成诊断 |

> **注意：** `SerialData.Basics` 使用独立属性（`PortName`/`BaudRate`/`ParityBit`/`DataBit`/`StopBit`），不是 `SerialPortInfo` 字符串格式。串口驱动库（如 Snet.Modbus 的 ModbusRtu）使用 `SerialPortInfo` 字符串（`"COM3-9600-8-N-1"`），但内置通信类 `SerialOperate` 使用独立属性。

### 10.3 使用模板（TCP/Serial/UDP/WebSocket）

```csharp
using Snet.Core.communication.net.tcp.client;  // 按需替换命名空间

public class MyPluginOperate : DaqAbstract<MyPluginOperate, MyPluginData.Basics>, IDaq
{
    private TcpClientOperate? comm;  // ← 用内置通信类

    public override async Task<OperateResult> OnAsync(CancellationToken token = default)
    {
        await BegOperateAsync(token);
        comm = new TcpClientOperate(new TcpClientData.Basics
        {
            IpAddress = basics.IpAddress, Port = basics.Port,
            Timeout = basics.ConnectTimeOut,
            InterruptReconnection = true,  // 自动断线重连
        });
        // 事件驱动接收（可选，也可用 SendWaitAsync）
        comm.OnDataEventAsync += async (_, e) =>
        {
            byte[] received = e.GetSource<byte[]>();
            // AI 缓存/处理接收数据
        };
        return await comm.OnAsync(token);
    }

    public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default)
    {
        if (comm != null)
            return await comm.OffAsync(hardClose, token);
        return await EndOperateAsync(true, token: token);
    }

    public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default)
    {
        if (comm != null)
            return await comm.GetStatusAsync(token);
        return await EndOperateAsync(false, token: token);
    }

    public override async Task<OperateResult> GetBaseObjectAsync(CancellationToken token = default)
        => await EndOperateAsync(true, resultData: comm, token: token);

    public override async Task<OperateResult> ReadAsync(Address address, CancellationToken token = default)
    {
        await BegOperateAsync(token);
        var status = await GetStatusAsync(token);
        if (!status.GetDetails(out var msg)) return await EndOperateAsync(false, msg, token: token);

        ConcurrentDictionary<string, AddressValue> param = new();
        foreach (var item in address.AddressArray)
        {
            if (!item.IsEnable) continue;

            // 1. 构建请求帧
            byte[] request = /* AI 构建 */;

            // 2. 发送并等待响应
            using var cts = new CancellationTokenSource(basics.ReceiveTimeOut);
            var recv = await comm.SendWaitAsync(request, cts.Token);
            if (!recv.Status) continue;  // SendWaitAsync 失败跳过
            byte[] response = recv.GetSource<byte[]>();

            // 3. 解析响应
            object? value = /* AI 从 response 解析 */;

            // 4. 交给框架
            var av = AddressHandler.ExecuteDispose(item, value, "成功");
            if (av != null) param.AddOrUpdate(item.AddressName, av, (k, v) => av);
        }
        return param.Count > 0
            ? await EndOperateAsync(true, resultData: param, token: token)
            : await EndOperateAsync(false, "读取失败", token: token);
    }

    // WriteAsync / SubscribeAsync 同上模式
}
```

### 10.4 HTTP 模式

```csharp
using Snet.Core.communication.net.http.client;
using static Snet.Core.communication.net.http.client.HttpClientData;

public override async Task<OperateResult> ReadAsync(Address address, CancellationToken token = default)
{
    await BegOperateAsync(token);
    using var http = new HttpClientOperate(new Basics());
    var result = await http.RequestAsync(new RequestData
    {
        Url = basics.ApiUrl, Method = "GET",
        BodyType = BType.Raw,               // 枚举只有 FormData/Raw/None，无 Json 值
        ContentType = "application/json",   // JSON 请求体用 Raw + 显式 ContentType
    }, token);
    if (!result.Status) return await EndOperateAsync(false, result.Message, token: token);
    string json = result.GetSource<string>();
    // AI 解析 JSON → ExecuteDispose
}
```

---
