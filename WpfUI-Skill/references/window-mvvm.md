## 🪟 第一章：WindowBase 窗口基类

### 概述

`WindowBase` 继承 `System.Windows.Window`，提供以下能力：

| 功能 | 属性 | 默认值 | 说明 |
|:---|:---|:---|:---|
| 皮肤切换 | `SkinEnabled` | `true` | 标题栏显示皮肤切换按钮 |
| 语言切换 | `LanguageEnabled` | `true` | 标题栏显示语言切换按钮 |
| 标题靠左 | `TitleLeft` | `true` | `false` 时标题居中 |
| 版本显示 | `VerEnabled` | `true` | 底部状态栏显示版本号 |
| 加载动画 | `LoadAnimationEnabled` | `false` | 淡入淡出过渡效果 |
| 动画时长 | `AnimationTime` | `2000` | 毫秒 |
| 最大化补偿 | `MaximizeBorderThickness` | `0,0,0,0` | 最大化时的内边距补偿（⚠️ 由 WindowBase 按系统边框+DPI 自动计算并覆盖，勿手动设置）|

### 最小示例

**App.xaml:**
```xml
<Application x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    StartupUri="MainWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <!-- 深色主题 -->
                <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Core;component/themes/DarkTheme.xaml" />
                <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/Controls/TextBlockEx/Generic.xaml" />
                <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Controls;component/property/wpf/DataGrid/Generic.xaml" />
                <!-- 或浅色主题 -->
                <!-- <ResourceDictionary Source="pack://application:,,,/Snet.Windows.Core;component/themes/LightTheme.xaml" /> -->
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

**MainWindow.xaml:**
```xml
<snet:WindowBase
    x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:snet="https://snet.cn"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    xmlns:b="http://schemas.microsoft.com/xaml/behaviors"
    Title="我的应用"
    Icon="/Icon.ico"
    LanguageEnabled="True"
    SkinEnabled="True"
    WindowStartupLocation="CenterScreen"
    Height="600"
    Width="900">
    <Grid>
        <snet:TextBlockEx Text="Hello, Snet WPF!" FontSize="24"
                   HorizontalAlignment="Center" VerticalAlignment="Center" />
    </Grid>
</snet:WindowBase>
```

> **⚠️ `Icon="/Icon.ico"` 要求项目根目录存在该文件且 Build Action 为 Resource**——文件缺失时应用启动即抛 IOException（无法定位资源）。无图标时可直接删除该属性。同理适用于 §10/§14 示例中的 `Icon="/icon.ico"`。

**MainWindow.xaml.cs:**
```csharp
namespace MyApp;

public partial class MainWindow : Snet.Windows.Core.WindowBase
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
```

### 当前源码的窗口、属性编辑与输入行为

- `WindowBase` 在 DPI 变化时更新 X/Y 比例及最大化补偿；可选模板按钮缺失不会导致加载失败。纯代码创建的窗口可以 Show（样式不再重复设置 AllowsTransparency）。关闭窗口即使 Closed 订阅者抛异常仍释放对话框队列和原生背景画刷。注册表标记写入失败仅记录日志，同进程不反复尝试。
- `InjectionWpf` 缓存的 Window 在真正 Closed 后自动移除；再次 `cache: true` 得到新实例，UserControl/Page 缓存不受影响。三个异步解析入口继续传播 `OperationCanceledException`。
- `SkinHandler.SetSkin` 应在 UI 线程调用；先替换主题、更新 MaterialDesign/Wpf.Ui，再尝试持久化，最后通知。成功保存时回调读取到新皮肤；保存失败记录日志但仍通知。`ReplaceResources` 保持旧合并字典位置，保留宿主之后的覆盖优先级。`EventSkinResult` 复制构造保留 Time；无参构造的 Time 为当前时间。
- Windows `LanguageHandler` 自己负责语言配置、缓存和 WPF Culture，不是单纯薄转发；事件仍在 `Snet.Core.handler.LanguageHandler.OnLanguageEventAsync`。同步 SetLanguage 与异步 SetLanguageAsync 分别实现；异步先检查取消并尝试写文件，再更新缓存/Culture并通知。可恢复写入失败只记一次日志，新语言仍在进程内生效；取消不被吞掉。直接使用 Core 语言处理器不会更新 Windows language.json。
- `IconsHandler.GetIcon` 的含 DynamicResource 的 DrawingImage 不能冻结并属于创建线程。UI 线程共享缓存；后台线程每次创建独立实例，不污染 UI 缓存。缺 key 抛 KeyNotFoundException。外部字典失败时保留内置图标，移除坏缓存并传播原异常；后台同步 Loading 不等待 UI 工作，失败记录日志；需要等待完成时用 LoadingAsync。
- `PropertyGrid` 重套模板会强制重建并恢复选中页。可选/单选标签与描述提示随语言更新；普通标签保留被编辑对象的 DataContext；两种描述布局遵循 ToolTipTemplate，空描述无提示。英文描述走 GetLocalizedDescription；仅重写 GetLocalizedString 的本地化器仍有兼容回退。描述符缓存逐个比较实例，DataRowView/实例级 TypeDescriptionProvider 不串用属性。
- INotifyDataErrorInfo 逐属性展示错误、逐 Tab 汇总，第二个属性错误或部分错误修复会刷新已有行。ErrorsChanged 可来自后台线程，同一模型显示在多个 UI Dispatcher 时分别调度，失效弱登记会清理。内置 DataGrid 在尚未连接 PresentationSource 的合成鼠标事件中不再调用 PointToScreen。

内置DataGrid的Generic.xaml仍含固定浅色：HeaderBackgroundBrush为#dfe3e8，当前单元格背景为White。仅合并DarkTheme不能保证表格全部内部状态适配深色；完整深色需求应显式提供适配的样式/模板，仍使用内置DataGrid，不回退原生控件。默认编辑菜单也是库内模板的一部分，中文只读展示可按真实RowsContextMenu/ColumnsContextMenu/SheetContextMenu属性关闭它们。
- `FormattedTimeSpanParser.TryParse(string value, out TimeSpan result)` 对空白、整串不匹配、数字/TimeSpan 溢出返回 false（result 为默认值）；Parse 失败抛 FormatException，不再静默返回零。匹配允许首尾空白，仍采用 TimeSpan 构造的分量归一化语义。
- `PasswordHelper` 附加到非 PasswordBox 时忽略；写回异常仍复位内部状态。其绑定值是明文 string。`DirectoryPicker` 的默认浏览对话框传入所属窗口；BrowseForFolderDialog 使用 Unicode 路径，任何结果都释放 PIDL，复用实例无 owner 时只清除由该实例设置的旧句柄。
- `EditBindingHandler.EditTextProperty` 元数据默认 null，GetEditText 返回空串；空字符串初始源也会订阅文本变化并回写。字面量搜索的 ReplaceWith 保留 `$&`/`$$` 等替换语义和忽略大小写时实际匹配文字；FoldingMargin 删除过期行标记前不访问已删除行 Offset。
- `TextBoxControl.Height` / `ComboBoxControl.Height` 在当前源码中复用 FrameworkElement.HeightProperty（默认 30），直接设置 Height 即可参与外层布局。ButtonControl.Content 同样有意隐藏为 string。
- `NotifyIcon` 的 FocusOnLeftClick、MenuOnRightClick、MenuFontSize（默认 14）运行时变更立即同步；Menu=null 清除旧菜单。NotifyIconService.Icon 更新即刷新；SetParentWindow 仅在真正 Closed 时释放，取消 Closing 后隐藏到托盘仍保留图标。
- LED 的 `Range<T>` / `Range<T,U>` 本轮主要补充契约注释，Empty 显式初始化为 default，没有新增 LED 依赖属性。端点构造排序；零宽区间视为空，区间包含/交集按实现处理；标量 Contains 仍检查闭区间；`Range<T,U>(start,width)` 不排序负宽度结果。请勿把注释补全当作全新的算法。

### 窗口抖动效果

```csharp
// 调用静态方法产生抖动（如输入验证失败时）
WindowBase.WindowShake(this);
// 或对指定窗口抖动
WindowBase.WindowShake(someWindow);
```

---

## 🧩 第二章：MVVM 架构

### BindNotify 基类

`BindNotify` 继承 `ObservableObject`，提供基于**表达式**的类型安全属性系统，无需手动声明后备字段：

```csharp
using Snet.Windows.Core.mvvm;

public class MainViewModel : BindNotify
{
    // 获取属性
    public string UserName => GetProperty(() => UserName);

    // 设置属性（仅通知）
    public void SetUserName(string value)
        => SetProperty(() => UserName, value);

    // 设置属性（带回调 — 接收旧值；⚠️ 同名同参重载无法共存，以下两个带回调
    // 示例为不同重载示意，实际使用时仅保留一个方法）
    public void SetUserNameWithOldValue(string value)
        => SetProperty(() => UserName, value, oldValue =>
        {
            Console.WriteLine($"用户名从 {oldValue} 变更为 {value}");
        });

    // 设置属性（带回调 — 无参）
    public void SetUserNameNoArg(string value)
        => SetProperty(() => UserName, value, () =>
        {
            Console.WriteLine("用户名已更新");
        });
}
```

表达式方式由 `BindNotify` 管理存储并发出属性通知。上例的只读 `UserName` 适合展示。需要表单回写时提供公开 setter，用同一表达式读取与写入。集合和 WPF 文档仍应在所属 UI 线程更新。见 [Debug 的可编译命令与消息示例](debug-viewmodel.md)。

### EventCommand 行为

将任意 WPF 事件绑定到 ViewModel 中的 ICommand（`EventCommand : TriggerAction<DependencyObject>`，来自 **Microsoft.Xaml.Behaviors.Wpf** 包——`Snet.Windows.Core` 已传递依赖，使用前需在 XAML 声明 `xmlns:b="http://schemas.microsoft.com/xaml/behaviors"`）：

```xml
<!-- 窗口根元素需声明 xmlns:b="http://schemas.microsoft.com/xaml/behaviors" -->
<snet:TextBoxEx Text="{Binding SearchText}">
    <b:Interaction.Triggers>
        <b:EventTrigger EventName="TextChanged">
            <snet:EventCommand Command="{Binding TextChangedCommand}" />
        </b:EventTrigger>
    </b:Interaction.Triggers>
</snet:TextBoxEx>
```

### InjectionWpf 依赖注入

自动创建 View 并注入 ViewModel 作为 DataContext：

```csharp
using Snet.Windows.Core.handler;

// 创建 Window 并注入 ViewModel（Transient 默认不缓存）
var window = InjectionWpf.Window<MainWindow, MainViewModel>();

// 创建 UserControl 并注入 ViewModel
var control = InjectionWpf.UserControl<MyControl, MyViewModel>();

// 缓存模式（Singleton）
var cachedWindow = InjectionWpf.Window<MainWindow, MainViewModel>(cache: true);
```

同步的 `Window` / `UserControl` / `Page` 解析路径保持真正同步，不再通过异步方法阻塞等待。当前控件可靠性约束还包括：`HeaderedEntrySlider.EntryContentAlignment` 正确写入对应属性；DataGrid 保留行并约束列索引；`WrapItemsOperator` 对空输入返回 0、部分行向上取整；`FoldingManager` 忽略空/反向区间；`BitmapSourceTypeConverter` 对 null 或不支持类型抛 `NotSupportedException`；`IconsHandler` 通过 UI Dispatcher 更新。

### 窗口注入示例

```csharp
// 在 App.xaml.cs 中重写 OnStartup
protected override void OnStartup(StartupEventArgs e)
{
    var mainWindow = InjectionWpf.Window<MainWindow, MainViewModel>();
    mainWindow.Show();
}
```

---

### 当前源码的窗口与日志收尾

- WpfMUI@be5a4a2 支持窗口显示后双向切换标题栏选项。动画时间须非负，重启、停止、关闭都应结束旧的等待任务。
- WpfMUI `be5a4a2` 的 `UiMessageHandler` 运行期间调用 `ShowAsync` 入队。`ClearAsync` 会隔离已派发的旧批次，切换实例时先等待 `StopAsync` 排空，再启动下一轮。`Dispose()` 发起释放，需要确定收尾完成时等待 `DisposeAsync()`。在 UI 线程不要同步阻塞等待停止。使用 26.357.1 时见[日志版本差异](runtime.md)。
- Debug 关闭一项、其他项、全部页签复用异步关闭流程，窗口退出要等待页签释放。OPC UA 断开后及时清空树并丢弃迟到结果。Daq 的插件配置弹窗必须校验打开时的版本和当前引用状态，保存失败不能把尚未写入的修改发布到列表和运行时。
