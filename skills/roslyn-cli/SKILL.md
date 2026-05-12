---
name: roslyn-cli
description: Use roslyn-cli for fast, accurate C# code analysis instead of grep. Triggers when working with C# / .NET code and you need to list symbols, trace method call graphs, find symbol references, or inspect class hierarchies. Use whenever the question is "what's in this C# file", "what does this method call", "where is this used", "what derives from this", or "what does this class inherit". Prefer roslyn-cli over regex/grep for any C# structural question — it is syntax-aware, returns structured JSON, and uses ~90% fewer tokens.
---

# roslyn-cli

A Roslyn-powered CLI that answers C# structural questions with JSON. Use it instead of grep/regex for any task that asks "what symbols exist", "what calls what", "where is X used", or "what inherits from what".

## When to reach for it

| Question | Command |
|---|---|
| What classes/methods/properties does this file (or folder) contain? | `symbols` |
| What does this method call? | `calls` |
| Where is this type / member used? | `refs` |
| What does this class inherit / implement / who derives from it? | `hierarchy` |

If the task is *textual* (find a string literal, a comment, a config value), use `grep` instead. roslyn-cli is for *code structure*.

## Installation check

Before invoking, verify the binary is on PATH:

```bash
where roslyn-cli      # Windows
which roslyn-cli      # macOS / Linux
```

If missing, install per the repo's README, or fall back to grep with this pattern for a rough symbol list:
`(class|interface|enum|record|void|Task|public|private|protected)\s+\w+\s*[\({]`

## Commands

All commands print **camelCase JSON** to stdout. Nulls are omitted, output is indented.

### `symbols <path>`
Lists every type and its members (line numbers + signatures) for a file or directory.

```bash
roslyn-cli symbols src/Services/OrderService.cs
roslyn-cli symbols src/
```

Output shape:
```json
[
  {
    "kind": "class",
    "name": "OrderService",
    "line": 12,
    "file": "...\\OrderService.cs",
    "members": [
      { "kind": "method", "name": "PlaceOrder", "line": 24, "signature": "public Task<Result> PlaceOrder(Order o)" }
    ]
  }
]
```

**Use this first** when entering an unfamiliar C# file — it's cheaper than reading the whole file just to find definitions.

### `calls <method> <file> [--type <type>] [--solution <sln>]`
Returns the call graph for a single method.

```bash
roslyn-cli calls PlaceOrder src/Services/OrderService.cs --type OrderService
roslyn-cli calls PlaceOrder src/Services/OrderService.cs --solution MyApp.sln
```

- `--type` disambiguates overloads or duplicate method names.
- `--solution` switches to semantic mode (resolves symbols across the whole solution; slower but accurate).

Output shape:
```json
{
  "method": "PlaceOrder",
  "file": "...\\OrderService.cs",
  "calls": [
    { "name": "ValidateOrder", "line": 28, "containingType": "OrderService" },
    { "name": "_repo.SaveAsync", "line": 34, "containingType": null }
  ]
}
```

### `refs <symbol> <path> [--solution <sln>]`
Finds usages of a symbol across a directory (or, with `--solution`, the whole solution).

```bash
roslyn-cli refs OrderService src/
roslyn-cli refs OrderService src/ --solution MyApp.sln
```

Default mode is an identifier scan (may match unrelated identifiers with the same name). `--solution` uses semantic resolution and is more precise.

### `hierarchy <type> <path> [--solution <sln>]`
Bases, interfaces, and derived types for a class/interface/record.

```bash
roslyn-cli hierarchy IOrderRepo src/
roslyn-cli hierarchy IOrderRepo src/ --solution MyApp.sln
```

Derived types are **only** returned with `--solution` (they require semantic resolution).

## Syntax vs. semantic mode — when to pass `--solution`

| Need | Mode |
|---|---|
| Quick listing, single file, no overloads | Syntax (default) |
| Resolve overloads / disambiguate symbols | Semantic (`--solution`) |
| Find derived types | Semantic (required) |
| Cross-file accurate references | Semantic |
| Solution doesn't build | Syntax only — semantic will fail |

Semantic mode loads MSBuild and the full solution graph. It's slower (seconds to tens of seconds on first call) and requires the solution to be in a compilable state.

## Known limitations — don't waste calls on these

- **VB.NET / F#** — C# only.
- **Reflection / `dynamic` / delegate-stored-as-variable calls** — not traceable statically.
- **Source generators** — sees emitted output, not generator logic.
- **XAML, .csproj XML, JSON config** — not C# code; use grep.
- **String literals, comments, log messages** — use grep.
- **Huge monorepos (100k+ LOC)** — semantic mode may OOM/timeout; analyze a sub-tree instead.

## Recommended workflow for agents

1. **Orient**: `roslyn-cli symbols <file-or-dir>` to map the structure cheaply.
2. **Drill down**: pick the method/type of interest, then run `calls`, `refs`, or `hierarchy`.
3. **Read code last**: only `Read` the specific line ranges the JSON points to — don't read whole files just to find definitions.
4. **Escalate to `--solution`** only when syntax mode gives ambiguous results, or you need derived types / cross-file references.

This pattern typically replaces 4-6 grep invocations + multiple full-file reads with 1-2 roslyn-cli calls and one targeted `Read` of a small line range.
