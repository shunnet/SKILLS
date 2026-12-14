## 🎨 第三章：主题系统

### SkinHandler 皮肤管理

```csharp
using Snet.Windows.Core.handler;
using Snet.Windows.Core.@enum;

// 获取当前皮肤（仅同步；SkinHandler 不支持异步操作）
SkinType current = SkinHandler.GetSkin();

// 设置皮肤
SkinHandler.SetSkin(SkinType.Dark);   // 深色
SkinHandler.SetSkin(SkinType.Light);  // 浅色
```

**持久化：** 皮肤设置自动保存到 `{AppContext.BaseDirectory}/config/skin.json`。

**事件通知：**
```csharp
// 同步事件
SkinHandler.OnSkinEvent += (sender, e) =>
{
    Console.WriteLine($"皮肤切换到: {e.Skin}");   // 事件参数属性为 Skin（非 SkinType）
};

// 异步事件（自动顺序执行多个异步处理器）
SkinHandler.OnSkinEventAsync += async (sender, e) =>
{
    await Task.Delay(100);
    Console.WriteLine($"主题已切换: {e.Skin}");
};
```

### 主题资源

| 资源 Key | 用途 |
|:---|:---|
| `WindowBackgroundBrush` | 窗口背景色 |
| `CaptionActiveBackgroundBrush` | 标题栏背景渐变 |
| `TitleForeground` | 标题字体颜色 |
| `VerBackgroundBrush` | 底部版本栏背景 |
| `ImageColor` | 图标颜色 |
| `ButtonMouseOverBackground` | 按钮悬停背景 |
| `CloseButtonMouseOverBackground` | 关闭按钮悬停背景（粉红色） |

### 自定义皮肤颜色

在 `App.xaml` 的 `WindowBaseStyle` 应用前覆盖资源：

```xml
<SolidColorBrush x:Key="WindowBackgroundBrush" Color="#1E1E2E" />
<SolidColorBrush x:Key="TitleForeground" Color="#CDD6F4" />
```

---

## 🌍 第四章：多语言系统

### LanguageHandler 语言管理

```csharp
using Snet.Windows.Core.handler;
using Snet.Model.@enum;

// 获取当前语言
LanguageType current = LanguageHandler.GetLanguage();

// 设置语言（Windows 层负责配置持久化、缓存和 WPF Culture；新代码可使用异步版）
await LanguageHandler.SetLanguageAsync(LanguageType.zh);  // 中文
await LanguageHandler.SetLanguageAsync(LanguageType.en);  // 英文

// 获取翻译文本
string? text = LanguageHandler.GetLanguageValue("Hello");
string? text = await LanguageHandler.GetLanguageValueAsync("Hello");

// 使用指定程序集的资源
var model = new LanguageModel("MyApp", "Language", "MyApp.dll");
string? text = LanguageHandler.GetLanguageValue("Hello", model);
```

> **双命名空间：** Windows `LanguageHandler` 提供配置文件、缓存、WPF Culture 和翻译转发；语言事件 `OnLanguageEventAsync` 仍在 `Snet.Core.handler.LanguageHandler`。两个命名空间同时引入时使用全限定名或别名。

### LocExtension XAML 标记扩展

```xml
<!-- 基础用法：通过 Key 查找翻译 -->
<snet:TextBlockEx Text="{snet:Loc Hello}" />

<!-- 带类型转换（如 SolidColorBrush） -->
<snet:TextBlockEx Foreground="{snet:Loc Accent, Converter={StaticResource ColorBrushConverter}}" />

<!-- 强制指定语言 -->
<snet:TextBlockEx Text="{snet:Loc Hello, ForceCulture=zh}" />
```

### BLoc 绑定扩展

```xml
<!-- BLoc 继承自 Binding，可作为绑定源使用 -->
<snet:TextBlockEx Text="{snet:BLoc Hello}" />

<!-- 强制指定语言 -->
<snet:TextBlockEx Text="{snet:BLoc Hello, ForceCulture=zh}" />
```

### 资源文件配置

在 XAML 根元素上声明默认程序集和字典：

```xml
<snet:WindowBase
    xmlns:snet="https://snet.cn"
    xmlns:wpfui="http://schemas.lepo.co/wpfui/2022/xaml"
    xmlns:b="http://schemas.microsoft.com/xaml/behaviors"
    snet:ResxLocalizationProvider.DefaultAssembly="MyApp"
    snet:ResxLocalizationProvider.DefaultDictionary="Language"
    ...>
```

对应的 `.resx` 资源文件：
```
Language.resx         (默认 — 中文)
Language.en.resx      (英文翻译)
```

---
