## 🔧 第六章：PropertyControl 属性编辑器

### 默认数组编辑器

WpfMUI 当前源码晚于 `26.357.1`。`PropertyControl` 已能为 `string[]`、`List<string>`、布尔、枚举、数值、日期时间、Guid、TimeSpan 和相应可空值的一维数组创建内置多行编辑器，默认高度 60。优先使用内置工厂，只有需要单独配置高度等选项时才对字符串集合注册 `StringLines`。多维数组、交错数组和任意 `List<T>` 不享有同样的自动转换。

每行一个值，去掉首尾空白和空行。`bool?[]` 支持 true、false、1、0，单独一行 `null` 占一个缺值位置。字符数组可用 `\u0020` 表示空格。一行格式错误时拒绝整次回写。校验覆盖失焦前按 Enter、隐藏页签错误、空集合和初始 null。使用 `Snet.Windows.Test` 的三组数组样本检查切换后编辑值仍保留，并测试属性对话框和向导。

### 基础用法

```xml
<snet:PropertyControl BasicsData="{Binding SettingsObject}" />
```

### 自定义分组与字段编辑器

`PropertyControl` 的基础分组标题依次取 `SectionTitle`、`HeadText`、本地化“基础数据”（前一项为 null 才回退）。显式分类使用分类标题。`ConfigureEditors(Action<PropertyPanelEditors>)` 每次创建并应用新工厂，同时刷新属性行。用 `nameof(...)` 指定当前对象层级的 CLR 属性名。

- `Nested(name, configure)` 生成内置 `PropertyControl` 子面板，标题跟随父属性的本地化显示名，子面板使用独立的字段配置。
- `Template(name, resourceKey)` 用资源字典中的 `DataTemplate` 单向显示属性值，模板的数据上下文为属性值。
- `Password(name)` 使用主题密码框编辑字符串，关闭明文显示。
- `StringLines(name, height)` 逐行编辑 `List<string>` 或 `string[]`，回写时保留集合类型并移除首尾空白和空行。`ReadOnlyLines<T>(name, height, format)` 单向显示格式化的集合内容。多行编辑器为内置 `TextBoxEx`。
- `AutoUpdateText` 默认关闭，启用后普通文本随输入更新数据源，嵌套面板继承父配置，子回调可覆盖。未注册编辑器的字段使用基础工厂。

Debug 的 OPC DA HTTP 服务端属性面板以 `Nested` 编辑 HTTP 与 OPC DA 配置，使用只读行展示路由、逐行编辑允许的 Origin、遮蔽密码，并用资源模板单行显示服务名称。IEC 状态面板展示只读快照。用星号高度 Grid 行或 `MaxHeight` 限制面板高度，默认网格模板会在内容溢出时显示竖向滚动条，指针移开也会保留。

### 配置对象

```csharp
using Snet.Windows.Controls.property.core.DataAnnotations;  // 注解所在命名空间（非 property.wpf）
using System.Windows.Media;   // Color / Colors

// 属性对象
public class DeviceSettings
{
    [DisplayName("设备名称")]
    [Category("基本信息")]
    public string DeviceName { get; set; } = "PLC-001";

    [DisplayName("IP 地址")]
    [Category("连接")]
    public string IpAddress { get; set; } = "192.168.0.1";

    [DisplayName("端口")]
    [Category("连接")]
    [Slidable(0, 65535)]
    public int Port { get; set; } = 6688;

    [DisplayName("颜色")]
    [Category("外观")]
    public Color IndicatorColor { get; set; } = Colors.Green;

    [DisplayName("启用日志")]
    [Category("高级")]
    public bool EnableLog { get; set; } = true;

    [DisplayName("协议类型")]
    [Category("连接")]
    [ItemsSourceProperty("ProtocolTypes")]   // ⚠️ 实参是"属性名"字符串，不是 Type！
    public string ProtocolType { get; set; }
    public string[] ProtocolTypes => new[] { "Modbus", "Siemens", "OPC UA" };  // 数据源属性

    [DisplayName("固件文件")]
    [Category("高级")]
    [InputFilePath("hex", "Firmware Files|*.hex;*.bin")]  // 第 1 参 = 默认扩展名（无过滤器的简写 [InputFilePath("hex")]）
    public string FirmwarePath { get; set; }

    [Browsable(false)]
    public string InternalId { get; set; } // 不会在界面中显示
}
```

### PropertyGrid 注解一览

| Attribute | 用途 |
|:---|:---|
| `[DisplayName]` | 显示名称 |
| `[Category]` | 分类分组 |
| `[Description]` | 提示描述 |
| `[Browsable(false)]` | 隐藏属性 |
| `[ReadOnly(true)]` | 只读属性 |
| `[Editable(false)]` | 不可编辑 |
| `[Slidable(min, max[, smallChange, largeChange])]` | 滑块控件 |
| `[Spinnable(smallChange, largeChange, minimum, maximum)]` | 数字微调控件（**4 参构造**，如 `[Spinnable(1, 1, 0, 65535)]`；无 3 参构造） |
| `[SelectorStyle(ComboBox)]` | 下拉选择样式 |
| `[ItemsSourceProperty("属性名")]` | 数据源（**字符串属性名**，非 Type；属性返回 `IEnumerable`） |
| `[InputFilePath("默认扩展名")]` | 文件输入选择器（单参=默认扩展名；两参=扩展名+过滤器） |
| `[OutputFilePath("默认扩展名")]` | 文件输出选择器 |
| `[DirectoryPath]` | 目录选择器 |
| `[FontFamilySelector]` | 字体选择器 |
| `[Width(width)]` | 宽度（单参：宽度值） |
| `[Height(height, minHeight?, maxHeight?)]` | 高度（首参=高度值，后两参可选限制） |
| `[FormatString("{0:F2}")]` | 格式化字符串 |
| `[Progress]` | 进度条显示 |
| `[CheckableItems]` | 可勾选列表 |
| `[EnableByRadioButton]` | 单选框条件启用 |
| `[VisibleBy("OtherProperty")]` | 条件可见 |
| `[EnableBy("OtherProperty")]` | 条件启用 |
| `[SortIndex(n)]` | 排序 |
| `[HeaderPlacement(Left)]` | 标题位置 |
| `[IndentationLevel(n)]` | 缩进层级 |

---

### 6.2 property/wpf 内置子控件全览（20+ 个）

> **来源与命名空间：** 以下控件位于 `Snet.Windows.Controls.property.wpf`（PropertyControl 属性编辑器的内部控件集），`snet:` 前缀（`https://snet.cn`）可直接使用，也可在 XAML 中**独立使用**。⚠️ 其中 `snet:DataGrid`、`snet:PropertyGrid` 与 `System.Windows.Controls` 中的同名类型**不是同一个类**，注意区分。

#### ① 独立使用前：先合并样式字典

`PropertyControl` 在内部已自动合并全部子控件样式；**脱离 PropertyControl 单独使用子控件时，必须先手动合并对应 Generic.xaml 字典**，否则控件无模板渲染（显示空白）：

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/ColorPicker/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/FilePicker/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/RadioButtonList/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/SpinControl/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/HeaderedEntrySlider/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/CheckMark/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/DockPanelSplitter/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/PopupBox/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/TextBlockEx/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/PropertyGrid/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/TreeListBox/Generic.xaml" />
    <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/DataGrid/Generic.xaml" />
</ResourceDictionary.MergedDictionaries>
```

#### ② 选择 / 输入类

**ColorPicker — 颜色选择器**（继承 ComboBox，下拉展开色板 / HSV / 光谱）

```xml
<snet:ColorPicker SelectedColor="{Binding LedColor}" />
```

| 属性 | 类型 | 说明 |
|:---|:---|:---|
| `SelectedColor` | `Color?` | 当前选中颜色（双向绑定） |

**FilePicker — 文件选择框**

```xml
<snet:FilePicker
    FilePath="{Binding ConfigPath}"
    Filter="JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*"
    DefaultExtension="json"
    Multiselect="False"
    UseOpenDialog="True" />
```

| 属性 | 说明 |
|:---|:---|
| `FilePath` | 文件路径（双向绑定） |
| `Filter` | 文件对话框过滤器串（WPF 格式 `名称\|*.ext\|...`） |
| `DefaultExtension` | 默认扩展名 |
| `Multiselect` | 是否多选 |
| `UseOpenDialog` | `true`=打开对话框 / `false`=保存对话框 |
| `IsInputEnabled` | 是否允许手动输入路径 |
| `BasePath` | 相对路径基准目录 |
| `BrowseButtonContent` / `ExploreButtonContent` / `OpenButtonContent` 等 | 按钮内容/提示自定义 |

**DirectoryPicker — 目录选择框**

```xml
<snet:DirectoryPicker Directory="{Binding ExportDir}" />
```

关键属性：`Directory`（双向绑定）、`BrowseButtonContent` / `ExploreButtonContent`。

**RadioButtonList — 枚举单选列表**

```xml
<snet:RadioButtonList
    EnumType="{x:Type local:DeviceType}"
    Value="{Binding DeviceTypeValue}"
    Orientation="Horizontal"
    ItemMargin="4" />
```

| 属性 | 说明 |
|:---|:---|
| `EnumType` | 枚举类型 |
| `Value` | 当前选中值（object，双向绑定） |
| `Orientation` / `ItemMargin` / `ItemPadding` | 布局 |
| `DescriptionConverter` | 显示文本转换器（如 `EnumDescriptionConverter`） |

**FormattingTextBox — 格式化输入框**

```xml
<snet:FormattingTextBox Value="{Binding DoubleValue}" StringFormat="0.###" />
```

关键属性：`Value`（object，双向绑定）、`StringFormat`、`FormatProvider`。

**SpinControl — 上下微调控件**（数字 / 时间）

```xml
<snet:SpinControl
    Value="{Binding Port}"
    Minimum="0" Maximum="65535"
    SmallChange="1" LargeChange="10"
    RepeatInterval="100" />
```

| 属性 | 说明 |
|:---|:---|
| `Value` / `Minimum` / `Maximum` | 值 / 范围（object） |
| `SmallChange` / `LargeChange` | 步进 / 大步进 |
| `RepeatInterval` | 按住时重复间隔（毫秒） |
| `SpinButtonWidth` | 按钮宽度 |
| `Culture` | 数字格式化区域 |

**HeaderedEntrySlider — 标题 + 数值框 + 滑块**

```xml
<snet:HeaderedEntrySlider
    Header="采样间隔"
    Value="{Binding Interval}"
    Minimum="100" Maximum="10000"
    SmallChange="100" LargeChange="1000"
    EntryStringFormat="{}{0:F0}" />
```

关键属性：`Header`、`Value`、`Minimum` / `Maximum`、`SmallChange` / `LargeChange`、`HeaderWidth` / `EntryWidth`（GridLength）、`EntryStringFormat`、`EntryContentAlignment`。

**SliderEx** — `Slider` 的直接子类（默认样式滑块，无新增属性），用于需要 Slider 默认样式的场景。

**TextBoxEx — 文本框增强**

```xml
<snet:TextBoxEx
    Text="{Binding Code}"
    SelectAllOnFocus="True"
    MoveFocusOnEnter="True"
    UpdateBindingOnEnter="True" />
```

| 属性 | 说明 |
|:---|:---|
| `SelectAllOnFocus` | 获得焦点时全选 |
| `ScrollToHomeOnFocus` | 获得焦点时滚动到开头 |
| `MoveFocusOnEnter` | 回车移动焦点 |
| `UpdateBindingOnEnter` | 回车时提交绑定 |

**TextBlockEx** — `TextBlock` 的直接子类（默认样式，无新增属性）。

**EditableTextBlock — 可编辑文本块**（TextBlock + 编辑态切换）

```xml
<snet:EditableTextBlock Text="双击可编辑" IsEditing="{Binding IsEditing}" />
```

关键属性：`IsEditing`（是否编辑态）、`HorizontalContentAlignment` / `VerticalContentAlignment`。

**CheckMark — 对勾标记**

```xml
<snet:CheckMark IsChecked="True" />
```

关键属性：`IsChecked`（bool）。

**EnumMenuItem — 枚举菜单项**（继承 MenuItem）

```xml
<snet:EnumMenuItem Header="设备级别" SelectedValue="{Binding Level}" />
```

关键属性：`SelectedValue`（object，双向绑定）。

#### ③ 容器 / 布局类

**DockPanelSplitter — 分隔条**（DockPanel 子项之间拖动调宽）

```xml
<DockPanel>
    <snet:DockPanelSplitter DockPanel.Dock="Right" Thickness="4" />
    <Border>…</Border>
</DockPanel>
```

关键属性：`Thickness`（分隔条厚度）、`IsHorizontal`、`ProportionalResize`（按比例缩放两侧）。

**StackPanelEx — 限高 StackPanel**（超出 `VisibleChildrenCount` 的子项自动 Collapsed）

```xml
<snet:StackPanelEx VisibleChildrenCount="5">
    <!-- 第 6 项起自动隐藏 -->
</snet:StackPanelEx>
```

**PopupBox — 弹出模板下拉**（继承 ComboBox，下拉显示自定义 DataTemplate）

```xml
<snet:PopupBox>
    <snet:PopupBox.PopupTemplate>
        <DataTemplate>
            <StackPanel>
                <snet:TextBlockEx Text="自定义弹层内容" />
                <snet:ButtonControl Content="确定" />
            </StackPanel>
        </DataTemplate>
    </snet:PopupBox.PopupTemplate>
</snet:PopupBox>
```

**LinkBlock — 超链接文本**（点击用系统浏览器打开）

```xml
<snet:LinkBlock Text="访问官网" NavigateUri="https://shunnet.top" />
```

**PropertyGrid — 属性网格（独立使用版，模板内置滚动）**

```xml
<snet:PropertyGrid SelectedObject="{Binding SettingsObject}" ShowReadOnlyProperties="True" />
```

| 属性 | 说明 |
|:---|:---|
| `SelectedObject` / `SelectedObjects` | 编辑对象（单个 / 多个） |
| `ShowReadOnlyProperties` | 是否显示只读属性 |
| `EnumAsRadioButtonsLimit` | 枚举项数 ≤ 该值时用单选按钮显示 |
| `LabelWidthSharing` / `EnableLabelWidthResizing` | 标签列宽共享 / 可拖拽调整 |
| `TabVisibility` / `TabStripPlacement` | 分类页签显示与位置 |
| `CategoryControlType` / `CategoryHeaderTemplate` | 分类样式 |
| `ShowDescriptionIcons` / `DescriptionIcon` | 描述图标 |
| `Indentation` / `VerticalPropertySpacing` | 缩进 / 行距 |

> 日常使用推荐 `snet:PropertyControl` 包装（含标题栏/滚动/按钮，见 §6.1）；需要裸网格时用 `snet:PropertyGrid`。

**DataGrid（property/wpf 内置版）** — ⚠️ 与 `System.Windows.Controls.DataGrid` **完全不同的另一个表格控件**（命名空间 `Snet.Windows.Controls.property.wpf`，PropertyControl 内部表格），`ItemsSource` 类型为 `IList`：

```xml
<snet:DataGrid
    ItemsSource="{Binding Rows}"
    AutoGenerateColumns="True"
    CanInsert="True" CanDelete="True" />
```

| 属性 | 说明 |
|:---|:---|
| `ItemsSource` | `IList`（非 IEnumerable） |
| `AutoGenerateColumns` / `ColumnDefinitions` | 自动/手动列定义 |
| `AutoInsert` / `CreateItem` | 自动插入新行 / 行工厂 |
| `CanInsert` / `CanDelete` / `CanCopy` / `CanCut` / `CanPaste` / `CanClear` | 编辑能力开关 |
| `IsAutoFillEnabled` / `AutoFillCell` | 拖拽自动填充 |
| `ClipboardSeparator` | 剪贴板分隔符 |
| `CurrentCell` / `CustomSort` / `InputDirection` | 当前单元格 / 排序 / 输入方向 |
| `RowHeadersSource` / `ColumnHeadersSource` / `GridLineBrush` / `HeaderBorderBrush` | 表头/网格线外观 |
| `Operator` | `IDataGridOperator` 数据操作器 |

**TreeListBox — 树形列表**（支持拖拽、多选、展开路径绑定）

```xml
<snet:TreeListBox
    HierarchySource="{Binding Tree}"
    ChildrenPath="Children"
    IsExpandedPath="IsExpanded" />
```

关键属性：`HierarchySource`（根集合）、`ChildrenPath`（子节点属性名）、`IsExpandedPath` / `IsSelectedPath`、`Indentation`。

#### ④ 对话框

**PropertyDialog — 属性编辑对话框**（窗口内嵌 PropertyGrid + OK/Apply/Cancel）

```csharp
using Snet.Windows.Controls.property.wpf;

var dialog = new PropertyDialog { Owner = Application.Current.MainWindow };
dialog.DataContext = new MySettings();   // 任意对象，属性注解（§6.1）驱动编辑
dialog.ShowDialog();
```

**WizardDialog — 向导对话框**（上一步/下一步/完成）

```csharp
var wizard = new WizardDialog { Owner = Application.Current.MainWindow };
wizard.Pages = new List<object> { new Step1ViewModel(), new Step2ViewModel() };
wizard.ShowDialog();
```

关键属性：`Pages`（`List<object>`，每页一个对象，页签由对象驱动）、`CurrentPage`（当前页索引）。

#### ⑤ 数据 / 工具类

**ItemsBag — 动态属性包**（把多个对象的同名属性合并到一个可编辑对象，用于 PropertyGrid 批量编辑）

```csharp
using Snet.Windows.Controls.property.wpf;

var bag = new ItemsBag(new object[] { objA, objB });
PropertyControl.BasicsData = bag;        // 或 PropertyGrid.SelectedObject = bag
bag.Dispose();                            // 用完释放
```

**配套数据模型**（`Snet.Windows.Controls.data`）：

| 模型 | 用途 |
|:---|:---|
| `ComboBoxModel`（Key/Value） | 下拉框键值项（`DisplayMemberPath="Key"`） |
| `EditModel`（Name/Description/Color） | 日志标签着色模型（正则标签→颜色） |
| `ItemsControlModel`（Key/…） | 勾选列表项（配合 `ItemsControlHandler.GetCheckedItem/SetCheckedItem`） |
| `TabControlModel` | 页签模型 |

**配套 handler 工具类**（`Snet.Windows.Controls.handler`）：

| 类 | 用途 |
|:---|:---|
| `Win32Handler.Select` | 原生文件/目录选择对话框（§18） |
| `WpfUiHandler.CreationControl` | NavigationView 导航项创建（§14） |
| `EditBindingHandler.EditText` | TextEditor 双向绑定附加属性（§28） |
| `EditHandler` | TextEditor 关键词着色（`SetKeywords`）+ 代码补全（`Complete`）+ 主题（`SetTheme`） |
| `ItemsControlHandler` | `GetCheckedItem` / `SetCheckedItem` 勾选扩展 |
| `UiMessageHandler` | 消息队列显示（`StartAsync(intervalMs = 200, maxLength = 10000, maxBatchCount = 1000, CancellationToken)`——v26.250 起默认间隔 100→**200** 且新增取消令牌参数；`ShowAsync` / `ClearAsync`） |
| `SettingsHandler` | `AutoStart`（开机自启）/ `IsRunAsAdmin` / `RestartAsAdmin` / `CreateDesktopShortcut` / `DeleteDesktopShortcut` |

---
