## 1. 继承链契约

```
你的 Operate 类
  └─ 必须继承 DaqAbstract<你的Operate类, 你的Data.Basics>
       └─ DaqAbstract 继承 CoreUnify（自动提供：单例、事件、日志、多语言、参数、WebApi）
            └─ 必须实现 8 个抽象异步方法 + 2 个虚属性（强烈建议重写，否则 UI 显示类型全名/空描述）
            └─ 同步方法是薄封装：`=> XxxAsync().GetAwaiter().GetResult()`，从基类自动继承
```

> **✅ 继承即得（v26.226.1+，无需自己实现）：**
> - **地址自动组包**：`Packer` / `PackerAsync` / `UnPacker` / `UnPackerAsync`（IPacker 契约）——继承 DaqAbstract 即内置，公开字段 `packerHandler` / `bytesHandler` 可直接使用；四个 `UnPacker`/`UnPackerAsync` 重载均带 `bool isStringReverseByteWord = false`（v26.235.2+：`String` 解包按 16 位字反转字节，连接级配置如欧姆龙 FINS）
> - **WebAPI**：`WAOn` / `WAOff` / `WAStatus` / `WARequestExample`（IWA，6 个 HTTP 端点自动暴露）
> - **克隆**：`CloneThis` / `CloneThisAsync`（IClone，克隆不入单例池）
> - **参数更新**：`UpdateArgs<T>` / `UpdateArgsAsync` / `GetBasicsArgs` / `GetAutoAllocatingArgs`（IArgs）
> - 直接实现 `IDaq`（不继承 DaqAbstract）的插件必须**自己实现全部 6 个组包方法**——继承 DaqAbstract 即可免费获得

```csharp
public class XxxOperate : DaqAbstract<XxxOperate, XxxData.Basics>, IDaq
{
    // ============ 2 个虚属性（强烈建议重写）============
    protected override string CN => "中文名称";
    protected override string CD => "中文描述";

    // ============ 构造函数 ============
    public XxxOperate() : base() { LanguageHandler(); }
    public XxxOperate(XxxData.Basics basics) : base(basics) { LanguageHandler(); }

    // ============ LanguageHandler（可选：如需 UI 中英文热切换才实现）============
    // 注册语言切换事件：UI 中英文热切换时刷新插件内部字符串资源
    // 无需语言资源切换的插件可省略（如 Snet.PerformanceTesting 的构造函数就无此逻辑）
    // 参考真实插件实现（如 Snet.Beckhoff/BeckhoffOperate.cs:1978）：
    private void LanguageHandler()
    {
        OnLanguageEventAsync -= LanguageEventAsync;
        OnLanguageEventAsync += LanguageEventAsync;
    }

    private Task LanguageEventAsync(object? sender, EventLanguageResult e)
    {
        switch (e.Language ??= Snet.Model.@enum.LanguageType.zh)
        {
            case Snet.Model.@enum.LanguageType.zh:
                StringResources.SetLanguageChinese();      // 你的中文资源切换逻辑
                break;
            case Snet.Model.@enum.LanguageType.en:
                StringResources.SeteLanguageEnglish();     // 你的英文资源切换逻辑
                break;
        }
        return Task.CompletedTask;
    }

    // ============ 8 个抽象异步方法（核心实现）============
    public override async Task<OperateResult> OnAsync(CancellationToken token = default) { ... }
    public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default) { ... }
    public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default) { ... }
    public override async Task<OperateResult> GetBaseObjectAsync(CancellationToken token = default) { ... }
    public override async Task<OperateResult> ReadAsync(Address address, CancellationToken token = default) { ... }
    public override async Task<OperateResult> WriteAsync(ConcurrentDictionary<string, (object, EncodingType?)> values, CancellationToken token = default) { ... }
    public override async Task<OperateResult> SubscribeAsync(Address address, CancellationToken token = default) { ... }
    public override async Task<OperateResult> UnSubscribeAsync(Address address, CancellationToken token = default) { ... }

    // 同步方法自动从基类继承（无需实现）：
    // On(), Off(), Read(), Write(), Subscribe(), UnSubscribe(), GetStatus(), GetBaseObject()
}
```

---
