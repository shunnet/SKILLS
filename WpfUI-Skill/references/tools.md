## 📂 第十八章：文件对话框

`Win32Handler` 提供Windows 文件打开和目录选择对话框，支持单文件类型过滤。保存到用户指定文件可参考 Debug 现有的 `SaveFileDialog` 流程。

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

### 导入和导出要分开处理

- Debug 的 `OpcUaServiceModel.IncDotCoreAsync` 先检查已打开文件流的大小（10 MiB），再读节点树。`view/iec/IecWorkspaceModel.Actions.cs` 的离线模型导入限制为 64 MiB，用带令牌的 `JsonSerializer.DeserializeAsync`，检查逻辑设备集合，再应用模型。两处上限是各自的业务选择。导入离线描述不能推断现场设备已连接。
- 先解析和校验候选对象，成功后再修改当前模型。若参数工厂捕获了旧对象，仅替换界面属性会让下次连接仍用旧参数。见[驱动工厂](navigation.md)和[页签后端](debug-viewmodel.md)。
- 下面是 Debug 的 `view/iec/DemoModels.cs` 中 `DemoData.ExportFileAsync` 的写法，依赖 `System.IO`。在用户已同意替换目标的场景使用。先独占创建同目录临时文件，写完、关闭、复查取消后才替换。不允许覆盖时改用无覆盖的 `File.Move`。

```csharp
internal static async Task ExportFileAsync(string destination, Func<Stream, Task> write, CancellationToken token)
{
    token.ThrowIfCancellationRequested();
    string temporary = destination + ".part-" + Guid.NewGuid().ToString("N");
    var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
    try
    {
        await using (output) await write(output);
        token.ThrowIfCancellationRequested();
        File.Move(temporary, destination, true);
    }
    finally { File.Delete(temporary); }
}
```

压缩诊断包时还要排除目标包、正在写的临时文件、旧压缩包和重解析点。用 `IecUtilityTests` 覆盖写入中止、写入失败、同目录打包和原件保留。

## 🎬 第十九章：FFmpeg GIF 转换器

`GifHandler` 基于 FFmpeg 将视频文件转换为高质量 GIF（palettegen + paletteuse 滤镜）。

### 使用方式

```csharp
using Snet.Iot.Debug.handler;   // GifHandler 位于 Snet.Iot.Debug 应用项目，非 WpfMUI 库

// 每个转换任务独享回调。宿主保留任务和令牌源用于关闭时取消。
using var gifHandler = new GifHandler();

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

`RunConverterAsync` 不覆盖已有目标。缺少 FFmpeg、找不到输入或目标已存在时返回 false。操作取消会回收本次转换进程。每个独立页签要隔离进度和结束回调，避免覆盖共享实例上的委托。参照 `GifModel.StartConvertAsync`、`DisposeAsync` 和 `GifHandler.ConvertAsync`。记录本轮任务和令牌源，锁内只做同步状态交接，等待放在锁外。用 `ArgumentList` 传路径，持续读错误流，取消时结束本轮进程树并等候退出。仅在正常退出且临时文件非空后发布结果。回归用含空格路径、同名目标和转换中取消。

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

### Debug 的 SVG 绑定片段

在 `view/Svg.xaml` 的资源和本地化上下文中分区放置。`SvgModel.TransitionAsync` 先清除旧输出，校验输入，再检查转换结果是否包含 `GeometryDrawing`。用上次成功、这次无效的连续输入验证不会复制旧结果。

```xml
<snet:TextBoxControl Hint="{snet:Loc 名称}" Icon="{DynamicResource GroupName}" Text="{Binding Name}" />
<snet:TextBoxControl Hint="{snet:Loc 注释}" Icon="{DynamicResource Calibration}" Text="{Binding Annotation}" />
<snet:TextBoxControl Hint="{snet:Loc 颜色}" Icon="{DynamicResource TirePressure}" Text="{Binding Color}" />
<snet:ButtonControl Content="{snet:Loc 转换}" Icon="{DynamicResource Transition}" Command="{Binding Transition}" />
<snet:ButtonControl Content="{snet:Loc 复制}" Icon="{DynamicResource Copy}" Command="{Binding Copy}" />
<snet:TextBoxEx Text="{Binding InputData, UpdateSourceTrigger=PropertyChanged}" AcceptsReturn="True"
    MoveFocusOnEnter="False" UpdateBindingOnEnter="False" VerticalScrollBarVisibility="Auto" />
<snet:TextBoxEx Text="{Binding OutData, Mode=OneWay}" IsReadOnly="True" AcceptsReturn="True"
    VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Auto" />
```

## 第二十一章　OPC UA 节点浏览、分页与导出

这些类型来自 [Debug 应用](https://github.com/shunnet/Debug/tree/b3663a9b6ea5efac8fbff06168bb13409af24ecd/Snet.Iot.Debug)。复用时引用实际模型，避免把应用类型当作 WPF 控件库的公开 API。

| 症状 | 源码与修复 |
| --- | --- |
| 同时选中、展开或滚动后节点重复 | `viewModel/OpcUaNodeBrowsingModel.GetNodeInformAsync` 复用同一节点的 `PendingPage`。`IsFetching` 表示请求在途，历史字段 `IsLoading` 在此处实际表示已到最后一页。加载成功后再递增页号 |
| 换了节点还显示旧详情 | `TreeView_SelectedItemChangedAsync` 先清空详情，保留客户端、当前选中节点和会话令牌。异步读取后、提交集合前再检查。详情行来自 `model/OpcUaNodeBrowseMessageStructuralBody.cs`，包含地址、值、类型、访问级别和描述 |
| 树清空后切换主题越来越慢 | `model/OpcUaNodeBrowseStructuralBody.cs` 构造时订阅静态主题事件。移除占位节点、取消加载丢弃未提交行、断开清树时均需 `Dispose`，对子树递归解除事件 |
| 导出只有部分节点或残留半份文件 | `CanExport` 排除占位、在途、未翻完的子树。`ExportPairAsync` 先分别暂存树和地址 JSON，再按顺序发布。第二个目标冲突时仅撤回本轮新建的第一份，保留原文件。该回滚不提供跨文件的崩溃原子性 |

### 分页偏移与边界

`handler/PageHandler.cs` 接收 `List<Opc.Ua.ReferenceDescription>`，页号从 0 开始。下面是等价的边界检查与取页片段。先转换再乘，超出范围返回空页，`model/PagedResult.cs` 的 `IsLastPage` 也使用长整型运算。若外部页码从 1 开始，只在调用边界转换一次。

```csharp
ArgumentNullException.ThrowIfNull(source);
ArgumentOutOfRangeException.ThrowIfNegative(pageIndex);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
long skip = (long)pageIndex * pageSize;
var items = skip >= source.Count
    ? new List<ReferenceDescription>()
    : source.Skip((int)skip).Take(pageSize).ToList();
```

这里对一次取得的列表做本地分页。评估大地址空间时另测驱动枚举成本，不能由 UI 一次只显示一页推断网络也只拉了一页。用 `PagingTests`、`OpcUaNodeExportTests` 验证负数、乘法溢出、空子列表、未加载子树和目标冲突。
