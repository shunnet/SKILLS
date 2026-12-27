## 9. 打包为 Daq ZIP 插件

从插件项目目录运行。以下以支持 `net11.0` 的项目为例，先对照目标宿主及插件的目标框架。Windows 专用插件按实际 TFM 调整，确认宿主兼容。交付前从新的输出目录核对根层 DLL、第三方依赖及共享契约。

```powershell
$root = Join-Path ([IO.Path]::GetTempPath()) ("snet-plugin-" + [Guid]::NewGuid().ToString("N"))
$output = Join-Path $root 'publish'
dotnet publish -c Release -f net11.0 -o $output
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }
$zip = Join-Path $root 'MyPlugin.zip'
Compress-Archive -Path (Join-Path $output '*') -DestinationPath $zip -ErrorAction Stop
Write-Output $zip
```

> **DAQ 插件**（第 1-7 章）与 **MQ 插件**（第 8 章）打包方式相同。上传后在 DAQ 宿主中添加配置并绑定项目，见 [宿主联调](host-integration.md)。单独运行 `MqOperate` 的配置见 [§8.6](mq-contract.md)。

> **部署检查**
> - **DLL 命名**：程序集文件名必须为 `Snet.*.dll` 前缀（如 `Snet.MyPlugin.dll`），否则插件扫描不识别。
> - **安装位置**：DAQ 宿主将 ZIP 安装到当前数据根目录的 `lib/daq/<包名>` 或 `lib/mq/<包名>`，启动时按 `config/ui/PluginList.json` 加载。
> - **单例池上限**：框架单例池硬上限 **255 实例**（`maxInstanceCount = byte.MaxValue`），超出抛异常。
> - **IMq 插件无虚拟地址**：`MqAbstract` 不提供 `VirtualAddressManage`（VAM 仅 DAQ 插件可用）。
> - **配置文件命名**：沿用清单的 `ConfigFormat`，例如 `{命名空间}.{类名}.{SN}.Mq.Config.json`。参数里的 SN 可以含点，优先读参数原值。

---

### 隔离装载验收

只对可信 ZIP 运行。在已引用 `Snet.Iot.Daq.Core` 的隔离测试工程中使用下面的方法，引用 `System.IO`。`zip` 由测试夹具提供，`staging` 为当前测试独占的空目录，由夹具在 `finally` 里清理。`using Snet.Iot.Daq.Core.handler;` 提供两个宿主入口，`using Snet.Model.@interface;` 提供插件接口。若只期望某几个类，继续比较返回的 `Model` 与预期清单。

```csharp
/// <summary>验证压缩包能被宿主按指定插件类型发现，不写入正式注册表。</summary>
static async Task VerifyPluginAsync(string zip, string staging, bool isMq, CancellationToken token)
{
    await PluginArchive.ExtractAsync(zip, staging, token);
    var contract = isMq ? typeof(IMq) : typeof(IDaq);
    var found = await PluginHandlerCore.ProbePluginAsync(staging, contract.FullName!, token);
    if (found.Count == 0)
        throw new InvalidDataException($"No implementation of {contract.Name} was found.");
}
```

同步查看插件类型、数量和依赖诊断。探测会构造实例并卸载临时上下文，不能隔离任意代码。不要覆盖正式注册或现场配置，结束时清理暂存目录。探测通过不代表已验证运行期注册、Web 上传或设备通信。

### 装载与替换的边界

以下框架行为对应 Shunnet@2473ebf，晚于 `26.357.1`。单个插件程序集默认上限为 50 MiB。`PluginLoadContext` 的 `maxAssemblySizeBytes` 可传正数或 `-1`，0 或比 −1 更小的值会抛出 `ArgumentOutOfRangeException`。宿主与插件必须共享同一份接口类型。接口全名相同不保证能赋值，优先排查重复加载的契约程序集。

`PluginOperate.InitPluginAsync` 逐个发布插件。取消会保留已提交项，清理未发布候选项，不能按整批回滚处理。移除开始前支持取消，开始后完成清理。不要在同一管理器的加载或移除回调里重入初始化、卸载或释放操作，这些调用会抛出 `InvalidOperationException`。同一 DLL 的其他插件仍在使用旧上下文时，不能仅凭卸载一个类就判断上下文已释放。

Daq@af4fb7d 的自动下载工具在替换同名发布目录或 ZIP 前，检查根级 `<包名>.Runtime.dll` 和 `<包名>.Runtime.deps.json`。无法识别时保留原件。同卷暂存发布，替换失败尝试恢复原目录。这里的两个标记用于下载工具的覆盖保护。手工上传 ZIP 应按前面的接口探测流程验收。替换或卸载插件只操作当前安装下对应类型根目录的直接子目录，不经过符号链接或目录联接。
