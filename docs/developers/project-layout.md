# Project layout

```
XwaInstallerManager.slnx
├── src/
│   ├── XwaInstallerLibCore/
│   │   ├── MainCore.cs                 config + install orchestration
│   │   ├── PackageInstaller.cs         per-component install driver
│   │   ├── PackageInstallerContext.cs  target folder, backups, open patch files
│   │   ├── PackageSource.cs            IPackageSource (zip or folder)
│   │   ├── Installer/                  ArchiveReader, ScriptDispatcher, command handlers
│   │   ├── Controls/                   FolderSelection, WizardPageFactory, WizardNavigator,
│   │   │                               ComponentSelectionView, RtfText, WizardPage
│   │   ├── IO/                         FileSystemSafe, ZipExtractor
│   │   ├── Platform/                   PlatformInfo, Encodings, ExecutableFiles,
│   │   │                               FileTransfer, ShellOpen, ShortcutHelpers, RegistryHelpers
│   │   ├── WizardWindow.axaml(.cs)     install wizard
│   │   ├── ConsoleWindow.axaml(.cs)    install log / progress
│   │   ├── InstallerLog.cs             log model + IInstallerLog
│   │   └── XwaSettings.cs, XwaIniFile.cs, Patcher*.cs, Setup*.cs …
│   └── XwaInstallerManager/
│       ├── MainWindow / ViewModel      package list window
│       ├── XwaPackage.cs               one row: MVVM state + commands
│       ├── SettingsWindow.axaml(.cs)   settings UI
│       ├── Services/                   PackageDownloadService, PackageInstallService,
│       │                               PlainZipInstaller, StandaloneExecutableInstaller,
│       │                               PackageFileInspector, InstallDirectoryResolver,
│       │                               InnoExtractService, GogVanillaInstaller, IDialogs
│       ├── FolderHelpers, FolderPicker, HttpDownloadHelpers, WebClientHelpers
│       ├── Updater                 self-update (stage, copy over, .bak cleanup)
│       ├── XwaModVersions / XwaModSourceUrl   mod-list download, merge, cache
│       └── ProgressWindow, InputDialog, MessageDialog
└── tests/
    └── XwaInstallerManager.Tests/      xUnit v3 + Avalonia.Headless
```

## Read in this order

1. `MainCore.cs` — what happens when a package is installed
2. `Installer/ScriptDispatcher.cs` and one handler — how a script line becomes an action
3. `Controls/WizardPageFactory.cs` + `WizardNavigator.cs` — how the wizard pages are built
4. `Services/PackageInstallService.cs` — how the manager decides which strategy to use
5. `XwaModVersions.cs` — how the mod list is downloaded, merged and cached (see
   [Package format](package-format.md))
