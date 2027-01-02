## 📅 版本历史

| 版本 | 日期 | 变更 |
|:---|:---|:---|
| 1.0.1.18 | 2027-01-02 | source_commit=Daq@949b93f，include_worktree=true（Daq 未提交清单见本轮 application-review.json）。按转发通路说明单目标顺序、连接探测退避和不确定送达处理。 补充单目标 UTF-8 字节与字符串回退。 |
| 1.0.1.17 | 2026-12-28 | source_commit=Debug@006726b（页面与测试同 b3663a9）、Shunnet@a9531c0，include_worktree=false。验证包 26.357.1。补充独立调试页的消息生命周期和 MQTT 回环示例，区分保留消息、本轮回调与不同版本的 QoS 行为。 |
| 1.0.1.16 | 2026-12-28 | source_commit=Daq@6ddb076、Shunnet@fd195b3（包 26.357.1）/ 39722af，include_worktree=false。补充共享目标隔离、SN、精简值、转发统计和单设备回归。版本号移入 `metadata.version`。 |
| 1.0.1.15 | 2026-12-27 | source_commit=Shunnet@2473ebf、Redis@e64f61a，include_worktree=true（Shunnet 的 Snet/Snet.sln，未涉及消息组件实现）。校正重连恢复、手动确认、订阅隔离、实例事件转发及 Streams 租约。 |
| 1.0.1.14 | 2026-12-24 | source_commit=Shunnet@39e423a、Redis@b261076、Daq@00399d1、Debug@0cb2a18、WpfMUI@c17621f，include_worktree=false。Redis IMq 已发布，补充消费确认与重投限制，安装基线 26.357.1。 |
| 1.0.1.13 | 2026-12-19 | source_commit=Shunnet@fd195b3、Redis@de85dbe、Daq@011c79f、WpfMUI@c17621f，include_worktree=false。区分 Redis 源码 IMq 与已发布包，更新 RabbitMQ.Client，安装基线 26.351.1。 |
| 1.0.1.12 | 2026-12-15 | source_commit=Shunnet@5a00e73、Daq@d08ddac、WpfMUI@c17621f，include_worktree=true（Shunnet 的 Snet/Snet.Opc/Snet.Opc.csproj、Snet/Snet.DB/Snet.DB.csproj）。安装基线 26.342.1。区分 Daq 项目转发标识与框架的 AddressMq 配置。 |
| 1.0.1.11 | 2026-12-14 | source_commit=SKILLS@72f603b813, include_worktree=false。按场景拆分参考资料，精简提问并补充验收边界。 |
| 1.0.1.10 | 2026-12-07 | Shunnet@44a3911，include_worktree=false。安装基线 26.338.1。刷新包安装命令。 |
| 1.0.1.9 | 2026-12-01 | Shunnet@13df76b, include_worktree=true。安装基线 26.335.1。同步 RabbitMQ.Client 7.3.0。 工作树清单见 D:/codex/.docs-sync/2026-12-01-171433/repository-baseline.json。 |
| 1.0.1.8 | 2026-11-13 | source_commit=cc44e76b4b97831fb35612b0161f88a7fbba763c；include_worktree=false（Shunnet开工干净）；安装基线26.316.1，net10.0/net11.0；MqOperate按topic分片、1–256 worker、满分片入队失败、指数重试和活动/失败容器清理；接口与传输边界按当前源码。证据见D:/codex/.docs-sync/2026-11-13-104256/core-audit.md。 |
| 1.0.1.7 | 2026-10-29 | 核对Shunnet@89038d2（include_worktree=true；10个packer脏文件见本轮外部状态，与MQ实现无关）：安装基线26.301.1；NetMQ源码依赖4.0.4.5，MQ接口未变。 |
| 1.0.1.6 | 2026-10-16 | 核对 Shunnet @70421a7（`include_worktree=false`，源码干净）：MQ实现及Kafka依赖无新增变化；纠正自动转发§7及手动事件处理引用，README限定QoS接口能力，移除无本轮基准证据的固定延迟承诺。 |
| 1.0.1.5 | 2026-10-12 | 同步 Shunnet @4664a25（`include_worktree=false`）：安装基线 26.283.1；源码 `<Version>` 为 1.0.0.0，内部改为 ProjectReference；Confluent.Kafka 源码依赖 2.16.0。版本来源分开记录，历史条目保留。 |
| 1.0.1.4 | 2026-09-28 | 全量同步 Shunnet @8b7cdc5（`include_worktree=true`；脏文件为 Core/Driver/Log/Model/Utility 与版本工具共 7 个文件）：六种 IMq 协议包仍为 26.256.1，工作树核心五包已改为 26.271.1；Confluent.Kafka 更新至 2.15.1；重新核对热加载 `.Mq.Config` key 不一致缺陷仍存在。 |
| 1.0.1.3 | 2026-08-24 | 对照源码升级（Shunnet @95a564b，NuGet 26.236.1→**26.250.1**）：安装命令与统一版本号更新（六种 IMq 传输协议一律 26.250.1）；**两条已知缺陷已修复改写**——`UpdateArgsAsync` 成功路径 `Status` 误为 false（CoreUnify.cs:882 现返回 true）、基类同步 `Off(bool)` 不透传 hardClose（MqAbstract.cs:34 现透传），注记与 §8 故障排查两行改为"已修复 26.250"；热加载 key 不一致缺陷保留（MqOperate.Monitor.cs 热加载路径仍保留 `.Mq.Config` 后缀，26.250 核对仍成立）；MqOperate 行为变化（同步 Produce 直调 `ProduceAsync(...).GetAwaiter().GetResult()` 不再 Task.Run 包装、On/Off/Consume 失败消息 null 安全、ProduceInternalAsync 空 topic/内容抛参校验）核对无文档影响 |
| 1.0.1.2 | 2026-08-24 | 对照源码升级（Shunnet @46ef840，NuGet 26.235.x→**26.236.1** 全包统一）：安装命令与统一版本号更新（六种 IMq 传输协议一律 26.236.1）；已知缺陷注记保留（UpdateArgsAsync Status=false、热加载 key 不一致、Off(true) 不透传 hardClose）——26.236 源码核对仍成立 |
| 1.0.1.1 | 2026-08-24 | 对照源码升级（Shunnet @ffd40cd，NuGet 26.226.1→**26.235.2**）：安装命令与统一版本号更新（六种 IMq 传输协议）；已知缺陷注记保留（UpdateArgsAsync Status=false、热加载 key 不一致、Off(true) 不透传 hardClose）——26.235 源码核对仍成立 |
| 1.0.1.0 | 2026-08-14 | 对照源码升级（26.222.1→**26.226.1**）：**新增 §6 RocketMQ 章节**（Apache RocketMQ 5.x gRPC 连 Proxy 8081、消费者懒创建、ACL/SSL、配置速查、关键行为表），中间件 5 种→**6 种**（frontmatter/tags/统一接口/交互选项/ISns 表同步）；§7 故障排查 3 条行为改写：RabbitMQ 取消订阅不再删队列（BasicCancel 保留队列）、Kafka GroupId 固定 "snet"（偏移手动提交、重连续读）、MQTT 自动重连 5 次（CleanSession 重连后需重新订阅）；补 §2 Kafka 章节标题（原缺失）；版本历史与版本号标注统一 26.226.1 |
| 1.0.0.9 | 2026-08-11 | 对照源码升级：NuGet 版本 26.214.1→26.222.1（8 处）；统一 API 对照表补 GetBasicsArgs/UpdateArgs/CloneThis 三行 + 已知缺陷警告（UpdateArgsAsync Status=false、Off(true) 不透传 hardClose）；§1.3 WebSocket 补 Uri 默认 "shun"（连接地址 ws://host:8866/shun）与单实例限制；§2 Kafka 补 AdminClient CreateTopicsAsync 与带 Key 三参 ProduceAsync；§5.2 Netty Service 补 SendAsync 定向/群发；§6.1 补热加载 key 不一致缺陷警告；§7 故障排查表 +3 条；code-review 修正：§1.1 补 using Snet.Model.@enum、§1.4 补 AddSubscribeAsync QoS、§4 NetMQ 改 UModel 不抛 InvalidCastException（空引用/静默）、§5.2 Netty 示例补 bytes 声明、§7 补 Kafka 消费组随机警告、MaxNumber 注释改为 backlog |
| 1.0.0.8 | 2026-08-02 | 初始版本：MQTT/Kafka/RabbitMQ/NetMQ/Netty 五种中间件完整应用指南（统一 IMq 接口/配置速查/生产消费示例/与 DAQ 联动转发/config 注册前提/故障排查） |
