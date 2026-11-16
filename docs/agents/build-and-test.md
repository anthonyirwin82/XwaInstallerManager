# Build and test

```bash
dotnet restore XwaInstallerManager.slnx
dotnet build   XwaInstallerManager.slnx
dotnet test    XwaInstallerManager.slnx
dotnet run --project src/XwaInstallerManager/XwaInstallerManager.csproj
```

## Expected output

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

```
Passed! - Failed: 0, Passed: <n>, Skipped: 0, Total: <n>
```

The exact count grows as tests are added; the important part is `Failed: 0`.

## Strict build

`dotnet build XwaInstallerManager.slnx -warnaserror` must also pass. The repo treats
warnings as defects.

## CI matrix

`.github/workflows/release.yml`:

- tests run on **Linux only**
- builds `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64` (self-contained, single file)

A Windows-only compile error will not be caught by CI. Build locally on Windows when
touching `Platform/` Windows paths (registry, shortcuts, file version info).

## Internals

`XwaInstallerLibCore` exposes internals to the test project:

```xml
<InternalsVisibleTo Include="XwaInstallerManager.Tests" />
```

so `PackageInstaller`, `ScriptDispatcher` and friends can be tested directly.
