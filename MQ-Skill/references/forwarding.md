## 7. 与 DAQ 联动 — 采集数据自动转发

本节介绍框架通过 `AddressMqParam` 和 `MqOperate` 自动转发。若要维护 Daq 的 WPF 或 Web，先看[宿主的 MQ 转发](daq-forwarding.md)。宿主使用项目树里的绑定和设备自己的 `MqHandler`。

### 7.1 前提：config/mq 配置文件注册实例

默认在 `config/mq/` 放置 `{完整命名空间}.{类名}.{SN}.Mq.Config.json`，确认相应插件已加载并由 `MqOperate` 注册。用户代码单独 `new` 的实例不会自动进入该注册表。调用返回成功后仍须核实[入队与投递结果](mqtt.md)。

旧版本热加载可能多保留 `.Mq.Config` 后缀。Shunnet `39722af` 的启动扫描与热加载均用 `ConfigKey` 按 `ConfigWatcherFormat` 取键。使用发布包时先核对实际版本、配置后缀与注册结果，勿直接套用其他版本的键名。

示例文件为 `config/mq/Snet.Mqtt.client.MqttClientOperate.mqtt-target.Mq.Config.json`，凭据为占位符。

```json
{
  "SN": "mqtt-target",
  "IpAddress": "127.0.0.1",
  "Port": 1883,
  "UserName": "<username>",
  "Password": "<password>",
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
