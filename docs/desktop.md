# 桌面宿主接入

入口为 `new GuardUI.MainWindow(UiServices? integration = null)`。接口和所有字段以 [Contracts.cs](../src/GuardUI/Contracts.cs) 为准。没有服务时传 `null` 或 `new UiServices()`，九页、详情、返回和外观仍可使用，未绑定的业务动作不可执行。

## 组合根与所有权

| `UiServices` 属性 | 何时使用 | 未提供时 |
|---|---|---|
| `Product` | `ProductInfo`：`Name`、`Subtitle`、`Version`、`Provider`、`Engine`、`Rules`、`Source`、`Description`、`Signature`，只展示文本 | 中性标题、未接入说明 |
| `Documents` | 关于页文档列表，每个 `AboutDocument(Name, Text)` 是一份纯文本；使用稳定、唯一的名称 | 空列表 |
| `Initial` | 首次快照，静态接入时使用 | 无数据 |
| `State` | `IUiStateHost`，如提供则以其 `Snapshot` 为准，不和 `Initial` 合并 | 只使用 `Initial` |
| `Appearance` | `Appearance(Dark, Large, FollowSystem)`，三项默认 `false` | 浅色标准文字 |
| `AppearanceChanged` | 用户更改或恢复默认时收到新 `Appearance`。回调自行决定是否持久化，须快速返回 | 仅在本次会话应用 |
| `IsSystemDark` | 返回系统是否为深色；开启跟随时由 UI 调用。系统变化后宿主调用窗口 `Refresh()` | 跟随选项禁用 |
| `Scan` | `IScanHost`，负责选择目标、报告进度、处理取消及返回报告 | 选择、拖放和复扫不可用 |
| `Actions` | `IActionHost`，按操作 ID 声明能力 | 业务按钮禁用，详情可浏览 |

`UiServices` 和产品信息用于构造窗口。需要更新实时数据时，替换整个 `UiSnapshot`；不要在后台线程修改已经传入的列表。由宿主负责创建、释放服务和管理权限，窗口只取消请求、解绑订阅。

## 实时状态与历史

`IUiStateHost` 提供 `UiSnapshot Snapshot { get; }` 和 `event EventHandler? SnapshotChanged`。请先替换快照，再发事件。事件可以来自后台线程；窗口将读取工作调度到自己的 `Dispatcher`，读取的是**最新**快照，关闭后解除订阅。`Snapshot`、`Supports` 和配置回调必须是快速、非阻塞调用。主动刷新时从 UI 线程调用 `window.Refresh()`；后台可用 `await window.Dispatcher.InvokeAsync(window.Refresh)`。

| `UiSnapshot` | 显示位置 |
|---|---|
| `Health` / `Advice` | 首页状态与建议、更新页状态。只展示宿主提供的内容 |
| `History` | `IReadOnlyList<ScanReport>`，按传入顺序展示，首页取前三条，宿主应将新记录放在前面 |
| `HistoryError` | 可公开显示的读取错误；无错误传 `null`。读取失败与空列表不同 |
| `Quarantine` | [只读列表及确认交互](actions.md#隔离记录) |
| `UpdateHistory` / `DownloadStatus` | 更新详情两个子页面的状态文本 |

记录页按 `Started` 的本地日历日期筛选今天、近 7 天、近 30 天；状态筛选来自 `Status` 的不同值。搜索匹配目标、发现项路径和详情，不区分大小写。控件库**不会自行追加或写入历史**。要在首页与记录页看到新任务，由宿主在取得结果后更新 `History` 并触发 `SnapshotChanged`。

## 任务请求与取消

```csharp
public interface IScanHost
{
    Task<string?> SelectAsync(TargetKind kind, CancellationToken token);
    Task<ScanReport> RunAsync(ScanRequest request, IProgress<ScanProgress> progress,
                              CancellationToken token);
}
```

1. 用户点选择文件或文件夹，UI 发送 `TargetKind.File` 或 `Folder`。宿主决定如何选择；`null` 或空文本表示取消，不弹确认框。只有注入 `Scan` 才接收单个拖入目标；拖入用 `Dropped`，不调用 `SelectAsync`，UI 不访问文件系统来猜测类型。
2. 选择、拖入、重新扫描都要经过确认。确认后仅向 `RunAsync` 发送 `ScanRequest(Kind, Target)`。`Target` 是未经验证的显示字符串；由宿主验证实际目标和用户权限，不可直接作为命令。不要阻塞 UI 线程。
3. `progress.Report(new ScanProgress(Stage, Current, Done, Total))` 传递当前阶段、显示目标、已处理数、总数。`Total` 为 `null` 或非正数时使用未知总量样式。使用有意义的非负计数，避免高频刷新。任务可跨页面继续；迟到的旧进度会被忽略。
4. 点击取消或关闭窗口会通知 `CancellationToken`。宿主应尽快结束并按约定抛出 `OperationCanceledException`，取消不等于成功。一次窗口只接受一个选择/扫描请求。异常显示通用失败提示，不自动重试、不保存原始异常。
5. 返回 `ScanReport(Request, Started, Status, Summary, Outcome, Findings, Done)`；`Done` 默认 0。`Started` 用本地时间；`Status` 是标题及筛选值，`Summary`、`Outcome` 是人类可读说明。`Findings` 不得为 null，空列表用 `[]`。`Finding(Path, Label, Detail, Format, Verdict)` 全由宿主提供。`Verdict` 取 `Neutral / Info / Review / Threat / Failed`，只影响显示，不计算分数、不生成检测结论。

参见 [可运行示例](../samples/Gallery/ExampleHost.cs) 和 [完整操作表](actions.md)。
