---
name: wpfui-skill
description: 开发和审查 Snet WPF 界面与 C# 后端，适用于 Snet.Iot.Debug 和 Snet.Iot.Daq 的 Snet.Windows.Controls 与 Wpf.Ui 选型、主题与双语、多页签导航、属性编辑、BindNotify 命令、配置同步、采集监控、日志和退出清理。
metadata:
  version: 1.0.1.21
  hermes:
    tags: [wpf, desktop, mvvm, ui, theme, localization, property-grid, drag-drop, dotnet]
    related_skills: [daq-skill, mq-skill, plugindev-skill]
    homepage: https://shunnet.top
---

# 🖥️ WpfUI-Skill — WPF 现代化界面开发

## 🎯 用途

先查目标项目的规则、实际包版本、XAML 根元素、资源字典及 DataContext 来源。沿调用方追到命令、共享服务和释放点，再选下面的入口。

- 在 Snet.Iot.Debug 接入设备或工具，先按[导航、换肤与多开](references/navigation.md)决定用模板还是独立页面。图标、悬浮、参数绑定、滚动和表格截断查[调试页控件](references/debug-controls.md)。
- Debug 后端按[页签 ViewModel](references/debug-viewmodel.md)处理 `BindNotify`、命令取消、`UiMessageHandler`、连接归属和释放。用[Sim 窗口与全菜单回归](references/debug-checks.md)验证两份模型互不干扰、主题切换和实际驱动调用。
- 在 Snet.Iot.Daq 新增页面、修复选择或分页，先看[页面实战](references/daq-views.md)，用[离线面板](references/monitor-panel.md)验证绑定。
- 编写 WPF 后端、排查旧值回写或重复采集，按[命令与配置同步](references/daq-backend.md)检查对象归属和异步时序。卡顿、重复日志或关窗不退出，查[异常与日志](references/runtime.md)及[宿主生命周期](references/plugin-host.md)。
- 直接调用现有驱动、消息组件、编写插件时，分别用 `daq-skill`、`mq-skill`、`plugindev-skill`。Daq 共享逻辑归 Core，界面技能不重写驱动。

## 控件选择规则（使用本技能时必须遵守）

1. 先在 `Snet.Windows.Controls` 查找满足当前交互能力的内置控件；内置不存在该能力时，使用 `Wpf.Ui.Controls`。禁止为了方便、沿用旧示例或补样式而回退到 `System.Windows.Controls` 原生交互控件。Snet/Wpf.Ui 控件内部继承或使用原生控件是库的实现细节，不改变调用方的优先级。
2. 布局与文档基础元素可以保留：`Grid`、`RowDefinition`、`ColumnDefinition`、`StackPanel`、`DockPanel`、`WrapPanel`、`Canvas`、`Border`、`Viewbox`、`Application`、`ResourceDictionary`、`Style`、`ControlTemplate`、`DataTemplate`、`Binding`、`Run`，以及自定义视图的 `UserControl`/`Page` 根元素。这些不作为按钮、输入、选择、导航、数据显示等交互控件的回退。受限子项布局使用内置 `snet:StackPanelEx`，分隔调整使用 `snet:DockPanelSplitter`。
3. 先核对属性再替换类型。`ButtonControl` 是包装 `UserControl`，`Content` 为 `string`，通过 `Command` 执行，没有公开的按钮 `Click` 或 `CommandParameter`。Debug 的 IEC 页面已用 `IecControls.CommandParameter` 转发参数。其他页面先考虑独立命令，确需复合内容或传参而内置控件无法满足时用 `wpfui:Button`。`TextBoxControl` 提供 `Text`/`Hint`/`ClearButtonEnabled`，没有多行、只读和 `TextChanged` 公开事件；需要这些能力时优先用内置 `snet:TextBoxEx`，代码编辑/高亮用 `snet:TextEditorControl`。
4. 不知道如何实现时，先检查开源 [Debug](https://github.com/shunnet/Debug) 和 [Daq 的 WPF 端](https://github.com/shunnet/Daq/tree/main/Snet.Iot.Daq)。按需要核对当前 Debug 和 Daq 的 XAML、ViewModel、主题与绑定。参考项目仍有原生控件，参考其行为与结构不表示可以直接复制违反规则的标签。
5. 两层库均无对应能力时，先用已有 Snet/Wpf.Ui 组件组合实现；确实需要新增控件或改变交互时说明缺口。不得虚构 `wpfui:GroupBox`、`wpfui:ContextMenu`、`wpfui:CheckBox` 等不存在的类型，也不得偷偷回退原生控件。

完整根元素按需声明以下命名空间；片段沿用所在根元素的声明：

```xml
xmlns:snet="https://snet.cn"
xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
xmlns:b="http://schemas.microsoft.com/xaml/behaviors"
xmlns:h="clr-namespace:Snet.Windows.Controls.handler;assembly=Snet.Windows.Controls"
```

| 需求 | 必须优先选用 | 真实属性 / 边界 |
|:---|:---|:---|
| 文本/图标按钮 | `snet:ButtonControl` | `Content`、`Icon`、`Command`、`CornerRadius`；复杂内容能力缺失时才用 `wpfui:Button` |
| 单行输入 | `snet:TextBoxControl` | `Icon`、`Text`、`Hint`、`ClearButtonEnabled` |
| 多行/只读文本、文本事件 | `snet:TextBoxEx` | 继承 TextBox，支持 `Text`、`AcceptsReturn`、`IsReadOnly`、`TextChanged`、`ScrollToEnd()` |
| 代码/日志编辑与高亮 | `snet:TextEditorControl` | 用 `h:EditBindingHandler.EditText` 绑定字符串或用 `Document` 绑定文档，`ShowLineNumbers`、`IsReadOnly`、`WordWrap` |
| 普通文本 | `snet:TextBlockEx` | `Text`、`TextWrapping`；独立使用合并 TextBlockEx/Generic.xaml |
| 下拉选择 | `snet:ComboBoxControl` | `Icon`、`ItemsSource`、`SelectedItem`、`DisplayMemberPath`、`Hint` |
| 枚举单选 / 布尔状态标记 | `snet:RadioButtonList` / `snet:CheckMark` | `EnumType`/`Value` / `IsChecked`；CheckMark 是标记，开关交互用 `wpfui:ToggleSwitch.IsChecked` |
| 数值 / 滑块 | `snet:SpinControl` / `snet:HeaderedEntrySlider` / `snet:SliderEx` | `Value`、`Minimum`、`Maximum`、`SmallChange`、`LargeChange` |
| 表格 | `snet:DataGrid` | `ItemsSource` 为 `IList`；手动列为 `ColumnDefinitions` + `snet:ColumnDefinition(PropertyName, Header)`，不能套用原生 `.Columns` 或 `DataGridTextColumn` |
| 树形 / 属性编辑 | `snet:TreeListBox` / `snet:PropertyControl` / `snet:PropertyGrid` | `HierarchySource`、`ChildrenPath` / `BasicsData` / `SelectedObject` |
| 颜色 / 文件 / 目录 | `snet:ColorPicker` / `snet:FilePicker` / `snet:DirectoryPicker` | `SelectedColor` / `FilePath` / `Directory` |
| 弹层 / 链接 | `snet:PopupBox` / `snet:LinkBlock` | `PopupTemplate` / `Text`、`NavigateUri` |
| LED / 分页 / 托盘 | `snet:LedGaugeControl` / `snet:PageBarControl` / `snet:NotifyIcon` | 按本技能对应章节的真实属性 |
| 导航 / 搜索建议 | `wpfui:NavigationView` / `wpfui:AutoSuggestBox` | `MenuItemsSource`、`FooterMenuItemsSource` / `PlaceholderText`；Snet 没有同类顶层控件 |
| 分组卡片 | `wpfui:Card` / `wpfui:CardExpander` | 使用卡片中的 StackPanel + `snet:TextBlockEx` 标题；不生成原生 GroupBox |
| 密码 / 进度 | `wpfui:PasswordBox` / `wpfui:ProgressRing` | Snet 没有同类独立交互控件 |
| 通知 / 页签 | `wpfui:InfoBar` / `wpfui:TabView` | 不以原生同类控件回退 |
| 消息 / 自定义对话框 | Snet `MessageBox.Show` / `DialogHandler.ShowAsync` | 使用 WindowBase 现有宿主及队列，不能任意新建同名 DialogHost |

`snet:DataGrid`、`snet:PropertyGrid`、ColorPicker 等独立使用的样式合并见 §6.2。`wpfui:` 控件资源已由 Snet 深浅主题合并。`NotifyIcon.Menu` 的真实类型仍是原生 `ContextMenu`，不是 Wpf.Ui 控件；本技能生成的新界面不创建它，使用托盘左键恢复主窗口，再用主窗口中的 Snet 按钮提供操作。

## 使用与验收

已有项目沿用窗口基类、主题、国际化、ViewModel、控件和交互约定。局部修复保护相邻操作。仅在整体视觉方向或功能无法确定时集中确认。
只读审查依据代码和现有证据报告问题及未验项，跳过构建、启动和截图。修改后实际验证目标交互、绑定、焦点、语言及主题切换。无法运行时说明原因和剩余验收。

优先复用已有信息。只集中询问影响目标、契约或授权的缺失项。安装示例中的版本为验证基线，现有项目按实际引用和宿主兼容性选择。

## 按需查阅

- [功能、需求参数与快速开始](references/setup.md)
- [§1–2 窗口与 MVVM](references/window-mvvm.md)
- [§3–4 主题和多语言](references/themes-localization.md)
- [§5 内置控件](references/controls.md)
- [§6 属性编辑与子控件](references/property-grid.md)
- [§7–9 拖放、消息框和托盘](references/drag-dialogs.md)
- [§10 采集面板](references/monitor-panel.md)
- [§11–13 资源、自定义控件和排障](references/resources.md)
- [§14–15 Debug 导航、换肤、多开与模板选择](references/navigation.md)
- [§16–17 异常处理和日志](references/runtime.md)
- [§18–21 文件对话框、FFmpeg、SVG、OPC UA](references/tools.md)
- [§22–23 应用架构与插件热插拔](references/plugin-host.md)
- [Daq 共享图谱、WebView2、速率和大规模时间线](references/daq-graph.md)
- [§24–26 图表、系统监控与粒子效果](references/charts-monitoring.md)
- [§27–29 单实例、控制台与地址解析](references/utilities.md)
- [版本历史](references/history.md)
