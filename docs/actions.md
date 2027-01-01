# 全部操作 ID 与确认边界

`IActionHost` 用于短操作或打开宿主自己的窗口；需要返回逐项发现、进度或复扫的自定义任务使用 [IScanHost](desktop.md#任务请求与取消)。向导使用独立的 [IWizardHost](wizard.md)。

```csharp
public interface IActionHost
{
    bool Supports(UiAction action);
    Task<string> InvokeAsync(ActionRequest request, CancellationToken token);
}
```

`Supports` 只有明确返回 `true` 才启用；未绑定、返回 `false` 或查询抛错时均不可用。能力变化后通过 `IUiStateHost.SnapshotChanged` 或 `MainWindow.Refresh()` 重新读取。点击提交时再次核对能力。`InvokeAsync` 的结果是展示在窗口顶部的可公开提示；空文本清除提示。与 UI 调度无关的耗时操作须由宿主异步完成。同一窗口一次只转发一个通用请求，忙时不排队。窗口关闭时令牌取消，异常转为通用提示。页面跳转和查看帮助不会调用业务接口。

## 导航和枚举对照

| 一级页 / AutomationId | 用户动作 | `UiAction` 或专用入口 |
|---|---|---|
| 安全首页 `HomeNav` | 选文件、选目录、拖入、最近记录 | `IScanHost`、`UiSnapshot.History` |
| 病毒查杀 `ScanNav` | 快速、完整 | `QuickScan`、`FullScan` |
| 病毒查杀 | 自定义、重试、取消 | `IScanHost`、任务令牌 |
| 安全防护 `ProtectionNav` | 文件、行为、勒索、可移动设备 | `FileGuard`、`BehaviorGuard`、`RansomGuard`、`UsbGuard` |
| 安全工具 `ToolsNav` | 文件分析、启动项、进程、粉碎工具 | `FileAnalysis`、`StartupManager`、`ProcessViewer`、`Shredder` |
| 隔离区 `QuarantineNav` | 恢复、删除确认 | `RestoreItem`、`DeleteItem`，附 `ItemId` |
| 扫描记录 `HistoryNav` | 日志入口 | `Logs` |
| 更新中心 `UpdateNav` | 检查完整性、检查更新、下载、重试 | `CheckIntegrity`、`CheckUpdates`、`DownloadUpdate`、`RetryDownload` |
| 设置中心 `SettingsNav` | 常规、扫描、防护、通知、隐私、记录 | `General`、`ScanSettings`、`GuardSettings`、`Notifications`、`Privacy`、`Retention` |
| 设置中心 | 外观、重置 | `AppearanceChanged`，不是通用命令 |
| 关于 `AboutNav` | 产品信息、组件许可、查看全文 | `ProductInfo`、`Documents`，不读取文件 |

上表覆盖 23 个 `UiAction`。除隔离确认外 `ActionRequest.ItemId` 默认为 `null`。`FeatureCatalog` 中 `Command == null` 表示本地外观页面。完整扫描模式、文件分析等普通入口发送的是动作意图，不会内置默认扫描范围、自动运行系统工具或执行处置。`Shredder` 仅用于请求打开宿主的工具界面，不携带文件或删除许可。涉及不可逆操作时，宿主必须在自己的流程中再次校验身份、对象与用户决定。

## 隔离记录

`QuarantineState` 工厂方法和字段见 [QuarantineState.cs](../src/GuardUI/QuarantineState.cs)：

- `Unavailable`：未接入；`Loading`：正在获取；`Failed(提示)`：读取失败；`Ready([])`：已接入但没有记录。搜索无匹配是另一种显示状态。
- `Ready(items)`：每个 `QuarantineItem(Id, Name, OriginalPath, Reason, Status, StatusMessage)` 需要唯一、非空、稳定的 `Id`。`Status` 为 `Ready`、`Conflict` 或 `Failed`；后两种状态可显示原因，不能提交。路径仅展示，调用方不应凭它确定要处理的对象。
- 列表详情中的恢复和删除先打开确认框。只有可处理的记录、有效的 ID 和支持的命令同时满足时才允许确认。无记录的“预览隔离详情”永远不能提交。换入新的隔离状态实例时旧确认失效。Esc/取消不调用宿主。
- 提交发送 `ActionRequest(UiAction.RestoreItem, id)` 或 `ActionRequest(UiAction.DeleteItem, id)`，但不会自行修改列表。宿主负责验证当前状态与权限、处理冲突、提供可展示结果并刷新快照。

## 更新中心

打开“下载与重试”“更新历史”只切换视图。`CheckUpdates` 不代表下载许可；`DownloadUpdate` 和 `RetryDownload` 单独声明能力。检查结果由返回文本和新快照驱动，控件库不包含 HTTP 请求、更新源、版本比较或写盘代码。
