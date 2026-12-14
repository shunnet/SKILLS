## 🛡️ 第十六章：全局异常处理

WPF 应用中未捕获的异常会导致进程静默退出。需要三层全局捕获：

```csharp
// App.xaml.cs
public partial class App : Application
{
    private void OnStartup(object sender, StartupEventArgs e)
    {
        RegisterEvents();
        // ...
    }

    private void RegisterEvents()
    {
        // 第一层：Task 线程内未捕获异常
        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            var ex = e.Exception as Exception;
            if (ex?.HResult == -2146233088) return; // 忽略特定错误码
            HandleException(ex);
            e.SetObserved();
        };

        // 第二层：UI 主线程未捕获异常
        this.DispatcherUnhandledException += (sender, e) =>
        {
            HandleException(e.Exception);
            e.Handled = true; // 标记已处理，防止进程退出
        };

        // 第三层：非 UI 子线程未捕获异常
        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                HandleException(ex);
        };
    }

    private async Task HandleException(Exception e)
    {
        // 构建完整错误消息
        string msg = $"{e.Source}\r\n{e.Message}\r\n\r\n{e.StackTrace}";

        // 弹出错误对话框（⚠️ 需 using Snet.Windows.Controls.message 并用别名避免与 System.Windows.MessageBox 歧义，见 §8）
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            await SnetMessageBox.Show(msg, "全局异常捕获",
                SnetMessageBoxButton.OK, SnetMessageBoxImage.Exclamation);
        }, DispatcherPriority.Loaded);

        // 写入本地日志文件（第 2 参为 foldername：支持文件名/子文件夹，PascalCase 自动转小写点分隔；
        // 默认路径 {BaseDirectory}/logs/{yyyy-MM-dd}/app.log，可用 LogHelper.Set(new LogModel{...}) 自定义）
        LogHelper.Error(msg, "App.log", e);
    }
}
```

### 退出清理

```csharp
private void OnExit(object sender, ExitEventArgs e)
{
    InjectionWpf.ClearService();
    GC.SuppressFinalize(this);
    GC.Collect();
}
```

---

## 📝 第十七章：异步日志流水线

Daq 的生产级日志模式：`ConcurrentQueue` 入队 + 定时 50ms 批处理刷新 + UI 线程调度 + 10KB 自动裁剪。

### 日志流水线实现

```csharp
using System.Collections.Concurrent;
using System.Text;

public class LogPipeline
{
    private readonly ConcurrentQueue<string> _logQueue = new();
    private CancellationTokenSource? _logCts;

    /// <summary>启动日志消费循环</summary>
    /// <param name="flushIntervalMs">刷新间隔（毫秒），默认 50ms</param>
    public void Start(int flushIntervalMs = 50)
    {
        _logCts = new CancellationTokenSource();
        var token = _logCts.Token;

        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(flushIntervalMs, token);
                FlushLogsToUI();
            }
        }, token);
    }

    /// <summary>停止日志循环</summary>
    public void Stop() => _logCts?.Cancel();

    /// <summary>入队一条日志</summary>
    public void Enqueue(string? msg, DateTime timestamp, bool showTime = true)
    {
        if (string.IsNullOrWhiteSpace(msg)) return;
        string log = showTime
            ? $"{timestamp:yyyy-MM-dd HH:mm:ss.ffffff} {msg}\r\n"
            : $"{msg}\r\n";
        _logQueue.Enqueue(log);
    }

    /// <summary>批量刷新到 UI 线程</summary>
    private void FlushLogsToUI()
    {
        if (Application.Current == null) return;

        StringBuilder sb = new();
        while (_logQueue.TryDequeue(out var log))
            sb.Append(log);

        if (sb.Length > 0)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 超出 10KB 自动清空（防止 UI 卡顿）
                if (LogText?.Length > 10000)
                    LogText = string.Empty;
                LogText += sb.ToString();
            });
        }
    }

    /// <summary>绑定到 ViewModel 的日志文本属性</summary>
    public string LogText { get; set; }
}
```

### 滚动条自动跟底

配合 `EventCommand` 让 TextBox 始终显示最新日志：

```xml
<snet:TextBoxEx Text="{Binding InfoEvent}" AcceptsReturn="True" MoveFocusOnEnter="False" UpdateBindingOnEnter="False" IsReadOnly="True"
         TextWrapping="Wrap" VerticalScrollBarVisibility="Hidden">
    <b:Interaction.Triggers>
        <b:EventTrigger EventName="TextChanged">
            <snet:EventCommand Command="{Binding InfoEventTextChanged}" />
        </b:EventTrigger>
    </b:Interaction.Triggers>
</snet:TextBoxEx>
```

```csharp
// ViewModel 中：TextChanged 触发 ScrollToEnd
// ⚠️ 需 using Snet.Utility;（GetSource<T> 是 object 扩展方法）；类型不匹配时 GetSource 返回 null，需判空
public IAsyncRelayCommand InfoEventTextChanged =>
    new AsyncRelayCommand<TextChangedEventArgs>(e =>
    {
        var tb = e.Source.GetSource<Snet.Windows.Controls.property.wpf.TextBoxEx>();
        if (tb == null) return Task.CompletedTask;
        tb.SelectionStart = tb.Text.Length;
        tb.ScrollToEnd();
        return Task.CompletedTask;
    });
```

---
