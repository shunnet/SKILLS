---
name: plugindev-skill
description: 为 Snet.Iot.Daq 新增、修改或审查 IDaq 和 IMq 插件，核对框架契约、生命周期、依赖兼容及宿主装载。
metadata:
  version: 1.0.2.18
  hermes:
    tags: [plugin-development, daq, iot, dotnet, contract, code-generation, mq, middleware]
    related_skills: [daq-skill, mq-skill]
    homepage: https://shunnet.top
---

# PluginDev-Skill — Snet Daq 插件开发契约（IDaq + IMq）

> **运行环境：** .NET 10.0 / .NET 11.0 SDK（按目标框架选择），插件引用 `Snet.Core` NuGet 包

## Core 生命周期与插件生成补充

BegOperateAsync直接完成，不主动检查取消；EndOperateAsync内部用CancellationToken.None保证计时/失败日志收尾。插件在实际工作/等待阶段检查token；不要声称所有实现必抛取消异常。抽象DAQ/MQ/通信Dispose通过finally保证基类清理，即使Off抛错。实例池达到上限仍可复用同配置实例，移除登记须同时匹配键和实例身份。

自定义订阅FunctionAsync同一实例不重叠调用，每轮返回新的ConcurrentDictionary<string,AddressValue>或其List及新值对象；TaskNumber是处理分片数，不是并行读数。事件包装器CAS发布快照，同次Invoke顺序等待；多个Invoke仍可能并行。简单插件构造参数InvariantCulture转换失败抛带参数名ArgumentException，不得依赖静默默认值。

## 核心原则

> 根据已明确的业务目标和通信资料选择实现方式。
> **但数据如何封装、方法返回什么类型、生命周期如何管理 —— 这是硬性契约，必须严格遵守。**
>
> **本技能覆盖两类插件：**
> - **IDAq 插件**（第 1-7 章）：数据采集，继承 `DaqAbstract<O,D>`，实现 8 个抽象方法
> - **IMq 插件**（第 8 章）：消息中间件，继承 `MqAbstract<O,D>`，实现 6 个抽象方法

---

## 使用与验收

根据设备协议、SDK 和现有插件确定实现。保留抽象方法、数据标注、OperateResult 和项目的 BegOperateAsync、EndOperateAsync、状态判断与异常收尾。没有设备时继续实现、模拟及其他离线验证，单列实机缺口。
WPF 参数面板核对 `PropertyControl` 与新建、旧配置转换两条路径。确认插件提供真正的公开无参构造，带默认值的单参数构造仍是有参构造。
上传测试交付宿主兼容 ZIP。核对目标框架、共享依赖、程序集名称和注册路径。在隔离目录用 DAQ 真实装载器验证解压、插件发现和加载。分别说明打包、装载、Web 上传及通信结果，不把打包成功当成加载成功。

优先复用已有信息。只集中询问影响目标、契约或授权的缺失项。安装示例中的版本为验证基线，现有项目按实际引用和宿主兼容性选择。

## 按需查阅

- [Daq 宿主 · 配置面板、插件发现与装载排障](references/host-integration.md)
- [宿主与依赖版本](references/packages.md)
- [设备与协议参数](references/inputs.md)
- [§1 继承链](references/inheritance.md)
- [§2 IDaq 方法及生命周期](references/methods.md)
- [§3–5 数据类、订阅和虚拟地址](references/models.md)
- [§6 内置组件](references/components.md)
- [§7 DAQ 完整模板](references/daq-template.md)
- [§8 IMq 契约、ResponseType 和注册](references/mq-contract.md)
- [§9 ZIP 打包与装载约束](references/packaging.md)
- [§10 内置通信类](references/transport.md)
- [§11 现有实现](references/examples.md)
- [版本历史](references/history.md)
