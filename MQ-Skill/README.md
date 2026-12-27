# MQ-Skill — Snet 消息中间件应用技能

**版本:** 1.0.1.17
**作者:** Shun  
**许可证:** MIT  
**框架:** .NET 10 示例 · Daq `6ddb076` 宿主使用 .NET 11

🌐 [中文 README](README.md) | [English README](README.en.md)

## 一句话消息收发

本技能支持用自然语言描述需求，自动生成完整代码：

> **"通过MQTT连接 127.0.0.1:1883，topic为factory/line1，接收并打印消息"**

→ 自动生成包含：项目创建 + NuGet安装 + 中间件配置 + 生产/消费 + 日志的完整可运行代码

**客户端接口**　7 种中间件的客户端均可使用 `IMq` 生产与消费。切换时核对主题、路由和确认策略。

## 简介

基于 [Snet](https://www.nuget.org/profiles/Shun) 框架的消息中间件应用技能，覆盖：

| 中间件 | 操作类 | 特点 |
|--------|--------|------|
| **MQTT** | `MqttClientOperate` / `MqttServiceOperate` / `MqttWebSocketServiceOperate` | 客户端、内置 Broker、WebSocket。26.357.1 的 IMq 实测 QoS 0，直接订阅与发布 API 可选 QoS 1/2 |
| **Kafka** | `KafkaOperate` | 高吞吐，SASL 认证，`BootstrapServers` 连接 |
| **RabbitMQ** | `RabbitMQOperate` | AMQP 协议，4 种 Exchange（direct/topic/fanout/headers） |
| **RocketMQ** | `RocketMQOperate` | Apache RocketMQ 5.x，gRPC 连 Proxy，ACL/SSL |
| **Redis** | `RedisOperate` | Pub/Sub 广播和 Streams 消费组，显式确认与补发 |
| **NetMQ** | `NetMQOperate` | ZeroMQ Pub/Sub，无 Broker；延迟依负载而定 |
| **Netty** | `NettyClientOperate` / `NettyServiceOperate` | DotNetty 高性能 TCP，SSL 支持 |

## 交互流程

> 优先复用现有信息，仅集中核对影响实际功能的缺失参数。

| # | 问用户什么 | 用户会怎么回答 | AI 翻译成什么 |
|---|-----------|---------------|--------------|
| 1 | 用什么消息中间件？ | "MQTT" "Kafka" | → 中间件包 + Operate 类 |
| 2 | Broker 地址是多少？ | "127.0.0.1:1883" | → 连接参数 |
| 3 | 需要账号密码吗？ | "不用" | → UserName/Password |
| 4 | 发消息还是收消息？ | "发" "收" "都做" | → Produce / Consume |
| 5 | 主题叫什么？ | "factory/line1" | → Topic |
| 6 | 消息是文本还是二进制？ | "字符串" | → Produce(string) + ResponseType |

## 统一 API（IMq 接口）

在独立的 MQTT 验证中，先调用 `OnAsync`，挂接 `OnDataEventAsync` 并等待 `ConsumeAsync` 成功。另一个客户端发布本轮唯一消息，检查发送结果及匹配回调，再退订和释放。参见 [IMq 接口与接收探针](references/interface.md)和[双端调用示例](references/mqtt.md)。

## 与 DAQ 联动

**Snet.Iot.Debug** · [客户端与服务端、消费验证](references/interface.md) · [MQTT 回环与 QoS](references/mqtt.md)

[转发标识、连接归属与速率](references/daq-forwarding.md)

在 Daq 宿主中给项目地址绑定转发插件。下列注册表流程仅适用于独立框架的自动转发。

`AddressMqParam` 配置 + `config/mq/*.Mq.Config.json` 配置文件注册实例 → DAQ 采集数据自动转发到中间件（详见 references/forwarding.md §7）。

## 相关技能

- [DAQ-Skill](https://github.com/shunnet/SKILLS/tree/main/DAQ-Skill) — 数据采集 + 自动转发
- [PluginDev-Skill](https://github.com/shunnet/SKILLS/tree/main/PluginDev-Skill) — 开发自定义 IMq 插件（第 8 章）

- 安装时保留完整目录，包含 SKILL.md 和 references/。
