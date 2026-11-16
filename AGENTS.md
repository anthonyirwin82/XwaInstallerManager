# AGENTS.md

Guidance for AI agents working in this repository. Keep this file short; put detail in
`docs/agents/` (durable reference) or `tmp/` (plans and tasks).

## Project

Cross-platform **X-Wing Alliance Installer Manager**, ported from a Windows-only WPF app to
**Avalonia 12** on **.NET 10**. Two source projects plus a test project:

```
src/XwaInstallerLibCore/    installer engine + wizard/console windows (Avalonia, no manager code)
src/XwaInstallerManager/    the manager app (mod list, download, settings, updater)
tests/XwaInstallerManager.Tests/   xUnit v3 + Avalonia.Headless
```

`XwaInstallerLibCore` must **never** reference `XwaInstallerManager`. Per-OS behaviour lives in
`XwaInstallerLibCore/Platform/` and must not be inlined as `if (PlatformInfo.IsWindows)` inside a window.

## Build, test, run

```bash
dotnet build XwaInstallerManager.slnx
dotnet test  XwaInstallerManager.slnx      # must stay green (0 failed)
dotnet run --project src/XwaInstallerManager/XwaInstallerManager.csproj
```

Targets and shared settings come from `Directory.Build.props` (`net10.0`, nullable on, implicit
usings on, `AvaloniaVersion`). The release workflow (`.github/workflows/release.yml`) runs tests on
Linux only and builds win-x64, linux-x64, osx-arm64 and osx-x64. Version lives in `Directory.Build.props`
plus `version.txt` (served in the update check).

## Required skill

**Use the `avalonia-ui` skill** for any UI work (AXAML, bindings, controls, dialogs, MVVM,
headless tests, performance). Load it before designing or changing a view:

```
skill: avalonia-ui
```

It encodes Avalonia 12 specifics that differ from WPF and from Avalonia 11 — `IStorageProvider`
instead of `OpenFileDialog`, `TextBox.PlaceholderText` instead of `Watermark`, `WindowDecorations`
instead of `SystemDecorations`, compiled bindings by default, CommunityToolkit source generators, and
the headless-testing rules below. Do not guess at these APIs from memory; check the skill or
<https://docs.avaloniaui.net/docs/avalonia12-breaking-changes>.

## Directories

| Path | Purpose |
|---|---|
| `docs/` | Permanent documentation, split by audience — see `docs/README.md`. |
| `docs/agents/` | Durable reference an agent needs: architecture invariants, conventions, exact build/test commands. **No plans, task lists or review findings.** |
| `docs/developers/` | For humans: architecture, installer engine, package format, platform abstractions, testing. |
| `docs/users/` | For end users: installation, usage, settings, troubleshooting. |
| `tmp/` | **Throwaway.** Agent plans, refactoring notes, task lists, design specs and developer prompts. Deleted when the work is finished. See `tmp/README.md`. |

Rule of thumb: if it would be stale within a month, it belongs in `tmp/`; if a new agent would
need it to work safely tomorrow, it belongs in `docs/agents/`. `AGENTS.md` itself stays short and
points at both.

## Documentation map

`docs/` is organised by audience (see `docs/README.md`). Start here:

| Need | Read |
|---|---|
| Build / test / run, CI | `docs/developers/getting-started.md`, `docs/agents/build-and-test.md` |
| Layering rules and invariants | `docs/developers/architecture.md`, `docs/agents/overview.md` |
| Installer engine and `script.txt` | `docs/developers/installer-engine.md` |
| Wizard / MVVM | `docs/developers/wizard-and-ui.md` |
| `Platform/` and `IO/` | `docs/developers/platform-abstractions.md` |
| Test conventions | `docs/developers/testing.md` |
| Known issues | `docs/agents/hotspots.md` |

Diagrams in the docs use Mermaid fenced blocks, which GitHub renders in the browser.

## Code conventions already in the codebase

- **MVVM** via `CommunityToolkit.Mvvm` — `[ObservableProperty]`, `[RelayCommand]`,
  `partial void On<Name>Changed(...)` hooks. View-models are `partial`.
- **Dialogs** go through `MessageService` (`ShowError`/`ShowInformation`/`ShowWarning`/`ShowYesNo`),
  never `MessageBox` (there is no WPF here).
- **Encoding**: XWA data files are Windows-1252 / ISO-8859-1. `EncodingSetup.EnsureRegistered()`
  must have run before any code-page lookup.
- **Paths**: resolve case-insensitively (`XwaSettings.ResolvePathIgnoringCase`) because game folders
  ship `XWINGALLIANCE.EXE` while packages reference mixed case. Never rename files to fit.
- **Package content** is read through the package abstraction (zip entry *or* loose file), not
  `File.OpenRead`, so packages work both as an archive and as a folder.
- Unhandled exceptions surface through `App.axaml.cs`; do not swallow exceptions silently except in
  genuinely best-effort cleanup, and say so in a comment when you do.

## Testing

- xUnit v3 with `AssemblyInfo.cs` disabling parallelization (shared singletons). Keep it disabled.
- Headless UI tests use `[AvaloniaFact]`. **Assertions must run outside `Session.Dispatch`** — an
  exception inside the dispatch is swallowed and the test passes. Capture state in locals and assert
  afterwards.
- Prefer testing pure logic without a window; extract calculations into static helpers so they are
  unit-testable.
- `TestPaths.CreateTempDirectory()` / `TryDelete()` for filesystem tests.

## Refactor status

The structural refactor is **complete**. Largest files now:

| File | Lines | Notes |
|---|---:|---|
| `XwaInstallerLibCore/WizardWindow.axaml.cs` | ~630 | Pages in `Controls/WizardPageFactory`, navigation in `WizardNavigator`, folders in `FolderSelection`. |
| `XwaInstallerManager/XwaPackage.cs` | ~460 | View model only; download/install/inspect/resolve in `Services/`. |
| `XwaInstallerLibCore/Installer/*` | ≤230 | `PackageInstaller` is ~150 lines; commands are handler classes behind `ScriptDispatcher`. |
| `XwaInstallerManager/SettingsWindow.axaml.cs` | ~350 | GOG/innoextract pipeline in `Services/InnoExtractService` + `GogVanillaInstaller`. |
| `XwaInstallerLibCore/ConsoleWindow.axaml.cs` | ~390 | Log model is `InstallerLog` (`IInstallerLog`). |
| `XwaInstallerLibCore/SetupRequirementExtensions.cs` | ~110 | One predicate table. |

Known remaining issues are tracked in `docs/agents/hotspots.md`. Ground rules:

1. **Do not split `ViewModel.cs`.**
2. Behaviour changes are separate commits with their own tests.
3. Only `MainCore` assigns `PackageArchive` / `PackagePath`; take `IPackageSource` instead.
4. Update `docs/developers/` in the same change as the structural move it describes.

Never commit anything from `tmp/`.
