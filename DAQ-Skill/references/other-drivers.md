### 7.9 科伺 Kossi PLC

> NuGet: `dotnet add package Snet.Kossi -v <最新版本>`
> Operate: `KossiOperate` | Config: `KossiData.Basics`
> 科伺 PLC 使用欧姆龙 CIP 协议通信

```csharp
using Snet.Kossi;

var config = new KossiData.Basics
{
    IpAddress = "192.168.1.100",
    ProtocolType = KossiData.ProtocolType.OmronCipNet,
    Slot = 0,
    ConnectTimeOut = 3000,
    ReceiveTimeOut = 3000,
};
using var operate = await KossiOperate.InstanceAsync(config);
await operate.OnAsync();
// 地址: 参考欧姆龙 CIP Tag 格式
```

### 7.10 东方马达 OrientalMotor

> NuGet: `dotnet add package Snet.OrientalMotor -v <最新版本>`
> Operate: `OrientalMotorOperate` | Config: `OrientalMotorData.Basics`
> 东方马达步进驱动器，使用 EIP（EtherNet/IP）协议

```csharp
using Snet.OrientalMotor;

var config = new OrientalMotorData.Basics
{
    IpAddress = "192.168.1.100",
    ProtocolType = OrientalMotorData.ProtocolType.OrientalMotorEipNet,
    RunIdleHeader = 1,         // RunIdle 头
    RPITime = 100,             // RPI 时间(ms)
    ActualTimeout = 2,         // EIP 超时(秒)，必须为 2 的幂
    ConnectTimeOut = 3000,
    ReceiveTimeOut = 3000,
};
using var operate = await OrientalMotorOperate.InstanceAsync(config);
await operate.OnAsync();
// 读取: await operate.ReadAsync(address);
```

### 7.11 宇电 YuDian AIBus

> NuGet: `dotnet add package Snet.YuDian -v <最新版本>`
> Operate: `YuDianOperate` | Config: `YuDianData.Basics`
> 宇电 AIBus 温控器，基于串口通信（RS-485）

```csharp
using Snet.YuDian;

var config = new YuDianData.Basics
{
    SerialPortInfo = "COM3-9600-8-N-1",
    ProtocolType = YuDianData.ProtocolType.YuDianAIBus,
    Station = 1,
    ReceiveTimeOut = 1000,
};
using var operate = await YuDianOperate.InstanceAsync(config);
await operate.OnAsync();
// 读取: await operate.ReadAsync(address);
```

### 7.12 Snet.Driver 内置协议（无需单独 NuGet 包）

> 下列为Snet.Driver中的底层类型，不应据名称推断独立厂商包；IEC104另有Snet.PQDIF.PQDIFOperate统一接入，其余按真实入口选用。
> 如需使用，可通过 `Snet.Freedom`（自由协议）间接调用，或参考 PluginDev-Skill 自行封装 Operate。
> 这些协议由 `Snet.Driver` 包作为传递依赖自动引入。

| 协议 | 驱动目录 | 说明 | 通信方式 |
|------|---------|------|----------|
| **Knx** | `Snet.Driver.Profinet.Knx` | KNXnet/IP 楼宇自动化协议（ISO/IEC 14543） | UDP |
| **OpenProtocol** | `Snet.Driver.Profinet.OpenProtocol` | `OpenProtocolNet.OnConnected` 提供连接计数与重连标志，可恢复订阅。`AlarmMessages` 提供报警订阅、退订和远程确认，逐次检查结果。详见[驱动诊断](https://docs.snet.cn/zh/core/driver-diagnostics) | TCP (默认 4545) |
| **Sick ICR** | `Snet.Driver.Profinet.Sick` | SICK/海康/Keyence/Datalogic 条码扫描器 | TCP Server |
| **Geniitek** | `Snet.Driver.Profinet.Geniitek` | 捷杰 VB31 无线振动传感器 | TCP (默认 3001) |
| **IDCard** | `Snet.Driver.Profinet.IDCard` | SAM 身份证读卡器 | 串口/TCP |
| **Toledo** | `Snet.Driver.Profinet.Toledo` | 梅特勒-托利多称重仪表 | TCP |
| **IEC 60870-5-104** | `Snet.Driver.Instrument.IEC` | IEC 104 电力远动协议 | TCP (默认 2404) |
| **ShineIn Light** | `Snet.Driver.Instrument.Light` | 昱行智造光源控制器（私有协议） | 串口 (57600-8-E-1) |
| **DAM3601** | `Snet.Driver.Instrument.Temperature` | 阿尔泰科技 DAM3601 温控模块（Modbus RTU 变体） | 串口 |
| **三菱 MC A4C** | `Snet.Driver.Profinet.Melsec` / `Snet.Mitsubishi` | **v26.250 三菱 MC 重构新增**：`MelsecA4CNet`/`MelsecA4CNetOverTcp`/`MelsecA4CServer`；`MitsubishiOperate` 已提供串口/TCP 封装，`MitsubishiData.ProtocolType` 含对应成员，并可映射到 `ProtocolFamily.Mitsubishi` 自动组包 | TCP/串口 |

---
