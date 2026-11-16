# Conventions

## MVVM

- `CommunityToolkit.Mvvm`: `[ObservableProperty]`, `[RelayCommand]`,
  `partial void On<Name>Changed(...)`. View models are `partial`.
- Dialogs go through `MessageService`. Services that need prompts take `IDialogs`.
- Nested `ObservableObject` members in `XwaInstallerLibCore` (e.g. `InstallerLog`) use the
  toolkit too; the library now references `CommunityToolkit.Mvvm`.

## Nullable

Nullable is enabled everywhere. Do not use `!` to silence a real possibility of null; fix
the flow instead. `!` is acceptable only where the compiler cannot see an invariant that is
documented at the call site.

## Encoding

`Encodings.Windows1252` for the text files the installer patches; `Encodings.Latin1` for
JSON/config. `EncodingSetup.EnsureRegistered()` runs inside `Encodings`; do not call it
yourself.

## Paths

Resolve case-insensitively with `XwaSettings.ResolvePathIgnoringCase` when reading game
files. Never rename files to match a package.

## Comments

- XML doc comments on public types that are not obvious.
- Comment *why*, not *what*, especially around best-effort cleanup and platform quirks
  (`// Unix file modes do not exist on Windows.`).
- Do not leave commented-out code.

## Exceptions

Unhandled exceptions surface through `App.axaml.cs`. Do not swallow exceptions except in
genuinely best-effort cleanup, and say so in a comment when you do
(`// Best effort.`).
