using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GuardUI;

public partial class MainWindow
{
    private void RefreshFilters()
    {
        string? selected = StatusFilter.SelectedItem as string;
        var statuses = snapshot.History.Select(x => x.Status).Distinct().Prepend("全部状态").ToArray();
        StatusFilter.ItemsSource = statuses;
        StatusFilter.SelectedIndex = Math.Max(0, Array.IndexOf(statuses, selected));
    }
    private void RefreshRecords()
    {
        bool all = section == HistoryNav;
        string term = HistorySearch.Text.Trim();
        bool Contains(string value) => value.Contains(term, StringComparison.OrdinalIgnoreCase);
        DateTime since = DateFilter.SelectedIndex switch
        {
            1 => DateTime.Today,
            2 => DateTime.Today.AddDays(-6),
            3 => DateTime.Today.AddDays(-29),
            _ => DateTime.MinValue
        };
        var history = snapshot.History;
        var rows = (all ? history.Where(r => r.Started >= since &&
            (StatusFilter.SelectedIndex <= 0 || r.Status == (string)StatusFilter.SelectedItem) &&
            (Contains(r.Target) || r.Findings.Any(f => Contains(f.Path) || Contains(f.Detail)))) : history.Take(3)).ToArray();
        HistoryList.ItemsSource = rows;
        Matches.Text = snapshot.HistoryError ?? $"显示 {rows.Length} / {history.Count} 条记录";
        NoRecords.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyTitle.Text = snapshot.HistoryError != null ? "记录不可用" : history.Count > 0 ? "没有匹配项目" : "尚无记录";
        EmptyHint.Text = snapshot.HistoryError ?? (history.Count > 0 ? "请调整筛选或清空搜索。" : "宿主提供的任务会显示在这里。");
    }
    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && Filters.IsVisible) RefreshRecords();
    }
    private void ClearFilters(object sender, RoutedEventArgs e)
    {
        HistorySearch.Clear();
        DateFilter.SelectedIndex = StatusFilter.SelectedIndex = 0;
        RefreshRecords();
    }
    private void HistoryClick(object sender, RoutedEventArgs e) => ShowReport((ScanReport)((Button)sender).DataContext);
    private void SetAppearance(Appearance value)
    {
        DarkTheme.IsChecked = value.Dark;
        LargeText.IsChecked = value.Large;
        FollowSystem.IsChecked = FollowSystem.IsEnabled && value.FollowSystem;
        ApplyAppearance();
    }
    private void ApplyAppearance()
    {
        bool follow = FollowSystem.IsChecked == true;
        bool dark = DarkTheme.IsChecked == true;
        if (follow)
        {
            try { dark = services.IsSystemDark?.Invoke() ?? dark; }
            catch (Exception) { ShowNotice("未能从宿主获取主题。"); }
        }
        DarkTheme.IsEnabled = !follow;
        var large = LargeText.IsChecked == true;
        UiTheme.SetTheme(Application.Current, dark, large);
        double scale = large ? 1.16 : 1;
        LayoutRoot.LayoutTransform = new ScaleTransform(scale, scale);
        Fit();
    }
    private void ChangeTheme(object sender, RoutedEventArgs e)
    {
        ApplyAppearance();
        try
        {
            services.AppearanceChanged?.Invoke(new(DarkTheme.IsChecked == true, LargeText.IsChecked == true, FollowSystem.IsChecked == true));
            Saved.Text = services.AppearanceChanged is null ? "已在本次会话中应用。" : "已通知宿主。";
        }
        catch (Exception) { Saved.Text = "外观已应用，通知宿主失败。"; }
    }
    private void ResetAppearance(object sender, RoutedEventArgs e)
    {
        if (!Prompt("恢复默认外观", "切换到浅色主题和标准字号？", "恢复默认")) return;
        DarkTheme.IsChecked = LargeText.IsChecked = FollowSystem.IsChecked = false;
        ChangeTheme(sender, e);
    }
}
