# 在不接入实际服务的情况下联调

默认 Gallery 不绑定服务。加 `--example` 才会创建 [ExampleHost](../samples/Gallery/ExampleHost.cs)。它只在内存中传递显示文本、通知与取消信号，不读取目标，不产生真实安全结论，不修改系统。示例属于 `samples`，不会编入 `GuardUI` 类库。

## 桌面示例

```powershell
dotnet run --project samples/Gallery -c Release -- --example
```

- 在首页点“选择文件”：示例宿主返回一段文字而不是打开文件选择器。取消范围确认不会调用任务接口。
- 再次选择并确认：查看等待回调、切换页面、返回任务、取消或等待结束。结束时只显示“示例回调”，不宣称安全。宿主通过事件更新最近记录，关闭应用即丢弃。
- 进入设置 → 常规或扫描记录 → 操作日志，查看 `UiAction` 的回执。其他业务操作没有授权，不会被自动启用。
- 开启大字，切换主题。示例没有注入 `IsSystemDark` 或持久化回调，因此跟随系统不可选，手动设置只在当前会话生效。

## 向导示例

先写视图选择参数，再写 `--example`：

```powershell
dotnet run --project samples/Gallery -c Release -- --install-view --example
```

```powershell
dotnet run --project samples/Gallery -c Release -- --remove-view --example --light
```

安装页浏览返回文字占位符；清空路径时 `Validate` 返回提示并禁用提交。切换范围时编辑值独立保留。提交后宿主短暂等待并返回演示说明，不启动任何外部程序。卸载页只展示演示清单。

## 接入你自己的服务

从 [Gallery 的组合根](../samples/Gallery/Program.cs) 开始。实际项目不必实现全部接口，也不必把它们写在同一个类中。例如只接设置和日志：

```csharp
using GuardUI;

public sealed class SettingsHost : IActionHost
{
    public bool Supports(UiAction action) => action is UiAction.General or UiAction.Logs;

    public Task<string> InvokeAsync(ActionRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Supports(request.Action)) throw new NotSupportedException();
        return Task.FromResult($"已收到 {request.Action} 的界面请求。");
    }
}
```

```csharp
var window = new GuardUI.MainWindow(new GuardUI.UiServices
{
    Actions = new SettingsHost(),
    Initial = new GuardUI.UiSnapshot { Health = "仅连接了设置与日志入口" }
});
window.Show();
```

然后将接口适配器传给 `UiServices.Scan`、`UiServices.State` 或 `WizardWindow`。只启用支持的操作，先用测试宿主走通取消、失败、重复点击和窗口关闭，再接业务实现。完整契约见[桌面](desktop.md)、[动作](actions.md)与[向导](wizard.md)。
