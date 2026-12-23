using System.Diagnostics;
using EasyNotch.Services;
using Tmds.DBus.Protocol;
using Xunit;

namespace EasyNotch.Tests;

/// <summary>The real service on a private bus, with a stand-in notification server.</summary>
public sealed class NotificationTests : IAsyncLifetime
{
    const string Name = "org.freedesktop.Notifications", ObjectPath = "/org/freedesktop/Notifications";

    sealed class Server : IMethodHandler
    {
        uint _last;
        public string Path => ObjectPath;
        public bool RunMethodHandlerSynchronously(Message message) => true;
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var r = context.Request.GetBodyReader();
            r.ReadString();
            uint replaces = r.ReadUInt32();
            using var w = context.CreateReplyWriter("u");
            w.WriteUInt32(replaces != 0 ? replaces : ++_last);
            context.Reply(w.CreateMessage());
            return default;
        }
    }

    readonly string _socket = Path.Combine(Path.GetTempPath(), $"en-{Guid.NewGuid():N}");
    string Address => "unix:path=" + _socket;
    Process? _daemon;
    Connection _server = null!, _app = null!;
    readonly NotificationService _service = new();

    async Task StartBus()
    {
        File.Delete(_socket);
        string exe = new[] { "/usr/bin/dbus-daemon", "/bin/dbus-daemon" }.First(File.Exists);
        _daemon = Process.Start(new ProcessStartInfo(exe, $"--session --nofork --nopidfile --address={Address}"))!;
        await Until(() => File.Exists(_socket));
        _server = new Connection(Address);
        await _server.ConnectAsync();
        _server.AddMethodHandler(new Server());
        await _server.CallMethodAsync(RequestName());
        _app = new Connection(Address);
        await _app.ConnectAsync();
    }

    void StopBus()
    {
        _app.Dispose();
        _server.Dispose();
        _daemon!.Kill();
        _daemon.WaitForExit();
    }

    MessageBuffer RequestName()
    {
        using var w = _server.GetMessageWriter();
        w.WriteMethodCallHeader("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "RequestName", "su");
        w.WriteString(Name);
        w.WriteUInt32(0);
        return w.CreateMessage();
    }

    public async Task InitializeAsync()
    {
        await StartBus();
        Environment.SetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS", Address);
        _service.Clear(true);
        _service.Clear(false);
        _service.Listen(true, true);
        await UntilListening();
    }

    public Task DisposeAsync()
    {
        _service.Listen(false, false);
        StopBus();
        File.Delete(_socket);
        return Task.CompletedTask;
    }

    async Task<uint> Notify(string app, string title, string body, uint replaces = 0, string? category = null)
    {
        MessageBuffer Build()
        {
            var w = _app.GetMessageWriter();
            try
            {
                w.WriteMethodCallHeader(Name, ObjectPath, Name, "Notify", "susssasa{sv}i");
                w.WriteString(app);
                w.WriteUInt32(replaces);
                w.WriteString("");
                w.WriteString(title);
                w.WriteString(body);
                w.WriteArray(Array.Empty<string>());
                var hints = new Dictionary<string, VariantValue> { ["urgency"] = (byte)1 };
                if (category is not null) hints["category"] = category;
                w.WriteDictionary(hints);
                w.WriteInt32(-1);
                return w.CreateMessage();
            }
            finally { w.Dispose(); }
        }
        return await _app.CallMethodAsync(Build(), (Message m, object? _) => m.GetBodyReader().ReadUInt32());
    }

    static async Task Until(Func<bool> condition, int seconds = 10)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(clock.Elapsed.TotalSeconds < seconds, "timed out");
            await Task.Delay(20);
        }
    }

    /// <summary>Sends probes until one is recorded, then clears them.</summary>
    async Task UntilListening()
    {
        for (int i = 0; i < 100 && _service.Items.Count == 0; i++) { await Notify("probe", "probe", ""); await Task.Delay(100); }
        Assert.NotEmpty(_service.Items);
        await Task.Delay(100);
        _service.Clear(false);
    }

    async Task<NotificationItem> Received(string title)
    {
        await Until(() => _service.Items.Any(i => i.Title == title));
        return _service.Items.First(i => i.Title == title);
    }

    [Theory]
    [InlineData("first line\nsecond line", "first line\nsecond line")]
    [InlineData("He said \"hi\" to me", "He said \"hi\" to me")]
    [InlineData(@"C:\new\table", @"C:\new\table")]
    [InlineData("<b>Bold</b> &amp; <a href=\"https://x.y\">link</a><br/>next", "Bold & link\nnext")]
    [InlineData("1 < 2 and 3 > 2", "1 < 2 and 3 > 2")]
    public async Task Body_text_arrives_intact(string sent, string shown)
    {
        await Notify("Backup", "Title \"x\"", sent);
        Assert.Equal(shown, (await Received("Title \"x\"")).Body);
    }

    [Fact]
    public async Task An_update_replaces_its_card()
    {
        uint id = await Notify("Copier", "10%", "");
        await Received("10%");
        await Task.Delay(100); // the server's reply carries the id
        await Notify("Copier", "90%", "", replaces: id);
        await Received("90%");
        Assert.Single(_service.Items);
    }

    [Fact]
    public async Task Pages_that_are_off_record_nothing()
    {
        _service.Listen(notifications: true, messages: false);
        await Notify("Foo", "chat", "", category: "im.received");
        await Notify("Foo", "alert", "");
        await Received("alert");
        Assert.DoesNotContain(_service.Items, i => i.Title == "chat");

        _service.Listen(false, false);
        await Notify("Foo", "ignored", "");
        await Task.Delay(300);
        Assert.DoesNotContain(_service.Items, i => i.Title == "ignored");
    }

    [Fact]
    public async Task Recording_resumes_after_the_bus_restarts()
    {
        StopBus();
        await StartBus();
        await UntilListening();
    }

    [Fact]
    public async Task The_saved_file_is_private()
    {
        await Notify("Foo", "secret", "");
        await Received("secret");
        string file = Path.Combine(Settings.Dir, "notifications.json");
        await Until(() => File.Exists(file) && File.ReadAllText(file).Contains("secret"));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
    }
}
