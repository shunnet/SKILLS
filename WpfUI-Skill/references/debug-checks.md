# 用 Debug 实测 Snet WPF 页面

适合新增入口、替换控件、改命令或处理“编译通过但点了无效”。先核对 [Debug](https://github.com/shunnet/Debug/tree/b3663a9b6ea5efac8fbff06168bb13409af24ecd) 的项目引用与测试。本文使用 Windows 桌面、.NET 11、`net11.0-windows` 和 Snet 包 `26.357.1`。控件库源码、已发布包、应用自己的附加属性分开查。Debug 与 Daq 是两个宿主，两者同名的基类和资源不一定可互换。

## 先跑一个最小实例

[DebugSimProbe](../assets/DebugSimProbe/DebugSimProbe.csproj) 直接引用 Debug 的项目。用[窗口 XAML](../assets/DebugSimProbe/ProbeWindow.xaml)和[后台代码](../assets/DebugSimProbe/ProbeWindow.xaml.cs)核对 `WindowBase`、`ButtonControl`、`PropertyControl` 和 `LedGaugeControl`。它只调用 `SetObjectAsync("Sim")`，没有连接真实设备的入口。

从**技能目录 WpfUI-Skill** 执行。先把下方路径换成 Debug 仓库根目录。使用已提交的 HEAD 做临时副本，不带本地未提交编辑。需要验证开发中的代码时，改用含这些变更的隔离副本。每次使用新的工作目录，避免把上次生成的图和本次结果混在一起。

```powershell
$repo = (Resolve-Path '..\..\Debug').Path  # SKILLS 和 Debug 并列时
$work = Join-Path ([IO.Path]::GetTempPath()) ("snet-debug-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $work | Out-Null
git -C $repo archive --format=zip --output="$work\source.zip" HEAD
if ($LASTEXITCODE) { throw "git archive failed" }
Expand-Archive -LiteralPath "$work\source.zip" -DestinationPath "$work\src"
Copy-Item -LiteralPath .\assets\DebugSimProbe -Destination "$work\src" -Recurse
dotnet run --project "$work\src\DebugSimProbe\DebugSimProbe.csproj" -c Release
if ($LASTEXITCODE) { throw "DebugSimProbe failed" }
```

成功时输出 `PASS Sim` 和检查项。它在一个短暂显示的测试窗口里切换两份模型，验证第一份启动后第二份仍离线，切回第一份仍在线，最后关闭。检查真实按钮的命令引用、图标、参数对象身份和灯的绑定。调用命令走 `ExecuteAsync`，没有模拟物理鼠标，也没有验证多台设备同时上线。若看到 `WA尚未启动`，分开检查采集结果与 WebApi 生命周期。部分版本的 `DaqAbstract.DisposeAsync` 会尝试关闭从未启动的 WebApi，不能通过跳过释放来消除诊断。

## 再按风险运行宿主回归

用上一步的 `$work`。在有交互桌面的 Windows 会话运行。测试会创建窗口、切换主题和语言、启动本地模拟器与回环监听。自动截图仅用于不含真实配置的隔离环境。如需验证真实点击、悬浮、缩放和 WebView2 内容，另作桌面验证。

```powershell
$names = 'SNET_ALL_MENUS','SNET_UI_CAPTURE','SNET_TEST_FFMPEG'
$old = @{}
foreach ($key in $names) { $old[$key] = [Environment]::GetEnvironmentVariable($key) }
try {
    $env:SNET_ALL_MENUS = '1'
    $env:SNET_UI_CAPTURE = Join-Path $work 'screens'
    $env:SNET_TEST_FFMPEG = (Get-Command ffmpeg -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1).Source
    dotnet test "$work\src\Debug.slnx" -c Release --results-directory $work --logger "trx;LogFileName=debug.trx"
    if ($LASTEXITCODE) { throw "Debug tests failed" }
    [xml]$results = Get-Content -LiteralPath "$work\debug.trx" -Raw
    $results.TestRun.ResultSummary.Counters
    Get-ChildItem -LiteralPath "$work\screens" -Filter '*.png' | Select-Object Name, Length
}
finally {
    foreach ($key in $names) { [Environment]::SetEnvironmentVariable($key, $old[$key], 'Process') }
}
```

- 只跑 UI 链路时可给 `dotnet test` 加 `--filter FullyQualifiedName~NavigationLoadedTests`。默认仅抽样，`SNET_ALL_MENUS=1` 才会遍历其余入口。`SNET_UI_CAPTURE` 按标记保存 WPF 内容区，同一标记多次出现会覆盖早期画面。对照 `MenuItemsOperate` 与底部菜单核对**文件名集合**。此基线为 65 个入口，新增页面后应按实际标记重新统计。
- 检查 TRX 的通过、失败、未运行计数及日志。没有 FFmpeg 时相关集成用例会标为不确定或跳过。保留所需的 TRX 与脱敏截图，结束后关闭本轮启动的进程、释放端口，清理临时副本和构建产物。

## 如何判断真的修好

| 故障 | 复现与断言 | Debug 中的入口 |
| --- | --- | --- |
| 换肤或双击后内容错误 | 不只断言左侧选中项。比较 `SelectedContent`、模型选中项、视图可见性和对象身份。换肤再返回，确认单击、双击、底栏、关闭其他页互不干扰 | `NavigationLoadedTests.VerifyNavigationAfterThemeChange`、`VerifyTabLifetime` |
| 属性页改值无效 | 在内部输入框编辑，不先失焦。依次核对绑定源、驱动参数、实际监听端口或请求结果。输入非法字符后不得沿用上次有效数值 | `VerifyProtocolPages` 的 `EditConnection`、`SetParameter`、`FindParameterEditor` |
| 表头截断、空表正常而有数据时异常 | 插入一行只读布尔字段，滚到目标列并等待生成。比较表头和单元格自然宽度与实际列宽。用键盘切页、缩窄窗口、切语言后重新测量 | `AssertFitsColumn`、`ScrollIntoView`、`CheckHeaderAlignment` |
| IEC 切换后状态串页 | 61850 在回环端点验证配置和失败处理。101、103、104 选择模拟器验证启停、指示灯和状态。清消息后 SOE 应保留。切换后再送达旧事件，检查客户端身份和当前协议 | `IecWorkspaceModel.OnTick`、`RefreshStatusAsync`、`IecUtilityTests` |
| 服务有日志但请求丢失 | 无效端口先失败，修正后启动并验证信息页。分别查 CORS 预检、正常请求、拒绝请求、并发请求路径和清空，停止后复用同一端口 | `VerifyProtocolPages`、`DaHttpServiceModel.OnRequestCompleted` |
| 导出成功但文件缺失、取消后原件变化 | 让第二个目标预先存在、让写入委托抛错、在提交前取消。对照旧文件内容和本轮临时文件清单 | `OpcUaNodeExportTests`、`IecUtilityTests`、`GifConversionTests` |

在 STA 测试中等待命令时保持 Dispatcher 处理消息。参考 `NavigationLoadedTests.WaitFor` 的限时消息循环。对日志等异步结果，先订阅文档变化，写入本轮唯一标识，再限时等到它出现在文档中。复验时分开记录控件树、模拟协议、回环传输和真机证据，避免把测试程序启动等同于交互成功。
