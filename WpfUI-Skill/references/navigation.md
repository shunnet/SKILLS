## 🧭 第十四章：NavigationView 导航壳模式

基于 [WPF-UI](https://github.com/lepoco/wpfui) 的 `NavigationView` 控件，构建带侧边导航的多页签桌面应用壳。

### 基础布局

```xml
<snet:WindowBase
    x:Class="MyApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:snet="https://snet.cn"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    Title="{snet:Loc SystemTitle}"
    Height="900" Width="1600"
    Icon="/icon.ico">
    <Grid>
        <wpfui:NavigationView
            x:Name="NavigationViewControls"
            FooterMenuItemsSource="{Binding FooterMenuItemsSource}"
            IsBackButtonVisible="Auto"
            IsPaneToggleVisible="True"
            MenuItemsSource="{Binding MenuItemsSource}"
            OpenPaneLength="260" />
    </Grid>
</snet:WindowBase>
```

### MainWindowViewModel — 菜单数据源

```csharp
using Snet.Windows.Core.mvvm;
using Snet.Windows.Controls.handler;
using Wpf.Ui.Controls;
using System.Collections.ObjectModel;

public class MainWindowViewModel : BindNotify
{
    public ICollection<object> MenuItemsSource
    {
        get => GetProperty(() => MenuItemsSource);
        set => SetProperty(() => MenuItemsSource, value);
    }

    public ICollection<object> FooterMenuItemsSource
    {
        get => GetProperty(() => FooterMenuItemsSource);
        set => SetProperty(() => FooterMenuItemsSource, value);
    }

    public MainWindowViewModel()
    {
        MenuItemsSource = new ObservableCollection<object>
        {
            new NavigationViewItem()
            {
                NavigationCacheMode = NavigationCacheMode.Required,
                Content = "Daq",
                Icon = new SymbolIcon { Symbol = SymbolRegular.CatchUp24 },
                MenuItemsSource = new object[]
                {
                    WpfUiHandler.CreationControl(
                        "西门子", SymbolRegular.Molecule28,
                        typeof(SiemensView), true, App.LanguageOperate),
                    WpfUiHandler.CreationControl(
                        "Modbus", SymbolRegular.Molecule28,
                        typeof(ModbusView), true, App.LanguageOperate),
                    // ... 更多协议页 ...
                }
            },
            new NavigationViewItem()
            {
                NavigationCacheMode = NavigationCacheMode.Required,
                Content = "Mq",
                Icon = new SymbolIcon { Symbol = SymbolRegular.Flowchart24 },
                MenuItemsSource = new object[]
                {
                    WpfUiHandler.CreationControl(
                        "Mqtt", SymbolRegular.PlayMultiple16,
                        typeof(MqttClientView), true, App.LanguageOperate),
                    // ...
                }
            },
            new NavigationViewItem()
            {
                NavigationCacheMode = NavigationCacheMode.Required,
                Content = "通信",
                Icon = new SymbolIcon { Symbol = SymbolRegular.Communication16 },
                MenuItemsSource = new object[]
                {
                    WpfUiHandler.CreationControl(
                        "Tcp", SymbolRegular.ArrowTrendingSparkle24,
                        typeof(TcpClientView), true, App.LanguageOperate),
                    WpfUiHandler.CreationControl(
                        "Serial", SymbolRegular.ArrowTrendingSparkle24,
                        typeof(SerialView), true, App.LanguageOperate),
                }
            },
            new NavigationViewItem()
            {
                NavigationCacheMode = NavigationCacheMode.Required,
                Content = "工具",
                Icon = new SymbolIcon { Symbol = SymbolRegular.Toolbox28 },
                MenuItemsSource = new object[]
                {
                    WpfUiHandler.CreationControl(
                        "Svg", SymbolRegular.SplitVertical20,
                        typeof(SvgView), true, App.LanguageOperate),
                }
            },
        };

        FooterMenuItemsSource = new ObservableCollection<object>
        {
            WpfUiHandler.CreationControl(
                "关于", SymbolRegular.Info28,
                typeof(AboutView), true, App.LanguageOperate),
        };
    }
}
```

### WpfUiHandler.CreationControl 辅助方法

```csharp
// 位于 Snet.Windows.Controls.handler.WpfUiHandler
// 创建带路由的导航项，自动绑定多语言标题
public static NavigationViewItem CreationControl(
    string name,                    // 显示名称（多语言 Key）
    SymbolRegular symbol,           // WPF-UI 内置图标
    Type type,                      // 目标 View 类型
    bool multilingual,              // 是否多语言（第 4 参是 multilingual 非 isNavigationCache）
    LanguageModel model)            // 语言模型
```

**可选搜索框：**

```xml
<wpfui:NavigationView.AutoSuggestBox>
    <wpfui:AutoSuggestBox x:Name="AutoSuggestBox" PlaceholderText="Search">
        <wpfui:AutoSuggestBox.Icon>
            <wpfui:IconSourceElement>
                <wpfui:SymbolIconSource Symbol="Search24" />
            </wpfui:IconSourceElement>
        </wpfui:AutoSuggestBox.Icon>
    </wpfui:AutoSuggestBox>
</wpfui:NavigationView.AutoSuggestBox>
```

---

## 🧩 第十五章：模板化视图架构

> **⚠️ 本章为架构示意（参考实现）：** `DaqTemplateViewModel<T>` / `MqTemplateViewModel<T>` / `CommunicationClientTemplateViewModel<T>` 等模板 VM 与 `template/DaqTemplateView.xaml` 在 Daq 应用当前源码中**不存在**（旧版架构，Daq 的 viewModel 现为 AddressSettingsModel/ConsoleModel/PluginSettingsModel 等独立类）。下述代码**不可直接编译**，仅用于理解"DataTemplate + VM 基类"的设计思路；编写 Daq 应用请以实际源码为准。

Daq 大规模使用 **DataTemplate + ViewModel 继承链** 模式：共享 UI 布局通过 ResourceDictionary 中的 DataTemplate 定义，各协议页面仅需 5 行 XAML + 5 行 C#。

### 五种内置模板

| 模板 Key | 用途 | 对应 VM 基类 | 主要控件 |
|:---|:---|:---|:---|
| `DAQ` | 采集协议调试 | `DaqTemplateViewModel<T>` | PropertyGrid侧栏 + 数据类型RadioButton + 地址/读/写/订阅 + 三区日志 |
| `MQ` | 消息中间件调试 | `MqTemplateViewModel<T>` | PropertyGrid侧栏 + Topic/Content + 发布/订阅 + 双区日志 |
| `CommunicationClient` | TCP/WS/Serial 客户端 | `CommunicationClientTemplateViewModel<T>` | 发送格式(ASCII/HEX) + 数据输入 + 发送 + 单区日志 |
| `CommunicationService` | TCP/WS 服务端 | `CommunicationServiceTemplateViewModel<T>` | 同上 + 服务端管理 |
| `MqService` | MQ 服务端 | `MqServiceTemplateViewModel<T>` | 同上 + 服务端管理 |

### DAQ 模板 — 采集协议面板结构

```
┌─ DrawerHost ─────────────────────────────────────────────┐
│  ┌─ 左抽屉: PropertyControl (BasicsData 属性编辑) ────┐  │
│  └────────────────────────────────────────────────────┘  │
│  ┌─ 功能区 ────────────────────────────────────────────┐  │
│  │  打开 | 关闭                    获取对应类型参数     │  │
│  │  ┌─ 数据类型 (20 个 RadioButton) ─────────────────┐ │  │
│  │  │ String | Double | Int | Bool | Byte[] | ...    │ │  │
│  │  └───────────────────────────────────────────────┘ │  │
│  │  [地址] [长度] [读取] [订阅]                        │  │
│  │  [数据] [编码类型▼] [写入] [取消订阅]               │  │
│  └────────────────────────────────────────────────────┘  │
│  ┌─ 信息事件 ───────┐ ┌─ 数据事件 ─────────────────────┐ │
│  │ [清空]           │ │ [清空]                         │ │
│  │ (滚动日志框)     │ │ (滚动日志框)                   │ │
│  └──────────────────┘ └────────────────────────────────┘ │
│  ┌─ 交互数据（原始帧收发日志）─────────────────────────┐ │
│  │ [清空]                                              │ │
│  │ (滚动日志框 — 可折叠)                              │ │
│  └────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────┘
```

### 采集协议 View 示例（SiemensView）

**SiemensView.xaml** — 仅 23 行：

```xml
<UserControl x:Class="Daq.view.SiemensView"
    xmlns:snet="https://snet.cn"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    xmlns:b="http://schemas.microsoft.com/xaml/behaviors"
    xmlns:ui="http://materialdesigninxaml.net/winfx/xaml/themes"
    xmlns:vm="clr-namespace:Daq.viewModel"
    snet:ResxLocalizationProvider.DefaultAssembly="Daq"
    snet:ResxLocalizationProvider.DefaultDictionary="Language">
    <UserControl.Resources>
        <ResourceDictionary Source=
            "pack://application:,,,/Daq;component/template/DaqTemplateView.xaml" />
    </UserControl.Resources>
    <UserControl.DataContext>
        <vm:SiemensViewModel />
    </UserControl.DataContext>
    <wpfui:Card>
        <wpfui:Card Content="{Binding}" ContentTemplate="{DynamicResource DAQ}" />
    </wpfui:Card>
</UserControl>
```

**SiemensViewModel.cs** — 仅 22 行：

```csharp
using Daq.template;
using Snet.Siemens;
using static Snet.Siemens.SiemensData;

namespace Daq.viewModel;

public class SiemensViewModel : DaqTemplateViewModel<Basics>
{
    public SiemensViewModel()
    {
        BasicsData = new Basics();
        FileName = typeof(SiemensData).Name;
        Daq = SiemensOperate.Instance(BasicsData);
        GetAutoAllocatingParamVisibility = Daq.ExistsAutoAllocatingParam().Status
            ? Visibility.Visible : Visibility.Collapsed;
        Key = Daq.GetArgs()?.GetSource<ParamModel>()?.Name;
    }
}
```

### 消息中间件 View 示例（MqttClientViewModel）

```csharp
using Daq.template;
using Snet.Mqtt.client;
using static Snet.Mqtt.client.MqttClientData;

namespace Daq.viewModel;

public class MqttClientViewModel : MqTemplateViewModel<Basics>
{
    public MqttClientViewModel()
    {
        BasicsData = new Basics();
        FileName = typeof(MqttClientData).Name;
        Mq = MqttClientOperate.Instance(BasicsData);
        Key = Mq.GetArgs()?.GetSource<ParamModel>()?.Name;
    }
}
```

### 通信客户端 View 示例（TcpClientViewModel）

```csharp
using Daq.template;
using Snet.Core.communication.net.tcp.client;
using static Snet.Core.communication.net.tcp.client.TcpClientData;

namespace Daq.viewModel;

public class TcpClientViewModel : CommunicationClientTemplateViewModel<Basics>
{
    public TcpClientViewModel()
    {
        BasicsData = new Basics();
        FileName = typeof(TcpClientData).Name;
        Communication = TcpClientOperate.Instance(BasicsData);
        Key = "TcpClient";
        DataFormat = 1;  // 1 = HEX, 0 = ASCII
    }
}
```

### ViewModel 继承链总结

```
BindNotify
  ├── DaqTemplateViewModel<T>          ← 采集协议基类
  │     ├── SiemensViewModel
  │     ├── ModbusViewModel
  │     ├── OmronViewModel
  │     ├── OPC UA Client VM
  │     └── ... (30+ 协议)
  ├── MqTemplateViewModel<T>           ← MQ 客户端基类
  │     ├── MqttClientViewModel
  │     ├── KafkaViewModel
  │     └── RabbitMQ / NetMQ / Netty VM
  ├── MqServiceTemplateViewModel<T>    ← MQ 服务端基类
  │     ├── MqttServiceViewModel
  │     └── MqttWebSocketServiceViewModel
  ├── CommunicationClientTemplateViewModel<T> ← 通信客户端基类
  │     ├── TcpClientViewModel
  │     ├── WsClientViewModel
  │     └── SerialViewModel
  ├── CommunicationServiceTemplateViewModel<T> ← 通信服务端基类
  │     ├── TcpServiceViewModel
  │     └── WsServiceViewModel
  └── 独立 ViewModel
        ├── SvgViewModel
        ├── GifViewModel
        ├── AboutViewModel
        └── ...
```

---
