using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using System.Xml.Linq;

namespace EasyNotch.Services;

/// <summary>
/// Reads recent Windows toast notifications from the local WPN database (read-only temp snapshot
/// via Windows' built-in winsqlite3.dll) so Easy Notch works as a standalone .exe without MSIX.
/// </summary>
public sealed class NotificationService
{
    static readonly string WpnDbPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Microsoft", "Windows", "Notifications", "wpndatabase.db");

    static readonly string DismissedPath = Path.Combine(Settings.Dir, "notifications-dismissed.json");

    readonly Dispatcher _ui;
    readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(4) };
    HashSet<string> _dismissed = [];
    List<NotificationItem> _items = [];
    DateTime _lastStamp;
    int _reading;

    public event Action? Changed;
    public IReadOnlyList<NotificationItem> Items => _items;

    public NotificationService(Dispatcher ui)
    {
        _ui = ui;
        LoadDismissed();
        _poll.Tick += (_, _) => _ = RefreshAsync(force: false);
    }

    public void Start()
    {
        _poll.Start();
        _ = RefreshAsync(force: true);
    }

    public void Refresh() => _ = RefreshAsync(force: true);

    public void Dismiss(string id)
    {
        if (!_dismissed.Add(id)) return;
        SaveDismissed();
        _items = _items.Where(i => i.Id != id).ToList();
        Changed?.Invoke();
    }

    public void Clear(bool messagesOnly)
    {
        bool any = false;
        foreach (var item in _items.Where(i => i.IsMessage == messagesOnly))
            if (_dismissed.Add(item.Id)) any = true;
        if (!any) return;
        SaveDismissed();
        _items = _items.Where(i => i.IsMessage != messagesOnly).ToList();
        Changed?.Invoke();
    }

    async Task RefreshAsync(bool force)
    {
        if (Interlocked.Exchange(ref _reading, 1) != 0) return;
        try
        {
            if (!File.Exists(WpnDbPath)) return;
            DateTime stamp = LatestWriteUtc();
            if (!force && stamp == _lastStamp) return;
            _lastStamp = stamp;

            var dismissedSnapshot = _dismissed.ToHashSet();
            var loaded = await Task.Run(() => ReadFromWpnSnapshot(dismissedSnapshot));
            _ui.Invoke(() =>
            {
                // Something may have been dismissed while this was being read.
                _items = loaded.Where(i => !_dismissed.Contains(i.Id)).ToList();
                Changed?.Invoke();
            });
        }
        catch { /* WPN database unavailable or busy; retry on next tick */ }
        finally { Interlocked.Exchange(ref _reading, 0); }
    }

    static DateTime LatestWriteUtc()
    {
        DateTime t = File.GetLastWriteTimeUtc(WpnDbPath);
        string wal = WpnDbPath + "-wal";
        if (File.Exists(wal))
        {
            DateTime wt = File.GetLastWriteTimeUtc(wal);
            if (wt > t) t = wt;
        }
        return t;
    }

    static List<NotificationItem> ReadFromWpnSnapshot(HashSet<string> dismissed)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "EasyNotch-wpn-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            string copyDb = Path.Combine(tempDir, "wpn.db");
            foreach (string suffix in new[] { "", "-wal", "-shm" })
            {
                string src = WpnDbPath + suffix;
                if (!File.Exists(src)) continue;
                using var input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var output = new FileStream(copyDb + suffix, FileMode.Create, FileAccess.Write, FileShare.None);
                input.CopyTo(output);
            }
            return QuerySqlite(copyDb, dismissed);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    static List<NotificationItem> QuerySqlite(string dbPath, HashSet<string> dismissed)
    {
        var results = new List<NotificationItem>();
        if (sqlite3_open_v2(dbPath, out IntPtr db, SQLITE_OPEN_READONLY, IntPtr.Zero) != 0 || db == IntPtr.Zero)
        {
            if (db != IntPtr.Zero) sqlite3_close(db);
            return results;
        }

        IntPtr stmt = IntPtr.Zero;
        try
        {
            const string sql = """
                SELECT n.Id, n.ArrivalTime, h.PrimaryId, n.Payload
                FROM Notification n
                JOIN NotificationHandler h ON n.HandlerId = h.RecordId
                WHERE n.Type = 'toast'
                ORDER BY n.ArrivalTime DESC
                LIMIT 100
                """;
            if (sqlite3_prepare_v2(db, sql, -1, out stmt, IntPtr.Zero) != 0) return results;

            while (sqlite3_step(stmt) == SQLITE_ROW)
            {
                string id = sqlite3_column_int64(stmt, 0).ToString();
                if (dismissed.Contains(id)) continue;

                long fileTime = sqlite3_column_int64(stmt, 1);
                DateTime receivedUtc;
                try { receivedUtc = fileTime > 0 ? DateTime.FromFileTimeUtc(fileTime) : DateTime.UtcNow; }
                catch { receivedUtc = DateTime.UtcNow; }

                string rawId = ReadText(stmt, 2);
                string payload = ReadPayload(stmt, 3);
                var (title, body) = ParseToastXml(payload);
                if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body)) continue;

                string app = NotificationClassifier.CleanAppName(rawId);
                bool isMsg = NotificationClassifier.IsMessageApp(app, rawId, text: $"{title} {body}");
                string emoji = NotificationClassifier.EmojiFor(app, isMsg);
                results.Add(new NotificationItem(id, app, title, body, receivedUtc, isMsg, emoji));
            }
        }
        finally
        {
            if (stmt != IntPtr.Zero) sqlite3_finalize(stmt);
            sqlite3_close(db);
        }
        return results;
    }

    static string ReadText(IntPtr stmt, int col)
    {
        IntPtr ptr = sqlite3_column_text(stmt, col);
        return ptr == IntPtr.Zero ? "" : Marshal.PtrToStringUTF8(ptr) ?? "";
    }

    static string ReadPayload(IntPtr stmt, int col)
    {
        int len = sqlite3_column_bytes(stmt, col);
        if (len <= 0) return "";
        IntPtr ptr = sqlite3_column_blob(stmt, col);
        if (ptr == IntPtr.Zero) return "";
        byte[] buf = new byte[len];
        Marshal.Copy(ptr, buf, 0, len);
        return Encoding.UTF8.GetString(buf);
    }

    static (string Title, string Body) ParseToastXml(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return ("", "");
        try
        {
            var doc = XDocument.Parse(xml);
            var texts = doc.Descendants("text")
                .Select(e => e.Value.Trim())
                .Where(s => s.Length > 0)
                .ToList();
            if (texts.Count == 0)
            {
                string? hdr = doc.Descendants("header").FirstOrDefault()?.Attribute("title")?.Value?.Trim();
                return (hdr ?? "", "");
            }
            string title = texts[0];
            string body = texts.Count > 1 ? string.Join(" · ", texts.Skip(1)) : "";
            return (title, body);
        }
        catch { return ("", ""); }
    }

    void LoadDismissed()
    {
        try
        {
            if (File.Exists(DismissedPath))
                _dismissed = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(DismissedPath)) ?? [];
        }
        catch { _dismissed = []; }
    }

    void SaveDismissed()
    {
        try
        {
            Directory.CreateDirectory(Settings.Dir);
            // Keep the dismissed set bounded so it doesn't grow forever.
            if (_dismissed.Count > 500) _dismissed = _dismissed.TakeLast(300).ToHashSet();
            File.WriteAllText(DismissedPath, JsonSerializer.Serialize(_dismissed));
        }
        catch { }
    }

    const int SQLITE_OPEN_READONLY = 0x00000001;
    const int SQLITE_ROW = 100;

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string filename, out IntPtr db, int flags, IntPtr vfs);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int nByte, out IntPtr stmt, IntPtr tail);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr stmt);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr stmt);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern long sqlite3_column_int64(IntPtr stmt, int col);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_blob(IntPtr stmt, int col);

    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_column_bytes(IntPtr stmt, int col);
}
