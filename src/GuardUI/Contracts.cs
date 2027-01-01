namespace GuardUI;

// Host-owned DTOs. The view never interprets a path, evaluates a finding, or persists data.
public enum TargetKind { File, Folder, Dropped }
public enum Verdict { Neutral, Info, Review, Threat, Failed }
public sealed record ScanRequest(TargetKind Kind, string Target);
public sealed record ScanProgress(string Stage, string Current, int Done, int? Total);
public sealed record Finding(string Path, string Label, string Detail, string Format = "", Verdict Verdict = Verdict.Neutral);
public sealed record ScanReport(ScanRequest Request, DateTime Started, string Status, string Summary,
    string Outcome, IReadOnlyList<Finding> Findings, int Done = 0)
{
    public string Target => Request.Target;
}
public interface IScanHost
{
    Task<string?> SelectAsync(TargetKind kind, CancellationToken token);
    Task<ScanReport> RunAsync(ScanRequest request, IProgress<ScanProgress> progress, CancellationToken token);
}

public enum UiAction
{
    QuickScan, FullScan, FileAnalysis, FileGuard, BehaviorGuard, RansomGuard, UsbGuard,
    StartupManager, ProcessViewer, Shredder, General, ScanSettings, GuardSettings,
    Notifications, Privacy, Retention, Logs, CheckIntegrity, CheckUpdates,
    DownloadUpdate, RetryDownload, RestoreItem, DeleteItem
}
public sealed record ActionRequest(UiAction Action, string? ItemId = null);
public interface IActionHost
{
    bool Supports(UiAction action);
    Task<string> InvokeAsync(ActionRequest request, CancellationToken token);
}

public sealed record AboutDocument(string Name, string Text);
public sealed record Appearance(bool Dark = false, bool Large = false, bool FollowSystem = false);
public sealed record ProductInfo(string Name = "安全中心", string Subtitle = "Guard UI", string Version = "未提供",
    string Provider = "未提供", string Engine = "未接入", string Rules = "未提供", string Source = "未提供",
    string Description = "此界面不包含检测、防护或处置能力。", string Signature = "未提供签名信息");
public sealed record UiSnapshot
{
    public string Health { get; init; } = "未接入服务";
    public string Advice { get; init; } = "仅展示界面，不代表设备的防护状态。";
    public IReadOnlyList<ScanReport> History { get; init; } = [];
    public string? HistoryError { get; init; }
    public QuarantineState Quarantine { get; init; } = QuarantineState.Unavailable;
    public string UpdateHistory { get; init; } = "尚未提供更新记录。";
    public string DownloadStatus { get; init; } = "尚未提供下载状态。";
}
public interface IUiStateHost
{
    UiSnapshot Snapshot { get; }
    event EventHandler? SnapshotChanged;
}

public sealed record UiServices
{
    public ProductInfo Product { get; init; } = new();
    public IReadOnlyList<AboutDocument> Documents { get; init; } = [];
    public UiSnapshot Initial { get; init; } = new();
    public IUiStateHost? State { get; init; }
    public Appearance Appearance { get; init; } = new();
    public Action<Appearance>? AppearanceChanged { get; init; }
    public Func<bool>? IsSystemDark { get; init; }
    public IScanHost? Scan { get; init; }
    public IActionHost? Actions { get; init; }
}

public enum WizardKind { Install, Remove }
public enum InstallScope { CurrentUser, AllUsers }
public sealed record WizardRequest(WizardKind Kind, InstallScope Scope, string Location, bool DesktopShortcut);
public sealed record WizardProgress(double Fraction, string Stage, string Detail);
public sealed record WizardOptions
{
    public ProductInfo Product { get; init; } = new();
    public bool Dark { get; init; } = true;
    public string UserPath { get; init; } = "";
    public string SharedPath { get; init; } = "";
    public InstallScope InitialScope { get; init; } = InstallScope.CurrentUser;
    public string RemoveSummary { get; init; } = "未提供移除清单";
    public string KeepSummary { get; init; } = "未提供保留清单";
}
public interface IWizardHost
{
    // Return null to enable the action. Otherwise return a human-readable reason.
    string? Validate(WizardRequest request);
    Task<string?> BrowseAsync(InstallScope scope, CancellationToken token);
    Task<string> SubmitAsync(WizardRequest request, IProgress<WizardProgress> progress, CancellationToken token);
}
