## 第十四章　Debug 导航、换肤与多开

适用场景是侧栏选择入口、工作区保留多个独立会话。代码位置相对 [Debug 的 Snet.Iot.Debug 目录](https://github.com/shunnet/Debug/tree/b3663a9b6ea5efac8fbff06168bb13409af24ecd/Snet.Iot.Debug)。需要 Daq 的设备管理和共享配置时另看 [Daq 页面](daq-views.md)。`MainNavigationView`、`TabDeviceControl` 和下面的路由约定都属于 Debug 应用。

按任务定位 · [导航故障](#常见异常和复验) · [模板选择](#第十五章-复用调试模板还是新建页面) · [关页和退出](#关页时防止误删新页)

### 从菜单追到真实页面

| 层 | 核对的位置 | 必须保持的关系 |
| --- | --- | --- |
| 宿主与资源 | `App.xaml`、`App.OnStartup`、`MainWindow.xaml(.cs)` | 先准备宿主主题、图标和服务，再创建窗口。Debug 使用 `WindowBase`、`InjectionWpf.Window<MainWindow, MainWindowModel>(true).Show()`。在注册前求值的静态字段不能提前取服务 |
| 入口与身份 | `MainWindowModel.MenuItemsOperate`、`FooterMenuItemsOperate` | 分组的 `ContentStringFormat` 和子项的 `TargetPageTag` 参与路由。标题由资源翻译，不能反过来用翻译后的标题判协议 |
| 导航宿主 | `App.tabDeviceType`、`NavigationView_LoadedAsync` | 子菜单共同指向 `typeof(TabDeviceControl)`。此处第三个参数是共享的页签容器类型。等待模板可用，取实际容器的 DataContext，首次成功时才确定默认页 |
| 具体视图 | `NavigationView_SelectionChangedAsync`、`view/`、`viewModel/` | 验证事件来源与当前选项，从 `view.MenuItems` 查实际分组。按分组和标记解析新视图，等它准备好，再调用 `AddDevice` |
| 关闭与退出 | `TabDeviceControlModel`、`model/TabControlDeviceModel.cs`、`MainWindow.OnClosing` | 页签以实例区分。同一个标记可对应多个模型，关页只释放目标实例的数据上下文。窗口退出还应等候已在途的关闭任务 |

`MainWindowModel.MenuItemsOperate` 中的实际子项创建方式。这里的 `model` 是 `LanguageModel`，`menu` 来自本方法的分组定义。第四个参数控制多语言。

```csharp
var subItems = menu.SubNames
    .Select(name => WpfUiHandler.CreationControl(
        name, menu.SubIcon, App.tabDeviceType, true, model))
    .Cast<object>()
    .ToArray();
```

`MainWindow.xaml` 的事件连线。放在原有窗口内，沿用 `SKILL.md` 的 `b`、`wpfui` 和 `snet` 前缀，另声明 `xmlns:local="clr-namespace:Snet.Iot.Debug"`。保留基类导航样式的动态资源引用。

```xml
<local:MainNavigationView x:Name="NavigationViewControls"
    Style="{DynamicResource {x:Type wpfui:NavigationView}}"
    MenuItemsSource="{Binding MenuItemsSource}"
    FooterMenuItemsSource="{Binding FooterMenuItemsSource}">
    <b:Interaction.Triggers>
        <b:EventTrigger EventName="Loaded">
            <snet:EventCommand Command="{Binding NavigationView_Loaded}" />
        </b:EventTrigger>
        <b:EventTrigger EventName="SelectionChanged">
            <snet:EventCommand Command="{Binding NavigationView_SelectionChanged}" />
        </b:EventTrigger>
        <b:EventTrigger EventName="RepeatItemRequested">
            <snet:EventCommand Command="{Binding NavigationView_SelectionChanged}" />
        </b:EventTrigger>
    </b:Interaction.Triggers>
</local:MainNavigationView>
```

### 常见异常和复验

- **每次换肤都多一个关于页。** 模板变化会重发 `Loaded`。初始化标记属于当前窗口模型，只有定位到页签容器才置位。首次定位失败允许下次重试，已有“关于”不再创建或抢焦点。用户手动关闭后换肤也不自动恢复。
- **菜单高亮变化，右侧仍是旧页面。** 先看事件是否到达命令，再看分组查找和 `SelectedContent`。Debug 对应的 WPF-UI 版本在卸载时会清理导航订阅和索引。其派生类延后检查是否真的离树。升级依赖时先复现，再决定是否保留此兼容处理。不要通过重建整个窗口丢失连接和返回历史。
- **单击重复新开或双击无效。** 选中项的单击交给正常选择变化逻辑。Debug 派生类的 `OnPreviewMouseDown` 从事件源向上找启用的子菜单，第一次左键按下记住实例。仅当系统 `ClickCount == 2`、命中同一实例且仍选中时，消费这次按下并发出 `RepeatItemRequested`。分组、底栏单例、内容区和跨项连击均不触发。验证 A 单击不增加、A 双击多一页且模型不同，再换肤、返回、切 B。
- **双击后参数或日志串页。** `About` 注册为单例，走 `SetSelected`。可多开页面用 `AddTransient`，每次独立的参数、命令、驱动和消息队列。共享资源时明确借用者和释放方。不要按 `NameKey` 全局去重，也不要把同一 UIElement 挂到两个父级。

来自 `MainNavigationView.OnUnloaded` 的兼容片段。应用于该派生类，保留调用基类的真实卸载路径。

```csharp
protected override void OnUnloaded(object sender, RoutedEventArgs e)
{
    _ = Dispatcher.InvokeAsync(() =>
    {
        if (!IsLoaded)
            base.OnUnloaded(sender, e);
    }, DispatcherPriority.Background);
}
```

## 第十五章 复用调试模板还是新建页面

先定位参数和命令是否同构。Debug 的复用点在具体视图、对应模型的 `SetObjectAsync(tag)` 和服务模板。不要生成项目里不存在的 `DaqTemplateViewModel<T>`。

| 功能 | 菜单组和标记 | 实际复用点 |
| --- | --- | --- |
| 已有采集驱动 | `Daq` 下的 `Sim`、`OpcDaHttp` 等 | `view/Daq.xaml` 与 `DaqModel.InitBasicsData`。共用读写、订阅、图表和参数区 |
| 采集服务端 | `DaqService` 下的 `DaHttpService`、`OpcUaService` | 分别解析独立视图。DA HTTP 监听配置、请求诊断和 UA 的节点操作不同 |
| 消息客户端 | `Mq` 下的 `Mqtt`、`Redis` 等 | `Mq.xaml` 与 `MqModel`，以具体配置创建客户端 |
| 消息服务端 | `MqService` 下的 `MqttService`、`MqttWsService`、`NettyService` | `template/MqServiceTemplate.xaml` 和 `MqServiceTemplateModel<T>`，具体模型提供 `BasicsData` 和 `CreateService` |
| 通信两端 | `通信`、`通信服务端` | `CommunicationModel`、`CommunicationServiceModel` 分开处理收发等待、连接列表和定向发送 |
| 独立协议工作区 | `工具` 下的 `IecWorkspace` | 单页选择 61850、101、103、104，保持协议特有的命令、校验和状态 |

### 走通一个例子　OPC DA HTTP 客户端

1. 在 `MenuItemsOperate` 的 `Daq` 组补入口。两套 `Language*.resx` 保持资源键、格式参数一致，设备和工具显示名带 `[ ]`。已有 `("Daq", _)` 到 `Daq` 的映射，无需再建同名客户端视图。
2. 在 `DaqModel.InitBasicsData` 添加分支。下面是现有分支。将配置实例交给面板和工厂，在第一条有效命令里创建驱动。整体替换配置时同步更新工厂，并按驱动契约处理旧实例。仅改 `BasicsData` 引用不会改掉闭包里的 `obj`。
3. 核对 `Daq.xaml` 已创建的 `DaqModel`。在该实例上等待一次 `SetObjectAsync`，它还会初始化编码列表、图表、消息和语言事件。初始化失败时由打开方释放未交付的模型。成功后转移给页签。新增独立页才需要同时更新应用注册、路由与测试宿主的服务注册。
4. 用[离线验证](debug-checks.md)检查参数隔离、无效输入、连接状态、再开和关闭。本地模型独立并不保证远端连接独立。同一转发实例按 `opcname` 复用 DA 会话，即客户端 `ServerName`。只改 `GroupName` 仍可能在关闭 A 时断开 B。要验证完全独立，使用两套隔离的转发实例或两个有效的独立服务名。关闭 A 后复查 B 的 DA 会话状态和实际读值，留意自动重连是否掩盖过断开。

```csharp
case "OpcDaHttp":
{
    InteractionVisibility = Visibility.Collapsed;
    var obj = new OpcDaHttpClientData.Basics();
    createDriver = () => new OpcDaHttpClientOperate(obj);
    BasicsData = obj;
    break;
}
```

### 关页时防止误删新页

`TabDeviceControlModel` 在 UI 线程依据实例取快照，关闭其他项时先确认右键目标仍存在。单项、其他项、全部关闭共享以下路径。移除与修正选中项放在第一个异步等待前，避免恢复后按旧索引删除刚打开的页。

```csharp
private Task CloseAsync(TabControlDeviceModel[] closing)
{
    foreach (var page in closing) Devices.Remove(page);
    if (SelectedDevicesItem is null || !Devices.Contains(SelectedDevicesItem))
        SelectedDevicesItem = Devices.FirstOrDefault();
    AutoCheckTabControlVisibility();
    return Task.WhenAll(closing.Select(page => page.DisposeAsync().AsTask()));
}
```

仅在页签资源独立时并行释放。切换页签或换肤的 `Unloaded` 只拆卸视图扩展。真正退出时，`MainWindow.OnClosing` 先取消首次关闭并禁止重入，退出当前回调栈后等待导航和 `ShutdownAsync`，再允许最终关闭。限时等待失败时记录仍在运行的阶段，超时不代表底层已取消。需要等待命令和解除静态订阅的细节见[页签后端](debug-viewmodel.md)。
