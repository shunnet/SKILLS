## ✨ 能力

- 🪟 **现代化窗口基类** — `WindowBase` 自定义窗口，含标题栏按钮、DPI 感知、加载动画
- 🎨 **深色/浅色主题** — Material Design + Wpf.Ui 双主题引擎，一键切换
- 🌍 **中英文多语言** — `LocExtension` / `BLoc` 标记扩展，运行时热切换
- 🧩 **MVVM 架构** — `BindNotify` 基类 + `InjectionWpf` DI 容器 + `EventCommand` 行为
- 🎛️ **内置控件库（全）** — ButtonControl / ComboBoxControl / TextBoxControl / LedGaugeControl / PageBarControl / TextEditorControl / PropertyControl / NotifyIcon / 消息对话框
- 🧰 **property/wpf 子控件（20+）** — ColorPicker / FilePicker / DirectoryPicker / RadioButtonList / SpinControl / FormattingTextBox / HeaderedEntrySlider / TextBoxEx / EditableTextBlock / CheckMark / EnumMenuItem / DockPanelSplitter / StackPanelEx / PopupBox / LinkBlock / PropertyGrid / DataGrid（内置版）/ TreeListBox / ItemsBag / PropertyDialog / WizardDialog（见 §6.2 全览）
- 🔧 **PropertyGrid** — 属性编辑器，含 ColorPicker、FilePicker、DataGrid、TreeListBox
- 🖱️ **拖拽控件** — 8 向缩放手柄 + 拖拽移动 + 动画拖拽创建
- 💬 **消息对话框** — OK / OKCancel / Yes / YesNo 四种模式，Material Design 风格
- 🔔 **系统托盘** — `NotifyIcon` 最小化到托盘，右键菜单
- 📐 **Win32 集成** — 窗口消息处理、DWM 背景色同步、最大化补偿、窗口抖动

## 界面参数备查

已有设计优先沿用，缺少关键约束时参考下列问题。

1. 🏷️ **窗口需求** — 窗口标题、是否需要皮肤/语言切换、有无图标
2. 🎨 **主题偏好** — 默认深色还是浅色
3. 🌍 **语言需求** — 中文 / 英文 / 中英切换
4. 🎛️ **需要哪些控件** — 按钮、下拉框、输入框、属性编辑、LED、分页
5. 📊 **数据绑定** — ViewModel 结构、命令、数据源

已有需求明确时直接实现。

---

## ⚡ 快速开始

### NuGet 安装

安装基线 `26.357.1` 已于 2026-12-24 核对 NuGet；源码项目版本 `1.0.0.0` 与内部 `ProjectReference` 是构建配置，不用于安装命令。当前源码行为可能晚于发布包，生成代码时按实际安装包核验，不能把源码更新自动归入该包。

```bash
# 核心库（必装）
dotnet add package Snet.Windows.Core -v 26.357.1

# 控件库（按需）
dotnet add package Snet.Windows.Controls -v 26.357.1
```

WpfMUI@be5a4a2 已提交的 `Snet.Windows.Core` 和 `Snet.Windows.Controls` 均以 `net10.0-windows;net11.0-windows` 为目标，示例与测试项目使用 `net11.0-windows`。安装包的框架支持范围请按对应版本的包内容核实。

### 当前源码依赖关系（Snet 内部使用 ProjectReference，不是发布包依赖证明）

```
Snet.Windows.Controls
  ├── Snet.Windows.Core (ProjectReference)
  │     ├── MaterialDesignThemes (>= 5.4.0)
  │     ├── WPF-UI (>= 4.3.0)
  │     ├── CommunityToolkit.Mvvm (>= 8.4.2)
  │     ├── Microsoft.Xaml.Behaviors.Wpf（EventCommand/Interaction.Triggers 依赖）
  │     ├── System.Management (11.0.1)
  │     ├── System.Drawing.Common (11.0.1)
  │     └── Snet.Core (ProjectReference)
  └── (v26.222.1 起 AvalonEdit 依赖已移除——代码编辑器源码已内嵌，见"编辑控件"章节)
```

---

## Daq 通信图谱

[共享图谱与 WebView2 排障](daq-graph.md)涵盖就绪握手、刷新、速率口径和关闭清理。控制台和设备行复用 DeviceGraphWindow，传入首次定位的设备标识。WPF 与 Web 共用核心层 CommunicationGraph 和 communication.js。保持现有本地化和主题，关闭视图时取消刷新，重开核实首帧与后续采样。

图谱区分固定三分钟趋势和可切换范围的时间线。调试工具参考 MainNavigationView，仅对同一导航子项左键双击请求新建独立页签，已选项单击不重复建页。保留主题切换后的选中状态和历史。用 [Mq] 下的 [Redis] 两个独立页签检查收发，通用回调显示消息不代表 Streams 确认成功。
