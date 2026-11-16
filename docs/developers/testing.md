# Testing

xUnit v3 with `Avalonia.Headless`.

```bash
dotnet test XwaInstallerManager.slnx
```

## Rules

- `AssemblyInfo.cs` disables parallelization (shared singletons). Keep it disabled.
- Headless UI tests use `[AvaloniaFact]`.
- **Assert outside `Session.Dispatch`.** An exception thrown inside the dispatch is
  swallowed and the test passes. Capture state in locals, then assert.
- Prefer testing pure logic without a window: extract calculations into static helpers or
  service classes (that is what `Services/` and `Installer/` are for).
- `TestPaths.CreateTempDirectory()` / `TestPaths.TryDelete()` for filesystem tests.

## What is covered

| Suite | Covers |
|---|---|
| `InstallerEngineTests` | Setup requirements, ini parsing, folder detection, file transfer |
| `ArchiveAndEncodingTests` | Zip entry handling, `HugeMemoryStream`, `ZtFile` patcher, byte-size formatting |
| `InstallerCoreTests` | `InstallerLog`, `ScriptDispatcher` (unknown command, bad line, `…IfExist`), `ZipExtractor` (zip-slip, root stripping), `PackageSource` |
| `PlainZipTests`, `StandaloneExecutableTests` | Package-kind detection |
| `PackageModelTests`, `PackageListStabilityTests` | View-model behaviour |
| `CachedModListTests`, `ModSourceFailureTests`, `UpdateCheckTests` | Mod list loading and caching |
| `UiSmokeTests` | Windows construct, template and bind |

## What is not covered

- The `WizardWindow` page flow end-to-end (needs a package folder on disk).
- `PackageInstallService` branch selection against a real `MainCore` run.
- Anything that needs `innoextract` on the PATH.

New logic in those areas should land with a test. Services take `IDialogs` and, where they
touch the filesystem, a path, so most of it is testable with `TestPaths`.
