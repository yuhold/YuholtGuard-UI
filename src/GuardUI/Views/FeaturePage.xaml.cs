using System.Windows;
using System.Windows.Controls;

namespace GuardUI;

public partial class FeaturePage : UserControl
{
    public event Action<Feature>? Open;
    public event Action<Feature>? Help;
    public event Action<Feature>? Execute;
    public FeaturePage() => InitializeComponent();

    public void ShowList(string introduction, IReadOnlyList<Feature> items)
    {
        DirectoryView.Visibility = Visibility.Visible;
        DetailView.Visibility = Visibility.Collapsed;
        Intro.Text = introduction;
        Rows.ItemsSource = items;
    }

    public void ShowDetail(Feature item)
    {
        DirectoryView.Visibility = Visibility.Collapsed;
        DetailView.DataContext = item;
        DetailView.Visibility = Visibility.Visible;
        Availability.Text = item.Enabled ? "由接入方提供" : "未接入服务";
        PolicyTitle.Text = "使用说明";
        ExecuteButton.IsEnabled = item.Enabled && item.Command.HasValue;
    }

    private void Choose(object sender, RoutedEventArgs e) => Open?.Invoke((Feature)((Button)sender).DataContext);
    private void ExecuteClick(object sender, RoutedEventArgs e) => Execute?.Invoke((Feature)DetailView.DataContext);
    private void HelpClick(object sender, RoutedEventArgs e) => Help?.Invoke((Feature)DetailView.DataContext);
}
