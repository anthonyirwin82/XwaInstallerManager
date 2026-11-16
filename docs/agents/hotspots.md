# Hot spots

Known issues and the places most likely to need care. Each is framed as the current
behaviour and what a fix would change.

| Area | Current behaviour | Type |
|---|---|---|
| `WizardWindow` | Destination validation runs a modal yes/no dialog (the Steam prompt) from a property setter, so it fires on `LostFocus` and on programmatic defaults. Moving it to an explicit `ValidateDestinationFolder()` called from Next/`LostFocus` would change *when* the prompt appears. | behaviour change |
| `WizardWindow` | `InitWizardCurrentDirectory` calls `ShowPage` during init, then `WizardWindow_Opened` calls `ShowPage(0)` afterwards, which overrides it. `SkipReadmePage` is effectively ignored. | behaviour change |
| `XwaPackage` | `CheckValidPackage` caches only on `PackagePath`. A null→non-null `ModVersion` (plain-zip flag) does not invalidate it, so the cache can hold `false` for a valid plain zip. Fixing needs a regression test first. | behaviour change |
| `XwaPackage` | `FolderHelpers.CopyFolderDialog(..., action => action())` invokes the dispatcher parameter as pass-through, so the copy reports progress on the calling thread. | behaviour change |
| Build | Compiled bindings are enabled in `Directory.Build.props` and disabled in the manager project. Turning them on surfaces binding typos as build errors; it is its own change with its own fallout fixes. | build |

## Editing these areas

Each item changes behaviour: when the user is prompted, or what the app reports. Land each
with its own test and in its own commit.
