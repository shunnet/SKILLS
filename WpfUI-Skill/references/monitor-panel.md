## 🧬 第十章：完整示例 — 数采监控面板

下面是一个完整的 WPF 监控面板示例，结合了窗口基类、MVVM、多语言、PropertyGrid、LED 指示灯、分页等：

### MainViewModel.cs

```csharp
using CommunityToolkit.Mvvm.Input;
using Snet.Windows.Core.mvvm;
using System.Collections.ObjectModel;
using Snet.Windows.Controls.property.core.DataAnnotations;
using System.Windows.Media;

namespace MyApp;

public partial class MonitorViewModel : BindNotify
{
    // 属性通过表达式访问
    public string DeviceName => GetProperty(() => DeviceName);
    public bool IsConnected => GetProperty(() => IsConnected);
    public int PageIndex { get => GetProperty(() => PageIndex); set => SetProperty(() => PageIndex, value); }
    public int PageSize { get => GetProperty(() => PageSize); set => SetProperty(() => PageSize, value); }
    public int Total { get => GetProperty(() => Total); set => SetProperty(() => Total, value); }
    public Color LedColor => GetProperty(() => LedColor);

    public ObservableCollection<DeviceModel> Devices { get; } = new();
    public DeviceSettings Settings => GetProperty(() => Settings);

    // 初始化
    public MonitorViewModel()
    {
        SetProperty(() => DeviceName, "S7-1200-01");
        SetProperty(() => PageSize, 20);
        SetProperty(() => LedColor, Colors.Green);
        SetProperty(() => Settings, new DeviceSettings());
    }

    // 连接命令
    [RelayCommand]
    private async Task ConnectAsync()
    {
        SetProperty(() => IsConnected, true, old =>
        {
            SetProperty(() => LedColor, Colors.Red);
        });
        await LoadDataAsync();
    }

    // 断开命令
    [RelayCommand]
    private void Disconnect()
    {
        SetProperty(() => IsConnected, false);
        SetProperty(() => LedColor, Colors.Gray);
    }

    // 搜索命令
    [RelayCommand]
    private async Task SearchAsync(string keyword)
    {
        SetProperty(() => PageIndex, 1);
        await LoadDataAsync(keyword);
    }

    private async Task LoadDataAsync(string? keyword = null)
    {
        // 模拟数据加载
        await Task.Delay(500);
        Devices.Clear();
        for (int i = 0; i < PageSize; i++)
            Devices.Add(new DeviceModel { Id = i + 1, Name = $"点位 {i + 1}" });
        SetProperty(() => Total, 200);
    }
}

public class DeviceModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class DeviceSettings
{
    [DisplayName("设备名称")]
    [Category("基本信息")]
    public string Name { get; set; } = "PLC-001";

    [DisplayName("IP 地址")]
    [Category("连接")]
    public string Ip { get; set; } = "192.168.0.1";

    [DisplayName("端口")]
    [Category("连接")]
    [Spinnable(1, 1, 0, 65535)]   // 4 参构造（smallChange, largeChange, minimum, maximum）
    public int Port { get; set; } = 502;

    [DisplayName("采样间隔")]
    [Category("采集")]
    [Slidable(100, 10000)]
    public int Interval { get; set; } = 1000;
}
```

### MainWindow.xaml

```xml
<snet:WindowBase
    x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:snet="https://snet.cn"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    xmlns:b="http://schemas.microsoft.com/xaml/behaviors"
    xmlns:local="clr-namespace:MyApp"
    Title="{snet:Loc AppTitle}"
    snet:ResxLocalizationProvider.DefaultAssembly="MyApp"
    snet:ResxLocalizationProvider.DefaultDictionary="Language"
    LanguageEnabled="True"
    SkinEnabled="True"
    Icon="/Icon.ico"
    WindowStartupLocation="CenterScreen"
    Height="700"
    Width="1100">

    <Grid Margin="10">
        <Grid.RowDefinitions>
            <RowDefinition Height="auto" />
            <RowDefinition />
            <RowDefinition Height="auto" />
        </Grid.RowDefinitions>
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="*" />
            <ColumnDefinition Width="300" />
        </Grid.ColumnDefinitions>

        <!-- 顶部工具栏 -->
        <StackPanel Grid.Row="0" Grid.ColumnSpan="2"
                    Orientation="Horizontal" Margin="0,0,0,10">
            <!-- 连接状态 LED -->
            <snet:LedGaugeControl Width="24" Height="24"
                Color="{Binding LedColor}" IsOn="{Binding IsConnected}"
                VerticalAlignment="Center" Margin="5" />

            <snet:TextBlockEx Text="{Binding DeviceName}" FontSize="16"
                       VerticalAlignment="Center" Margin="10,0" />

            <snet:ButtonControl
                Content="{snet:Loc Connect}"
                Command="{Binding ConnectCommand}"
                Icon="{DynamicResource Connect}" Margin="5" />

            <snet:ButtonControl
                Content="{snet:Loc Disconnect}"
                Command="{Binding DisconnectCommand}"
                Icon="{DynamicResource Disconnect}" Margin="5" />

            <snet:TextBoxEx Width="200" Margin="20,0,0,0"
                Text="{Binding SearchText, UpdateSourceTrigger=PropertyChanged}">
                <b:Interaction.Triggers>
                    <b:EventTrigger EventName="TextChanged">
                        <b:InvokeCommandAction
                            Command="{Binding SearchCommand}"
                            CommandParameter="{Binding Text, RelativeSource={RelativeSource AncestorType=snet:TextBoxEx}}" />
                    </b:EventTrigger>
                </b:Interaction.Triggers>
            </snet:TextBoxEx>
        </StackPanel>

        <!-- 数据表格 -->
        <snet:DataGrid Grid.Row="1" Grid.Column="0"
                  ItemsSource="{Binding Devices}"
                  AutoGenerateColumns="True" Margin="0,0,10,0" />

        <!-- 右侧属性面板 -->
        <Border Grid.Row="1" Grid.Column="1"
                BorderBrush="{DynamicResource MaterialDesignBody}"
                BorderThickness="1" CornerRadius="4">
            <snet:PropertyControl BasicsData="{Binding Settings}" />
        </Border>

        <!-- 底部分页栏 -->
        <snet:PageBarControl Grid.Row="2" Grid.ColumnSpan="2"
            PageIndex="{Binding PageIndex, Mode=TwoWay}"
            PageSize="{Binding PageSize, Mode=TwoWay}"
            Total="{Binding Total, Mode=TwoWay}"
            MaxDisplayedPageCount="7" Margin="0,10,0,0" />
    </Grid>
</snet:WindowBase>
```

---
