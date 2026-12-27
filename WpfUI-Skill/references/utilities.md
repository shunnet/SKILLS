## 🔒 第二十七章：单实例保护

Daq 宿主在 `Snet.Iot.Daq/handler/SingleInstanceHandler.cs` 实现单实例管理，命名空间为 `Snet.Iot.Daq.handler`。它用命名互斥量判重，再通过命名管道通知已有窗口。仅安装 WpfMUI 时需由应用提供这部分能力。

### SingleInstanceHandler

以下成员放在独立宿主的 `App` 内，引用 `Snet.Iot.Daq.handler`、`System.Windows`。`OnWakeup(string[] args)` 由宿主实现，涉及控件时切回 UI 线程。已有 Daq 工程直接复用原入口，不要创建第二个管理器。

```csharp
private SingleInstanceHandler? _singleInstance;

/// <summary>在创建窗口及连接之前判重。返回 false 时启动入口立即结束。</summary>
private bool TryStart(string[] args)
{
    var single = new SingleInstanceHandler("MyApp", out bool isFirst);
    if (!isFirst)
    {
        using (single)
            single.SignalFirstInstance(args);
        Shutdown(0);
        return false;
    }
    _singleInstance = single;
    single.SignalReceived += OnWakeup;
    return true;
}

/// <summary>主窗口调用 Show() 后再关联窗口句柄。</summary>
private void AttachMainWindow(Window mainWindow) => _singleInstance?.RegisterMainWindow(mainWindow);

/// <summary>退出时在取得互斥量的线程解除事件并释放实例。</summary>
private void ReleaseSingleInstance()
{
    if (_singleInstance is not { } single)
        return;
    single.SignalReceived -= OnWakeup;
    single.Dispose();
    _singleInstance = null;
}
```

### 技术实现

| 组件 | 用途 |
|:---|:---|
| `Global\{AppName}_{UserName}` Mutex | 进程唯一性判定，用户级隔离 |
| `NamedPipeServerStream` (异步) | 接收第二实例的启动参数 |
| `NamedPipeClientStream` | 向第一实例发送消息 |
| `BringToFront()` | 恢复最小化、Show、Focus 三段激活 |

### 入口与释放

Daq 在 `App` 中保存 `_singleInstance` 字段。首实例从启动到退出一直持有它，释放互斥量的线程必须与获取线程一致。次实例通知完成后直接退出，不能再打开数据库、初始化插件或启动服务。窗口 `Show()` 后才注册主窗口，真正退出时取消事件和释放实例。完整顺序见[应用架构](plugin-host.md)。

## 🏠 第二十八章：Console 控制台日志系统

Daq 内置的彩色标签日志控制台，通过正则匹配日志标签自动标注颜色。

### 颜色标签映射

复用 `App.EditModels` 与 `view/Console.xaml.cs` 的 `EditHandler` 高亮规则。添加新标签时核对输出的空格、方括号、大小写，以及同一行内多条规则的优先级。翻译显示文字时保留稳定标识。渲染文本和高亮配置分开维护，避免每条消息创建一次规则集合。

### Console.xaml 控制台视图

在视图根元素声明 `xmlns:h="clr-namespace:Snet.Windows.Controls.handler;assembly=Snet.Windows.Controls"`。下例只显示快照。`Info` 由[日志处理器](runtime.md)更新，清空命令调用同一个处理器。

```xml
<snet:TextEditorControl IsReadOnly="True"
    h:EditBindingHandler.EditText="{Binding Info, Mode=OneWay}" />
```

- `EditText` 适配编辑器的文本。只读输出显式指定 `OneWay`，编辑脚本时再按保存策略配置双向绑定。不要把控件回写和消息回调都当成日志来源。
- Daq 的 `view/Console.xaml.cs` 在文本变化时跟随末尾。需要支持回看时，更新前记下是否已在底部，只有原本跟随时才滚动，保留用户的选择和上滚位置。
- 输出正常但颜色丢失时，再查编辑器的高亮设置、主题资源和实际消息标记。颜色只用于辅助，保留可读级别与时间。

## ⚙️ 第二十九章：地址字节级解析器

### 地址从界面到驱动

| 所在对象 | 读写的字段 | 常见混用 |
| --- | --- | --- |
| `DaqPluginOperateModel.ReadModel` | `Address`、`Type`、`Length`、`EncodingType` | WPF 地址编辑绑定 `Type`，不要绑定驱动结果中的字段名 |
| `AddressModelCore` | `Index`、`Guid`、`AnotherName`、`Describe`、`Topic`、`SimplifyValue`、`ExpandParam`、`Time`、`IsSelected` | `Guid` 是跨项目引用的身份，`Address` 是读取键，`IsSelected` 表示界面勾选。`Convert()` 生成 `AddressDetails` |
| `AddressSettingsModel` | `AddressConfig`、`AddressConfigSelectedItem`、`QueryContent`、`QueryAddress`、`AddAddress` | 行级 `Update` 和页面级 `AddAddress` 的绑定来源不同，见[查询和行选择](daq-views.md) |

### 自动组包和手工字节解析

1. 配置面板编辑 `AddressAutoPackModel` 副本。`MaxByteLength` 默认 200 字节，`Format` 默认 `DataFormat.ABCD`，`IsStringReverseByteWord` 默认 false。确认后按驱动支持范围检查正数和上限。关闭自动组包时走现有的空配置路径。
2. 由 `DqaHandler.SubscribeAsync` 检查支持并调用驱动 `PackerAsync`。设备依赖不同，不能仅凭存在该面板就判定驱动支持。组包后的物理请求和最终逻辑点分别核对。
3. 对带字节扩展参数的结果，追踪 `ConsoleDeviceModel.TransformAndForwardAsync`。先用 `addressValue.ResultValue?.GetSource<byte[]>()` 取字节，复用 `BytesHandler.InstanceAsync(DeviceName)`，把字节、采样时间、`List<BytesModel>` 和字符串字反转选项交给 `TransformAsync`。以 `GetDetails` 取 `ConcurrentDictionary<string, AddressValue>`，缺字节或解包失败都应记录失败质量。
4. 按结果键回查原始点位及转发绑定。用一包两点、不同主题、不同精简值验证独立性。再测坏长度、空值和字符串反转。要单独验证字节规则，查 `viewModel/HandlerModel.cs` 的导入、导出与编辑流程。收到 OPC UA 数据不能据此判定 MQ 也发送成功，两者分别取证。

## 🔗 相关链接

| 链接 | 说明 |
|:---|:---|
| [WpfMUI 仓库](https://github.com/shunnet/WpfMUI) | Snet.Windows.Core / Controls 源代码 |
| [Daq 仓库](https://github.com/shunnet/Daq) | 基于本框架的完整生产级桌面应用（插件热插拔、OPC UA Server、MQTT Broker、图表、系统监控） |
| [NuGet 包](https://www.nuget.org/profiles/shun) | Snet.Windows.Core / Controls |
| [Snet 官网](https://shunnet.top) | 文档和演示视频 |
| [演示视频](https://shunnet.top/7EUf6) | 框架功能演示 |

---
