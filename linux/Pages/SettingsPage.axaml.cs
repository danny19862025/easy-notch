using Avalonia.Threading;
using System.Net.Http;
using Avalonia.Interactivity;
using Avalonia.Layout;
using EasyNotch.Services;

namespace EasyNotch.Pages;

public partial class SettingsPage : UserControl, IPage
{
    public static readonly Dictionary<string, string> PageNames = new()
    {
        ["clock"] = "Clock",
        ["weather"] = "Weather",
        ["media"] = "Now Playing",
        ["focus"] = "Focus",
        ["notes"] = "Notes",
        ["clipboard"] = "Clipboard",
        ["notifications"] = "Notifications",
        ["messages"] = "Messages",
        ["mixer"] = "Volume Mixer",
        ["about"] = "About",
    };

    /// <summary>Each page's icon (Material Icons), shown in the notch's pager.</summary>
    public static readonly Dictionary<string, string> PageIcons = new()
    {
        ["clock"] = "\ue8b5",     // schedule
        ["weather"] = "\ue430",   // wb_sunny
        ["media"] = "\ue405",     // music_note
        ["focus"] = "\ue425",     // timer
        ["notes"] = "\uf1fc",     // sticky_note_2
        ["clipboard"] = "\ue14f", // content_paste
        ["notifications"] = "\ue7f4", // notifications
        ["messages"] = "\ue0b7",      // chat
        ["mixer"] = "\ue429",     // tune
        ["about"] = "\ue88e",     // info
    };

    readonly PageContext _ctx;
    readonly DispatcherTimer _searchDelay = new() { Interval = TimeSpan.FromMilliseconds(400) };
    int _searchVersion;

    /// <summary>Raised when pages are turned on/off or reordered.</summary>
    public event Action? PagesChanged;

    public SettingsPage(PageContext ctx)
    {
        InitializeComponent();
        _ctx = ctx;
        _searchDelay.Tick += async (_, _) => { _searchDelay.Stop(); await SearchPlaces(); };
        TransparencySlider.PropertyChanged += (_, e) => { if (e.Property == Avalonia.Controls.Primitives.RangeBase.ValueProperty) Transparency_Changed(TransparencySlider.Value); };
        DataNote.Text = $"Notes, clipboard and settings stay on this computer, in {Settings.Dir.Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "~")}.";
    }

    public void OnShown()
    {
        BuildWidgets();
        BuildPlaces();
        Startup.IsChecked = LinuxDesktop.StartsAtLogin;
        OpenOnHover.IsChecked = _ctx.Settings.OpenOnHover;
        Tuck.IsChecked = _ctx.Settings.TuckOverFullScreen;
        Magnet.IsChecked = _ctx.Settings.AutoHideWhenCovered;
        AutoUpdate.IsChecked = _ctx.Settings.CheckForUpdates;
        ShowUnit();
        BuildThemes();
        _loadingTransparency = true;
        TransparencySlider.Value = Math.Round(Themes.Transparency * 100);
        _loadingTransparency = false;
        TransparencyValue.Text = $"{TransparencySlider.Value:0}%";
    }

    // ------------------------------------------------------------ look

    bool _loadingTransparency;

    /// <summary>One round swatch per theme: its background with an accent dot; the chosen one has a ring.</summary>
    void BuildThemes()
    {
        ThemeSwatches.Children.Clear();
        var current = Themes.Current; // what's actually showing (a --theme preview may differ from the saved one)
        ThemeName.Text = current.Name;
        foreach (var t in Themes.All)
        {
            bool on = t.Id == current.Id;
            var face = new Grid { Width = 30, Height = 30 };
            face.Children.Add(new Avalonia.Controls.Shapes.Ellipse
            {
                Fill = new ImmutableSolidColorBrush(t["IslandBg"]), Stroke = new ImmutableSolidColorBrush(t["IslandEdge"]), StrokeThickness = 1,
            });
            face.Children.Add(new Avalonia.Controls.Shapes.Ellipse
            {
                Width = 10, Height = 10, Fill = new ImmutableSolidColorBrush(t["Accent"]),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            });
            var ring = new Border
            {
                Width = 38, Height = 38, CornerRadius = new CornerRadius(19), Margin = new Thickness(0, 0, 4, 4),
                BorderThickness = new Thickness(2), BorderBrush = on ? Res.Brush("Fg") : Brushes.Transparent,
                Background = Brushes.Transparent, Child = face, Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            };
            ToolTip.SetTip(ring, t.Name);
            string id = t.Id;
            ring.PointerReleased += (_, _) =>
            {
                _ctx.Settings.Theme = id;
                _ctx.Settings.Save();
                Themes.Apply(id, _ctx.Settings.Transparency);
                BuildThemes();
                ShowUnit();
            };
            ThemeSwatches.Children.Add(ring);
        }
    }

    void Transparency_Changed(double value)
    {
        if (_loadingTransparency) return;
        double t = Math.Round(value) / 100;
        TransparencyValue.Text = $"{t * 100:0}%";
        if (Math.Abs(t - _ctx.Settings.Transparency) < 0.001 && Math.Abs(t - Themes.Transparency) < 0.001) return;
        _ctx.Settings.Transparency = t;
        _ctx.Settings.Save();
        Themes.Apply(_ctx.Settings.Theme, t);
    }

    void Magnet_Click(object? sender, RoutedEventArgs e)
    {
        _ctx.Settings.AutoHideWhenCovered = Magnet.IsChecked == true;
        _ctx.Settings.Save();
    }

    void ShowUnit()
    {
        bool f = _ctx.Weather.Unit == "F";
        UnitC.Background = Res.Brush(f ? "FieldBg" : "Accent");
        UnitC.Foreground = f ? Res.Brush("Fg") : Res.Brush("OnAccent");
        UnitF.Background = Res.Brush(f ? "Accent" : "FieldBg");
        UnitF.Foreground = f ? Res.Brush("OnAccent") : Res.Brush("Fg");
    }

    async void UnitC_Click(object? sender, RoutedEventArgs e) { var t = _ctx.Weather.SetUnitAsync("C"); ShowUnit(); await t; }
    async void UnitF_Click(object? sender, RoutedEventArgs e) { var t = _ctx.Weather.SetUnitAsync("F"); ShowUnit(); await t; }

    public void OnTick() { }

    void AutoUpdate_Click(object? sender, RoutedEventArgs e)
    {
        _ctx.Settings.CheckForUpdates = AutoUpdate.IsChecked == true;
        _ctx.Settings.Save();
    }

    void BuildWidgets()
    {
        Widgets.Children.Clear();
        var list = _ctx.Settings.Widgets;
        for (int i = 0; i < list.Count; i++)
        {
            var w = list[i];
            int index = i;
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var down = IconButton(Glyph.Down, "Move down", i < list.Count - 1, () => Move(index, +1));
            var up = IconButton(Glyph.Up, "Move up", i > 0, () => Move(index, -1));
            DockPanel.SetDock(down, Dock.Right);
            DockPanel.SetDock(up, Dock.Right);
            var check = new CheckBox { Content = PageNames[w.Id], IsChecked = w.On, VerticalAlignment = VerticalAlignment.Center };
            check.Click += (_, _) =>
            {
                w.On = check.IsChecked == true;
                _ctx.Settings.Save();
                PagesChanged?.Invoke();
            };
            row.Children.Add(down);
            row.Children.Add(up);
            row.Children.Add(check);
            Widgets.Children.Add(row);
        }
    }

    static Button IconButton(string glyph, string tip, bool enabled, Action click)
    {
        var b = new Button { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), FontSize = 16, Content = glyph, IsEnabled = enabled };
        b.Classes.Add("icon");
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    void Move(int i, int delta)
    {
        var list = _ctx.Settings.Widgets;
        int j = i + delta;
        if (j < 0 || j >= list.Count) return;
        (list[i], list[j]) = (list[j], list[i]);
        _ctx.Settings.Save();
        BuildWidgets();
        PagesChanged?.Invoke();
    }

    void BuildPlaces()
    {
        Places.Children.Clear();
        foreach (var place in _ctx.Settings.Places.ToList())
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
            var remove = IconButton(Glyph.Close, "Remove", true, () =>
            {
                _ctx.Settings.Places.Remove(place);
                if (_ctx.Settings.ClockZone == place.Key) _ctx.Settings.ClockZone = null;
                _ctx.Settings.Save();
                BuildPlaces();
            });
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);
            string offset = place.TimeZone is { } z ? $"  ·  {Fmt.Offset(z, DateTime.UtcNow)}" : "  ·  unknown time zone";
            row.Children.Add(new TextBlock { Text = place.Name + offset, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            Places.Children.Add(row);
        }
    }

    void PlaceSearch_Changed(object? sender, TextChangedEventArgs e)
    {
        _searchDelay.Stop();
        PlaceHits.Children.Clear();
        if ((PlaceSearch.Text ?? "").Trim().Length < 2) return;
        _searchDelay.Start();
    }

    /// <summary>
    /// Any city worldwide, via the same lookup the weather page uses (it returns each
    /// city's time zone). Falls back to the system's own time-zone names when offline.
    /// </summary>
    async Task SearchPlaces()
    {
        int version = ++_searchVersion;
        string q = (PlaceSearch.Text ?? "").Trim();
        var hits = new List<(string Label, ClockPlace Place)>();
        try
        {
            foreach (var p in await WeatherService.SearchAsync(q))
            {
                if (p.TimeZone is null) continue;
                var place = new ClockPlace(p.Name, p.TimeZone);
                if (place.TimeZone is null || _ctx.Settings.Places.Any(x => x.Key == place.Key)) continue;
                hits.Add((p.Label, place));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException) { /* offline: fall through to system zones */ }

        if (hits.Count == 0)
            foreach (var z in TimeZoneInfo.GetSystemTimeZones()
                         .Where(z => z.Id.Replace('_', ' ').Contains(q, StringComparison.CurrentCultureIgnoreCase) || z.DisplayName.Contains(q, StringComparison.CurrentCultureIgnoreCase))
                         .Take(4))
                hits.Add(($"{Fmt.City(z)} ({z.Id})", new ClockPlace(Fmt.City(z), z.Id)));

        if (version != _searchVersion) return;
        PlaceHits.Children.Clear();
        if (hits.Count == 0)
        {
            PlaceHits.Children.Add(new TextBlock { Text = "No places found.", FontSize = 12, Foreground = Res.Brush("Sub"), Margin = new Thickness(8, 4, 0, 0) });
            return;
        }
        foreach (var (label, place) in hits.Take(5))
        {
            var b = new Button { HorizontalContentAlignment = HorizontalAlignment.Left, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = 12, Padding = new Thickness(8, 3, 8, 3) };
            b.Classes.Add("text");
            b.Content = new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Res.Brush("Fg") };
            b.Click += (_, _) =>
            {
                _ctx.Settings.Places.Add(place);
                _ctx.Settings.Save();
                PlaceSearch.Text = "";
                BuildPlaces();
            };
            PlaceHits.Children.Add(b);
        }
    }

    void Startup_Click(object? sender, RoutedEventArgs e)
    {
        try { LinuxDesktop.SetStartAtLogin(Startup.IsChecked == true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Startup.IsChecked = LinuxDesktop.StartsAtLogin;
    }

    void OpenOnHover_Click(object? sender, RoutedEventArgs e)
    {
        _ctx.Settings.OpenOnHover = OpenOnHover.IsChecked == true;
        _ctx.Settings.Save();
    }

    void Tuck_Click(object? sender, RoutedEventArgs e)
    {
        _ctx.Settings.TuckOverFullScreen = Tuck.IsChecked == true;
        _ctx.Settings.Save();
    }

    void Data_Click(object? sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Settings.Dir);
        LinuxDesktop.Open(Settings.Dir);
    }

    void Quit_Click(object? sender, RoutedEventArgs e) => App.Quit();
}
