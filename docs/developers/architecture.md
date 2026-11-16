# Architecture

Two source projects plus a test project. The separation is enforced by the project
references, not by convention alone.

```mermaid
graph TD
    Manager["XwaInstallerManager<br/>(Avalonia UI: mod list, settings, updater)"]
    Core["XwaInstallerLibCore<br/>(installer engine + wizard/console windows)"]
    Tests["XwaInstallerManager.Tests<br/>(xUnit v3 + Avalonia.Headless)"]

    Manager --> Core
    Tests --> Manager
    Tests --> Core
```

| Project | Owns |
|---|---|
| `src/XwaInstallerLibCore` | Installer engine (`MainCore`, `PackageInstaller`, `Installer/` handlers), the wizard and console windows, `Platform/` and `IO/` helpers. No manager code. |
| `src/XwaInstallerManager` | The manager app: package list, download/install services, settings, updater, dialogs. |
| `tests/XwaInstallerManager.Tests` | Everything above, driven through public (and internals-visible) APIs. |

## Layering rules

1. **`XwaInstallerLibCore` must not reference `XwaInstallerManager`.** `Platform/` and
   `IO/` must not reference either UI toolkit for anything but presentation-free helpers.
2. **Only `MainCore` assigns `MainCore.PackageArchive` / `PackagePath`.** Everything else
   takes an `IPackageSource` parameter. See
   [PackageSource](#package-content-goes-through-ipackagesource).
3. **Installer command handlers never touch `MainCore` or a `Window`.** They take
   `(PackageInstallerContext, IInstallerLog)` and nothing else.
4. **Per-OS behaviour lives in `Platform/`.** No `if (PlatformInfo.IsWindows)` inside a
   window.
5. **Do not hand-roll encodings.** Use `Encodings.Latin1` / `Encodings.Windows1252`.
6. **Package content is read through `IPackageSource`**, never `File.OpenRead`.

## Installer flow

```mermaid
flowchart LR
    Manager["XwaPackage.Install()"]
    InstallSvc["PackageInstallService"]
    Strategy{"What kind of package?"}
    Standalone["StandaloneExecutableInstaller"]
    PlainZip["PlainZipInstaller<br/>(ZipExtractor)"]
    Core["MainCore.Config() / Install()"]
    Wizard["WizardWindow"]
    Console["ConsoleWindow"]
    Installer["PackageInstaller"]
    Dispatch["ScriptDispatcher"]
    Handlers["Directory / TextFile / Ini / File / Shortcut handlers"]

    Manager --> InstallSvc
    InstallSvc --> Strategy
    Strategy -->|"bare executable"| Standalone
    Strategy -->|"plain zip"| PlainZip
    Strategy -->|"script.nsi + Package.json"| Core
    Core --> Wizard
    Core --> Console
    Console --> Installer
    Installer --> Dispatch
    Dispatch --> Handlers
```

## Package content goes through `IPackageSource`

A package is either a zip (`MainCore.PackageArchive`) or a folder of loose files
(`MainCore.PackagePath`). Everything that reads package content does so through
`IPackageSource`, so callers never need to know which backing is in use.

```mermaid
classDiagram
    class IPackageSource {
        +bool IsAvailable
        +bool Exists(relativePath)
        +Stream OpenRead(relativePath)
        +string ReadAllText(relativePath)
        +ZipArchive OpenZip(relativePath)
    }
    class PackageSource {
        +FromMainCore() IPackageSource
        +From(path, archive) IPackageSource
    }
    PackageSource ..> IPackageSource : creates
```

## Where each responsibility lives

The installer engine and the manager are each divided along their axes of change, so no
single file mixes unrelated concerns.

| Concern | Types |
|---|---|
| Install driver | `PackageInstaller` |
| Script commands | `Installer/ScriptDispatcher` + `DirectoryCommandHandler`, `TextFileCommandHandler`, `IniCommandHandler`, `FileCommandHandler`, `ShortcutCommandHandler` |
| Component archive reading | `Installer/ArchiveReader` |
| Wizard | `WizardWindow` + `Controls/WizardPageFactory`, `Controls/WizardNavigator`, `Controls/FolderSelection`, `Controls/ComponentSelectionView`, `Controls/RtfText` |
| Install reporting | `InstallerLog` (`IInstallerLog`), rendered by `ConsoleWindow` |
| Manager package row | `XwaPackage` (view-model state and commands) |
| Install strategies | `Services/PackageInstallService`, `Services/PlainZipInstaller`, `Services/StandaloneExecutableInstaller`, `Services/InstallDirectoryResolver` |
| Download and inspection | `Services/PackageDownloadService`, `Services/PackageFileInspector` |
| GOG extraction | `Services/InnoExtractService`, `Services/GogVanillaInstaller` |

## Shared helpers

Reusable building blocks, each the single implementation of its rule.

| Helper | Responsibility |
|---|---|
| `Platform/Encodings` | The Windows-1252 / ISO-8859-1 encodings, with the code-page provider registered |
| `Platform/ExecutableFiles` | Zip/binary detection, `HasExecutableExtension`, execute-bit setting |
| `Platform/ShellOpen` | Opening a folder or URL in the platform's handler |
| `IO/FileSystemSafe` | Best-effort delete, delete-directory, copy-preserving-times |
| `IO/ZipExtractor` | Zip extraction with the zip-slip guard, root stripping and executable marking |
| `PackageSource` | Reading entries from an archive or a loose folder |
| `InstallerLog` | The installer's progress log, independent of any window |
