## 🔒 第二十七章：单实例保护

> **⚠️ Daq 应用代码，非 WpfMUI 库 API**（命名空间 `Snet.Iot.Daq.Handler`，源码 F:/Snet/Daq/Snet.Iot.Daq/handler/SingleInstanceHandler.cs）。基于命名 Mutex + NamedPipe 的单实例管理器，第二实例启动时自动激活已有窗口。

### SingleInstanceHandler

```csharp
// 构造函数 — 创建全局 Mutex 判重
var single = new SingleInstanceHandler("MyApp", out bool isFirst);

if (!isFirst)
{
    // 第二实例：发送参数给第一实例，然后退出
    single.SignalFirstInstance(new[] { "--file", "config.json" });
    single.Dispose();
    Application.Current.Shutdown(0);
    return;
}

// 第一实例：监听管道消息
single.SignalReceived += OnWakeup;
single.RegisterMainWindow(mainWindow);
```

### 技术实现

| 组件 | 用途 |
|:---|:---|
| `Global\{AppName}_{UserName}` Mutex | 进程唯一性判定，用户级隔离 |
| `NamedPipeServerStream` (异步) | 接收第二实例的启动参数 |
| `NamedPipeClientStream` | 向第一实例发送消息 |
| `BringToFront()` | 恢复最小化、Show、Focus 三段激活 |

### App.xaml.cs 完整集成

```csharp
private void OnStartup(object sender, StartupEventArgs e)
{
    SingleInstance(e);                    // 判重
    Init();                               // IOC / 数据库 / 插件
    RegisterEvents();                     // 全局异常
    IconsHandler.Loading("...");          // 图标

    MainWindow window = InjectionWpf.Window<MainWindow, MainWindowModel>(true);
    window.Show();
    singleInstance.RegisterMainWindow(window); // Show() 之后注册 HWND
}

private void Init()
{
    // 注册 PropertyControl 单例到 IOC
    var control = new PropertyControl { ButtonVisibility = Visibility.Visible };
    InjectionWpf.AddService(s => s.AddSingleton(control));

    // 初始化 SQLite 数据库
    GlobalConfigModel.sqliteOperate.CreateTable<AddressModel>();

    // 加载已安装插件并启动
    var plugins = PluginHandlerCore.GetPluginUIConfig<...>(configPath) ?? new();
    foreach (var plugin in plugins)
        PluginHandlerCore.PluginOperate.InitPlugin(plugin.Path, interfaceName);

    // 加载配置数据
    PluginHandler.GetAllPlugin();
    AddressHandler.GetAllAddress();
    ProjectHandler.GetAllProject();
}
```

---

## 🏠 第二十八章：Console 控制台日志系统

Daq 内置的彩色标签日志控制台，通过正则匹配日志标签自动标注颜色。

### 颜色标签映射

```csharp
// App.xaml.cs / App.EditModels（⚠️ 部分示例——Daq 实际约 79 条，含 On/Off/Read/Write/Send 等标签）
private static List<EditModel> GetEditModels() =>
[
    new() { Name = "[ Info ]",                Color = "#4CAF50" },  // 绿色
    new() { Name = "[ Error ]",               Color = "#F44336" },  // 红色
    new() { Name = "异常",                    Color = "#F44336" },
    new() { Name = "Exception",               Color = "#F44336" },
    new() { Name = "[ Mq ]",                  Color = "#2196F3" },  // 蓝色
    new() { Name = "[ Daq ]",                 Color = "#2196F3" },
    new() { Name = "[ MqttService ]",         Color = "#2196F3" },
    new() { Name = "[ OpcUaService ]",        Color = "#2196F3" },
    new() { Name = "TRUE",                    Color = "#4CAF50" },
    new() { Name = "FALSE",                   Color = "#F44336" },
    new() { Name = ">",                       Color = "#FBC31D" },  // 黄色
    new() { Name = "<",                       Color = "#FBC31D" },
];
```

### Console.xaml 控制台视图

```xml
<!-- 设备选择 + 日志输出 TextBox -->
<snet:ComboBoxControl ItemsSource="{Binding Devices}" SelectedItem="{Binding SelectedDevice}" />
<snet:TextBoxEx Text="{Binding ConsoleOutput}"
         AcceptsReturn="True" MoveFocusOnEnter="False" UpdateBindingOnEnter="False" IsReadOnly="True"
         TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" />
```

### 事件绑定命令（EventCommand）

`EventCommand` 是 `TriggerAction<DependencyObject>`（继承 Microsoft.Xaml.Behaviors.Wpf），**只能放在 `Interaction.Triggers` 的 `EventTrigger` 内**，不能作为属性赋值：

```xml
<!-- ✅ 正确：用 Interaction.Triggers 包装（需 xmlns:b="http://schemas.microsoft.com/xaml/behaviors" + 安装 Microsoft.Xaml.Behaviors.Wpf 包） -->
<snet:TextBoxEx Text="{Binding ConsoleOutput}" AcceptsReturn="True" MoveFocusOnEnter="False" UpdateBindingOnEnter="False">
    <b:Interaction.Triggers>
        <b:EventTrigger EventName="TextChanged">
            <snet:EventCommand Command="{Binding TextChangedCommand}" />
        </b:EventTrigger>
    </b:Interaction.Triggers>
</snet:TextBoxEx>
<!-- ❌ 错误：TextChanged="{snet:EventCommand ...}" 属性写法 → XAML 解析失败 -->
```

### EditBindingHandler 双向绑定

```
// F:/Snet/WpfMUI/Snet.Windows.Controls/handler/EditBindingHandler.cs
// TextEditor（内嵌 AvalonEdit）的文本双向绑定附加属性：
//   h:EditBindingHandler.EditText="{Binding Code}"（BindsTwoWayByDefault）
// 注意：该类与正则着色/FlowDocument 高亮无关；日志着色请用 TextEditor 的 Highlighting 机制。
```

---

## ⚙️ 第二十九章：地址字节级解析器

`AddressSettings` 与 Daq 的自动组包（`DqaHandler`/`AddressAutoPackModel`，见下文）实现可视化的字节/位/编码/数据格式配置，支持自定义协议解析。

### 核心概念

| 概念 | 说明 |
|:---|:---|
| **单地址** | 一个 `AddressDetails` 对应一个读取点位 |
| **自动组包** | 离散地址智能合并为批量读取，减少通信开销 |
| **字节解析** | `BytesHandler.TransformAsync` 根据 DataType/EncodingType/BitOffset 自动转换 |
| **数据格式** | String / Int / Float / Bool / Byte[] 及各自数组类型共 20 种 |

### AddressModel 核心字段

```csharp
// F:/Snet/Daq/Snet.Iot.Daq.Core/data/AddressModelCore.cs
// 继承 DaqPluginOperateModel.ReadModel（基类字段 Address/Type/Length/EncodingType）+ IAddressModel
public class AddressModelCore : DaqPluginOperateModel.ReadModel, IAddressModel
{
    // 基类 ReadModel：Address(string) / Type(DataType) / Length(ushort) / EncodingType(EncodingType)
    public int Index { get; set; }          // 序号（主键自增）
    public string Guid { get; set; }        // 唯一标识
    public string AnotherName { get; set; } // 别名
    public string Describe { get; set; }    // 描述
    public string Topic { get; set; }       // 数据传输主题
    public bool SimplifyValue { get; set; } // 数据传输精简值
    public string ExpandParam { get; set; } // 扩展参数
    public DateTime Time { get; set; }      // 时间
    public bool IsSelected { get; set; }    // UI 选中
    // + Update / Revoke / Convert 等命令
}
```

> **⚠️ 注意：** 字段名是 `Address` / `Type` / `Length` / `EncodingType`（基类），**没有** `SN` / `AddressName` / `DataType` / `AddressType` / `IsEnable` / `AddressMqParam` 属性。

### 自动组包（Daq 应用侧）

```csharp
// Daq 的自动组包能力在 Snet.Iot.Daq.Core：
//   - handler/DqaHandler.cs:341 — 批量订阅入口（autoPack 参数）
//   - data/AddressAutoPackModel.cs — 组包模型
// 底层组包算法本身由 Snet.Core 的 PackerHandler/PackerFactory 提供（见 DAQ-Skill §1.3）。
// ⚠️ 不存在 AutoPackHandler 类——旧文档虚构，勿引用。
```

### AddressSettings 视图

> **⚠️ 示意示例：** 绑定字段为 `AddressModelCore` 的真实基类字段（`Address`/`Type`/`Length`/`EncodingType` + 扩展 `AnotherName`/`Describe`/`IsSelected`），非真实 Daq 视图结构——Daq 的 `AddressSettings.xaml` 是 QueryContent/QueryAddress/AddAddress 等命令布局。

```xml
<!-- AddressSettings 示意 — 绑定 AddressModelCore 真实字段 -->
<wpfui:Card>
    <StackPanel>
        <snet:TextBlockEx Text="地址配置" />
        <snet:DataGrid ItemsSource="{Binding Addresses}" AutoGenerateColumns="False">
            <snet:DataGrid.ColumnDefinitions>
                <snet:ColumnDefinition Header="地址" PropertyName="Address" />
                <snet:ColumnDefinition Header="类型" PropertyName="Type" />
                <snet:ColumnDefinition Header="长度" PropertyName="Length" />
                <snet:ColumnDefinition Header="编码" PropertyName="EncodingType" />
                <snet:ColumnDefinition Header="选中" PropertyName="IsSelected" />
            </snet:DataGrid.ColumnDefinitions>
        </snet:DataGrid>
        <snet:ButtonControl Content="添加地址" Command="{Binding AddAddressCommand}" />
    </StackPanel>
</wpfui:Card>
```

---

## 🔗 相关链接

| 链接 | 说明 |
|:---|:---|
| [WpfMUI 仓库](https://github.com/shunnet/WpfMUI) | Snet.Windows.Core / Controls 源代码 |
| [Daq 仓库](https://github.com/shunnet/Daq) | 基于本框架的完整生产级桌面应用（插件热插拔、OPC UA Server、MQTT Broker、图表、系统监控） |
| [NuGet 包](https://www.nuget.org/profiles/shun) | Snet.Windows.Core / Controls |
| [Snet 官网](https://shunnet.top) | 文档和演示视频 |
| [演示视频](https://shunnet.top/7EUf6) | 框架功能演示 |

---
