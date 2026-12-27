# Debug 调试页的控件、参数与表格

下文路径相对 [Debug](https://github.com/shunnet/Debug/tree/main/Snet.Iot.Debug) 的 `Snet.Iot.Debug/`。控件名称和公开属性见[内置控件](controls.md)和[属性编辑器](property-grid.md)。复用前先查目标项目实际引用的包和资源字典。

按症状定位 · [按钮和图标](#按钮能点却没有悬浮效果或点击后没有操作名) · [属性和校验](#参数重复没有生效或密码变成明文) · [SOE 列](#soe-有数据才报错或标志列只露出半个复选框) · [主题和语言](#换肤窄窗口与双语验收)

## 先找同类页面

| 需求 | 先看哪里 | 关键约定 |
| --- | --- | --- |
| 接入一个采集客户端 | `view/Daq.xaml`、`viewModel/DaqModel.cs` | OPC DA HTTP 客户端沿用 DAQ 模板。共用读写和订阅交互时，只补菜单、驱动配置和资源 |
| 提供监听服务 | `view/DaHttpService.xaml`、`DaHttpService.xaml.cs` | 只设参数和信息两页。启动成功才进入信息页并锁定配置，失败保留参数页。左下角指示灯提供状态提示 |
| 多协议工具 | `view/iec/IecWorkspace.xaml`、`Iec60870View.xaml` | 共享协议选择和操作条。61850 在连接状态中编辑，101/103/104 使用参数面板。相同参数只保留一个编辑入口 |

## 按钮能点却没有悬浮效果，或点击后没有操作名

以下为 IEC 工作区的三个独立片段，沿用[技能入口](../SKILL.md)的前缀，另声明 `xmlns:local="clr-namespace:Snet.Iot.Debug.view.iec"`。在视图资源合并 `/Snet.Iot.Debug;component/view/ProtocolControls.xaml`。下文的样式键、`IecControls` 和 `ProtocolTabStrip` 均由 Debug 定义。

```xml
<snet:ComboBoxControl Width="190" Icon="{DynamicResource Communication}"
    ItemsSource="{x:Static local:IecWorkspaceModel.Protocols}"
    SelectedItem="{Binding SelectedProtocol}" />

<snet:ButtonControl Style="{StaticResource IecHeaderAction}"
    Command="{Binding RunCommand}" local:IecControls.CommandParameter="Status"
    Content="{snet:Loc IecRefresh}" Icon="{DynamicResource Update}" />

<snet:LedGaugeControl Style="{StaticResource ProtocolStatusLight}"
    IsFlashing="{Binding IsConnected, Mode=OneWay}"
    ToolTip="{Binding ConnectionText}" AutomationProperties.Name="{Binding ConnectionText}" />
```

- **图标不见了**。三个常用包装控件 `ButtonControl`、`TextBoxControl`、`ComboBoxControl` 的 `Icon` 接收 `ImageSource`。`Communication` 在 Debug 的 `resources/icons.xaml`，`Update` 在 Snet.Windows.Core 的 `resources/Icons.xaml`。标题样式 `IconLabel` 则把 `Tag` 传给 Material Design 的 `PackIcon.Kind`。两类键不能混用。
- **按钮无悬浮或按下状态**。沿 `IecHeaderAction` → `IecControls.InnerButtonStyle` → `PageAction` 检查内部按钮的样式。真正接收指针的按钮沿用 `MaterialDesignFlatSecondaryButton`。单改包装控件的背景无法恢复模板状态。`view/iec/IecControls.cs` 同时把字符串参数转发给内部按钮，依赖当前控件结构。新项目无此适配器时，普通操作绑定独立命令，需要复合内容或传参时用 `wpfui:Button`。
- **采集客户端的对照点**。在 `view/Daq.xaml` 找 `On`、`Off` 命令对应的内部按钮。两者共用 `MaterialDesignFlatSecondaryButton`、高度 30、零内边距，只有最右侧 `Off` 的右上角为 5。新页面沿用 Snet 包装控件和上面的样式转发方法，分别检查移入、按下、禁用、移出，不复制旧页面的整套按钮模板。
- **文字偏低或边缘漏底色**。IEC 标题栏用最小高度 32、`* / Auto` 两列，标题和操作行均垂直居中。DA HTTP 已有卡片右侧需贴边，其标题内边距为 `7,0,0,0`，`ServiceHeaderAction` 用自动高度和垂直拉伸，仅最右按钮设置 Material Design 的 `ButtonAssist.CornerRadius="0,5,0,0"`。用窗口坐标比较标题和图标的垂直中心，再检查悬浮热区是否贴齐卡片顶边与右边。底部日志操作保留上下留白。

以下是 `ProtocolControls.xaml` 的标题按钮样式。这里将该文件的 `iec:` 前缀统一写为上面的 `local:`。在已有资源作用域直接使用 `IecHeaderAction`。只有维护字典时才修改定义，同时保留默认样式与 `PageAction`。

```xml
<Style x:Key="IecHeaderAction" TargetType="snet:ButtonControl"
       BasedOn="{StaticResource {x:Type snet:ButtonControl}}">
    <Setter Property="MinWidth" Value="74" />
    <Setter Property="Height" Value="30" />
    <Setter Property="Margin" Value="0" />
    <Setter Property="CornerRadius" Value="0" />
    <Setter Property="local:IecControls.InnerButtonStyle" Value="{DynamicResource PageAction}" />
</Style>
```

## 参数重复、没有生效或密码变成明文

以 `DaHttpService.xaml` 为例。把模板放入视图资源，属性面板放入参数页。模板收到的是字段值，直接绑定当前值。

```xml
<DataTemplate x:Key="OpcServerNameTemplate">
    <snet:TextBoxEx IsReadOnly="True" Text="{Binding Mode=OneWay}" />
</DataTemplate>

<snet:PropertyControl x:Name="ParametersPanel"
    BasicsData="{Binding Settings, Mode=OneWay}" IsEnabled="{Binding CanConfigure}" />
```

`DaHttpService.xaml.cs` 在 `InitializeComponent()` 之后、设置 `DataContext` 之前配置。对应类型分别来自 `Snet.Opc.da.http.service`、`Snet.Core.communication.net.http.service` 和 `Snet.Opc.da.client`。

```csharp
ParametersPanel.ConfigureEditors(editors =>
{
    editors.AutoUpdateText = true;
    editors.Nested(nameof(OpcDaHttpServiceData.Basics.HttpService), http =>
    {
        http.StringLines(nameof(HttpServiceData.Basics.AllowedOrigins), 60);
        http.ReadOnlyLines<HttpServiceData.AbsolutePathsModel>(
            nameof(HttpServiceData.Basics.AbsolutePaths), 104,
            route => $"{route.Method} {route.Path}");
    });
    editors.Nested(nameof(OpcDaHttpServiceData.Basics.OpcDa), da =>
    {
        da.Template(nameof(OpcDaClientData.Basics.SName), "OpcServerNameTemplate");
        da.Password(nameof(OpcDaClientData.Basics.Password));
    });
});
```

1. **先查对象身份**。`BasicsData` 的 `OneWay` 负责传入对象引用。可编辑行各自回写该对象的属性。`DaHttpServiceModel` 用同一个 `Settings` 构造服务。测试时在编辑器里修改端口和允许来源，不切走焦点就点启动，核对 VM、监听端点与实际响应。
2. **按对象分组**。`Nested` 的子标题取父属性本地化显示名并跨两列，子工厂按当前层级的 CLR 名匹配。继承字段保留在同一对象内。可将 `TypeDescriptor.GetProperties(obj)` 里 `IsBrowsable` 的字段与该组生成行逐一比对，查漏项和重复项。
3. **合并编辑器规则**。再次调用 `ConfigureEditors` 会替换工厂。普通连接页可直接沿用 `view/ConnectionEditors.cs` 的 `ConnectionEditors.MaskPasswords` 附加属性。已有自定义工厂时，把密码规则并入同一次配置。验证遮蔽、禁止明文切换、输入回写与相邻用户名框的高度。遮蔽只控制显示，日志与导出仍需单独排除凭据。
4. **检查输入链路**。IEC 的 `StatusControlFactory` 为可写属性生成带图标的 `TextBoxControl`，用 `property.CreateBinding(UpdateSourceTrigger.PropertyChanged)` 并启用 `NotifyOnValidationError`。还要检查 `ProtocolControls.xaml` 的 `IecControls.UpdateTextOnChange`，它负责内部输入框到外层 `Text` 的即时提交。两层都生效，当前焦点内的非法端口才能及时触发 `Validation.Error`。更换协议时清理已移除编辑器的错误，保留仍可见输入的错误。
5. **只读值颜色或布尔样式异常**。参考 `StatusControlFactory.CreateDefaultControl` 用 `SetResourceReference` 将只读文本的本地前景值指向 `TextFillColorPrimaryBrush`。在 `CreateBoolControl` 中保留工厂的只读呈现，仅给可编辑复选框应用 `MaterialDesignSecondaryCheckBox`。该工厂通过 `FindName("propertyGrid")` 接入，升级库后核对内部名称。常规字段优先用公开的 `ConfigureEditors`。
6. **底部字段不可达**。让属性面板所在的星号行获得有限高度，或用 `MaxHeight`。IEC 的 `StatusGrid` 使用内部滚动，DA HTTP 的多个分组由外层统一滚动，外层使用 `VerticalScrollBarVisibility="Auto"` 和 Material Design 的 `ScrollViewerAssist.IsAutoHideEnabled="False"`。先确定滚动归属，避免再包同向滚动层。缩短可用高度，验证负责滚动的视口 `ScrollableHeight > 0`，移开鼠标仍可见滚动条，滚到底后最后一个编辑器可点击。

下面从 `StatusControlFactory.CreateDefaultControl` 提取可写文本行。`PropertyItem` 在 `Snet.Windows.Controls.property.wpf`，`TextBoxControl` 在 `Snet.Windows.Controls.textbox`。传入图标资源键，例如主机用 `Address`，端口用 `Port`。仅用于有文本编辑语义的可写属性，密码、枚举和只读行仍走各自的编辑器。

```csharp
/// <summary>在输入时提交当前值，使参数面板能收到行校验错误。</summary>
private static TextBoxControl CreateInput(PropertyItem property, string icon)
{
    var editor = new TextBoxControl { Margin = new System.Windows.Thickness(0), ClearButtonEnabled = false };
    editor.SetResourceReference(TextBoxControl.IconProperty, icon);
    var binding = property.CreateBinding(System.Windows.Data.UpdateSourceTrigger.PropertyChanged);
    binding.NotifyOnValidationError = true;
    editor.SetBinding(TextBoxControl.TextProperty, binding);
    return editor;
}
```

## SOE 有数据才报错，或标志列只露出半个复选框

`view/iec/Iec60870EventRow.cs` 的 `Negative`、`Test` 是仅有 getter 的 `bool?`。`DataGridCheckBoxColumn` 的默认双向回写会与只读属性冲突。即使整表只读，也给展示列显式设置 `Mode=OneWay`。下例节选自 `Iec60870View.xaml`，保留图文列头和 WPF 列模板，因此使用 `wpfui:DataGrid`。普通 `snet:DataGrid` 使用另一套 `ColumnDefinitions` API。

```xml
<wpfui:DataGrid ItemsSource="{Binding IecSoe}" IsReadOnly="True"
    AutoGenerateColumns="False" HorizontalScrollBarVisibility="Auto">
    <wpfui:DataGrid.Columns>
        <DataGridCheckBoxColumn Binding="{Binding Negative, Mode=OneWay}" Width="Auto">
            <DataGridCheckBoxColumn.Header>
                <ContentControl Content="N" Style="{StaticResource IconLabel}" Tag="Details" />
            </DataGridCheckBoxColumn.Header>
        </DataGridCheckBoxColumn>
        <DataGridTextColumn Binding="{Binding Value}" Width="*" MinWidth="140"
            ElementStyle="{StaticResource WrappedTableText}">
            <DataGridTextColumn.Header>
                <ContentControl Content="{snet:Loc IecValue}" Style="{StaticResource IconLabel}" Tag="Database" />
            </DataGridTextColumn.Header>
        </DataGridTextColumn>
    </wpfui:DataGrid.Columns>
</wpfui:DataGrid>
```

`ProtocolControls.xaml` 为此类表格设最小列宽 80、行高 `NaN` 和最小行高 30。`TableCells.xaml` 的 `WrappedTableText` 允许长值换行。回归要生成一行 SOE，调用 `ScrollIntoView(row, column)` 并等布局完成，再测 OA、N、T 的表头和单元格自然宽度。空表或尚未生成单元格的虚拟列无法揭示问题。

## 换肤、窄窗口与双语验收

- **页签**。用 `wpfui:TabView` 配合 `ProtocolTabs`，水平标题面板只排一行，选中仅显示底部 `SelectionMark`，画刷取 `SystemAccentColorBrush`。保留 `PART_SelectedContentHost`。`view/iec/ProtocolTabStrip.cs` 在加载和卸载时成对处理订阅。在加载、自身选中项变化、视口或内容宽度变化时定位标题，忽略内部表格的冒泡选择事件，允许用户自由滚动。
- **语言**。Debug 根视图设置 `snet:ResxLocalizationProvider.DefaultAssembly="Snet.Iot.Debug"` 与 `DefaultDictionary="Language"`，同步维护 `Language.resx` 和 `Language.en.resx` 的键及占位符。设备和工具入口沿用 `[ ]`。界面文字用 `{snet:Loc …}`，协议名和命令值保持稳定。参考 `IecWorkspaceModel.OnLanguageChanged` 在 UI 线程刷新标题、结果、状态和属性描述，保留输入和原始报文。
- **验证**。参考 Debug 仓库 `Snet.Iot.Debug.Tests/NavigationLoadedTests.cs` 的 `VerifyProtocolPages`。在 STA 窗口中切到最后一个页签、缩窄到 640 DIP、换肤、用方向键切换再切回语言。核对选中标记、内容、焦点、输入值、按钮实际模板和状态灯。悬浮热区仍需用真实指针检查。
