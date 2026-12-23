using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using EasyNotch.Services;

namespace EasyNotch.Pages;

public partial class InboxPage : UserControl, IPage
{
    readonly PageContext _ctx;
    readonly bool _messagesOnly;

    public InboxPage(PageContext ctx, bool messagesOnly)
    {
        InitializeComponent();
        _ctx = ctx;
        _messagesOnly = messagesOnly;
        HeaderIcon.Text = messagesOnly ? "\uE8BD" : "\uEA8F";
        HeaderTitle.Text = messagesOnly ? "Messages" : "Notifications";
        _ctx.Notifications.Changed += () => { if (IsVisible) Build(); };
    }

    public void OnShown()
    {
        _ctx.Notifications.Refresh();
        Build();
    }

    public void OnTick()
    {
        foreach (var (label, item) in _times)
            if (label.Text != item.When) label.Text = item.When;
    }

    readonly List<(TextBlock Label, NotificationItem Item)> _times = [];

    void Build()
    {
        List.Children.Clear();
        _times.Clear();
        string q = Search.Text.Trim();
        var all = _ctx.Notifications.Items.Where(i => i.IsMessage == _messagesOnly).ToList();
        var items = q.Length == 0
            ? all
            : all.Where(i => i.SearchText.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();

        CountBadge.Visibility = all.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CountText.Text = all.Count.ToString();

        foreach (var item in items) List.Children.Add(MakeCard(item));

        Empty.Text = all.Count == 0
            ? (_messagesOnly
                ? "No messages yet. Chats from WhatsApp, Discord, Telegram, Teams, Slack and Phone Link will appear here."
                : "No notifications right now.")
            : "Nothing matches.";
        Empty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Scroller.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    Border MakeCard(NotificationItem item)
    {
        var cardBg = (Brush)FindResource("CardBg");
        var hoverBg = (Brush)FindResource("Hover");
        var card = new Border
        {
            Background = cardBg,
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 8, 8, 8),
            Margin = new Thickness(0, 0, 0, 6),
            Cursor = Cursors.Hand,
        };
        card.MouseEnter += (_, _) => card.Background = hoverBg;
        card.MouseLeave += (_, _) => card.Background = cardBg;

        var stack = new StackPanel();

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
        var dismiss = new Button
        {
            Style = (Style)FindResource("IconBtn"),
            Width = 22, Height = 22, FontSize = 10, Content = "\uE711",
            ToolTip = "Dismiss", Margin = new Thickness(6, -2, 0, 0),
        };
        dismiss.Click += (_, e) => { e.Handled = true; _ctx.Notifications.Dismiss(item.Id); };
        DockPanel.SetDock(dismiss, Dock.Right);
        top.Children.Add(dismiss);

        var when = new TextBlock
        {
            Text = item.When, FontSize = 11, Foreground = (Brush)FindResource("Faint"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(when, Dock.Right);
        _times.Add((when, item));
        top.Children.Add(when);

        var appRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        appRow.Children.Add(new TextBlock
        {
            Text = CardIcon(item), FontFamily = (FontFamily)FindResource("Icons"), FontSize = 13,
            Foreground = (Brush)FindResource("Sub"),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0),
        });
        appRow.Children.Add(new TextBlock
        {
            Text = item.App, FontSize = 11, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("Sub"), VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        top.Children.Add(appRow);
        stack.Children.Add(top);

        if (!string.IsNullOrWhiteSpace(item.Title))
            stack.Children.Add(new TextBlock
            {
                Text = item.Title, FontSize = 13, FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("Fg"), TextTrimming = TextTrimming.CharacterEllipsis,
            });

        if (!string.IsNullOrWhiteSpace(item.Body))
            stack.Children.Add(new TextBlock
            {
                Text = item.Body, FontSize = 12, Foreground = (Brush)FindResource("Sub"),
                TextWrapping = TextWrapping.Wrap, MaxHeight = 34, TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 0),
            });

        card.Child = stack;
        card.MouseLeftButtonUp += (_, _) => CopyItem(item);

        var menu = new ContextMenu();
        var copyMi = new MenuItem { Header = "Copy" };
        copyMi.Click += (_, _) => CopyItem(item);
        var dismissMi = new MenuItem { Header = "Dismiss" };
        dismissMi.Click += (_, _) => _ctx.Notifications.Dismiss(item.Id);
        menu.Items.Add(copyMi);
        menu.Items.Add(dismissMi);
        card.ContextMenu = menu;
        return card;
    }

    void CopyItem(NotificationItem item)
    {
        try { Clipboard.SetText(item.CopyText); ShowToast(); } catch { }
    }

    void ShowToast()
    {
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1300) };
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1000))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1300))));
        Toast.BeginAnimation(OpacityProperty, a);
    }

    static string CardIcon(NotificationItem item)
    {
        string lower = item.App.ToLowerInvariant();
        if (lower.Contains("phone") || lower.Contains("sms")) return "\uE8EA";     // CellPhone
        if (lower.Contains("mail") || lower.Contains("outlook") || lower.Contains("thunderbird")) return "\uE715"; // Mail
        if (lower.Contains("calendar")) return "\uE787";                           // Calendar
        if (lower.Contains("spotify") || lower.Contains("music")) return "\uEC4F"; // MusicNote
        return item.IsMessage ? "\uE8BD" : "\uEA8F";                               // Message / Ringer
    }

    void Search_Changed(object sender, TextChangedEventArgs e) => Build();
    void Refresh_Click(object sender, RoutedEventArgs e) => _ctx.Notifications.Refresh();
    void Clear_Click(object sender, RoutedEventArgs e) => _ctx.Notifications.Clear(_messagesOnly);
    void Settings_Click(object sender, RoutedEventArgs e) => _ctx.GoTo("settings");
}
