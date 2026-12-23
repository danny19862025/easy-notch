using Avalonia.Threading;
using Tmds.DBus.Protocol;

namespace EasyNotch.Services;

/// <summary>
/// Says when the desktop's tray has (re)started, e.g. with the KDE panel. Avalonia shows a tray icon
/// only in the first tray it meets, so the app makes a new icon for each one after that.
/// </summary>
internal static class TrayWatcher
{
    const string Tray = "org.kde.StatusNotifierWatcher";

    /// <summary><paramref name="started"/> runs on the UI thread, once the tray has settled.</summary>
    public static async Task WatchAsync(Action started)
    {
        // A restarting panel can come and go a few times; wait for the last one.
        var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        settle.Tick += (_, _) => { settle.Stop(); started(); };
        try
        {
            if (Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS") is not { Length: > 0 } address) return;
            var bus = new Connection(address);
            await bus.ConnectAsync();
            var rule = new MatchRule
            {
                Type = MessageType.Signal, Sender = "org.freedesktop.DBus", Path = "/org/freedesktop/DBus",
                Interface = "org.freedesktop.DBus", Member = "NameOwnerChanged", Arg0 = Tray,
            };
            await bus.AddMatchAsync(rule,
                static (Message m, object? _) =>
                {
                    var r = m.GetBodyReader();
                    r.ReadString();
                    r.ReadString();
                    return r.ReadString().Length > 0; // it has a new owner
                },
                (Exception? error, bool present, object? _, object? _) =>
                {
                    if (error is not null) return;
                    Dispatcher.UIThread.Post(() => { settle.Stop(); if (present) settle.Start(); });
                },
                ObserverFlags.None, null, null, emitOnCapturedContext: false);
        }
        catch (Exception e) when (e is DBusException or DisconnectedException or System.Net.Sockets.SocketException or IOException) { /* no session bus: no tray either */ }
    }
}
