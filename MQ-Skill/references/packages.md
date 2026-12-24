## NuGet 引用规范

> **⚠️ 以下规则在生成代码时必须遵守，违反会导致编译或运行时错误。**

### 版本号：必须指定

源码 Core/Model/Log/Utility 当前目标为 `net10.0;net11.0`；Core 的 System.IO.Ports 与 Microsoft.Extensions.* 使用 `11.0.1`，宿主/插件必须版本兼容。版本安装基线只是 NuGet 查询结果，不代表本轮每条源码行为均已用发布包测试。

安装基线 `26.357.1` 已于 2026-12-24 核对 NuGet；源码项目版本 `1.0.0.0` 与内部 `ProjectReference` 是构建配置，不用于安装命令。当前源码行为可能晚于发布包，生成代码时按实际安装包核验，不能把源码更新自动归入该包。

安装命令显式指定兼容的 -v 版本，不用通配符。升级或新增安装时再核实目标版本。

```bash
# ✅ 正确：指定版本号
dotnet add package Snet.Mqtt -v 26.357.1
dotnet add package Snet.Redis -v 26.357.1

# ❌ 错误：不带版本号（使用 * 通配符，运行时报错）
dotnet add package Snet.Mqtt
```

### 传递依赖：只引用中间件包

| 不要手动添加的包 | 原因 |
|------------------|------|
| `Snet.Core` | 中间件包的传递依赖 |
| `Snet.Model` | 中间件包的传递依赖 |
| `Snet.Log` | 中间件包的传递依赖 |
| `Snet.Utility` | 中间件包的传递依赖 |

```bash
# ✅ 正确：只引用中间件包
dotnet add package Snet.Mqtt -v 26.357.1
```

### using 语句 vs NuGet 引用

`using` 是命名空间导入，必须保留（命名空间 ≠ 包名）：

```csharp
using Snet.Mqtt.client;              // ← 来自 Snet.Mqtt 包
using MQTTnet.Protocol;              // ← MqttQualityOfServiceLevel 枚举所在命名空间（QoS 配置时需要）
using Snet.Model.data;               // ← 来自传递依赖 Snet.Model
using Snet.Model.@enum;              // ← ResponseType 等
```

---
