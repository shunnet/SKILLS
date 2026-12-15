### 7.8 电力通讯规约 PQDIF（电表/电力采集）

用 [Debug](https://github.com/shunnet/Debug) 验证界面接入时，打开工具菜单的 **[ PQDIF IEC 协议调试 ]**，选择 IEC 61850、101、103 或 104。61850 工作区可浏览或导入模型、管理 RCB/GOOSE、查看数据集、文件与日志。101/103 选择串口参数，104 选择 TCP 参数，通过状态页核对链路和缓存点表。切换协议后重连，再执行协议命令。SOE 筛选、导出和清空显示针对本地列表，设备数据与持久诊断日志按原生命周期处理。

> NuGet: `dotnet add package Snet.PQDIF -v <最新版本>`
> Operate: `PQDIFOperate` | Config: `PQDIFData.Basics`
> 统一电力协议库，ProtocolType共14项：10种电表模式，加IEC61850、IEC101、IEC103、IEC104。电表数据标识、类型限制不能套用于IEC模式。

**协议子类型速查：**

| 用户描述 | ProtocolType | 通信方式 |
|----------|-------------|----------|
| "698.45" "面向对象" "DLT698 TCP" | `DLT698TcpNet` | TCP |
| "698.45" "DLT698 串口" | `DLT698` | 串口 |
| "698.45" "DLT698 透传" | `DLT698OverTcp` | 串口转网口透传 |
| "DLT645-2007" "645 串口" | `DLT645` | 串口 |
| "DLT645-2007" "645 TCP" | `DLT645OverTcp` | 串口转网口透传 |
| "DLT645-1997" "老版645 串口" | `DLT645With1997` | 串口 |
| "DLT645-1997" "老版645 TCP" | `DLT645With1997OverTcp` | 串口转网口透传 |
| "CJT188" "户表" "188协议 串口" | `CJT188` | 串口 |
| "CJT188" "户表" "188协议 TCP" | `CJT188OverTcp` | 串口转网口透传 |
| "DTSU6606" "德力西" "Modbus电表" | `DTSU6606Serial` | 串口(Modbus-RTU) |
| "IEC61850" "MMS" | `IEC61850` | MMS/TCP，显式设实际Port（常用102） |
| "IEC101" "101主站" | `IEC101` | 非平衡串口主站 |
| "IEC103" "保护主站" | `IEC103` | 103串口主站 |
| "IEC104" "104主站" | `IEC104` | TCP主站，显式设实际Port（常用2404） |

**关键属性（除公共属性外）：** `StationStr`(站号，字符串), `EnableCodeFE`, `UseSecurityResquest`, `CA`(客户机地址), `Password`, `OpCode`, `CheckDataId`, `InstrumentType`, `AddressStartWithZero`, `IsStringReverse`, `Crc16CheckEnable`

> **地址与类型边界：** 下述PQDIF电表模式及Freedom的读取不支持DataType.Byte；这一限制不套用于IEC61850/IEC60870。IEC61850用真实MMS引用与类型读取，IEC101/104用CA/IOA，IEC103用CA/FUN/INF，读取已接收缓存；控制须区分发送、链路确认、应用确认和终结。

IEC默认仍共享Port=6688，必须配置目标端口；IEC60870的UseSimulator默认false，只有显式true才使用内置模拟。GetIec60870PointsAsync要求链路就绪，断链后不承诺返回点位。SCL、模型发现、报告工程、GOOSE/SV/PTP、COMTRADE/录波、被动监视与原始归档回放是独立扩展服务，不是IDaq新增成员；参阅[IEC61850](https://docs.snet.cn/zh/protocols/iec61850)、[IEC60870](https://docs.snet.cn/zh/protocols/iec60870)及其关联页面。

**示例：读取 DLT645-2007 电表数据并转发 MQTT**

```csharp
using Snet.PQDIF;
using Snet.Mqtt.client;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using System.Collections.Concurrent;
using static Snet.PQDIF.PQDIFData;

// MQTT 客户端
var mq = await MqttClientOperate.InstanceAsync(new MqttClientData.Basics
{
    SN = "power-mqtt", IpAddress = "127.0.0.1", Port = 1883,
});
await mq.OnAsync();

// PQDIF 电表 — DLT645-2007 TCP
using var meter = await PQDIFOperate.InstanceAsync(new Basics
{
    IpAddress = "192.168.0.100",
    Port = 2404,                       // 示例网关监听端口；按实际网关配置
    ProtocolType = ProtocolType.DLT645OverTcp,
    StationStr = "123456789012",       // 12位表号
    Password = "00000000",
    OpCode = "00000000",
    CheckDataId = true,
});
await meter.OnAsync();

Address address = new Address
{
    SN = "电表1",
    AddressArray = new List<AddressDetails>
    {
        new AddressDetails
        {
            SN = "电压", AddressName = "02010100",     // A相电压 数据标识
            AddressDataType = DataType.Float, IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.power-mqtt" },
                Topic = "meter/voltage",
                ContentFormat = "电压 = {0} V"
            }
        },
        new AddressDetails
        {
            SN = "电流", AddressName = "02020100",     // A相电流
            AddressDataType = DataType.Float, IsEnable = true,
        },
        new AddressDetails
        {
            SN = "有功功率", AddressName = "02030100", // 总有功功率
            AddressDataType = DataType.Float, IsEnable = true,
        },
    }
};

// 读取
var result = await meter.ReadAsync(address);
if (result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    foreach (var kv in data)
        Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}");

// 订阅（定时读取 + 自动MQTT转发）
await meter.SubscribeAsync(address);
Console.WriteLine("电表采集已启动，按任意键停止...");
Console.ReadKey();
await meter.OffAsync(); await mq.OffAsync();
```

> **地址格式说明：** DLT645 使用 4 字节数据标识（DI0-DI3），格式为 `DDDDDDDD`（8 位十六进制）。例如 `02010100` = A相电压。DLT698 使用 OAD（对象属性描述符）字符串格式。

电表配置先选协议。`Crc16CheckEnable` 对应 DTSU6606，`CheckDataId` 对应 DLT645，`InstrumentType` 对应 CJT188。DLT698 用 `StationStr`、`UseSecurityResquest` 和 `CA`。详见[电表参数与地址格式](https://docs.snet.cn/pqdif/meter-addresses)。
