using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GuardUI;

public partial class UpdatePage : UserControl
{
    internal event Action<ActionRequest>? Requested;
    public UpdatePage() => InitializeComponent();

    internal void Apply(ProductInfo product, UiSnapshot state, Func<UiAction, bool> supports)
    {
        AppVersion.Text = $"版本  {product.Version}";
        EngineVersion.Text = $"引擎  {product.Engine}";
        StaticRules.Text = product.Rules;
        HashRules.Text = product.Source;
        IntegrityResult.Text = state.Health;
        HistoryText.Text = state.UpdateHistory;
        DownloadText.Text = state.DownloadStatus;
        CheckButton.IsEnabled = supports(UiAction.CheckIntegrity);
        CheckOnline.IsEnabled = supports(UiAction.CheckUpdates);
        Download.IsEnabled = supports(UiAction.DownloadUpdate);
        Retry.IsEnabled = supports(UiAction.RetryDownload);
        OnlineState.Text = CheckOnline.IsEnabled || Download.IsEnabled || Retry.IsEnabled ? "已接入" : "未接入";
    }

    private void Submit(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { IsEnabled: true }) return;
        UiAction action = sender == CheckButton ? UiAction.CheckIntegrity : sender == CheckOnline ? UiAction.CheckUpdates :
            sender == Download ? UiAction.DownloadUpdate : UiAction.RetryDownload;
        Requested?.Invoke(new(action));
    }
    private void ShowDetail(object sender, RoutedEventArgs e)
    {
        Downloads.Visibility = sender == DownloadLink ? Visibility.Visible : Visibility.Collapsed;
        History.Visibility = sender == HistoryLink ? Visibility.Visible : Visibility.Collapsed;
        Detail.Visibility = Visibility.Visible;
        Overview.Visibility = Visibility.Collapsed;
        ReturnButton.Focus();
    }
    public bool GoBack()
    {
        if (!Detail.IsVisible) return false;
        var origin = Downloads.IsVisible ? DownloadLink : HistoryLink;
        ResetPage();
        origin.Focus();
        return true;
    }
    public void ResetPage()
    {
        Detail.Visibility = Visibility.Collapsed;
        Overview.Visibility = Visibility.Visible;
    }
    private void ReturnToOverview(object sender, RoutedEventArgs e) => GoBack();
    private void OnPageKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) e.Handled = GoBack();
    }
}
