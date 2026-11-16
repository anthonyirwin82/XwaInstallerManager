# Agent documentation

Durable reference an AI agent needs to work in this repository safely. No plans, task lists
or review findings — those belong in `tmp/` (throwaway) or `docs/agents/hotspots.md` (live
known issues).

## Pages

| Page | What it covers |
|---|---|
| [Overview](overview.md) | The invariants that must not be broken, and where plans live |
| [Conventions](conventions.md) | MVVM, nullable, encoding, paths, comments, exception handling |
| [Build and test](build-and-test.md) | Exact commands, expected output, CI matrix, internals visibility |
| [Hot spots](hotspots.md) | Known issues and the areas that need care |

## Start here

Read [Overview](overview.md) first — it lists the invariants, and anything that breaks one
is very likely a bug. Then [Build and test](build-and-test.md) so you know the exact
commands and the expected result. [Conventions](conventions.md) is the style the existing
code follows.

For how the projects fit together, see
[`../developers/architecture.md`](../developers/architecture.md).
