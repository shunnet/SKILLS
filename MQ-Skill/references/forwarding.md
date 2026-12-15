## 7. 与 DAQ 联动 — 采集数据自动转发

DAQ 采集的数据可自动转发到任意中间件（**关键机制，详见 DAQ-Skill §1.1**）：

### 7.1 前提：config/mq 配置文件注册实例

> 自动转发只识别 **`config/mq/` 目录下 `{完整命名空间}.{类名}.{SN}.Mq.Config.json` 配置文件加载的实例**（`MqOperate.InstanceIoc` 注册表）。用户代码 `new` 创建的实例不注册，转发会报 "实例未找到"。

> **⚠️ 热加载 key 不一致（已知缺陷，v26.226.1 起；26.256 源码核对仍成立）：** `MqOperate` **启动时扫描**注册的实例 key 与 ISns 格式一致（`命名空间.类名.SN`）；但**运行期间新增/修改**配置文件（watcher 热加载路径 `MqOperate.Monitor.cs` `TryLoadConfigAndCreateInstanceAsync` 的 `sn` 保留 `.Mq.Config` 后缀）注册的 key 会多保留 `.Mq.Config` 后缀，此时 ISns 定向转发仍报"实例未找到"。**规避：** 在 MqOperate 启动前放好配置文件；运行期动态加 MQ 实例后请重启应用或改用 DAQ-Skill §1.1 的事件内手动 `ProduceAsync`。

```json
// config/mq/Snet.Mqtt.client.MqttClientOperate.mqtt-target.Mq.Config.json
{
  "SN": "mqtt-target",
  "IpAddress": "127.0.0.1",
  "Port": 1883,
  "UserName": "shunnet",
  "Password": "shunnet",
  "ClientID": null,
  "MessageExpirationTime": 86400000,
  "QualityOfServiceLevel": "AtMostOnce",
  "ResponseType": "Content"
}
```

### 7.2 AddressMqParam 转发配置

```csharp
new AddressDetails
{
    SN = "温度",
    AddressName = "DB1.0",
    AddressDataType = DataType.Float,
    AddressMqParam = new AddressMq
    {
        ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" },  // 命名空间.类名.SN
        Topic = "factory/siemens",
        ContentFormat = "DB1.0 = {0}",   // {0} = 点位值
    }
}
```

**ISns 格式速查：**

| MQ 类型 | ISns 格式 |
|---------|----------|
| MQTT Client | `"Snet.Mqtt.client.MqttClientOperate.{SN}"` |
| Kafka | `"Snet.Kafka.KafkaOperate.{SN}"` |
| RabbitMQ | `"Snet.RabbitMQ.RabbitMQOperate.{SN}"` |
| RocketMQ | `"Snet.RocketMQ.RocketMQOperate.{SN}"` |
| NetMQ | `"Snet.NetMQ.NetMQOperate.{SN}"` |
| Netty | `"Snet.Netty.client.NettyClientOperate.{SN}"` |

---

### Daq 宿主的设备路径

以上 `AddressMq` 是框架转发配置。Daq 的 Web 和 WPF 宿主通过 `MqHandler` 按项目和设备路径转发。完整与精简消息的 `SN` 均使用“路径各段 + 地址 GUID”，以 `·` 分隔，段内先将 `%` 转为 `%25`，再将 `·` 转为 `%C2%B7`。未提供前缀时沿用原 SN。完整设备路径重复会暂停相关设备的 MQ 和 UA 转发。改名后需同步消费端过滤条件。保存地址或插件后，按 GUID 核对所有引用该配置的设备和嵌套 MQ 节点。
