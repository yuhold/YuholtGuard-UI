using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GuardUI;

public partial class MainWindow : Window
{
    private readonly UiServices services;
    private readonly CancellationTokenSource lifetime = new();
    private UiSnapshot snapshot;
    private RadioButton section = null!;
    private Feature? detail;
    private bool busy;

    public MainWindow(UiServices? integration = null)
    {
        services = integration ?? new();
        snapshot = services.Initial;
        InitializeComponent();
        ProductTitle.Text = services.Product.Name;
        ProductSubtitle.Text = services.Product.Subtitle;
        Title = $"{ProductTitle.Text} · {ProductSubtitle.Text}";
        Features.Open += OpenFeature;
        Features.Help += item => Prompt(item.Title, item.Guidance);
        Features.Execute += item => { if (item.Command is UiAction action) Request(new(action)); };
        Quarantine.CanInvoke = Supports;
        Quarantine.Requested += Request;
        Updates.Requested += Request;
        About.Apply(services.Product, services.Documents);
        FollowSystem.IsEnabled = services.IsSystemDark is not null;
        SetAppearance(services.Appearance);
        DateFilter.SelectedIndex = 0;
        section = HomeNav;
        KeyDown += OnKey;
        SizeChanged += (_, _) => Fit();
        StateChanged += (_, _) => Fit();
        Loaded += (_, _) => Fit();
        if (services.State is { } state) state.SnapshotChanged += OnSnapshot;
        Closed += (_, _) =>
        {
            if (services.State is { } source) source.SnapshotChanged -= OnSnapshot;
            lifetime.Cancel();
            lifetime.Dispose();
        };
        Refresh();
        HomeNav.IsChecked = true;
    }

    private void OnSnapshot(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        if (!lifetime.IsCancellationRequested) Refresh();
    });

    public void Refresh()
    {
        Dispatcher.VerifyAccess();
        try
        {
            if (services.State is { } state) snapshot = state.Snapshot;
            EngineStatus.Text = snapshot.Health;
            Advice.Text = snapshot.Advice;
            Quarantine.Apply(snapshot.Quarantine);
            Updates.Apply(services.Product, snapshot, Supports);
            RefreshFilters();
            RefreshRecords();
            if (Features.IsVisible) ShowFeatures();
            if (FollowSystem.IsChecked == true) ApplyAppearance();
        }
        catch (Exception) { ShowNotice("无法刷新宿主状态。"); }
    }

    private bool Supports(UiAction action)
    {
        try { return services.Actions?.Supports(action) == true; }
        catch (Exception) { return false; }
    }
    private async void Request(ActionRequest request)
    {
        if (busy || services.Actions is not { } host || !Supports(request.Action)) return;
        busy = true;
        ShowNotice("等待宿主响应…");
        try
        {
            string result = await host.InvokeAsync(request, lifetime.Token);
            if (!lifetime.IsCancellationRequested) ShowNotice(result);
        }
        catch (OperationCanceledException) { if (IsVisible) ShowNotice("请求已取消。"); }
        catch (Exception) { if (IsVisible) ShowNotice("宿主未能处理此请求。"); }
        finally { busy = false; }
    }
    private void Fit()
    {
        bool compact = ActualWidth / (LargeText.IsChecked == true ? 1.16 : 1) < 900;
        bool max = WindowState == WindowState.Maximized;
        FrameBorder.Margin = max ? SystemParameters.WindowResizeBorderThickness : new Thickness(0);
        FrameBorder.CornerRadius = new(max ? 0 : 8);
        LocalLabel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        ArtColumn.Width = compact ? new GridLength(0) : new GridLength(.55, GridUnitType.Star);
        MainPanel.Margin = compact ? new Thickness(16, 38, 8, 16) : new Thickness(32, 20, 24, 24);
        Hero.Padding = compact ? new Thickness(16) : new Thickness(28, 24, 28, 24);
    }
    private void Page(string title, params FrameworkElement[] visible)
    {
        PageTitle.Text = title;
        FrameworkElement[] groups = [Hero, PickActions, Running, ReportActions, BackButton, Details, Records,
            RecentTitle, Filters, AppearancePanel, About, Health, Features, Quarantine, Updates];
        foreach (var group in groups) group.Visibility = visible.Contains(group) ? Visibility.Visible : Visibility.Collapsed;
        RefreshActions();
        Scroll.ScrollToTop();
    }
    private void Navigate(object sender, RoutedEventArgs e)
    {
        section = (RadioButton)sender;
        ShowSection();
    }
    private void ShowSection()
    {
        detail = null;
        string title = (string)section.Content;
        if (section == HomeNav)
        {
            Page(title, Hero, PickActions, Health, Records, RecentTitle);
            StatusText.Text = "按需扫描";
            Hint.Text = services.Scan == null ? "这是界面示例，尚未连接扫描服务。" : "选择要提交给宿主的文件或文件夹。";
            RefreshRecords();
        }
        else if (section == ScanNav)
        {
            if (running != null) ShowRunning();
            else if (pending != null) ShowReport(pending);
            else
            {
                Page(title, Hero, PickActions, Features);
                StatusText.Text = "自定义扫描";
                Hint.Text = services.Scan == null ? "未接入扫描服务。" : "确认范围后将请求宿主处理。";
                ShowFeatures();
            }
        }
        else if (section == HistoryNav) { Page(title, Filters, Records); RefreshRecords(); }
        else if (section == QuarantineNav) { Page(title, Quarantine); Quarantine.ResetPage(); }
        else if (section == UpdateNav) { Page(title, Updates); Updates.ResetPage(); }
        else if (section == AboutNav) { Page(title, About); About.ResetPage(); }
        else { Page(title, Features); ShowFeatures(); }
    }
    private Feature WithSupport(Feature item) => item with { Enabled = item.Command is not UiAction action || Supports(action) };
    private void ShowFeatures()
    {
        if (detail != null) { Features.ShowDetail(WithSupport(detail)); return; }
        var items = section == ScanNav ? FeatureCatalog.Modes : section == ProtectionNav ? FeatureCatalog.Protection :
            section == ToolsNav ? FeatureCatalog.Tools : FeatureCatalog.Settings;
        Features.ShowList(section == ScanNav ? "其他扫描方式" : "选择一项查看说明和可用操作。", items.Select(WithSupport).ToArray());
    }
    private void OpenFeature(Feature item)
    {
        detail = item;
        if (item.Command == null) { Saved.Text = ""; Page(item.Title, BackButton, AppearancePanel); }
        else { Page(item.Title, BackButton, Features); ShowFeatures(); }
        BackButton.Focus();
    }
    private void Back(object sender, RoutedEventArgs e)
    {
        if (section == ScanNav && Details.IsVisible) pending = null;
        ShowSection();
        section.Focus();
    }
    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape && !(e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)) return;
        if (BackButton.IsVisible) { Back(sender, e); e.Handled = true; }
        else if (section == AboutNav) e.Handled = About.GoBack();
        else if (section == UpdateNav) e.Handled = Updates.GoBack();
        else if (section == QuarantineNav) e.Handled = Quarantine.GoBack();
    }
    private void ShowNotice(string message)
    {
        Notice.Text = message;
        Notice.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }
    private bool Prompt(string title, string message, string? accept = null)
    {
        var previous = Keyboard.FocusedElement;
        bool result = new Confirmation(this, title, message, accept).ShowDialog() == true;
        if (previous != null && IsActive) Keyboard.Focus(previous);
        return result;
    }
    private void ViewHistory(object sender, RoutedEventArgs e) => HistoryNav.IsChecked = true;
    private void ViewUpdate(object sender, RoutedEventArgs e) => UpdateNav.IsChecked = true;
    private void ShowLogs(object sender, RoutedEventArgs e) => OpenFeature(FeatureCatalog.Logs);
    private void MinimizeWindow(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
    private void MaxRestoreWindow(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }
}
