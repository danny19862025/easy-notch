using System.Text.RegularExpressions;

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
    // Distinctive enough to match anywhere in an app's name or id.
    static readonly string[] MessageKeywords =
    [
        "whatsapp", "discord", "telegram", "signaldesktop", "slack", "msteams",
        "messenger", "wechat", "viber", "skype", "mattermost", "zulip",
        "yourphone", "phone link", "phonelink", "kdeconnect", "kde connect", "gsconnect",
        "imessage", "kakaotalk", "zalo", "chat", "mail", "outlook", "thunderbird",
        "instagram", "facebook", "twitter", "linewin"
    ];

    // Also found inside unrelated names ("elementary", "Valentina"), so these must be whole words.
    static readonly string[] MessageWords = ["signal", "teams", "element", "matrix", "messages", "sms", "valent", "fractal"];

    static readonly string[] BrowserKeywords =
    [
        "chrome", "chromium", "firefox", "brave", "msedge",
        "vivaldi", "librewolf", "floorp", "waterfox"
    ];

    static readonly string[] BrowserWords = ["edge", "opera", "zen"];

    /// <summary>"org.gnome.Fractal" / "MicrosoftTeams" → org, gnome, fractal / microsoft, teams.</summary>
    static HashSet<string> Words(string s) =>
        Regex.Matches(s, @"\p{Lu}?\p{Ll}+|\p{Lu}+(?!\p{Ll})").Select(m => m.Value.ToLowerInvariant()).ToHashSet();

    static bool Matches(string text, string[] anywhere, string[] words)
    {
        string lower = text.ToLowerInvariant();
        return anywhere.Any(k => lower.Contains(k, StringComparison.Ordinal)) || Words(text).Overlaps(words);
    }

    // A browser's own name says nothing, so look for the site in the text. Names that are also
    // everyday words ("signal", "slack", "outlook", "element") only count as a web address.
    static readonly string[] WebChatKeywords =
    [
        "whatsapp", "microsoft teams", "teams.microsoft", "teams.live", "app.slack.com", ".slack.com",
        "facebook messenger", "messenger.com", "mail.google", "outlook.live", "outlook.office", "microsoft outlook",
        "proton mail", "mail.proton", "messages.google", "google messages", "app.element.io", "matrix.to",
        "direct message", "sent you a message"
    ];

    static readonly string[] WebChatWords =
        ["discord", "telegram", "gmail", "protonmail", "wechat", "viber", "kakaotalk", "zalo", "mattermost", "zulip", "instagram"];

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

        // Short names ("signal", "teams") must be whole words.
        var words = Words(s);
        foreach (var (key, label) in FriendlyApps)
            if (key.Length >= 8 ? s.Contains(key, StringComparison.OrdinalIgnoreCase) : words.Contains(key)) return label;

        return s.Length > 0 ? char.ToUpper(s[0]) + s[1..] : "System";
    }

    public static bool IsMessageApp(string app, string rawId, string? category = null, string? text = null)
    {
        if (!string.IsNullOrWhiteSpace(category))
        {
            string cat = category.ToLowerInvariant();
            if (cat.Split('.')[0] is "im" or "email") return true; // "im.received", not "image…"
        }
        string combined = $"{app} {rawId}";
        // LINE is only itself: the word is in too many other names ("Pipeline", "Command Line").
        if (app.Equals("line", StringComparison.OrdinalIgnoreCase) || Matches(combined, MessageKeywords, MessageWords)) return true;

        if (!string.IsNullOrWhiteSpace(text))
        {
            bool isBrowser = Matches(combined, BrowserKeywords, BrowserWords);
            if (isBrowser)
            {
                return Matches(text, WebChatKeywords, WebChatWords);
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
