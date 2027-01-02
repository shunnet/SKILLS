# Daq 宿主的 MQ 转发

适用于 Daq `949b93f` 的 WPF `ConsoleDeviceModel` 与 Web `DeviceRuntime`。两端从项目树取得目标，通过 `Snet.Iot.Daq.Core.handler.MqHandler` 调用已有 `IMq`。独立程序用 `AddressMqParam.ISns` 路由时看[框架自动转发](forwarding.md)，新增消息插件用 `plugindev-skill`。同一点启用两条发送路径可能重复投递。

## 先核对绑定与实例

1. `device.Details.ToAddressMqDictionary()` 遍历嵌套节点，每个地址按 MQ 配置 GUID 去重。空列表表示只采集、不向 MQ 发送。保存配置后按 GUID 核对所有引用设备及其子节点，重新生成地址索引和目标绑定。
2. 同一设备内按 `mqConfig.Guid` 缓存 `MqHandler.CreateScoped(mqConfig)`，多点复用。两台设备共用配置时各自持有处理器，不能把全局 `MqHandler.InstanceAsync` 放入各自的释放列表。仅改转发配置时，等旧批次退出后切换绑定。MqHandler.DetachRetired 摘除被删除或参数变化的目标，保留未变连接。采集条件或路径冲突状态变化时再重建采集。
3. 处理器首次使用时才经 `CreateNewObjectAsync<IMq>()` 取实例，绑定事件后先查状态，未连接再 `OnAsync()`。同一实例重连不重复挂事件。若还需消费消息，先挂 `OnDataEventAsync`，再调宿主的 `ConsumerAsync(guid, topic)`。它调用插件的 `ConsumeAsync(topic)`，回调按 [ResponseType](interface.md) 解析。

## 跟踪一次批量转发

`ForwardingPipeline` 按批次解包并路由。一个逻辑点的不可变报文可以发送给多个目标。每台设备按目标 GUID 建立 `ForwardingLane`，同一路等待上一个消息块完成。不同目标独立调度，但慢目标持续积压仍会触发采集端的容量限制。停止后不再发送下一条，等待已进入插件的调用完成。

`MqConnectionState` 缓存已验证连接。断连通知会使原有探测结果失效。连接探测失败从 250 ms 开始退避，连续失败倍增至 8 s，间隔到期由下一条消息触发复查。发送结果不明时不能自动重发。用 `tests/ForwardingConnectionTests.cs` 验证并发首发只探测一次、断连与迟到成功交错及故障目标隔离。

## 保持主题、编码和 SN 一致

配置同步时生成前缀，发送时复用。以下为解释点位绑定的逐条调用示例，批量管线的实际发送路径见上节，`handlers` 属于当前设备，`address` 是已定位的逻辑点，`targets` 是该点绑定的 MQ 配置。外层按地址捕获异常，避免一条坏消息终止消费循环。

沿用 `ConsoleDeviceModel` 的命名空间。`device` 是 `IProjectTreeViewModel`，`allDevices` 为本次全部设备快照，`handlers` 按字符串 GUID 索引，`ResultMsgAsync` 为宿主方法。批量刷新时在设备循环外只构建一次冲突集合，再为各设备保存前缀和冲突标记。

```csharp
// 全量刷新时计算一次，设备间共享本轮的冲突集合
var duplicates = ProjectHandlerCore.GetDuplicateDevicePaths(allDevices);

// 针对当前设备缓存前缀和冲突标记，不要逐点遍历项目树
var prefix = MqHandler.CreateDeviceSnPrefix(device.GetHierarchyNames());
var blocked = duplicates.Contains(prefix);

// 单点发送时，已完成采样和解包质量统计
if (blocked) return;
foreach (var target in targets)
{
    if (token.IsCancellationRequested) return;
    if (!handlers.TryGetValue(target.Guid, out var mq))
    {
        mq = MqHandler.CreateScoped(target);
        handlers[target.Guid] = mq;
    }
    var result = await mq.ProduceAsync(target.Guid, address, value, prefix);
    await ResultMsgAsync(target, result); // WPF 入口，Web 按设备记录失败
}
```

- **路径。** `GetHierarchyNames()` 保留从根项目到设备的各段名称。段内先将 `%` 转为 `%25`，再将 `·` 转为 `%C2%B7`。例如两段 `A·B`、`泵%1` 得到前缀 `A%C2%B7B·泵%251·`。完整路径重复时暂停相关设备的 MQ 和 UA 转发，继续统计采集质量。改名后同步消费端过滤条件。
- **点位。** 有前缀时，消息 SN 取前缀加 `address.Guid`，无前缀时保留 `value.SN`。自动组包按结果键回查原点的 GUID、主题、精简开关和绑定。手工扩展沿用父点的主题、标识和绑定，核对解包值的编码。不要整包套用首地址配置或把临时 SN 写回共享采样。
- **报文。** `MqHandler` 使用 `address.Topic`。普通点按 `address.EncodingType` 编码，自动组包和手工扩展解出的子项按 `value.EncodingType` 编码。已就绪的单一目标使用 SDK 默认编码路径时，允许直接发送独占 UTF-8 字节。发送前再次检查插件能力。多目标共享文本，自定义字符串重载或非 UTF-8 编码仍走文本入口。完整 JSON 核对 `SN / AddressName / ResultValue`，精简 JSON 核对 `SN / Add / VAL`。WPF 项目详情的 `address.TestTransmitDataAsync(target, value, prefix)` 复用相同序列化逻辑。插件设置的 `target.TestProduceAsync(topic, content)` 只测指定正文，不能验证点位报文或运行时统计。
- **改了精简值仍发旧报文。** 在地址设置切换 `AddressModelCore.SimplifyValue`，确认保存结果，再按原 GUID 刷新所有项目引用及设备快照。让两台设备复用同一地址，分别核对同一设备切换前后的 SN 保持不变、两台设备之间的前缀不同。关闭时检查 `ResultValue` 及有值时的 `OriginalValue`，开启时检查 `VAL`。参见 `CodeQualityTests.SavedAddressRebindsEveryDeviceAndChangesTheWireFormat`。

## 发送失败与统计

| 现象 | 核对与恢复 |
| --- | --- |
| 改批量发送后消费端找不到设备 | 字典重载 `ProduceAsync(guid, values)` 没有路径前缀参数，使用采样自身的 SN。需要路径时保留带前缀的单条调用。 |
| 整批失败，成功量仍增加 | 批量使用有界并发，逐条成功才增加 `SentCount`。任一条失败则整批失败，按地址汇总错误。保留成功记录，核实幂等性后仅补发确定失败的项。空批直接成功，不建连也不改上次状态。 |
| 显示在线但消费端无数据 | `LastSendSucceeded` 初始为空，记录最近一次非空发送的结果。失败会清零连续成功起点 `OnlineSince`。`LastDurationMs` 按实际调用路径计时，批次路径在进入发送前已完成序列化。按设备和目标分别观察计数增量，另查 Broker 的接收证据及消费端实际消息。 |
| 停一台影响另一台 | 先停入队并等待本设备在途发送退出，再逐一等待 `DisposeAsync()`。同一处理器重复释放等待同一任务，插件清理错误可汇总为 `AggregateException`。检查是否共享了处理器、底层实例或冲突的客户端标识。 |

## 隔离验收

在 Daq 的 `tests/CodeQualityTests.cs` 查 `MqConnectionsAreOwnedByEachDevice`、`MqPayloadIdentifiesTheProjectDeviceAndOriginalAddress`、`MqDisposalContinuesAfterPluginFailure`，在 `tests/CoreReviewTests.cs` 查 `BatchProductionCountsOnlySuccessfulMessagesAndRetainsFailureStatus`。

模拟测试给两个处理器注入了不同的 `IMq`，真实连接是否独立还取决于插件工厂和客户端标识。获授权后用隔离主题复测两台设备共用目标，停 A 后 B 仍可发送。分别记录插件返回、Broker 接收及消费者解码结果，勿在图谱或报告中展示连接参数和真实采样。
