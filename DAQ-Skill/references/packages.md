## NuGet 引用规范

> **⚠️ 以下规则在生成代码时必须遵守，违反会导致编译或运行时错误。**

### 版本号：必须指定

源码 Core/Model/Log/Utility 当前目标为 `net10.0;net11.0`；Core 的 System.IO.Ports 与 Microsoft.Extensions.* 使用 `11.0.1`，宿主/插件必须版本兼容。版本安装基线只是 NuGet 查询结果，不代表本轮每条源码行为均已用发布包测试。

安装基线 `26.342.1` 已于 2026-12-14 核对 NuGet；源码项目版本 `1.0.0.0` 与内部 `ProjectReference` 是构建配置，不用于安装命令。当前源码行为可能晚于发布包，生成代码时按实际安装包核验，不能把源码更新自动归入该包。

所有 `dotnet add package` 命令**必须**带 `-v` 版本号，**禁止使用 `*` 通配符**（运行时会报版本冲突错误）。

新增或升级时在 NuGet 核实目标包的可用版本和兼容性，已有项目按实际引用核对。

示例：
- `https://www.nuget.org/packages/Snet.Siemens` → 最新版本
- `https://www.nuget.org/packages/Snet.Modbus` → 最新版本
- `https://www.nuget.org/packages/Snet.Mqtt` → 最新版本

```bash
# ✅ 正确：指定版本号
dotnet add package Snet.Siemens -v 26.342.1
dotnet add package Snet.Mqtt -v 26.342.1

# ❌ 错误：不带版本号（使用 * 通配符，运行时报错）
dotnet add package Snet.Siemens
dotnet add package Snet.Mqtt
```

### 传递依赖：只引用顶层驱动包

各驱动包已内置传递依赖，**只需引用顶层驱动包 + MQ 包**，以下库会自动引入，**不要手动添加：**

| 不要手动添加的包 | 原因 |
|------------------|------|
| `Snet.Core` | 所有驱动包的传递依赖 |
| `Snet.Model` | 所有驱动包的传递依赖 |
| `Snet.Log` | 所有驱动包的传递依赖 |
| `Snet.Utility` | 所有驱动包的传递依赖 |
| `Snet.Driver` | 仅实际引用它的PLC协议包带入；Sim/TEP/DB等Core依赖链不自动包含Driver |

```bash
# ✅ 正确：只引用驱动包 + MQ 包
dotnet add package Snet.Siemens -v 26.342.1
dotnet add package Snet.Mqtt -v 26.342.1

# ❌ 错误：多引用了传递依赖包
dotnet add package Snet.Siemens -v 26.342.1
dotnet add package Snet.Mqtt -v 26.342.1
dotnet add package Snet.Core -v 26.342.1      # 不需要！
dotnet add package Snet.Model -v 26.342.1     # 不需要！
dotnet add package Snet.Log -v 26.342.1       # 不需要！
dotnet add package Snet.Utility -v 26.342.1   # 不需要！
```

### using 语句 vs NuGet 引用

`using` 是 C# 命名空间导入，不是 NuGet 引用。代码中的 `using Snet.Log;` 等语句**必须保留**（库的命名空间不等于包名）：

```csharp
// ✅ 这些 using 语句必须保留（命名空间导入）
using Snet.Siemens;          // ← 来自 Snet.Siemens 包
using Snet.Mqtt.client;      // ← 来自 Snet.Mqtt 包
using Snet.Model.data;       // ← 来自传递依赖 Snet.Model
using Snet.Log;              // ← 来自传递依赖 Snet.Log
using Snet.Utility;          // ← 来自传递依赖 Snet.Utility
```

---
