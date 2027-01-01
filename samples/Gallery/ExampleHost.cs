using GuardUI;

// Opt-in wiring example: tokens and labels only, no file, network or system operations.
internal sealed class ExampleHost : IUiStateHost, IActionHost, IScanHost, IWizardHost
{
    public UiSnapshot Snapshot { get; private set; } = new()
    {
        Health = "纯界面示例 · 未连接真实服务",
        Advice = "示例只在内存中传递文本，不会检查文件。"
    };
    public event EventHandler? SnapshotChanged;

    public bool Supports(UiAction action) => action is UiAction.General or UiAction.Logs;
    public Task<string> InvokeAsync(ActionRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Supports(request.Action)) throw new NotSupportedException();
        return Task.FromResult($"示例收到 {request.Action}，没有执行任何操作。");
    }

    public Task<string?> SelectAsync(TargetKind kind, CancellationToken token) =>
        Task.FromResult<string?>("示例目标 · " + kind);

    public async Task<ScanReport> RunAsync(ScanRequest request, IProgress<ScanProgress> progress, CancellationToken token)
    {
        var started = DateTime.Now;
        // No path is read. Exercise progress and cancellation without reporting a security verdict.
        progress.Report(new("等待示例回调", "没有检查文件", 0, null));
        await Task.Delay(1500, token);
        var report = new ScanReport(request, started, "示例回调", "界面联调", "未读取目标，不提供检测结论。", []);
        Snapshot = Snapshot with { History = Snapshot.History.Prepend(report).Take(10).ToArray() };
        SnapshotChanged?.Invoke(this, EventArgs.Empty);
        return report;
    }

    public string? Validate(WizardRequest request) =>
        string.IsNullOrWhiteSpace(request.Location) ? "请输入演示文本" : null;
    public Task<string?> BrowseAsync(InstallScope scope, CancellationToken token) =>
        Task.FromResult<string?>("示例位置 · " + scope);
    public async Task<string> SubmitAsync(WizardRequest request, IProgress<WizardProgress> progress, CancellationToken token)
    {
        progress.Report(new(0, "界面演示", "未修改系统"));
        await Task.Delay(800, token);
        return "仅演示接口回调，没有安装或移除任何内容。";
    }
}
