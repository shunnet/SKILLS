## 9. 打包为 Daq ZIP 插件

```powershell
dotnet publish -c Release -o ./publish
Compress-Archive -Path ./publish/* -DestinationPath MyPlugin.zip
# → Daq 工具 → 插件设置 → 上传 ZIP
```

> **DAQ 插件**（第 1-7 章）与 **MQ 插件**（第 8 章）打包方式相同；MQ 插件部署后还需 `config/mq/` 配置文件注册（见 8.6）。

> **部署检查**
> - **DLL 命名**：程序集文件名必须为 `Snet.*.dll` 前缀（如 `Snet.MyPlugin.dll`），否则插件扫描不识别。
> - **MQ 插件位置**：DLL 需在 `AppContext.BaseDirectory/lib/mq/` 目录（`config/mq/` 配置才能解析到程序集）。
> - **单例池上限**：框架单例池硬上限 **255 实例**（`maxInstanceCount = byte.MaxValue`），超出抛异常。
> - **IMq 插件无虚拟地址**：`MqAbstract` 不提供 `VirtualAddressManage`（VAM 仅 DAQ 插件可用）。
> - **配置文件命名**：`config/mq/` 文件名必须含 `.Mq.Config.json` 且中间段含类名（`{命名空间}.{类名}.{SN}.Mq.Config.json`），解析失败会静默跳过。

---

### 隔离装载验收

对来源可信的 ZIP，参考 Daq 的 PluginSettingsModel.cs。先用 PluginArchive.ExtractAsync 解压到独占的空暂存目录，再调用 PluginHandlerCore.ProbePluginAsync，传入暂存目录和预期接口全名。核对返回的插件类型、数量和依赖诊断，空结果视为探测失败。探测会构造实例并卸载临时上下文，不能隔离任意代码。不要覆盖正式注册或现场配置，结束时清理暂存目录。探测通过不代表已验证运行期注册、Web 上传或设备通信。

### 装载与替换的边界

以下框架行为对应 Shunnet@2473ebf，晚于 `26.357.1`。单个插件程序集默认上限为 50 MiB。`PluginLoadContext` 的 `maxAssemblySizeBytes` 可传正数或 `-1`，0 或比 −1 更小的值会抛出 `ArgumentOutOfRangeException`。宿主与插件必须共享同一份接口类型。接口全名相同不保证能赋值，优先排查重复加载的契约程序集。

`PluginOperate.InitPluginAsync` 逐个发布插件。取消会保留已提交项，清理未发布候选项，不能按整批回滚处理。移除开始前支持取消，开始后完成清理。不要在同一管理器的加载或移除回调里重入初始化、卸载或释放操作，这些调用会抛出 `InvalidOperationException`。同一 DLL 的其他插件仍在使用旧上下文时，不能仅凭卸载一个类就判断上下文已释放。

Daq@af4fb7d 的自动下载工具在替换同名发布目录或 ZIP 前，检查根级 `<包名>.Runtime.dll` 和 `<包名>.Runtime.deps.json`。无法识别时保留原件。同卷暂存发布，替换失败尝试恢复原目录。这里的两个标记用于下载工具的覆盖保护。手工上传 ZIP 应按前面的接口探测流程验收。替换或卸载插件只操作当前安装下对应类型根目录的直接子目录，不经过符号链接或目录联接。
