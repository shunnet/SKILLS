# WpfUI-Skill — WPF 现代化界面开发技能

**版本:** 1.0.1.19
**作者:** Shun
**许可证:** MIT

🌐 [中文 README](README.md) | [English README](README.en.md)

## 🎯 定位

🖥️ **界面开发** — 基于 Snet WPF 框架构建现代化桌面应用

使用本技能时必须优先使用 `Snet.Windows.Controls` 内置控件；缺少所需能力时才用 `Wpf.Ui.Controls`，禁止回退原生交互控件。布局面板和资源/模板基础元素按 SKILL.md 的明确边界使用。实现参考 [Debug](https://github.com/shunnet/Debug) 与 [Daq WPF 端](https://github.com/shunnet/Daq/tree/main/Snet.Iot.Daq)。

## ✨ 能力

**Snet.Iot.Debug** · [导航、换肤与多开](references/navigation.md) · [Snet 控件与参数](references/debug-controls.md) · [ViewModel 与日志](references/debug-viewmodel.md) · [运行 Sim 窗口与回归](references/debug-checks.md)

[页面选型、绑定与交互](references/daq-views.md) · [C# 后端与配置同步](references/daq-backend.md) · [离线面板](references/monitor-panel.md) · [双端图谱](references/daq-graph.md)

- 🧰 **WPF 后端** · 命令与分页、设备启停、配置重绑、日志批处理、图谱和退出清理
- 🪟 `WindowBase` 自定义窗口（标题栏按钮、DPI 感知、加载动画）
- 🎨 深色/浅色主题一键切换（Material Design + Wpf.Ui）
- 🌍 中英文多语言（`LocExtension` / `BLoc` 标记扩展，运行时热切换）
- 🧩 MVVM 架构（`BindNotify` + `InjectionWpf` + `EventCommand`）
- 🎛️ 内置控件（全）：ButtonControl / ComboBoxControl / TextBoxControl / LedGaugeControl / PageBarControl / TextEditorControl / PropertyControl / NotifyIcon / 消息对话框
- 🧰 property/wpf 子控件（20+）：ColorPicker / FilePicker / DirectoryPicker / RadioButtonList / SpinControl / FormattingTextBox / HeaderedEntrySlider / TextBoxEx / EditableTextBlock / CheckMark / EnumMenuItem / DockPanelSplitter / StackPanelEx / PopupBox / LinkBlock / PropertyGrid / DataGrid（内置版）/ TreeListBox / ItemsBag / PropertyDialog / WizardDialog（见 references/property-grid.md §6.2）
- 🔧 PropertyGrid 属性编辑器（40+ 注解，ColorPicker/FilePicker/DataGrid）
- 🖱️ 拖拽控件（8 向缩放 + 拖拽移动 + 动画创建）
- 💬 消息对话框（OK / OKCancel / Yes / YesNo，⚠️ 与 System.Windows.MessageBox 同名需用别名，见 references/drag-dialogs.md §8）
- 🔔 系统托盘（NotifyIcon XAML 元素 + Register/点击事件，TrayManager 为 internal 不可访问；运行时属性更新、Closed 释放）

## 💬 场景示例

```
🗣️ "创建一个 WPF 监控面板，深色主题，中英文切换，左边数据表格，右边属性编辑器"
🗣️ "做一个 PLC 调试工具，有连接按钮、LED 状态灯、参数配置面板"
🗣️ "做一个可拖拽的设备布局编辑器，控件可以拖动和缩放"
🗣️ "做一个多页签的设置窗口，用 PropertyGrid 编辑配置"
```

- 💬 `DialogHandler.ShowAsync` 自定义对话框；窗口独立宿主，消息框共用队列，关闭/换模板与取消语义见 references/drag-dialogs.md §8

## 📄 文件

- 安装时保留完整目录，包含 `SKILL.md`、`references/` 和 `assets/`，其中 `assets/DebugSimProbe/` 用于运行 WPF 验证窗口。
