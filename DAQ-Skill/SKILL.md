---
name: daq-skill
description: 使用 Snet 现有 IDaq 驱动实现设备连接、地址配置、读写、订阅和采集转发。新增驱动用 plugindev-skill。
metadata:
  version: 1.0.1.22
  hermes:
    tags: [daq, iot, plc, industrial-automation, modbus, siemens, opc-ua, iec61850, iec60870, mqtt, kafka]
    related_skills: [mq-skill, plugindev-skill, wpfui-skill]
    homepage: https://shunnet.top
---

# DAQ-Skill — 工业物联网数据采集技能

> **运行环境：** .NET 10.0 / .NET 11.0 SDK（按目标框架选择），所有 NuGet 包通过 `dotnet add package` 安装

## 使用与验收

从现有配置确定设备型号、通道、地址、数据类型和采集周期。示例可用标注的占位值。仅在要求转发时核对目标和格式，真实操作前确认目标与授权。
在 Snet.Iot.Debug 使用采集模板时，先查[独立调试会话和 Sim 示例](references/events.md)第 13.1 节，核对配置实例、逐点质量、回调和释放。OPC DA HTTP 两端的参数见[协议选择](references/plc-opc.md)。页面接线和多开交给 `wpfui-skill`。
在 Daq 宿主内先区分临时试读、常驻订阅和借用连接。复用 `PluginHandlerCore` 与 `DqaHandler`，WPF 交互用 `wpfui-skill`，消息投递用 `mq-skill`。
沿用项目 IDaq 生命周期、异步调用、取消和释放契约。核对 ProtocolType 与驱动、地址单位及实际响应。区分读值、质量、订阅回调、重连和写后读回结果。按范围验证并释放测试资源。

优先复用已有信息。只集中询问影响目标、契约或授权的缺失项。安装示例中的版本为验证基线，现有项目按实际引用和宿主兼容性选择。

## 按需查阅

- [Daq 宿主 · 试读、订阅与停采](references/daq-host.md)
- [输入示例](references/scenarios-intro.md)
- [异步架构](references/async.md)
- [安装与依赖](references/packages.md)
- [采集和转发参数](references/inputs.md)
- [§1 核心架构](references/architecture.md)
- [§2 采集场景与代码模板](references/scenarios.md)
- [§3 AddressMq 转发](references/forwarding.md)
- [§4 数据模型](references/models.md)
- [§5 协议映射](references/protocols.md)
- [§6 地址格式](references/addresses.md)
- [§7.1–7.5 西门子、Modbus、OPC、三菱与模拟库](references/plc-opc.md)
- [§7.6 数据库](references/database.md)
- [§7.7 TEP](references/tep.md)
- [§7.8 电力协议](references/power.md)
- [§7.9–7.12 Kossi、东方马达、宇电和内置协议](references/other-drivers.md)
- [§8 消息中间件](references/messaging.md)
- [§9–11 日志、WebAPI 和故障排查](references/operations.md)
- [§12–14 事件、实践与关联技能](references/events.md)
- [版本历史](references/history.md)
