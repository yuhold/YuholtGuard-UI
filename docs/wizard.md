# 安装与卸载向导

`WizardWindow` 是 WPF 视图，不是安装程序。它只处理范围选择、路径文字、按钮、进度显示和动画。没有安装载荷、提权、注册表写入、快捷方式创建、文件校验、复制或删除代码。默认不附带任何宿主，也不会在计算机上查询安装位置。

## 打开窗口

在现有 WPF 应用调用 `UiTheme.Initialize` 后，从 UI 线程打开。`owner` 是已有的 `Window`，`host` 可以为 `null`：

```csharp
static void ShowWizard(System.Windows.Window owner, GuardUI.IWizardHost? host)
{
    var options = new GuardUI.WizardOptions
    {
        Product = new GuardUI.ProductInfo(Name: "示例应用", Version: "1.0"),
        Dark = true,
        InitialScope = GuardUI.InstallScope.CurrentUser,
        UserPath = "个人位置示例",
        SharedPath = "共享位置示例",
        RemoveSummary = "由宿主说明将移除的内容",
        KeepSummary = "由宿主说明将保留的内容"
    };
    new GuardUI.WizardWindow(GuardUI.WizardKind.Install, options, host)
        { Owner = owner }.ShowDialog();
}
```

把 `WizardKind.Install` 换成 `WizardKind.Remove` 打开卸载确认。卸载页不允许编辑目标；由宿主选定 `InitialScope` 并传入相应的 `UserPath` 或 `SharedPath`。不要将未经核实的外部输入当作真实卸载目标。

## 参数与调用时序

| `WizardOptions` | 含义 |
|---|---|
| `Product` | 品牌文字与版本来自 `ProductInfo`，不探测本机软件 |
| `Dark` | 初始向导外观，默认深色。右上角可切换，作用域仅为当前窗口 |
| `UserPath` / `SharedPath` | 两个范围的初始文字，默认均为空。编辑值只在当前窗口内分别保留；恢复默认只还原当前范围 |
| `InitialScope` | `CurrentUser` 或 `AllUsers`，默认前者。改变范围不会触发 Windows 授权 |
| `RemoveSummary` / `KeepSummary` | 卸载前展示的两段清单，由宿主保证与实际行为一致 |

```csharp
public interface IWizardHost
{
    string? Validate(WizardRequest request);
    Task<string?> BrowseAsync(InstallScope scope, CancellationToken token);
    Task<string> SubmitAsync(WizardRequest request, IProgress<WizardProgress> progress,
                             CancellationToken token);
}
```

- **验证**：`WizardRequest(Kind, Scope, Location, DesktopShortcut)` 为当前输入。范围、路径、复选框变动时调用 `Validate`，提交前再调用。仅 `null` 表示通过；其他值是提示文字。该方法在 UI 线程上运行，应快速返回且无副作用。卸载时 `DesktopShortcut` 始终为 `false`。未提供宿主则浏览和提交均禁用。
- **浏览**：`BrowseAsync` 由宿主自行提供交互，返回完整显示路径或 `null` 表示取消；视图不拼接文件夹名、不验证磁盘、不创建目录。
- **提交**：仅用户确认后调用 `SubmitAsync`。`WizardProgress(Fraction, Stage, Detail)` 中 `Fraction` 为 0 到 1 的比例；非有限数忽略，越界值限制到此范围。视图只显示上报的文字和比例，不生成时间驱动的假进度。业务结果由方法返回的可展示文本表达；成功返回后只保留关闭按钮，不重复调用。
- **取消与失败**：点击取消或 Esc 通知活动令牌，关闭窗口也会请求取消。宿主应响应令牌、自行管理事务和回滚；界面关闭不等于操作已撤销。异常或取消时仍打开的向导恢复输入页。卸载确认不是回车默认按钮。
- **职责**：能力判断、真实身份与权限检查、范围核对、输入安全、数据保留、错误日志均属于宿主。不要在 `Validate`、展示页面、主题切换或浏览时执行安装与卸载。

无副作用示例：[ExampleHost.cs](../samples/Gallery/ExampleHost.cs)。窗口实现：[WizardWindow.xaml.cs](../src/GuardUI/Views/WizardWindow.xaml.cs)。
