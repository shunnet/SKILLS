## 12. DAQ 宿主联调、配置面板与故障定位

适用于 `Snet.Iot.Daq` 的 WPF 和 Web 宿主。以 `Daq@6ddb076` 为例，Core、Web 目标为 `net11.0`，WPF 为 `net11.0-windows10.0.19041`。两端解析的 `Snet.Core`、`Snet.Model` 及 WPF 的 `Snet.Windows.Controls` 均为 `26.357.1`。下文按包内仓库标记核对 `Shunnet@fd195b3b`、`WpfMUI@c17621f5f`。换宿主时重查项目与 `obj/project.assets.json`。

### 12.1 能发现插件，参数面板却为空

保留公开无参构造和接收 `Basics` 的公开构造，`Basics` 能以默认值创建。把连接、监听和轮询放到对应的打开或订阅方法。探测和编辑参数都会构造实例，Web 还可能对从未打开过的实例执行 `OffAsync`、`DisposeAsync`。

**能直接 new，上传却提示没有无参构造。** 在 `Snet.Core 26.357.1` 的探测路径中，只有 `public MyDaq(Basics? basics = null)` 时，C# 调用 `new MyDaq()` 能编译，反射仍只看到一个带参数的构造。可在类内声明 `public MyDaq() : this(new Basics()) { }` 和 `public MyDaq(Basics basics) : base(basics) { }`，按实际基类调整。先检查 `typeof(MyDaq).GetConstructor(Type.EmptyTypes)`，再用[打包与探测](packaging.md)验证真实 ZIP。若返回空集合，查看第一条实例化错误，避免把所有失败都误判为接口名写错。

| 现象 | 先检查的调用与数据 |
|---|---|
| WPF 新建正常，编辑旧配置失败 | `PluginSettingsModel` 新建用 `GetPluginParamObject` 取 `GetArgs(true)` 的新默认对象。编辑用 `ConvertPluginJsonParam`，取第一个公开有参构造来转换 JSON。额外重载可能使首参类型偏离 `Basics`。用旧版 JSON 实测编辑、确认和重开。 |
| WPF 缺字段或只能看不能改 | `PropertyControl.SetBasics` 将对象交给属性网格，确认后由 `GetBasics` 取回。检查公开属性、setter、`Browsable`、只读标记及 `Category`、`Description`。只有显式 `[Browsable(true)]` 而无显式 false 时，网格仅列出标为 true 的属性。 |
| Web 无表单或少了协议 | `PluginSettingsPage.razor` 用 `CreateAsync` 传 `"{}"` 创建临时实例，分别从 `GetBasicsArgsAsync()` 取当前参数、`GetArgsAsync(false)` 取 `ParamModel`。再用实际 JSON 调 `ExistsAutoAllocatingArgsAsync` 和 `GetAutoAllocatingArgsAsync`。对照协议属性名、枚举名与 `Subset.Name`，漏标 `[AutoAllocating]` 的枚举项会被跳过。 |
| Web 切换协议后字段消失 | 逐项核对 [属性标注](models.md) 中的属性名与大小写。普通字段需要进入对应子集且 `Use`、`Show` 均为真，缺少 `Display` 时二者默认 false。子集里的 `SN` 有显示特例，协议选择器单独渲染。IMq 表单会剔除 `Topic`，实际转发取地址的 `Topic`。 |

用同一份脱敏参数做两端往返，覆盖切换协议、取消、保存、重开。Web 表单回写时先尝试布尔和数值转换，尤其核对 `"001"` 这类需要保留前导零的字符串。表单校验正则，保存单独检查 SN，其他必填项仍需插件在使用前校验并返回明确的失败结果。

**发现成功，随后出现 `WAOffAsync … WA尚未启动`。** 在 26.357.1 的 `DaqAbstract.DisposeAsync` 中，释放也会尝试停止 WebApi。隔离探测只构造实例、没有启动 WebApi 时可出现这条日志。核对是否确实未启动、探测返回类型、运行时读值和上下文释放记录。若原本要求启动 WebApi，单独查启动结果，不能全局屏蔽同名错误。

### 12.2 上传成功，重启后却找不到配置

先确定数据根目录。WPF 的 `GlobalConfigModel` 使用相对路径，Web 的 `WebPaths.Init` 依次取 `SNET_IOT_DAQ_DATA`、`Daq:DataDir`、程序目录。检查三处数据是否对应同一安装。

1. `config/ui/PluginList.json` 记录插件类型、名称、版本和 `PluginDetails.Path`。启动按清单加载 `lib/daq/<包名>` 或 `lib/mq/<包名>`。运行时按类短名注册，两个命名空间中的同名类也会争用注册项。
2. `config/ui/PluginConfig.json` 保存配置。项目引用用 `Guid`，`Name` 是类短名，`Param` 是参数 JSON，`PluginConfigModel.SN` 是完整文件名。`DisplaySn` 优先读 `Param` 顶层的 SN。旧数据缺值时才从文件名回退，只能取得后缀之前的最后一段。
3. `config/daq` 或 `config/mq` 中按 `PluginDetails.ConfigFormat` 存参数文件。例如 `{"SN":"line.01"}` 对应 `Demo.LineOperate.line.01.Daq.Config.json`，界面应显示 `line.01`。重命名时先在原 `Param` 上调用 `GetConfigFileName(newSn, format)`，再校验路径和冲突。沿用宿主保存流程，先写新文件，成功后再删旧文件。`PluginConfig.json` 写入失败时核对回退后的参数、文件、配置列表和项目引用，尤其检查并发同名写入。

若三处都在，仍提示“插件尚未加载”，追踪 `CreateNewObjectAsync` → `PluginOperate.CreateAsync` → `CreateInstanceAsync(param)`。参数反序列化或实例构造失败也会使工厂返回空。先查 `Core/Plugin` 日志，再决定是否需要重新安装。

### 12.3 单次测试通过，运行时异常

- **连接与释放**。两端的状态验证会遍历配置，`StatusVerifyAsync` 在临时实例上调用 `OnAsync`。连 `DqaHandler.GetStatusAsync(guid)` 也会尝试打开连接，仅查看现有实例可用 `GetOpenedDaq(guid)`。单点测试走 `PluginHandlerCore.ExecuteTestAsync`，先查状态、按需打开，最后关闭并异步释放。用隔离配置和模拟端点验证从未打开、打开失败、重复关闭及关闭抛错后的清理。
- **首批丢失或重连后重复上报**。`DqaHandler`、`MqHandler` 按传入的 Guid 绑定数据和信息事件，再查状态、按需打开。重连复用原委托，释放时解除。插件内部的 SDK 回调也应成对注册与解除。两端在 `SubscribeAsync` 前已准备消费队列，可用订阅返回前立即上报首批的模拟驱动验证。再测停止、重启、迟到回调及两个设备共用 MQ 配置时停掉其中一个。
- **重连后控制台仍异常**。采集端 `OnInfoEventAsync` 经 `ConsoleDeviceModel` 和 `DeviceRuntime` 分别进入共享的 `CommunicationGraph.RecordInfo`。Daq@949b93f 的失败事件可通过“重连中”“重连失败”“断线重连异常”、Failed to reconnect after disconnection 或 reconnected abnormally 识别重连。普通成功通知不能结束重连，成功事件需含“重连成功”或 reconnected successfully，英文匹配忽略大小写。连续故障只计一次。插件恢复后再查逻辑点的 `Quality`，仍有坏点时可能显示告警或异常。该文本识别属于此宿主，消息中避免携带密钥和完整连接串。

#### Daq 949b93f 的批次回归

用隔离插件让两个目标分别立即返回和延迟返回。核对 `ForwardingPipeline` 内同一逻辑点复用序列化结果，同一 `ForwardingLane` 保持顺序，另一目标可独立发送。让一个目标在发送途中报告断开，再让旧发送成功返回。下一次应重新核对连接，不能盲目重放前一条。可对照 `tests/ForwardingConnectionTests.cs`。

采集插件应等待宿主的异步事件处理，允许队列满时出现背压。不要在持有插件内部锁时等待宿主回调。停采时检查在途发送先退出，释放后没有残留事件调用。手工扩展点与独立点同名时，核对前者仍走父点的主题和绑定。

### 12.4 探测、正式安装与回退

1. 按 [ZIP 打包与隔离探测](packaging.md) 使用可信包。`PluginArchive` 限制压缩包 100 MiB、解压累计 200 MiB、条目 5000 个。Web 包名去掉扩展名后只接受英文字母、数字、下划线、连字符和点，不能以点开头或结尾。用 `Snet.Model.interface.IDaq` 或 `Snet.Model.interface.IMq` 探测。`ProbePluginAsync` 刻意将返回的 `Param` 置空，验收参数面板需另建实例。
2. 探测为空或只发现部分类型时查 `Core/Plugin` 日志、导出类、无参构造和 [共享依赖](packages.md)。比较宿主和发布物的实际程序集版本。对默认上下文已加载的同名程序集，私有 DLL 可能不会被采用。原生依赖另查发布物的运行时资产。正式加载后用 `LoadedPluginNames`、`GetPluginPath` 和 `GetPluginDiagnostics` 对照全部预期类与目录。
3. 同名替换在隔离安装中验证。WPF 的 `UploadPluginAsync` 和 Web 的 `InstallUploadedAsync` 在确认后进入进程内 `MutationGate`，复核目录、停用关联设备、同卷保留旧目录，从最终目录重新注册并写清单。正式注册或保存失败时宿主尝试恢复旧目录和注册。核对旧版本、同包其他类、原运行设备与原停止设备。Web 热更新还要核对本轮暂停的 UA、MQTT 服务是否恢复。失败时保留备份和日志。

可定位的回归包括 `tests/CoreReviewTests.cs` 的 `PluginRenamePreservesNamespaceAndProtocol`、`ConfigRenameCannotOverwriteAnotherWriter`、`PluginTestDisposesEvenWhenDisconnectThrows`，以及 `CommunicationGraphTests.PluginRecoveryPreservesPointFailures`、`CodeQualityTests.WebDriverStatusTracksFailureAndRecovery`、`WebReviewTests.PluginPathsMustBelongToThisInstallation`。报告中分列模拟回归、ZIP 探测、正式注册、WPF 操作、Web 上传、运行及实机结果。
