# Getting started

## Prerequisites

- .NET 10 SDK
- Optional: [innoextract](https://constexpr.org/innoextract/) on `PATH` (GOG installer extraction)

## Build, test, run

```bash
dotnet restore XwaInstallerManager.slnx
dotnet build   XwaInstallerManager.slnx
dotnet test    XwaInstallerManager.slnx
dotnet run --project src/XwaInstallerManager/XwaInstallerManager.csproj
```

Builds and tests must stay clean (`0 warnings, 0 errors`) and all tests green.

## Solution and shared settings

- `XwaInstallerManager.slnx` — the solution (`.slnx`, XML form)
- `Directory.Build.props` — `net10.0`, nullable on, implicit usings on, `AvaloniaVersion`,
  version number
- `version.txt` — the version served to the update check

## CI

`.github/workflows/release.yml` runs the tests on **Linux only**, then builds
`win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. A Windows-only regression will only be
caught by building locally on Windows.

## Where to go next

- [Architecture](architecture.md)
- [Installer engine](installer-engine.md)
- [Testing](testing.md)
