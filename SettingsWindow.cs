using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EasyNotch.Pages;
using EasyNotch.Services;

namespace EasyNotch;

/// <summary>Settings in a normal, movable window, colored like the notch's current theme.</summary>
public sealed class SettingsWindow : Window
{
    public SettingsWindow(SettingsPage page)
    {
        Title = "Easy Notch Settings";
        Width = 660;
        Height = 560;
        MinWidth = 520;
        MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SetResourceReference(ForegroundProperty, "Fg");
        FontFamily = (FontFamily)Application.Current.FindResource("Ui");
        UseLayoutRounding = true;
        try { Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/easynotch.ico")); } catch { }

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        header.Children.Add(new TextBlock { Text = "Settings", FontSize = 22, FontWeight = FontWeights.Bold });
        var hint = new TextBlock { Text = "Changes apply right away.", FontSize = 12, Margin = new Thickness(0, 2, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Sub");
        header.Children.Add(hint);
        DockPanel.SetDock(header, Dock.Top);

        var root = new DockPanel { Margin = new Thickness(28, 22, 22, 22) };
        root.Children.Add(header);
        root.Children.Add(page);
        Content = root;

        ApplyTheme();
        Themes.Changed += ApplyTheme;
        SourceInitialized += (_, _) => StyleTitleBar();
        Loaded += (_, _) => page.OnShown();
        Closed += (_, _) =>
        {
            Themes.Changed -= ApplyTheme;
            // The page is reused next time; release it from this window.
            root.Children.Remove(page);
        };
    }

    /// <summary>The window stays solid even when the notch is see-through.</summary>
    void ApplyTheme()
    {
        var bg = new SolidColorBrush(Themes.Current["IslandBg"]);
        bg.Freeze();
        Background = bg;
        StyleTitleBar();
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Title bar in the theme's background color, with light or dark caption text to match.</summary>
    void StyleTitleBar()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero) return;
        int dark = Themes.IsLight ? 0 : 1;
        DwmSetWindowAttribute(h, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref dark, sizeof(int));
        var c = Themes.Current["IslandBg"];
        int colorref = c.R | (c.G << 8) | (c.B << 16); // COLORREF is 0x00BBGGRR
        DwmSetWindowAttribute(h, 35 /* DWMWA_CAPTION_COLOR */, ref colorref, sizeof(int));
    }
}
