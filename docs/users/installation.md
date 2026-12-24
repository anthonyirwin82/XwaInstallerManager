# Installation

## Download

Grab the release asset for your platform from the
[releases page](https://github.com/anthonyirwin82/XwaInstallerManager/releases):

| Platform | Asset |
|---|---|
| Windows (x64) | `XwaInstallerManager-win-x64.zip` |
| Linux (x64) | `XwaInstallerManager-linux-x64.zip` |
| macOS (Apple Silicon) | `XwaInstallerManager-macos-arm64.zip` |
| macOS (Intel) | `XwaInstallerManager-macos-x64.zip` |

The builds are self-contained: no .NET install is needed.

**Linux / macOS** — the archive contains a plain executable. Unpack it somewhere writable
(for example `~/Applications`) and make it executable:

```bash
chmod +x XwaInstallerManager
```

The manager stores its settings (`XwaInstallerManager.json`) next to the executable, so put
it in a folder you own and can write to, not a read-only location.

**macOS** — if Gatekeeper refuses to launch the app because it was downloaded from the
internet, allow it once under **System Settings → Privacy & Security**, or clear the
quarantine attribute:

```bash
xattr -d com.apple.quarantine XwaInstallerManager
```

**Windows** — unzip and run `XwaInstallerManager.exe`. There is nothing to install.

## innoextract (optional)

The app can extract your game files straight from a GOG installer, but it needs
**innoextract** to do it. Install it once and make sure it is on your `PATH`; the manager
finds it automatically. If you already have an installed copy of X-Wing Alliance you can
skip this — point Settings at that folder instead.

### Linux

**Debian / Ubuntu / Mint**

```bash
sudo apt update
sudo apt install innoextract
```

**Fedora**

```bash
sudo dnf install innoextract
```

**Fedora Atomic / Universal Blue** (the system image is read-only, so use Homebrew where it is available)

```bash
brew install innoextract
```

**Arch Linux / Manjaro**

```bash
sudo pacman -S innoextract
```

**Other distributions** — use the package name `innoextract` if it exists, otherwise take a
static build from [constexpr.org/innoextract](https://constexpr.org/innoextract/) and put
the binary somewhere on your `PATH` (e.g. `~/.local/bin`).

### macOS

Using [Homebrew](https://brew.sh/):

```bash
brew install innoextract
```

If you do not use Homebrew, take a build from
[constexpr.org/innoextract](https://constexpr.org/innoextract/) and place the binary on your
`PATH`.

### Windows

Using [Scoop](https://scoop.sh/):

```powershell
scoop install innoextract
```

Or download the Windows build from
[constexpr.org/innoextract](https://constexpr.org/innoextract/), extract it, and add the
folder that contains `innoextract.exe` to your `PATH`.

### Checking it worked

```bash
innoextract --version
```

If that prints a version number, you're ready — the app will find it automatically.

> **Note:** on Windows, a `PATH` change is only picked up by processes started afterwards.
> If you added innoextract to `PATH` while the manager was running, restart the manager.

## First run

1. Open the manager.
2. Open **Settings**.
3. Pick a **vanilla directory** — a fresh, unmodified X-Wing Alliance install.
4. Pick a **mod directory** — where mod installs are created.
5. Save. The mod list loads.

If you only have a GOG installer, use **Extract X-Wing Alliance** in Settings instead of
pointing at an existing folder. That is what innoextract is for: it unpacks the GOG
installer into `<mod directory>/xwa-original` and sets that as your vanilla directory.

Next: [Using the manager](using-the-manager.md).
