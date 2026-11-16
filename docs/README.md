# Documentation

Three audiences, three folders. Each folder has its own `README.md` overview that links to
its pages.

| Folder | Audience | What belongs there |
|---|---|---|
| [`developers/`](developers/README.md) | Humans new to the codebase | How to build and run, architecture, the installer engine, the wizard, platform abstractions, testing. |
| [`users/`](users/README.md) | People using the app | Installing, the manager window, settings, troubleshooting. |
| [`agents/`](agents/README.md) | AI agents | Durable reference needed to work safely: invariants, conventions, exact commands, known issues. No plans or task lists. |

## Pages

### Developers

- [Getting started](developers/getting-started.md) — build, test, run, CI
- [Project layout](developers/project-layout.md) — file-level map, where to start reading
- [Architecture](developers/architecture.md) — the two projects, layering rules, diagrams
- [Installer engine](developers/installer-engine.md) — `MainCore` → `PackageInstaller` → handlers
- [Package format and mod list](developers/package-format.md) — mod-list JSON schema, platform sources, caching
- [Updates](developers/updates.md) — version check, asset selection, apply and cleanup
- [Wizard and UI](developers/wizard-and-ui.md) — wizard pages, folder selection, MVVM
- [Platform abstractions](developers/platform-abstractions.md) — `Platform/`, `IO/`, encodings, case-insensitive paths
- [Testing](developers/testing.md) — xUnit v3 + Avalonia.Headless

### Users

- [Installation](users/installation.md)
- [Using the manager](users/using-the-manager.md)
- [Settings](users/settings.md)
- [Troubleshooting](users/troubleshooting.md)

### Agents

- [Overview](agents/overview.md) — invariants
- [Conventions](agents/conventions.md)
- [Build and test](agents/build-and-test.md)
- [Hot spots](agents/hotspots.md)

## Diagrams

Architecture and flow diagrams are written as [Mermaid](https://mermaid.js.org/) fenced
blocks (```` ```mermaid ````). GitHub renders them inline in the browser, so they need no
extra tooling, image export or build step.
