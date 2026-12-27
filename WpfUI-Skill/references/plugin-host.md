## 🏗️ 第二十二章：Daq 的窗口、服务与设备生命周期

按 [Daq 的 WPF 工程](https://github.com/shunnet/Daq/tree/6ddb076085d8c6594616b9af51380328a9b1e2c7/Snet.Iot.Daq) 追踪。这里的 `GlobalConfigModel`、`SingleInstanceHandler` 和 `ConsoleDeviceModel` 都由宿主实现。使用控件库创建新工程时，不要把宿主类误当成 NuGet 的类型。

### 启动时序

1. `App.xaml` 合并主题，`App.OnStartup` 先做单实例判定。`if (!SingleInstance(e)) return;` 必须早于读取插件和启动服务。
2. `Init()` 用 `InjectionWpf.AddService` 注册有确认和取消按钮的 `PropertyControl` 单例，缓存设备、地址等选择视图。第一次访问 `GlobalConfigModel` 就可能触发静态初始化并解析缓存视图与 VM。先注册再解析，避免页面和服务各持一套数据。
3. 按依赖读取插件、地址和项目。先有插件及地址索引，后按稳定 ID 还原项目绑定。保存位置与加载路径必须指向同一数据根目录。确认[全局事件](runtime.md)和业务图标已经加载。
4. `InjectionWpf.Window<MainWindow, MainWindowModel>(true)` 获取窗口，`Show()` 后注册主窗口句柄。导航缓存页切入时刷新数据。不要每次 `Loaded` 都初始化驱动、重建 DataContext 或重复注册消息事件。

### 谁创建，谁释放

| 对象 | 创建及使用 | 退出或重建 |
| --- | --- | --- |
| 主窗口 | `MainWindowModel` 管导航与退出命令 | `OnClosing` 普通关闭时取消关闭、隐藏到托盘。退出命令等待已经创建的 `ConsoleModel` 和 `PluginBrowseModel` 释放，再置 `IsForceClose` 并关应用。关闭时不要为了清理再实例化页面 |
| 选择器与参数面板 | 所有者复用同一视图，传独立草稿 | 禁止并发挂载。确认、取消、异常都解除本次附加的事件和引用 |
| 控制台 | `ConsoleModel` 初始化消息、监控图表、UA 与 MQTT 服务，注册刷新委托 | 先阻断刷新，再停止设备和服务，释放图表、消息和事件。`App.OnExit` 清理单实例和容器 |
| 采集设备 | `ConsoleDeviceModel` 按配置签名管理本设备的采集、转发和回调 | 停采、重配和重试共享操作锁。单台停止不能影响共享相同配置的其他设备，详见[设备并发](daq-backend.md) |
| 图谱弹窗 | 只读快照，宿主拥有浏览器与刷新任务 | 关闭只释放展示资源，不停止采集。详见[共享图谱](daq-graph.md) |

新增试读页要显式接入 `MainWindowModel.CloseAsync` 的关闭顺序。现有方法仅等待控制台和插件浏览器。先禁止新试读、让页面选择失效，等待非空的 `Read.ExecutionTask`，释放独占的面板日志，再关闭共享控制台。未创建的页面无需解析。回到托盘时不能执行这条退出链。

## 🔌 第二十三章：从插件浏览到试读

### 先区分包、插件类和设备配置

- **包**用于安装和版本替换。使用宿主的 `PluginArchive` 验证并解压可信 ZIP 到独占暂存目录。解压时保留依赖路径。不要让 UI 列表的“下载成功”同时表示“已安装”和“正在采集”。
- **插件类**由 `PluginHandlerCore` 管理。独立探测用 `await PluginHandlerCore.ProbePluginAsync(stagingDirectory, typeof(IDaq).FullName!, token)`，消息插件换成 `typeof(IMq).FullName!`。接口来自 `Snet.Model.@interface`。输入是解压后的目录及接口全名。探测会执行构造函数，只保留元数据，返回的 `Param` 为空。
- **配置**有独立的 `Guid`。用插件默认参数或已有参数副本填充 `PropertyControl`，确认后再保存。`SN` 在宿主配置模型上是文件名，界面显示业务标识用 `DisplaySn`。带点的标识不能简单按点截断。项目引用按 ID 维护。
- **运行实例**有独立的连接和生命周期。仅验证地址时复用 `address.TestReadAddressAsync(plugin)`。运行采集使用宿主常驻处理器。验证配置或装载成功不会自动创建项目转发关系。

### 更新时不要丢失原设备状态

1. 在锁外完成用户确认。确认后进入进程内 `PluginHandlerCore.MutationGate`，锁内重查版本、路径及引用。调用已经持有该锁的现成安装流程时不要再包一层锁。
2. 参考 `PluginSettingsModel.UploadPluginAsync`，记录受影响的设备和原运行状态，停止相关设备，保留旧目录，切换目录并从最终位置正式注册，写入清单和配置后再通知界面。正常和异常路径都释放互斥门。
3. 失败时核对旧目录、注册、清单与设备状态是否全部恢复。只恢复先前正在运行的设备。插件仍被计时器、委托、属性面板、缓存类型或在途任务引用时，可回收加载上下文仍可能存活。先找引用和未完成的释放，不能把强制 GC 当作卸载依据。
4. 安装后重新启动隔离宿主，验证同包多类、编辑旧配置、取消、试读失败和再次替换。`PluginBrowseCache.json` 缺目录时先核实数据根目录和父目录创建流程。缓存写入失败与安装失败要分开报告。

遇到 `MissingMethodException` 先比对插件编译引用、宿主实际加载的程序集及包内重复依赖，再看调用点。不要用 UI 捕获并忽略的方式让操作显示为成功。打包、契约及 WPF/Web 联调使用 `plugindev-skill`，采集与转发分别使用 `daq-skill`、`mq-skill`。
