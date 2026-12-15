## NuGet 引用规范

> **⚠️ 以下规则在生成代码时必须遵守，违反会导致编译或运行时错误。**

### 版本号：必须指定

源码 Core/Model/Log/Utility 当前目标为 `net10.0;net11.0`；Core 的 System.IO.Ports 与 Microsoft.Extensions.* 使用 `11.0.1`，宿主/插件必须版本兼容。版本安装基线只是 NuGet 查询结果，不代表本轮每条源码行为均已用发布包测试。

安装基线 `26.342.1` 已于 2026-12-14 核对 NuGet；源码项目版本 `1.0.0.0` 与内部 `ProjectReference` 是构建配置，不用于安装命令。当前源码行为可能晚于发布包，生成代码时按实际安装包核验，不能把源码更新自动归入该包。

插件装载器将 `Opc.Ua.*` 与 `Microsoft.Extensions.*` 交由宿主默认 AssemblyLoadContext 解析；共享依赖必须版本兼容，不允许从插件目录私有回退。升级 OPC SDK 后应一起更新宿主并重启，避免类型身份和方法签名不匹配。

所有 `dotnet add package` 命令**必须**带 `-v` 版本号，**禁止使用 `*` 通配符**（运行时会报版本冲突错误）。

新增或升级时在 NuGet 核实目标包的可用版本和兼容性，已有项目按实际引用核对。

```bash
# ✅ 正确：指定版本号
dotnet add package Snet.Core -v 26.342.1

# ❌ 错误：不带版本号（使用 * 通配符，运行时报错）
dotnet add package Snet.Core
```

### 传递依赖：只引用顶层包

插件开发通常只需引用 `Snet.Core`（提供 `DaqAbstract`、`CoreUnify`、`IDaq` 等基类和接口），
当前源码的传递链为 Core→Model→Log/Utility（内部 ProjectReference）；Snet.Driver 不在此链中。直接使用 Driver 类型时应按实际包/项目图显式引用，不能假定 Core 会自动引入它。

底层Driver自定义派生类须迁移 `GetLogTextFromBinary(PipeSession session, byte[] content, bool send)` 三参数签名；DeviceServer的AnalysisLogMessage默认false、仅接收方向追加摘要，扩展点为AnalysisLogMessafeTail（按实际拼写）。这不是IDaq接口；详见文档core/driver-diagnostics，不把21个公开AdsHelper方法或符号浏览当统一插件接口。

处理用户输入路径并生成文件名时，优先调用 `CoreUnify.SafeFileName(string? path)`：它跨平台识别 `/` 与 `\`，`null`/空字符串返回空字符串，避免插件自行拼接平台相关路径逻辑。

---

`Snet.Opc 26.342.1` 的包清单依赖 OPC UA SDK `2.0.3`，当前源码引用 `2.0.4`。插件与宿主应核对实际解析到的共享程序集。显式路径注册重载和 `FolderPath` 在该包的两个目标框架中均可用。
