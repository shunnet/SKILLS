## 7. 完整模板（AI 填写采集逻辑）

> **异步架构说明：** DaqAbstract 的 8 个抽象方法现全部为异步（`Task<OperateResult>` + `CancellationToken`）。
> 同步方法（`On()`, `Off()`, `Read()`, `Write()`, `Subscribe()`, `UnSubscribe()`, `GetStatus()`, `GetBaseObject()`）
> 是基类中的薄封装 `=> XxxAsync().GetAwaiter().GetResult()`，从基类自动继承，**插件无需实现**。

```csharp
using Snet.Core.@abstract;
using Snet.Core.extend;
using System.Collections.Generic;
using Snet.Core.handler;
using Snet.Core.subscription;
using Snet.Core.virtualAddress;
using Snet.Core.cache.process;    // 按需：进程缓存
using Snet.Core.cache.share;      // 按需：跨进程共享缓存
using Snet.Core.reflection;       // 按需：反射调用外部 DLL
using Snet.Log;
using Snet.Model.data;
using Snet.Model.@enum;
using Snet.Model.@interface;
using Snet.Utility;
using System.Collections.Concurrent;
using static XxxNamespace.XxxData;
using static Snet.Model.data.ParamModel;
using static Snet.Core.reflection.ReflectionData;  // 按需：反射配置

namespace XxxNamespace
{
    public class XxxOperate : DaqAbstract<XxxOperate, Basics>, IDaq
    {
        // ═══ 2 个虚属性（强烈建议重写）═══
        protected override string CN => "【AI 填写中文名称】";
        protected override string CD => "【AI 填写中文描述】";

        // ═══ 构造函数 ═══
        public XxxOperate() : base() { LanguageHandler(); }
        public XxxOperate(Basics basics) : base(basics) { LanguageHandler(); }

        // ═══ LanguageHandler（可选：如需语言热切换才实现，见第 1 章说明）═══
        private void LanguageHandler()
        {
            OnLanguageEventAsync -= LanguageEventAsync;
            OnLanguageEventAsync += LanguageEventAsync;
        }
        private Task LanguageEventAsync(object? sender, EventLanguageResult e)
        {
            switch (e.Language ??= Snet.Model.@enum.LanguageType.zh)
            {
                case Snet.Model.@enum.LanguageType.zh: /* 中文资源切换 */ break;
                case Snet.Model.@enum.LanguageType.en: /* 英文资源切换 */ break;
            }
            return Task.CompletedTask;
        }

        // ═══ 内部字段 ═══
        private SubscribeOperate? subscribeOperate;
        private VirtualAddressManage VAM = new();
        private ProcessCacheOperate? cache;    // 按需：进程缓存
        private ReflectionOperate? reflect;    // 按需：反射

        // ═══ OnAsync — 必须 try/catch，失败调用 OffAsync(true) ═══
        public override async Task<OperateResult> OnAsync(CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                // 【AI 在此实现连接逻辑】

                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                await OffAsync(true, CancellationToken.None);
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        // ═══ OffAsync — 必须 try/catch ═══
        public override async Task<OperateResult> OffAsync(bool hardClose = false, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                if (!hardClose)
                {
                    var status = await GetStatusAsync(token);
                    if (!status.GetDetails(out string? message))
                        return await EndOperateAsync(false, message, token: token);
                }

                if (subscribeOperate != null)
                {
                    await subscribeOperate.DisposeAsync();
                    subscribeOperate = null;
                }
                VAM?.Dispose();

                // 【AI 在此实现断开逻辑】

                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        // ═══ GetStatusAsync — 建议不包 try/catch（简单状态判断），logOutput: false 静默 ═══
        public override async Task<OperateResult> GetStatusAsync(CancellationToken token = default)
        {
            await BegOperateAsync(token);
            bool connected = /* AI：判断连接状态 */ false;
            return await EndOperateAsync(connected, logOutput: false, token: token);
        }

        // ═══ GetBaseObjectAsync — 禁止 try/catch，必须先 GetStatusAsync ═══
        public override async Task<OperateResult> GetBaseObjectAsync(CancellationToken token = default)
        {
            await BegOperateAsync(token);
            var status = await GetStatusAsync(token);
            if (!status.GetDetails(out string? message))
                return await EndOperateAsync(false, message, token: token);

            return await EndOperateAsync(true, resultData: /* 【AI 返回底层对象】 */, token: token);
        }

        // ═══ ReadAsync — 必须 try/catch ═══
        public override async Task<OperateResult> ReadAsync(Address address, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                if (!address.CheckAddress())
                    return await EndOperateAsync(false, "存在无效点位数据，操作失败", token: token);

                ConcurrentDictionary<string, AddressValue> param = new();
                foreach (var item in address.AddressArray)
                {
                    if (!item.IsEnable) continue;

                    bool IsVA = false;
                    VAM.InitVirtualAddress(item, out IsVA);

                    object? value = null;
                    string resultMsg = "失败";

                    if (IsVA)
                    {
                        value = VAM.Read(item);
                    }
                    else
                    {
                        // ═══ 【AI 在此实现采集逻辑】 ═══
                        // item.AddressName  = 用户配置的地址
                        // item.AddressDataType = 用户配置的数据类型
                        // 返回采集到的原始值 value，成功时设 resultMsg = "成功"
                    }

                    AddressValue? av = AddressHandler.ExecuteDispose(item, value, resultMsg);
                    if (av != null)
                        param.AddOrUpdate(item.AddressName, av, (k, v) => av);
                }
                return param.Count > 0
                    ? await EndOperateAsync(true, resultData: param, token: token)
                    : await EndOperateAsync(false, "读取失败", token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        // ═══ WriteAsync — 必须 try/catch ═══
        public override async Task<OperateResult> WriteAsync(
            ConcurrentDictionary<string, (object value, EncodingType? encodingType)> values,
            CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                foreach (var (addressName, (value, encoding)) in values)
                {
                    if (VAM.IsVirtualAddress(addressName))
                    {
                        VAM.Write(addressName, value);
                        continue;
                    }
                    // 【AI 在此实现写入逻辑】
                }
                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        // ═══ SubscribeAsync — 必须 try/catch ═══
        public override async Task<OperateResult> SubscribeAsync(Address address, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                if (!address.CheckAddress())
                    return await EndOperateAsync(false, "存在无效点位数据，操作失败", token: token);

                // 创建 SubscribeOperate（必须传 SubscribeData.Basics，并绑定 FunctionAsync = ReadAsync）
                // SubscribeOperate 自带轮询循环（按 HandleInterval 周期调用 FunctionAsync），无需自写 Task.Run！
                // 参考真实驱动：Snet.Siemens/SiemensOperate.cs:1963
                if (subscribeOperate != null)
                    return await EndOperateAsync(await subscribeOperate.SubscribeAsync(address, token), token: token);

                subscribeOperate = await SubscribeOperate.InstanceAsync(new SubscribeData.Basics()
                {
                    Address = new Address(new List<AddressDetails>(address.AddressArray)),
                    ChangeOut = basics.ChangeOut,
                    FunctionAsync = ReadAsync,          // ← 关键：把本插件的 ReadAsync 绑定为读取函数
                    AllOut = basics.AllOut,
                    HandleInterval = basics.HandleInterval,
                    SN = basics.SN,
                    TaskNumber = basics.TaskNumber
                }, token);
                // 订阅事件转发到本插件的数据/信息事件
                subscribeOperate.OnDataEventAsync += OnDataEventHandlerAsync;
                subscribeOperate.OnInfoEventAsync += OnInfoEventHandlerAsync;
                var started = await subscribeOperate.OnAsync(token);
                if (!started.Status)
                {
                    await subscribeOperate.DisposeAsync();
                    subscribeOperate = null;
                }
                return await EndOperateAsync(started, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }

        // ═══ UnSubscribeAsync — 必须 try/catch ═══
        public override async Task<OperateResult> UnSubscribeAsync(Address address, CancellationToken token = default)
        {
            await BegOperateAsync(token);
            try
            {
                var status = await GetStatusAsync(token);
                if (!status.GetDetails(out string? message))
                    return await EndOperateAsync(false, message, token: token);

                if (subscribeOperate != null)
                {
                    // 调 SubscribeOperate.UnSubscribeAsync 精确取消（参考 SiemensOperate.cs:1992）
                    return await EndOperateAsync(await subscribeOperate.UnSubscribeAsync(address, token), token: token);
                }
                return await EndOperateAsync(true, token: token);
            }
            catch (Exception ex)
            {
                return await EndOperateAsync(false, ex.Message, exception: ex, token: token);
            }
        }
    }
}
```

---
