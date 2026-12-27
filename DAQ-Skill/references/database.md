### 7.6 数据库采集（Snet.DB）

> NuGet: `dotnet add package Snet.DB -v <最新版本>`
> Operate: `DBOperate` | Config: `DBData.Basics`
> 地址: SQL 查询语句 | DBType: SqlServer / MySql / Oracle / SQLite
> HandlerType: Daq（采集，用 Dapper 2.1.100）/ Default（增删改查，用 **SqlSugarCore** NuGet 5.1.4.222——`using SqlSugar;`、`SqlSugar.DbType.*`；Snet.DB.sugar 内嵌源码已移除）

`HandleInterval` 默认为 10000 毫秒，下面的示例改为 5000 毫秒。`Daq` 模式在实际查询时使用短连接，在 `OnAsync` 成功后仍需检查读取结果。当前源码使用 MySqlConnector 3.1.0，`Snet.DB 26.357.1` 引用 3.0.0。

**转发前检查格式。** `ReadAsync` 和订阅先用 `ToNJson` 序列化结果集，再按点位类型转换。`DataType.String` 会删除双引号，`ResultValue` 和 `OriginalValue` 都可能是 `[{Id:6,Temperature:24.8}]` 这样的文本。`ContentFormat = "{0}"` 只做格式化。需要严格 JSON 时，用 `QueryAsync<T>(sql)` 取得类型化行，再用 `System.Text.Json.JsonSerializer.Serialize(rows)` 序列化后发送。

**场景：从数据库查询数据并转发到 MQTT**

```csharp
using Snet.DB;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Log;
using Snet.Utility;
using System.Collections.Concurrent;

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
    LogHelper.Info("采集器已就绪，首次读取时检查实际连接与 SQL 执行结果。");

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
                AddressDataType = DataType.String,  // 点位字符串会移除双引号
                IsEnable = true,
                // 转发配置
                AddressMqParam = new AddressMq
                {
                    ISns = new List<string> { "Snet.Mqtt.client.MqttClientOperate.my-mqtt" },
                    Topic = "db/sensors",
                    ContentFormat = "{0}"  // 直接转发点位文本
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
    if (!result.Status) throw new InvalidOperationException(result.Message);
    if (result.GetSource<ConcurrentDictionary<string, AddressValue>>() is { } data)
        foreach (var kv in data)
            Console.WriteLine($"{kv.Key}: {kv.Value.ResultValue} ({kv.Value.Quality})");

    // 订阅（定时执行 SQL + 自动转发）
    var started = await operate.SubscribeAsync(address);
    if (!started.Status) throw new InvalidOperationException(started.Message);
    try { await Task.Delay(TimeSpan.FromSeconds(12)); }
    finally
    {
        await operate.UnSubscribeAsync(address);
        await operate.OffAsync();
    }
}
```

**Default 模式（SqlSugar 实体操作）**

`QueryAsync<T>(sql)` 和 `ExecuteAsync(sql, 参数)` 使用 Dapper 短连接。使用 SqlSugar 时，调用带表达式的实体重载，检查返回的 `OperateResult`。以下完整示例使用独立的 SQLite 内存库。

```csharp
using Snet.DB;
using SqlSugar;

await using var db = await DBOperate.InstanceAsync(new DBData.Basics
{
    DBType = DBData.DBType.SQLite,
    ConnectStr = "Data Source=:memory:",
    HandlerType = DBData.DBHandlerType.Default
});
var opened = await db.OnAsync();
if (!opened.Status) throw new InvalidOperationException(opened.Message);
try
{
    var client = (await db.GetBaseObjectAsync()).GetSource<SqlSugarClient>()
        ?? throw new InvalidOperationException("SqlSugarClient");
    client.CodeFirst.InitTables<SensorData>();
    var inserted = await db.InsertAsync(new SensorData { Id = 1, Temperature = 25.6 });
    if (!inserted.Status) throw new InvalidOperationException(inserted.Message);
    var found = await db.QueryAsync<SensorData>(s => s.Id == 1);
    if (!found.Status) throw new InvalidOperationException(found.Message);
    Console.WriteLine(found.GetSource<List<SensorData>>()?.Single().Temperature);
}
finally { await db.OffAsync(); }

public class SensorData
{
    [SugarColumn(IsPrimaryKey = true)]
    public int Id { get; set; }
    public double Temperature { get; set; }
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
