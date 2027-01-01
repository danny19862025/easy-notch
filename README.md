# Easy Notch

**Website & Live Interactive Demo:** [danny19862025.github.io/easy-notch](https://danny19862025.github.io/easy-notch/)

A notch at the top of your screen, for Windows and Linux. Closed, it shows the time, what's playing
(with a small equalizer) or your focus countdown. Click it to open; scroll over it,
or click the page icons on the right, to move between pages. Click outside, the handle at
the top, or press Esc to close it.

## Install

Downloads are on the [releases page](https://github.com/danny19862025/easy-notch/releases/latest).

### Windows

Needs Windows 10 (version 1809) or later, 64-bit.

1. Download **EasyNotch.exe**. It's a single file and doesn't need .NET installed.
2. Move it somewhere permanent, for example `Documents\Easy Notch`. Windows starts it from that spot
   each time you sign in, so don't leave it in Downloads if you clean that folder.
3. Double-click it. The notch appears at the top of your main screen, and an icon appears in the tray
   (click the **^** arrow on the taskbar if it's hidden).
4. Windows SmartScreen may warn because the file isn't code-signed: choose **More info → Run anyway**.

Easy Notch starts with Windows from then on. Switch that off in Settings → **Start with Windows**.

- **Update:** right-click the tray icon → **Quit**, replace `EasyNotch.exe` with the new one, and run it.
  Your notes and settings are kept.
- **Uninstall:** turn off **Start with Windows** in Settings, quit from the tray icon, and delete
  `EasyNotch.exe`. To also delete your notes, clipboard history and settings, delete
  `%LOCALAPPDATA%\EasyNotch` (paste that into File Explorer's address bar).

### Linux

Needs a 64-bit (x86-64) desktop running X11, or Wayland with XWayland (installed by default on KDE Plasma,
GNOME, Cinnamon and XFCE). Everything goes into your home folder: **no root and no .NET install needed**.
Only the optional audio packages below use `sudo`.

**Download:** [EasyNotch-linux-x64.tar.gz](https://github.com/danny19862025/easy-notch/releases/latest/download/EasyNotch-linux-x64.tar.gz)
(always the newest version; about 40 MB, 47 MB unpacked).

#### Quick install

Paste this into a terminal. It downloads the latest release, unpacks it in a temporary folder, installs and starts Easy Notch:

```sh
cd "$(mktemp -d)" \
  && curl -fLO https://github.com/danny19862025/easy-notch/releases/latest/download/EasyNotch-linux-x64.tar.gz \
  && tar -xzf EasyNotch-linux-x64.tar.gz \
  && ./EasyNotch-linux-x64/install.sh
```

(No `curl`? Use `wget https://github.com/danny19862025/easy-notch/releases/latest/download/EasyNotch-linux-x64.tar.gz` instead.)

#### Step by step

1. **Install the audio tools** for your distribution if you want the Volume Mixer and Focus noise (see
   [Dependencies](#dependencies)). Most desktops already have them.
2. **Download** `EasyNotch-linux-x64.tar.gz` from the
   [latest release](https://github.com/danny19862025/easy-notch/releases/latest) (under *Assets*).
3. *(Optional)* **Check the download.** The release notes list its SHA-256; compare it with:

   ```sh
   sha256sum ~/Downloads/EasyNotch-linux-x64.tar.gz
   ```

4. **Unpack and install** from a terminal:

   ```sh
   cd ~/Downloads
   tar -xzf EasyNotch-linux-x64.tar.gz
   ./EasyNotch-linux-x64/install.sh
   ```

   The notch appears at the top centre of your main screen. You can delete the downloaded archive and the
   `EasyNotch-linux-x64` folder afterwards: the installer copies everything it needs.
5. **Open it any time** from your application menu (**Easy Notch**), the tray icon, or a terminal: `easy-notch`.
   If the terminal says `easy-notch` isn't found, add `~/.local/bin` to your `PATH`
   (most distributions already do; log out and back in after a first install).

`install.sh` options:

| Option | What it does |
|---|---|
| *(none)* | Install or upgrade, start Easy Notch at login, and start it now |
| `--no-autostart` | Don't start Easy Notch when you log in (you can switch this in Settings later) |
| `--no-start` | Install without starting it now |

What gets installed (all in your home folder):

| Path | What |
|---|---|
| `~/.local/opt/easy-notch/` | The app (a single `easy-notch` file), licences and `uninstall.sh` |
| `~/.local/bin/easy-notch` | A link so `easy-notch` works in a terminal |
| `~/.local/share/applications/easy-notch.desktop` | The application-menu entry |
| `~/.local/share/icons/hicolor/256x256/apps/easy-notch.png` | The icon |
| `~/.config/autostart/easy-notch.desktop` | Start at login (unless `--no-autostart`; Settings → *Start when I log in*) |
| `~/.local/share/easy-notch/` | Your notes, clipboard history and settings, created on first run |

#### Update

Easy Notch checks GitHub once a day and the **About** page tells you when a new version is out (it never downloads
anything by itself). To update, download the new archive and run its `install.sh` again, or just run the
[quick install](#quick-install) command again. It closes the running copy, replaces it, and keeps your notes and settings.

#### Uninstall

```sh
~/.local/opt/easy-notch/uninstall.sh          # remove the app, keep your notes, clipboard and settings
~/.local/opt/easy-notch/uninstall.sh --purge  # also delete them (~/.local/share/easy-notch)
```

#### Troubleshooting

- **Nothing appears.** Run `easy-notch` from a terminal to see any error. Easy Notch needs X11 or XWayland:
  check that `echo $DISPLAY` prints something like `:0`. On a Wayland session without XWayland, install it
  (`xorg-xwayland` on Arch, `xwayland` on Debian/Ubuntu/Fedora/openSUSE).
- **It complains about a missing library** (e.g. `libicu`, `libssl`, `libX11`). Install the required
  packages listed under [Dependencies](#dependencies); any desktop install already has them.
- **No tray icon on GNOME.** Install and turn on the AppIndicator extension (see below), or open Settings with
  `easy-notch --open settings`.
- **The window is tiled on Sway, Hyprland or i3.** Add a rule to float windows with class `easy-notch`.
- **Volume Mixer is empty / Focus noise is silent.** Install the audio tools (see [Dependencies](#dependencies)) and check `pactl info` works.
- **Magnet auto-hide doesn't react to some windows.** On Wayland, Easy Notch can only see X11/XWayland windows,
  so it tucks away for those (most games, Steam, Electron apps run with X11) but not for native Wayland apps.
  On an X11 session it works for every window.

#### Dependencies

The tarball is **self-contained**: it bundles the .NET runtime, Avalonia (the UI toolkit), SkiaSharp/HarfBuzz
(drawing and text), the Inter font and Material Icons, so you never install .NET. What it takes from your system:

**Required** (already on every normal desktop install; only a minimal or server install may lack them):

| Dependency | What Easy Notch uses it for |
|---|---|
| **glibc, libstdc++, libgcc** | The C/C++ runtime the bundled .NET and Skia are built against (glibc 2.27 or newer). |
| **X11 or XWayland** | The window system Easy Notch draws through. On Wayland desktops it runs via XWayland, which KDE, GNOME, Cinnamon and XFCE ship by default. |
| **libX11, libXext, libXfixes, libXrandr, libXi, libXcursor** | X11 client libraries: the window itself, the click-through shape (only the notch takes clicks), clipboard change notifications, screen layout and scaling, mouse/touch input and cursors. |
| **fontconfig** | Finding system fonts for text the bundled fonts don't cover (e.g. CJK or emoji in song titles and notes). |
| **ICU** (`libicu`) | Time zones, date/time formatting in your locale, and text handling. |
| **OpenSSL** (`libssl`) | HTTPS for the weather forecast, place search, album art and the update check. Without it those show as offline; everything else works. |

**Optional** (each adds a feature; Easy Notch runs fine without them):

| Dependency | Gives you | Without it |
|---|---|---|
| **`pactl`** (pulseaudio-utils / libpulse) | The **Volume Mixer**: master volume, per-app faders, speaker and mic mute, output name. Works with PulseAudio and PipeWire (`pipewire-pulse`). | The Mixer page shows no volume (a dash) and no apps. |
| **`pacat`** (same package) or **`pw-cat`** (PipeWire) | **Focus noise**: white, pink or brown noise streamed to your speakers. | Noise stays silent. |
| **`paplay`** or **`pw-play`** + **sound-theme-freedesktop** | The chime at the end of a focus or break phase. | No chime (the notch still opens to tell you). |
| **D-Bus session bus** (always present on desktops) | **Now Playing** via MPRIS (Spotify, Firefox, Chrome, VLC, mpv…), **Notifications & Messages** (desktop apps, web chats & KDE Connect) and the **tray icon** (StatusNotifierItem). | No Now Playing, Notifications/Messages or tray icon. |
| **AppIndicator extension** (GNOME only) | Shows the tray icon on GNOME. KDE, Cinnamon and XFCE have it built in. | Open Easy Notch from the app menu or `easy-notch --open settings`. |
| **`busctl`** (systemd) | On KDE Plasma, asks KWin to keep the notch on every virtual desktop and above other windows. | On KDE with several virtual desktops, the notch may stay on one desktop. |
| **`xdg-open`** (xdg-utils) | Opening links from the clipboard and About page, and the **Data folder** button. | Those buttons do nothing. |

Install everything (required + optional) for your distribution:

| Distribution | Command |
|---|---|
| <img src="https://cdn.simpleicons.org/ubuntu/E95420" width="16" height="16" alt="" valign="middle" /> **Ubuntu, Linux Mint, Pop!_OS, Zorin, elementary, Debian** | `sudo apt install pulseaudio-utils sound-theme-freedesktop xdg-utils xwayland fontconfig openssl icu-devtools libx11-6 libxext6 libxfixes3 libxrandr2 libxi6 libxcursor1` |
| <img src="https://cdn.simpleicons.org/fedora/51A2DA" width="16" height="16" alt="" valign="middle" /> **Fedora** (Workstation, KDE) | `sudo dnf install pulseaudio-utils sound-theme-freedesktop xdg-utils xorg-x11-server-Xwayland fontconfig openssl-libs libicu libX11 libXext libXfixes libXrandr libXi libXcursor` |
| <img src="https://cdn.simpleicons.org/archlinux/1793D1" width="16" height="16" alt="" valign="middle" /> **Arch, Manjaro, EndeavourOS, CachyOS** | `sudo pacman -S --needed libpulse sound-theme-freedesktop xdg-utils xorg-xwayland fontconfig openssl icu libx11 libxext libxfixes libxrandr libxi libxcursor` |
| <img src="https://cdn.simpleicons.org/opensuse/73BA25" width="16" height="16" alt="" valign="middle" /> **openSUSE** (Tumbleweed, Leap) | `sudo zypper install pulseaudio-utils sound-theme-freedesktop xdg-utils xwayland fontconfig openssl icu libX11-6 libXext6 libXfixes3 libXrandr2 libXi6 libXcursor1` |
| <img src="https://cdn.simpleicons.org/gentoo/9F92E8" width="16" height="16" alt="" valign="middle" /> **Gentoo** | `sudo emerge --ask --noreplace media-libs/libpulse x11-themes/sound-theme-freedesktop x11-misc/xdg-utils x11-base/xwayland media-libs/fontconfig dev-libs/openssl dev-libs/icu x11-libs/libX11 x11-libs/libXext x11-libs/libXfixes x11-libs/libXrandr x11-libs/libXi x11-libs/libXcursor` |

On a normal desktop only the first package (the audio tools) is usually missing, so this is enough:
`sudo apt install pulseaudio-utils`, `sudo dnf install pulseaudio-utils`, `sudo pacman -S --needed libpulse`,
`sudo zypper install pulseaudio-utils` or `sudo emerge --ask --noreplace media-libs/libpulse`. To check: `pactl info` should print your sound server.
(On Debian/Ubuntu, `icu-devtools` is just an easy way to pull in the right `libicuNN` version for your release.)

Notes for each desktop:

- **KDE Plasma** (any distribution): everything works out of the box: tray icon, on every virtual desktop,
  above other windows. This is where the Linux version was tested (Plasma 6, Wayland).
- **GNOME** (Ubuntu, Fedora Workstation, Debian): the tray icon needs the AppIndicator extension. Ubuntu
  ships it enabled. On Fedora run `sudo dnf install gnome-shell-extension-appindicator`, on Debian
  `sudo apt install gnome-shell-extension-appindicator`, on Arch
  `sudo pacman -S gnome-shell-extension-appindicator`, then log out and back in and turn it on in the
  **Extensions** app. Without it, open Easy Notch from the app menu or with `easy-notch --open settings`.
- **Cinnamon** (Linux Mint) and **XFCE** (4.16 or later): the tray icon shows in the panel's system tray.
- **Tiling compositors** (Sway, Hyprland, i3): add a rule to float the window whose class is `easy-notch`,
  or it gets tiled like a normal window.
- **Immutable systems** (Fedora Silverblue/Kinoite, Bazzite): `install.sh` only writes to your
  home folder, so it works as is. Install `pulseaudio-utils` with `rpm-ostree install` if `pactl` is missing.

## Pages

| | |
|---|---|
| **Clock** | Big time and date, plus a list of places (London, New York and Tokyo to start). Click a place to show its time big. |
| **Weather** | Current temperature, conditions, feels-like, today's high/low and wind, plus the next seven hours and the next six days together, each with rain chance. Click the place name to change it; it starts at your time-zone city. Click the C/F next to the temperature (or use Settings) to switch between °C and °F. The closed notch shows the temperature next to the time. |
| **Now Playing** | Artwork, title, seek bar with time remaining, shuffle, previous / play / next, repeat. Works with any app that reports to Windows (Spotify, browsers, Media Player…). |
| **Focus** | Pick minutes, then start. *Pomodoro* cycles focus and breaks; *Zen* is one session. Optional white, pink or brown noise, generated on the fly. |
| **Notes** | Note cards with search and pinning. Lines starting with `[ ]` become checkboxes you can tick right on the card. |
| **Clipboard** | Cards for text, links, images and files you copy, with search, pinning and a pause switch. Click to copy again; right-click to open a link, show a file, pin or delete. Skips anything apps mark as private (password managers). |
| **Notifications** | Recent system and desktop notifications captured locally on Windows (toast database) and Linux (D-Bus), without replacing your notification daemon. On Linux nothing is recorded for a page that's turned off. Search, click to copy, dismiss or clear. |
| **Messages** | Dedicated inbox that automatically filters chats from WhatsApp, Discord, Telegram, Signal, Slack, Teams, mail apps, Phone Link (Windows), KDE Connect (Linux) and browser web chats. No account or login needed. |
| **Volume Mixer** | Master knob (drag or scroll), a fader per app with its icon (click the icon to mute), speaker and mic mute, and the output device name. |
| **About** | Version, a link to the GitHub repo, and *Check for updates* (also checked automatically once a day; it only tells you and links to the release page, it never downloads anything). |

Settings open in their own window (gear buttons, the About page, or the tray icon): turn pages on/off and reorder them, add clock places (any city worldwide), start with Windows/Linux login, **Open on hover** (expand on hover and auto-close when your cursor leaves), tuck away over full-screen apps, hide when a window covers it (magnet), automatic update checks, and the look: six themes (Midnight, Graphite, Ocean, Forest, Rose, Light) plus a transparency slider for the notch background.

The notch stays out of the way: it's a tool window (not in Alt+Tab or the taskbar),
its transparent area passes clicks through, animations follow Windows' "Animation
effects" setting, and it auto-hides like a magnet: when the window you are using covers its spot
(a maximized window, or one dragged to the top) or is full screen, it shrinks to a thin line;
touch the top edge near it with the mouse and it pops back out, then tucks away again when you leave.
The tray icon has Open, Settings and Quit.

## Your data

Everything is stored only in `%LOCALAPPDATA%\EasyNotch` on Windows or `~/.local/share/easy-notch` on Linux (settings, notes, clipboard history)
and never leaves your PC. Network use is limited to:

- **Weather**: the chosen place's name (when searching) and coordinates go to
  [Open-Meteo](https://open-meteo.com) (free, no account or key), at most every 20 minutes.
  The last forecast is cached in `weather.json` for offline use.
- **Clock place search**: the typed city name goes to Open-Meteo's geocoding service.
- **Update check**: GitHub's public releases API for danny19862025/easy-notch, at most once a day.
- Album art and images that apps hand to Windows.

Easy Notch starts with Windows by default (set once on first launch; switch it off in
Settings and it stays off).

## Mixer notes

Per-app volume uses Windows Core Audio. Calls run on a background (MTA) thread because the
session objects don't answer from WPF's UI thread. Some Windows builds (seen on 26300) no longer
expose the usual per-app control (`ISimpleAudioVolume`); there Easy Notch uses the per-channel
control (`IChannelAudioVolume`), which has no mute switch, so muting saves the level and restores
it on unmute. On those builds a mute from Easy Notch shows in Windows' own mixer as volume 0.

Levels survive restarts: Windows remembers each app's volume (and the speaker and mic levels)
by itself, and Easy Notch keeps the levels of apps it muted in `mixer-muted.json`, so they still
show as muted after Easy Notch or Windows restarts and unmute back to where they were.

## Build and run (Windows)

Needs the .NET 10 SDK.

```powershell
dotnet run -c Release
```

Single self-contained `.exe` (runs without .NET installed):

```powershell
dotnet publish -c Release -o out
```

`EasyNotch.exe --open <clock|weather|media|focus|notes|clipboard|notifications|messages|mixer|settings>` starts with that page open.

## Linux details

The Linux version has the same pages, settings and look, built with [Avalonia](https://avaloniaui.net).
It runs through X11 or XWayland, so it works on Wayland desktops too. It was tested on KDE Plasma 6 (Wayland).
Since 0.2.4 it matches the Windows version: themes, transparency, page icons and magnet auto-hide.

See [Install → Linux](#linux) for setup on each distribution.

### What it uses

| | |
|---|---|
| **Now Playing** | MPRIS, the D-Bus interface Linux players share (Spotify, Firefox, Chrome, VLC, Elisa, mpv with mpv-mpris…). |
| **Volume Mixer** | `pactl`, for PulseAudio or PipeWire (`pipewire-pulse`). Per-app faders show each app's icon when its theme has a PNG. |
| **Focus noise** | Streamed to the sound server with `pacat` (or `pw-cat`). The end-of-phase chime is the freedesktop "complete" sound. |
| **Clipboard** | Notices copies through XWayland/X11. Skips anything password managers mark as secret (`x-kde-passwordManagerHint`, which KeePassXC and others set). |
| **Themes and transparency** | The same six themes and transparency slider as on Windows (Settings → *Look*), applied live. `--theme <id>` and `--transparency <0-0.7>` preview a look for one run without saving it. |
| **Magnet auto-hide and full-screen tuck** | Watches the active window through X11, so it works for every window on an X11 session and for X11/XWayland apps (most games) on Wayland. On Wayland, KDE and GNOME already show an active full-screen window above the notch. |
| **Tray icon** | StatusNotifierItem (KDE, and GNOME with the AppIndicator extension). |

Data lives in `~/.local/share/easy-notch` (same files as on Windows). Network use is the same as on Windows,
plus album art: when a player gives a web address for its artwork (Spotify does), Easy Notch downloads that image.
Weather units follow your system locale, as on Windows (`en_US` shows °F).

`easy-notch --open <clock|weather|media|focus|notes|clipboard|mixer|about|settings>` opens a page; if Easy Notch is
already running, the running copy opens it.

### Build

Needs the .NET 10 SDK.

```sh
dotnet run --project linux
linux/publish.sh            # artifacts/EasyNotch-linux-x64.tar.gz (self-contained, no .NET needed)
linux/publish.sh linux-arm64  # the same for 64-bit ARM (untested)
```

Notes, Weather and update checks share their code with the Windows app (`Services/`); the window,
pages and Linux services live in `linux/`.

## Tests

```sh
dotnet test tests                       # unit tests, plus notifications over a private D-Bus (Linux)
tests/linux-smoke.sh path/to/easy-notch  # starts the real app under Xvfb: pages, tray restarts, quitting
```

GitHub runs both on every push, and also builds the Windows app, opens every page and keeps screenshots.

## Not built yet

- **Claude Code status page**: would read session state written by Claude Code hooks.
- **Output device switching** and **per-monitor notches** (the notch lives on the main screen).
