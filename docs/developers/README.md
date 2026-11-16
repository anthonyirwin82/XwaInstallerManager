# Developer documentation

How the codebase is put together and how to work on it. Written for a developer who is new
to the project: start with *Getting started*, then *Architecture*, then read the page for
whatever you are touching.

## Pages

| Page | What it covers |
|---|---|
| [Getting started](getting-started.md) | Prerequisites, build, test, run, solution files, CI |
| [Project layout](project-layout.md) | The file-level map of both projects, and where to start reading |
| [Architecture](architecture.md) | The two projects, layering rules, the installer flow, where each responsibility lives, shared helpers (with Mermaid diagrams) |
| [Installer engine](installer-engine.md) | `MainCore` → `PackageInstaller` → command handlers, and the full `script.txt` command reference |
| [Package format and mod list](package-format.md) | The mod-list JSON schema, platform source selection, the three package kinds, folder naming, mod-list caching |
| [Wizard and UI](wizard-and-ui.md) | Wizard pages, `FolderSelection`, navigation, MVVM, dialog handling |
| [Platform abstractions](platform-abstractions.md) | `Platform/` and `IO/`: encodings, case-insensitive paths, executables, zip extraction, launching |
| [Updates](updates.md) | The self-update flow: version check, platform asset selection, apply and cleanup |
| [Testing](testing.md) | xUnit v3 + Avalonia.Headless, the rules, what is and is not covered |

## Suggested reading order

1. [Getting started](getting-started.md) — get it building and the tests passing.
2. [Architecture](architecture.md) — the shape of the codebase and the rules that keep it
   that way.
3. [Project layout](project-layout.md) — find the file you need.
4. The topic page for your area: [installer engine](installer-engine.md),
   [wizard/UI](wizard-and-ui.md), [package format](package-format.md),
   [updates](updates.md), or [platform abstractions](platform-abstractions.md).
5. [Testing](testing.md) before you write your first test.

## Diagrams

Architecture diagrams are written as [Mermaid](https://mermaid.js.org/) fenced code blocks
(```` ```mermaid ````). GitHub renders them inline in the browser, so they need no extra
tooling, image export or build step.
