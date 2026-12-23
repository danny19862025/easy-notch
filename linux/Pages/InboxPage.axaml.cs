using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using EasyNotch.Services;

namespace EasyNotch.Pages;

public partial class InboxPage : UserControl, IPage
{
    static readonly Cursor Hand = new(StandardCursorType.Hand);

    readonly PageContext _ctx;
    readonly bool _messagesOnly;

    public InboxPage(PageContext ctx, bool messagesOnly)
    {
        InitializeComponent();
        _ctx = ctx;
        _messagesOnly = messagesOnly;
        HeaderIcon.Text = messagesOnly ? "\ue0b7" : "\ue7f4";
        HeaderTitle.Text = messagesOnly ? "Messages" : "Notifications";
        _ctx.Notifications.Changed += () => { if (IsVisible) Build(); };
    }

    public void OnShown() => Build();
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
        string q = (Search.Text ?? "").Trim();
        var all = _ctx.Notifications.Items.Where(i => i.IsMessage == _messagesOnly).ToList();
        var items = q.Length == 0
            ? all
            : all.Where(i => i.SearchText.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();

        CountBadge.IsVisible = all.Count > 0;
        CountText.Text = all.Count.ToString();

        foreach (var item in items) List.Children.Add(MakeCard(item));

        Empty.Text = all.Count == 0
            ? (_messagesOnly
                ? "No messages yet. Chats from WhatsApp, Discord, Telegram, Teams, Slack and Signal will appear here."
                : "No notifications right now.")
            : "Nothing matches.";
        Empty.IsVisible = items.Count == 0;
        Scroller.IsVisible = items.Count > 0;
    }

    Border MakeCard(NotificationItem item)
    {
        var card = new Border
        {
            Background = Res.Brush("CardBg"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 8, 8, 8),
            Cursor = Hand,
        };
        card.PointerEntered += (_, _) => card.Background = Res.Brush("Hover");
        card.PointerExited += (_, _) => card.Background = Res.Brush("CardBg");

        var stack = new StackPanel { Spacing = 2 };

        var top = new DockPanel();
        var dismiss = new Button
        {
            Width = 22, Height = 22, CornerRadius = new CornerRadius(11), FontSize = 14, Content = Glyph.Close,
            Margin = new Thickness(6, -2, 0, 0),
        };
        dismiss.Classes.Add("icon");
        ToolTip.SetTip(dismiss, "Dismiss");
        dismiss.Click += (_, e) => { e.Handled = true; _ctx.Notifications.Dismiss(item.Id); };
        DockPanel.SetDock(dismiss, Dock.Right);
        top.Children.Add(dismiss);

        var when = new TextBlock
        {
            Text = item.When, FontSize = 11, Foreground = Res.Brush("Faint"),
            VerticalAlignment = VerticalAlignment.Center,
        };
        DockPanel.SetDock(when, Dock.Right);
        _times.Add((when, item));
        top.Children.Add(when);

        var appRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        appRow.Children.Add(new TextBlock
        {
            Text = CardIcon(item), FontFamily = Res.Icons, FontSize = 14,
            Foreground = Res.Brush("Sub"), VerticalAlignment = VerticalAlignment.Center,
        });
        appRow.Children.Add(new TextBlock
        {
            Text = item.App, FontSize = 11, FontWeight = FontWeight.SemiBold,
            Foreground = Res.Brush("Sub"), VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        top.Children.Add(appRow);
        stack.Children.Add(top);

        if (!string.IsNullOrWhiteSpace(item.Title))
            stack.Children.Add(new TextBlock
            {
                Text = item.Title, FontSize = 13, FontWeight = FontWeight.SemiBold,
                Foreground = Res.Brush("Fg"), TextTrimming = TextTrimming.CharacterEllipsis,
            });

        if (!string.IsNullOrWhiteSpace(item.Body))
            stack.Children.Add(new TextBlock
            {
                Text = item.Body, FontSize = 12, Foreground = Res.Brush("Sub"),
                TextWrapping = TextWrapping.Wrap, MaxHeight = 34, TextTrimming = TextTrimming.CharacterEllipsis,
            });

        card.Child = stack;
        card.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) _ = CopyItemAsync(item);
        };

        var menu = new ContextMenu();
        var copyMi = new MenuItem { Header = "Copy" };
        copyMi.Click += (_, _) => _ = CopyItemAsync(item);
        var dismissMi = new MenuItem { Header = "Dismiss" };
        dismissMi.Click += (_, _) => _ctx.Notifications.Dismiss(item.Id);
        menu.Items.Add(copyMi);
        menu.Items.Add(dismissMi);
        card.ContextMenu = menu;
        return card;
    }

    async Task CopyItemAsync(NotificationItem item)
    {
        try
        {
            if (TopLevel.GetTopLevel(this)?.Clipboard is { } cb)
            {
                await cb.SetTextAsync(item.CopyText);
                ShowToast();
            }
        }
        catch { }
    }

    void ShowToast()
    {
        Anim.Fade(Toast, 1);
        DispatcherTimer.RunOnce(() => Anim.Fade(Toast, 0), TimeSpan.FromMilliseconds(1000));
    }

    static string CardIcon(NotificationItem item)
    {
        string lower = item.App.ToLowerInvariant();
        if (lower.Contains("phone") || lower.Contains("sms")) return "\ue324";     // smartphone
        if (lower.Contains("mail") || lower.Contains("outlook") || lower.Contains("thunderbird")) return "\ue0be"; // email
        if (lower.Contains("calendar")) return "\ue935";                           // calendar_today
        if (lower.Contains("spotify") || lower.Contains("music")) return "\ue405"; // music_note
        return item.IsMessage ? "\ue0b7" : "\ue7f4";                               // chat / notifications
    }

    void Search_Changed(object? sender, TextChangedEventArgs e) => Build();
    void Refresh_Click(object? sender, RoutedEventArgs e) => _ctx.Notifications.Refresh();
    void Clear_Click(object? sender, RoutedEventArgs e) => _ctx.Notifications.Clear(_messagesOnly);
    void Settings_Click(object? sender, RoutedEventArgs e) => _ctx.GoTo("settings");
}
