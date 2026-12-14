### 7.7 TEP 非标设备采集（Snet.TEP）

> NuGet: `dotnet add package Snet.TEP -v 26.338.1`
> TEP = TCP 扩展插件，用于采集**非标准协议设备**（自定义 TCP 协议）
> 主端使用 `Split('.', 3)` 解析 `DevName.DevID.PointName`，三段必须非空，但 `PointName`/从端 `Key` 可以继续包含点号；`ReadAsync` 也会通过 `AddressHandler` 处理并返回虚拟地址。Slave 底层 TCP 写入受 `Basics.Timeout` 限制。
> 架构: Master（服务端，实现 IDaq）← TCP 私有协议 → Slave（客户端，设备端）

**TEP 协议流程：** 握手(0x30) → 身份认证(0x31) → 心跳(0x32) → 数据上传(0x34) / 数据写入(0x35)

**包格式：** `{0x7B,0x5B,0x28,0x3C} + 方向 + 命令 + 长度 + 数据 + CRC + {0x3E,0x29,0x5D,0x7D}`

主端首次订阅复制点位列表。取消订阅后，可用同一 `Address` 重新订阅或读取缓存。列表仍共享点位对象，轮询期间应将点位定义视为只读。

#### 7.7.1 TEP Master（服务端 — 采集非标设备数据）

```csharp
using Snet.TEP.master;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;
using System.Collections.Concurrent;

// TepMasterOperate 实现了 IDaq，用法与西门子/Modbus 完全一致
using (TepMasterOperate operate = await TepMasterOperate.InstanceAsync(new TepMasterData.Basics
{
    IpAddress = "0.0.0.0",
    Port = 6688,
    MaxNumber = 1000,       // 最大客户端连接数
    UserName = "samples",   // 身份认证账号
    Password = "samples",   // 身份认证密码
}))
{
    OperateResult result = await operate.OnAsync();
    if (!result.Status)
    {
        LogHelper.Fatal($"TEP 服务端启动失败: {result.Message}");
        return;
    }
    LogHelper.Info("TEP 服务端已启动，等待非标设备连接...");

    // 地址格式: "{设备名称}.{设备ID}.{点位名称}"
    // 例如: "我的非标设备.10001.温度"
    Address address = new Address
    {
        SN = "非标设备采集",
        AddressArray = new List<AddressDetails>
        {
            new AddressDetails
            {
                SN = "param1",
                AddressName = "测试设备.10086.温度",  // DevName.DevID.PointName
                AddressDataType = DataType.Float,
                IsEnable = true,
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "tep/sensors",
                    ContentFormat = "温度 = {0}"
                }
            },
            new AddressDetails
            {
                SN = "param2",
                AddressName = "测试设备.10086.状态",
                AddressDataType = DataType.Bool,
                IsEnable = true,
            }
        }
    };

    // 读取所有已连接设备的数据
    result = await operate.ReadAsync(address);
    if (result.Status && result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
            Console.WriteLine($"{kv.Key} = {kv.Value.ResultValue}");
    }

    // 订阅（设备主动上传数据时自动接收 + 转发）
    operate.OnDataEventAsync += async (sender, e) =>
    {
        if (!e.Status) return;
        var d = e.GetSource<ConcurrentDictionary<string, AddressValue>>();
        if (d != null)
        {
            foreach (var kv in d)
                Console.WriteLine($"📡 TEP: {kv.Key} = {kv.Value.ResultValue}");
        }
        await Task.CompletedTask;
    };
    await operate.SubscribeAsync(address);

    // 写入数据到设备
    var writeValues = new ConcurrentDictionary<string, (object value, EncodingType? encodingType)>
    {
        ["测试设备.10086.温度"] = (25.6f, null),
        ["测试设备.10086.状态"] = (true, null)
    };
    await operate.WriteAsync(writeValues);

    Console.WriteLine("按任意键停止...");
    Console.ReadKey();
    await operate.OffAsync();
}
```

#### 7.7.2 TEP Slave（客户端 — 设备端上报数据）

> **⚠️ OnAsync 前置条件（强制）：** 必须先调用 `SetBaseStateFunc(Func<bool>)` 与 `SetBaseWriteFunc(Func<List<CoreBasicsData.KeyValue>, OperateResult>)`，否则 `OnAsync()` 直接失败（错误："请通过 [ SetBaseStateFunc ] 传入对应的 Func"）。`TepSlaveOperate` 不是 IDaq（仅 IOn/IOff/IStatus + Func 注入模式），无 Read/Subscribe。

```csharp
using Snet.TEP.slave;
using Snet.TEP.core;
using Snet.Model.data;

// TepSlaveOperate 运行在非标设备上，连接 Master 并上报数据
TepSlaveOperate clientOperate = TepSlaveOperate.Instance(new TepSlaveData.Basics
{
    IpAddress = "127.0.0.1",   // Master IP
    Port = 6688,                // Master Port
    DevName = "测试设备",        // 设备名称（Master 用它定位设备）
    DevID = "10086",            // 设备 ID
    UserName = "samples",       // 认证账号（与 Master 一致）
    Password = "samples",       // 认证密码
    // 注意：无 ViolenceUpload 属性（Basics 仅 DevName/DevID/UserName/Password + TCP 参数）
});

// 设置设备状态回调（Master 查询设备状态时触发）
bool GetDeviceStatus()
{
    return true;  // 设备正常
}

// 设置数据写入回调（Master 向设备写数据时触发）
OperateResult HandleWrite(List<CoreBasicsData.KeyValue> keyValues)
{
    foreach (var kv in keyValues)
        Console.WriteLine($"收到写入指令: {kv.Key} = {kv.Value}");
    return OperateResult.CreateSuccessResult("写入成功");
}

clientOperate.SetBaseStateFunc(GetDeviceStatus);
clientOperate.SetBaseWriteFunc(HandleWrite);

// 连接 Master
OperateResult result = await clientOperate.OnAsync();
if (!result.Status)
{
    Console.WriteLine($"连接 Master 失败: {result.Message}");
    return;
}
Console.WriteLine("已连接到 TEP Master");

// 上传数据到 Master
var data = new List<CoreBasicsData.KeyValue>
{
    new CoreBasicsData.KeyValue { Key = "温度", Value = 25.6 },
    new CoreBasicsData.KeyValue { Key = "湿度", Value = 60.2 },
    new CoreBasicsData.KeyValue { Key = "状态", Value = true },
};
result = await clientOperate.DataUploadAsync(data);
Console.WriteLine($"数据上传: {(result.Status ? "成功" : result.Message)}");

await clientOperate.OffAsync();
```
