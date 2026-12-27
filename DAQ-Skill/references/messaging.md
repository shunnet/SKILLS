## 8. 消息中间件

### 8.1 MQTT Client / Service / WebSocket

采集转发先核对设备地址、目的实例、主题与实际负载格式。对照 [Daq 宿主](daq-host.md)区分常驻采集和一次试读。Debug 的消息页使用独立实例，不能拿它替代宿主转发链路的验收。

- **调用端** 使用 `MqttClientOperate`。每轮新建主题和标记，先挂 `OnDataEventAsync` 并确认 `ConsumeAsync` 成功，再用另一个客户端发布。`ResponseType.ContentWithTopic` 可同时核对主题和内容。保留消息可能在新一轮发布前到达。详见 `mq-skill` 的 `references/interface.md` 和 `references/mqtt.md` 中的 `MqttProbe` 与 `MqttRoundTrip`。
- **服务端** 用 `MqttServiceOperate` 监听，`MaxNumber` 对应 TCP 连接积压队列。`MqttWebSocketServiceOperate` 同时配置独立的 `Port` 和 `WsPort`，浏览器路径由 `Uri` 决定，默认示例为 `ws://127.0.0.1:8866/shun`。核对两处监听成功，保持服务到收发验证结束。客户端释放后再关闭本轮自建服务。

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
