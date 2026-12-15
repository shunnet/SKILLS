## 2. Kafka — 分布式高吞吐消息队列

> NuGet: `dotnet add package Snet.Kafka -v 26.342.1`（Confluent.Kafka `2.16.0`）
> Operate: `KafkaOperate`（继承 MqAbstract）| Config: `KafkaData.Basics`
> **注意：Kafka 用 `BootstrapServers`（非 IpAddress+Port）**

```csharp
using Snet.Kafka;
using Confluent.Kafka;        // SecurityProtocol / AutoOffsetReset 枚举所在命名空间
using Snet.Model.data;        // ResponseModel
using Snet.Model.@enum;       // ResponseType

var config = new KafkaData.Basics
{
    SN = "my-kafka",
    BootstrapServers = "192.168.0.1:9092",   // ← 属性名是 BootstrapServers，不是 IpAddress！
    SecurityProtocol = SecurityProtocol.Plaintext,  // Plaintext/Ssl/SaslPlaintext/SaslSsl
    // ⚠️ SASL 认证：Basics 只有 SaslMechanism（默认 Gssapi/Kerberos）+ SaslKerberosServiceName（默认 "snet"）
    // 无 SaslUsername/SaslPassword 属性！SASL 用户密码认证当前无法启用（除非源码补属性）。
    // 设 SaslPlaintext/SaslSsl 且不配 Kerberos 环境 → 认证必然失败。
    AutoOffsetReset = AutoOffsetReset.Latest,       // Earliest/Latest
    ResponseType = ResponseType.ContentWithTopic,   // Kafka 通常带 Topic
};
using var kafka = await KafkaOperate.InstanceAsync(config);
await kafka.OnAsync();

// 生产
await kafka.ProduceAsync("factory/line1", "{\"temp\":25.6}");

// 消费（手动 Offset 提交由框架处理）
kafka.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    var msg = e.GetSource<ResponseModel>();   // ResponseType.ContentWithTopic → ResponseModel
    Console.WriteLine($"[{msg.Topic}] {msg.Content}");
    await Task.CompletedTask;
};
await kafka.ConsumeAsync("factory/line1");

Console.ReadKey();
await kafka.OffAsync();
```

### Kafka 配置速查

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `BootstrapServers` | `string?` | `null` | Kafka 集群地址（`"host:9092"`） |
| `SecurityProtocol` | `SecurityProtocol` | `Plaintext` | 安全协议 |
| `SaslMechanism` | `SaslMechanism` | `Gssapi` | SASL 机制（默认 Kerberos；⚠️ 无 SaslUsername/SaslPassword 属性，用户密码认证不可用） |
| `SaslKerberosServiceName` | `string` | `"snet"` | Kerberos 服务名 |
| `AutoOffsetReset` | `AutoOffsetReset` | `Latest` | 无 Offset 时从哪开始 |
| `ResponseType` | `ResponseType` | `Content` | 消费数据格式 |

### Kafka 扩展能力（v26.226.1+）

**带 Key 生产（分区路由）：**
```csharp
// 三参重载: ProduceAsync(topic, key, content) — Key 决定消息进入哪个分区
await kafka.ProduceAsync("factory/line1", "device-001", "{\"temp\":25.6}");
```

**AdminClient 主题管理（自动建主题）：**
```csharp
await kafka.OnAsync();                      // 必须先打开
var created = await kafka.CreateTopicsAsync(new List<string> { "factory/line1", "factory/line2" });
// 内部: GetMetadata(5s) 取已有主题求差集 → 仅创建不存在的主题 → Wait(5s)
// 重复调用幂等，已存在的主题跳过
```

---
