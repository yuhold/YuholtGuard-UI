using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GuardUI;

public partial class WizardWindow : Window
{
    private readonly WizardKind kind;
    private readonly WizardOptions options;
    private readonly IWizardHost? host;
    private readonly string[] paths;
    private CancellationTokenSource? active;
    private bool finished;
    private InstallScope Scope => Machine.IsChecked == true ? InstallScope.AllUsers : InstallScope.CurrentUser;
    private bool Removing => kind == WizardKind.Remove;
    private WizardRequest Request => new(kind, Scope, Destination.Text, !Removing && Desktop.IsChecked == true);

    public WizardWindow(WizardKind kind, WizardOptions? options = null, IWizardHost? host = null)
    {
        this.kind = kind;
        this.options = options ?? new();
        this.host = host;
        paths = [this.options.UserPath, this.options.SharedPath];
        InitializeComponent();
        Theme(this.options.Dark);
        Title = Heading.Text = (Removing ? "卸载 " : "安装 ") + this.options.Product.Name;
        ProductTitle.Text = this.options.Product.Name;
        ProductSubtitle.Text = this.options.Product.Subtitle;
        Version.Text = this.options.Product.Version;
        Machine.IsChecked = this.options.InitialScope == InstallScope.AllUsers;
        Intro.Text = Removing ? "请确认宿主提供的移除范围。" : "选择范围和安装位置。";
        Footer.Text = host == null ? "仅界面，未接入" : "由宿主处理";
        RemovalSummary.Text = this.options.RemoveSummary;
        KeepSummary.Text = this.options.KeepSummary;
        RemoveScope.Text = Machine.IsChecked == true ? "所有用户" : "仅当前用户";
        Next.Content = Removing ? "确认卸载" : "开始安装";
        Next.IsDefault = !Removing;
        if (Removing)
        {
            Next.Tag = "remove";
            Next.SetResourceReference(BackgroundProperty, "RemoveButton");
            Next.SetResourceReference(ForegroundProperty, "OnRemove");
        }
        Destination.Text = paths[(int)Scope];
        Machine.Checked += (_, _) => SwitchScope();
        User.Checked += (_, _) => SwitchScope();
        Destination.TextChanged += (_, _) => { paths[(int)Scope] = Destination.Text; Validate(); };
        Desktop.Click += (_, _) => Validate();
        Reset.Click += (_, _) => Destination.Text = Scope == InstallScope.AllUsers ? this.options.SharedPath : this.options.UserPath;
        Browse.Click += (_, _) => Run(true);
        Next.Click += (_, _) => { if (finished) Close(); else Run(false); };
        Cancel.Click += (_, _) => CancelOrClose();
        CloseButton.Click += (_, _) => Close();
        Minimize.Click += (_, _) => WindowState = WindowState.Minimized;
        DragBar.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        SwitchTheme.Click += (_, _) => Theme(!dark);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; CancelOrClose(); } };
        Closed += (_, _) => active?.Cancel();
        Loaded += (_, _) => Animate();
        ShowForm();
    }
    private void CancelOrClose()
    {
        if (active == null) Close();
        else { Cancel.IsEnabled = false; active.Cancel(); }
    }
    private void SwitchScope()
    {
        Destination.Text = paths[(int)Scope];
        Validate();
    }
    private void Validate()
    {
        string? reason;
        try { reason = host == null ? "未接入向导服务。" : host.Validate(Request); }
        catch (Exception) { reason = "宿主无法验证输入。"; }
        Next.IsEnabled = host != null && reason == null && active == null;
        Browse.IsEnabled = host != null && active == null;
        PathHelp.Text = reason ?? "";
        if (Removing) Status.Text = reason ?? "";
    }
    private void ShowForm()
    {
        Progress.Visibility = Visibility.Collapsed;
        Choices.Visibility = Removing ? Visibility.Collapsed : Visibility.Visible;
        RemovalInfo.Visibility = Location.Visibility = Removing ? Visibility.Visible : Visibility.Collapsed;
        Location.Text = Destination.Text;
        Next.Visibility = Visibility.Visible;
        Cancel.Content = "取消";
        Cancel.IsEnabled = Choices.IsEnabled = true;
        Validate();
    }
    private async void Run(bool browse)
    {
        if (active != null || host == null || finished) return;
        Validate();
        if (!browse && !Next.IsEnabled) return;
        var request = Request;
        using var session = new CancellationTokenSource();
        active = session;
        Next.IsEnabled = Choices.IsEnabled = false;
        Status.Text = "";
        string message = "";
        try
        {
            if (browse)
            {
                var choice = await host.BrowseAsync(request.Scope, session.Token);
                if (choice != null && !session.IsCancellationRequested) Destination.Text = choice;
                return;
            }
            Choices.Visibility = RemovalInfo.Visibility = Next.Visibility = Visibility.Collapsed;
            Progress.Visibility = Location.Visibility = Visibility.Visible;
            Location.Text = request.Location;
            Stage.Text = "等待宿主";
            CurrentFile.Text = Percent.Text = "";
            Meter.Value = 0;
            Reveal();
            var reporter = new Progress<WizardProgress>(p =>
            {
                if (active != session || session.IsCancellationRequested || !double.IsFinite(p.Fraction)) return;
                Meter.Value = Math.Clamp(p.Fraction, 0, 1);
                Percent.Text = $"{Meter.Value:P0}";
                Stage.Text = p.Stage;
                CurrentFile.Text = p.Detail;
            });
            message = await host.SubmitAsync(request, reporter, session.Token);
            session.Token.ThrowIfCancellationRequested();
            finished = true;
            Heading.Text = "宿主已响应";
            Intro.Text = message;
            Progress.Visibility = Cancel.Visibility = Visibility.Collapsed;
            Next.Visibility = Visibility.Visible;
            Next.Content = "关闭";
            Next.Tag = "primary";
            Next.SetResourceReference(BackgroundProperty, "Primary");
            Next.SetResourceReference(ForegroundProperty, "OnPrimary");
            Next.IsEnabled = true;
            Reveal();
        }
        catch (OperationCanceledException) { message = "已取消请求。"; }
        catch (Exception) { message = "宿主未能完成请求。"; }
        finally
        {
            active = null;
            if (!finished && IsVisible) { ShowForm(); Status.Text = message; }
        }
    }
    private void Animate()
    {
        if (!SystemParameters.ClientAreaAnimation || SystemParameters.HighContrast) return;
        Orbit.RenderTransform.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(-22, 338, TimeSpan.FromSeconds(32)) { RepeatBehavior = RepeatBehavior.Forever });
        var breath = new DoubleAnimation(1, 1.12, TimeSpan.FromSeconds(2.2))
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Pulse.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, breath);
        Pulse.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, breath);
        Reveal();
    }
    private void Reveal()
    {
        if (SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast)
            Page.BeginAnimation(OpacityProperty, new DoubleAnimation(.4, 1, TimeSpan.FromMilliseconds(240)));
    }
}
