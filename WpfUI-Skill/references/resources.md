## 📐 第十一章：XAML 命名空间与资源

### XML 命名空间

```xml
xmlns:snet="https://snet.cn"
```

### 控件命名空间映射

| 前缀 | 命名空间 | 程序集 |
|:---|:---|:---|
| `snet:` | `Snet.Windows.Core` 和 `Snet.Windows.Controls` | 两程序集共享同一 XMLNS |

### 内置图标资源

库内置图标 key 存于 `Snet.Windows.Core/resources/Icons.xaml`（150+ 个），常用真实 key（`DynamicResource` 引用，拼错会静默无图标）：

```xml
Icon="{DynamicResource Save}"
Icon="{DynamicResource Connect}"
Icon="{DynamicResource Scan}"
Icon="{DynamicResource ScanCode}"
Icon="{DynamicResource AutoHandler}"
Icon="{DynamicResource Send}"
```

> **⚠️ 注意：** 不存在 `Hello`/`SaveIcon`/`SearchIcon`/`DeviceIcon`/`ConnectIcon`/`DisconnectIcon` 等 key（旧版文档杜撰）。示例中使用自定义 key 需自行在资源字典定义。

自定义图标加载：
```csharp
// 从外部 ResourceDictionary 文件加载
IconsHandler.Loading("pack://application:,,,/MyApp;component/Resources/Icons.xaml");

// 获取图标（key 不存在抛 KeyNotFoundException）
var icon = IconsHandler.GetIcon("MyCustomIcon");
```

### 常用 DynamicResource Key

| Key | 说明 |
|:---|:---|
| `WindowBackgroundBrush` | 窗口背景 |
| `MaterialDesignBody` | 文本/边框色 |
| `UiScrollBar` | 滚动条样式 |
| `DefaultComboBoxStyle` | 下拉框默认样式 |
| `DefaultComboBoxItemStyle` | 下拉框项样式 |
| `MaterialDesignRaisedButton` | 凸起按钮样式 |
| `MaterialDesignFlatButton` | 扁平按钮样式 |
| `MaterialDesignCircularProgressBar` | 圆形进度条 |

---

## ⚙️ 第十二章：自定义控件开发

### 创建自定义 UserControl

```csharp
// MyCustomControl.xaml.cs
using Snet.Windows.Core.mvvm;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MyApp.Controls;

public partial class MyCustomControl : UserControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string),
            typeof(MyCustomControl), new PropertyMetadata(""));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double),
            typeof(MyCustomControl), new PropertyMetadata(0.0));

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public MyCustomControl()
    {
        InitializeComponent();
    }
}
```

### 继承 BindNotify 创建 ViewModel

```csharp
public class MyControlViewModel : BindNotify
{
    public int Count => GetProperty(() => Count);

    [RelayCommand]
    private void Increment()
    {
        SetProperty(() => Count, Count + 1);
    }
}
```

---

## 📋 第十三章：常见问题排查

| 问题 | 原因 | 解决 |
|:---|:---|:---|
| 窗口最大化有白色边框 | GlassFrameThickness 溢出 | 无需处理——`WindowBase` 在 `SourceInitialized` 时基于系统边框指标与 DPI **自动计算** `MaximizeBorderThickness` 并覆盖手动赋值 |
| 皮肤切换后图标不变色 | 图标未使用 DynamicResource | 使用 `{DynamicResource ImageColor}` 作为图标颜色 |
| 语言切换后文本不刷新 | 绑定未使用 LocExtension | 使用 `{snet:Loc Key}` 代替硬编码文本 |
| 拖拽控件位置漂移 | 容器坐标系或旋转缩放锚点不匹配 | Canvas 使用 Left/Top，Grid 使用 Margin；检查局部轴及鼠标捕获生命周期 |
| LED 闪烁不流畅 | 闪烁间隔过短 | 建议 `FlashingInterval >= 200` |
| 属性编辑器中属性不显示 | 缺少 public get/set | 确保属性有 public getter 和 setter |

---
