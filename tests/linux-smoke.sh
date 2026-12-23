#!/usr/bin/env bash
# Starts the real app on a virtual screen with its own D-Bus and data folder, and checks that it
# survives tray restarts and quits cleanly. Needs Xvfb, dbus-run-session python3-dbus and python3-gi.
#   tests/linux-smoke.sh path/to/easy-notch
set -euo pipefail
if [ "${1:-}" != --inside ]; then
    app=$(realpath "$1")
    work=$(mktemp -d)
    trap 'rm -rf "$work"' EXIT
    mkdir -m 700 "$work/run"
    export XDG_RUNTIME_DIR="$work/run" XDG_DATA_HOME="$work/data" XDG_CONFIG_HOME="$work/config"
    dbus-run-session -- xvfb-run -a "$(realpath "$0")" --inside "$app"
    exit
fi

app=$2
# Services joining and leaving the bus as fast as they can: $1 = seconds, $2 = name.
churn() {
    python3 - "$1" "$2" <<'PY'
import dbus, sys, time
bus, end = dbus.SessionBus(), time.time() + float(sys.argv[1])
while time.time() < end:
    bus.request_name(sys.argv[2]); bus.release_name(sys.argv[2])
PY
}
fail() { echo "FAILED: $1" >&2; cat "$XDG_RUNTIME_DIR/app.log" >&2; kill -9 "$pid" 2>/dev/null || true; exit 1; }

"$app" > "$XDG_RUNTIME_DIR/app.log" 2>&1 & pid=$!
sleep 5
kill -0 "$pid" 2>/dev/null || fail "it didn't start"

for page in clock weather media focus notes clipboard notifications messages mixer about settings; do
    "$app" --open "$page" || fail "--open $page"
    sleep 0.4
done
kill -0 "$pid" 2>/dev/null || fail "it stopped while opening pages"
echo "ok: every page opens"

churn 3 org.kde.StatusNotifierWatcher
sleep 1
kill -0 "$pid" 2>/dev/null || fail "it crashed when the tray restarted"
echo "ok: survives tray restarts"

for restart in 1 2; do
    timeout 4 python3 - > "$XDG_RUNTIME_DIR/tray" <<'PY' || true
import dbus, dbus.service, dbus.mainloop.glib
from gi.repository import GLib
dbus.mainloop.glib.DBusGMainLoop(set_as_default=True)
class Tray(dbus.service.Object):
    @dbus.service.method('org.kde.StatusNotifierWatcher', in_signature='s')
    def RegisterStatusNotifierItem(self, item): print('icon', flush=True)
bus = dbus.SessionBus()
name = dbus.service.BusName('org.kde.StatusNotifierWatcher', bus)
tray = Tray(bus, '/StatusNotifierWatcher')
GLib.MainLoop().run()
PY
    grep -q icon "$XDG_RUNTIME_DIR/tray" || fail "no icon in the tray after restart $restart"
done
kill -0 "$pid" 2>/dev/null || fail "it crashed with a working tray"
echo "ok: the tray icon comes back"

churn 5 org.example.Churn & busy=$!
sleep 1
kill -TERM "$pid"
code=0; wait "$pid" || code=$?
[ "$code" = 0 ] || fail "quitting ended with code $code"
wait "$busy"
echo "ok: quits cleanly"
