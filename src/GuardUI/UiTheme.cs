using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Media;

namespace GuardUI;

/// <summary>Initializes shared Material Design 3 resources for a WPF application.</summary>
public static class UiTheme
{
    public static void Initialize(Application application, bool dark = false, bool large = false)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (Application.Current is not null && Application.Current != application)
            throw new InvalidOperationException("Initialize the UI in the host's current WPF Application instance.");
        var resources = application.Resources.MergedDictionaries;
        var uri = new Uri("pack://application:,,,/GuardUI;component/Themes/Guard.xaml");
        if (!resources.Any(d => Equals(d.Source, uri)))
            resources.Add(new ResourceDictionary { Source = uri });
        SetTheme(application, dark, large);
    }

    public static void SetTheme(Application application, bool dark, bool large)
    {
        var helper = new PaletteHelper(); var theme = helper.GetTheme(); theme.SetBaseTheme(dark ? BaseTheme.Dark : BaseTheme.Light); helper.SetTheme(theme);
        void Brush(string key, string day, string night)
        {
            Color color = SystemParameters.HighContrast ? key switch
            {
                "CanvasBrush" or "Surface" or "Hero" or "Rail" => SystemColors.WindowColor,
                "Selection" or "Primary" => SystemColors.HighlightColor,
                "OnSelection" or "OnPrimary" => SystemColors.HighlightTextColor,
                _ => SystemColors.WindowTextColor
            } : (Color)ColorConverter.ConvertFromString(dark ? night : day);
            var value = new SolidColorBrush(color); value.Freeze(); application.Resources[key] = value;
        }
        Brush("CanvasBrush", "#F8FAFB", "#0E1518"); Brush("Rail", "#ECF2F3", "#131D21");
        Brush("Surface", "#FFFFFF", "#192429"); Brush("Line", "#DEE7E8", "#324348");
        Brush("Ink", "#142D35", "#E6F2F3"); Brush("Muted", "#52676F", "#B2C6CC");
        Brush("Primary", "#006C70", "#79D9D8"); Brush("OnPrimary", "#FFFFFF", "#003839");
        Brush("Selection", "#BEEAE7", "#154C50"); Brush("OnSelection", "#004D50", "#ACEEEB");
        Brush("Hero", "#D9F3EF", "#153739"); Brush("Orbit", "#4FB7B3", "#6BD3CF");
        Brush("Danger", "#B3261E", "#FFB4AB"); Brush("Warning", "#89500B", "#FFCA8F");
        application.Resources["UiTextScale"] = large ? 1.16 : 1.0;
    }
}
