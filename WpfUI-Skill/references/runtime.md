## 🛡️ 第十六章：全局异常处理

按 `Snet.Iot.Daq/App.xaml.cs` 的 `RegisterEvents` 核对三个入口。先在能恢复业务状态的边界处理异常，再交给全局日志兜底。

| 入口 | 能处理的范围 | 处理方法 |
| --- | --- | --- |
| `DispatcherUnhandledException` | UI 线程未处理异常 | 明确已恢复才标记 `Handled`。记录失败命令与上下文，不要对所有异常统一放行 |
| `TaskScheduler.UnobservedTaskException` | 未观察的任务异常，可能很晚才触发 | 记录后调用 `SetObserved()`。初始化、轮询和退出任务仍要由所有者保存并等待 |
| `AppDomain.CurrentDomain.UnhandledException` | 进程级最后通知 | 记录必要信息及 `IsTerminating`，避免依赖已退出的 UI、弹窗或长时间异步清理 |

- 驱动可能以失败结果返回，也可能抛出异常。两条路径都要恢复按钮状态、释放锁与临时实例。只在相应令牌已请求取消时按正常取消处理。业务命令见[试读示例](daq-backend.md)。
- 后台线程切回 UI 执行同步提交时用 `await dispatcher.InvokeAsync(ApplySnapshot)`。若委托返回 `Task`，用 `await dispatcher.InvokeAsync((Func<Task>)RefreshAsync).Task.Unwrap()` 等待内部操作，避免只观察到调度完成。调用前检查窗口是否仍有效。
- 诊断记录模块、操作、设备标识、失败阶段与时间。重复重连合并展示，恢复时记录恢复时间与持续时长。不要写入完整插件参数或口令。日志组件自身失败走独立的宿主后备日志，防止递归。

### 退出清理

区分托盘隐藏与真正退出。隐藏后连接仍有所有者。退出命令先禁止再入，停止生产者、等待后台任务和释放设备，再停止消息处理器，最后关闭窗口和容器。不要在 UI 线程 `Wait()` 或读取未完成任务的 `Result`。窗口、进程和插件的职责见[宿主流程](plugin-host.md)。

## 📝 第十七章：使用 UiMessageHandler 批量更新日志

参考 `Snet.Iot.Daq/viewModel/ConsoleModel.cs`。关键是一个明确的所有者、一条可解除的事件订阅和一次快照替换。Daq 已有 `UiMessageHandler.Instance("Info")`，现有 `ConsoleModel.ShowAsync` 为私有方法。跨页面复用时可参考 `SyncDevicesAsync(devices, Devices, ResultAsync, ShowAsync)`，由所有者传入委托。下面的独立示例仅用于单独的日志页，固定键只允许该页的唯一所有者使用。

```csharp
using Snet.Iot.Daq.Core.mvvm;
using Snet.Model.data;
using Snet.Windows.Controls.handler;

namespace Snet.Iot.Daq.viewModel;

/// <summary>独占一个命名日志实例，由宿主依次完成启动、写入和释放。</summary>
public sealed class PanelLogModel : BindNotify, IAsyncDisposable
{
    private readonly UiMessageHandler _log = UiMessageHandler.Instance("PanelLog");
    private string _info = string.Empty;
    private bool _closed;

    /// <summary>当前保留的完整日志文本，绑定到只读编辑器。</summary>
    public string Info
    {
        get => _info;
        private set => SetProperty(ref _info, value);
    }

    /// <summary>先注册命名回调，启动失败也可通过 DisposeAsync 解除。</summary>
    public PanelLogModel() => _log.OnInfoEventAsync += ReceiveAsync;

    /// <summary>宿主初始化阶段调用一次，时间间隔单位为毫秒。</summary>
    public Task StartAsync() => _log.StartAsync(intervalMs: 200, maxLength: 10000, maxBatchCount: 1000);

    /// <summary>输入已带时间戳，避免重复添加。</summary>
    public Task AppendAsync(string line) => _log.ShowAsync(line, withTime: false);

    /// <summary>从消息组件清空保留的文本和待处理内容。</summary>
    public Task ClearAsync() => _log.ClearAsync();

    /// <summary>按快照覆盖，追加会把整个历史重复写入。</summary>
    private Task ReceiveAsync(object? sender, EventInfoResult e)
    {
        if (!_closed)
            Info = e.Message ?? string.Empty;
        return Task.CompletedTask;
    }

    /// <summary>宿主停止所有写入者后，在 UI 线程串行等待释放。</summary>
    public async ValueTask DisposeAsync()
    {
        if (_closed)
            return;
        _closed = true;
        _log.OnInfoEventAsync -= ReceiveAsync;
        await _log.DisposeAsync();
    }
}
```

### 使用限制与排障

- `maxLength` 为字符阈值，`maxBatchCount` 为批次条数参数。26.357.1 先追加一条再检查 `++processed > maxBatchCount`，每批可能多一条。超过字符阈值会清空旧内容后追加整个批次，单批仍可能超长。二者都不能作为积压队列容量。高频设备信息在来源端限频或合并，采集明细写业务日志，界面保留关键状态。
- 对照实际引用版本。`26.357.1` 对应的 WpfMUI `c17621f` 使用 `Dispatcher.BeginInvoke`，停止等待返回时，已经排入 Dispatcher 的旧批次可能仍未执行。旧版清空后需测迟到回调，不要用固定延时猜测完成。`be5a4a2` 有版本隔离和异步停止逻辑，核实目标程序升级后再依赖该行为。
- `ShowAsync` 完成仅说明本次调用返回，不能据此断言文字已绘制。使用[控制台绑定](utilities.md)检查可见结果。若要保留末批，先在仍订阅时等待 `StopAsync` 并按版本验证界面，再取消订阅和释放。直接退出的样例不保证最后一批展示。
- 回归时以不同标记连续写两批，文本应各出现一次。用户上滚时不抢回底部，清空后检查旧批次，反复打开再退出后确认无重复订阅、无后台写入已关闭窗口。
