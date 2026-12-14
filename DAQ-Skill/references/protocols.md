## 5. 协议类型自然语言映射

### 5.1 映射规则

当用户描述 PLC 型号时，按以下规则自动映射 ProtocolType：

| 用户描述关键词 | 使用的 Operate 类 | ProtocolType |
|----------------|-------------------|--------------|
| "西门子" "S7-200" "200" | `SiemensOperate` | `SiemensS7Net_S200` |
| "西门子" "S7-200Smart" "200Smart" | `SiemensOperate` | `SiemensS7Net_S200Smart` |
| "西门子" "S7-300" "300" | `SiemensOperate` | `SiemensS7Net_S300` |
| "西门子" "S7-400" "400" | `SiemensOperate` | `SiemensS7Net_S400` |
| "西门子" "S7-1200" "1200" | `SiemensOperate` | `SiemensS7Net_S1200` |
| "西门子" "S7-1500" "1500" | `SiemensOperate` | `SiemensS7Net_S1500` |
| "西门子" "PPI" "串口" | `SiemensOperate` | `SiemensPPI` |
| "西门子" "PPI" "TCP" "PPI以太网" | `SiemensOperate` | `SiemensPPIOverTcp` |
| "西门子" "S7Plus" "1500R" | `SiemensOperate` | `SiemensS7Plus` |
| "西门子" "FetchWrite" | `SiemensOperate` | `SiemensFetchWriteNet` |
| "Modbus" "TCP" | `ModbusOperate` | `ModbusTcpNet` |
| "Modbus" "RTU" "串口" | `ModbusOperate` | `ModbusRtu` |
| "Modbus" "ASCII" | `ModbusOperate` | `ModbusAscii` |
| "Modbus" "UDP" | `ModbusOperate` | `ModbusUdpNet` |
| "Modbus" "RTU" "TCP" "RTU over TCP" | `ModbusOperate` | `ModbusRtuOverTcp` |
| "Modbus" "ASCII" "TCP" "ASCII over TCP" | `ModbusOperate` | `ModbusAsciiOverTcp` |
| "三菱" "MC" "Q系列" | `MitsubishiOperate` | `MelsecMcNet` |
| "三菱" "MC" "UDP" | `MitsubishiOperate` | `MelsecMcUdp` |
| "三菱" "MC" "ASCII" | `MitsubishiOperate` | `MelsecMcAsciiNet` |
| "三菱" "MC" "ASCII" "UDP" | `MitsubishiOperate` | `MelsecMcAsciiUdp` |
| "三菱" "R系列" "MC R" | `MitsubishiOperate` | `MelsecMcRNet` |
| "三菱" "FX" "串口" | `MitsubishiOperate` | `MelsecFxSerial` |
| "三菱" "FX" "串口" "TCP" | `MitsubishiOperate` | `MelsecFxSerialOverTcp` |
| "三菱" "Links" "计算机链接" | `MitsubishiOperate` | `MelsecFxLinks` |
| "三菱" "Links" "TCP" | `MitsubishiOperate` | `MelsecFxLinksOverTcp` |
| "三菱" "A1E" | `MitsubishiOperate` | `MelsecA1ENet` |
| "三菱" "A1E" "ASCII" | `MitsubishiOperate` | `MelsecA1EAsciiNet` |
| "三菱" "A3C" | `MitsubishiOperate` | `MelsecA3CNet` |
| "三菱" "A3C" "TCP" | `MitsubishiOperate` | `MelsecA3CNetOverTcp` |
| "三菱" "A4C" | `MitsubishiOperate` | `MelsecA4CNet` |
| "三菱" "A4C" "TCP" | `MitsubishiOperate` | `MelsecA4CNetOverTcp` |
| "三菱" "CIP" | `MitsubishiOperate` | `MelsecCipNet` |
| "欧姆龙" "Fins" "TCP" | `OmronOperate` | `OmronFinsNet` |
| "欧姆龙" "Fins" "UDP" | `OmronOperate` | `OmronFinsUdp` |
| "欧姆龙" "CIP" "NJ" "NX" "NY" | `OmronOperate` | `OmronCipNet` |
| "欧姆龙" "Connected CIP" | `OmronOperate` | `OmronConnectedCipNet` |
| "欧姆龙" "HostLink" | `OmronOperate` | `OmronHostLink` |
| "欧姆龙" "HostLink" "TCP" | `OmronOperate` | `OmronHostLinkOverTcp` |
| "欧姆龙" "HostLink" "CMode" | `OmronOperate` | `OmronHostLinkCMode` |
| "欧姆龙" "HostLink" "CMode" "TCP" | `OmronOperate` | `OmronHostLinkCModeOverTcp` |
| "东方马达" "OrientalMotor" "步进" "EIP" | `OrientalMotorOperate` | `OrientalMotorEipNet` |
| "汇川" "AM" "AC" "H3U" "H5U" | `InovanceOperate` | `InovanceTcpNet` |
| "汇川" "Easy" | `InovanceOperate` | `InovanceEasyNet` |
| "汇川" "串口" | `InovanceOperate` | `InovanceSerial` |
| "汇川" "串口" "TCP" | `InovanceOperate` | `InovanceSerialOverTcp` |
| "汇川" "ComputerLink" | `InovanceOperate` | `InovanceComputerLink` |
| "汇川" "Connected CIP" | `InovanceOperate` | `InovanceConnectedCipNet` |
| "OPC UA" "OPCUA" | `OpcUaClientOperate` | (无需 ProtocolType) |
| "罗克韦尔" "AB" "Allen Bradley" "CIP" | `AllenBradleyOperate` | `AllenBradleyNet` |
| "罗克韦尔" "Connected CIP" | `AllenBradleyOperate` | `AllenBradleyConnectedCipNet` |
| "罗克韦尔" "Micro800" | `AllenBradleyOperate` | `AllenBradleyMicroCip` |
| "罗克韦尔" "PCCC" "SLC" | `AllenBradleyOperate` | `AllenBradleyPcccNet` |
| "罗克韦尔" "SLC500" | `AllenBradleyOperate` | `AllenBradleySLCNet` |
| "罗克韦尔" "DF1" "串口" | `AllenBradleyOperate` | `AllenBradleyDF1Serial` |
| "台达" "Delta" | `DeltaOperate` | `DeltaTcpNet` |
| "台达" "Delta" "串口" | `DeltaOperate` | `DeltaSerial` |
| "台达" "Delta" "串口" "TCP" | `DeltaOperate` | `DeltaSerialOverTcp` |
| "台达" "Delta" "ASCII" | `DeltaOperate` | `DeltaSerialAscii` |
| "台达" "Delta" "ASCII" "TCP" | `DeltaOperate` | `DeltaSerialAsciiOverTcp` |
| "基恩士" "Keyence" "MC" | `KeyenceOperate` | `KeyenceMcNet` |
| "基恩士" "Keyence" "MC" "ASCII" | `KeyenceOperate` | `KeyenceMcAsciiNet` |
| "基恩士" "Keyence" "Nano" "串口" | `KeyenceOperate` | `KeyenceNanoSerial` |
| "基恩士" "Keyence" "Nano" "TCP" | `KeyenceOperate` | `KeyenceNanoSerialOverTcp` |
| "基恩士" "Keyence" "KV" "旧版" | `KeyenceOperate` | `KeyenceKvOld` |
| "科伺" "Kossi" | `KossiOperate` | `OmronCipNet`（Kossi PLC 使用欧姆龙 CIP 协议） |
| "松下" "Panasonic" "MC" | `PanasonicOperate` | `PanasonicMcNet` |
| "松下" "Panasonic" "Mewtocol" | `PanasonicOperate` | `PanasonicMewtocol` |
| "松下" "Panasonic" "Mewtocol" "TCP" | `PanasonicOperate` | `PanasonicMewtocolOverTcp` |
| "麦格米特" "MegMeet" | `MegMeetOperate` | `MegMeetTcpNet` |
| "麦格米特" "MegMeet" "串口" | `MegMeetOperate` | `MegMeetSerial` |
| "麦格米特" "MegMeet" "串口" "TCP" | `MegMeetOperate` | `MegMeetSerialOverTcp` |
| "英威腾" "Invt" | `InvtOperate` | `ModbusTcpNet` |
| "英威腾" "Invt" "串口" | `InvtOperate` | `ModbusRtu` |
| "倍福" "Beckhoff" "ADS" | `BeckhoffOperate` | `BeckhoffAdsNet` |
| "倍福" "AdsRouter" "TwinCAT路由" "官方库" | `BeckhoffOperate` | `BeckhoffAdsNetWithAdsRouter`（v26.250 新增：使用官方 `Beckhoff.TwinCAT.Ads` 库 7.0.453，支持多通路；无 TwinCAT 的服务器需同时运行 TcpRouter 路由，否则 OnAsync 报 "Check for a running TwinCAT router instance!"） |
| "通用电气" "GE" "SRTP" | `GEOperate` | `GeSRTPNet` |
| "安川" "Yaskawa" "Memobus" | `YaskawaOperate` | `MemobusTcpNet` |
| "安川" "Yaskawa" "Memobus" "UDP" | `YaskawaOperate` | `MemobusUdpNet` |
| "数据库" "DB" "SqlServer" "MySQL" "Oracle" "SQLite" | `DBOperate` | (DBType 枚举: SqlServer/MySql/Oracle/SQLite) |
| "TEP" "TCP扩展" "非标设备" "自定义协议" | `TepMasterOperate` | (无需 ProtocolType) |
| "Cimon" "西蒙" | `CimonOperate` | `CimonHmiProtocol` |
| "发那科" "Fanuc" "CNC" | `FanucOperate` | `FanucInterfaceNet` |
| "永宏" "Fatek" | `FatekOperate` | `FatekProgram` / `FatekProgramOverTcp` |
| "富士" "Fuji" "SPH" "SPB" | `FujiOperate` | `FujiSPHNet` / `FujiSPB` / `FujiSPBOverTcp` / `FujiCommandSettingType` |
| "LS产电" "LSis" "LG" | `LSisOperate` | `LSFastEnet` / `LSCnet` / `LSCpu` / `LSCnetOverTcp` |
| "RKC" "理化" | `RKCOperate` | `TemperatureControllerOverTcp` / `TemperatureController` |
| "丰田" "Toyota" | `ToyotaOperate` | `ToyoPuc` |
| "图尔克" "Turck" "IO-Link" | `TurckOperate` | `ReaderNet` |
| "丰炜" "Vigor" | `VigorOperate` | `VigorSerialOverTcp` / `VigorSerial` |
| "维控" "WeCon" | `WeConOperate` | `ModbusTcpNet` / `ModbusRtu` |
| "信捷" "XinJE" | `XinJEOperate` | `XinJETcpNet` / `XinJESerial` / `XinJESerialOverTcp` / `XinJEInternalNet` |
| "山武" "Yamatake" "AZBIL" | `YamatakeOperate` | `DigitronCPLOverTcp` / `DigitronCPL` |
| "横河" "Yokogawa" | `YokogawaOperate` | `YokogawaLinkTcp` |
| "宇电" "YuDian" "AIBus" "温控" | `YuDianOperate` | `YuDianAIBus` |
| "电力" "电表" "DLT" "PQDIF" "698" "645" "CJT188" "DTSU6606" "国网" | `PQDIFOperate` | `DLT698TcpNet` / `DLT645` / `DLT645With1997` / `CJT188` / `DTSU6606Serial` 等（NuGet: `Snet.PQDIF`） |
| "自由协议" "Freedom" "自定义报文" "raw" | `FreedomOperate` | `FreedomTcpNet` / `FreedomUdpNet` / `FreedomSerial` |
| "模拟" "Sim" "测试" | `SimOperate` | (无需 ProtocolType) |

### 5.2 端口默认值

**多数协议库默认端口为 6688（框架设计偏好），务必根据实际设备显式指定标准端口：**

| 协议 | 标准端口 | 库默认 |
|------|----------|--------|
| 西门子 S7 | 102 | 6688 |
| Modbus TCP | 502 | 6688 |
| OPC UA | 4840 | 6688 |
| 三菱 MC | 自适应 | 6688 |
| 欧姆龙 Fins | 9600 | 6688 |
| AB CIP | 44818 | 6688 |
| MQTT | 1883 | 6688 |

### 5.3 各协议 Basics 核心属性速查

> **完整属性列表请参考源码 `XxxData.cs`，以下仅列出关键配置项。**

| 协议 | 关键属性（除公共属性外） | 源码文件 |
|------|------------------------|----------|
| **西门子** | `Rack`, `Slot`, `PDULength`, `LocalTSAP` | `SiemensData.cs` |
| **Modbus** | `Station`, `DataFormat`, `AddressStartWithZero`, `IsCheckMessageId`, `Crc16CheckEnable`, `IsClearCacheBeforeRead`, `StationCheckMatch`, `IsStringReverse` | `ModbusData.cs` |
| **三菱** | `Slot`, `NetworkNumber`, `NetworkStationNumber`, `EnableWriteBitToWordRegister`, `Format`（A3C: 1-4；A4C: 1-5） | `MitsubishiData.cs` |
| **欧姆龙** | `OmronPlcType`, `SA1`, `DA1`, `DA2`, `GCT`, `DataFormat`, `IsStringReverseByteWord` | `OmronData.cs` |
| **东方马达** | `RunIdleHeader`, `RPITime`, `ActualTimeout`（EIP 协议） | `OrientalMotorData.cs` |
| **汇川** | `Station`, `InovanceSeries`(AM/AC/H3U/H5U), `DataFormat`, `AddressStartWithZero` | `InovanceData.cs` |
| **OPC UA** | `ServerUrl`(代替Ip+Port), `AType`(认证方式: Anonymous/UserName/**Certificate**), `Cer`, `SecreKey`（证书认证时使用）, `SamplingInterval`, `PublishingInterval` | `OpcUaClientData.cs` |
| **罗克韦尔** | `Slot`, `ContextCheck`, `DstNode`, `SrcNode`, `Station`（`ReadArrayUseSegment` 为只读属性恒 true，勿在初始化器赋值——CS0200） | `AllenBradleyData.cs` |
| **台达** | `Station`, `DeltaSeries` | `DeltaData.cs` |
| **基恩士** | `UseStation`, `Station`, `EnableWriteBitToWordRegister` | `KeyenceData.cs` |
| **科伺（Kossi）** | `Slot`（Kossi PLC 使用欧姆龙 CIP 协议） | `KossiData.cs` |
| **松下** | `Station` | `PanasonicData.cs` |
| **麦格米特** | `Station`, `DataFormat`, `AddressStartWithZero` | `MegMeetData.cs` |
| **英威腾** | `Station`, `DataFormat`, `StationCheckMatch`, `AddressStartWithZero` | `InvtData.cs` |
| **倍福** | `SenderAMSNetId`, `TargetAMSNetId`, `UseAutoAmsNetID`, `UseTagCache`, `UseServerActivePush`（默认 true，服务端主动推送）, `AmsPort`（默认 851=TwinCAT3；TwinCAT2 设 801） | `BeckhoffData.cs`（v26.250 新增 `ProtocolType.BeckhoffAdsNetWithAdsRouter`——官方 Beckhoff.TwinCAT.Ads 库、多通路、需本地 ADS 路由；`AmsPort`/`TargetAMSNetId` 支持 `192.168.0.100.1.1:801` 带端口写法） |
| **安川** | `CpuFrom`, `CpuTo`, `DataFormat` | `YaskawaData.cs` |
| **通用电气** | 无特殊属性 | `GEData.cs` |
| **西蒙** | `FrameNo` | `CimonData.cs` |
| **发那科** | `StringEncoding` | `FanucData.cs` |
| **永宏** | `Station` | `FatekData.cs` |
| **富士** | `ConnectionID`, `DataFormat`, `DataSwap`, `Station` | `FujiData.cs` |
| **LS产电** | `SlotNo`, `CpuType`, `CompanyID`, `Station` | `LSisData.cs` |
| **理化** | `Station` | `RKCData.cs` |
| **丰田** | 无特殊属性 | `ToyotaData.cs` |
| **图尔克** | 无特殊属性 | `TurckData.cs` |
| **丰炜** | `Station` | `VigorData.cs` |
| **维控** | `Station`, `DataFormat`, `AddressStartWithZero`, `IsCheckMessageId` | `WeConData.cs` |
| **信捷** | `Station`, `XinJESeries`, `DataFormat`, `AddressStartWithZero` | `XinJEData.cs` |
| **山武** | `Station` | `YamatakeData.cs` |
| **横河** | `CpuNumber` | `YokogawaData.cs` |
| **宇电** | `Station`, `SerialPortInfo`（AIBus 串口协议） | `YuDianData.cs` |
| **PQDIF（电力）** | `StationStr`, `EnableCodeFE`, `UseSecurityResquest`, `CA`, `Password`, `OpCode`, `CheckDataId`, `InstrumentType`, `AddressStartWithZero`, `IsStringReverse`, `Crc16CheckEnable` | `PQDIFData.cs` |
| **自由协议** | `DataFormat`, `IsStringReverseByteWord` | `FreedomData.cs` |

**公共属性（各厂商 `XxxData.Basics` 统一声明；Basics 均继承 SCData 获得订阅字段）：** `IpAddress`(默认 "127.0.0.1"), `Port`(默认 **6688**，务必按协议改标准端口), `ConnectTimeOut`(1000ms), `ReceiveTimeOut`(1000ms), `SleepTime`(0), `SocketKeepAliveTime`(-1), `IsPersistentConnection`(true), `SerialPortInfo`("COM3-9600-8-N-1"), `RtsEnable`(false), `DtrEnable`(false), `ProtocolType`

> **⚠️ 关键默认值：** `ProtocolType` 各协议有默认值但**不同**——如西门子默认 `SiemensPPIOverTcp`（忘设就按 PPI 连 S7-1500 会失败！），Modbus 默认 `ModbusTcpNet`。**务必显式设置 `ProtocolType`** 为实际设备型号。
>
> **订阅字段默认值（SCData，位于 `Snet.Core.subscription.SubscribeData.SCData`）：** `HandleInterval`=1000ms（轮询周期，**已改为 `virtual` 可被协议包/外部重写**——如 DB 采集覆写为 10000ms）、`ChangeOut`=**true**（仅变化时触发 OnDataEvent 事件——默认下"没变化就不通知"，勿误判为没数据）、`AllOut`=false、`TaskNumber`=5。

---
