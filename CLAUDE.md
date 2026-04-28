# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

All `dotnet` commands run from the `src/` subdirectory (that's where `roslyn-cli.csproj` lives).

```bash
cd src
dotnet build                        # build
dotnet run -- <command> [args]      # run during development
dotnet pack -c Release -o ../nupkg  # pack as global tool
dotnet tool uninstall -g roslyn-cli # uninstall before reinstalling
dotnet tool install -g --add-source ../nupkg roslyn-cli  # install globally
roslyn-cli --help                   # verify installation
```

## Architecture

Single .NET 8 console app exposing four commands via `System.CommandLine`. All output is JSON to stdout.

**Two analysis layers** — commands pick one or both:

| Layer | Class | When used |
|---|---|---|
| Syntax (file-scoped) | `src/Analysis/SyntaxAnalyzer.cs` | No `.sln` needed; parses `CSharpSyntaxTree` directly |
| Semantic (solution-scoped) | `src/Analysis/SemanticAnalyzer.cs` | `--solution` flag; loads `MSBuildWorkspace`, resolves symbols fully |

`MSBuildLocator.RegisterDefaults()` must be called before any `MSBuildWorkspace` use — handled in `SemanticAnalyzer.EnsureMsBuild()` which guards against double-registration.

**Commands → Analyzers:**

- `symbols` — syntax only (no `--solution` option needed)
- `calls` — syntax by default; semantic with `--solution`
- `refs` — syntax fallback (identifier token scan); semantic with `--solution`
- `hierarchy` — syntax for base/interface list; semantic with `--solution` for derived types via `SymbolFinder.FindDerivedClassesAsync`

**Output models** live in `src/Models/OutputModels.cs` as C# records. `SymbolTypeInfo` (not `TypeInfo` — that name collides with `Microsoft.CodeAnalysis.TypeInfo`) is the root type for `symbols` output.

## Adding a new command

1. Add a static `Build()` → `Command` in `src/Commands/`
2. Wire into `src/Program.cs` with `root.AddCommand(...)`
3. Use `SyntaxAnalyzer` for file-scoped work, `SemanticAnalyzer` for solution-scoped
4. Return JSON via `JsonSerializer.Serialize(result, JsonOptions.Default)` — camelCase, nulls omitted, indented

## Reinstalling after changes

```bash
cd src
dotnet tool uninstall -g roslyn-cli
dotnet pack -c Release -o ../nupkg
dotnet tool install -g --add-source ../nupkg roslyn-cli
```
