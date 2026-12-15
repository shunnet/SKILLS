### 7.6 数据库采集（Snet.DB）

> NuGet: `dotnet add package Snet.DB -v <最新版本>`
> Operate: `DBOperate` | Config: `DBData.Basics`
> 地址: SQL 查询语句 | DBType: SqlServer / MySql / Oracle / SQLite
> HandlerType: Daq（采集，用 Dapper 2.1.100）/ Default（增删改查，用 **SqlSugarCore** NuGet 5.1.4.222——`using SqlSugar;`、`SqlSugar.DbType.*`；Snet.DB.sugar 内嵌源码已移除）

> **📌 v26.222.1 DB 采集修复：** `HandleInterval` 已改为 `virtual` 并被 DBData.Basics 覆写为默认 **10000ms（10 秒采集一次）**；查询结果转换改用 `ToNJson` 修复值解析异常。下方示例中的 `HandleInterval = 5000` 显式覆盖了默认值。

**场景：从数据库查询数据并转发到 MQTT**

```csharp
using Snet.DB;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using (DBOperate operate = await DBOperate.InstanceAsync(new DBData.Basics
{
    // 数据库类型
    DBType = DBData.DBType.SqlServer,  // 或 MySql / Oracle / SQLite
    // 连接字符串
    ConnectStr = "Server=192.168.0.100;Database=IoTData;User Id=sa;Password=xxx;",
    // 处理类型: Daq=数据采集, Default=增删改查
    HandlerType = DBData.DBHandlerType.Daq,
    // 订阅间隔（ms）
    HandleInterval = 5000,
}))
{
    OperateResult result = await operate.OnAsync();
    if (!result.Status)
    {
        LogHelper.Fatal($"数据库启动失败: {result.Message}");
        return;
    }
    LogHelper.Info("数据库采集已就绪（Daq 模式为短连接工厂，OnAsync 仅校验 DBType，连接串错误在首次 Read 时报出）");

    // AddressName = SQL 查询语句
    Address address = new Address
    {
        SN = "数据库采集",
        AddressArray = new List<AddressDetails>
        {
            // 第一条 SQL 查询
            new AddressDetails
            {
                SN = "温度数据",
                AddressName = "SELECT TOP 1 Temperature, Humidity FROM SensorData WHERE DeviceId='D001' ORDER BY Timestamp DESC",
                AddressDataType = DataType.String,  // 查询结果以 JSON 返回
                IsEnable = true,
                // 转发配置
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "db/sensors",
                    ContentFormat = "{0}"  // JSON 格式的查询结果
                }
            },
            // 第二条 SQL 查询
            new AddressDetails
            {
                SN = "产量统计",
                AddressName = "SELECT SUM(Quantity) AS TotalOutput FROM ProductionLog WHERE Date = CAST(GETDATE() AS DATE)",
                AddressDataType = DataType.String,
                IsEnable = true,
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "db/production",
                }
            }
        }
    };

    // 读取（执行 SQL 查询）
    result = await operate.ReadAsync(address);
    if (result.Status && result.GetDetails<ConcurrentDictionary<string, AddressValue>>(out var data))
    {
        foreach (var kv in data)
        {
            Console.WriteLine($"{kv.Key}: {kv.Value.ResultValue}");
        }
    }

    // 订阅（定时执行 SQL + 自动转发）
    await operate.SubscribeAsync(address);
    Console.WriteLine("数据库定时采集已启动，按任意键停止...");
    Console.ReadKey();

    await operate.OffAsync();
}
```

**Default 模式（增删改查）：**

```csharp
using Snet.DB;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;

using (DBOperate operate = await DBOperate.InstanceAsync(new DBData.Basics
{
    DBType = DBData.DBType.SqlServer,
    ConnectStr = "Server=192.168.0.100;Database=IoTData;User Id=sa;Password=xxx;",
    HandlerType = DBData.DBHandlerType.Default,  // ← 增删改查模式
}))
{
    await operate.OnAsync();

    // 查询（SqlSugarCore ORM）
    var list = await operate.QueryAsync<SensorData>("SELECT * FROM SensorData WHERE DeviceId='D001'");

    // 增删改（SqlSugarCore ORM）
    await operate.ExecuteAsync("INSERT INTO SensorData (DeviceId, Temperature) VALUES (@DId, @Temp)",
        new { DId = "D001", Temp = 25.6 });

    // 获取 SqlSugar 对象（v26.250 起）：用 SqlSugarClient 实现更多数据库操作（CodeFirst/事务/批量等）
    if ((await operate.GetBaseObjectAsync()).GetDetails(out _, out var sqlSugarObj) && sqlSugarObj is SqlSugar.SqlSugarClient client)
    {
        // client 可直接执行 SqlSugar 原生 API（Insertable/Updateable/Ado 事务等）
    }

    await operate.OffAsync();
}
```

**数据库连接字符串示例：**

| DBType | 连接字符串模板 |
|--------|----------------|
| `SqlServer` | `"Server=IP;Database=DBName;User Id=sa;Password=pwd;"` |
| `MySql` | `"Server=IP;Port=3306;Database=DBName;User=root;Password=pwd;"` |
| `Oracle` | `"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=IP)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=ORCL)));User Id=user;Password=pwd;"` |
| `SQLite` | `"Data Source=/path/to/database.db"` |

当前源码增加 Npgsql 和 Oscar.Data.SqlClient 等依赖，`DBData.DBType` 仍只支持 SqlServer、MySql、Oracle、SQLite。不要生成不存在的枚举成员。
