## 🎛️ 第五章：内置控件

> 本章覆盖可直接使用的**顶层内置控件**（ButtonControl / ComboBoxControl / TextBoxControl / LedGaugeControl / PageBarControl / TextEditorControl）；PropertyControl 属性编辑器见第六章；property/wpf 子控件全览（ColorPicker / FilePicker / 内置 DataGrid / TreeListBox 等 20+）见 **§6.2**。

### ButtonControl — 图标按钮

```xml
<snet:ButtonControl
    Margin="10"
    HorizontalAlignment="Center"
    Command="{Binding SaveCommand}"
    Content="{snet:Loc Save}"
    Icon="{DynamicResource Save}" />
```

| 属性 | 类型 | 默认值 | 说明 |
|:---|:---|:---|:---|
| `Content` | `string` | — | 按钮文本 |
| `Icon` | `ImageSource` | `null` | 图标 |
| `Command` | `ICommand` | `null` | 绑定命令 |
| `CornerRadius` | `CornerRadius` | `new CornerRadius(5)`（v26.250 起由 8 调为 5） | 圆角 |

### ComboBoxControl — 下拉选择框

```xml
<snet:ComboBoxControl
    Width="200"
    DisplayMemberPath="Key"
    Hint="请选择..."
    Icon="{DynamicResource ScanCode}"
    ItemsSource="{Binding DeviceList}"
    SelectedItem="{Binding SelectedDevice}" />
```

| 属性 | 类型 | 默认值 | 说明 |
|:---|:---|:---|:---|
| `Hint` | `object` | — | 占位提示文本 |
| `ItemsSource` | `IEnumerable` | `null` | 数据源 |
| `SelectedItem` | `object` | `null` | 选中项（双向绑定） |
| `DisplayMemberPath` | `string` | — | 显示路径 |
| `Icon` | `ImageSource` | `null` | 图标 |

### TextBoxControl — 文本输入框

```xml
<snet:TextBoxControl
    Width="200"
    Hint="请输入名称"
    ClearButtonEnabled="True"
    Icon="{DynamicResource Scan}"
    Text="{Binding SearchText}" />
```

| 属性 | 类型 | 默认值 | 说明 |
|:---|:---|:---|:---|
| `Text` | `object` | `null` | 输入文本（双向绑定） |
| `Hint` | `string` | — | 占位提示文本 |
| `ClearButtonEnabled` | `bool` | `true` | 是否显示清除按钮 |
| `Icon` | `ImageSource` | `null` | 图标 |

### LedGaugeControl — LED 指示灯

```xml
<snet:LedGaugeControl
    Width="30" Height="30"
    Color="Red"
    IsOn="{Binding AlarmActive}"
    IsFlashing="True"
    FlashingInterval="300"
    OnLightness="0.8"
    OffLightness="0.2" />
```

| 属性 | 类型 | 默认值 | 说明 |
|:---|:---|:---|:---|
| `Color` | `Color` | `Green` | LED 颜色 |
| `IsOn` | `bool` | `false` | 亮/灭状态 |
| `IsFlashing` | `bool` | `false` | 闪烁模式 |
| `FlashingInterval` | `double` | `500` | 闪烁间隔（毫秒） |
| `OnLightness` | `double` | `0.5` | 点亮时的亮度 |
| `OffLightness` | `double` | `0.3` | 熄灭时的亮度 |
| `IsFlat` | `bool` | `false` | 扁平模式（移除外阴影） |

### PageBarControl — 分页栏

```xml
<snet:PageBarControl
    PageSize="{Binding PageSize, Mode=OneWay}"
    Total="{Binding Total, Mode=OneWay}"
    PageIndex="{Binding PageIndex, Mode=TwoWay}"
    PageIndexChangedCommand="{Binding PageIndexChanged}"
    MaxDisplayedPageCount="7" />
```

| 属性 | 类型 | 默认值 | 说明 |
|:---|:---|:---|:---|
| `PageIndex` | `int` | `1` | 当前页码（1-based） |
| `PageSize` | `int` | `0` | 每页条数，VM 需给正数，变更时重置到第 1 页 |
| `Total` | `int` | `0` | 筛选后的总条目数 |
| `MaxDisplayedPageCount` | `int` | `7` | 最大显示页码数 |
| `PageIndexChangedCommand` / `PageSizeChangedCommand` | `ICommand` | `null` | 分别传入变更后的页码、每页条数（`int`） |

下例在已有 VM 中使用 `CommunityToolkit.Mvvm.Input`。VM 提供可通知的 `PageIndex`（初值 1）、`Total`、固定的 `PageSize` 和加载方法 `Task LoadPageAsync(int page)`。首次加载由页面主动触发。

```csharp
private IAsyncRelayCommand? pageIndexChanged;
public IAsyncRelayCommand PageIndexChanged =>
    pageIndexChanged ??= new AsyncRelayCommand<int>(LoadPageAsync);
```

同名路由事件 `PageIndexChanged`、`PageSizeChanged` 的参数为 `RoutedPropertyChangedEventArgs<int>`。事件和命令选择一处加载，避免重复查询。空结果与选中项恢复见 [Daq 页面实战](daq-views.md)。

### 编辑控件 — TextEditor / TextEditorControl（代码编辑器）

> **v26.222.1 起 AvalonEdit 依赖已移除，代码编辑器以源码形式内嵌**（命名空间 `Snet.Windows.Controls.edit`，旧 `AvalonEdit.*` 命名空间不再可用）：

```xml
<!-- XAML: xmlns:snet="https://snet.cn" -->
<snet:TextEditorControl Height="300" FontFamily="Consolas" />
```

```csharp
// 代码方式
using Snet.Windows.Controls.edit;
var editor = new TextEditorControl { Height = 300 };
editor.Text = "var x = 1;";
```

> 内嵌源码覆盖 AvalonEdit 全套能力：代码高亮（Highlighting）、代码折叠（Folding）、搜索（Search）、自动补全（CodeCompletion）、文档（Document）、代码片段（Snippets）等，`TextEditor` 实现 `ITextEditorComponent`/`IServiceProvider`，深浅色主题随应用主题自动适配。

---
