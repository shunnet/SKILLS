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
