# Updates

The manager updates itself in three steps. The flow lives in `Updater` plus two
`GlobalSettings` URLs; nothing here depends on the installer engine.

## 1. Version check

`GlobalSettings.XwaInstallerManagerUpdateUrl` points at a plain-text file on the default
branch:

```
https://github.com/anthonyirwin82/XwaInstallerManager/raw/main/version.txt
```

`version.txt` holds a single line (e.g. `1.0.0`) and is rewritten by the release workflow,
so it always matches the published build. If that version is newer than the running build,
the user is asked whether to update. The check runs on startup when
`ManagerSettings.CheckUpdatesOnStartup` is set, and always from the **Check updates** button.

## 2. Download

`GlobalSettings.XwaInstallerManagerSetupUrl` resolves to the release asset for the current
platform:

| Platform | Asset |
|---|---|
| Windows (x64) | `XwaInstallerManager-win-x64.zip` |
| Linux (x64) | `XwaInstallerManager-linux-x64.zip` |
| macOS (Apple Silicon) | `XwaInstallerManager-macos-arm64.zip` |
| macOS (Intel) | `XwaInstallerManager-macos-x64.zip` |

The asset name comes from `GlobalSettings.XwaInstallerManagerAssetName`, which branches on
`PlatformInfo.IsWindows` / `IsMacOS` and `RuntimeInformation.ProcessArchitecture`. The URL is
the `releases/latest/download/<asset>` path, so it always tracks the newest release.

## 3. Apply

`Updater` stages the archive and copies it over the install:

1. **Stage** — the zip is extracted to `<temp>/XwaInstallerManager-update`, after deleting
   any leftover from a previous attempt.
2. **Copy** — every file is copied over the install directory. A file that cannot be
   overwritten (the running executable is locked) is first renamed to `<name>.bak`, and the
   new copy is written in its place.
3. **Cleanup** — `<name>.bak` files are removed on the next start (`Updater.Cleanup`), so a
   locked executable is replaced across a restart rather than failing the update.
4. **Restart** — the app then restarts, and the staging folder is deleted.

### What an update never touches

- **`XwaInstallerManager.json`** (the user's settings) is skipped by the copy.
- The vanilla and mod directories are outside the install folder and are never part of the
  update.

### macOS

The update targets the `.app` bundle directory, so the bundle is updated in place rather than
unpacking a second copy.

## Testing the flow

The version comparison, asset-name selection and URL construction are covered by
`UpdateCheckTests`.
`Updater` itself touches the running executable and the install directory, so it is exercised
manually rather than in a unit test.
