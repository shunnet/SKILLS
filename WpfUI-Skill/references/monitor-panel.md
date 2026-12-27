## 🧬 第十章：用离线点位验证 Snet 控件

在 Daq 的 WPF 引用环境中创建一个不连接设备的测试页面。先验证控件模板、命令与分页，再替换数据源。下列两段 C# 分文件放置，XAML 放入 `UserControl`。沿用[页面实战](daq-views.md)中的 `snet` 命名空间、Core 的 `Language` 和宿主主题。在应用字典中按[§6.2](property-grid.md)合并 `property/wpf/DataGrid/Generic.xaml` 和 `property/wpf/Controls/TextBlockEx/Generic.xaml`。

### PointRow.cs

```csharp
namespace Snet.Iot.Daq.viewModel;

/// <summary>只暴露允许出现在表格中的技术字段，不包含连接参数。</summary>
public sealed record PointRow(string SN, string Address);
```

### MonitorViewModel.cs

```csharp
using CommunityToolkit.Mvvm.Input;
using Snet.Iot.Daq.Core.mvvm;

namespace Snet.Iot.Daq.viewModel;

/// <summary>43 个离线点位，用于验证筛选、末页和空结果。</summary>
public sealed class MonitorViewModel : BindNotify
{
    private readonly PointRow[] _source = Enumerable.Range(1, 43)
        .Select(i => new PointRow($"P{i:D3}", $"DB5.DBD{1000 + (i - 1) * 4}")).ToArray();
    private PointRow[] _matches = [];
    private PointRow[] _rows = [];
    private int _pageIndex = 1;
    private int _loadedPage;
    private string _filter = string.Empty;

    /// <summary>先准备命令，再发布首页，避免首次绑定时执行空命令。</summary>
    public MonitorViewModel()
    {
        Search = new RelayCommand(ApplyFilter);
        PageIndexChanged = new RelayCommand<int>(LoadPage);
        ApplyFilter();
    }

    /// <summary>离线面板的待确认输入，翻页仍使用上次确认的筛选结果。</summary>
    public string Filter
    {
        get => _filter;
        set => SetProperty(ref _filter, value);
    }

    /// <summary>当前页快照，整页替换只发一次属性通知。</summary>
    public PointRow[] Rows
    {
        get => _rows;
        private set => SetProperty(ref _rows, value);
    }

    /// <summary>命中记录数，供分页条计算页数。</summary>
    public int Total => _matches.Length;

    /// <summary>每页最多显示的记录数。</summary>
    public int PageSize => 20;

    /// <summary>页码从 1 开始。控件回写页码时不在 setter 再次查询。</summary>
    public int PageIndex
    {
        get => _pageIndex;
        set => SetProperty(ref _pageIndex, value);
    }

    /// <summary>确认当前筛选并返回首页。</summary>
    public IRelayCommand Search { get; }

    /// <summary>接收 PageBarControl 传入的整数页码。</summary>
    public IRelayCommand<int> PageIndexChanged { get; }

    /// <summary>仅在确认时重建小样本索引，清空查询时恢复全部行。</summary>
    private void ApplyFilter()
    {
        var query = Filter.Trim();
        _matches = _source.Where(row => row.SN.Contains(query, StringComparison.OrdinalIgnoreCase)
            || row.Address.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        _loadedPage = 0; // 即使仍在首页，筛选变化也需要重新取数。
        OnPropertyChanged(nameof(Total));
        LoadPage(1);
    }

    /// <summary>总数变小时旧页码也能落到有效页。</summary>
    private void LoadPage(int page)
    {
        var target = Math.Clamp(page, 1, Math.Max(1, (Total + PageSize - 1) / PageSize));
        if (_loadedPage != target)
        {
            // 先记录本轮装载页，再通知控件，避免回写页码时重复切片。
            _loadedPage = target;
            Rows = _matches.Skip((target - 1) * PageSize).Take(PageSize).ToArray();
        }
        PageIndex = target;
    }
}
```

### 页面内容

```xml
<Grid Margin="12">
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto" />
        <RowDefinition />
        <RowDefinition Height="Auto" />
    </Grid.RowDefinitions>
    <DockPanel Margin="0,0,0,8">
        <snet:ButtonControl DockPanel.Dock="Right" Margin="8,0,0,0"
            Command="{Binding Search}" Content="{snet:Loc 查询}" />
        <snet:TextBoxEx Text="{Binding Filter, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
    </DockPanel>
    <snet:DataGrid Grid.Row="1" ItemsSource="{Binding Rows, Mode=OneWay}"
        AutoGenerateColumns="False" CanInsert="False" CanDelete="False"
        CanCut="False" CanPaste="False" CanClear="False">
        <snet:DataGrid.ColumnDefinitions>
            <snet:ColumnDefinition PropertyName="SN" Header="SN" IsReadOnly="True" />
            <snet:ColumnDefinition PropertyName="Address" Header="Address" IsReadOnly="True" />
        </snet:DataGrid.ColumnDefinitions>
    </snet:DataGrid>
    <DockPanel Grid.Row="2" Margin="0,8,0,0">
        <snet:TextBlockEx DockPanel.Dock="Left" VerticalAlignment="Center"
            Text="{Binding Total, Mode=OneWay}" />
        <Grid>
            <Grid.Style>
                <Style TargetType="Grid">
                    <Style.Triggers>
                        <DataTrigger Binding="{Binding Total}" Value="0">
                            <Setter Property="Visibility" Value="Collapsed" />
                        </DataTrigger>
                    </Style.Triggers>
                </Style>
            </Grid.Style>
            <snet:PageBarControl PageIndex="{Binding PageIndex, Mode=TwoWay}"
                Total="{Binding Total, Mode=OneWay}" PageSize="{Binding PageSize, Mode=OneWay}"
                PageIndexChangedCommand="{Binding PageIndexChanged}" />
        </Grid>
    </DockPanel>
</Grid>
```

- 将页面的 `DataContext` 指向同一个 `MonitorViewModel`。列头在本例显示技术字段名，业务界面使用宿主的双语列头。此离线样例翻页使用上次确认的筛选。Daq 地址页翻页直接读取当前输入，接入时沿用宿主语义。Enter 查询和右键菜单见[地址页](daq-views.md)。
- 初始 43 行、第 1 页 20 行。切第 3 页应为 P041 至 P043。输入 `p043` 并查询应回到第 1 页，仅剩 `DB5.DBD1168`。输入不存在的编号应显示 0、隐藏页码。清空并查询应恢复首页。
- 大表使用 Daq 的分页查询和稳定排序，只拉当前页，避免为每次输入创建全量数组。实际接入前补上[旧请求失效判断](daq-backend.md)，采集回调不得逐点重建表格。
