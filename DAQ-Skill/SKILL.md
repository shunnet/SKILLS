---
name: daq-skill
description: 工业物联网数据采集通信库，基于 Snet 框架，支持 PLC/工控/电力（IEC61850/MMS、IEC101/103/104）/机器人 等 30+ 种工业协议的数据读取、写入、订阅、状态获取，以及 Kafka/MQTT/RabbitMQ/RocketMQ/NetMQ/Netty 消息中间件转发。协议族通过各自的 ProtocolType 等配置选择底层驱动。支持"一句话"完成采集+转发。
version: 1.0.1.14
metadata:
  hermes:
    tags: [daq, iot, plc, industrial-automation, modbus, siemens, opc-ua, iec61850, iec60870, mqtt, kafka]
    related_skills: [plugindev-skill]
    homepage: https://shunnet.top
---

# DAQ-Skill — 工业物联网数据采集技能

> **运行环境：** .NET 10.0 / .NET 11.0 SDK（按目标框架选择），所有 NuGet 包通过 `dotnet add package` 安装

## 一句话生成采集代码

本技能支持用户用一句自然语言描述需求，自动生成完整可编译运行的代码：

> "连接西门子S7-1500，IP 192.168.0.1，读取DB1.0（Int32）、DB1.4（Float）、M0.0（Bool），每500ms通过MQTT转发到broker 127.0.0.1:1883，topic为factory/line1"

→ 自动生成包含：项目创建 + NuGet安装 + DAQ配置 + MQ配置 + 数据转发 + 日志 + 错误处理的完整代码

→ 核心要点：**地址配置中的 `AddressMqParam` 实现订阅数据自动转发，无需手动编码转发逻辑**

---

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

## NuGet 引用规范

> **⚠️ 以下规则在生成代码时必须遵守，违反会导致编译或运行时错误。**

### 版本号：必须指定

源码 Core/Model/Log/Utility 当前目标为 `net10.0;net11.0`；Core 的 System.IO.Ports 与 Microsoft.Extensions.* 使用 `11.0.0`，宿主/插件必须版本兼容。版本安装基线只是 NuGet 查询结果，不代表本轮每条源码行为均已用发布包测试。

安装基线 `26.338.1` 已于 2026-12-07 核对 NuGet；源码项目版本 `1.0.0.0` 与内部 `ProjectReference` 是构建配置，不用于安装命令。当前源码行为可能晚于发布包，生成代码时按实际安装包核验，不能把源码更新自动归入该包。

所有 `dotnet add package` 命令**必须**带 `-v` 版本号，**禁止使用 `*` 通配符**（运行时会报版本冲突错误）。

**获取最新版本的方式：** 访问 `https://www.nuget.org/packages/<包名>`，页面顶部显示的版本即为最新稳定版。

示例：
- `https://www.nuget.org/packages/Snet.Siemens` → 最新版本
- `https://www.nuget.org/packages/Snet.Modbus` → 最新版本
- `https://www.nuget.org/packages/Snet.Mqtt` → 最新版本

```bash
# ✅ 正确：指定版本号
dotnet add package Snet.Siemens -v 26.338.1
dotnet add package Snet.Mqtt -v 26.338.1

# ❌ 错误：不带版本号（使用 * 通配符，运行时报错）
dotnet add package Snet.Siemens
dotnet add package Snet.Mqtt
```

### 传递依赖：只引用顶层驱动包

各驱动包已内置传递依赖，**只需引用顶层驱动包 + MQ 包**，以下库会自动引入，**不要手动添加：**

| 不要手动添加的包 | 原因 |
|------------------|------|
| `Snet.Core` | 所有驱动包的传递依赖 |
| `Snet.Model` | 所有驱动包的传递依赖 |
| `Snet.Log` | 所有驱动包的传递依赖 |
| `Snet.Utility` | 所有驱动包的传递依赖 |
| `Snet.Driver` | 仅实际引用它的PLC协议包带入；Sim/TEP/DB等Core依赖链不自动包含Driver |

```bash
# ✅ 正确：只引用驱动包 + MQ 包
dotnet add package Snet.Siemens -v 26.338.1
dotnet add package Snet.Mqtt -v 26.338.1

# ❌ 错误：多引用了传递依赖包
dotnet add package Snet.Siemens -v 26.338.1
dotnet add package Snet.Mqtt -v 26.338.1
dotnet add package Snet.Core -v 26.338.1      # 不需要！
dotnet add package Snet.Model -v 26.338.1     # 不需要！
dotnet add package Snet.Log -v 26.338.1       # 不需要！
dotnet add package Snet.Utility -v 26.338.1   # 不需要！
```

### using 语句 vs NuGet 引用

`using` 是 C# 命名空间导入，不是 NuGet 引用。代码中的 `using Snet.Log;` 等语句**必须保留**（库的命名空间不等于包名）：

```csharp
// ✅ 这些 using 语句必须保留（命名空间导入）
using Snet.Siemens;          // ← 来自 Snet.Siemens 包
using Snet.Mqtt.client;      // ← 来自 Snet.Mqtt 包
using Snet.Model.data;       // ← 来自传递依赖 Snet.Model
using Snet.Log;              // ← 来自传递依赖 Snet.Log
using Snet.Utility;          // ← 来自传递依赖 Snet.Utility
```

---

## 0. 交互流程 — 生成代码前先问清楚

> **原则：用户说大白话就行，AI 负责翻译成技术参数。**
> 用户说不清的就问，一个问题一个问题来，别一股脑问太多。

### 0.1 DAQ 采集：需要问用户什么

用户可能只说一句："帮我连一下西门子PLC读点数据"，AI 必须先搞清楚以下信息再动手写代码：

| # | 大白话问题 | 用户会怎么回答 | AI 翻译成什么 |
|---|-----------|---------------|--------------|
| 1 | **你的设备是什么牌子什么型号？** | "西门子S7-1500" "三菱Q系列" "欧姆龙NX" "一个温湿度传感器" | → ProtocolType + Operate 类 |
| 2 | **设备是用网线连的还是用线（USB/串口线）连的？** | "网线" "USB转串口" "没连，走HTTP接口" | → TCP / Serial / HTTP |
| 3 | **网线的话IP和端口是多少？串口的话COM口和波特率是多少？** | "192.168.0.1" "COM3,9600" | → IpAddress+Port / SerialPortInfo |
| 4 | **你要读哪些数据？能告诉我地址和类型吗？** | "DB1.0是整数，DB1.4是小数" "40001-40010是寄存器" | → AddressDetails 配置 |
| 5 | **读到的数据要发到哪里？** | "发到MQTT 127.0.0.1:1883" "发到Kafka" "不用转发，就看看" | → MQ 配置 + AddressMqParam |
| 6 | **要多久读一次？** | "实时，变了就发" "每5秒读一次" | → 订阅间隔 HandleInterval |

**注意：**
- 有些用户可能一句话说全了（"西门子S7-1500，IP 192.168.0.1，读DB1.0"），那就不需要再问
- 有些用户可能只知道"设备是西门子的"，那就一个个问
- 用户说"传感器"说不清型号，就问"能拍个设备照片或者告诉我型号吗？"
- 用户说"读那个温度数据"，就问"温度数据在哪个地址？是什么类型（整数还是小数）？"

### 0.2 数据转发：需要问用户什么

| # | 大白话问题 | 用户会怎么回答 | AI 翻译成什么 |
|---|-----------|---------------|--------------|
| 1 | **读到的数据要发到哪里？** | "发到MQTT" "发到Kafka" "发到两个地方" "不用转发" | → 选择 MQ 类型 |
| 2 | **MQTT/Kafka 的地址是多少？** | "127.0.0.1:1883" | → IpAddress + Port |
| 3 | **需要账号密码吗？** | "要，admin/123" "不用" | → UserName + Password |
| 4 | **发到哪个主题（topic）？** | "factory/line1" "温度数据" | → Topic |
| 5 | **发出去的数据想长什么样？** | "直接发值就行" "带上地址名，比如 DB1.0=25.6" | → ContentFormat |

### 0.3 用户说不清楚时怎么办

| 用户说 | AI 追问 |
|--------|--------|
| "帮我连PLC" | "好的！PLC是什么牌子的？西门子、三菱、欧姆龙、还是别的？" |
| "西门子的" | "型号知道吗？比如S7-200、S7-1200、S7-1500？不确定的话告诉我大概什么时候买的也行" |
| "读温度" | "温度数据在PLC里的地址知道吗？比如DB1.0这种？不知道的话告诉我温度显示在PLC的哪个画面也行" |
| "传感器" | "传感器是什么牌子型号？有说明书吗？通信方式是网口还是串口？" |
| "数据发到服务器" | "服务器用的是什么协议？MQTT、Kafka、还是HTTP接口？地址是多少？" |

---

## 1. 核心架构

### 1.1 DAQ ↔ MQ 转发机制

```
订阅 → DAQ收到数据 → AddressHandler自动匹配
                     ↓
              AddressDetails.AddressMqParam
                     ↓
              自动调用 mqOperate.Produce(Topic, Content, ISns)
                     ↓
                所有匹配的 MQ 实例并发发送
```

**框架自动完成转发，用户只需：**
1. 启动 DAQ 并订阅地址
2. **通过 `config/mq/` 配置文件注册 MQ 实例（关键前提！见下方说明）**
3. 在 AddressDetails 中配置 AddressMqParam（指定 ISns、Topic、ContentFormat）

> **⚠️ 自动转发前提（重要）：**
> 转发机制内部使用 `MqOperate` 的单例注册表（`MqOperate.InstanceIoc`），该注册表**只识别 `config/mq/` 目录下 `{完整命名空间}.{类名}.{SN}.Mq.Config.json` 配置文件加载的 MQ 实例**。用户代码中 `new MqttClientOperate(...)` + `OnAsync()` 创建的实例**不会注册进该表**——按此流程运行自动转发会报 "实例未找到"。
>
> **正确做法（两步缺一不可）：**
>
> **第 1 步：MQ 驱动 DLL 放入 `lib/mq/` 目录。** 配置文件能被识别的前提是插件程序集已注册（`PluginOperate` 扫描 `AppContext.BaseDirectory/lib/mq/` 下的 `Snet.*.dll`）。纯 console app 的 DLL 在 bin 根目录**不在 lib/mq** → 报"对应的程序集不存在，无法创建实例"。需把 MQ 包 DLL（如 Snet.Mqtt.dll 及其依赖）复制到 `lib/mq/`。
>
> **第 2 步：创建 `config/mq/` 配置文件**（文件名 = 命名空间.类名.SN.Mq.Config.json，内容 = Basics 的 JSON），如：
> ```json
> // config/mq/Snet.Mqtt.client.MqttClientOperate.mqtt-target.Mq.Config.json
> {
>   "SN": "mqtt-target",
>   "IpAddress": "127.0.0.1",
>   "Port": 1883,
>   "UserName": "shunnet",
>   "Password": "shunnet",
>   "ClientID": null,
>   "MessageExpirationTime": 86400000,
>   "QualityOfServiceLevel": "AtMostOnce",
>   "ResponseType": "Content"
> }
> ```
> MqOperate 启动后自动监听该目录并加载实例（config 变化热更新）。之后 `AddressMqParam.ISns = "Snet.Mqtt.client.MqttClientOperate.mqtt-target"` 即可匹配。
>
> **失败排查提示：** 实例缺失时错误消息为"所有指定的实例均不存在"或"消息已入队，但有 N 个实例未找到"（Status=true）；该日志 `consoleShow:false`，控制台无输出——需查看 `logs/` 目录日志文件或订阅 `OnInfoEventAsync` 才能发现。
>
> **替代方案：** 若不想用配置文件，可放弃自动转发，在订阅数据事件 `OnDataEventAsync` 中手动调用 `mqClient.ProduceAsync(topic, content)`（此时 MQ 实例用 `new` + `OnAsync` 即可）。

> **📌 转发时序说明（重要）：**
> - **"订阅"是轮询不是推送**：`SubscribeOperate` 按 `HandleInterval`（默认 1000ms）周期调用 `ReadAsync` → `ExecuteDispose` → **Quality 为 Normal/ParseUnknown 时 Produce**（与 `ChangeOut` 无关——`ChangeOut` 只 gate `OnDataEvent` 事件，不 gate MQ 转发）。默认配置下 MQTT 每 1 秒收到全量值，无论数据是否变化；**异常质量（Exception/DataTypeError/ParseError）的点不会转发**。
> - **`ReadAsync` 本身也会触发 MQ 转发**（`ExecuteDispose` 内 Produce）。先 Read 后 Subscribe 会产生重复转发——如需一次性读取，先移除 `AddressMqParam` 或改为手动 Produce。
> - 如需"仅变化才发"，需在 `OnDataEventAsync` 中自行过滤（比较新旧值），或去掉 `AddressMqParam` 改手动 Produce。

> **📌 单例池使用须知（重要）：**
> - `InstanceAsync` 按 Basics 深比较（含 SN）返回**共享实例**——同一配置两次调用得到同一对象；`Basics.SN` 默认随机 GUID，未显式设置时每次调用都新建实例。
> - **`using var` 的 Dispose 会硬关连接（Off(true)）并移出单例池**——一处释放即对所有持有者断连；之后同配置重建会得到新实例，**旧实例上注册的 `OnDataEventAsync`/`OnInfoEventAsync` 处理器静默丢失**。
> - 推荐：实例在应用生命周期内创建一次并复用（不 Dispose）；或每次重建后**重新注册事件处理器**。

### 1.2 ProtocolType 驱动机制

```
XxxData.Basics.ProtocolType → switch-case → 自动实例化对应底层驱动
```

> **📌 ProtocolType 是各厂商 Data 类的嵌套枚举**（如 `ModbusData.ProtocolType`），不在 `Snet.Model/@enum`。`Snet.Model/@enum` 只有 8 个通用枚举（AddressType/DataFormat/DataType/EncodingType/LanguageType/PluginType/QualityType/ResponseType）。

### 1.3 地址自动组包（PackerAsync / UnPackerAsync）

**IDaq 内置 IPacker 契约**（v26.222.1 起所有采集协议可用）：把分散的批量地址自动合并为最小批次读取（N 次往返 → 约 1 次），读回后一键拆包还原。

```csharp
// 组包 → 读取 → 解包（三步）
var packed = await op.PackerAsync(address, basics.ProtocolType.ToString());  // 组包
var packedAddress = packed.GetSource<Address>();
if (!packed.Status || packedAddress is null) return;
var read = await op.ReadAsync(packedAddress);
var batch = read.GetSource<ConcurrentDictionary<string, AddressValue>>();
if (batch is null) return;
var unpacked = await op.UnPackerAsync(batch);
var values = unpacked.GetSource<List<ConcurrentDictionary<string, AddressValue>>>();
if (!read.Status || !unpacked.Status) Console.WriteLine("读取/解包有失败，请检查各点 Quality");
// Status=false 时 values 仍可能包含成功与失败点，不要直接丢弃部分结果。
```

**关键约定：**
- `protocolTypeKey` = `Basics.ProtocolType.ToString()`（如 `"SiemensS7Net_S1200"`、`"ModbusTcpNet"`、`"BeckhoffAdsNet"`、`"LSCpu"`、`"LSFastEnet"`）
- 内置默认 **24 个注册族、23 个启用优化、59 条供应商名称映射**，三者不可混用。原有22族末尾新增 `Fuji_SPB`/`Fuji_CST`，保留旧枚举数值；`LSis_Cpu` 注册但 `SupportsAutoPack=false`，支持清单只返回实际注册且启用的族。
- **LSis**：Cnet（位宽缩放与 U/I/Q 复合区；Bool 仅 `M100`/`M100.3` 形式，带点号 Word 仅限不带位宽的 U/I/Q 原生写法）和 FastEnet（仅显式 `B` 位宽 Word；W/D/L 单变量独立读只返回一个元素，降级）继续优化；Cpu 全部原 Address 同对象透传，命令无法安全推进起始地址，不能再构建 Bool 位流批。Cnet 分帧为254字节。
- **Fuji 三模式**：SPH→Fuji、SPB→Fuji_SPB、CommandSettingType→Fuji_CST，不按地址猜模式。默认/模型上限分别210/105/210；SPB所在字号≤9999，只有大写无点号 X/Y/M/L/TC/CC Bool 才按绝对位号组包，小写或混合大小写的此类点位交回单读（M100→批首M6位4），M100.8为字100位8；CST全部Bool透传，S/BD/W9分别按字节/双字/双字坐标。
- **倍福 ADS**：M/I/Q 字节空间、点号 Bool 可优化；`ig=` 只允许原始字节内存组0x4020/0xF020/0xF030。`i=`句柄、`s=`符号、0xF005/0xF080等其他组、无点号Bool与点号Word透传。
- **位流批布局**：`rel = 位号 − 对齐批首位号`，默认 byteOff=rel/8、BoolIndex=rel%8；FINS内存读命令 `01 01`，字响应大端偏移为 `(rel/8)^1`，加区基址后的字号≤65535（CNT/IR/DR/AR或A分别预留32768/256/512/2816），显式EM库号≤0xAF，CF非Bool透传。LSis_Cpu不优化，Yaskawa不使用位流；FX Links/Yokogawa位批另限128字节，即使调用方上限更大也不跨首帧。
- **三菱 Melsec 白名单**：仅驱动支持的 MC 设备代码参与组包；未知代码、缺少数字或带尾随垃圾的地址自动降级为单点透传。`MelsecA4CNet` / `MelsecA4CNetOverTcp` 复用 A3C 地址模型并映射到 `ProtocolFamily.Mitsubishi`。
- **线圈/位区 Bool 降级**：Modbus FC1/2（含非 Bool 误配）、Yaskawa 全部 Bool 及数字点号地址、Fanuc/Vigor/XinJE 位区 Bool、Toyo 全部 Bool、Panasonic 非 16 对齐 Bool、Fins TIM/CNT 点号 Bool、Cimon全部Bool及D点号均保留为原点单读。Yaskawa 仅无点号 UInt16 字地址且 SFC3/4/9/10 可组，`mfc=N;`/`x=N;` 须位于数字前、各至多一次并以 `;` 结尾，取值为无前导零十进制（驱动把前导 0 视为八进制）或 `0x` 十六进制，否则透传；Modbus 寄存器 Bool 最小响应按 2 字节计。 Modbus显式FC3/4的Bool也须带点号，非Bool点号及不适用类型的format=透传。
- **不支持组包的协议自动原样返回**：符号/标签访问以及不兼容地址模型，包括 `SiemensS7Plus` / `MelsecCipNet` / `OmronCipNet` / `KeyenceKvOld` / `KeyenceNanoSerial` / `PanasonicMcNet` / `AllenBradleyNet` 等；当前映射还移除 `SiemensFetchWriteNet` / `MelsecMcRNet` / `MelsecA1ENet` / `MelsecA1EAsciiNet` / `MelsecFxSerial` / `MelsecFxSerialOverTcp`，A3C/A4C 仍支持。 当前还整体透传 SiemensPPI/PPIOverTcp/MPI、Delta五种、Inovance非ComputerLink各模式、MegMeet三种；ComputerLink改用MitsubishiFx。
- 新建组包批带 `List<BytesModel>`，Length是模型覆盖字节；全部降级点保留原对象、Length、扩展参数，不附加单点模型。数组均透传；文本Length按Driver单位（Siemens/Beckhoff/GE/Fuji_CST/LSis_Cnet/FastEnet按字节，Vigor C200+计数区文本×4，其余按字×2），Encoding只解码；零Length、AB文本、GE奇数Length文本透传。普通重叠规格用固定批首相对偏移，不累加前项宽度。模型上限不代表所有硬件已验证。
- **解包 `isStringReverseByteWord`**（v26.235.2 起，4 个 `UnPacker`/`UnPackerAsync` 重载均有）：`String` 解包是否按 16 位字反转字节（每 2 字节一组交换，连接级配置——如欧姆龙 FINS 字符串按字反转字节读取）
- **当前源码边界（安装包另按实际接口核验）：** Modbus只有点号Bool可批读，format=只支持32/64位数值；全局ABCD/CDAB与BADC/DCBA采用不同寄存器内位序，组包format须与真实连接相同。Siemens普通字节≤0x1FFFFF，T/C/AI/AQ点位全部单点透传（驱动多元素响应解析不可靠）；Fanuc/Panasonic/Yokogawa批首转大写（`aI100`/`lD44`/`Tn100`等混合大小写双字母代码会使整批失败）；MC/Keyence/Cimon/GE/Toyo/Vigor须符合实际线缆字段，不能只按Int32不溢出判断。松下字批Length须落在批首剩余字号内（D/DT/LD/F到99999，其他支持区到9999）。Fatek仅D/R可到65535，其他区到9999。信捷字区按XC/XD映射后的UInt16边界判断。FX Links的站号、Toyo的程序号、Modbus FC20的文件/站号支持前导零八进制和0x十六进制；文件记录号为十进制。普通Modbus地址仅一个本体，format须唯一且在本体前，点号位后不可再跟修饰符。
- **Vigor C32**：C200起每元素4字节，文本Length×4，普通字区×2；直传Driver元素数仍可能多读，不代表硬件验证。
- 查询支持组包的协议清单：`PackerHandler.GetSupportAutoPackDeviceTypes()` / `CanAutoPack(typeName)`；`CanAutoPack` 要求实际注册且 `SupportsAutoPack = true`。去重按区/地址/类型/Length/EncodingType/DataFormat 的完整读取规格，地址名区分大小写（`d168` 与 `D168` 各得结果）；`BytesHandler` 结果键冲突先追加 `\u0001DataType`，再次冲突追加 `\u0001序号`，`AddressValue.AddressName` 不变。
- `BytesHandler` 仅对 ByteArray+List<BytesModel> 按批解码；其余值返回原 AddressValue 同对象，状态由 Quality==Normal 决定。坏质量/非byte[]原值的批按每个模型返回Exception点，不把缓存字节重标正常。模型越界（含BoolIndex）保留错误点，Byte从切片索引0解码。
- 批量字典 `UnPacker`/`UnPackerAsync` 对各项Status做与运算，保留所有返回字典（含失败项）；任一失败整体false。混合批与透传点可统一输入，失败时仍读取ResultData并逐点检查Quality。GetSource只转换ResultData，不因Status=false自动返回default。

### 订阅、写入与模型边界

`SubscribeOperate` 只有一个读取循环；TaskNumber 是按区分大小写点位名分片的处理任务数，默认5、钳制1–256。同点队列顺序处理，组包同点只保留最新；每轮读取返回新集合和新AddressValue，不可原地修改上次结果。HandleInterval 从读结束后计时且至少1ms；Off最多等约5秒，不响应取消的读取可能仍运行。订阅批次重复名全部忽略并移除旧同名点，其他有效点仍加入；不修改调用者批次。

对象字典WriteAsync字符串用ASCII，WriteModel默认ANSI(936)；数字文本转型用InvariantCulture。AddressValueSimplify的L/Q/DT显式Protobuf默认值和内外Ts必写，保留0/Exception/None/零时间戳；Time.Ticks与UtcNow.Ticks需通信双方约定。OPC桥接新生命周期见本文OPC章节。

### 1.4 克隆与参数更新（IClone / IArgs）

**所有 Operate 实例（IDaq/IMq）均可：**

| 方法 | 用途 |
|:---|:---|
| `CloneThis()` / `CloneThisAsync(token)` | 克隆新实例（**不入单例池**，独立连接） |
| `UpdateArgs<T>(T basics)` / `UpdateArgsAsync<T>` | 运行期替换单例对象的基础参数（单例池原子换键，失败回滚） |
| `UpdateArgs(json)` / `UpdateArgsAsync(json)` | JSON 字符串重载（反序列化为 D 再走泛型版） |
| `GetBasicsArgs()` / `GetArgs(getBasicsParam)` | 获取当前基础参数 / 全部参数 |
| `GetAutoAllocatingArgs()` / `ExistsAutoAllocatingArgs()` | 获取/查询带 `AutoAllocating` 标注的自动分配属性 |

> `UpdateArgsAsync<T>` 成功路径返回 `Status=true`，按 `Status` 判断即可；当前源码已修复成功路径返回 false 的问题。

---

## 2. 场景驱动代码生成（一句话采集）

### 2.1 场景模板：采集 + MQTT 转发

**用户输入：** "连接西门子S7-1500，IP 192.168.0.1，读取DB1.0（Int32）、DB1.4（Float），通过MQTT转发到127.0.0.1:1883，topic为factory/siemens"

**生成代码：**

> **⚠️ 自动转发前提：** 下方代码中的 `AddressMqParam.ISns` 要生效，必须先创建 `config/mq/Snet.Mqtt.client.MqttClientOperate.mqtt-target.Mq.Config.json` 配置文件（内容见 §1.1 的 JSON 示例）**并把 MQ 驱动 DLL 放入 `lib/mq/`**，MqOperate 才会加载该实例。否则转发报 "实例未找到"——此时请改用下方步骤 4 事件中 `mqClient` 的手动 ProduceAsync（已给出示例代码）。

> **📌 生成代码前，先创建项目并安装 NuGet 包（版本号到 nuget.org 查询）：**
> ```bash
> dotnet new console -n DaqDemo && cd DaqDemo
> dotnet add package Snet.Siemens -v <最新版本>
> dotnet add package Snet.Mqtt -v <最新版本>
> ```
> 只需安装驱动包 + MQ 包，其他库（Core/Model/Log/Utility）作为传递依赖自动引入。
>
> **📌 注意：** 控制台项目需要在 `Program.cs` 顶层使用 `await`，或包裹在 `static async Task Main()` 中。推荐使用 .NET 6.0+ 的顶级语句，直接在文件顶层使用 `await`。

```csharp
using System.Collections.Concurrent;
using Snet.Siemens;
using Snet.Mqtt.client;
using MQTTnet.Protocol;   // MqttQualityOfServiceLevel 枚举所在命名空间
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

// .NET 控制台顶级语句直接支持 await（无需 Main 方法）

#region 日志配置
LogHelper.Get().FolderName = "./logs";
LogHelper.Get().ConsoleOut = true;
#endregion

#region 1. 启动 MQTT 客户端（转发目标）
var mqConfig = new MqttClientData.Basics
{
    SN = "mqtt-target",              // 重要：设置 SN 用于 AddressMqParam.ISns 匹配
    IpAddress = "127.0.0.1",
    Port = 1883,                      // 库默认 6688，需改标准端口
    UserName = null,                   // 默认 "shunnet"，不需要认证时设 null
    Password = null,                   // 默认 "shunnet"，不需要认证时设 null
    ClientID = null,                   // 客户端ID，null 则自动生成随机
    MessageExpirationTime = 86400000,  // 消息过期时间(ms)，默认 24h
    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce, // QoS: AtMostOnce/AtLeastOnce/ExactlyOnce
};
using var mqClient = await MqttClientOperate.InstanceAsync(mqConfig);
var mqResult = await mqClient.OnAsync();
if (!mqResult.Status)
{
    LogHelper.Fatal($"MQTT 连接失败: {mqResult.Message}");
    return;
}
LogHelper.Info("MQTT 客户端已连接");
#endregion

#region 2. 配置 DAQ 采集协议
var daqConfig = new SiemensData.Basics
{
    IpAddress = "192.168.0.1",
    Port = 102,
    ProtocolType = SiemensData.ProtocolType.SiemensS7Net_S1500,
    Rack = 0,
    Slot = 1,
    ConnectTimeOut = 3000,
    ReceiveTimeOut = 3000,
};

using var siemens = await SiemensOperate.InstanceAsync(daqConfig);
var daqResult = await siemens.OnAsync();
if (!daqResult.Status)
{
    LogHelper.Fatal($"西门子连接失败: {daqResult.Message}");
    return;
}
LogHelper.Info("西门子 PLC 已连接");
#endregion

#region 3. 配置采集地址 + 数据转发
Address address = new Address
{
    SN = "工厂产线1",
    AddressArray = new List<AddressDetails>
    {
        new AddressDetails
        {
            SN = "工艺参数",
            AddressName = "DB1.0",
            AddressDataType = DataType.Int32,
            IsEnable = true,
            // ── 数据转发配置（关键！框架自动转发，无需手动编码）──
            AddressMqParam = new AddressMq
            {
                // ISns 格式: "{完整命名空间}.{类名}.{Basics.SN}"
                // 空则广播给所有已打开 MQ 实例
                ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" },
                Topic = "factory/siemens",
                // ContentFormat: {0} = 点位值，可包含地址前缀
                ContentFormat = "DB1.0 = {0}"
            }
        },
        new AddressDetails
        {
            SN = "温度值",
            AddressName = "DB1.4",
            AddressDataType = DataType.Float,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" },
                Topic = "factory/siemens",
                ContentFormat = "DB1.4 = {0}"
            }
        }
    }
};
#endregion

#region 4. 启动订阅（数据变化自动触发转发）
// 异步信息事件（状态变化/告警）
siemens.OnInfoEventAsync += async (sender, e) =>
{
    if (!e.Status)
        LogHelper.Warning($"事件告警: {e.Message}");
    await Task.CompletedTask;
};

// 异步数据事件（可选：即使有 AddressMqParam 自动转发，也可同时监听）
siemens.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data != null)
    {
        foreach (var kv in data)
        {
            if (kv.Value.Quality == QualityType.Normal)
                LogHelper.Info($"📡 {kv.Key} = {kv.Value.ResultValue}");

            // 【手动转发替代方案】未配置 config/mq 注册时，可在此手动生产：
            // await mqClient.ProduceAsync("factory/siemens", $"{kv.Key} = {kv.Value.ResultValue}");
        }
    }
    await Task.CompletedTask;
};

daqResult = await siemens.SubscribeAsync(address);
if (!daqResult.Status)
{
    LogHelper.Error($"订阅失败: {daqResult.Message}");
    return;
}
LogHelper.Info($"订阅已启动，数据自动转发到 MQTT topic: factory/siemens");
#endregion

#region 5. 保持运行
Console.WriteLine("采集+转发已启动，按任意键停止...");
Console.ReadKey();

await siemens.OffAsync();
await mqClient.OffAsync();
#endregion
```

### 2.2 场景模板：采集 + 多点转发

**用户输入：** "连接Modbus TCP 192.168.0.2:502，读取40001（Int16）、40002（Int16），转发到2个MQTT broker"

> **📌 项目创建：**
> ```bash
> dotnet new console -n DaqDemo && cd DaqDemo
> dotnet add package Snet.Modbus -v <最新版本>
> dotnet add package Snet.Mqtt -v <最新版本>
> ```

```csharp
using System.Collections.Concurrent;
using Snet.Modbus;
using Snet.Driver.Core;  // DataFormat 枚举（来自传递依赖，无需手动安装）
using Snet.Mqtt.client;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using var mq1 = await MqttClientOperate.InstanceAsync(new MqttClientData.Basics
{
    SN = "broker1", IpAddress = "192.168.0.10", Port = 1883,
});
await mq1.OnAsync();

using var mq2 = await MqttClientOperate.InstanceAsync(new MqttClientData.Basics
{
    SN = "broker2", IpAddress = "192.168.0.11", Port = 1883,
});
await mq2.OnAsync();

// Modbus 配置
using var modbus = await ModbusOperate.InstanceAsync(new ModbusData.Basics
{
    IpAddress = "192.168.0.2", Port = 502,
    ProtocolType = ModbusData.ProtocolType.ModbusTcpNet,
    Station = 1, DataFormat = DataFormat.CDAB,
});
await modbus.OnAsync();

// 地址 + 多点转发（AddressMqParam.ISns 指定多个目标）
Address address = new Address
{
    SN = "MultiForward",
    AddressArray = new List<AddressDetails>
    {
        new AddressDetails
        {
            SN = "reg1", AddressName = "40001", AddressDataType = DataType.Int16,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string>
                {
                    "Snet.Mqtt.client.MqttClientOperate.broker1",
                    "Snet.Mqtt.client.MqttClientOperate.broker2",
                },
                Topic = "modbus/registers",
            }
        },
        new AddressDetails
        {
            SN = "reg2", AddressName = "40002", AddressDataType = DataType.Int16,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string>
                {
                    "Snet.Mqtt.client.MqttClientOperate.broker1",
                    "Snet.Mqtt.client.MqttClientOperate.broker2",
                },
                Topic = "modbus/registers",
            }
        }
    }
};

await modbus.SubscribeAsync(address);
Console.WriteLine("多点转发已启动，按任意键停止...");
Console.ReadKey();
await modbus.OffAsync();
```

### 2.3 场景模板：采集 + 广播所有 MQ

**原理：** `ISns = null` 或空列表 = 转发到所有已打开的 MQ 实例

```csharp
AddressMqParam = new AddressMq
{
    // ISns 留空 → 广播给所有「经 config/mq 注册且已打开」的 MQ 实例（InstanceIoc 中的实例）
    // ⚠️ 代码 new + OnAsync 创建的实例不在 InstanceIoc 中，不会收到广播
    ISns = null,
    Topic = "broadcast/all",
}
```

---

## 3. AddressMq 转发配置详解

### 3.1 AddressMq 属性

```csharp
public class AddressMq
{
    public string Topic { get; set; }           // MQTT/Kafka 主题（必填）
    public string? ContentFormat { get; set; }   // 内容格式化模板（{0}=点位值）
    public List<string>? ISns { get; set; }     // 目标 MQ 实例 SN 列表（null=广播所有）
}
```

### 3.2 ISns 格式

```
"{完整命名空间}.{Operate类名}.{Basics.SN}"
```

| MQ 类型 | ISns 格式示例 |
|---------|---------------|
| MQTT Client | `"Snet.Mqtt.client.MqttClientOperate.my-mqtt-1"` |
| Kafka | `"Snet.Kafka.KafkaOperate.my-kafka-1"` |
| RabbitMQ | `"Snet.RabbitMQ.RabbitMQOperate.my-rabbit-1"` |
| NetMQ | `"Snet.NetMQ.NetMQOperate.my-netmq-1"` |
| Netty | `"Snet.Netty.client.NettyClientOperate.my-netty-1"` |

### 3.3 ContentFormat 模板

| 模板 | 输出示例 |
|------|----------|
| `{0}`（默认） | `123` |
| `"值: {0}"` | `值: 123` |
| `"DB1.0 = {0}"` | `DB1.0 = 123` |
| `"{\"addr\":\"DB1.0\",\"val\":{0}}"` | `{"addr":"DB1.0","val":123}` |
| `null` 或空 | 直接发送原始值的 ToString() |

### 3.4 两种转发模式

| 模式 | ISns 值 | 效果 |
|------|---------|------|
| 指定转发 | `["Snet.Mqtt...broker1"]` | 只发给指定MQ实例 |
| 广播模式 | `null` 或 `[]` | 发给所有已打开的MQ实例 |

---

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

## 6. 地址格式速查

> **地址名称 `AddressName` 就是表格中的示例值，AI 根据用户描述自动填写。**

| PLC/协议 | 位地址 | 字地址 | 示例 AddressName | 数据类型 |
|----------|--------|--------|-----------------|----------|
| 西门子 S7 | `M0.0`, `I0.0`, `Q0.0` | `DB1.0`, `MW0`, `IW0` | `DB1.0` | Int32/Float/Bool |
| Modbus | `00001`(线圈) `10001`(输入) | `40001`(保持) `30001`(输入) | `40001` | Int16/Int32/Float |
| 三菱 MC | `M0`, `X0`, `Y0` | `D100`, `W100`, `R100` | `D100` | Int16/Int32/Float |
| 三菱 FX | `M0`, `X0`, `Y0` | `D100` | `D100` | Int16/Int32 |
| 欧姆龙 Fins | `CIO0.0`, `W0.0`, `H0.0` | `D100`, `A0` | `D100` | Int16/Int32/Float |
| 欧姆龙 CIP | Tag名 | `MyTag` | `Program:MainProgram.Var` | 任意 |
| 罗克韦尔 | Tag名 | `MyTag` | `Program:MainProgram.Var` | 任意 |
| 汇川 | `M0`, `X0`, `Y0` | `D100`, `SD100` | `D100` | Int16/Int32/Float |
| 台达 | `M0`, `X0`, `Y0` | `D100`, `S100` | `D100` | Int16/Int32 |
| 基恩士 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 松下 | `R0`, `X0`, `Y0` | `DT100`, `LD100` | `DT100` | Int16/Int32 |
| OPC UA | NodeId | `ns=0;i=2258` | `ns=2;s=MyVariable` | 任意 |
| 丰炜 | `M0`, `X0`, `Y0` | `D100` | `D100` | Int16/Int32 |
| 维控 | `M0`, `X0`, `Y0` | `D100` | `D100` | Int16/Int32/Float |
| 信捷 | `M0`, `X0`, `Y0` | `D100`, `SD100` | `D100` | Int16/Int32/Float |
| LS产电 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 安川 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 永宏 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 富士 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 山武 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 横河 | `M0`, `X0`, `Y0` | `D100`, `R100` | `D100` | Int16/Int32 |
| 理化温控器 | — | 寄存器地址 | `100` | Float |

---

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
> OPC 项目提供 4 种操作类：UA 客户端、UA 服务端、DA 客户端（COM/DCOM）、DA HTTP 转发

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

> **证书认证要点：** 当前客户端与服务端的Basics.AutoAcceptUntrustedCertificates默认true，可显式设false并配置对端应用证书信任；启用时启动记录警告。`SetAddAppCertToTrustedStore(false)`仍禁用自动加入应用证书；自动接受服务端证书不等于自动加入信任存储或禁用全部证书检查。`UserName`/`Password` 默认 `"snet"`/`"123456"`，部署时应替换。SDK 2.0.3 证书身份通过证书目录与 `UserIdentity.CreateAsync` 创建，不再使用旧版 X509 构造方式；应保持宿主/插件 SDK 一致。`IOu` 定义 7 个异步节点浏览方法；`OpcUaClientOperate` 仍有同名同步包装和 UA 类型化重载，不能把接口异步化误写成类同步 API 全部删除。读取项数不匹配失败；Bad/Uncertain 项保留 null 失败记录且整体 Status=false；写入 Variant 转换失败不发送空值；取消行为依入口而异，部分操作传播OperationCanceledException，订阅增删SDK阶段也可能转为失败OperateResult，须检查Status；失败回滚用未取消令牌。注入 SessionFactory 由调用方拥有，内置工厂由连接释放。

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

> **桥接要点：** 同服务 SN 唯一，同一 IDaq 对象只能被一个服务接管；仅启用点位，AddressName 非空且区分大小写唯一、Length>0、类型受支持（None/Date/Time 拒绝），不得传入已组包批；失败不接管对象。组包仅在 ProtocolType 存在且 DataFormat 可按名称识别（无 DataFormat 时仅 Siemens*）时执行，只影响采集。UA 写入只接受 Value 属性和精确类型/长度，等待设备 WriteAsync 回执（失败不伪成功、不重发），写后回读刷新；maxAge 过期的读取先读设备。质量：Normal→Good、None→BadWaitingForInitialData、DataTypeError→BadTypeMismatch、ParseError→BadDecodingError、ParseUnknown→Uncertain；离线 BadNotConnected 并每 5 秒重检。CloseDaqOnStop默认true：OffAsync取消设备订阅并关闭、但保留注册，Dispose最终释放设备。设false时Off只停桥接并保留注册，Dispose不取消设备订阅、不关闭或释放设备。UnRegisterDaq(IDaq) / UnRegisterDaqAsync(IDaq, token)使用同一个对象注销，移除在线目录/点位与跨服务归属，不取消订阅、不关/释放设备；之后可用新点位重新注册。详细边界见[OPC UA服务端](https://docs.snet.cn/zh/opc/opc-ua-server)。服务端 NodeId 分隔符由 `.` 改为 `·`（`Data.NodeSeparator`），旧 NodeId 需重新浏览；服务端 ReadAsync/WriteAsync 的键是完整 NodeId 字符串。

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

配置用 `OpcDaHttpServiceData.Basics.HttpService`（监听参数）与 `OpcDa`（DA 参数）。改端口用 `new OpcDaHttpServiceData.Basics { HttpService = { Port = 17688 } }` 保留默认 POST 路由。`RequestCompleted` 返回 HTTP 完成快照，含被 HTTP 层拒绝的请求。分派后可读 `ResponseData` 中的 V2 业务响应，HTTP 200 仍需检查 `ret`。诊断回调保持简短，避免直接记录原始 URL/正文/响应对象。

当前源码请求总时限 5 秒（含正文）且响应体限 8 MiB；调用方取消传播，超时/超限为失败结果。启动自动配置中途失败回滚；OffAsync 先停止/释放订阅再按实际连接状态发送一次远端断开。写入值按 InvariantCulture 转字符串。

```csharp
using Snet.Opc.da.http.client;

using (OpcDaHttpClientOperate operate = await OpcDaHttpClientOperate.InstanceAsync(new OpcDaHttpClientData.Basics
{
    IpAddress = "192.168.0.1",          // 无 ServerUrl 属性
    Port = 8080,
    ServerName = "Knight.OPC.Server.Demo",
}))
{
    await operate.OnAsync();
}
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

### 7.6 数据库采集（Snet.DB）

> NuGet: `dotnet add package Snet.DB -v <最新版本>`
> Operate: `DBOperate` | Config: `DBData.Basics`
> 地址: SQL 查询语句 | DBType: SqlServer / MySql / Oracle / SQLite
> HandlerType: Daq（采集，用 Dapper 2.1.100）/ Default（增删改查，用 **SqlSugarCore** NuGet 5.1.4.222——`using SqlSugar;`、`SqlSugar.DbType.*`；Snet.DB.sugar 内嵌源码已移除）

> **📌 v26.222.1 DB 采集修复：** `HandleInterval` 已改为 `virtual` 并被 DBData.Basics 覆写为默认 **10000ms（10 秒采集一次）**；查询结果转换改用 `ToNJson` 修复值解析异常。下方示例中的 `HandleInterval = 5000` 显式覆盖了默认值。

**场景：从数据库查询数据并转发到 MQTT**

```csharp
using Snet.DB;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using (DBOperate operate = await DBOperate.InstanceAsync(new DBData.Basics
{
    // 数据库类型
    DBType = DBData.DBType.SqlServer,  // 或 MySql / Oracle / SQLite
    // 连接字符串
    ConnectStr = "Server=192.168.0.100;Database=IoTData;User Id=sa;Password=xxx;",
    // 处理类型: Daq=数据采集, Default=增删改查
    HandlerType = DBData.DBHandlerType.Daq,
    // 订阅间隔（ms）
    HandleInterval = 5000,
}))
{
    OperateResult result = await operate.OnAsync();
    if (!result.Status)
    {
        LogHelper.Fatal($"数据库启动失败: {result.Message}");
        return;
    }
    LogHelper.Info("数据库采集已就绪（Daq 模式为短连接工厂，OnAsync 仅校验 DBType，连接串错误在首次 Read 时报出）");

    // AddressName = SQL 查询语句
    Address address = new Address
    {
        SN = "数据库采集",
        AddressArray = new List<AddressDetails>
        {
            // 第一条 SQL 查询
            new AddressDetails
            {
                SN = "温度数据",
                AddressName = "SELECT TOP 1 Temperature, Humidity FROM SensorData WHERE DeviceId='D001' ORDER BY Timestamp DESC",
                AddressDataType = DataType.String,  // 查询结果以 JSON 返回
                IsEnable = true,
                // 转发配置
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "db/sensors",
                    ContentFormat = "{0}"  // JSON 格式的查询结果
                }
            },
            // 第二条 SQL 查询
            new AddressDetails
            {
                SN = "产量统计",
                AddressName = "SELECT SUM(Quantity) AS TotalOutput FROM ProductionLog WHERE Date = CAST(GETDATE() AS DATE)",
                AddressDataType = DataType.String,
                IsEnable = true,
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "db/production",
                }
            }
        }
    };

    // 读取（执行 SQL 查询）
    result = await operate.ReadAsync(address);
    if (result.Status && result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
        {
            Console.WriteLine($"{kv.Key}: {kv.Value.ResultValue}");
        }
    }

    // 订阅（定时执行 SQL + 自动转发）
    await operate.SubscribeAsync(address);
    Console.WriteLine("数据库定时采集已启动，按任意键停止...");
    Console.ReadKey();

    await operate.OffAsync();
}
```

**Default 模式（增删改查）：**

```csharp
using Snet.DB;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using (DBOperate operate = await DBOperate.InstanceAsync(new DBData.Basics
{
    DBType = DBData.DBType.SqlServer,
    ConnectStr = "Server=192.168.0.100;Database=IoTData;User Id=sa;Password=xxx;",
    HandlerType = DBData.DBHandlerType.Default,  // ← 增删改查模式
}))
{
    await operate.OnAsync();

    // 查询（SqlSugarCore ORM）
    var list = await operate.QueryAsync<SensorData>("SELECT * FROM SensorData WHERE DeviceId='D001'");

    // 增删改（SqlSugarCore ORM）
    await operate.ExecuteAsync("INSERT INTO SensorData (DeviceId, Temperature) VALUES (@DId, @Temp)",
        new { DId = "D001", Temp = 25.6 });

    // 获取 SqlSugar 对象（v26.250 起）：用 SqlSugarClient 实现更多数据库操作（CodeFirst/事务/批量等）
    if ((await operate.GetBaseObjectAsync()).GetDetails(out _, out var sqlSugarObj) && sqlSugarObj is SqlSugar.SqlSugarClient client)
    {
        // client 可直接执行 SqlSugar 原生 API（Insertable/Updateable/Ado 事务等）
    }

    await operate.OffAsync();
}
```

**数据库连接字符串示例：**

| DBType | 连接字符串模板 |
|--------|----------------|
| `SqlServer` | `"Server=IP;Database=DBName;User Id=sa;Password=pwd;"` |
| `MySql` | `"Server=IP;Port=3306;Database=DBName;User=root;Password=pwd;"` |
| `Oracle` | `"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=IP)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=ORCL)));User Id=user;Password=pwd;"` |
| `SQLite` | `"Data Source=/path/to/database.db"` |

### 7.7 TEP 非标设备采集（Snet.TEP）

> NuGet: `dotnet add package Snet.TEP -v 26.338.1`
> TEP = TCP 扩展插件，用于采集**非标准协议设备**（自定义 TCP 协议）
> 主端使用 `Split('.', 3)` 解析 `DevName.DevID.PointName`，三段必须非空，但 `PointName`/从端 `Key` 可以继续包含点号；`ReadAsync` 也会通过 `AddressHandler` 处理并返回虚拟地址。Slave 底层 TCP 写入受 `Basics.Timeout` 限制。
> 架构: Master（服务端，实现 IDaq）← TCP 私有协议 → Slave（客户端，设备端）

**TEP 协议流程：** 握手(0x30) → 身份认证(0x31) → 心跳(0x32) → 数据上传(0x34) / 数据写入(0x35)

**包格式：** `{0x7B,0x5B,0x28,0x3C} + 方向 + 命令 + 长度 + 数据 + CRC + {0x3E,0x29,0x5D,0x7D}`

主端首次订阅复制点位列表。取消订阅后，可用同一 `Address` 重新订阅或读取缓存。列表仍共享点位对象，轮询期间应将点位定义视为只读。

#### 7.7.1 TEP Master（服务端 — 采集非标设备数据）

```csharp
using Snet.TEP.master;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;
using System.Collections.Concurrent;

// TepMasterOperate 实现了 IDaq，用法与西门子/Modbus 完全一致
using (TepMasterOperate operate = await TepMasterOperate.InstanceAsync(new TepMasterData.Basics
{
    IpAddress = "0.0.0.0",
    Port = 6688,
    MaxNumber = 1000,       // 最大客户端连接数
    UserName = "samples",   // 身份认证账号
    Password = "samples",   // 身份认证密码
}))
{
    OperateResult result = await operate.OnAsync();
    if (!result.Status)
    {
        LogHelper.Fatal($"TEP 服务端启动失败: {result.Message}");
        return;
    }
    LogHelper.Info("TEP 服务端已启动，等待非标设备连接...");

    // 地址格式: "{设备名称}.{设备ID}.{点位名称}"
    // 例如: "我的非标设备.10001.温度"
    Address address = new Address
    {
        SN = "非标设备采集",
        AddressArray = new List<AddressDetails>
        {
            new AddressDetails
            {
                SN = "param1",
                AddressName = "测试设备.10086.温度",  // DevName.DevID.PointName
                AddressDataType = DataType.Float,
                IsEnable = true,
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "tep/sensors",
                    ContentFormat = "温度 = {0}"
                }
            },
            new AddressDetails
            {
                SN = "param2",
                AddressName = "测试设备.10086.状态",
                AddressDataType = DataType.Bool,
                IsEnable = true,
            }
        }
    };

    // 读取所有已连接设备的数据
    result = await operate.ReadAsync(address);
    if (result.Status && result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
            Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}");
    }

    // 订阅（设备主动上传数据时自动接收 + 转发）
    operate.OnDataEventAsync += async (sender, e) =>
    {
        if (!e.Status) return;
        var d = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
        if (d != null)
        {
            foreach (var kv in d)
                Console.WriteLine($"📡 TEP: {kv.Key} = {kv.Value.ResultValue}");
        }
        await Task.CompletedTask;
    };
    await operate.SubscribeAsync(address);

    // 写入数据到设备
    var writeValues = new ConcurrentDictionary<string, (object value, EncodingType? encodingType)>
    {
        ["测试设备.10086.温度"] = (25.6f, null),
        ["测试设备.10086.状态"] = (true, null)
    };
    await operate.WriteAsync(writeValues);

    Console.WriteLine("按任意键停止...");
    Console.ReadKey();
    await operate.OffAsync();
}
```

#### 7.7.2 TEP Slave（客户端 — 设备端上报数据）

> **⚠️ OnAsync 前置条件（强制）：** 必须先调用 `SetBaseStateFunc(Func<bool>)` 与 `SetBaseWriteFunc(Func<List<CoreBasicsData.KeyValue>, OperateResult>)`，否则 `OnAsync()` 直接失败（错误："请通过 [ SetBaseStateFunc ] 传入对应的 Func"）。`TepSlaveOperate` 不是 IDaq（仅 IOn/IOff/IStatus + Func 注入模式），无 Read/Subscribe。

```csharp
using Snet.TEP.slave;
using Snet.TEP.core;
using Snet.Model.data;

// TepSlaveOperate 运行在非标设备上，连接 Master 并上报数据
TepSlaveOperate clientOperate = TepSlaveOperate.Instance(new TepSlaveData.Basics
{
    IpAddress = "127.0.0.1",   // Master IP
    Port = 6688,                // Master Port
    DevName = "测试设备",        // 设备名称（Master 用它定位设备）
    DevID = "10086",            // 设备 ID
    UserName = "samples",       // 认证账号（与 Master 一致）
    Password = "samples",       // 认证密码
    // 注意：无 ViolenceUpload 属性（Basics 仅 DevName/DevID/UserName/Password + TCP 参数）
});

// 设置设备状态回调（Master 查询设备状态时触发）
bool GetDeviceStatus()
{
    return true;  // 设备正常
}

// 设置数据写入回调（Master 向设备写数据时触发）
OperateResult HandleWrite(List<CoreBasicsData.KeyValue> keyValues)
{
    foreach (var kv in keyValues)
        Console.WriteLine($"收到写入指令: {kv.Key} = {kv.Value}");
    return OperateResult.CreateSuccessResult("写入成功");
}

clientOperate.SetBaseStateFunc(GetDeviceStatus);
clientOperate.SetBaseWriteFunc(HandleWrite);

// 连接 Master
OperateResult result = await clientOperate.OnAsync();
if (!result.Status)
{
    Console.WriteLine($"连接 Master 失败: {result.Message}");
    return;
}
Console.WriteLine("已连接到 TEP Master");

// 上传数据到 Master
var data = new List<CoreBasicsData.KeyValue>
{
    new CoreBasicsData.KeyValue { Key = "温度", Value = 25.6 },
    new CoreBasicsData.KeyValue { Key = "湿度", Value = 60.2 },
    new CoreBasicsData.KeyValue { Key = "状态", Value = true },
};
result = await clientOperate.DataUploadAsync(data);
Console.WriteLine($"数据上传: {(result.Status ? "成功" : result.Message)}");

await clientOperate.OffAsync();
```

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
> 如需使用，可通过 `Snet.Freedom`（自由协议）间接调用，或参考 [PluginDev-Skill](../PluginDev-Skill) 自行封装 Operate。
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

## 8. 消息中间件

### 8.1 MQTT Client / Service / WebSocket

**MQTT Client（最常用 — 连接外部 Broker）：**

```csharp
using Snet.Mqtt.client;
using MQTTnet.Protocol;   // MqttQualityOfServiceLevel 枚举所在命名空间
using Snet.Model.@enum;   // ResponseType 枚举

var config = new MqttClientData.Basics
{
    SN = "my-mqtt",              // 重要：用于 ISns 匹配
    IpAddress = "127.0.0.1",     // ← 属性名是 IpAddress，不是 Ip！
    Port = 1883,                  // 库默认 6688，需改标准端口
    UserName = "admin",           // 默认 "shunnet"
    Password = "password",        // 默认 "shunnet"
    ClientID = null,              // 客户端ID，null 则自动生成随机
    MessageExpirationTime = 86400000,  // 消息过期时间(ms)，默认 24h
    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce, // QoS: AtMostOnce/AtLeastOnce/ExactlyOnce
    ResponseType = ResponseType.Content,  // Content/Bytes/ContentWithTopic
};
using var mq = await MqttClientOperate.InstanceAsync(config);
await mq.OnAsync();

// 生产
await mq.ProduceAsync("topic/hello", "hello world");

// 消费（异步事件）
mq.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    string content = e.GetSource<string>();
    Console.WriteLine($"收到: {content}");
    await Task.CompletedTask;
};
await mq.ConsumeAsync("topic/hello");

Console.ReadKey();
await mq.OffAsync();
```

**MQTT Service（内置 Broker — 无需外部 MQTT 服务器）：**

```csharp
using Snet.Mqtt.service;

var config = new MqttServiceData.Basics
{
    Port = 6688,
    MaxNumber = 10000,    // 最大客户端连接数
};
using (MqttServiceOperate mqttService = await MqttServiceOperate.InstanceAsync(config))
{
    await mqttService.OnAsync();
    // 内置 MQTT Broker 已启动，客户端可连接 mqtt://127.0.0.1:6688
}
```

**MQTT WebSocket Service（支持浏览器 WebSocket 连接）：**

```csharp
using Snet.Mqtt.service.websocket;

var config = new MqttWebSocketServiceData.Basics
{
    Port = 6688,          // MQTT 端口
    WsPort = 8866,        // WebSocket 端口
};
using (MqttWebSocketServiceOperate wsService = await MqttWebSocketServiceOperate.InstanceAsync(config))
{
    await wsService.OnAsync();
    // 浏览器可通过 ws://127.0.0.1:8866 连接
}
```

### 8.2 Kafka / RabbitMQ / NetMQ / Netty

```
// Kafka: dotnet add package Snet.Kafka -v <最新版本>
//   Operate: KafkaOperate, Config: KafkaData.Basics
//   ISns: "Snet.Kafka.KafkaOperate.my-kafka"
//   注意: Kafka 用 BootstrapServers（非 IpAddress+Port），支持 SASL 认证
//
// RabbitMQ: dotnet add package Snet.RabbitMQ -v <最新版本>
//   Operate: RabbitMQOperate, Config: RabbitMQData.Basics
//   ISns: "Snet.RabbitMQ.RabbitMQOperate.my-rabbit"
//   注意: RabbitMQ 有 ExChangeName（交换机名称）属性
//
// NetMQ: dotnet add package Snet.NetMQ -v <最新版本>
//   Operate: NetMQOperate, Config: NetMQData.Basics
//   ISns: "Snet.NetMQ.NetMQOperate.my-netmq"
//   注意: NetMQ 用 Address（如 "tcp://127.0.0.1:8866"），有 UModel（PubModel/SubModel）
//
// Netty: dotnet add package Snet.Netty -v <最新版本>
//   Operate: NettyClientOperate, Config: NettyClientData.Basics
//   ISns: "Snet.Netty.client.NettyClientOperate.my-netty"
//   注意: Netty 支持 SSL（SslFilePath/SslFilePassword）
```

**各 MQ 关键属性速查：**

| MQ 类型 | 连接参数 | 特殊属性 |
|---------|---------|---------|
| **MQTT** | `IpAddress` + `Port`(1883) | `ClientID`, `QualityOfServiceLevel`, `MessageExpirationTime` |
| **Kafka** | `BootstrapServers`（如 `"192.168.0.1:9092"`） | `SecurityProtocol`, `SaslMechanism`, `AutoOffsetReset` |
| **RabbitMQ** | `IpAddress` + `Port`(5672) | `ExChangeName`, `MessageExpirationTime` |
| **NetMQ** | `Address`（如 `"tcp://127.0.0.1:8866"`） | `UModel`(PubModel/SubModel), `TimeOut` |
| **Netty** | `IpAddress` + `Port` | `SslFilePath`, `SslFilePassword`, `TaskNumber` |

---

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
using (var operate = await XxxOperate.InstanceAsync(config))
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

### 10.2 WebAPI 接口

| 接口 | 方法 | 说明 |
|------|------|------|
| `/api/on` | POST | 打开连接 |
| `/api/off` | POST | 关闭连接 |
| `/api/read` | POST | 读取数据（需传 Address JSON） |
| `/api/write` | POST | 写入数据（需传 WriteModel JSON） |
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

## 12. 事件模型

> 采集设备通过事件机制推送数据，外部通过订阅事件接收数据。
> **每个事件都有同步和异步两个版本**，推荐使用异步事件进行 I/O 密集型处理。

### 12.1 事件类型

| 同步事件 | 异步事件 | 触发时机 | 数据类型 |
|----------|----------|----------|----------|
| `OnDataEvent` | `OnDataEventAsync` | 订阅数据到达时 | `EventDataResult` |
| `OnInfoEvent` | `OnInfoEventAsync` | 状态变化/告警时 | `EventInfoResult` |
| `OnLanguageEvent` | `OnLanguageEventAsync` | 语言切换时 | `EventLanguageResult` |

> **推荐：** 同步事件用于简单日志/打印，异步事件用于数据库写入、HTTP 转发等 I/O 操作。

### 12.2 EventDataResult

```csharp
public class EventDataResult : ResultModel
{
    public bool Status { get; set; }      // 状态
    public string Message { get; set; }   // 消息
    public object ResultData { get; set; } // 结果数据
    
    // 获取泛型数据
    public T? GetSource<T>();
    
    // 获取详情
    public bool GetDetails<T>(out T? resultData);
}
```

### 12.3 订阅数据示例（异步事件 — 推荐）

```csharp
// ✅ 推荐：异步数据事件（I/O 密集型处理）
siemens.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    
    // 获取数据字典
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data == null) return;
    
    foreach (var kv in data)
    {
        if (kv.Value.Quality == QualityType.Normal)
        {
            // 异步处理：写数据库、HTTP 转发等
            await SaveToDatabaseAsync(kv.Key, kv.Value.ResultValue);
        }
    }
};

// 异步信息事件
siemens.OnInfoEventAsync += async (sender, e) =>
{
    if (!e.Status)
        await LogHelper.WarningAsync($"告警: {e.Message}");
};
```

### 12.4 同步事件（简单场景）

```csharp
// 同步数据事件（仅适合简单日志/打印）
siemens.OnDataEvent += (sender, e) =>
{
    if (!e.Status) return;
    
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data == null) return;
    
    foreach (var kv in data)
    {
        if (kv.Value.Quality == QualityType.Normal)
        {
            Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}");
        }
    }
};

// 同步信息事件（状态告警）
siemens.OnInfoEvent += (sender, e) =>
{
    if (!e.Status)
        LogHelper.Warning($"告警: {e.Message}");
};
```

### 12.5 异步事件调度机制

> 异步事件处理器由框架通过 `EventingWrapperAsync<T>` 顺序 `await` 执行，每个处理器异常被独立捕获，不会影响其他订阅者或轮询循环。

---

## 13. 最佳实践

### 13.1 错误处理模板

```csharp
using var operate = await XxxOperate.InstanceAsync(config);
OperateResult result = await operate.OnAsync();
if (!result.Status)
{
    LogHelper.Fatal($"连接失败: {result.Message}");
    return;
}

try
{
    result = await operate.ReadAsync(address);
    if (result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
        {
            if (kv.Value.Quality == QualityType.Normal)
                ProcessData(kv.Key, kv.Value.ResultValue);
            else
                LogHelper.Warning($"数据异常: {kv.Key} Q={kv.Value.Quality}");
        }
    }

    operate.OnDataEventAsync += async (sender, e) =>
    {
        if (!e.Status) return;
        var d = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
        if (d != null)
        {
            foreach (var kv in d)
                ProcessData(kv.Key, kv.Value.ResultValue);
        }
        await Task.CompletedTask;
    };
    await operate.SubscribeAsync(address);
}
finally
{
    await operate.OffAsync();
}
```

### 13.2 ISns 格式速查

```
DAQ → MQTT:    "Snet.Mqtt.client.MqttClientOperate.{SN}"
DAQ → Kafka:   "Snet.Kafka.KafkaOperate.{SN}"
DAQ → RabbitMQ:"Snet.RabbitMQ.RabbitMQOperate.{SN}"
DAQ → NetMQ:   "Snet.NetMQ.NetMQOperate.{SN}"
DAQ → Netty:   "Snet.Netty.client.NettyClientOperate.{SN}"
```

### 13.3 性能建议

- 频繁采集用 `IsPersistentConnection = true`（长连接）
- 实时数据用订阅模式优于轮询
- 数据量大时用 `GetSimplify()` 减少序列化开销
- `ContentFormat` 尽量简洁，减少网络传输

---

## 14. 技能关联

> **本技能覆盖不了的协议？** → 用 [PluginDev-Skill](../PluginDev-Skill) 开发自定义插件，打包 ZIP 上传 Daq 工具热插拔加载。
>
> **已覆盖 NuGet 包：** 西门子/Modbus/三菱/欧姆龙/东方马达/汇川/OPC UA Client+Server/OPC DA/罗克韦尔/台达/基恩士/科伺(Kossi)/松下/倍福/GE/安川/英威腾/麦格米特/宇电(YuDian)/西蒙(Cimon)/发那科(Fanuc)/永宏(Fatek)/富士(Fuji)/LS产电(LSis)/理化(RKC)/丰田(Toyota)/图尔克(Turck)/丰炜(Vigor)/维控(WeCon)/信捷(XinJE)/山武(Yamatake)/横河(Yokogawa)/数据库/TEP/自由协议/模拟库/PQDIF(电力电表：DLT645/DLT698/CJT188/DTSU6606)。
>
> **Snet.Driver 底层模式（未单列厂商封装包）：** Knx(楼宇自动化)/OpenProtocol(拧紧枪)/Sick(条码扫描)/Geniitek(振动传感器)/IDCard(身份证读卡器)/Toledo(称重)/IEC104(底层电力远动；统一接入另见Snet.PQDIF)/ShineIn Light(光源)/DAM3601(温控)。**不在列表中？** PluginDev-Skill 定义插件开发契约，AI 根据协议描述自动生成插件代码。

---

## 📅 版本历史

| 版本 | 日期 | 变更 |
|:---|:---|:---|
| 1.0.1.14 | 2026-12-07 | Shunnet@44a3911，include_worktree=false。安装基线 26.338.1。补充 TEP 重订阅、OPC 诊断与 IEC 调试入口。 |
| 1.0.1.13 | 2026-12-01 | Shunnet@13df76b, include_worktree=true。安装基线 26.335.1。同步 OPC DA HTTP 客户端与转发服务、组包边界及依赖版本。 工作树清单见 D:/codex/.docs-sync/2026-12-01-171433/repository-baseline.json。 |
| 1.0.1.12 | 2026-11-13 | source_commit=cc44e76b4b97831fb35612b0161f88a7fbba763c；include_worktree=false（Shunnet开工干净）；安装基线26.316.1，net10.0/net11.0；订阅单轮读取/按名分片/有限停止、写入编码与InvariantCulture、公共模型Protobuf默认值；补齐OPC SDK2.0.2/证书默认值、CloseDaqOnStop与UnRegisterDaq归属；PQDIF14协议及IEC采集/工程/被动监视边界。证据见D:/codex/.docs-sync/2026-11-13-104256/下core-audit.md、iec-audit.md、opc-tep-cross-review.md。 |
| 1.0.1.11 | 2026-11-02 | 同步Shunnet@0913137→0dc839b（include_worktree=true；7个packer工作树改动在审查期间被原样提交为0dc839b，其余35个脏文件见D:/codex/.docs-sync/2026-11-02-170605/repository-final.json）：OPC UA服务端RegisterDaqAsync托管IDaq（注册规则、`·` NodeId、读写/质量/生命周期）；Siemens T/C/AI/AQ全部透传，LSis Cnet Bool/FastEnet仅B位宽，Yaskawa修饰符严格语法，Fanuc/Panasonic/Yokogawa批首大写，点名区分大小写去重。安装基线仍26.301.1，未提交行为不归属发布包。 |
| 1.0.1.10 | 2026-10-29 | 同步Shunnet@89038d2（include_worktree=true；10个packer脏文件清单见D:/codex/.docs-sync/2026-10-29-154823/repository-baseline.json）：安装基线26.301.1；Modbus全局位序/降级条件、线缆字段边界与Vigor C32；限定Driver传递依赖，倍福README计数2。未提交行为不自动归属于发布包。 |
| 1.0.1.9 | 2026-10-16 | 同步 Shunnet @70421a7（`include_worktree=false`，源码干净）：24注册/23优化/59映射，Fuji三模式、Cpu禁优化、句柄透传与位批边界；所有降级点保留原对象；文本Length按Driver单位；失败模型/聚合状态和部分结果契约。安装基线26.283.1与源码行为分开。 |
| 1.0.1.8 | 2026-10-12 | 同步 Shunnet @4664a25（`include_worktree=false`）：NuGet 安装基线 26.283.1，源码版本 1.0.0.0/ProjectReference 不代表发布回退；组包映射 74、FINS 字节序、严格地址范围、禁用/虚拟/超长透传、同名读取规格保留；OPC SDK 2.0.1、证书默认值/同步包装/取消释放；纠正 UpdateArgsAsync 成功状态旧说明。源码新行为不自动归属于已发布包。 |
| 1.0.1.7 | 2026-09-28 | 全量同步 Shunnet @8b7cdc5（`include_worktree=true`；脏文件为 Core/Driver/Log/Model/Utility 与版本工具共 7 个文件）：协议包安装版本仍为 26.256.1，工作树核心五包已改为 26.271.1；OPC UA 客户端改为显式证书信任且用户名/密码默认 null；TEP 点位 Key 支持点号、虚拟地址进入 AddressHandler、Slave 写超时使用 Basics.Timeout；Beckhoff.TwinCAT.Ads 7.0.371、SqlSugarCore 5.1.4.221 / Dapper 2.1.89。 |
| 1.0.1.6 | 2026-09-10 | 同步当前 Shunnet 工作区（含未提交改动）：三菱 MC A4C 已加入 `MitsubishiOperate`、`MitsubishiData.ProtocolType` 与 `PackerHandler` 映射；Melsec 未知设备码改为安全透传；Beckhoff.TwinCAT.Ads 7.0.339、SqlSugarCore 5.1.4.220 |
| 1.0.1.5 | 2026-09-08 | 对照源码升级（Shunnet @95a564b 大规模重构，NuGet 26.236.1→**26.250.1** 全包统一）：安装命令版本号全部更新；§1.3 组包契约修正——位流批新批次起点按对齐批首位号差计算（`rel = 位号 − 对齐批首`，Fins 等按字对齐协议）、单批字节上限再截 `ushort.MaxValue`（超限抛 `ArgumentOutOfRangeException`）、**未组包数组 `Length` 改元素数契约**（不再覆写为字节数）、Modbus/Omron 对 packer 批按字单位换算读取长度；§5.1/§5.3 倍福新增 `BeckhoffAdsNetWithAdsRouter`（官方 Beckhoff.TwinCAT.Ads 7.0.317 库、多通路、需本地 ADS 路由/TcpRouter 才可 OnAsync）；§7.3 IOu 节点浏览 API 全部异步化（`GetNodeID`→`GetNodeIDAsync` 等 7 个，同步版已移除）；§7.6 **Snet.DB.sugar 内嵌源码移除 → SqlSugarCore 5.1.4.219**（`using SqlSugar;`、`SqlSugar.DbType.*`），补 `GetBaseObjectAsync` 获取 SqlSugarClient 对象示例 |
| 1.0.1.4 | 2026-08-24 | 对照源码升级（Shunnet @bd7e84e，26.236.x）：**编码自动注册补全**——`BytesHandler`/`PackerHandler` 新增静态构造函数注册 `CodePagesEncodingProvider`（组包/解包路径不经 DaqAbstract/CoreExtend 时 GB2312/GB18030 也立即可用）；§4.5 补编码自动注册说明（四类静态构造注册、无需手动 `Encoding.RegisterProvider`） |
| 1.0.1.3 | 2026-08-24 | 对照源码升级（Shunnet @46ef840 + WpfMUI @bf4efed，NuGet 26.235.x→**26.236.1** 全包统一）：安装命令版本号全部更新（Snet.* 含 Windows.Core/Controls 一律 26.236.1，26.235.1/.2 分叉消除）；`BytesHandler.TransformAsync` 两重载签名参数换位（`CancellationToken token` 移至末位、`isStringReverseByteWord` 提前——语义不变，仅按位置传 token 的调用需调整；单参数/按名传参不受影响） |
| 1.0.1.2 | 2026-08-24 | 对照源码升级（Shunnet @676c129 组包问题修复）：§1.3 协议族 20→**22**（LSis 拆三模式 LSis_Cnet/Cpu/FastEnet，LSCpu/LSFastEnet 现可自动组包）；新增位流批布局（Melsec/Keyence/Fins/Fuji/FxLinks/GE/Yaskawa/Yokogawa/Fatek/LSis_Cpu，批内偏移=位号差）；新增线圈/位区 Bool 降级（Modbus/Yaskawa 线圈、Fanuc/Vigor/XinJE 位区、Toyo 全部、Panasonic 非 16 对齐、Fins TIM/CNT、Cimon D 点号）；新增批首归一化（Modbus 剥点/format=、Beckhoff/Cimon/Toyo 剥点、GE M2→M1、LSis U/I/Q 不剥）；倍福改字节空间建模（M100.3=字节100 位3，无点号 Bool 降级）；§4.4 AddressDetails 构造器默认编码 ANSI→**null(→UTF8)**；§4.5 ANSI 映射 GBK/GB2312(936) |
| 1.0.1.1 | 2026-08-24 | 对照源码升级（Shunnet @ffd40cd，NuGet 26.226.1→**26.235.2/26.235.1**）：§1.3 协议族 19→**20** 并新增倍福 ADS 组包要点（BeckhoffPacker：M/I/Q 字读字节偏移、M100.3 Bool 位号 n×8+bit 组包、i=/ig= 可组包、s= 符号与点号 Word 降级原样返回）+ `UnPacker` 新增 `isStringReverseByteWord` 解包参数（String 按字反转字节，连接级配置如欧姆龙 FINS）；安装命令版本号更新 |
| 1.0.1.0 | 2026-08-14 | 对照源码升级（Shunnet @754fedf，NuGet 26.222.1/26.223.1→**26.226.1**，48 包统一）：安装命令版本号全部更新；§10.2 WebAPI 表 `/api/getstatus` POST→**GET**（DaqAbstract getstatusMethod）；§5.3 倍福补 `AmsPort`（默认 851=TwinCAT3；TwinCAT2 设 801）；§7.6 DB 日志文案更新（Daq 模式为短连接工厂，OnAsync 仅校验 DBType，连接串错误在首次 Read 时报出）；§12.2 EventDataResult 伪类 `GetDetails` 签名改 `GetDetails<T>(out T? resultData)`；description 中间件列表补 RocketMQ |
| 1.0.0.9 | 2026-08-11 | 对照源码全面升级：NuGet 版本 26.214.1→**26.222.1**（Snet.Opc 单独标注 26.223.1）；新增 §1.3 地址自动组包（IPacker：PackerAsync/UnPackerAsync、19 协议族注册表、标签类协议自动降级原样返回）与 §1.4 克隆/参数更新（IClone：CloneThis；IArgs：UpdateArgs/GetBasicsArgs，含 UpdateArgsAsync Status=false 已知缺陷提示）；§7.3 OPC UA 证书认证（AType.Certificate + Cer/SecreKey/TrustedUserPath，服务端非 IDaq 提示，IOu 节点浏览 API）；§5.3 修正：SCData 位置与 HandleInterval 改 virtual 可重写、Modbus 补 Crc16CheckEnable/IsClearCacheBeforeRead/StationCheckMatch、倍福补 UseServerActivePush、罗克韦尔补 SrcNode/Station、补 GE 行；§7.6 DB 采集修复说明（默认 10 秒、ToNJson、SqlSugar 内嵌为 Snet.DB.sugar）；code-review 修正：§1.1 "无条件 Produce"→Quality 门（Normal/ParseUnknown）、§4.5 String 字节宽随编码、§5.3 罗克韦尔 ReadArrayUseSegment 只读注记/欧姆龙补 IsStringReverseByteWord/公共属性来源更正为各厂商 Basics 声明；§7.7.2 TEP Slave 前置条件警告；§7.8 PQDIF/Freedom 不支持 Byte 类型；§14 覆盖列表补全 13 个协议包；ProtocolType 为厂商嵌套枚举说明 |
| 1.0.0.8 | 2026-08-02 | 全面核对源码修正：`FileOut`→`Out`；OPC DA Client/HTTP 用 `SName`/`IpAddress`（无 ServerUrl）；TEP Slave 删除虚构 `ViolenceUpload`；24 处构造统一 `await XxxOperate.InstanceAsync()` 单例池；补充 `config/mq/` 配置文件自动转发前提（MqOperate.InstanceIoc 机制）；NuGet 版本号 1.0.0.1→26.214.1；MQTT 默认账号 sample→shunnet；补 `using MQTTnet.Protocol;`；Fatek 删除虚构 DataFormat；OnInfoEvent 类型→EventInfoResult；Write 三重载说明修正；虚拟地址参数"增长比例"→"步长" |
| 1.0.0.7 | 2026-07-14 | 初始版本 |
