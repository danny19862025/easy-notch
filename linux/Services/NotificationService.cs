using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Threading;

namespace EasyNotch.Services;

/// <summary>
/// Captures desktop notifications on Linux by passively monitoring org.freedesktop.Notifications
/// Notify calls via dbus-monitor, without replacing the desktop's own notification daemon.
/// </summary>
public sealed class NotificationService
{
    static readonly string StorePath = Path.Combine(Settings.Dir, "notifications.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly Regex QuotedString = new(@"^\s*string\s+""((?:\\.|[^""\\])*)""", RegexOptions.Compiled);

    readonly object _gate = new();
    List<NotificationItem> _items = [];
    Process? _monitor;

    public event Action? Changed;
    public IReadOnlyList<NotificationItem> Items { get { lock (_gate) return _items.ToList(); } }

    public NotificationService()
    {
        Load();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop();
    }

    public void Start()
    {
        if (_monitor is not null) return;
        _ = Task.Run(MonitorLoop);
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

    public void Stop()
    {
        try { if (_monitor is { HasExited: false }) _monitor.Kill(entireProcessTree: true); } catch { }
        _monitor = null;
    }

    void MonitorLoop()
    {
        try
        {
            var psi = new ProcessStartInfo("dbus-monitor")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("--session");
            psi.ArgumentList.Add("type='method_call',interface='org.freedesktop.Notifications',member='Notify'");

            _monitor = Process.Start(psi);
            if (_monitor is null) return;

            // Notify(string app_name, uint32 replaces_id, string app_icon, string summary, string body,
            //        string[] actions, dict hints, int32 expire_timeout)
            bool inCall = false;
            int stringIndex = 0;
            bool expectCategory = false;
            bool expectDesktopEntry = false;
            string rawApp = "", summary = "", body = "", category = "";

            void Flush()
            {
                if (!inCall) return;
                inCall = false;
                if (string.IsNullOrWhiteSpace(summary) && string.IsNullOrWhiteSpace(body)) return;
                string app = NotificationClassifier.CleanAppName(rawApp);
                bool isMsg = NotificationClassifier.IsMessageApp(app, rawApp, category, text: $"{summary} {body}");
                string emoji = NotificationClassifier.EmojiFor(app, isMsg);
                var item = new NotificationItem(Guid.NewGuid().ToString("N"), app, summary.Trim(), body.Trim(), DateTime.UtcNow, isMsg, emoji);
                lock (_gate)
                {
                    _items.Insert(0, item);
                    if (_items.Count > 80) _items.RemoveRange(80, _items.Count - 80);
                }
                Save();
                Dispatcher.UIThread.Post(() => Changed?.Invoke());
            }

            while (_monitor.StandardOutput.ReadLine() is { } line)
            {
                if (line.StartsWith("method call ", StringComparison.Ordinal))
                {
                    Flush();
                    inCall = true;
                    stringIndex = 0;
                    expectCategory = false;
                    expectDesktopEntry = false;
                    rawApp = summary = body = category = "";
                    continue;
                }
                if (!inCall) continue;

                // Top-level int32 is the final expire_timeout argument of Notify — flush immediately
                // instead of waiting for the next notification to arrive.
                if (stringIndex >= 4 && line.StartsWith("   int32 ", StringComparison.Ordinal))
                {
                    Flush();
                    continue;
                }

                var m = QuotedString.Match(line);
                if (!m.Success) continue;
                string val = Unescape(m.Groups[1].Value);

                if (expectCategory)
                {
                    category = val;
                    expectCategory = false;
                    continue;
                }
                if (expectDesktopEntry)
                {
                    if (string.IsNullOrWhiteSpace(rawApp)) rawApp = val;
                    expectDesktopEntry = false;
                    continue;
                }
                if (stringIndex >= 4)
                {
                    if (val == "category") { expectCategory = true; continue; }
                    if (val == "desktop-entry") { expectDesktopEntry = true; continue; }
                }

                // String arguments in Notify order: 0=app_name, 1=app_icon, 2=summary, 3=body
                if (stringIndex == 0) rawApp = val;
                else if (stringIndex == 2) summary = val;
                else if (stringIndex == 3) body = val;
                stringIndex++;
            }
            Flush();
        }
        catch { /* dbus-monitor unavailable; inbox remains empty without crashing */ }
    }

    static string Unescape(string s) => s
        .Replace("\\n", "\n")
        .Replace("\\r", "")
        .Replace("\\t", " ")
        .Replace("\\\"", "\"")
        .Replace("\\\\", "\\");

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
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            List<NotificationItem> copy;
            lock (_gate) copy = _items.ToList();
            File.WriteAllText(StorePath, JsonSerializer.Serialize(copy, Json));
        }
        catch { }
    }
}
