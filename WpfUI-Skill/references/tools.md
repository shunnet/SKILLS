## 📂 第十八章：文件对话框

`Win32Handler` 提供原生 Windows 文件打开/保存/目录选择对话框，支持文件类型过滤。

### 选择文件

```csharp
using Snet.Windows.Controls.handler;

// 选择文件（第二参 selectFolder=false 表示选文件，返回 string，取消时返回 string.Empty）
var filters = new Dictionary<string, string>
{
    { "JSON 文件 (*.json)", "*.json" },
    { "所有文件 (*.*)", "*.*" },
};
string filePath = Win32Handler.Select("请选择文件", selectFolder: false, filters);
// 注意：仅单文件选择，不支持多选
```

### 选择文件夹

```csharp
string folderPath = Win32Handler.Select("请选择文件夹", selectFolder: true);
```

### 导入/导出模式示例

```csharp
// 导出 JSON 配置
public async Task ExportAsync()
{
    string path = Win32Handler.Select("请选择保存目录", selectFolder: true);
    if (!string.IsNullOrEmpty(path))
    {
        string file = Path.Combine(path,
            $"Config[{DateTime.Now:yyyyMMddHHmmss}].json");
        File.WriteAllText(file, ConfigData.ToJson());
        await InfoEventLogShow("导出成功");
    }
}

// 导入 JSON 配置
public async Task ImportAsync()
{
    string? file = Win32Handler.Select("请选择配置文件", false,
        new() { { "JSON (*.json)", "*.json" } });
    if (!string.IsNullOrEmpty(file))
    {
        var data = File.ReadAllText(file).ToJsonEntity<T>();
        if (data != null)
            BasicsData = data;
    }
}
```

---

## 🎬 第十九章：FFmpeg GIF 转换器

`GifHandler` 基于 FFmpeg 将视频文件转换为高质量 GIF（palettegen + paletteuse 滤镜）。

### 使用方式

```csharp
using Snet.Iot.Debug.handler;   // GifHandler 位于 Snet.Iot.Debug 应用项目，非 WpfMUI 库

var gifHandler = GifHandler.Instance();

// 监听输出行（显示 FFmpeg 进度信息）
gifHandler.OnResponse = (line) =>
{
    Console.WriteLine($"FFmpeg: {line}");
    return Task.CompletedTask;
};

// 监听转换结束
gifHandler.OnEnd = (success) =>
{
    if (success)
        Console.WriteLine("GIF 转换完成！");
    else
        Console.WriteLine("转换失败");
};

// 指定 FFmpeg 路径（默认: AppContext.BaseDirectory/lib/ffmpeg/ffmpeg.exe）
gifHandler.FFmpegTool = @"C:\Tools\ffmpeg.exe";

// 执行转换
using var cancellation = new CancellationTokenSource();
bool ok = await gifHandler.RunConverterAsync("input.mp4", "output.gif", cancellation.Token);
```

`RunConverterAsync` 不覆盖已有目标。缺少 FFmpeg、找不到输入或目标已存在时返回 false。操作取消会回收本次转换进程。每个独立页签要隔离进度和结束回调，避免覆盖共享实例上的委托。

### 转换参数

```csharp
// 内部使用的 FFmpeg 命令（无需手动设置）：
// ffmpeg -nostdin -n -i "input.mp4" -filter_complex
//   "fps=25,split [a][b];[a] palettegen=stats_mode=diff [p];[b][p] paletteuse=dither=bayer"
//   "<本轮临时文件>.gif"
```

---

## 🎨 第二十章：SVG 代码转换器

`SvgHandler.SvgCodeConverter` 将原始 SVG 内容转换为 WPF 兼容的 DrawingImage XAML 代码。

### 使用方式

```csharp
using Snet.Utility;

// 输入参数
string name = "MyIcon";          // 图标名称
string annotation = "我的图标";   // 注释
string svgContent = "<svg>...</svg>"; // 原始 SVG
string color = "{DynamicResource ImageColor}"; // 颜色绑定

// 转换
if (SvgHandler.SvgCodeConverter(name, annotation, svgContent, out string xamlCode, color))
{
    // xamlCode 即为可用的 DrawingImage XAML，可直接粘贴到 ResourceDictionary
    Console.WriteLine(xamlCode);
}
```

### 完整 SvgView 示例

```xml
<!-- 参数区 -->
<snet:TextBoxControl Hint="名称" Text="{Binding Name}" />
<snet:TextBoxControl Hint="注释" Text="{Binding Annotation}" />
<snet:TextBoxControl Hint="颜色" Text="{Binding Color}" />
<snet:ButtonControl Content="转换" Command="{Binding Transition}" />
<snet:ButtonControl Content="复制" Command="{Binding Copy}" />

<!-- 输入区 -->
<snet:TextBoxEx Text="{Binding InputData}" AcceptsReturn="True" MoveFocusOnEnter="False" UpdateBindingOnEnter="False" />

<!-- 输出区 -->
<snet:TextBoxEx Text="{Binding OutData}" AcceptsReturn="True" MoveFocusOnEnter="False" UpdateBindingOnEnter="False" IsReadOnly="True" />
```

---

## 🌳 第二十一章：OPC UA 节点浏览数据模型

> **⚠️ Debug 应用代码，非 WpfMUI 库 API**（命名空间 `Snet.Iot.Debug.model`，源码 F:/Snet/Debug/Snet.Iot.Debug/model/）。用于构建 OPC UA 树形节点浏览器的结构化数据模型。

### OpcUaNodeBrowseStructuralBody

```csharp
// F:/Snet/Debug/Snet.Iot.Debug/model/OpcUaNodeBrowseStructuralBody.cs
// 继承 BindNotify（MVVM 属性通知），皮肤切换时按 IconKey 自动刷新图标
public class OpcUaNodeBrowseStructuralBody : BindNotify
{
    public int PageIndex { get; set; }          // 分页索引
    public bool IsLoading { get; set; }         // 加载中
    public string IconKey { get; set; } = "";   // 图标资源 key
    public object Icon { get; set; }            // 图标（皮肤切换自动按 IconKey 重取）
    public string Name { get; set; }            // 节点名称
    public object NodeID { get; set; }          // 节点 ID
    public string Count { get; set; }           // 子节点数量（字符串）
    public ObservableCollection<OpcUaNodeBrowseStructuralBody> Children { get; set; } = new();
}
```

### OpcUaNodeBrowseMessageStructuralBody

```csharp
// F:/Snet/Debug/Snet.Iot.Debug/model/OpcUaNodeBrowseMessageStructuralBody.cs
// 消息级别的节点数据（继承 BindNotify）
public class OpcUaNodeBrowseMessageStructuralBody : BindNotify
{
    public int Index { get; set; }              // 序号
    public string Name { get; set; }            // 名称
    public string Address { get; set; }         // 地址
    public string Value { get; set; }           // 值
    public string Type { get; set; }            // 类型
    public string AccessLevel { get; set; }     // 访问级别
    public string Description { get; set; }     // 描述
}
```

### 分页扩展（OPC UA ReferenceDescription）

```csharp
// 对 OPC UA ReferenceDescriptionCollection 进行分页
public static class PageHandler
{
    public static PagedResult<ReferenceDescription> ToPagedResult(
        this ReferenceDescriptionCollection source,
        int pageIndex,
        int pageSize = 25)
    {
        int skip = pageIndex * pageSize;
        var items = skip >= source.Count
            ? new List<ReferenceDescription>()
            : source.Skip(skip).Take(pageSize).ToList();

        return new PagedResult<ReferenceDescription>
        {
            Items = items,
            TotalCount = source.Count,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }
}

// 配合 PageBarControl 实现 OPC UA 节点分页浏览
```

---
