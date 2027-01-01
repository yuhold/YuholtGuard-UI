using GuardUI;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

internal static class Program
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
        Console.WriteLine("PASS " + message);
    }
    private static IEnumerable<FrameworkElement> Children(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); ++i)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement { IsVisible: true } el) yield return el;
            foreach (var nested in Children(child)) yield return nested;
        }
    }
    private static T Find<T>(Window window, string id) where T : FrameworkElement
    {
        window.UpdateLayout();
        return Children(window).OfType<T>().First(c => AutomationProperties.GetAutomationId(c) == id);
    }
    private static void Click(Window window, string id)
    {
        var button = Find<ButtonBase>(window, id);
        Check(button.IsEnabled, id);
        if (button is RadioButton nav) nav.IsChecked = true;
        else button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }
    [STAThread]
    public static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        UiTheme.Initialize(app);
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { await Run(); app.Shutdown(0); }
            catch (Exception ex) { Console.Error.WriteLine(ex); app.Shutdown(1); }
        });
        return app.Run();
    }
    private static async Task Run()
    {
        var shell = new MainWindow();
        shell.Show();
        Check(!Find<Button>(shell, "PickFile").IsEnabled && !Find<Button>(shell, "PickFolder").IsEnabled, "no default scanner");
        foreach (var pair in new[] { ("ScanNav","QuickScan"), ("ProtectionNav","FileGuard"), ("ToolsNav","FileAnalysis"),
            ("QuarantineNav","QuarantineSearch"), ("HistoryNav","HistorySearch"), ("UpdateNav","CheckIntegrity"),
            ("SettingsNav","Appearance"), ("AboutNav","Licenses"), ("HomeNav","PickFile") })
        {
            Click(shell, pair.Item1);
            Check(Find<FrameworkElement>(shell, pair.Item2).IsVisible, pair.Item2);
        }
        Click(shell, "UpdateNav");
        Check(!Find<Button>(shell, "CheckUpdates").IsEnabled, "no update service");
        Click(shell, "QuarantineNav"); Click(shell, "QuarantinePreview"); Click(shell, "QuarantineDeletePreview");
        var page = (QuarantinePage)shell.FindName("Quarantine");
        Check(!((Button)page.FindName("Confirm")).IsEnabled, "preview cannot submit");
        page.GoBack(); shell.Close();
        foreach (var kind in Enum.GetValues<WizardKind>())
        {
            var wizard = new WizardWindow(kind); wizard.Show();
            Check(!Find<Button>(wizard, "SetupNext").IsEnabled, "unbound " + kind);
            Click(wizard, "SwitchTheme"); wizard.Close();
        }
        var fake = new TestHost();
        var connected = new MainWindow(new UiServices { Actions = fake, Scan = fake });
        connected.Show();
        Check(Find<Button>(connected, "PickFile").IsEnabled, "injected selection");
        Click(connected, "ProtectionNav"); Click(connected, "FileGuard"); Click(connected, "FeatureAction");
        Check(fake.Last == UiAction.FileGuard, "action ID");
        Click(connected, "ToolsNav"); Click(connected, "Shredder");
        Check(!Find<Button>(connected, "FeatureAction").IsEnabled, "capabilities are explicit");
        Click(connected, "HomeNav");
        // Confirmation.ShowDialog runs a nested dispatcher loop; queue the click before opening it.
        _ = connected.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var dialog = Application.Current.Windows.OfType<Confirmation>().Single();
            ((Button)dialog.FindName("Accept")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }));
        Click(connected, "PickFile");
        await connected.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Check(Find<Button>(connected, "RetryScan").IsEnabled, "host report displayed");
        connected.Close();

        var state = new TestState();
        var updated = new MainWindow(new UiServices { State = state, Actions = fake });
        updated.Show();
        Click(updated, "QuarantineNav");
        var items = QuarantineState.Ready([new QuarantineItem("record-1", "Example", "display only", "test")]);
        state.Push(new UiSnapshot { Quarantine = items });
        await updated.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Click(updated, "QuarantineRecord");
        Click(updated, "QuarantineRestorePreview");
        var quarantine = (QuarantinePage)updated.FindName("Quarantine");
        var confirm = (Button)quarantine.FindName("Confirm");
        Check(confirm.IsEnabled, "enabled only for a supported action on a real row");
        confirm.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Check(fake.Last == UiAction.RestoreItem && fake.LastId == "record-1", "confirmation passes stable ID rather than display path");
        await updated.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Click(updated, "QuarantineDeletePreview");
        Check(!confirm.IsEnabled, "unsupported delete remains disabled");
        state.Push(new UiSnapshot());
        await updated.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Check(!confirm.IsEnabled && !quarantine.GoBack(), "new snapshot invalidates stale confirmation");
        Click(updated, "HomeNav");
        await Task.Run(() => state.Push(new UiSnapshot { Health = "host status" }));
        await updated.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Check(Find<TextBlock>(updated, "EngineStatus").Text == "host status", "background snapshot on UI dispatcher");
        updated.Close();
        Check(!state.Attached, "unsubscribed on close");

        var adapter = new TestWizard();
        var options = new WizardOptions { UserPath = "user", SharedPath = "group" };
        var form = new WizardWindow(WizardKind.Install, options, adapter);
        form.Show();
        var path = Find<TextBox>(form, "Destination");
        path.Text = "";
        Check(!Find<Button>(form, "SetupNext").IsEnabled, "host rejects invalid input");
        Click(form, "Browse");
        Click(form, "AllUsers");
        Check(path.Text == "group", "scope-specific value");
        Click(form, "CurrentUser");
        Check(path.Text == "selected", "host selection retained");
        Click(form, "SetupNext");
        Check(adapter.Last?.Location == "selected", "submitted selection");
        await form.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Click(form, "SetupCancel");
        await form.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        Check(adapter.Cancelled, "cancellation signaled to host");
        Click(form, "SetupNext");
        Click(form, "SetupNext");
        Check(adapter.Calls == 2 && !form.IsVisible, "finish closes without a second submission");
    }

    private sealed class TestState : IUiStateHost
    {
        public UiSnapshot Snapshot { get; private set; } = new();
        public event EventHandler? SnapshotChanged;
        public bool Attached => SnapshotChanged != null;
        public void Push(UiSnapshot snapshot)
        {
            Snapshot = snapshot;
            SnapshotChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class TestWizard : IWizardHost
    {
        public WizardRequest? Last { get; private set; }
        public bool Cancelled { get; private set; }
        public int Calls { get; private set; }
        public string? Validate(WizardRequest request) => request.Location.Length == 0 ? "Select a location" : null;
        public Task<string?> BrowseAsync(InstallScope scope, CancellationToken token) => Task.FromResult<string?>("selected");
        public async Task<string> SubmitAsync(WizardRequest request, IProgress<WizardProgress> progress, CancellationToken token)
        {
            Last = request;
            if (++Calls == 1)
            {
                progress.Report(new(.5, "Test", "Waiting for cancellation"));
                using var registration = token.Register(() => Cancelled = true);
                await Task.Delay(Timeout.Infinite, token);
            }
            return "Display only";
        }
    }

    private sealed class TestHost : IActionHost, IScanHost
    {
        public UiAction? Last { get; private set; }
        public string? LastId { get; private set; }
        public bool Supports(UiAction action) => action is UiAction.FileGuard or UiAction.RestoreItem;
        public Task<string> InvokeAsync(ActionRequest request, CancellationToken token)
        {
            Last = request.Action;
            LastId = request.ItemId;
            return Task.FromResult("UI test only");
        }
        public Task<string?> SelectAsync(TargetKind kind, CancellationToken token) => Task.FromResult<string?>("test-item");
        public Task<ScanReport> RunAsync(ScanRequest request, IProgress<ScanProgress> progress, CancellationToken token) =>
            Task.FromResult(new ScanReport(request, DateTime.Today, "测试状态", "测试摘要", "仅用于控件测试", []));
    }
}
