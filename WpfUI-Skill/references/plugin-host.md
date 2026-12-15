## 🏗️ 第二十二章：生产级应用架构实战

综合运用所有章节的技术，构建与 [Daq](https://github.com/shunnet) 同级的完整工业物联网桌面应用。

### 项目结构

```
MyApp/
├── App.xaml                  # 启动入口，加载主题
├── App.xaml.cs               # 全局异常处理 + 图标加载
├── MainWindow.xaml           # NavigationView 壳
├── MainWindowViewModel.cs    # 菜单数据源
├── Language.resx             # 中文默认资源
├── Language.en.resx          # 英文翻译资源
├── resources/
│   └── icons.xaml            # 自定义图标
├── view/                     # View（每个协议/功能一个）
│   ├── SiemensView.xaml + .cs
│   ├── ModbusView.xaml + .cs
│   ├── SvgView.xaml + .cs
│   └── ...
├── viewModel/                # ViewModel（对应 View）
│   ├── SiemensViewModel.cs
│   ├── ModbusViewModel.cs
│   ├── SvgViewModel.cs
│   └── ...
└── data/                     # 数据模型
    ├── ItemsControlBody.cs
    └── ...
```

### App.xaml — 启动配置

```xml
<Application x:Class="MyApp.App"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    Exit="OnExit" Startup="OnStartup">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <!-- 深色主题 -->
                <ResourceDictionary Source=
                    "pack://application:,,,/Snet.Windows.Core;component/themes/DarkTheme.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

### App.xaml.cs — 全局配置

```csharp
public partial class App : Application
{
    public static readonly LanguageModel LanguageOperate = new(
        "MyApp", "Language", "MyApp.dll");

    private void OnStartup(object sender, StartupEventArgs e)
    {
        RegisterEvents();  // 三层全局异常捕捉
        IconsHandler.Loading(
            "pack://application:,,,/MyApp;component/resources/icons.xaml");
        InjectionWpf.Window<MainWindow, MainWindowViewModel>(true).Show();
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        InjectionWpf.ClearService();
        GC.Collect();
    }
}
```

### 协议页 ViewModel 架构（示意）

> **⚠️ 示意架构，非可编译示例：** `DaqTemplateViewModel<T>` 类在 Daq 应用当前源码中不存在（见第十五章警示）。下述代码展示的是"IDaq + BasicsData + 命令 + 三区日志"的页面 VM 设计思路，实际开发请以 Daq 源码（viewModel/ 下的 AddressSettingsModel、ConsoleModel 等）为准。

```csharp
// 示意：协议页 VM 的典型结构（非真实存在的类）
public class ProtocolPageViewModel : BindNotify
{
    // === 核心对象 ===
    public IDaq Daq { get; set; }            // 采集接口
    public BasicsData BasicsData { get; set; }  // 协议配置对象（各协议自己的 Basics）
    public string FileName { get; set; }     // 导出文件名
    public string Key { get; set; }          // 多语言 Key

    // === 生命周期 ===
    public ProtocolPageViewModel()
    {
        LanguageHandler.OnLanguageEventAsync -= OnLanguageChangedAsync;
        LanguageHandler.OnLanguageEventAsync += OnLanguageChangedAsync;
        // On → 注册 Info/Data 异步事件 → 推送三区日志
        // 导入: 文件选择 → 反序列化 → 重建实例；导出: BasicsData.ToJson() → 写入
    }
}
```

### ItemsControlBody — 通用列表项数据模型

```csharp
public class ItemsControlBody : BindNotify
{
    public string Name
    {
        get => GetProperty(() => Name);
        set => SetProperty(() => Name, value);
    }

    public string Description
    {
        get => GetProperty(() => Description);
        set => SetProperty(() => Description, value);
    }

    public string Path
    {
        get => GetProperty(() => Path);
        set => SetProperty(() => Path, value);
    }

    public bool IsSelected
    {
        get => GetProperty(() => IsSelected);
        set => SetProperty(() => IsSelected, value);
    }
}
```

### 应用启动流程总览

```
1. App.OnStartup
   ├── RegisterEvents()           ← 三层全局异常捕获
   ├── IconsHandler.Loading(...)  ← 加载自定义图标集
   └── InjectionWpf.Window<MainWindow, MainWindowViewModel>()
         └── WindowBase.SourceInitialized
               └── 加载 DarkTheme / LightTheme
                     └── WindowBase 模板渲染
2. MainWindowViewModel 构造函数
   ├── 构建 NavigationView 菜单树（Daq / Mq / 通信 / 工具）
   └── 构建底部菜单（关于）
3. 用户点击菜单项 → NavigationView 路由到对应的 View
   └── View 构造 → 设置 DataContext = new ViewModel()
         └── ViewModel 构造 → 初始化 BasicsData + Daq/Mq 实例
               └── 加载 PropertyControl → 用户可编辑参数
```

---

## 🔌 第二十三章：插件热插拔架构

基于 .NET `AssemblyLoadContext(isCollectible: true)` 实现完整的运行时插件热加载/卸载，无需重启进程。Daq 同时支持 **DAQ 采集插件** 和 **MQ 消息插件** 两种类型。

### 加载流程

```
上传 ZIP 插件包 → 自动解压到插件目录 → 创建可回收 AssemblyLoadContext
→ 通过 MemoryStream 流式加载 DLL（无文件锁）
→ 扫描并实例化 IDaq / IMq 接口 → 注册到 IOC 容器 → 开始采集
```

### 卸载流程

```
停止采集 → 释放插件实例（IAsyncDisposable）
→ 移除 IOC 注册 → 卸载 AssemblyLoadContext
→ GC 回收 → 删除插件文件
```

### 技术亮点

| 特性 | 说明 |
|:---|:---|
| 可回收上下文 | `AssemblyLoadContext(isCollectible: true)`，卸载后可被 GC 完整回收 |
| 流式加载 | `MemoryStream` + `LoadFromStream` 加载 DLL，避免文件锁定，卸载后立即可删除 |
| 类型一致性 | 共享接口程序集（`IDaq`、`IMq`）始终从默认上下文加载，确保 `as` 类型转换正确 |
| 并发安全 | `ConcurrentDictionary` 管理插件实例与上下文，支持多插件并发操作 |
| 双插件类型 | 同时支持 **DAQ** 和 **MQ** 两种插件接口 |
| PDB 符号 | 加载时自动附带 PDB 调试符号文件 |

### 插件契约

```csharp
// DAQ 采集插件 — 必须实现 IDaq 接口（Snet.Model/interface/IDaq.cs，17 子接口，含 IPacker）
public interface IDaq : IOn, IOff, IRead, IWrite, ISubscribe,
    IStatus, IEvent, IArgs, IInstance, ILog,
    IWA, IObject, ILanguage, IClone, IPacker, IDisposable, IAsyncDisposable { }

// MQ 消息插件 — 必须实现 IMq 接口（Snet.Model/interface/IMq.cs，13 子接口）
public interface IMq : IOn, IOff, IProducer, IConsumer,
    IStatus, IEvent, IArgs, IInstance, ILog,
    ILanguage, IClone, IDisposable, IAsyncDisposable { }
```

### PluginHandlerCore 核心 API

```csharp
// 获取插件 UI 配置
var plugins = PluginHandlerCore.GetPluginUIConfig<ObservableCollection<PluginListModel>>(configPath);

// 初始化一个插件实例
PluginHandlerCore.PluginOperate.InitPlugin(
    pluginPath,           // ZIP/DLL 路径
    interfaceFullName);   // "IDaq" 或 "IMq"
```

---

### Daq 配置保存

WPF 与 Web 通过 `ProjectHandlerCore.RefreshBindings` 按 GUID 刷新所有引用和显示名。变更项目路径、采集或转发参数时检查运行实例、打开的页签与持久化结果。遇到旧副本保存冲突先重新加载。仅更新插件目录时无需重建项目树。详见 [Daq 采集与转发](https://docs.snet.cn/wpf/daq)。
