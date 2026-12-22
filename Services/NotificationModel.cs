namespace EasyNotch.Services;

public sealed record NotificationItem(
    string Id,
    string App,
    string Title,
    string Body,
    DateTime ReceivedUtc,
    bool IsMessage,
    string Emoji)
{
    public string When
    {
        get
        {
            var local = ReceivedUtc.ToLocalTime();
            var age = DateTime.Now - local;
            if (age.TotalMinutes < 1) return "now";
            if (age.TotalHours < 1) return $"{(int)age.TotalMinutes}m";
            if (age.TotalHours < 24) return $"{(int)age.TotalHours}h";
            if (age.TotalDays < 7) return local.ToString("ddd");
            return local.ToString("MMM d");
        }
    }

    public string CopyText => string.IsNullOrWhiteSpace(Body)
        ? Title
        : string.IsNullOrWhiteSpace(Title) ? Body : $"{Title}\n{Body}";

    public string SearchText => $"{App} {Title} {Body}";
}

public static class NotificationClassifier
{
    static readonly string[] MessageKeywords =
    [
        "whatsapp", "discord", "telegram", "signal", "slack", "teams",
        "messenger", "wechat", "viber", "skype", "element", "matrix",
        "mattermost", "zulip", "yourphone", "phone link", "phonelink",
        "kdeconnect", "kde connect", "gsconnect", "valent",
        "messages", "imessage", "sms", "kakaotalk", "zalo", "chat",
        "mail", "gmail", "outlook", "thunderbird", "protonmail",
        "instagram", "facebook", "twitter", "line"
    ];

    static readonly string[] BrowserKeywords =
    [
        "chrome", "chromium", "firefox", "brave", "msedge", "edge",
        "vivaldi", "opera", "zen", "librewolf", "floorp", "waterfox"
    ];

    static readonly string[] WebChatKeywords =
    [
        "whatsapp", "discord", "telegram", "messenger", "slack", "signal",
        "microsoft teams", "teams.microsoft", "teams.live",
        "gmail", "mail.google", "outlook", "protonmail", "proton mail",
        "messages.google", "google messages", "wechat", "viber", "kakaotalk",
        "zalo", "element", "matrix", "mattermost", "zulip", "instagram",
        "direct message", "sent you a message"
    ];

    static readonly Dictionary<string, string> FriendlyApps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["yourphone"] = "Phone Link",
        ["phonelink"] = "Phone Link",
        ["kdeconnect"] = "KDE Connect",
        ["gsconnect"] = "GSConnect",
        ["whatsappdesktop"] = "WhatsApp",
        ["whatsapp"] = "WhatsApp",
        ["msteams"] = "Microsoft Teams",
        ["teams"] = "Microsoft Teams",
        ["telegramdesktop"] = "Telegram",
        ["discord"] = "Discord",
        ["slack"] = "Slack",
        ["signal"] = "Signal",
        ["outlookforwindows"] = "Outlook",
        ["windowscommunicationsapps"] = "Mail",
    };

    public static string CleanAppName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "System";
        string s = raw.Trim();

        // Strip trailing !App / !AppId suffix from Windows AUMIDs.
        int bang = s.IndexOf('!');
        string? afterBang = bang > 0 && bang < s.Length - 1 ? s[(bang + 1)..] : null;
        if (bang > 0) s = s[..bang];

        // Strip Windows Store publisher hash suffix (_8wekyb3d8bbwe).
        int under = s.LastIndexOf('_');
        if (under > 0 && s.Length - under is >= 10 and <= 16) s = s[..under];

        // Take last dotted segment if it looks like a reverse-DNS / electron id.
        if (s.Contains('.'))
        {
            var parts = s.Split('.', StringSplitOptions.RemoveEmptyEntries);
            string last = parts[^1];
            if (last.Equals("exe", StringComparison.OrdinalIgnoreCase) && parts.Length > 1) last = parts[^2];
            if (last.Equals("app", StringComparison.OrdinalIgnoreCase) && parts.Length > 1) last = parts[^2];
            s = last;
        }

        if (afterBang is not null && !afterBang.Equals("App", StringComparison.OrdinalIgnoreCase)
            && !afterBang.Contains('.') && afterBang.Length is >= 2 and <= 24
            && s.Length > 18)
            s = afterBang;

        foreach (var (key, label) in FriendlyApps)
            if (s.Contains(key, StringComparison.OrdinalIgnoreCase)) return label;

        return s.Length > 0 ? char.ToUpper(s[0]) + s[1..] : "System";
    }

    public static bool IsMessageApp(string app, string rawId, string? category = null, string? text = null)
    {
        if (!string.IsNullOrWhiteSpace(category))
        {
            string cat = category.ToLowerInvariant();
            if (cat.StartsWith("im") || cat.StartsWith("email")) return true;
        }
        string combined = $"{app} {rawId}".ToLowerInvariant();
        foreach (var kw in MessageKeywords)
            if (combined.Contains(kw, StringComparison.Ordinal)) return true;

        if (!string.IsNullOrWhiteSpace(text))
        {
            bool isBrowser = false;
            foreach (var b in BrowserKeywords)
                if (combined.Contains(b, StringComparison.Ordinal)) { isBrowser = true; break; }
            if (isBrowser)
            {
                string lowerText = text.ToLowerInvariant();
                foreach (var kw in WebChatKeywords)
                    if (lowerText.Contains(kw, StringComparison.Ordinal)) return true;
            }
        }
        return false;
    }

    public static string EmojiFor(string app, bool isMessage)
    {
        string lower = app.ToLowerInvariant();
        if (lower.Contains("phone") || lower.Contains("sms")) return "📱";
        if (lower.Contains("mail") || lower.Contains("outlook") || lower.Contains("thunderbird")) return "📧";
        if (lower.Contains("calendar")) return "📅";
        if (lower.Contains("spotify") || lower.Contains("music")) return "🎵";
        return isMessage ? "💬" : "🔔";
    }
}
