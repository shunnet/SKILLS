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
> 定向转发请在启动前注册实例，并按实际注册键设置列表，例如 `AddressMqParam.ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" }`。空列表会广播。不同版本热加载的键可能含 .Mq.Config 后缀，须核对注册结果，不可仅凭入队成功推断送达。
>
> **失败排查提示：** 实例缺失时错误消息为"所有指定的实例均不存在"或"消息已入队，但有 N 个实例未找到"（Status=true）；该日志 `consoleShow:false`，控制台无输出——需查看 `logs/` 目录日志文件或订阅 `OnInfoEventAsync` 才能发现。
>
> **替代方案：** 若不想用配置文件，可放弃自动转发，在订阅数据事件 `OnDataEventAsync` 中手动调用 `mqClient.ProduceAsync(topic, content)`（此时 MQ 实例用 `new` + `OnAsync` 即可）。

> **📌 转发时序说明（重要）：**
> - 使用 `SubscribeOperate` 的驱动通过轮询读取。`HandleInterval` 从本轮处理结束后计时，默认 1000 ms，慢读取和慢回调会拉长实际间隔。使用 `AddressHandler` 自动转发的读取路径对 Normal 或 ParseUnknown 质量的数据触发异步生产，`ChangeOut` 仅控制轮询通知。读取成功不保证消息已经送达。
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

**IDaq 内置 IPacker 契约**（v26.222.1 起所有采集协议可用）：合并兼容点位，读回后按原地址解包。一个 `ReadAsync` 可以发送多个请求，同一批也可能分帧。解包返回失败时检查消息和仍可用的结果，逐点判断 `Quality`。

**当前源码晚于 NuGet `26.357.1`**。生成组包代码时按以下顺序检查。

- 协议键与连接配置一致。Beckhoff Router 使用 `BeckhoffAdsNetWithAdsRouter`，保留 `Char` 和 `String` 的原生读取。`LSFastEnet` 用 `MB100` 等字节地址，不能照搬 Cnet 的字地址。
- 将批次模型覆盖的字节数换算为驱动实际发送的数量，再检查整段范围、后续帧起点及位流上限。信捷 `HD24447` 和永宏 `D65535` 都能解析到末字，但 `Int16` 需要的 2 字节会被驱动当作 2 个字下发，只余 1 个字时保留原点。透传不保证设备接受。
- `maxByteLength = 0` 时，当前源码的 LSis Cnet 默认 120 字节（`26.357.1` 为 500），FastEnet 为 500，Cpu 不优化。FINS 按连续区换批。信捷同时检查物理映射和 TCP 命令切换点。每次换批都重算地址、可读长度和偏移。
- 改名后的批首与已有请求重名时，还原受影响的批次。禁用点保留在请求列表但不占名，启用的虚拟点仍占名。原始点表若有同名且须独立读取的点，拆成不同读取调用。详见[分帧与批首重名](https://docs.snet.cn/core/packer)。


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
- **线圈/位区 Bool 降级**：Modbus FC1/2（含非 Bool 误配）、Yaskawa 全部 Bool 及数字点号地址、Fanuc/Vigor/XinJE 位区 Bool、Toyo 全部 Bool、Panasonic 非 16 对齐 Bool、Fins TIM/CNT 点号 Bool、Cimon全部Bool及D点号均保留为原点单读。Yaskawa 仅无点号的数字字地址可组，当前源码还要求 MFC 省略或为 32，SFC 为 3/4/9/10，`mfc=N;`/`x=N;` 须位于数字前、各至多一次并以 `;` 结尾，取值为无前导零十进制（驱动把前导 0 视为八进制）或 `0x` 十六进制，否则透传；Modbus 寄存器 Bool 最小响应按 2 字节计。 Modbus显式FC3/4的Bool也须带点号，非Bool点号及不适用类型的format=透传。
- **不支持组包的协议自动原样返回**：符号/标签访问以及不兼容地址模型，包括 `SiemensS7Plus` / `MelsecCipNet` / `OmronCipNet` / `KeyenceKvOld` / `KeyenceNanoSerial` / `PanasonicMcNet` / `AllenBradleyNet` 等；当前映射还移除 `SiemensFetchWriteNet` / `MelsecMcRNet` / `MelsecA1ENet` / `MelsecA1EAsciiNet` / `MelsecFxSerial` / `MelsecFxSerialOverTcp`，A3C/A4C 仍支持。 当前还整体透传 SiemensPPI/PPIOverTcp/MPI、Delta五种、Inovance非ComputerLink各模式、MegMeet三种；ComputerLink改用MitsubishiFx。
- 新建组包批带 `List<BytesModel>`，Length是模型覆盖字节；全部降级点保留原对象、Length、扩展参数，不附加单点模型。数组均透传；文本Length按Driver单位（Siemens/Beckhoff/GE/Fuji_CST/LSis_Cnet/FastEnet按字节，Vigor C200+计数区文本×4，其余按字×2），Encoding只解码；零Length、AB文本、GE奇数Length文本透传。普通重叠规格用固定批首相对偏移，不累加前项宽度。模型上限不代表所有硬件已验证。
- **解包 `isStringReverseByteWord`**（v26.235.2 起，4 个 `UnPacker`/`UnPackerAsync` 重载均有）：`String` 解包是否按 16 位字反转字节（每 2 字节一组交换，连接级配置——如欧姆龙 FINS 字符串按字反转字节读取）
- **当前源码边界（安装包另按实际接口核验）：** Modbus只有点号Bool可批读，format=只支持32/64位数值；全局ABCD/CDAB与BADC/DCBA采用不同寄存器内位序，组包format须与真实连接相同。Siemens普通字节≤0x1FFFFF，T/C/AI/AQ点位全部单点透传（驱动多元素响应解析不可靠）；Fanuc/Panasonic/Yokogawa批首转大写（`aI100`/`lD44`/`Tn100`等混合大小写双字母代码会使整批失败）；MC/Keyence/Cimon/GE/Toyo/Vigor须符合实际线缆字段，不能只按Int32不溢出判断。松下字批Length须落在批首剩余字号内（D/DT/LD/F到99999，其他支持区到9999）。Fatek仅D/R可到65535，其他区到9999。信捷字区按XC/XD映射后的UInt16边界判断。FX Links的站号、Toyo的程序号、Modbus FC20的文件/站号支持前导零八进制和0x十六进制；文件记录号为十进制。普通Modbus地址仅一个本体，format须唯一且在本体前，点号位后不可再跟修饰符。
- **Vigor C32**：C200起每元素4字节，文本Length×4，普通字区×2；直传Driver元素数仍可能多读，不代表硬件验证。
- 查询支持组包的协议清单：`PackerHandler.GetSupportAutoPackDeviceTypes()` / `CanAutoPack(typeName)`；`CanAutoPack` 要求实际注册且 `SupportsAutoPack = true`。去重按区/地址/类型/Length/EncodingType/DataFormat 的完整读取规格，地址名区分大小写（`d168` 与 `D168` 各得结果）；`BytesHandler` 结果键冲突先追加 `\u0001DataType`，再次冲突追加 `\u0001序号`，`AddressValue.AddressName` 不变。
- `BytesHandler` 仅对 ByteArray+List<BytesModel> 按批解码；其余值返回原 AddressValue 同对象，状态由 Quality==Normal 决定。坏质量/非byte[]原值的批按每个模型返回Exception点，不把缓存字节重标正常。模型越界（含BoolIndex）保留错误点，Byte从切片索引0解码。
- 批量字典 `UnPacker`/`UnPackerAsync` 对各项Status做与运算，保留所有返回字典（含失败项）；任一失败整体false。混合批与透传点可统一输入，失败时仍读取ResultData并逐点检查Quality。GetSource只转换ResultData，不因Status=false自动返回default。

### 订阅、写入与模型边界

`SubscribeOperate` 只有一个读取循环；TaskNumber 是按区分大小写点位名分片的处理任务数，默认5、钳制1–256。同点队列顺序处理，组包同点只保留最新；每轮读取返回新集合和新AddressValue，不可原地修改上次结果。HandleInterval 从读结束后计时且至少1ms；Off最多等约5秒，不响应取消的读取可能仍运行。订阅批次重复名全部忽略并移除旧同名点，其他有效点仍加入；传给 `SubscribeAsync` 的点表与内部列表相同时，当前源码先保留输入批次再更新订阅表。内部列表可被订阅、退订修改，驱动初始化应复制列表容器，避免污染调用方复用的点表。

对象字典WriteAsync字符串用ASCII，WriteModel默认ANSI(936)；数字文本转型用InvariantCulture。AddressValueSimplify的L/Q/DT显式Protobuf默认值和内外Ts必写，保留0/Exception/None/零时间戳；Time.Ticks与UtcNow.Ticks需通信双方约定。OPC桥接新生命周期见本文OPC章节。

**当前源码晚于 `26.357.1`。** 轮询读取必须返回成功的 `OperateResult`。空字典、空列表或 null 不触发数据事件，其他不支持的数据形状会限制错误报告频率。

- 单个字典在 `ChangeOut=false` 时每轮通知。启用变化通知并设置 `AllOut=true` 时，点位键或值有变化就发送整份字典。`AllOut=false` 时只将本轮存在的新增或变化值送入有界队列。仅删除点位不会合成删除事件。
- 字典列表启用变化通知后始终整表发送。比较时为每个当前字典寻找匹配旧字典，忽略列表顺序及旧列表多出的项，单纯删去一组可能没有通知。
- `WriteAsync` 的 `WriteModel` 字典先按点位转换整批。空批次、空值、无效类型或数值溢出会使操作失败，转换未完成时不会调用驱动写入。`ByteArray` 可传十六进制文本或 JSON 数字数组，其他数组按声明的元素类型解析。转换期间及提交前检查取消令牌，驱动接手后能否回滚由设备协议决定。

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
