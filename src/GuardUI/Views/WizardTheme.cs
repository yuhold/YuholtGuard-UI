using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GuardUI
{
    public partial class WizardWindow
    {
        bool dark;
        void Theme(bool night)
        {
            dark = night;
            void Paint(string key, string day, string dusk)
            {
                var color = (Color)ColorConverter.ConvertFromString(night ? dusk : day);
                if (key.StartsWith("Sky")) Resources[key] = color;
                else Resources[key] = new SolidColorBrush(color);
            }
            Paint("Surface", "#FFFFFF", "#1D3035");
            Paint("OnPrimary", "#FFFFFF", "#003936");
            Paint("Ink", "#102E34", "#EBF6F4");
            Paint("Canvas", "#FBFDFD", "#101E23");
            Paint("Primary", "#006C70", "#82E3D6");
            Paint("Frame", "#B5C9C8", "#385259");
            Paint("Muted", "#52676F", "#B7C9CD");
            Paint("Hover", "#DDF1EE", "#274747");
            Paint("Pressed", "#005457", "#AAEFE7");
            Paint("Line", "#CDDBDC", "#425E60");
            Paint("Idle", "#97AEB0", "#8BA9AA");
            Paint("Selected", "#007571", "#6FDACC");
            Paint("Tonal", "#E4F3F1", "#244648");
            Paint("Over", "#F0F8F7", "#223D40");
            Paint("SelectedSurface", "#E0F5F0", "#163F3F");
            Paint("Focus", "#008680", "#72D7C9");
            Paint("OnSelected", "#005C5D", "#ADF6E9");
            Paint("Hint", "#526C73", "#B2C9CB");
            Paint("Input", "#193940", "#E0F4EF");
            Paint("Field", "#B6C9C9", "#527071");
            Paint("Folder", "#337E7B", "#89D6CA");
            Paint("BoxLine", "#789293", "#A2C2BE");
            Paint("Track", "#DDF0EC", "#335152");
            Paint("Divider", "#DFEAE9", "#2C4247");
            Paint("Secondary", "#486568", "#B7CBCF");
            Paint("Preview", "#43666A", "#A5C4C4");
            Paint("Chrome", "#36575B", "#B9D2D0");
            Paint("RemoveButton", "#AE372E", "#FFB4A9");
            Paint("OnRemove", "#FFFFFF", "#551510");
            Paint("RemoveHover", "#87271D", "#FFCDC6");
            Paint("Error", "#AC2924", "#FFB4AC");
            Paint("SkyTop", "#072D38", "#071F2C");
            Paint("SkyMid", "#07565A", "#08393F");
            Paint("SkyBottom", "#08736E", "#0B5251");


            ThemeCaption.Text = night ? "浅色" : "深色";
            Sun.Visibility = night ? Visibility.Visible : Visibility.Collapsed;
            Moon.Visibility = night ? Visibility.Collapsed : Visibility.Visible;
            SwitchTheme.ToolTip = night ? "切换到浅色外观" : "切换到深色外观";
        }
    }
}
