# Daq 的 WPF 后端开发与排障

以 `Snet.Iot.Daq` 的一次操作为单位追踪。先确定**谁拥有连接、哪一个对象在绑定、何时允许更新界面**，再写命令。下文路径相对于 Daq 解决方案。类名和接口按 `6ddb076` 核对，其他宿主先核对自身版本。

## 1. 把逻辑放在能验证它的层

| 需求 | 入口与职责 | 避免的后果 |
| --- | --- | --- |
| 右键、焦点、拖放、图谱宿主 | `view/` 处理控件命中、窗口事件和线程切换。参数传行对象或稳定 ID | 点到文字、空白或虚拟化后复用的行时误操作之前的设备 |
| 查询、分页、弹窗、按钮状态 | `viewModel/` 继承页面已有基类，`GridViewModel` 复用列表操作，`BindNotify` + `SetProperty` 通知变化。命令创建一次 | 每次读取属性都创建新命令，旧命令仍忙而新命令又可执行 |
| 配置、读写、转发、统计 | `Snet.Iot.Daq.Core` 的 `data/`、`handler/`、`interface/` 等小写目录。WPF 和 Web 调同一规则，宿主分别适配调度、通知和持久化入口 | 后端由控件类型或窗口静态变量决定，两端统计口径漂移 |
| 控件配置模型 | 复用插件公开的基础参数类型、属性元数据和 `PropertyControl`。运行时命令、连接、计算属性按实际序列化器忽略 | 把 UI 引用、连接实例或编辑中的值写进配置 |

沿用项目命名与命名空间。一个类型一个文件，中文 XML 注释交代属性单位、可空性、命令副作用、取消及释放责任。代码只解释必要的时序和边界。多语言文案查 Core 的 `Language` 资源，后台只传状态和参数。

### 调用 Snet 库前先查现有入口

先从宿主找同类调用，再按 `obj/project.assets.json` 核对实际解析到的包和目标框架。看方法的重载、返回数据类型、空值与销毁责任。扩展方法在当前项目可用时直接引用所属命名空间，避免重复实现转换、序列化和设备协议。

| 意图 | 可复用的入口 | 调用条件 |
| --- | --- | --- |
| 读取一项编辑结果 | `Snet.Utility` 的 `GetSource<T>()` 和 `ToBool()` | `GetSource<T>()` 只做类型匹配，不兼容时返回默认值，不负责 JSON 反序列化。弹窗关闭或类型不符时不得继续保存 |
| 保存配置 | `Snet.Utility` 的 `ToJson(true)`、`ToJsonEntity<T>()` | `true` 控制格式化。按宿主原有序列化设置保留枚举、字段和命名，反序列化后复核对象与必填项。WPF 保存插件清单或配置集合可用 `PluginHandlerCore.SavePluginUIConfig` 的对应重载。底层 `ProjectHandlerCore.WriteConfigFile` 属于 Core 内部方法 |
| 拆解操作结果 | `Snet.Model.data` 的 `OperateResult.GetDetails` | 返回的布尔值表示操作状态。明确 `out` 的类型和顺序，成功仍可能没有所需数据。不要只检查消息文本 |
| 采集和转发 | `Snet.Iot.Daq.Core.handler` 的 `DqaHandler`、`MqHandler` | 拼写为 `DqaHandler`。先判断是一次试读、设备常驻连接还是借用已有连接。编码复用 `Snet.Core.extend` 的 `EncodingType.GetEncoding()`，发送时由处理器执行，避免二次编码 |
| 属性通知 | `Snet.Iot.Daq.Core.mvvm.BindNotify` | 保持现有属性成对使用 `GetProperty(() => Name)` 与 `SetProperty(() => Name, value)`，或成对使用字段和 `SetProperty(ref field, value)`。不要混用两套存储。受影响的派生属性按实际变化触发通知 |

### 一次试读的连接边界

`PluginHandlerCore.ExecuteTestAsync` 独占临时对象。工厂返回空时给出失败结果，有实例则 `await using` 管理，先 `GetStatusAsync`，必要时 `OnAsync`，连接成功才执行操作。`finally` 里尝试 `OffAsync`，即使断开抛错仍进入异步释放。页面调用公开的测试扩展即可，不要再包一层连接和断开操作。借用常驻连接时，归还责任按其所有者的协议处理。

## 2. 插件试读，防止切换设备后旧结果覆盖新页面

先看 `viewModel/PluginSettingsModel.ReadAsync` 和 `Snet.Iot.Daq.Core/handler/PluginHandlerCore.TestReadAddressAsync`。下面是抽取的页面示例，放入 Daq 的 WPF 工程。构造时传 `App.Translate` 和现有的脱敏诊断回调。选择变化、参数保存或离开页面时调用 `Select`，离开时传两个 `null`。在 UI 线程执行，输入为本次选定的独立参数快照。

```csharp
using CommunityToolkit.Mvvm.Input;
using Snet.Core.handler;
using Snet.Iot.Daq.Core.data;
using Snet.Iot.Daq.Core.handler;
using Snet.Iot.Daq.Core.@interface;
using Snet.Iot.Daq.Core.mvvm;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Utility;
using System.Collections.Concurrent;

namespace Snet.Iot.Daq.viewModel;

/// <summary>一次性试读页面。临时插件的连接与清理由 Core 负责。</summary>
public sealed class PointProbeModel : BindNotify
{
    private readonly Func<string, string> _translate;
    private readonly Action<Exception> _report;
    private IAddressModel? _address;
    private PluginConfigModel? _plugin;
    private long _generation;
    private string _text = string.Empty;

    /// <summary>注入宿主翻译和诊断入口，缺少目标时禁用命令。</summary>
    public PointProbeModel(Func<string, string> translate, Action<Exception> report)
    {
        _translate = translate;
        _report = report;
        Read = new AsyncRelayCommand(ReadAsync, () =>
            !string.IsNullOrWhiteSpace(_address?.Address) && _plugin is not null);
    }

    /// <summary>命令执行期间默认禁止再次点击。</summary>
    public IAsyncRelayCommand Read { get; }

    /// <summary>仅显示当前选择的结果。切换目标时立即清空。</summary>
    public string Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    /// <summary>每次选择都递增序号，即使从 A 切到 B 后又回到 A。</summary>
    public void Select(IAddressModel? address, PluginConfigModel? plugin)
    {
        _generation++;
        _address = address;
        _plugin = plugin;
        Text = string.Empty;
        Read.NotifyCanExecuteChanged();
    }

    /// <summary>调用成功、找到地址且点位质量正常才显示值。</summary>
    private async Task ReadAsync()
    {
        var generation = _generation;
        var address = _address;
        var plugin = _plugin;
        if (address is null || plugin is null || string.IsNullOrWhiteSpace(address.Address))
            return;

        try
        {
            OperateResult result = await address.TestReadAddressAsync(plugin);
            if (generation != _generation)
                return;

            Text = result.GetDetails(out string? _, out ConcurrentDictionary<string, AddressValue>? data)
                && data is not null && data.TryGetValue(address.Address, out var value)
                && value.Quality == QualityType.Normal
                ? $"{_translate("读取成功")} {value.ResultValue}"
                : _translate("读取失败");
        }
        catch (Exception error)
        {
            _report(error);
            if (generation == _generation)
                Text = _translate("读取失败");
        }
    }
}
```

- `GetDetails` 的状态和取出的数据分别判定。单点结果字典按 `Address` 取值，项目引用按 `Guid` 解析。缺键、坏质量、结果类型不匹配都要有失败路径。需要定位原因时区分操作消息、`value.Message` 和抛出的异常，经宿主脱敏后记录，避免输出整份插件参数。
- 这个试读接口没有取消令牌。序号只阻止过期回写，底层操作仍会完成。退出时由页面所有者等待 `Read.ExecutionTask`，再释放依赖。支持取消的接口再传入所属生命周期的令牌。命令禁用保护点击，多个调用入口仍需共用设备操作锁。
- 核对副作用。`ProjectDetailsModel.ReadAsync` 对已绑定转发的项目可能继续调用 `TestTransmitDataAsync`。验证读取时只用试读入口。消息发送需要明确的目标与授权。

### 用模拟插件检验试读

隔离测试可从 Daq 的 `tests/FakeDaq.cs` 和 `FakeDaqBasics.cs` 复制测试类型到单独的 `Snet.*` 项目。测试夹具原有的可选参数构造在反射探测时缺少真正的无参入口。只在副本中提供公开无参和配置构造，将 `Values["D0"]` 设为 42，保留未赋值的 `D1`，给 `ReadAsync` 增加短暂异步等待。

1. 先在临时目录探测可信包，再在独立测试进程中通过 `PluginHandlerCore.PluginOperate.InitPluginAsync` 用目录和 `typeof(IDaq).FullName!` 注册。探测返回的类型不会留在正式注册表。接口命名空间为 `Snet.Model.@interface`。
2. 用 `PluginConfigModel` 设置 `Name = "FakeDaq"`、`Type = PluginType.Daq` 和带测试 SN 的 `Param` JSON。用 `AddressModelCore` 选择 D0，预期读出 42。选择 D1，操作能返回数据，但质量异常，页面应报告读取失败。
3. D0 试读未返回时切换 D1 再回到 D0，等待旧任务完成。旧值不能重新出现。退出测试进程前等待操作结束并异步释放该测试专用加载器。真实应用中的全局加载器不由试读页释放。

## 3. 保存配置后让已打开的页面同步

以 `Snet.Iot.Daq/data/AddressModel.UpdateAsync` 为例，先测两个编辑器同时改同一条，再检查运行中的设备。

1. 打开前记下原 `Guid`、`Index` 和 `Time`，用独立副本 `SetBasics`。对话框取消或关闭时直接返回。共用的属性面板必须串行使用，从设置参数到读出结果全程只有一个使用者。
2. 确认后由 `GetBasics().GetSource<AddressModel>()` 取回，保留原身份并更新修改时间。用 `AddressStore.Update(sqliteOperate, DbLock, candidate, expectedTime)` 做冲突和重复检查，等待交互时不要占用数据库锁。
3. 只有 `Updated` 才同步原对象并调用 `SetAddressAsync` 更新 `AddressDict[Guid]`。`Changed` 或 `Missing` 重新加载，`Duplicate` 或 `Invalid` 保留输入供修正。旧编辑器不得静默覆盖新格式。
4. `SetAddressAsync` 内部已等待 `ProjectHandler.RefreshBindingsAsync`，调用方不要再次刷新。由 Core 重新关联地址与插件，刷新项目名、保存配置并通知控制台。数据库提交后项目保存失败，报告具体阶段并从权威数据重载、重试，避免声称所有存储均已回滚。
5. 绑定对象被替换时，父级引用和依赖它的显示属性也要通知。`ObservableCollection` 只报告集合变化。恢复当前设备、展开项和页码用稳定 ID，删除后清空失效的选择和详情。

| 修改内容 | 验收时沿用原窗口和原页签 |
| --- | --- |
| 地址主题、精简值、类型 | 地址列表、项目详情、采集配置与下一条测试消息一致。切回完整值后核对实际序列化字段 |
| 插件改名、参数变化 | 区分 `PluginConfigModel.SN` 与 `DisplaySn`。保留命名空间、协议和引用，复查插件列表、设备标题及有效连接参数 |
| 项目移动、改名、删除 | 树、已打开详情、控制台设备与图谱同步。重算路径及转发前缀，移除失效关联并停止旧任务 |

## 4. 控制台并发和退出

- **初始化**。参考 `ConsoleModel` 的 `_initializationTask`。观察初始化异常，停止时先禁止新操作，再等待已开始的初始化。异步事件边界内处理异常，服务方法返回 `Task`。避免构造函数中启动无法追踪的后台任务。
- **刷新**。`_refreshGate` 串行化刷新，`_serverGate` 保护服务操作。等待锁前后检查停止状态，成功获取后才进入 `try/finally` 释放。`SyncDevicesAsync` 按 `DaqDetails.Guid` 复用，配置签名变化才重配，新建失败释放半成品，移除时完整停机。两个设备同名不能互相替换。
- **采集**。`ConsoleDeviceModel.RunDeviceOperationAsync` 统一启动、停止和重试。重试在锁内调用内部步骤，不要再次调用会取同一把锁的公共命令。先建立消费者，再接回调。WPF 的有界队列为 1024、满时等待，按真实吞吐、取消和背压验证，不能把容量当作其他宿主的默认值。
- **停采**。标记停止、解除生产端事件、完成写端并取消旧消费者，等待旧任务退出后再释放其可能访问的 UA、MQ 和采集连接。取消可能放弃待处理项，要求可靠投递的业务另行定义排空和确认。清理步骤独立保护，让断开失败仍能执行释放。
- **线程**。后台构造不可变快照，UI 线程一次提交绑定集合的增删改。不要持锁等待 Dispatcher。回调可能在退订前已经入队，提交前再校验代次与关闭状态。日志和退出见[运行时](runtime.md)。

## 5. 回归入口

在隔离的 Daq 副本内验证。先从 `tests/` 搜以下测试名，定位夹具、线程及断言，再按改动补边界。

| 现象 | 参考测试 | 补测 |
| --- | --- | --- |
| 改完需重开页签 | `WpfBindingsReflectReplacementWithoutReopeningDeviceTab`、`StaleEditorCannotOverwriteCommittedAddressFormat` | A 的慢试读结束前切到 B 再回到 A，旧结果不可出现 |
| 排序和分页丢行 | `EqualTimestampsUseStableAddressPageBoundaries` | 最后一页删空、零结果、清空筛选，核对总数和当前页 |
| 断开失败后无法再读 | `PluginTestDisposesEvenWhenDisconnectThrows`、`CollectionQueue_ContinuesAfterCallbackFailure` | 连续启动、停止、重试，核对一个设备仅一组订阅 |
| 两设备共享转发目标 | `MqConnectionsAreOwnedByEachDevice` | 单独停其中一台，另一台消息持续，设备详情不混入其他设备的流量 |

测试外另核对真实窗口的选择、焦点、主题及双语。独立列出模拟、STA 加载、实际交互与未接入的硬件，不能用构建成功代替运行结果。
