# Platform abstractions

Everything OS-specific lives in `XwaInstallerLibCore`, so the windows never branch on the
platform themselves.

| Namespace | Contains |
|---|---|
| `XwaInstallerLibCore.Platform` | `PlatformInfo`, `Encodings`, `EncodingSetup`, `ExecutableFiles`, `FileTransfer`, `ShellOpen`, `ShortcutHelpers`, `RegistryHelpers` |
| `XwaInstallerLibCore.IO` | `FileSystemSafe`, `ZipExtractor` |

## Per-OS behaviour at a glance

| Concern | Windows | Linux | macOS |
|---|---|---|---|
| Desktop path | `SpecialFolder.DesktopDirectory` | same, falls back to `$HOME` then to the app directory | same |
| Shortcuts | `.lnk` via ShellLink COM | `.desktop` file + menu entry | `.command` launcher script |
| Registry | `HKLM\SOFTWARE\LucasArts Entertainment Company LLC\X-Wing Alliance\v1.0` | returns `null` | returns `null` |
| Encodings | code pages via `EncodingSetup` | same | same |
| Execute bit | not applicable | set on install | set on install |

## Encodings

XWA data files are Windows-1252 / ISO-8859-1. .NET does not ship those code pages, so
`EncodingSetup.EnsureRegistered()` must run before any lookup — `Encodings` does it for
you:

```csharp
File.ReadAllLines(path, Encodings.Windows1252);
File.ReadAllText(path, Encodings.Latin1);
```

Both are static properties, so the provider is registered the first time either is touched.
Do not add a local `_encoding` + `GetEncoding` pair.

## Case-insensitive paths

Windows is case-insensitive; Linux and macOS are not. A GOG/Steam install stores
`XWINGALLIANCE.EXE` and `FLIGHTMODELS/SPACECRAFT0.LST`, while packages reference mixed case.
Renaming the user's game files is not an option, so paths are resolved instead:

- `XwaSettings.ResolvePathIgnoringCase` walks each path segment, preferring an exact match
  and falling back to a case-insensitive one. It returns null when the file does not exist.
- `XwaSettings.ResolveTargetIgnoringCase` does the same for a file or folder that may not
  exist yet, so new files go into `FLIGHTMODELS` instead of a second `FlightModels`.
- `PackageInstallerContext.GetXwaFilename` is the single choke point for every patch read,
  write and backup, and resolves through it — so patching works regardless of on-disk casing.
- `EnumerateFilesIgnoringCase` replaces exact-case globs when looking for `XWing95.exe`,
  `Tie95.exe` and `z_xvt__.exe`.

Never rename files to fit a package's casing.

## Windows program versions

`FileVersionInfo` finds no version in a native Windows program on Linux and macOS, so
`ExeVersion` reads it from the file's version resource there. The 2.02 check depends on it.

## Executables

`ExecutableFiles` gives `IsZip`, `IsStandaloneExecutable`, `HasExecutableExtension`,
`MakeExecutable` and `MakeTreeExecutable`. A file counts as a program if it has no extension
or a known script extension (`.sh`, `.command`). The execute bit is best effort: Windows has
no equivalent and some filesystems (FAT, most network shares) reject the change.

## Zip extraction

`ZipExtractor.Extract` is the single implementation, including the zip-slip guard. Options:
`StripSingleRoot`, `Overwrite`, `MakeExecutablesExecutable`. Do not call
`ZipFile.ExtractToDirectory` directly for package content.

## Filesystem cleanup

`FileSystemSafe` provides best-effort `TryDeleteFile`, `TryDeleteDirectory` and
`CopyFilePreservingTimes`. The delete helpers clear read-only attributes first, because
Windows refuses to delete a read-only file. They swallow failures — they are only for
cleanup paths where the caller has nothing useful to do with an error.

## Launching

`ShellOpen.Folder(path)` and `ShellOpen.Url(url)` do the per-platform launch
(`UseShellExecute` on Windows, `open` on macOS, `xdg-open` elsewhere). Do not write
`if (PlatformInfo.IsWindows) Process.Start(...)` in a window.

## Desktop shortcuts

`ShortcutHelpers.CreateDesktopShortcut` writes the shortcut the platform can launch
(`SettingsWindow` uses `.lnk` / `.desktop` / `.command` to detect that it already exists):

- **Linux** — a `.desktop` file to the desktop **and** to
  `~/.local/share/applications` (honouring `XDG_DATA_HOME`), so it also appears in the
  application menu. The launcher and target binary are made executable, and the file is
  marked trusted with `gio set metadata::trusted true` so GNOME/KDE will run it.
- **Windows** — a real `.lnk` via the ShellLink COM interface.
- **macOS** — a `.command` shell script on the desktop that `cd`s into the install folder and
  execs the target. It opens a Terminal window when launched and is not a real app bundle
  icon, so it is the least polished of the three, but it is created on request.

## Registry

`RegistryHelpers.ReadXwaInstallPath` reads the `Install Path` value from

```
HKLM\SOFTWARE\LucasArts Entertainment Company LLC\X-Wing Alliance\v1.0
```

opened through the **32-bit registry view** (`RegistryView.Registry32`, which is what appears
as `WOW6432Node` in 64-bit regedit). On Linux and macOS there is no registry, so it returns
`null` and the wizard falls back to the folder picker.
