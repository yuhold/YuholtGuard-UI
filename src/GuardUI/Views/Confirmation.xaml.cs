using System.Windows;

namespace GuardUI;

public partial class Confirmation : Window
{
    public Confirmation(Window owner, string title, string message, string? confirm)
    {
        InitializeComponent();
        Owner = owner;
        Title = Heading.Text = title;
        Body.Text = message;
        FontSize = owner.FontSize;
        if (confirm == null) { Accept.Visibility = Visibility.Collapsed; Dismiss.Content = "关闭"; }
        else { Accept.Content = confirm; Accept.Style = (Style)owner.FindResource("Action"); }
        Loaded += (_, _) => Dismiss.Focus();
    }
    private void Accepted(object sender, RoutedEventArgs e) => DialogResult = true;
}
