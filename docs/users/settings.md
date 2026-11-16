# Settings

Open **Settings** from the toolbar.

| Setting | Meaning |
|---|---|
| **Vanilla directory** | A clean, unmodified X-Wing Alliance install. Full mods are copied from here. Must pass the XWA folder check. |
| **Mod directory** | Where every mod install is created. Must **not** contain X-Wing Alliance itself, and must not be inside the vanilla directory. |
| **Check for updates on startup** | Cheks GitHub for a newer manager version when the app opens. |
| **Additional mod sources** | Extra JSON URLs merged into the mod list after the built-in sources. Must be `http`/`https`. |
| **Extract X-Wing Alliance** | Extracts a GOG installer with innoextract into `<mod directory>/xwa-original` and sets it as the vanilla directory. Needs innoextract on `PATH`. |
| **Create desktop icon** | Adds a shortcut for the manager (hidden on macOS). |

## Folder rules

- The vanilla directory must contain `XWingAlliance.exe`, `Strings.txt`,
  `FlightModels/Spacecraft0.lst` and the other marker files, at version 2.02.
- The mod directory must not be the vanilla directory or inside it.
- Windows is case-insensitive; Linux and macOS are not. The manager resolves paths
  case-insensitively so a GOG/Steam install with `XWINGALLIANCE.EXE` still validates.

## Where settings are stored

`XwaInstallerManager.json` next to the executable, in the manager directory.
