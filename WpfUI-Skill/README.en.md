# WpfUI-Skill — Modern WPF UI Development Skill

**Version:** 1.0.1.19
**Author:** Shun
**License:** MIT

🌐 [中文 README](README.md) | [English README](README.en.md)

## 🎯 Positioning

🖥️ **UI development** — build modern desktop applications on the Snet WPF framework

This skill requires `Snet.Windows.Controls` first, then `Wpf.Ui.Controls` only for missing capabilities. Native interactive-control fallback is prohibited. Layout panels and resource/template primitives follow the explicit SKILL.md boundary. Consult [Debug](https://github.com/shunnet/Debug) and [the Daq WPF frontend](https://github.com/shunnet/Daq/tree/main/Snet.Iot.Daq).

## ✨ Capabilities

**Snet.Iot.Debug** · [Navigation, themes and multiple tabs](references/navigation.md) · [Snet controls and properties](references/debug-controls.md) · [View models and logs](references/debug-viewmodel.md) · [Run the Sim window and regression tests](references/debug-checks.md)

[WPF controls, binding and interaction](references/daq-views.md) · [C# commands and configuration](references/daq-backend.md) · [Offline example](references/monitor-panel.md) · [Shared graph](references/daq-graph.md)

- 🧰 **WPF application logic** · Commands and paging, device lifecycle, configuration updates, batched logs and shared graphs
- 🪟 `WindowBase` custom windows (title-bar buttons, DPI awareness, loading animation)
- 🎨 Dark/light theme one-click switch (Material Design + Wpf.Ui)
- 🌍 Chinese/English multi-language (`LocExtension` / `BLoc` markup extensions, runtime hot-switch)
- 🧩 MVVM architecture (`BindNotify` + `InjectionWpf` + `EventCommand`)
- 🎛️ Built-in controls (full): ButtonControl / ComboBoxControl / TextBoxControl / LedGaugeControl / PageBarControl / TextEditorControl / PropertyControl / NotifyIcon / message dialogs
- 🧰 property/wpf sub-controls (20+): ColorPicker / FilePicker / DirectoryPicker / RadioButtonList / SpinControl / FormattingTextBox / HeaderedEntrySlider / TextBoxEx / EditableTextBlock / CheckMark / EnumMenuItem / DockPanelSplitter / StackPanelEx / PopupBox / LinkBlock / PropertyGrid / DataGrid (embedded) / TreeListBox / ItemsBag / PropertyDialog / WizardDialog (see references/property-grid.md §6.2)
- 🔧 PropertyGrid property editor (40+ annotations, ColorPicker/FilePicker/DataGrid)
- 🖱️ Drag controls (8-direction resize + drag to move + animated creation)
- 💬 Message dialogs (OK / OKCancel / Yes / YesNo — ⚠️ same name as System.Windows.MessageBox, use an alias; see references/drag-dialogs.md §8)
- 🔔 System tray (NotifyIcon XAML element + Register/click events; TrayManager is internal and not accessible; runtime updates and Closed cleanup)

## 💬 Example Scenarios

```
🗣️ "Create a WPF monitoring panel — dark theme, zh/en switching, data table on the left, property editor on the right"
🗣️ "Build a PLC debugging tool with a connect button, LED status lights, and a parameter configuration panel"
🗣️ "Build a draggable device layout editor with movable and resizable controls"
🗣️ "Build a multi-tab settings window that edits configuration with PropertyGrid"
```

- 💬 `DialogHandler.ShowAsync` custom dialogs with per-window hosts and the shared message-box queue; see references/drag-dialogs.md §8 for close/retemplate/cancellation semantics

## 📄 Files

- Install the entire folder, including `SKILL.md`, `references/` and `assets/`. The runnable WPF probe lives in `assets/DebugSimProbe/`.
