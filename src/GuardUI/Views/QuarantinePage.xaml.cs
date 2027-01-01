using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GuardUI;

public partial class QuarantinePage : UserControl
{
    private QuarantineItem? current;
    private UiAction? pending;
    private Button? opener;
    private Button? actionOpener;
    private QuarantineState state = QuarantineState.Unavailable;
    internal Func<UiAction, bool> CanInvoke { get; set; } = _ => false;
    internal event Action<ActionRequest>? Requested;

    public QuarantinePage()
    {
        InitializeComponent();
        Search.TextChanged += (_, _) => Refresh();
        Filter.SelectionChanged += (_, _) => Refresh();
        IsVisibleChanged += (_, _) => { if (!IsVisible) CloseDialog(); };
        Refresh();
    }

    public void Apply(QuarantineState value)
    {
        // Never submit a confirmation for an old snapshot.
        if (Detail.Visibility == Visibility.Visible && !ReferenceEquals(state, value)) ResetPage();
        state = value;
        Refresh();
    }

    private void Refresh()
    {
        Availability.Text = state.Phase == QuarantinePhase.Unavailable ? "隔离服务未接入" : "隔离记录";
        var filter = (Filter.SelectedItem as ComboBoxItem)?.Tag as QuarantineStatus?;
        string query = Search.Text.Trim();
        bool Contains(string s) => s.Contains(query, StringComparison.OrdinalIgnoreCase);
        var list = state.Items.Where(x => (!filter.HasValue || x.Status == filter) &&
            (Contains(x.Name) || Contains(x.OriginalPath) || Contains(x.Reason))).ToArray();
        bool empty = state.Phase != QuarantinePhase.Ready || list.Length == 0;
        Rows.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        Rows.ItemsSource = empty ? null : list;
        Placeholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        StatusIcon.Kind = state.Phase == QuarantinePhase.Loading ? PackIconKind.ClockOutline : PackIconKind.LockOutline;
        StatusTitle.Text = state.Phase switch
        {
            QuarantinePhase.Unavailable => "暂时无法查看隔离记录",
            QuarantinePhase.Loading => "正在读取记录",
            QuarantinePhase.Failed => "记录读取失败",
            _ => state.Items.Count == 0 ? "暂无记录" : "没有匹配结果"
        };
        StatusHint.Text = state.Hint;
    }

    private void ClearClick(object sender, RoutedEventArgs e)
    {
        Search.Clear();
        Filter.SelectedIndex = 0;
        Search.Focus();
    }
    private void OpenPreview(object sender, RoutedEventArgs e) => Open((Button)sender, null);
    private void OpenRecord(object sender, RoutedEventArgs e) => Open((Button)sender, (QuarantineItem)((Button)sender).DataContext);
    private void Open(Button button, QuarantineItem? item)
    {
        opener = button;
        current = item;
        DetailTitle.Text = item is null ? "详情预览" : item.Name;
        Summary.Text = item?.StatusText ?? "仅展示记录字段与确认流程。";
        OriginalPath.Text = item?.OriginalPath ?? "未选择记录";
        Reason.Text = item?.Reason ?? "尚无说明。";
        Issue.Text = item?.StatusMessage ?? "";
        ItemMode.Text = item is null ? "仅预览" : "";
        Restore.Content = item is null ? "预览恢复确认" : "请求恢复";
        Delete.Content = item is null ? "预览删除确认" : "请求删除";
        Detail.Visibility = Visibility.Visible;
        Overview.Visibility = Visibility.Collapsed;
        BackButton.Focus();
    }

    private void ConfirmAction(object sender, RoutedEventArgs e)
    {
        actionOpener = (Button)sender;
        bool restore = sender == Restore;
        pending = restore ? UiAction.RestoreItem : UiAction.DeleteItem;
        Question.Text = restore ? "恢复确认" : "删除确认";
        TargetPath.Text = current?.OriginalPath ?? "未选择记录";
        Risk.Text = restore ? "请确认目标位置和文件来源。" : "此操作可能不可逆，请确认选中的记录。";
        Confirm.Content = restore ? "确认恢复" : "确认删除";
        Confirm.IsEnabled = current?.Status == QuarantineStatus.Ready && !string.IsNullOrWhiteSpace(current.Id) && CanInvoke(pending.Value);
        DialogHint.Text = Confirm.IsEnabled ? "确认后将向宿主提交此请求。" : "仅供预览，当前不能提交操作。";
        Detail.IsOpen = true;
        Dispatcher.InvokeAsync(() => { if (Detail.IsOpen) Cancel.Focus(); });
    }
    private void Submit(object sender, RoutedEventArgs e)
    {
        if (!Detail.IsOpen || !Confirm.IsEnabled || pending is not UiAction action ||
            current?.Status != QuarantineStatus.Ready || !CanInvoke(action)) return;
        var request = new ActionRequest(action, current.Id);
        CloseDialog();
        Requested?.Invoke(request);
    }
    private void CloseDialog()
    {
        pending = null;
        Detail.IsOpen = false;
        Confirm.IsEnabled = false;
    }
    public void ResetPage()
    {
        CloseDialog();
        Detail.Visibility = Visibility.Collapsed;
        Overview.Visibility = Visibility.Visible;
        current = null;
    }
    public bool GoBack()
    {
        if (Detail.IsOpen) { CloseDialog(); actionOpener?.Focus(); return true; }
        if (!Detail.IsVisible) return false;
        ResetPage();
        opener?.Focus();
        return true;
    }
    private void Back(object sender, RoutedEventArgs e) => GoBack();
    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) e.Handled = GoBack();
    }
}
