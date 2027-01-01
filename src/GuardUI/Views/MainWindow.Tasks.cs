using System.Windows;

namespace GuardUI;

public partial class MainWindow
{
    private CancellationTokenSource? running;
    private bool selecting;
    private ScanReport? pending;
    private ScanProgress? latest;
    private ScanRequest? viewed;
    private bool CanSelect => services.Scan != null && !selecting && running == null;

    private void RefreshActions()
    {
        PickFile.IsEnabled = PickFolder.IsEnabled = Again.IsEnabled = CanSelect;
        AllowDrop = CanSelect;
        DropHint.Text = services.Scan == null ? "等待接入宿主" : "也可拖入单个文件或文件夹";
        TaskLink.Content = running == null ? "查看最近任务" : "返回进行中的任务";
        TaskLink.Visibility = (running != null || pending != null) && Running.Visibility != Visibility.Visible &&
            Details.Visibility != Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
    }
    private void PickFileClick(object sender, RoutedEventArgs e) => Select(TargetKind.File);
    private void PickFolderClick(object sender, RoutedEventArgs e) => Select(TargetKind.Folder);
    private async void Select(TargetKind kind)
    {
        if (!CanSelect || services.Scan is not { } host) return;
        string? target;
        selecting = true;
        RefreshActions();
        try { target = await host.SelectAsync(kind, lifetime.Token); }
        catch (OperationCanceledException) { return; }
        catch (Exception) { if (IsVisible) ShowNotice("宿主无法选择目标。"); return; }
        finally { selecting = false; if (IsVisible) RefreshActions(); }
        if (IsVisible && !string.IsNullOrWhiteSpace(target)) Confirm(new(kind, target));
    }
    private void DragOverTarget(object sender, DragEventArgs e)
    {
        e.Effects = CanSelect && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 }
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
    private void DropTarget(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (CanSelect && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths)
            Dispatcher.InvokeAsync(() => Confirm(new(TargetKind.Dropped, paths[0])));
    }
    private async void Confirm(ScanRequest request)
    {
        if (!IsVisible || !CanSelect || services.Scan is not { } host) return;
        if (!Prompt("确认范围", request.Target + "\n\n将此目标提交给接入方处理？", "确认")) return;
        using var session = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        running = session;
        pending = null;
        latest = new("等待宿主", request.Target, 0, null);
        ShowNotice("");
        OpenTask(this, new());
        var progress = new Progress<ScanProgress>(value =>
        {
            if (running != session || session.IsCancellationRequested) return;
            latest = value;
            if (Running.IsVisible) DisplayProgress(value);
        });
        try
        {
            var result = await host.RunAsync(request, progress, session.Token);
            if (!session.IsCancellationRequested) pending = result;
        }
        catch (OperationCanceledException) { if (IsVisible) ShowNotice("任务已取消。"); }
        catch (Exception) { if (IsVisible) ShowNotice("宿主未能返回报告。"); }
        finally
        {
            running = null;
            if (IsVisible)
            {
                if (Running.IsVisible) ShowSection();
                RefreshActions();
            }
        }
    }
    private void DisplayProgress(ScanProgress p)
    {
        StatusText.Text = p.Stage;
        Hint.Text = p.Current;
        ProgressMeter.IsIndeterminate = p.Total is null or <= 0 && SystemParameters.ClientAreaAnimation;
        ProgressMeter.Maximum = Math.Max(1, p.Total ?? 1);
        ProgressMeter.Value = Math.Clamp(p.Done, 0, ProgressMeter.Maximum);
        ProgressCount.Text = p.Total is > 0 ? $"已处理 {p.Done} / {p.Total} 项" : $"已处理 {p.Done} 项";
    }
    private void ShowRunning()
    {
        Page("任务进度", Hero, Running);
        CancelScan.IsEnabled = running?.IsCancellationRequested == false;
        if (latest != null) DisplayProgress(latest);
    }
    private void ShowReport(ScanReport report)
    {
        viewed = report.Request;
        Page("任务摘要", BackButton, Hero, ReportActions, Details);
        StatusText.Text = report.Status;
        Hint.Text = report.Target;
        Summary.Text = report.Summary;
        Outcome.Text = report.Outcome;
        Findings.ItemsSource = report.Findings;
    }
    private void Retry(object sender, RoutedEventArgs e) { if (viewed != null) Confirm(viewed); }
    private void CancelClick(object sender, RoutedEventArgs e)
    {
        CancelScan.IsEnabled = false;
        StatusText.Text = "正在取消";
        running?.Cancel();
    }
    private void ReturnHome(object sender, RoutedEventArgs e)
    {
        pending = null;
        OpenTask(sender, e);
    }
    private void OpenTask(object sender, RoutedEventArgs e)
    {
        if (section != ScanNav) ScanNav.IsChecked = true;
        else ShowSection();
    }
    private void ViewPath(object sender, RoutedEventArgs e)
    {
        if (Details.IsVisible || Running.IsVisible) Prompt("完整目标", Hint.Text);
    }
}
