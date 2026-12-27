# Daq 的 WPF 页面实战

适合接入导航、组装插件和地址页、排查分页与右键误选。先读[控件选择规则](../SKILL.md)，再按下面的入口对照实现。

基线为 Daq `6ddb076` 的 `Snet.Iot.Daq`，引用 `Snet.Windows.Controls 26.357.1`。该包的 `.nuspec` 指向 WpfMUI `c17621f`。本文的离线示例在本地 `c185281` 复测，相对 `6ddb076` 仅更新 WebView2 引用。核对行为时同时看对应版本的 XAML 模板、依赖属性和调用方。下文区分 Daq 现状和新页面写法，旧页面中的原生交互标签不作为范例。

## 先把页面放进正确的宿主

1. `App.xaml` 先合并 `pack://application:,,,/Snet.Windows.Core;component/themes/DarkTheme.xaml`。该字典依次引入 Wpf.Ui 基础资源、对应主题、MaterialDesign、图标及窗口样式。缺少 `MaterialDesignRaisedButton`、`DefaultComboBoxItemStyle` 时，先查应用资源及加载顺序。独立使用内置表格等子控件时再按[属性编辑与子控件](property-grid.md)合并对应的 `Generic.xaml`。
2. `App.xaml.cs` 在 `Init()` 中注册属性面板和选择器，再通过 `IconsHandler.Loading("pack://application:,,,/Snet.Iot.Daq;component/resources/icons.xaml")` 载入业务图标，最后用 `InjectionWpf.Window<MainWindow, MainWindowModel>(true)` 创建窗口并 `Show()`。只测页面时用隔离宿主和模拟 VM，直接启动 Daq 会初始化数据库、读取配置并加载插件。
3. `MainWindowModel.MenuItemsOperate` 用 `WpfUiHandler.CreationControl("地址设置", SymbolRegular.Fluid20, typeof(AddressSettings), true, model)` 建导航项。第 4 参开启多语言，`model` 为 `App.LanguageOperate`。该工厂启用导航缓存。主窗口在 `InitializeComponent()` 后一次性调用 `NavigationViewControls.SelectNavigationViewDefaultItem(this, typeof(view.Console), App.LanguageOperate, "mainGrid")`，容器名称须与 XAML 一致。
4. 先确认页面的 `DataContext` 来源。`PluginSettings` 复用 `GlobalConfigModel.pluginSettings`，`AddressSettings` 在 XAML 创建自身 VM，`SelectAddress` 由 `InjectionWpf.UserControl<…>(true)` 注入。不要再创建第二个 VM 或每次 `Loaded` 都覆盖它。缓存页重入时刷新数据，订阅、计时器和取消令牌按所在视图或服务的生命周期释放。
5. Daq 中 `uis:` 对应下例的 `wpfui:`，`i:` 对应 `b:`，旧 `ui:` 指向 MaterialDesign。按命名空间 URI 识别控件，别按前缀猜。下例均沿用[入口](../SKILL.md)的命名空间声明。

在窗口和需要独立解析资源的视图根上设置 `snet:ResxLocalizationProvider.DefaultAssembly="Snet.Iot.Daq.Core"`、`snet:ResxLocalizationProvider.DefaultDictionary="Language"`。新增键同步维护 Core 的 `Language.resx` 和 `Language.en.resx`。静态标签用 `{snet:Loc 查询}`，运行时提示用 `App.Translate("查询")`。已生成的字符串需在语言变化后重算，可参考 `MainWindow.xaml.cs` 对动态托盘项的处理。图标和主题画刷用 `DynamicResource`，换肤后检查两套主题，见[主题与语言](themes-localization.md)。

## 插件页的选择器、操作按钮和状态灯

`view/PluginSettings.xaml` 使用左侧列表、右侧详情。新页可用 `Grid` 分栏、`wpfui:Card` 分组，列表上方的工具条沿用以下绑定。VM 是 `viewModel/PluginSettingsModel.cs`。

```xml
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition />
        <ColumnDefinition Width="Auto" />
    </Grid.ColumnDefinitions>
    <snet:ComboBoxControl DisplayMemberPath="Key" Hint="{snet:Loc 插件类型}"
        Icon="{DynamicResource Type}" ItemsSource="{Binding ComboBoxItemsSource}"
        SelectedItem="{Binding ComboBoxSelectedItem, Mode=TwoWay}" />
    <snet:ButtonControl Grid.Column="1" Margin="6,0,0,0"
        Command="{Binding UploadPlugin}" Content="{snet:Loc 上传插件}"
        Icon="{DynamicResource Uploading}" />
</Grid>
```

- `ComboBoxItemsSource` 是 `ObservableCollection<ComboBoxModel>`。显示 `Key`，选中的是完整对象，命令读取其 `Value` 得到 `PluginType`。先填充再选中集合中的项。新页面要处理空集或刷新导致的空选择，避免继续用旧插件执行命令。
- `Type` 来自 Daq 的 `resources/icons.xaml`，`Uploading` 来自 Snet.Windows.Core 的 `resources/Icons.xaml`。图标丢失时查键名、来源和加载时间。`ButtonControl` 内部把 `Command` 交给按钮，外层 `Content` 是字符串，不能直接绑定 `Click` 或 `CommandParameter`。
- `AddressSettings.xaml` 的行内修改按钮绑定 `Update`，命令来自当前行的 `AddressModelCore`。若命令只在页面 VM 且必须传行对象，用 `wpfui:Button` 将 `Command` 指向明确的页面祖先的 `DataContext`，`CommandParameter="{Binding}"` 传行。先核实模板内最近的祖先是否真是该页面。
- 设备卡片参考 `view/ConsoleDevice.xaml`。把 `snet:LedGaugeControl` 的 `Color` 绑定到 `LedColor`（`System.Windows.Media.Color`），`IsOn` 绑定到 `DeviceStatusChangLiang`，`IsFlashing` 绑定到 `DeviceStatusFlashing`。停用时同时清除常亮和闪烁，另显示可读的状态文字。颜色、亮度和闪烁单位见[内置控件](controls.md)。

### 让设备卡片在不同尺寸下可操作

参考 `view/ConsoleDevice.xaml` 的标题布局，复用交互行为和资源。下面的尺寸来自 Daq 现有卡片，其他页面优先对齐同级标题。

| 现象 | 实施方法 | 验收 |
| --- | --- | --- |
| 长名称挤掉图谱按钮 | 标题网格用 `Auto / * / Auto` 三列。图标固定，设备名省略并提供完整提示，操作区预留宽度。不要给文字和按钮叠放同一单元格 | 用长英文名、中文名和窄窗确认名称可辨认，入口始终可点 |
| 悬浮时出现一小块生硬的底色 | Daq 标题高 34，图谱按钮宽 40，垂直拉伸，内边距为 0。标题外层取消多余留白，只在图标侧留间距。复合图标按钮使用 `wpfui:Button`、`MaterialDesignFlatSecondaryButton` 与容器相接处的圆角 | 默认、悬浮、按下和禁用各看一次，检查热区贴合标题且不遮住卡片边缘。不要全局关闭键盘焦点提示 |
| 多台设备点开同一台 | 从事件发送者的 `DataContext` 取当前 `ConsoleDeviceModel`，调用 `DeviceGraphWindow.Open(button, model)`。控制台总入口不指定某台设备 | 打开第二台、返回全部、关闭，焦点回到原按钮，重复开关不增加订阅 |
| 换肤或换语言后图标消失 | 先核对资源字典和 `DynamicResource`，图标按钮同时给 `AutomationProperties.Name` 与 `ToolTip` 绑定 `{snet:Loc 通信图谱}`。前景色继承同级标题 | 深浅主题、中文英文、100% 和 150% 缩放分别检查。图标可辨，标题不重叠，键盘可操作 |

## 地址页的查询、行选择和分页

下例组合 `view/AddressSettings.xaml` 的查询和分页、`view/Handler.xaml` 的 Wpf.Ui 表格及 `viewModel/GridViewModel.cs` 的事件命令。两处选型取决于具体能力。

- 普通输入优先 `snet:TextBoxControl`。其内部文本绑定没有显式指定逐键回写。单行 `snet:TextBoxEx.OnPreviewKeyDown` 即使 `MoveFocusOnEnter="False"` 也会处理 Enter。要同时保留清除按钮、即时回写及 Enter 查询，按地址页直接使用 `wpfui:TextBox`。
- 普通表格优先 `snet:DataGrid`，使用 `IList`、`ColumnDefinitions`、`SelectedItems`。这里要求单行 `SelectedItem`、整行选择和可定位的行容器，使用 `wpfui:DataGrid`。两者不能直接互换列定义或命中逻辑。

片段沿用 `AddressSettingsModel` 的成员名。自动列仅用于只有展示字段的示例行，接入实际模型时沿用业务列白名单和双语列头，避免显示命令、内部标识或配置。触发器只负责已有交互的选中与校验，不会自动创建菜单。

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="Auto" />
        <RowDefinition />
        <RowDefinition Height="Auto" />
    </Grid.RowDefinitions>
    <wpfui:TextBox PlaceholderText="{snet:Loc 查询}" ClearButtonEnabled="True"
        Text="{Binding QueryContent, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}">
        <wpfui:TextBox.InputBindings>
            <KeyBinding Key="Enter" Command="{Binding QueryAddress}" />
        </wpfui:TextBox.InputBindings>
    </wpfui:TextBox>
    <wpfui:DataGrid Grid.Row="1" ItemsSource="{Binding AddressConfig}"
        SelectedItem="{Binding AddressConfigSelectedItem, Mode=TwoWay}"
        SelectionMode="Single" SelectionUnit="FullRow" AutoGenerateColumns="True" IsReadOnly="True">
        <b:Interaction.Triggers>
            <b:EventTrigger EventName="PreviewMouseRightButtonDown">
                <snet:EventCommand Command="{Binding DataGrid_PreviewMouseRightButtonDown}" />
            </b:EventTrigger>
            <b:EventTrigger EventName="ContextMenuOpening">
                <snet:EventCommand Command="{Binding DataGrid_ContextMenuOpening}" />
            </b:EventTrigger>
        </b:Interaction.Triggers>
    </wpfui:DataGrid>
    <Grid Grid.Row="2">
        <Grid.Style>
            <Style TargetType="Grid">
                <Style.Triggers>
                    <DataTrigger Binding="{Binding Total}" Value="0">
                        <Setter Property="Visibility" Value="Collapsed" />
                    </DataTrigger>
                </Style.Triggers>
            </Style>
        </Grid.Style>
        <snet:PageBarControl PageSize="{Binding PageSize, Mode=OneWay}"
            Total="{Binding Total, Mode=OneWay}" PageIndex="{Binding PageIndex, Mode=TwoWay}"
            PageIndexChangedCommand="{Binding PageIndexChanged}" />
    </Grid>
</Grid>
```

### 翻页后保留筛选和当前行

1. `AddressSettingsModel` 初始化 `PageIndex = 1`、`PageSize = 200`。查询命令显式加载第 1 页，即使已经在第 1 页也要生效。翻页命令缓存为 `AsyncRelayCommand<int>`，以传入的新页码和当前 `QueryContent` 查询。
2. 复用 `Snet.Iot.Daq.Core/handler/AddressStore.Query<T>`，传共享连接和 `GlobalConfigModel.DbLock`，按筛选后的总数校正页码，以 `Time`、`Index` 倒序稳定分页。用返回的 `actualPage`、`total`、本页集合更新 VM。空结果清空行和选择。该查询是同步调用，返回 `Task.CompletedTask` 不会把数据库工作移出 UI 线程。
3. 26.357.1 的 `PageBarControl.ReFreshPageBar` 在 `Total <= 0` 或 `PageSize <= 0` 时直接返回，可能留下旧按钮。上例隐藏外层容器，保留控件自身样式。默认模板只有页码展示区，没有 `PART_PageSizeTextBox`。若需要可调页大小，另配输入并校验正数。
4. 控件改页大小会重置页码为 1，可能同时触发页码及页大小命令。该版本直接调用命令的 `Execute(newValue)`。不要同时在 setter、事件和命令三处查库。查询、翻页和重载共用请求序号，以筛选词、页码、页大小和数据版本判断重复。取消旧查询或按请求序号丢弃过期结果，在 UI 线程更新集合。
5. 缓存页 `Loaded` 调用 `RefreshCurrentPage()`，先分别保存勾选行的 `Guid` 集合和当前行的 `Guid`，按原筛选重新读取，再只恢复本页仍存在的记录。删除末页最后一条及外部修改后都要验证。只读属性显式 `Mode=OneWay`，把行勾选、当前行和批量操作目标分开。

### 右键点到文字、图标或空白

- `snet:EventCommand` 默认传 `CommandParameter ?? 事件参数`。上例不要额外传行对象，否则 `AsyncRelayCommand<MouseButtonEventArgs>` 拿不到原事件。需要两者时设 `UseEventCommandArgs="True"`，命令参数改为 `Snet.Windows.Core.data.EventCommandArgs`，读取 `EventArgs`、`Parameter` 和 `OriginalSource`。
- 现有表格复用 `GridViewModel`。从 `e.OriginalSource` 用 `handler/ContextMenuHandler.FindAncestor<T>` 查行。图标可走可视树，`Run` 等内容元素要经内容宿主或逻辑树。通过 `ItemsControl.ItemsControlFromItemContainer(row)` 确认所属表，选中 `row.Item` 并聚焦。点表内留白时取消选择并标记已处理，防止对上一行操作。
- `ContextMenuOpening` 再查所属表的选择，覆盖键盘唤起。已有弹出菜单用 `PlacementTarget.DataContext` 找页面状态。新增界面可用选中项工具条或行操作按钮。只在目标区域处理右键，保留编辑框的复制、粘贴与焦点行为。
- 项目树参考 `ProjectSettingsModel` 和 `ProjectDetailsModel`，同步命中节点与 VM 的单选状态，空白清选，操作前校验节点类型。页签监听冒泡的 `SelectionChanged` 时先筛 `OriginalSource` 和选中模型类型，避免内部下拉或表格选择误切设备。

## 参数编辑的确认与取消

Daq 将 `PropertyControl` 注册为单例，设 `ButtonVisibility = Visibility.Visible`，以 `GlobalConfigModel.param.SetBasics(副本)`、`DialogHost.Show`、确认后 `GetBasics()` 编辑。见 `PluginSettingsModel` 的自动组包修改。共享控件不能同时挂载或被第二次编辑覆盖，直接修改原对象也会使取消失效。

新入口可由同一窗口的[对话框队列](drag-dialogs.md)协调。以下方法放在 WPF 层，引用 `System.Windows`、`Snet.Iot.Daq.Core.data`、`Snet.Windows.Controls.property`、`Snet.Windows.Core.handler`。传入已加载视图作为 `owner`，调用方仅在返回非空且校验通过时走既有保存逻辑。

```csharp
static async Task<AddressAutoPackModel?> EditPackAsync(
    DependencyObject owner, AddressAutoPackModel current, CancellationToken token)
{
    var draft = new AddressAutoPackModel
    {
        MaxByteLength = current.MaxByteLength,
        Format = current.Format,
        IsStringReverseByteWord = current.IsStringReverseByteWord
    };
    var result = await DialogHandler.ShowAsync(() => new PropertyControl
    {
        BasicsData = draft,
        ButtonVisibility = Visibility.Visible
    }, owner, token);
    return result is true ? draft : null;
}
```

该模型只有值类型字段对应的属性。复杂模型还要复制可变子对象。模板确认和取消返回布尔值，宿主关闭可能返回空，令牌可取消排队。不要在同一宿主混用直接显示和排队显示，也不要新建同名宿主。

## 最小回归

- 隔离配置和数据，在 Daq 根目录运行 `dotnet test tests/Snet.Iot.Daq.Tests.csproj --filter FullyQualifiedName~WpfReviewTests`。其中 `RightClick_SelectsRowFromInlineAndClearsOnBackground` 用 STA 和隐藏的 `HwndSource` 生成真实行容器，再以模拟事件调用 VM。它未覆盖新页面 XAML 接线、可见菜单或鼠标实操。
- 加载实际目标视图，检查绑定错误、图标、深浅主题和中英文。连续键入后不失焦直接 Enter，验证末字符进入查询。依次检查翻页、无匹配、恢复筛选、末页删除、切页返回后的勾选与焦点。
- 对比右键另一行文字、图标、空白、编辑框和键盘菜单的目标。取消编辑后重开检查原值，确认后检查保存及失败回滚。反复导航、隐藏到托盘再恢复，检查重复订阅和重复弹窗。验收记录分开列出静态核对、STA 测试、桌面实操及未验证的设备通信。
