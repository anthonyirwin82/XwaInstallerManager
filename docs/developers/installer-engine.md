# Installer engine

`MainCore` is the entry point. It parses the command line, shows the wizard, then the
console window, and hands each selected component package to `PackageInstaller`.

```mermaid
sequenceDiagram
    participant X as XwaPackage (manager)
    participant MC as MainCore
    participant W as WizardWindow
    participant C as ConsoleWindow
    participant I as PackageInstaller
    participant D as ScriptDispatcher

    X->>MC: PackageArchive / PackagePath / PackageSuggestedInstallPath
    X->>MC: Config()
    MC->>W: ShowDialogSync()
    W-->>MC: SelectedPackageItems, folders
    W->>C: ShowSync()
    C->>I: new PackageInstaller(log, source, name, xwaDir, disableBackup)
    C->>I: InstallPackage("component.zip")
    I->>I: ArchiveReader.Read() -> script lines, .202 patches, files
    I->>I: InstallFiles()
    I->>D: Run(scriptLines)
    D->>D: dispatch table lookup per command
    C->>I: Close() (writes patched files)
```

## `PackageInstaller`

Holds only the orchestration: read the component, copy new files, then run the script.
Everything else lives in `Installer/`:

| Type | Responsibility |
|---|---|
| `ArchiveReader` | Opens a component zip once, sorts entries into script lines / `.202` patches / files to install, and answers "is this file already identical?" |
| `ScriptDispatcher` | Owns the command → handler table. Validates argument counts, adds line context to errors, and logs unknown commands instead of dropping them silently. |
| `DirectoryCommandHandler` | `CreateDirectory`, `RenameDirectory`, `ReplaceDirectory`, `CopyDirectory`, `DeleteDirectory` |
| `TextFileCommandHandler` | `AppendLine`, `InsertLine`, `ReplaceLine`, `RemoveLineText`, `DeleteLine` and their `…IfExist` twins |
| `IniCommandHandler` | `SetConfigLine`, `SetConfigSectionLine`, `ClearSection`, `CopySection`, `AddSectionLine`, `RemoveSectionLinesBeginningWith` |
| `FileCommandHandler` | `ApplyPatch`, `RenameFile`, `CopyFile`, `DeleteFile`, `CopyFilesWithExtension`, `MoveFilesWithExtension`, `DeleteFilesWithExtension` |
| `ShortcutCommandHandler` | `CreateDesktopShortcut` |

The five `…IfExist` commands share one guard implementation
(`TextFileCommand.Run`); the base form is the same call with `ifExist: false`.

## `script.txt` commands

| Command | Arguments | Notes |
|---|---|---|
| `CreateDirectory` | path | |
| `RenameDirectory` | from, to | only if `from` exists |
| `ReplaceDirectory` | from, to | deletes `to` first |
| `CopyDirectory` | from, to | backs up `to` |
| `DeleteDirectory` | path | backs up first |
| `ApplyPatch` | patchKey, target | patch comes from a top-level `.202` entry |
| `AppendLine` / `AppendLineIfExist` | file, line | |
| `InsertLine` / `InsertLineIfExist` | file, index, line | index is culture-invariant |
| `ReplaceLine` / `ReplaceLineIfExist` | file, index, line | |
| `RemoveLineText` / `RemoveLineTextIfExist` | file, text | |
| `DeleteLine` / `DeleteLineIfExist` | file, index | |
| `SetConfigLine` | file, key, value | `[global]` line |
| `SetConfigSectionLine` | file, section, key, value | creates section |
| `ClearSection` | file, section | |
| `CopySection` | fromSection, file, toSection | |
| `AddSectionLine` | file, section, line | |
| `RemoveSectionLinesBeginningWith` | file, section, prefix | |
| `RenameFile` | from, to | |
| `CopyFile` | from, to | preserves timestamps |
| `DeleteFile` | path | backs up first |
| `CopyFilesWithExtension` | fromDir, toDir, ext | top directory only |
| `MoveFilesWithExtension` | fromDir, toDir, ext | |
| `DeleteFilesWithExtension` | dir, ext | |
| `CreateDesktopShortcut` | name, target, args, icon | only when the user opted in |

Lines starting with `;`, `#` or `//` are comments. An unknown command is logged with its
line number and skipped.

## Path safety

Every path a package supplies goes through `PackageInstallerContext.GetXwaFilename`, which
expands environment variables and then calls `PathGuard.EnsureInside`. A path that ends up
outside the game folder stops the install with an error naming it. Shortcut names must not
contain a path, and shortcut targets must be inside the game folder.

Symlinks already in the game folder are followed.

## Backups

`PackageInstallerContext` snapshots every file it is about to modify into
`<xwa>/Backup/<timestamp>_<package>/` unless the package disables backups. Files are only
backed up once per install and only when older than the install start time.
