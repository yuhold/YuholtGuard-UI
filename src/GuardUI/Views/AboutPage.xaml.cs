using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GuardUI;

public partial class AboutPage : UserControl
{
    public AboutPage() => InitializeComponent();

    public void Apply(ProductInfo product, IReadOnlyList<AboutDocument> documents)
    {
        ProductTitle.Text = product.Name;
        ProductSubtitle.Text = product.Subtitle;
        AppVersion.Text = $"版本  {product.Version}";
        EngineVersion.Text = $"引擎  {product.Engine}";
        Provider.Text = $"提供方  {product.Provider}";
        Signature.Text = product.Signature;
        Description.Text = product.Description;
        SourceText.Text = product.Source;
        RuleSummary.Text = product.Rules;
        Files.ItemsSource = documents;
        LicenseStatus.Text = documents.Count == 0 ? "尚未提供文档。" : $"共 {documents.Count} 项文档";
    }

    private void OpenLicenses(object sender, RoutedEventArgs e)
    {
        Overview.Visibility = Visibility.Collapsed;
        LicenseList.Visibility = Visibility.Visible;
        ListBack.Focus();
    }
    private void RefreshLicenses(object sender, RoutedEventArgs e) => Files.Items.Refresh();
    private void OpenText(object sender, RoutedEventArgs e)
    {
        var document = (AboutDocument)((Button)sender).DataContext;
        FileTitle.Text = document.Name;
        LicenseText.Text = document.Text;
        LicenseText.Visibility = Visibility.Visible;
        LicenseList.Visibility = Visibility.Collapsed;
        Reader.Visibility = Visibility.Visible;
        LicenseText.ScrollToHome();
        TextBack.Focus();
    }
    private void ReturnToParent(object sender, RoutedEventArgs e) => GoBack();
    public bool GoBack()
    {
        if (Reader.IsVisible)
        {
            Reader.Visibility = Visibility.Collapsed;
            LicenseText.Clear();
            LicenseList.Visibility = Visibility.Visible;
            ListBack.Focus();
            return true;
        }
        if (!LicenseList.IsVisible) return false;
        ResetPage();
        LicenseLink.Focus();
        return true;
    }
    public void ResetPage()
    {
        Reader.Visibility = LicenseList.Visibility = Visibility.Collapsed;
        Overview.Visibility = Visibility.Visible;
        LicenseText.Clear();
    }
    private void OnPageKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) e.Handled = GoBack();
    }
}
