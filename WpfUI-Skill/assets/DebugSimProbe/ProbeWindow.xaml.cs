using Snet.Iot.Debug;
using Snet.Iot.Debug.viewModel;
using Snet.Sim;
using Snet.Windows.Core;
using Snet.Windows.Core.handler;
using System.Windows;
using System.Windows.Threading;

namespace DebugSimProbe;

/// <summary>独立 STA 回归程序。只实例化 Debug 内置 Sim，窗口不接收人工命令。</summary>
public partial class ProbeWindow : WindowBase
{
    /// <summary>在宿主加载主题、图标之后创建实际 Snet 控件。</summary>
    public ProbeWindow() => InitializeComponent();

    /// <summary>保留 Dispatcher 消息循环直至两份模型均释放。失败返回非零退出码。</summary>
    [STAThread]
    public static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            int code = 1;
            try
            {
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/Snet.Windows.Core;component/themes/DarkTheme.xaml")
                });
                IconsHandler.Loading(App.IconResourcePath);
                await new ProbeWindow().VerifyAsync();
                Console.WriteLine("PASS Sim: commands, parameter identity, LED, isolation, stop");
                code = 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); }
            finally { app.Shutdown(code); }
        };
        return app.Run();
    }

    /// <summary>用同一视图交替显示两个页签模型，核对 UI 绑定、运行状态与相互隔离。</summary>
    private async Task VerifyAsync()
    {
        await using var first = new DaqModel();
        await using var second = new DaqModel();
        try
        {
            await first.SetObjectAsync("Sim");
            await second.SetObjectAsync("Sim");
            if (first.BasicsData is not SimData.Basics || second.BasicsData is not SimData.Basics ||
                ReferenceEquals(first.BasicsData, second.BasicsData))
                throw new InvalidOperationException("Expected two distinct Sim configurations.");

            DataContext = first;
            Show();
            await CheckBindingsAsync(first, false);
            await first.On.ExecuteAsync(null);
            await CheckBindingsAsync(first, true);

            DataContext = second;
            await CheckBindingsAsync(second, false);
            DataContext = first;
            await CheckBindingsAsync(first, true);

            await first.Off.ExecuteAsync(null);
            await CheckBindingsAsync(first, false);
        }
        finally { Close(); }
    }

    /// <summary>等布局与绑定生效后直接检查目标控件，避免只检查视图模型。</summary>
    private async Task CheckBindingsAsync(DaqModel model, bool running)
    {
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (!ReferenceEquals(Start.Command, model.On) || !ReferenceEquals(Stop.Command, model.Off) ||
            Start.Icon is null || Stop.Icon is null || string.IsNullOrWhiteSpace(Start.Content) ||
            !ReferenceEquals(Parameters.BasicsData, model.BasicsData) ||
            !Indicator.IsVisible || Indicator.IsFlashing != running || model.DeviceStatusFlashing != running)
            throw new InvalidOperationException($"Sim binding mismatch, expected running={running}.");
    }
}
