# Package format and mod list

A downloadable entry in the manager is described by a **mod list JSON** document. This page
covers that schema, how a package is chosen for the current platform, and what the manager
does with each kind of download.

## Where the mod list comes from

- A built-in list (`GlobalSettings.XwaInstallerPackagesUrl`).
- Extra pack URLs from `GlobalSettings.AdditionalModPackUrls`.
- User URLs from **Settings → Additional mod sources** (`ManagerSettings.AdditionalModSources`).

They are merged in that order and de-duplicated by `ModId`, so a mod that appears in two
sources keeps the first one. See [Mod list caching](#mod-list-caching) for how that merge
is served from disk.

## Schema

### Document

```json
{ "ModPacks": ["https://example.com/extra-mods.json"], "Mods": [ /* ... */ ] }
```

`ModPacks` lists further documents to merge (recursively, one level of following).
`FailedSources` is populated at runtime and never read from JSON.

### Mod

| Field | Required | Notes |
|---|---|---|
| `ModId` | yes | Unique identifier. Two mods with the same `ModId` are merged; different `ModId`s stay separate rows even if they share a URL. |
| `BaseKey` | no | Grouping key for related mods. |
| `Name` | yes | Shown in the **Name** column. |
| `ShortName` | no | Short label. |
| `Company` | no | Author / publisher. |
| `Url` | no | Website, opened by the mod's web button. |
| `Versions` | yes | One or more versions. |

### Version

| Field | Required | Notes |
|---|---|---|
| `Version` | yes | Shown in the **Version** column. |
| `InstallerFileName` | yes | File name. Appended to a **directory** source URL; for a **direct file** URL it only names the local download. |
| `InstallerFileSHA256` | no | Checked before installing; a mismatch stops the install. Also enables the **Check hash** button. There is one hash per version, so leave it empty when platforms download different files. |
| `Date` | yes | `yyyy-MM-dd HH:mm 'UTC'`, e.g. `2026-11-09 00:00 UTC`. |
| `ChangeLog` | no | URL opened by the changelog button. |
| `Sources` | yes | One or more download locations. |
| `IsBaseVersion` | no | Marks the base install of a mod. |
| `IsPlainZip` | no | Extract the download as a normal zip instead of running the installer. |
| `PrerequisiteModId` / `PrerequisiteVersion` | no | Shown in the **Prerequisite** column; empty means `XWA`. |

### Source

| Field | Required | Notes |
|---|---|---|
| `SourceName` | no | Label only. |
| `Url` | yes | A directory (ends in `/`) or a direct file URL. |
| `Platform` | no | `linux`, `windows`, `mac` (also `win`, `macos`, `osx`). Empty = platform-independent. |

## Choosing the source for the current platform

`XwaModVersion.Source` picks the first source whose `Platform` matches, falling back to the
first source with no `Platform`:

```csharp
XwaModSourceUrl? platformSpecific = Sources.FirstOrDefault(
    s => !string.IsNullOrEmpty(s.Platform) && s.MatchesCurrentPlatform());

return platformSpecific ?? Sources.FirstOrDefault(s => string.IsNullOrEmpty(s.Platform));
```

`XwaModSourceUrl.MatchesCurrentPlatform` accepts `windows`/`win`, `linux`, and
`mac`/`macos`/`osx`. **An unrecognised `Platform` value matches every OS**, so a typo silently
becomes a platform-independent source.

The download URL is then built in `ViewModel`:

```csharp
string downloadUrl = url.EndsWith('/') || url.EndsWith('\\') ? url + installerFileName : url;
```

So a GitHub release asset URL is used as-is, and a plain directory needs a trailing slash.

## The three package kinds

| Format | Detection | Install path |
|---|---|---|
| **Mod package** | zip containing `script.nsi` **and** `Package.json` | Full wizard flow through `MainCore` → `PackageInstaller` |
| **Plain zip** | `IsPlainZip: true` and a zip | `ZipExtractor` into `<mod directory>/<BaseName>/` |
| **Standalone executable** | any non-zip file | Copied into `<mod directory>/<BaseName>/`, made executable on Linux/macOS |

`PackageFileInspector` answers the detection questions (`IsZipArchive`,
`IsStandaloneExecutable`, `HasInstallerScript`). `PackageInstallService` branches on them in
that order — see [Architecture](architecture.md#installer-flow).

`IsPlainZip` is ignored when the archive contains `script.nsi` and `Package.json`: a real mod
package always runs the wizard.

## Folder naming

- `PackageBaseName` is the file name up to the first `_`, without extension:
  `MyTool_Full_1.0.0.zip` → `MyTool`. Plain zips and standalone executables install into
  `<mod directory>/MyTool/`.
- The full/update/add-on classification comes from the file name, not JSON:
  `_Full_` → full package, `_Upd` → update, `_AddOn` → add-on; anything else is a patch.
- For standalone executables, the trailing `-os-arch` suffix is stripped
  (`xwa-pilot-linux-amd64` → `xwa-pilot`). Recognised OS tokens: `windows`, `win`, `linux`,
  `macos`, `mac`, `osx`, `darwin`, `freebsd`; arch tokens: `amd64`, `x86_64`, `x64`,
  `arm64`, `aarch64`, `arm`, `x86`, `i386`, `i686`, `386`, `riscv64`.

## Mod list caching

The list is fetched but never waited on at startup (`XwaModVersions`):

- **Cached first** — `LoadFromCache()` renders the list from disk before any network call.
- **Conditional requests** — the body is stored with its `ETag`/`Last-Modified` in a
  `<cache>.meta` sidecar, so an unchanged document returns `304` and is served from disk.
- **Per-URL cache keys** — `GetCachePath` prefixes the file name with a 12-hex-character
  SHA-256 of the URL, because different hosts commonly serve the same file name
  (`app-versions.json`) and a shared cache file would let them overwrite each other.
- **Merge order** — built-in packs, then `AdditionalModPackUrls`, then user sources, all
  de-duplicated by `ModId`.

## Validating a mod list

Add the URL under **Settings → Additional mod sources** and press **Check updates**. A source
that cannot be loaded is reported in `FailedSources` (shown in a dialog naming the URL and the
reason: download failure, invalid JSON, or no mods). The cache path never records a failure,
so a transient error does not evict a good cached copy.
