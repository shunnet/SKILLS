## 🖱️ 第七章：拖拽控件

### DragControlsBase — 缩放+移动

```csharp
using Snet.Windows.Controls.drag;

// 创建可拖拽的控件（v26.250 起第 5 参 Rotate 可选：启用顶部旋转圈）
var dragControl = new DragControlsBase(
    Controls: targetElement,         // 被装饰的 UI 元素
    LlayoutContainer: parentGrid,    // 父布局容器
    Move: true,                      // 启用拖拽移动
    DragSize: true,                  // 启用 8 向缩放手柄
    Rotate: false                    // 可选：启用旋转功能
);

// 自定义样式
dragControl.BorderColor = new SolidColorBrush(Colors.DodgerBlue);
dragControl.ThumbInnerColor = new SolidColorBrush(Colors.White);
dragControl.ThumbOuterColor = new SolidColorBrush(Colors.DodgerBlue);
dragControl.MinWidths = 50;
dragControl.MaxWidths = 800;

// v26.250 新增外观/旋转 API：
dragControl.SurroundInnerColor = new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3));
dragControl.SurroundOuterColor = new SolidColorBrush(Color.FromRgb(0x90, 0xCA, 0xF9));
dragControl.SetRotation(45);        // 编程式设置旋转角度（Angle 属性只读）
// dragControl.InitCentreThumb();   // 初始化中心移动圈
// dragControl.InitRotateThumb();   // 初始化顶部旋转圈
// dragControl.Detach();            // 退订移动事件（DragControlsHelper.Remove 会调用）

// 将装饰器层应用到目标元素
var adornerLayer = AdornerLayer.GetAdornerLayer(targetElement);
adornerLayer.Add(dragControl);
```

### DragControlsAnimate — 拖拽创建新控件

```csharp
var dragAnimate = new DragControlsAnimate(
    Windows: this,                   // 包含窗口
    LlayoutContainer: canvas,        // 画布或网格
    HeightOffset: 0,
    WidthOffset: 0
);
// 或 v26.250 新增重载：构造时传入拖拉源集合
// var dragAnimate = new DragControlsAnimate(this, canvas, new[] { sourceControl }, HeightOffset: 0, WidthOffset: 0);
// dragAnimate.Initialize(new[] { sourceControl });   // 运行期设置/追加拖拉源

// 注册拖拉源控件（可多次；或用 RegisterSource(sourceName, element)/CreateBySourceName/ContainsSourceName 按名字管理）
dragAnimate.RegisterSource("myName", sourceControl);

// 拖拽回调 — 返回新控件实例（v26.250 起元组含 IsRotate 第 4 项；字段名 DragEvenTrigger 大写 D；委托要求一个 FrameworkElement 参数）
dragAnimate.DragEvenTrigger = (showControl) =>
{
    var copy = new Snet.Windows.Controls.button.ButtonControl { Content = "新控件" };
    return (copy, IsMove: true, IsDragSize: true, IsRotate: false);
};

// 消息回调 — 拖拽过程中传递提示消息（string, FrameworkElement）
dragAnimate.MessageEvenTrigger = (message, element) => Console.WriteLine($"[拖拽] {message}");

// v26.250 新增：复制/旋转/上下文菜单 API
// 程序创建一个独立副本；不要引用回调内部的局部变量。
var newControl = dragAnimate.CreateBySourceName("myName")
    ?? throw new InvalidOperationException("拖拉源未注册");
canvas.Children.Add(newControl);
dragAnimate.EnableContextMenu = true;              // 启用右键菜单（默认 true）
dragAnimate.AttachCopyMenu(newControl);            // 附加复制菜单
dragAnimate.PinCopy(newControl);                   // 固定复制项
dragAnimate.UnpinCopy(newControl);
dragAnimate.SetRotation(newControl, 90);           // 旋转复制项（GetRotation 读取）
dragAnimate.ExtractCopy(newControl);               // 摘出复制项
dragAnimate.RemoveCopy(newControl);
dragAnimate.SettingsRequested += (copy) => { };    // 设置请求事件
DragControlsAnimate.SetSourceName(newControl, "myName");   // 附加属性：SourceName/SN/ExtensionData（静态 Get/Set）

// 移除拖拉源
dragAnimate.Remove(sourceControl);
```

> **补充：** `DragControlsExcessiveAnimate` 是独立实现，不能假定拥有 `DragControlsAnimate` 的全部新行为。`DragControlsBase` 构造参数序为 `(Controls, LlayoutContainer, Move, DragSize, Rotate = false)`；`DragControlsHelper.Insert(uiElement, container, move, dragSize, rotate = false)` 与 `Find(uiElement)` 管理装饰器。当前 Animate 支持 Canvas.Left/Top 与 Grid.Margin；旋转后按局部轴缩放并固定对角锚点，当前源码中默认尺寸约束 10..500（晚于 26.357.1），注意鼠标捕获释放。默认通过构造函数创建 UserControl 的独立内容树，不迁移原 UIElement；复制 IsOn/IsFlat/OffLightness 等标量。保留 TextBox 原生编辑菜单，手柄操作菜单单独管理。`DragControlsBase.SetRotation(double)` 是公共入口；Animate.Detach 只解绑语言监听，不等于完整注销全部拖拽源，仍需 Remove(source)。

### DragControlsLayout — 布局持久化模型

`DragControlsLayout` 是可直接交给 `System.Text.Json` 的画布布局模型；`Version` 默认 1，`Items` 默认空集合。每个 `DragControlsLayoutItem` 保存 `Type`、`X`、`Y`、`Width`、`Height`、`Angle`，并可选保存 `Text`、`IsChecked`、`Fill`、`SourceName`、`SN`、`ExtensionData` 与自定义 `Extra` 字典：

```csharp
using System.Text.Json;
using Snet.Windows.Controls.drag;

var layout = new DragControlsLayout
{
    Items =
    [
        new DragControlsLayoutItem
        {
            Type = "Button", X = 40, Y = 24, Width = 120, Height = 36,
            Angle = 15, Text = "启动", SourceName = "command-button"
        }
    ]
};

string json = JsonSerializer.Serialize(layout);
var restored = JsonSerializer.Deserialize<DragControlsLayout>(json);
```

### NaturalStringComparer — 自然字符串排序

`Snet.Windows.Controls.property.wpf.NaturalStringComparer` 实现 `IComparer<string?>`，按数字片段比较且不受 `Int32` 上限约束，适合属性网格中的 `Item2` / `Item10` 排序：

```csharp
using Snet.Windows.Controls.property.wpf;

var names = new[] { "Item10", "Item2", "Item1" };
Array.Sort(names, new NaturalStringComparer());
```

---

## 💬 第八章：消息对话框

## Snet.Windows.Core.handler — DialogHandler

`DialogHandler` 是自定义对话框的公共入口；消息框及拖拽控件的设置对话框也经由此入口。必须先显示 `WindowBase`；同一窗口里的请求共用按调用顺序处理的异步队列，不同窗口可同时显示。

| API | 默认值 / 契约 |
|:---|:---|
| `Task<object?> ShowAsync(object content, DependencyObject? element = null, CancellationToken cancellationToken = default)` | `content` 必须非 null；UIElement 必须在应用 UI 线程创建 |
| `Task<object?> ShowAsync(Func<object> contentFactory, DependencyObject? element = null, CancellationToken cancellationToken = default)` | 工厂在轮到显示时才在应用 UI 线程执行；工厂异常仅使本调用失败并释放队列 |
| `WindowBase.DialogHostIdentifier` | 只读依赖属性；当前窗口主宿主标识符，不能缓存 |
| `WindowBase.DialogHostClickCloseIdentifier` | 只读依赖属性；主标识符加 `_ClickClose`，用于可点击空白关闭的第二宿主 |
| `static string WindowBase.GetDialogHostIdentifier(DependencyObject? element = null)` | UI 线程调用；解析元素所属 WindowBase，否则活动窗口，再回退最早已加载可见窗口；无已加载 WindowBase 时返回 `DialogHost` |

`element` 属于 WindowBase 时选该窗口；否则选活动窗口，再回退已加载的主窗口。每个窗口具有唯一宿主名，传统名称 `DialogHost`/`DialogHost_ClickClose` 分配给最早创建且已加载可见的窗口（均隐藏时选最早已加载窗口），关闭/隐藏时移交；传统宿主仍打开对话框时暂不移交。`DialogHandler` 使用主宿主，不提供点击空白关闭宿主的队列入口。

两种 `ShowAsync` 均可从后台调用，始终以 `DispatcherPriority.Loaded` 调度；传入的 `element` 必须属于应用 UI 线程。工厂重载可安全地延迟创建 UI 内容。禁止把 `async () => ...` 作为内容工厂：它会绑定到 object 重载并以 `ArgumentException` 拒绝；先 await 异步数据，再传同步 `Func<object>`。null 参数同步抛 `ArgumentNullException`；没有 `Application.Current`、指定窗口到达 UI 线程时已关闭或尚未加载，以及无可用宿主时抛 `InvalidOperationException`。

返回值为关闭命令/`DialogHost.Close` 的参数；未传参数，或通过初始检查后窗口在显示/排队期间关闭，返回 null。窗口重套模板时当前显示调用返回 null，排队请求可继续使用新宿主。到达 UI 线程前已关闭的窗口直接失败，不借用其它窗口宿主。取消令牌只取消排队等待；对话框已经显示后取消不会关闭它。队列没有上限，业务层应避免无限入队；不要在一个对话框的事件中等待排在它后面的对话框。

没有已加载 WindowBase 时，仅回退应用已经提供的 `DialogHost` 标识符宿主，不创建宿主，也不排队、不跟踪宿主生命周期。直接使用 `DialogHost.Show` 绕开队列，和队列混用仍可能抛 `DialogHost is already open`；同时存在同名宿主仍会报 `Multiple viable DialogHosts`。

下面的方法可放入 WPF 项目；调用前 owner 已 `Show()`，主题沿用 WindowBase。关闭使用按钮命令，避免假设 ButtonControl 有 Click 或 CommandParameter：

```csharp
using CommunityToolkit.Mvvm.Input;
using MaterialDesignThemes.Wpf;
using Snet.Windows.Controls.button;
using Snet.Windows.Core;
using Snet.Windows.Core.handler;
using System.Threading;
using System.Threading.Tasks;

public static class DialogExample
{
    public static async Task<bool> ConfirmAsync(WindowBase owner, CancellationToken cancellationToken = default)
    {
        object? result = await DialogHandler.ShowAsync(
            () => new ButtonControl
            {
                Content = "Continue",
                Command = new RelayCommand(() => DialogHost.Close(WindowBase.GetDialogHostIdentifier(owner), true))
            },
            owner, cancellationToken);
        return result is true;
    }
}
```

消息框新增完整 owner 重载：`Task<bool> Show(string content, string title, MessageBoxButton btn, MessageBoxImage img, System.Windows.Window? owner)`。原有五个重载保留，默认 OK/Information。owner 为 WindowBase 时显示在它的主宿主；null/普通 Window 回退当前活动 WindowBase。消息框与自定义对话框共用队列，不能取消；关闭/换模板返回 false；初始不可用宿主仍抛 InvalidOperationException。每次创建独立内容控件，不会在并行窗口之间复用视觉树。不要新建同名 Host 作为失败回退。


### 四种按钮模式

```csharp
using Snet.Windows.Controls.message;
using Snet.Windows.Controls.@enum;
// ⚠️ 注意：WPF 项目通常有 `using System.Windows;`，`MessageBox`/`MessageBoxButton`/`MessageBoxImage`
// 会与 System.Windows 的同名类型产生歧义（CS0104）。建议使用别名：
//   using SnetMessageBox = Snet.Windows.Controls.message.MessageBox;
//   using SnetMessageBoxButton = Snet.Windows.Controls.@enum.MessageBoxButton;
//   using SnetMessageBoxImage = Snet.Windows.Controls.@enum.MessageBoxImage;
// 以下示例省略别名写法，实际代码请按上述别名（或全限定名）使用。

// OK — 仅确认
bool ok = await MessageBox.Show("操作成功", "提示");

// OK Cancel — 确认/取消
bool confirmed = await MessageBox.Show(
    "确定要删除吗？", "确认",
    MessageBoxButton.OKCancel,
    MessageBoxImage.Warning);

// Yes — 仅是（返回 true）
bool yes = await MessageBox.Show("是否继续？", "提示",
    MessageBoxButton.Yes, MessageBoxImage.Question);

// Yes No — 是/否
bool yesNo = await MessageBox.Show("是否保存？", "提示",
    MessageBoxButton.YesNo, MessageBoxImage.Question);
```

| 按钮枚举 | 显示按钮 | 返回 |
|:---|:---|:---|
| `MessageBoxButton.OK` | 确定 | `true` |
| `MessageBoxButton.OKCancel` | 确定 / 取消 | `true` / `false` |
| `MessageBoxButton.Yes` | 是 | `true` |
| `MessageBoxButton.YesNo` | 是 / 否 | `true` / `false` |

| 图标枚举 | 图标类型 |
|:---|:---|
| `MessageBoxImage.Information` | 信息 |
| `MessageBoxImage.Warning` | 警告 |
| `MessageBoxImage.Error` | 错误 |
| `MessageBoxImage.Question` | 询问 |

---

## 🔔 第九章：系统托盘

### NotifyIcon 托盘图标

`NotifyIcon` 是 XAML 元素（继承 `FrameworkElement`），在 XAML 中声明，代码中注册事件。

**MainWindow.xaml：**
```xml
<snet:NotifyIcon
    x:Name="TrayIcon"
    FocusOnLeftClick="True"
    Icon="/icon.ico"
    LeftClick="TrayIcon_LeftClick"
    MenuOnRightClick="False"
    TooltipText="我的应用">

</snet:NotifyIcon>
```

**MainWindow.xaml.cs：**
```csharp
using System.Windows;
using Snet.Windows.Controls.tray.Controls;

// 左键点击恢复窗口
private void TrayIcon_LeftClick(NotifyIcon sender, RoutedEventArgs e)
{
    this.Show();
    this.WindowState = WindowState.Normal;
    this.Activate();
}

// 窗口关闭时隐藏到托盘（而非退出）
protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
{
    if (!_isExiting)
    {
        e.Cancel = true;      // 取消关闭
        this.Hide();          // 隐藏到托盘
    }
    base.OnClosing(e);
}

// 由主窗口中的退出按钮命令调用（不生成原生托盘菜单）
private void OnExitApp(object sender, RoutedEventArgs e)
{
    _isExiting = true;
    TrayIcon.Unregister();    // 注销托盘图标
    Application.Current.Shutdown();
}
```

> **说明：** `NotifyIcon` 提供 `Register()`/`Unregister()` 方法（XAML 声明后通常无需手动调用）和 `LeftClick`/`RightClick`/`LeftDoubleClick` 等 6 个点击事件，以及 `TooltipText`/`Icon`/`Menu`/`FocusOnLeftClick`/`MenuOnRightClick` 依赖属性。`TrayManager` 是 internal 静态类，用户代码不可直接访问。

当前托盘 TooltipText 使用 Unicode 原生字段，修改后即时刷新，无需重注册。WindowBase.Foreground 使用动态主题资源，切换主题时跟随更新；自定义值覆盖后需自行管理。
>
> **代码方式（无 XAML）：** 也可用 `Snet.Windows.Controls.tray.NotifyIconService` 以纯代码注册托盘图标（设置 `Icon`/`TooltipText`/`ContextMenu` 后调用 `Register()`，退出时 `Unregister()`+`Dispose()`）。

---

### 固定布局与托盘回收

保存时读取 `DragControlsAnimate.IsPinned(copy)` 写入 `DragControlsLayoutItem.IsPinned`。恢复时先附加装饰器和菜单，再按标记调用 `PinCopy`。解除固定时恢复原有变换选项。保留文本框自身右键菜单，中心和旋转手柄才打开操作菜单。检查固定文本框仍可通过手柄解除固定。

`NotifyIconService` 实现 `IDisposable`。窗口有句柄后再调用 `Register()`，检查返回值。关闭所有者时会释放钩子，服务持有方也要调用 `Dispose()`。更新菜单上下文时不要替换已有的绑定。
