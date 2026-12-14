## 8. 故障排查

| 症状 | 原因 | 解决 |
|------|------|------|
| 连接超时 | 端口不对（库默认 6688） | 显式设置标准端口（MQTT=1883, Kafka=9092, RabbitMQ=5672） |
| Kafka 连不上 | 用了 IpAddress 而非 BootstrapServers | 用 `BootstrapServers = "host:9092"` |
| NetMQ 消费失败 | UModel 不是 SubModel | 消费实例设 `UModel = UseModel.SubModel` |
| 收不到消息 | 未订阅/未设置 OnDataEventAsync | 先 `ConsumeAsync(topic)` 再等事件 |
| 收到的是字节 | ResponseType=Bytes | 设 `ResponseType = ResponseType.Content` 或按字节处理 |
| 自动转发报"实例未找到" | MQ 实例未经 config/mq 注册 | 创建配置文件（见 §7.1） |
| 缺 using MQTTnet.Protocol | QoS 枚举命名空间 | 添加 `using MQTTnet.Protocol;` |
| 新订阅者立即收到旧消息 | MQTT 生产默认 `Retain=true`（IMq ProduceAsync 硬编码）| 需精确控制时用 `PublishAsync(topic, content, Retain: false)` 直连 API |
| RabbitMQ 取消订阅后数据丢失 | ~~`UnConsumeAsync` 会**删除队列**~~（已修复）—— 现为 `BasicCancel`，**队列与积压消息保留** | 未消费主题返回失败「此主题未在消费」；删除队列需走 Broker 管理 API |
| 一处 `using var` 释放后全局断连 | `InstanceAsync` 同 SN/配置返回**共享实例**，Dispose 即 Off+出池 | 勿在多处 using 同一实例；确认无其他持有者再释放 |
| Kafka 断线重连后收不到旧消息 | ~~每次 `OnAsync` 生成新消费组~~（已修复）—— `GroupId` 为**固定配置**（默认 `"snet"`），偏移量**手动提交**（EnableAutoCommit=false），断线重连后从上次提交偏移续读 | 同组多实例分摊消息；需全新消费时换一个 GroupId |
| ~~`Off(true)` 未连接时仍报"未连接"~~（**已修复 26.250**） | ~~基类同步 `Off(bool)` 不透传 `hardClose`（MqAbstract.cs:34）~~——现同步版已透传 | 同步 `mq.Off(true)` 即可强制关闭，无需改用 `OffAsync` |
| ~~`UpdateArgsAsync` 返回 Status=false~~（**已修复 26.250**） | ~~底层成功路径误用 `EndOperateAsync(false, "参数修改成功")`~~——现 CoreUnify.cs:882 返回 Status=true | 按 `Status` 判断即可，无需看 `GetDetails` 消息兜底 |
| 运行期新增 config/mq 文件后 ISns 失效 | 热加载注册 key 多保留 `.Mq.Config` 后缀（MqOperate.Monitor.cs，已知缺陷）| 启动前放好配置文件；动态新增后重启（见 §7.1） |
| 断线后收不到消息 | MQTT 自动重连 5 次（5/10/15/20/30 秒退避）后仍失败才 Off；但 CleanSession 丢订阅，**重连成功不自动恢复订阅** | 在「重连成功」信息事件回调里重新 `ConsumeAsync(topic)` |
| 消费 handler 异常后消息丢失 | 异常只发 `OnInfoEventAsync`（不落盘）| 订阅 `OnInfoEventAsync` 并在 handler 内 try-catch |
| 实例重复创建 | 直接 new 绕过单例池 | 用 `await XxxOperate.InstanceAsync(config)` |

---

## 9. 相关技能

> **开发自定义 IMq 插件（新协议中间件）？** → 用 PluginDev-Skill 第 8 章（MqAbstract 契约，6 个抽象方法）。
>
> **采集数据自动转发？** → 用 DAQ-Skill（AddressMqParam 配置）。

---
