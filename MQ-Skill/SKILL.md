---
name: mq-skill
description: 使用 Snet 现有 IMq 实现生产、消费、订阅及 DAQ 转发，适用于 MQTT、Kafka、RabbitMQ、NetMQ、Netty、RocketMQ 和 Redis。
metadata:
  version: 1.0.1.18
  hermes:
    tags: [mq, middleware, mqtt, kafka, rabbitmq, rocketmq, netmq, netty, iot, dotnet, message-queue]
    related_skills: [daq-skill, plugindev-skill, wpfui-skill]
    homepage: https://shunnet.top
---

# MQ-Skill — Snet 消息中间件应用技能

## 使用与验收

复用已有配置，核对消息方向、目标、主题、格式和认证方式。示例使用凭据占位符。保留 IMq 生命周期、ResponseType 和配置注册要求。
在 Snet.Iot.Debug 开发或排查消息页，查[独立调试会话和消费验证](references/interface.md)。先分清客户端与监听服务，再按[MQTT 回环](references/mqtt.md)核对实际包版本、QoS 和保留消息。WPF 命令与多开交给 `wpfui-skill`。
独立框架转发检查 `AddressMqParam` 与实例注册。Daq 的 WPF 或 Web 转发先查项目绑定、每台设备持有的 `MqHandler`、地址主题与 `SimplifyValue`。区分接口返回、Broker 接收和消费端收到的证据。使用隔离的测试主题或队列，结束后释放连接、订阅和本轮临时数据。

优先复用已有信息。只集中询问影响目标、契约或授权的缺失项。安装示例中的版本为验证基线，现有项目按实际引用和宿主兼容性选择。

## 按需查阅

- [Daq 宿主 · 转发标识、连接归属与速率](references/daq-forwarding.md)
- [统一 IMq 接口与场景](references/interface.md)
- [安装与依赖](references/packages.md)
- [消息参数](references/inputs.md)
- [§1 MQTT 与 MqOperate 编排](references/mqtt.md)
- [§2 Kafka](references/kafka.md)
- [§3 RabbitMQ](references/rabbitmq.md)
- [§4 NetMQ](references/netmq.md)
- [§5 Netty](references/netty.md)
- [§6 RocketMQ](references/rocketmq.md)
- [§7 DAQ 联动转发](references/forwarding.md)
- [§8–9 排障与关联技能](references/troubleshooting.md)
- [版本历史](references/history.md)
