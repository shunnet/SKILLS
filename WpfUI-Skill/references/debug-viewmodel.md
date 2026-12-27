# Debug 的页签 ViewModel 和异步服务

本页以 `Snet.Iot.Debug/` 为相对根目录。按需看 [状态面板示例](#状态面板)、[日志分流和着色](#日志分流和着色)、[通信地址和定向发送](#通信地址和定向发送)、[IEC 事件与轮询](#iec-事件轮询和切换)、[竞态排查](#竞态排查)。Debug 使用 `Snet.Windows.Core.mvvm.BindNotify`。Daq 宿主另有自己的 Core 基类和共享服务，见[宿主后端](daq-backend.md)。

## 从界面追到实际调用

| 确认点 | 对照源码 | 实施要点 |
| --- | --- | --- |
| 谁创建模型 | `view/DaHttpService.xaml.cs`、`MainWindowModel.NavigationView_SelectionChangedAsync` | DA HTTP 先配置编辑器再设 DataContext。通用采集页取页面已有模型，等待 `SetObjectAsync(tag)` 完成后才加入页签。选一种初始化路径，避免在构造函数、Loaded、DI 各创建一次 |
| 点击时读到了什么 | `viewModel/DaqModel.cs` 的 `LengthText`、`ValidateAddressAsync`、`GetActiveDaqAsync` | 双向绑定原始文本。输入非法时 `Length` 解析为 0，读取前校验 1 到 65535，再转换成 ushort。直接绑定整数可能在转换失败后继续用上次有效值。写入按其实际契约校验 |
| 编辑后何时生效 | `viewModel/DaHttpServiceModel.cs` 的 `Settings`、`RunAsync` | 属性面板和 `new OpcDaHttpServiceOperate(Settings)` 使用同一对象。启动前校验，运行中锁定参数，成功才点亮灯并切信息页。失败释放实例并恢复可编辑。监听成功不能证明远端 OPC DA 已连接 |
| 换语言后哪些字段刷新 | `DaHttpServiceModel.Result`、`OnLanguageChanged` | 保存资源键和参数，语言事件中通知派生属性 `OnPropertyChanged(nameof(Result))`。保留驱动原始诊断和历史日志。关闭时解除同一静态事件 |

写新页时沿用同类页的分工。视图负责模板、焦点、附加属性和装卸。模型负责命令、状态、数据校验和异步释放。协议细节交给现有 Snet 实现。为新增类型、属性、命令、回调和清理方法补 XML 注释，写清单位、默认值、触发线程、资源归属、取消时机和失败后状态中适用的部分。保留需要框架事件签名的 `async void` 在事件边界，其他操作返回可等待的任务。UI 线程不使用 `.Result` 或 `.Wait()` 等待异步操作。

## 状态面板

从 `DaHttpServiceModel` 的状态查询、日志和释放流程提炼。下方 `SessionStatusModel` 是示例类，宿主传入一个可取消的状态查询。用 Debug 的 WPF 引用即可编译。示例仅查询已存在的服务，服务的创建、重启和释放仍由宿主负责。

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Snet.Model.data;
using Snet.Windows.Controls.edit.Document;
using Snet.Windows.Controls.handler;
using Snet.Windows.Core.mvvm;

/// <summary>单页状态面板。宿主拥有服务，面板拥有命令、文档和消息处理器。</summary>
public sealed class SessionStatusModel : BindNotify, IAsyncDisposable
{
    private readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
    private readonly UiMessageHandler messages = new($"Status·{Guid.NewGuid():N}");
    private readonly Func<CancellationToken, Task<bool>> query;
    /// <summary>宿主先等待消息管道就绪再呈现页面。失败时释放模型并报告初始化错误。</summary>
    public Task Ready { get; }
    private bool closed;

    /// <summary>由 UI 线程创建。查询委托应把令牌传给当前页的服务。</summary>
    public SessionStatusModel(Func<CancellationToken, Task<bool>> query)
    {
        this.query = query;
        RequestLog.UndoStack.SizeLimit = 0;
        messages.OnInfoEventAsync += UpdateDocumentAsync;
        Ready = messages.StartAsync();
        Refresh = new AsyncRelayCommand(RefreshAsync, () => !closed);
    }

    /// <summary>重复绑定和关闭时使用同一个命令。</summary>
    public IAsyncRelayCommand Refresh { get; }

    /// <summary>只读编辑器绑定此文档，切换页签时保留内容。</summary>
    public TextDocument RequestLog { get; } = new();

    /// <summary>最近一次状态查询的指示灯，未知或失败时熄灭。</summary>
    public bool IsListening
    {
        get => GetProperty(() => IsListening);
        private set => SetProperty(() => IsListening, value);
    }

    /// <summary>状态为 false 和查询自身失败分别记录，关闭取消不报错。</summary>
    private async Task RefreshAsync(CancellationToken token)
    {
        if (closed) return;
        await Ready;
        if (closed || token.IsCancellationRequested) return;
        try
        {
            bool current = await query(token);
            if (closed || token.IsCancellationRequested) return;
            IsListening = current;
            await messages.ShowAsync($"[ Info ] IsListening={current}");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (closed) return;
            IsListening = false;
            await messages.ShowAsync($"[ Error ] GetStatusAsync {ex.GetType().Name}");
        }
    }

    /// <summary>在文档所属线程提交最新快照，关闭前排队的回调也要检查状态。</summary>
    private Task UpdateDocumentAsync(object? sender, EventInfoResult e)
    {
        void Apply() { if (!closed) RequestLog.Text = messages.Info; }
        if (!ui.CheckAccess()) return ui.InvokeAsync(Apply).Task;
        Apply();
        return Task.CompletedTask;
    }

    /// <summary>宿主在 UI 线程串行关闭，使用此方法等待查询结束后再释放服务。</summary>
    public async ValueTask DisposeAsync()
    {
        if (closed) return;
        closed = true;
        Refresh.NotifyCanExecuteChanged();
        try
        {
            Refresh.Cancel();
            await Task.WhenAll(Ready, Refresh.ExecutionTask ?? Task.CompletedTask);
        }
        finally
        {
            messages.OnInfoEventAsync -= UpdateDocumentAsync;
            await messages.DisposeAsync();
        }
    }
}
```

- 在 UI 线程构造，等待 `Ready` 成功再设置 DataContext，初始化失败也要释放。离线可传 `_ => Task.FromResult(true)`。接入现有 DA HTTP 监听器时可传 `async ct => (await service.GetStatusAsync(ct)).Status`，其中 `service` 是宿主已启动的 `OpcDaHttpServiceOperate`。只在该实例有效期内使用。更换服务时先关闭对应面板。需要保留失败原因的页面按实际 `OperateResult` 区分操作失败和连接状态。
- 让 WPF 通过 `CanExecute` 触发 `Refresh`，使用 `Mode=OneWay` 绑定灯的 `IsFlashing` 到 `IsListening`。重复调用 `ExecuteAsync` 的后台入口、独立的启停命令和定时刷新需要另做互斥。命令的 `ExecutionTask` 只代表最近一次执行。
- 普通标量可像上面成对用表达式访问。要保留初值或通知派生属性时可参考 `DaqModel.LengthText` 的 `if (SetProperty(ref lengthText, value)) OnPropertyChanged(nameof(Length));`。同一属性的读写要用同一种存储。

## 日志分流和着色

`UiMessageHandler` 负责入队和批量通知。只追加新事件到 `ShowAsync`，收到通知后用完整快照覆盖显示。多开同类页签时，各页独享处理器与文档。共享固定键会使清空或释放影响另一页。批次、清空和版本差异见[日志处理器](runtime.md)。

- **信息** 收启停、命令结果、参数错误和异常。**数据** 收订阅回调。**交互** 仅在驱动提供底层报文时显示。对照 `DaqModel.SetObjectAsync` 与 `view/Daq.xaml`，三路各用独立处理器，字符串绑定走 `h:EditBindingHandler.EditText`。清空调用对应的 `ClearAsync()`。
- **请求日志** 对照 `DaHttpServiceModel.OnRequestCompleted`。服务启动前订阅 `RequestCompleted`，停止时从同一实例退订。使用 `HttpServiceData.RequestTrace` 快照，按接收时间、对端、方法、路径、HTTP 状态码和可用的请求体与响应展示。`WaitHandler` 持有处理中的请求和响应，只在业务处理阶段使用。不要把它留给 UI 线程稍后读流。HTTP 错误与 HTTP 成功但业务字段 `ret` 非 1 都需记录。该返回码规则只适用于这个桥接服务。拒绝时正文和响应可能为空。记录已取得的字段，正文按需限长和脱敏。已带时间戳的消息调用 `ShowAsync(entry, withTime: false)`。
- **着色** 用编辑器扩展 `EditHandler`。下方沿用 Debug 的 `App.EditModels` 关键词表及 `xmlns:snet="https://snet.cn"`。标签空格要和 `[ Info ]`、`[ Error ]` 等规则一致。文档绑定与字符串绑定选其一。

```xml
<snet:TextEditorControl x:Name="RequestEditor"
    Document="{Binding RequestLog, Mode=OneWay}" IsReadOnly="True" WordWrap="True" />
```

`view/DaHttpService.xaml.cs` 中的做法。将下列成员放在视图类。示例把原构造逻辑提取为 `AttachLog()`，在 `InitializeComponent()` 后调用一次。换肤可能触发多轮加载，视图卸载时仅释放着色扩展。

```csharp
private EditHandler? requestEditorHandler;

/// <summary>跟随编辑器装卸高亮和主题事件，保留模型的文档与服务。</summary>
private void AttachLog()
{
    RequestEditor.Loaded += (_, _) => requestEditorHandler ??=
        new EditHandler(RequestEditor, App.EditModels, color: ("#454545", "#FEFEFE"));
    RequestEditor.Unloaded += (_, _) =>
    {
        requestEditorHandler?.Dispose();
        requestEditorHandler = null;
    };
}
```

`EditHandler` 在 `Snet.Windows.Controls.handler`。跟随日志滚动时参考 `view/Daq.xaml.cs` 的 `TextEditor_TextChanged`，有选区先返回，取长度用 `Document.TextLength`，避免逐条分配全文。

## 通信地址和定向发送

调试串口时如果日志地址为空，先核对协议的配置类型。下面是 `viewModel/CommunicationModel.cs` 的显示逻辑，沿用该文件的 `Snet.Core.communication` 各协议命名空间。

```csharp
/// <summary>接收日志使用各协议的端点表示，保留 WebSocket 路径与串口名。</summary>
internal static string FormatAddress(object? settings) => settings switch
{
    TcpClientData.Basics tcp => $"{tcp.IpAddress}:{tcp.Port}",
    WsClientData.Basics ws => ws.Host,
    UdpClientData.Basics udp => $"{udp.IpAddress}:{udp.Port}",
    UdpBroadcastData.Basics broadcast => $"{broadcast.BroadcastAddress}:{broadcast.BroadcastPort}",
    UdpMulticastData.Basics multicast => $"{multicast.MulticastAddress}:{multicast.MulticastPort}",
    SerialData.Basics serial => serial.PortName,
    _ => string.Empty
};
```

服务端定向发送要保留驱动交付的原始键。`CommunicationServiceModel.UpdateClient` 在 UI 线程按 `IPENDPORT` 查重，`IPEndPoint.TryParse` 只用来填显示列，过滤无效端点和零端口。断开时先清除指向该行的选择，再删除行。将原始键传给 `SendAsync`，避免用冒号拆分 IPv6 后再拼接。用 `CommunicationAddressTests` 复验六类客户端地址，重复加入和移除 `[::1]:3210`，核对 IPv4 行仍在且旧目标已取消选择。

## IEC 事件、轮询和切换

`IecWorkspaceModel` 把高频事件交给容量 2000 的 `Channel`，满时 `DropOldest` 并计数。Dispatcher 每 200 ms 最多取 100 条，按发送者实例和当前协议过滤。每 10 次调度且页面空闲、未关闭、上次轮询已完成时才查询状态。它受 UI 调度影响，不能作为实时采样时钟。按业务负载重新评估队列容量和丢弃策略。

`RefreshStatusAsync` 在等待前后检查协议。若新页面允许在查询过程中更换同协议客户端、断线重建或快速 A→B→A，还要捕获客户端引用和递增的会话序号。成功、异常、后续点表刷新都要在写入前复核，防止迟到的失败把新会话的灯熄灭。

## 竞态排查

| 症状 | 排查和处理 | 复验 |
| --- | --- | --- |
| 两个按钮同时操作同一连接 | 对照 `OpcUaServiceModel.RunCommandAsync`。多个命令共用页内 `SemaphoreSlim`，`WaitAsync(0)` 忙时拒绝，取得后在 `finally` 释放。关闭标记在等待前后检查。若业务要求每次操作都执行，改用可取消的排队策略 | 快速点击读、停、重新启动，确认不会交叉使用已释放的服务 |
| 关闭后状态又变回在线 | 对照 `CommunicationModel.SendWaitCoreAsync` 将命令令牌传给 `SendWaitAsync`。关页先拒绝新调用、请求取消并等待已有任务。仅把所属令牌触发的取消当作正常结束。不可取消的调用在回写前判定归属 | 用延迟返回的查询，取消后仍返回 true，旧页的灯和日志都不得再变化 |
| 切换节点后详情跳回旧节点 | 对照 `OpcUaNodeBrowsingModel.TreeView_SelectedItemChangedAsync`。保留请求发起时的节点和会话令牌，异步读取后以及最终替换集合前复核。若允许 A→B→A 并发查询，再加请求序号区分两次 A | 让第一次 A 最晚返回，检查详情仍是最后一次的结果 |
| 重连后同一条报文出现多次 | 对照 `DaqModel.RegisterEventAsync`、`DetachDriverLog`。保留实际订阅的 `LogNet` 引用，跨日换对象时从旧对象退订，再注册新对象。解绑使用原命名委托 | 重连两次、模拟日志对象替换，一条报文只出现一次 |
| 高频事件占满界面、旧协议状态回填 | 对照 `view/iec/IecWorkspaceModel.cs` 的 `OnTick` 和 `RefreshStatusAsync`。界面队列有界，按批消费，核对 sender 和当前协议，显示丢弃数。不可丢失的数据另外持久化。轮询未完不重复启动 | 忙时切换协议，旧队列事件和旧轮询结果都不能覆盖新面板 |
| 关页后端口还在或消息任务未退出 | 对照 `DaHttpServiceModel.DisposeAsync` 和 `IecWorkspaceModel.DisposeAsync`。先阻止新操作，解除静态语言事件、停止定时器，再取消并等待命令与轮询。释放选择租约后再关闭关联。解除驱动回调，最后释放消息处理器。用 `finally` 确保前一项失败时仍清理后续资源 | 开两个实例，关闭一个，另一个仍接收消息。重新绑定同一监听端口。见 `Snet.Iot.Debug.Tests/NavigationLoadedTests.cs` 的 `VerifyProtocolPages` |

上表中 `RunCommandAsync`、`RegisterEventAsync` 等均为项目内实现。复用其时序时核对目标库的真实签名、取消支持和共享实例所有权。
