## 7. 完整协议示例

### 7.1 西门子 PLC

```csharp
using Snet.Siemens;

var config = new SiemensData.Basics
{
    IpAddress = "192.168.0.1",
    Port = 102,
    ProtocolType = SiemensData.ProtocolType.SiemensS7Net_S1500,
    Rack = 0,
    Slot = 1,
    ConnectTimeOut = 3000,
    ReceiveTimeOut = 3000,
};
using var operate = await SiemensOperate.InstanceAsync(config);
await operate.OnAsync();
// 地址: DB1.0, M0.0, I0.0, Q0.0, MW0, IW0 等
// 读取: await operate.ReadAsync(address);
// 写入: await operate.WriteAsync(values);
await operate.OffAsync();
```

### 7.2 Modbus

```csharp
using Snet.Modbus;
using Snet.Driver.Core; // DataFormat

var config = new ModbusData.Basics
{
    IpAddress = "192.168.1.100",
    Port = 502,
    ProtocolType = ModbusData.ProtocolType.ModbusTcpNet,
    Station = 1,
    AddressStartWithZero = true,
    DataFormat = DataFormat.CDAB,
};
// ModbusRtu 用 SerialPortInfo 替代 IpAddress/Port
// ModbusRtuOverTcp 用 IpAddress/Port
// ModbusUdpNet 用 IpAddress/Port
using var operate = await ModbusOperate.InstanceAsync(config);
await operate.OnAsync();
// 读取: await operate.ReadAsync(address);
```

### 7.3 OPC UA / OPC DA

> NuGet: `dotnet add package Snet.Opc -v <最新版本>`
> OPC 项目提供 5 个操作类，分别为 UA 客户端、UA 服务端、DA 客户端（COM/DCOM）、DA HTTP 客户端、DA HTTP 转发服务端。

**OPC UA Client（最常用）：**

```csharp
using Snet.Opc.ua.client;

var config = new OpcUaClientData.Basics
{
    ServerUrl = "opc.tcp://192.168.0.1:4840",
    AType = Snet.Opc.core.Data.AuType.UserName,
    UserName = "user",
    Password = "password",
};
using var operate = await OpcUaClientOperate.InstanceAsync(config);
await operate.OnAsync();
// 地址: ns=0;i=2258 或 ns=2;s=MyVariable
// 读取: await operate.ReadAsync(address);
await operate.OffAsync();
```

**OPC UA 证书认证（v26.222.1+，AType.Certificate）：**

```csharp
var config = new OpcUaClientData.Basics
{
    ServerUrl = "opc.tcp://192.168.0.1:4840",
    AType = Snet.Opc.core.Data.AuType.Certificate,  // 证书认证模式
    Cer = @"C:\certs\client.pfx",   // 客户端证书 PFX 路径
    SecreKey = "123456",            // PFX 私钥密码（与 Cer 成对）
};
```

> **证书认证要点：** 当前客户端与服务端的Basics.AutoAcceptUntrustedCertificates默认true，可显式设false并配置对端应用证书信任；启用时启动记录警告。`SetAddAppCertToTrustedStore(false)`仍禁用自动加入应用证书；自动接受服务端证书不等于自动加入信任存储或禁用全部证书检查。`UserName`/`Password` 默认 `"snet"`/`"123456"`，部署时应替换。SDK 2.0.4 证书身份通过证书目录与 `UserIdentity.CreateAsync` 创建，不再使用旧版 X509 构造方式；应保持宿主/插件 SDK 一致。`IOu` 定义 7 个异步节点浏览方法；`OpcUaClientOperate` 仍有同名同步包装和 UA 类型化重载，不能把接口异步化误写成类同步 API 全部删除。读取项数不匹配失败；Bad/Uncertain 项保留 null 失败记录且整体 Status=false；写入 Variant 转换失败不发送空值；取消行为依入口而异，部分操作传播OperationCanceledException，订阅增删SDK阶段也可能转为失败OperateResult，须检查Status；失败回滚用未取消令牌。注入 SessionFactory 由调用方拥有，内置工厂由连接释放。

**OPC UA Server（提供 OPC UA 服务端）：**

```csharp
using Snet.Opc.ua.service;

using (OpcUaServiceOperate operate = await OpcUaServiceOperate.InstanceAsync(new OpcUaServiceData.Basics
{
    Port = 6688,
    AType = Snet.Opc.core.Data.AuType.UserName,
    UserName = "user",
    Password = "password",
    AutoCreateAddress = true,   // 自动创建地址空间
    AddressSpaceName = "Snet",  // 地址空间名称
    // 证书认证（可选，不配 Cer 则自动生成应用证书）：
    Cer = @"C:\certs\server.pfx",        // 服务端应用证书 PFX 路径
    SecreKey = "123456",                 // PFX 私钥密码（必须与 Cer 成对）
    TrustedUserPath = @"C:\certs\trusted", // 受信任用户证书目录（默认 base/cer/trusted）
}))
{
    await operate.OnAsync();
    // 客户端可连接 opc.tcp://127.0.0.1:6688/Opc.Ua.Service
}
```

> **⚠️ 注意：** `OpcUaServiceOperate` 不是 IDaq（仅 IOn/IOff/IRead/IWrite/IStatus，无订阅能力）。服务端校验用户证书时 `AutoAcceptUntrustedCertificates=false`（严格校验），未受信任的用户证书会在会话验证阶段被拒绝。

**OPC UA Server 托管 IDaq 设备（当前源码）：**

```csharp
// plc 为已配置好的 IDaq（如 new SiemensOperate(basics)）；注册成功后由服务端打开、订阅并最终释放
OperateResult reg = await operate.RegisterDaqAsync(plc, address, usePacker: true); // OnAsync 前只登记；运行中注册立即建节点并采集
var info = reg.GetSource<OpcUaDaqRegistration>();  // DeviceSN / ProtocolName / FolderName("{SN}·{协议}") / PointCount / IsPacked / Message
await operate.OnAsync();  // 点位 NodeId = {AddressSpaceName}·{SN}·{协议}·{AddressName}
```

要按项目分层，可改用 `RegisterDaqAsync(plc, address, folderPath, usePacker: true)`。路径从项目到设备逐段提供，不能为空或含空白段。不同对象可在不同路径使用同一 SN。`FolderPath` 返回只读快照，`FolderName` 取末段。不可把设备当成其他设备的父目录。目录和点名中的 `%`、`·` 在显式 NodeId 中分别转义成 `%25`、`%C2%B7`。注销只清理空的项目目录。

> **桥接要点：** 默认注册按 SN 去重，显式路径注册按路径去重，同一 IDaq 对象只能被一个服务接管；仅启用点位，AddressName 非空且区分大小写唯一、Length>0、类型受支持（None/Date/Time 拒绝），不得传入已组包批；失败不接管对象。组包仅在 ProtocolType 存在且 DataFormat 可按名称识别（无 DataFormat 时仅 Siemens*）时执行，只影响采集。UA 写入只接受 Value 属性和精确类型/长度，等待设备 WriteAsync 回执（失败不伪成功、不重发），写后回读刷新；maxAge 过期的读取先读设备。质量：Normal→Good、None→BadWaitingForInitialData、DataTypeError→BadTypeMismatch、ParseError→BadDecodingError、ParseUnknown→Uncertain；离线 BadNotConnected 并每 5 秒重检。CloseDaqOnStop默认true：OffAsync取消设备订阅并关闭、但保留注册，Dispose最终释放设备。设false时Off只停桥接并保留注册，Dispose不取消设备订阅、不关闭或释放设备。UnRegisterDaq(IDaq) / UnRegisterDaqAsync(IDaq, token)使用同一个对象注销，移除在线目录/点位与跨服务归属，不取消订阅、不关/释放设备；之后可用新点位重新注册。详细边界见[OPC UA服务端](https://docs.snet.cn/zh/opc/opc-ua-server)。服务端 NodeId 分隔符由 `.` 改为 `·`（`Data.NodeSeparator`），旧 NodeId 需重新浏览；服务端 ReadAsync/WriteAsync 的键是完整 NodeId 字符串。

**OPC DA Client（COM/DCOM，传统 OPC DA 服务器）：**

当前读取项需 ResultID 成功且质量为 Good，坏项为 null 失败记录并使整体 Status=false，部分数据仍在 ResultData；AddNodeAsync 逐项检查 ResultID。OffAsync 等待后台读取停止后释放 CTS、解绑事件，SDK Disconnect 持有订阅直到其释放，断开 finally 释放 Server，不能提前清空 SDK 订阅集合。假服务测试不等于实际 COM/DCOM 已验证。

```csharp
using Snet.Opc.da.client;

using (OpcDaClientOperate operate = await OpcDaClientOperate.InstanceAsync(new OpcDaClientData.Basics
{
    SName = "Knight.OPC.Server.Demo",   // 服务名（无 ServerUrl 属性）
    Host = "192.168.0.1",               // 主机（默认 localhost）
}))
{
    await operate.OnAsync();
}
```

**OPC DA HTTP 客户端与转发服务**

使用 `Snet.Opc.da.http.client.OpcDaHttpClientOperate` 采集。在可访问 COM 的 Windows 主机用 `Snet.Opc.da.http.service.OpcDaHttpServiceOperate` 托管转发，默认监听 127.0.0.1:6688。服务提供 15 条 POST 接口，按 opcname 管理 DA 会话，断开保留组配置、重连恢复、删除连接或停机释放客户端。GetStatusAsync 查监听状态，ReqGetConnectStatusOfOPC 查 DA 会话。

**双开后关闭一页，另一页为什么断开？** `OpcDaHttpClientOperate` 把 `Basics.ServerName` 填入 `ReqConnectToOPC.Request.opcname`。服务端按 `opcname` 查 `connections`，`OpenAsync` 将它写到 DA 的 `settings.SName`。`GroupName` 只区分同一会话内的组。`OffAsync` 发送的 `ReqDisConnectOfOPC` 也按服务名定位。不能靠修改默认 `SName`、分配新页签或改组名获得两条独立 DA 连接。

同一服务名需要独立启停时，使用各自独立的转发实例。必须共享时，由明确的会话持有者协调启停，最后一个使用者退出后才断开。不要让每页分别释放共享连接。验收时对照请求轨迹，确认关 A 后 B 的 `ReqGetConnectStatusOfOPC` 和只读点仍有效，未被重连掩盖。Sim 双模型测试只覆盖本地隔离。

配置用 `OpcDaHttpServiceData.Basics.HttpService`（监听参数）与 `OpcDa`（DA 参数）。改端口用 `new OpcDaHttpServiceData.Basics { HttpService = { Port = 17688 } }` 保留默认 POST 路由。`RequestCompleted` 返回 HTTP 完成快照，含被 HTTP 层拒绝的请求。分派后可读 `ResponseData` 中的 V2 业务响应，HTTP 200 仍需检查 `ret`。诊断回调保持简短，避免直接记录原始 URL/正文/响应对象。

当前源码请求总时限 5 秒（含正文）且响应体限 8 MiB；调用方取消传播，超时/超限为失败结果。启动自动配置中途失败回滚；OffAsync 先停止/释放订阅再按实际连接状态发送一次远端断开。写入值按 InvariantCulture 转字符串。

```csharp
using Snet.Opc.da.http.client;

// 配置示例。传给当前页的驱动工厂，按部署环境填写已注册的服务名。
var settings = new OpcDaHttpClientData.Basics
{
    IpAddress = "127.0.0.1",          // 对应上文修改后的 HTTP 监听端点
    Port = 17688,
    ServerName = "Knight.OPC.Server.Demo",
    GroupName = "Snet"
};
System.Func<OpcDaHttpClientOperate> createDriver = () => new OpcDaHttpClientOperate(settings);
```

### 7.4 三菱 PLC

```csharp
using Snet.Mitsubishi;

var config = new MitsubishiData.Basics
{
    IpAddress = "192.168.1.100",
    ProtocolType = MitsubishiData.ProtocolType.MelsecMcNet,
    NetworkNumber = 0,
    NetworkStationNumber = 0,
    TargetIOStation = 1023,
};
using var operate = await MitsubishiOperate.InstanceAsync(config);
await operate.OnAsync();
// 读取: await operate.ReadAsync(address);
```

### 7.5 模拟库（无硬件测试）

首次验证优先用[静态点试读与质量检查](events.md)。以下动态点的首次读取可能早于首个有效样本。

```csharp
using Snet.Sim;

using var operate = await SimOperate.InstanceAsync(new SimData.Basics { SN = "test" });
await operate.OnAsync();
// 5 种虚拟地址: VirtualStatic, VirtualDynamic_Random, VirtualDynamic_RandomScope,
//               VirtualDynamic_Order, VirtualDynamic_OrderScope
Address address = new Address(new AddressDetails
{
    SN = "v1", AddressName = "SimVal{1000,1^100}", AddressDataType = DataType.Int32,
    AddressType = AddressType.VirtualDynamic_RandomScope,
    // 虚拟地址可在 AddressName 中嵌入参数：
    // {间隔} / {间隔,最小值^最大值} / {间隔,步长} / {间隔,步长,最小值^最大值}
});
var result = await operate.ReadAsync(address);
await operate.OffAsync();
```
