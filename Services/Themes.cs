using System.Windows;
using System.Windows.Media;

namespace EasyNotch.Services;

/// <summary>
/// Color themes and notch transparency. Every color in the app is a resource key
/// (Fg, Accent, CardBg…) referenced with DynamicResource, so applying a theme swaps
/// the brushes and the whole UI updates live, without a restart.
/// </summary>
public static class Themes
{
    public sealed record Theme(string Id, string Name, IReadOnlyDictionary<string, string> Colors)
    {
        public Color this[string key] => Parse(Colors[key]);
    }

    /// <summary>Raised after a theme or the transparency changes.</summary>
    public static event Action? Changed;

    public const string DefaultId = "midnight";

    // Keys every theme defines.
    //   IslandBg/IslandEdge  the notch itself        Fg/Sub/Faint   text, strong → faint
    //   Hover/Press          button feedback         FieldBg        search boxes
    //   CardBg/CardHover     note & clipboard cards  MenuBg         right-click menus
    //   Line                 tracks, dividers        Accent         highlights
    //   OnAccent / OnFg      text drawn on Accent / on Fg (toggle knob, "Copied" toast)
    //   Focus/Rest           focus timer phases      Knob*          volume knob
    //   Cloud/CloudBack/Snow/Moon   weather icons that must contrast with the background
    static Dictionary<string, string> Dark(
        string bg, string edge, string fg, string sub, string faint, string field, string card, string cardHover,
        string menu, string line, string accent, string onAccent, string focus, string rest,
        string knobOff, string knobDial, string knobEdge) => new()
    {
        ["IslandBg"] = bg, ["IslandEdge"] = edge, ["Fg"] = fg, ["Sub"] = sub, ["Faint"] = faint,
        ["Hover"] = "#1AFFFFFF", ["Press"] = "#2EFFFFFF",
        ["FieldBg"] = field, ["CardBg"] = card, ["CardHover"] = cardHover, ["MenuBg"] = menu, ["Line"] = line,
        ["Accent"] = accent, ["OnAccent"] = onAccent, ["OnFg"] = onAccent, ["Focus"] = focus, ["Rest"] = rest,
        ["KnobOn"] = fg, ["KnobOff"] = knobOff, ["KnobDial"] = knobDial, ["KnobEdge"] = knobEdge,
        ["Cloud"] = "#FFE5E7EB", ["CloudBack"] = "#FF9CA3AF", ["Snow"] = "#FFF5F5F7", ["Moon"] = "#FFE5E7EB",
    };

    public static readonly IReadOnlyList<Theme> All =
    [
        new("midnight", "Midnight", Dark("#FF0A0A0B", "#FF26262B", "#FFF5F5F7", "#FF9A9AA3", "#FF55555C",
            "#FF1C1C1F", "#FF1A1A1D", "#FF232327", "#FF1E1E22", "#FF2C2C31",
            "#FF7DD3FC", "#FF0B0B0C", "#FFFDBA74", "#FF86EFAC", "#FF44444A", "#FF242428", "#FF303036")),
        new("graphite", "Graphite", Dark("#FF1B1B1F", "#FF34343A", "#FFF2F2F5", "#FFA3A3AD", "#FF5F5F68",
            "#FF28282E", "#FF24242A", "#FF2E2E35", "#FF2A2A30", "#FF3A3A42",
            "#FFA5B4FC", "#FF111114", "#FFFDBA74", "#FF86EFAC", "#FF4A4A52", "#FF303037", "#FF3C3C44")),
        new("ocean", "Ocean", Dark("#FF07131F", "#FF1C3350", "#FFEAF4FF", "#FF8FA8C4", "#FF4A6380",
            "#FF10233A", "#FF0E1F33", "#FF15304D", "#FF112840", "#FF1D3A5C",
            "#FF38BDF8", "#FF04121F", "#FFFDBA74", "#FF5EEAD4", "#FF2C4A6B", "#FF13304D", "#FF1F4266")),
        new("forest", "Forest", Dark("#FF0B1410", "#FF1F3A2B", "#FFEEF7F0", "#FF93AE9C", "#FF4E6A57",
            "#FF13261B", "#FF112117", "#FF18301F", "#FF152A1E", "#FF21402C",
            "#FF86EFAC", "#FF06120B", "#FFFCD34D", "#FFA7F3D0", "#FF2E4D38", "#FF183222", "#FF234A31")),
        new("rose", "Rose", Dark("#FF160D12", "#FF3A2230", "#FFFFF1F6", "#FFC29AAE", "#FF6E4B5C",
            "#FF26151D", "#FF21131A", "#FF2F1B25", "#FF2A1820", "#FF42263A",
            "#FFF9A8D4", "#FF1A0710", "#FFFDBA74", "#FF86EFAC", "#FF5A3447", "#FF2C1822", "#FF45283A")),
        new("light", "Light", new Dictionary<string, string>
        {
            ["IslandBg"] = "#FFF6F6F8", ["IslandEdge"] = "#FFD4D4DA", ["Fg"] = "#FF141417", ["Sub"] = "#FF5C5C66", ["Faint"] = "#FFA1A1AA",
            ["Hover"] = "#12000000", ["Press"] = "#22000000",
            ["FieldBg"] = "#FFEAEAEE", ["CardBg"] = "#FFFFFFFF", ["CardHover"] = "#FFF1F1F4", ["MenuBg"] = "#FFFFFFFF", ["Line"] = "#FFD9D9DF",
            ["Accent"] = "#FF2563EB", ["OnAccent"] = "#FFFFFFFF", ["OnFg"] = "#FFFFFFFF", ["Focus"] = "#FFEA580C", ["Rest"] = "#FF16A34A",
            ["KnobOn"] = "#FF141417", ["KnobOff"] = "#FFC8C8D0", ["KnobDial"] = "#FFEDEDF1", ["KnobEdge"] = "#FFD4D4DA",
            ["Cloud"] = "#FF94A3B8", ["CloudBack"] = "#FFCBD5E1", ["Snow"] = "#FF94A3B8", ["Moon"] = "#FF64748B",
        }),
    ];

    public static Theme Get(string? id) => All.FirstOrDefault(t => t.Id == id) ?? All[0];

    public static Theme Current { get; private set; } = All[0];
    public static double Transparency { get; private set; }

    /// <summary>True for light themes (dark text), so window title bars can match.</summary>
    public static bool IsLight => Luminance(Current["IslandBg"]) > 0.5;

    /// <summary>
    /// Swaps every color resource for the theme's. <paramref name="transparency"/> (0–0.7)
    /// makes the notch background see-through; text and cards stay solid.
    /// </summary>
    public static void Apply(string? id, double transparency)
    {
        var theme = Get(id);
        Current = theme;
        Transparency = Math.Clamp(transparency, 0, 0.7);
        var res = Application.Current.Resources;
        foreach (var (key, hex) in theme.Colors)
        {
            var c = Parse(hex);
            if (key == "IslandBg") c.A = (byte)Math.Round(c.A * (1 - Transparency));
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            res[key] = brush;
        }
        Changed?.Invoke();
    }

    public static Brush Brush(string key) =>
        Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;

    static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    static double Luminance(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;
}
