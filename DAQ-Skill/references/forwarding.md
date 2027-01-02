## 3. AddressMq 转发配置详解

本节的 `ISns` 用于框架自动转发。维护 Daq 的 WPF 或 Web 时先看[宿主调用与订阅](daq-host.md)。宿主按项目树绑定发送，地址没有 MQ 绑定时仍采集，目标列表为空不会广播。

### 3.1 AddressMq 属性

```csharp
public class AddressMq
{
    public string Topic { get; set; }           // MQTT/Kafka 主题（必填）
    public string? ContentFormat { get; set; }   // 内容格式化模板（{0}=点位值）
    public List<string>? ISns { get; set; }     // 目标 MQ 实例 SN 列表（null 或空列表向活动实例广播）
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
| `"{{\"addr\":\"DB1.0\",\"val\":{0}}}"` | `{"addr":"DB1.0","val":123}` |
| `null` 或空 | 直接发送原始值的 ToString() |

### 3.4 两种转发模式

| 模式 | ISns 值 | 效果 |
|------|---------|------|
| 指定转发 | `["Snet.Mqtt...broker1"]` | 仅向指定的活动实例投递，发送前检查连接状态 |
| 广播模式 | `null` 或 `[]` | 向 MqOperate 注册的活动实例广播，跳过状态检查失败的连接 |

---

### Daq 宿主的设备路径

以上 `AddressMq` 是框架转发配置。Daq 的 Web 和 WPF 宿主通过 `MqHandler` 按项目和设备路径转发。完整与精简消息的 `SN` 均使用“路径各段 + 地址 GUID”，以 `·` 分隔，段内先将 `%` 转为 `%25`，再将 `·` 转为 `%C2%B7`。未提供前缀时沿用原 SN。完整设备路径重复会暂停相关设备的 MQ 和 UA 转发。改名后需同步消费端过滤条件。保存地址或插件后，按 GUID 核对所有引用该配置的设备和嵌套 MQ 节点。

### Daq 宿主中的配置标识

用 `PluginConfigModel.GetObjSn()` 取得显示标识。优先从参数 JSON 顶层读取 `SN`，字段名忽略大小写，允许字符串或数字。标识本身可带点号。旧配置缺少可用值才回退到文件名。改名时用 `GetConfigFileName` 保留命名空间和协议，不要全局替换旧标识。创建配置不覆盖同名文件。弹窗打开后若配置已变化，先重新加载。

`MqHandler` 的点位发送测试与实际转发复用主题、编码和序列化规则。字典批量重载不接收设备路径前缀。批量发送限制并发，成功量逐条累加，一条失败就会使整批报告失败并中断连续在线计时。先核对失败明细，避免重复发送成功的点位。

单点测试走字符串入口。批量转发时，单目标的已就绪 SDK 连接可以直接接收独占的 UTF-8 字节。多目标和自定义字符串协议沿用文本入口。以相同采样对照主题、编码和最终字节，不要根据调用重载判断报文内容是否一致。

## 通信图谱排查

WPF 和 Web 从控制台或设备行进入通信图谱。用共享 CommunicationGraph 核对设备、点位与转发目标。插件错误优先，按已采样点的最新质量区分正常、部分告警、全部异常。组包读取须解包后再判定点位。设备采集与转发连接分别核实，共用目标按实际连接识别。恢复日志只在首次恢复时记录持续时间。

采集与转发时间线分开筛选，支持 3、10、15、30 分钟。采集质量和转发速率趋势固定最近 3 分钟。切换来源时同步更新两图，多路按来源合计，共用目标不能重复计入其他设备的数据。缺测、计数器复位或停机时分段，保留真实零值。
