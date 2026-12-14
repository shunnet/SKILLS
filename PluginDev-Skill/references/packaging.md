## 9. 打包为 Daq ZIP 插件

```bash
dotnet publish -c Release -o ./publish
Compress-Archive -Path ./publish/* -DestinationPath MyPlugin.zip
# → Daq 工具 → 插件设置 → 上传 ZIP
```

> **DAQ 插件**（第 1-7 章）与 **MQ 插件**（第 8 章）打包方式相同；MQ 插件部署后还需 `config/mq/` 配置文件注册（见 8.6）。

> **⚠️ 部署隐含约束（违反任一即静默失败）：**
> - **DLL 命名**：程序集文件名必须为 `Snet.*.dll` 前缀（如 `Snet.MyPlugin.dll`），否则插件扫描不识别。
> - **MQ 插件位置**：DLL 需在 `AppContext.BaseDirectory/lib/mq/` 目录（`config/mq/` 配置才能解析到程序集）。
> - **单例池上限**：框架单例池硬上限 **255 实例**（`maxInstanceCount = byte.MaxValue`），超出抛异常。
> - **IMq 插件无虚拟地址**：`MqAbstract` 不提供 `VirtualAddressManage`（VAM 仅 DAQ 插件可用）。
> - **配置文件命名**：`config/mq/` 文件名必须含 `.Mq.Config.json` 且中间段含类名（`{命名空间}.{类名}.{SN}.Mq.Config.json`），解析失败会静默跳过。

---

### 隔离装载验收

对来源可信的 ZIP，参考 Daq 的 PluginSettingsModel.cs。先用 PluginArchive.ExtractAsync 解压到独占的空暂存目录，再调用 PluginHandlerCore.ProbePluginAsync，传入暂存目录和预期接口全名。核对返回的插件类型、数量和依赖诊断，空结果视为探测失败。探测会构造实例并卸载临时上下文，不能隔离任意代码。不要覆盖正式注册或现场配置，结束时清理暂存目录。探测通过不代表已验证运行期注册、Web 上传或设备通信。
