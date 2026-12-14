## 2. 场景驱动代码生成（一句话采集）

### 2.1 场景模板：采集 + MQTT 转发

**用户输入：** "连接西门子S7-1500，IP 192.168.0.1，读取DB1.0（Int32）、DB1.4（Float），通过MQTT转发到127.0.0.1:1883，topic为factory/siemens"

**生成代码：**

> **⚠️ 自动转发前提：** 下方代码中的 `AddressMqParam.ISns` 要生效，必须先创建 `config/mq/Snet.Mqtt.client.MqttClientOperate.mqtt-target.Mq.Config.json` 配置文件（内容见 §1.1 的 JSON 示例）**并把 MQ 驱动 DLL 放入 `lib/mq/`**，MqOperate 才会加载该实例。否则转发报 "实例未找到"——此时请改用下方步骤 4 事件中 `mqClient` 的手动 ProduceAsync（已给出示例代码）。

> **📌 生成代码前，先创建项目并安装 NuGet 包（版本号到 nuget.org 查询）：**
> ```bash
> dotnet new console -n DaqDemo && cd DaqDemo
> dotnet add package Snet.Siemens -v <最新版本>
> dotnet add package Snet.Mqtt -v <最新版本>
> ```
> 只需安装驱动包 + MQ 包，其他库（Core/Model/Log/Utility）作为传递依赖自动引入。
>
> **📌 注意：** 控制台项目需要在 `Program.cs` 顶层使用 `await`，或包裹在 `static async Task Main()` 中。推荐使用 .NET 6.0+ 的顶级语句，直接在文件顶层使用 `await`。

```csharp
using System.Collections.Concurrent;
using Snet.Siemens;
using Snet.Mqtt.client;
using MQTTnet.Protocol;   // MqttQualityOfServiceLevel 枚举所在命名空间
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

// .NET 控制台顶级语句直接支持 await（无需 Main 方法）

#region 日志配置
LogHelper.Get().FolderName = "./logs";
LogHelper.Get().ConsoleOut = true;
#endregion

#region 1. 启动 MQTT 客户端（转发目标）
var mqConfig = new MqttClientData.Basics
{
    SN = "mqtt-target",              // 重要：设置 SN 用于 AddressMqParam.ISns 匹配
    IpAddress = "127.0.0.1",
    Port = 1883,                      // 库默认 6688，需改标准端口
    UserName = null,                   // 默认 "shunnet"，不需要认证时设 null
    Password = null,                   // 默认 "shunnet"，不需要认证时设 null
    ClientID = null,                   // 客户端ID，null 则自动生成随机
    MessageExpirationTime = 86400000,  // 消息过期时间(ms)，默认 24h
    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce, // QoS: AtMostOnce/AtLeastOnce/ExactlyOnce
};
using var mqClient = await MqttClientOperate.InstanceAsync(mqConfig);
var mqResult = await mqClient.OnAsync();
if (!mqResult.Status)
{
    LogHelper.Fatal($"MQTT 连接失败: {mqResult.Message}");
    return;
}
LogHelper.Info("MQTT 客户端已连接");
#endregion

#region 2. 配置 DAQ 采集协议
var daqConfig = new SiemensData.Basics
{
    IpAddress = "192.168.0.1",
    Port = 102,
    ProtocolType = SiemensData.ProtocolType.SiemensS7Net_S1500,
    Rack = 0,
    Slot = 1,
    ConnectTimeOut = 3000,
    ReceiveTimeOut = 3000,
};

using var siemens = await SiemensOperate.InstanceAsync(daqConfig);
var daqResult = await siemens.OnAsync();
if (!daqResult.Status)
{
    LogHelper.Fatal($"西门子连接失败: {daqResult.Message}");
    return;
}
LogHelper.Info("西门子 PLC 已连接");
#endregion

#region 3. 配置采集地址 + 数据转发
Address address = new Address
{
    SN = "工厂产线1",
    AddressArray = new List<AddressDetails>
    {
        new AddressDetails
        {
            SN = "工艺参数",
            AddressName = "DB1.0",
            AddressDataType = DataType.Int32,
            IsEnable = true,
            // ── 数据转发配置（关键！框架自动转发，无需手动编码）──
            AddressMqParam = new AddressMq
            {
                // ISns 格式: "{完整命名空间}.{类名}.{Basics.SN}"
                // 空则广播给所有已打开 MQ 实例
                ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" },
                Topic = "factory/siemens",
                // ContentFormat: {0} = 点位值，可包含地址前缀
                ContentFormat = "DB1.0 = {0}"
            }
        },
        new AddressDetails
        {
            SN = "温度值",
            AddressName = "DB1.4",
            AddressDataType = DataType.Float,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.mqtt-target" },
                Topic = "factory/siemens",
                ContentFormat = "DB1.4 = {0}"
            }
        }
    }
};
#endregion

#region 4. 启动订阅（数据变化自动触发转发）
// 异步信息事件（状态变化/告警）
siemens.OnInfoEventAsync += async (sender, e) =>
{
    if (!e.Status)
        LogHelper.Warning($"事件告警: {e.Message}");
    await Task.CompletedTask;
};

// 异步数据事件（可选：即使有 AddressMqParam 自动转发，也可同时监听）
siemens.OnDataEventAsync += async (sender, e) =>
{
    if (!e.Status) return;
    var data = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
    if (data != null)
    {
        foreach (var kv in data)
        {
            if (kv.Value.Quality == QualityType.Normal)
                LogHelper.Info($"📡 {kv.Key} = {kv.Value.ResultValue}");

            // 【手动转发替代方案】未配置 config/mq 注册时，可在此手动生产：
            // await mqClient.ProduceAsync("factory/siemens", $"{kv.Key} = {kv.Value.ResultValue}");
        }
    }
    await Task.CompletedTask;
};

daqResult = await siemens.SubscribeAsync(address);
if (!daqResult.Status)
{
    LogHelper.Error($"订阅失败: {daqResult.Message}");
    return;
}
LogHelper.Info($"订阅已启动，数据自动转发到 MQTT topic: factory/siemens");
#endregion

#region 5. 保持运行
Console.WriteLine("采集+转发已启动，按任意键停止...");
Console.ReadKey();

await siemens.OffAsync();
await mqClient.OffAsync();
#endregion
```

### 2.2 场景模板：采集 + 多点转发

**用户输入：** "连接Modbus TCP 192.168.0.2:502，读取40001（Int16）、40002（Int16），转发到2个MQTT broker"

> **📌 项目创建：**
> ```bash
> dotnet new console -n DaqDemo && cd DaqDemo
> dotnet add package Snet.Modbus -v <最新版本>
> dotnet add package Snet.Mqtt -v <最新版本>
> ```

```csharp
using System.Collections.Concurrent;
using Snet.Modbus;
using Snet.Driver.Core;  // DataFormat 枚举（来自传递依赖，无需手动安装）
using Snet.Mqtt.client;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using var mq1 = await MqttClientOperate.InstanceAsync(new MqttClientData.Basics
{
    SN = "broker1", IpAddress = "192.168.0.10", Port = 1883,
});
await mq1.OnAsync();

using var mq2 = await MqttClientOperate.InstanceAsync(new MqttClientData.Basics
{
    SN = "broker2", IpAddress = "192.168.0.11", Port = 1883,
});
await mq2.OnAsync();

// Modbus 配置
using var modbus = await ModbusOperate.InstanceAsync(new ModbusData.Basics
{
    IpAddress = "192.168.0.2", Port = 502,
    ProtocolType = ModbusData.ProtocolType.ModbusTcpNet,
    Station = 1, DataFormat = DataFormat.CDAB,
});
await modbus.OnAsync();

// 地址 + 多点转发（AddressMqParam.ISns 指定多个目标）
Address address = new Address
{
    SN = "MultiForward",
    AddressArray = new List<AddressDetails>
    {
        new AddressDetails
        {
            SN = "reg1", AddressName = "40001", AddressDataType = DataType.Int16,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string>
                {
                    "Snet.Mqtt.client.MqttClientOperate.broker1",
                    "Snet.Mqtt.client.MqttClientOperate.broker2",
                },
                Topic = "modbus/registers",
            }
        },
        new AddressDetails
        {
            SN = "reg2", AddressName = "40002", AddressDataType = DataType.Int16,
            IsEnable = true,
            AddressMqParam = new AddressMq
            {
                ISns = new List<string>
                {
                    "Snet.Mqtt.client.MqttClientOperate.broker1",
                    "Snet.Mqtt.client.MqttClientOperate.broker2",
                },
                Topic = "modbus/registers",
            }
        }
    }
};

await modbus.SubscribeAsync(address);
Console.WriteLine("多点转发已启动，按任意键停止...");
Console.ReadKey();
await modbus.OffAsync();
```

### 2.3 场景模板：采集 + 广播所有 MQ

**原理：** `ISns = null` 或空列表 = 转发到所有已打开的 MQ 实例

```csharp
AddressMqParam = new AddressMq
{
    // ISns 留空 → 广播给所有「经 config/mq 注册且已打开」的 MQ 实例（InstanceIoc 中的实例）
    // ⚠️ 代码 new + OnAsync 创建的实例不在 InstanceIoc 中，不会收到广播
    ISns = null,
    Topic = "broadcast/all",
}
```

---
