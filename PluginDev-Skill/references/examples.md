## 11. 已有实现参考

### 11.1 DAQ 插件（第 1-7 章）

| 插件 | 数据源 | Read 采集方式 | 通信层 |
|------|--------|---------------|--------|
| `Snet.Siemens` | TCP | 发送 S7 协议 → 解析响应 | Driver.PipeTcpNet |
| `Snet.Modbus` | TCP/UDP/串口 | 发送 Modbus 帧 → 解析 | Driver.PipeTcpNet |
| `Snet.Mitsubishi` | TCP/UDP/串口 | 发送 MELSEC 帧 → 解析 | Driver.PipeTcpNet |
| `Snet.Omron` | TCP/UDP/串口 | 发送 FINS/HostLink/CIP 帧 | Driver.PipeTcpNet |
| `Snet.Opc` | TCP/COM | UA 二进制协议 / DA COM 调用 | OPC Foundation SDK |
| `Snet.AllenBradley` | TCP/串口 | 发送 CIP/PCCC/DF1 帧 | Driver.PipeTcpNet |
| `Snet.Freedom` | TCP/UDP/串口 | 发送自定义报文 → 偏移解析 | Driver.PipeTcpNet |
| `Snet.DB` | 数据库 | Dapper 查询后按点位类型转换。字符串会去掉双引号，严格 JSON 应从类型化查询结果序列化 | Dapper/SqlSugar |
| `Snet.Sim` | 内存 | 虚拟地址随机/序列 | 无 |
| `Snet.TEP` | TCP | 私有协议握手→认证→数据流 | 内置 TcpServiceOperate |
| `Snet.PQDIF` | TCP/串口 | DLT645/DLT698/CJT188 帧 | Driver.PipeTcpNet |

> **底层驱动新增（v26.250，非插件）：** `Snet.Driver/Profinet/Melsec/` 新增**三菱 MC A4C 系列**（`MelsecA4CNet`/`MelsecA4CNetOverTcp`/`MelsecA4CServer` + `MelsecA4CMessage`/`MelsecA4CServerMessage`；`MelsecA3CNet`/`MelsecA3CServer`/`MelsecFxLinks*` 同轮重构）。当前 `Snet.Mitsubishi` 已在 `MitsubishiOperate` 与 `MitsubishiData.ProtocolType` 中提供 A4C 串口/TCP 封装，`PackerHandler.CanAutoPack` 也通过 `ProtocolFamily.Mitsubishi` 支持这两个协议名；它们仍属于内置驱动，不是独立插件。

### 11.2 IMq 插件（第 8 章，继承 MqAbstract）

| 插件 | 连接 | Produce/Consume 实现 | 底层库 |
|------|------|---------------------|--------|
| `Snet.Mqtt` | TCP | MQTT Client/Service/WS 生产消费 | MQTTnet |
| `Snet.Kafka` | TCP | Kafka Producer/Consumer（SASL 认证） | Confluent.Kafka |
| `Snet.RabbitMQ` | TCP | AMQP 生产消费（4 种 Exchange） | RabbitMQ.Client |
| `Snet.RocketMQ` | TCP | RocketMQ Producer/Consumer（PushConsumer 懒创建，gRPC 连 Proxy） | RocketMQ.Client 5.2.1 |
| `Snet.NetMQ` | TCP | ZeroMQ Pub/Sub 生产消费 | NetMQ |
| `Snet.Netty` | TCP | DotNetty 自定义帧生产消费 | DotNetty |

---
