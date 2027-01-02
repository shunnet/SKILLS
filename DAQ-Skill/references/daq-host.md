# Daq 宿主如何调用现有 IDaq

适用于 `Snet.Iot.Daq.Core` 及其 WPF、Web 调用方。以下类名按 Daq `949b93f` 核对，处理器拼作 `DqaHandler`。独立程序直接调用驱动时看[采集场景](scenarios.md)，实现驱动时用 `plugindev-skill`。

## 按连接归属选入口

| 任务 | 调用与边界 |
| --- | --- |
| 地址测试 | 用 `address.TestReadAddressAsync(config)` 或 `address.TestWriteAddressAsync(config, write)`。扩展方法在 `PluginHandlerCore`，测试按临时实例管理，先查状态，必要时 `OnAsync()`，再执行操作。即使 `OffAsync()` 抛错，外层 `await using` 仍会尝试释放。 |
| 运行中读写 | 经现有设备运行时协调，复用它持有的处理器，调用 `ReadAsync(config.Guid, address)` 或 `WriteAsync(config.Guid, address, write)`。写入字典用 `address.Address` 作键。核实写入授权、类型与长度，写回执和读回值分开记录。 |
| 持续采集 | 由运行时取得 `await DqaHandler.InstanceAsync(config, sessionToken)`。页面只发命令，避免视图关闭时释放其他持有者仍在使用的处理器。 |
| 观察或借用连接 | `handler.GetOpenedDaq(config.Guid)` 只查缓存，可能为空，取到实例也不能证明在线。`GetStatusAsync(guid)` 和 `WAStatusAsync(guid)` 会尝试打开或重连，停机清理不要用它们探测。 |

遇到“插件尚未加载”，沿 `config.CreateNewObjectAsync<IDaq>()` 查插件类名 `Name`、`Type`、参数 `Param` 和加载日志。创建失败或类型不符也可能返回空。处理器在检查连接前按 GUID 绑定数据与信息事件，首次已连接也能接收事件，重连时复用原委托。

## 订阅、消费与恢复

1. **准备点表。** 对稳定的设备树调用 `var bindings = device.Details.ToAddressMqDictionary();`。无 MQ 的地址保留空目标列表，仍参与采集。`AddressModelCore.Convert()` 将地址 GUID 写入点位 SN，空白扩展参数转为空值。不要把设备配置 GUID、地址 GUID 和地址字符串混用。
2. **先准备消费者。** 设备启停、重试和配置替换共用异步门。订阅前建好本轮有界 Channel、取消源和消费任务，挂好 `OnDataEventAsync`、`OnInfoEventAsync`。数据回调过滤其他设备的 GUID，捕获当轮通道与取消源再异步入队。驱动可能在订阅返回前就上报首批，等订阅结束才启动消费者会丢数据或卡在满队列。
3. **再订阅。** 调用 `await handler.SubscribeAsync(config.Guid, bindings.Keys.ToList(), config.AutoPack, subscriptionToken)`。检查 `OperateResult.Status` 和 `Message`，失败返回与异常都要收尾。仅成功后置运行态。两端使用带订阅令牌的重载。兼容的三参重载传入 CancellationToken.None。取消入队后仍须等待在途调用退出。
4. **检查每一层结果。** 先看事件 `Status`，成功时处理 `ConcurrentDictionary<string, AddressValue>` 或其列表。单点测试也要按 `address.Address` 查到对应值并核对 `QualityType.Normal`。WPF 项目详情读取正常且有绑定时可能实际发送 MQ，Web 项目设置的读取只展示结果。隔离测试前先核实入口和目标。
5. **停旧再启新。** 禁止新回调入队，完成写端并取消等待，等旧消费任务退出。设备释放前撤销 UA 注册，按配置关闭 WebApi、退订，再等待各处理器 `DisposeAsync()`。单项清理失败仍继续其余清理，保留错误。即使启动中途失败、处理器为空也要收掉已建任务。已释放实例不能重开。

## 在途批次和配置切换

从 WPF 与 Web 的数据回调追到 `AcquisitionQueue`、`ForwardingPipeline` 和 `DeviceSettingsSync`。队列容量覆盖入队、解包和等待最后一个目标返回的整个区间。一次事件里的多张表共用一份配置。队列满时异步等待，不能在回调里同步等待发送任务。停采先阻止新批次，等待在途插件调用退出，再处置连接。

排查“保存后没有立即生效”时核对旧批次是否已退出，以及是否有更新的配置请求。内置 MQTT 和 OPC UA 服务还要分别核对 `BuiltInServiceSettings.Read` 读取的原始配置与 `Port` 返回的实际端口。损坏文件不能按缺省配置覆盖。参照 `tests/AcquisitionQueueTests.cs` 和 `tests/WebBuiltInServiceTests.cs`。

## 典型故障

| 现象 | 处理 |
| --- | --- |
| 组包订阅失败、退订后仍有数据 | 非空 `AutoPack` 会检查驱动支持，再按最大字节数和格式调用 `PackerAsync`。不支持、失败或结果为空均明确报错。仅订阅成功后替换有效批次。用同一 GUID 调 `UnSubscribeAsync`，由处理器取回原批次，成功后只移除匹配记录。连接不存在时它和 `WAOffAsync` 均直接成功。 |
| 解包后错点、信号灯误报恢复 | 复用 `BytesHandler.TransformAsync`，传入采样时间、映射和字符串字节序选项。按解包键回查每个逻辑点。用 `CommunicationGraph` 区分整批失败、各点最新质量和插件异常。插件恢复后若还有坏点，继续显示告警或异常。MQ 成功不能清除采集故障。 |
| 改了参数仍连旧端口 | 核实 DeviceSettings.Signatures 生成的采集、转发两组摘要与路径冲突状态。只改目标或转发策略时等旧批次退出再切换绑定，保留采集与未变连接。采集条件或路径冲突状态变化时才停旧驱动并按原状态恢复。Web 端等项目同步结束后再观察，避免记录敏感参数。 |
| UA 缺点或停服务连带断采 | 用现有 `IDaq` 与原始逻辑点快照，后台调用 `UaForwarding.EnsureRegisteredAsync`。返回空表示本轮无需操作。查 `BuildAddress` 跳过的类型、重名、零长度和手工解包字节块。无可用点时先修正点表并重启设备，暂时失败按 30 秒至 10 分钟退避。宿主只在配置缺键时默认 `CloseDaqOnStop=false`。用同一对象 `UnregisterAsync` 后再由采集方释放。 |

## 回归入口

从 WPF `ConsoleDeviceModel` 和 Web `DeviceRuntime` 追到 Core 的 `handler/`。在 Daq 的 `tests/` 对照 `WpfReviewTests.CollectionQueue_ContinuesAfterCallbackFailure`、`CoreReviewTests.UnsubscribingRetiresOnlyTheCompletedPackedSubscription` 以及 `CodeQualityTests` 中的未绑定地址、无连接退订、UA 借用与重试测试。另用隔离驱动验证启动失败后重试只收到一次回调、停止后无遗留任务。模拟通过与现场设备验证分开报告。
