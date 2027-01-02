# MQ-Skill — Snet Messaging Middleware Skill

**Version:** 1.0.1.18
**Author:** Shun  
**License:** MIT  
**Framework:** .NET 10 examples · Daq `6ddb076` targets .NET 11

🌐 [中文 README](README.md) | [English README](README.en.md)

## One-Sentence Messaging

This skill generates complete code from natural-language requirements:

> **"Connect to MQTT at 127.0.0.1:1883, topic factory/line1, receive and print messages"**

→ Automatically generates complete runnable code including: project creation + NuGet installation + middleware configuration + produce/consume + logging

**Client API**　All seven client adapters support production and consumption via `IMq`. Check topics, routing and acknowledgements when switching.

## Introduction

A messaging middleware skill based on the [Snet](https://www.nuget.org/profiles/Shun) framework, covering:

| Middleware | Operate class | Highlights |
|--------|--------|------|
| **MQTT** | `MqttClientOperate` / `MqttServiceOperate` / `MqttWebSocketServiceOperate` | Client, embedded broker and WebSocket. IMq used QoS 0 in 26.357.1 tests. Direct APIs support QoS 1/2. |
| **Kafka** | `KafkaOperate` | High throughput, SASL auth, `BootstrapServers` connection |
| **RabbitMQ** | `RabbitMQOperate` | AMQP protocol, 4 exchange types (direct/topic/fanout/headers) |
| **RocketMQ** | `RocketMQOperate` | Apache RocketMQ 5.x, gRPC to Proxy, ACL/SSL |
| **Redis** | `RedisOperate` | Pub/Sub broadcasts and Streams groups with acknowledgement and replay |
| **NetMQ** | `NetMQOperate` | ZeroMQ Pub/Sub, brokerless; latency depends on workload |
| **Netty** | `NettyClientOperate` / `NettyServiceOperate` | DotNetty high-performance TCP, SSL support |

## Interaction Flow

> Reuse known settings. Ask only about missing details that affect the requested behavior.

| # | What the AI asks | How the user answers | What the AI maps it to |
|---|-----------|---------------|--------------|
| 1 | Which message middleware? | "MQTT" "Kafka" | → middleware package + Operate class |
| 2 | What is the broker address? | "127.0.0.1:1883" | → connection parameters |
| 3 | Username/password needed? | "No" | → UserName/Password |
| 4 | Send or receive messages? | "Send" "Receive" "Both" | → Produce / Consume |
| 5 | What is the topic? | "factory/line1" | → Topic |
| 6 | Text or binary messages? | "String" | → Produce(string) + ResponseType |

## Unified API (IMq Interface)

For an isolated MQTT check, call `OnAsync`, attach `OnDataEventAsync` and wait for `ConsumeAsync` to succeed. Publish a unique message from another client. Verify the send result and matching callback before detaching and disposing. See the [IMq API and receive probe](references/interface.md) and [two-client example](references/mqtt.md).

## DAQ Integration

**Snet.Iot.Debug** · [Client, server and delivery checks](references/interface.md) · [MQTT loopback and QoS](references/mqtt.md)

[Forwarding identity, ownership and rates](references/daq-forwarding.md)

In Daq, bind the MQ plugin to the project address. The following registry applies to standalone framework forwarding.

`AddressMqParam` configuration + `config/mq/*.Mq.Config.json` registration → DAQ-acquired data is automatically forwarded to the middleware (see references/forwarding.md §7).

## Related Skills

- [DAQ-Skill](https://github.com/shunnet/SKILLS/tree/main/DAQ-Skill) — data acquisition + auto-forwarding
- [PluginDev-Skill](https://github.com/shunnet/SKILLS/tree/main/PluginDev-Skill) — develop custom IMq plugins (chapter 8)

- Install the entire folder, including SKILL.md and references/.
