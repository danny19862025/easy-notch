using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Threading;
using Tmds.DBus.Protocol;

namespace EasyNotch.Services;

/// <summary>
/// Captures desktop notifications on Linux by passively monitoring org.freedesktop.Notifications
/// on the session bus, without replacing the desktop's own notification daemon.
/// Only listens while at least one of the two inbox pages is turned on.
/// </summary>
public sealed class NotificationService
{
    const string Server = "org.freedesktop.Notifications";
    const int MaxItems = 80;

    static readonly string StorePath = Path.Combine(Settings.Dir, "notifications.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    // The markup the notification spec allows in a body, plus the line breaks some apps add.
    static readonly Regex LineBreak = new(@"<br\s*/?>|</p>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex Markup = new(@"</?(?:b|i|u|a|p|img|span|strong|em)(?:\s[^<>]*)?/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    readonly object _gate = new();
    readonly object _saveGate = new();
    List<NotificationItem> _items = [];

    // Which card shows which server-side notification, so an update replaces it instead of adding another.
    // Both are guarded by _gate.
    readonly Dictionary<(string Sender, uint Serial), string> _awaitingId = [];
    readonly Dictionary<uint, string> _cardById = [];

    volatile bool _notifications, _messages;
    CancellationTokenSource? _run;

    public event Action? Changed;
    public IReadOnlyList<NotificationItem> Items { get { lock (_gate) return _items.ToList(); } }

    public NotificationService() => Load();

    /// <summary>Records only what the turned-on pages show; with both off, nothing is listened to at all.</summary>
    public void Listen(bool notifications, bool messages)
    {
        _notifications = notifications;
        _messages = messages;
        bool wanted = notifications || messages;
        if (wanted && _run is null)
        {
            var run = _run = new CancellationTokenSource();
            _ = Task.Run(() => MonitorLoop(run.Token));
        }
        else if (!wanted && _run is not null)
        {
            _run.Cancel();
            _run = null;
        }
    }

    public void Refresh() => Changed?.Invoke();

    public void Dismiss(string id)
    {
        lock (_gate) _items = _items.Where(i => i.Id != id).ToList();
        Save();
        Changed?.Invoke();
    }

    public void Clear(bool messagesOnly)
    {
        lock (_gate) _items = _items.Where(i => i.IsMessage != messagesOnly).ToList();
        Save();
        Changed?.Invoke();
    }

    /// <summary>Keeps a monitor connection open, reconnecting whenever it drops.</summary>
    async Task MonitorLoop(CancellationToken stop)
    {
        string address = Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS")
                         ?? $"unix:path={Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR")}/bus";
        MatchRule[] rules =
        [
            new() { Type = MessageType.MethodCall, Interface = Server, Member = "Notify" },
            new() { Type = MessageType.MethodReturn, Sender = Server }, // carries the id the server gave it
        ];
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var bus = new Connection(address);
                await bus.ConnectAsync();
                var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                await bus.BecomeMonitorAsync((error, message) =>
                {
                    if (error is not null) { ended.TrySetResult(); return; }
                    using (message)
                    {
                        // One odd message mustn't end the monitoring.
                        try { if (!stop.IsCancellationRequested) Handle(message.Message); } catch (Exception) { }
                    }
                }, rules);
                await ended.Task.WaitAsync(stop);
            }
            catch (Exception) { /* no session bus, monitoring refused, or stopped */ }
            try { await Task.Delay(TimeSpan.FromSeconds(5), stop); } catch (OperationCanceledException) { }
        }
    }

    void Handle(Message m)
    {
        if (m.MessageType == MessageType.MethodReturn)
        {
            if (m.ReplySerial is not { } serial) return;
            lock (_gate)
            {
                if (!_awaitingId.Remove((m.DestinationAsString ?? "", serial), out var card)) return;
                if (_cardById.Count > 500) _cardById.Clear();
                _cardById[m.GetBodyReader().ReadUInt32()] = card;
            }
            return;
        }

        // Notify(app_name, replaces_id, app_icon, summary, body, actions, hints, expire_timeout)
        var r = m.GetBodyReader();
        string rawApp = r.ReadString();
        uint replaces = r.ReadUInt32();
        r.ReadString();
        string title = r.ReadString().Trim();
        string body = PlainText(r.ReadString());
        r.ReadArrayOfString();
        var hints = r.ReadDictionaryOfStringToVariantValue();
        if (title.Length == 0 && body.Length == 0) return;

        string Hint(string key) => hints.TryGetValue(key, out var v) && v.Type == VariantValueType.String ? v.GetString() : "";
        string entry = Hint("desktop-entry");
        string app = NotificationClassifier.CleanAppName(string.IsNullOrWhiteSpace(rawApp) ? entry : rawApp);
        bool isMessage = NotificationClassifier.IsMessageApp(app, $"{rawApp} {entry}", Hint("category"), $"{title} {body}");
        if (!(isMessage ? _messages : _notifications)) return;

        lock (_gate)
        {
            string? card = null;
            if (replaces != 0 && _cardById.TryGetValue(replaces, out var known)) card = known;
            card ??= Guid.NewGuid().ToString("N");
            var items = _items.Where(i => i.Id != card).ToList();
            items.Insert(0, new NotificationItem(card, app, title, body, DateTime.UtcNow, isMessage, NotificationClassifier.EmojiFor(app, isMessage)));
            if (items.Count > MaxItems) items.RemoveRange(MaxItems, items.Count - MaxItems);
            _items = items;
            if (_awaitingId.Count > 100) _awaitingId.Clear(); // replies that never came
            _awaitingId[(m.SenderAsString ?? "", m.Serial)] = card;
        }
        Save();
        Dispatcher.UIThread.Post(() => Changed?.Invoke());
    }

    /// <summary>Notification bodies may carry simple HTML-like markup; cards show plain text.</summary>
    internal static string PlainText(string body) =>
        WebUtility.HtmlDecode(Markup.Replace(LineBreak.Replace(body, "\n"), "")).Replace("\r", "").Trim();

    void Load()
    {
        try
        {
            if (File.Exists(StorePath))
                _items = JsonSerializer.Deserialize<List<NotificationItem>>(File.ReadAllText(StorePath)) ?? [];
        }
        catch { _items = []; }
    }

    void Save()
    {
        lock (_saveGate) // called from both the UI and the monitor
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                string tmp = StorePath + ".tmp";
                File.Delete(tmp);
                var options = new FileStreamOptions
                {
                    Mode = FileMode.CreateNew, Access = FileAccess.Write,
                    UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
                };
                using (var file = new FileStream(tmp, options)) JsonSerializer.Serialize(file, Items, Json);
                File.Move(tmp, StorePath, overwrite: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
