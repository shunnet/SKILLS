## 📊 第二十四章：ScottPlot 实时图表

基于 [ScottPlot](https://scottplot.net) 的多曲线实时图表系统，支持主题跟随、皮肤切换、历史数据。

### ChartHandler 封装扩展

```
// WpfPlot 扩展方法，位于 Snet.Iot.Daq.chart
```

```csharp
using ScottPlot;
using ScottPlot.WPF;

// 创建散点连线（X + Y 数组）
IPlottable line1 = wpfPlot.Create(xs: times, ys: values, "温度", Colors.Red);

// 创建信号线（仅 Y 数组，自动生成 X 索引）
IPlottable line2 = wpfPlot.Create(ys: samples, "压力", Colors.Blue);

// 移除指定线条
wpfPlot.Remove(line1, out Exception? ex);

// 移除所有线条
wpfPlot.RemoveAll(out ex);

// 自动调整坐标轴并刷新
wpfPlot.Adjust(out ex);
```

### ChartLine 自定义控件

```xml
<!-- ChartLine.xaml — 对 WpfPlot 的封装，添加图例、工具栏等 -->
<local:ChartLine x:Name="TemperatureChart" />
```

```csharp
// ChartData — 包含图表配置和运行时数据
public class ChartData
{
    public string Title { get; set; }
    public Color LineColor { get; set; }
    public List<double> XValues { get; set; }
    public List<double> YValues { get; set; }
    public double MaxPoints { get; set; } = 1000;  // 最大数据点数（防内存溢出）
}
```

### XAML 使用

```xml
<local:ChartLine x:Name="MainChart" Margin="5" />
```

```csharp
// 动态添加数据（滚动窗口模式）
MainChart.ScrollData(temperatureSeries, DateTime.Now, 25.6);
MainChart.ScrollData(pressureSeries, DateTime.Now, 1.2);
```

---

## 🖥️ 第二十五章：系统监控仪表盘

> **⚠️ Daq/KMSim 应用代码，非 WpfMUI 库 API**（命名空间 `Snet.Windows.KMSim.utility`，源码 F:/Snet/KMSim/Snet.Windows.KMSim/utility/SystemMonitoring.cs）。基于 [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) 的硬件信息采集。

### SystemMonitoring 核心

```csharp
using Snet.Windows.KMSim.utility;

// 单例获取 + 生命周期
var monitor = SystemMonitoring.Instance();
monitor.Init();          // 启动硬件采集（内部初始化 LibreHardwareMonitor Computer）
var info = monitor.GetInfo();       // 返回 HardwareData（含全部硬件信息）
var info2 = monitor.GetInfo(true);  // baseInfo=true 仅基础信息
monitor.End();           // 停止采集
monitor.Dispose();       // 释放（或 using var）
```

**HardwareData 结构：**

| 属性 | 说明 |
|:---|:---|
| `SystemName` / `SystemVer` / `SystemRunTime` | 计算机名 / 系统版本 / 运行时长（"X天X小时X分钟"） |
| `CpuInfo` / `MemoryInfo` / `DiskInfo` / `GpuInfo` / `BiosInfo` / `NetworkInfo` | 各硬件信息字符串 |
| `Info` | `List<HardwareDataType>` 传感器明细（Key/Value） |

**辅助方法：** `IsAdmin()`（是否管理员）、`IsOpen()`（是否已启动采集）。

### 配合 LedGaugeControl 的仪表盘面板

```xml
<!-- 硬件状态面板（监控数据为字符串信息，用 Led 指示采集状态） -->
<wpfui:Card>
    <StackPanel>
        <snet:TextBlockEx Text="系统状态" />
    <StackPanel>
        <snet:LedGaugeControl Color="Green" IsOn="{Binding MonitorRunning}" />
        <snet:TextBlockEx Text="{Binding CpuInfo}" />
        <snet:TextBlockEx Text="{Binding MemoryInfo}" />
        <snet:TextBlockEx Text="{Binding SystemRunTime}" />
    </StackPanel>
    </StackPanel>
</wpfui:Card>
```

---

## ❄️ 第二十六章：雪花粒子特效

> **⚠️ Daq 应用代码，非 WpfMUI 库 API**（命名空间 `Snet.Iot.Daq.effects`，源码 F:/Snet/Daq/Snet.Iot.Daq/effects/SnowflakeEffect.cs）。WPF 纯渲染雪花飘落动画，主题色自动跟随（内部订阅 SkinHandler_OnSkinEvent）。

### SnowflakeEffect 用法

```csharp
// 使用 Canvas 作为容器（雪花数量默认 188）
var effect = new SnowflakeEffect(SnowCanvas);
effect.Start();   // 开始动画（主题色跟随皮肤自动切换，无需手动 UpdateColor）
effect.Stop();    // 停止动画
```

### XAML 集成

```xml
<Grid>
    <!-- 主页内容 -->
    <Grid x:Name="HomeContent"> ... </Grid>

    <!-- 雪花覆盖层（IsHitTestVisible=False 不拦截鼠标事件） -->
    <Canvas x:Name="SnowCanvas" IsHitTestVisible="False" />
</Grid>
```

```csharp
// 在 Home 页面加载时启动，卸载时停止
var effect = new SnowflakeEffect(SnowCanvas);
effect.Start();
// 页面关闭时：effect.Stop();
```

> **⚠️ 注意：** 构造参数是 `flakeCount`（默认 188），**没有** `count` 命名参数、`UpdateColor` 或颜色构造参数——主题跟随通过内部 `SkinHandler_OnSkinEvent` 订阅自动完成。
