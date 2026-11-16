# Overview

## Invariants

1. **Keep `ViewModel.cs` whole.** It is the `MainWindow` `DataContext`; splitting it breaks
   that binding.
2. **`XwaInstallerLibCore` never references `XwaInstallerManager`.**
3. **Only `MainCore` assigns `PackageArchive` / `PackagePath`.** Internal code takes
   `IPackageSource` as a parameter.
4. **Installer handlers never touch `MainCore` or a `Window`.** They take
   `(PackageInstallerContext, IInstallerLog)`.
5. **Per-OS behaviour lives in `Platform/`**, never in `switch (PlatformInfo.IsWindows)` in a
   window.
6. **No new `_encoding = GetEncoding(...)` blocks.** Use `Encodings.Latin1` /
   `Encodings.Windows1252`.
7. **Package content is read through `IPackageSource`**, never `File.OpenRead`.

## Before you change something

- Read `docs/developers/architecture.md`.
- Keep `dotnet build` at 0 warnings and `dotnet test` green.
- Mechanical moves and behaviour changes in separate commits; a behaviour change gets its
  own test.

## Where plans live

`tmp/` is throwaway: plans, reviews, task lists. It is never committed.
