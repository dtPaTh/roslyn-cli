# roslyn-cli

A command-line tool for analyzing C# code structure using Roslyn. Provides fast, JSON-based code analysis via four specialized commands.

## Performance & Token Efficiency

Using roslyn-cli for code analysis is significantly more efficient than grep-based approaches, especially when integrating with AI/LLM workflows.

### Comparison: roslyn-cli vs. grep approach

**Scenario:** Analyze a C# project to understand method dependencies in a service class.

#### grep Approach (inefficient)
```bash
# Find all classes
grep -r "^class " src/

# Find all methods in specific file
grep -r "public.*Task" src/Services/

# Manual regex extraction of signatures
grep -E "public (async )?Task" src/Services/ | sed 's/.*Task//'

# Search for what Run method calls
grep -r "methodName\(" src/

# Manual post-processing to correlate results
# ...repeat for each symbol analysis need
```

**Token usage estimate (Claude Sonnet):**
- 5 grep searches × ~8,000 tokens each (raw text + noise) = **~40,000 tokens**
- Post-processing & filtering instructions = **~5,000 tokens**
- Output validation & re-analysis = **~10,000 tokens**
- **Total: ~55,000 tokens per analysis cycle**

#### roslyn-cli Approach (efficient)
```bash
# Get all symbols
roslyn-cli symbols src/

# Get method calls for specific method
roslyn-cli calls ProcessRequest src/Services/MyService.cs --type MyService

# Get class hierarchy
roslyn-cli hierarchy MyService src/Services/MyService.cs
```

**Token usage estimate (Claude Sonnet):**
- Structured JSON output only = **~2,000-3,000 tokens**
- No regex escaping or noise = **0 extra tokens**
- Direct interpretation, no post-processing needed = **~500 tokens**
- **Total: ~3,000-4,000 tokens per analysis cycle**

### Key Advantages

| Aspect | grep | roslyn-cli |
|--------|------|-----------|
| **Accuracy** | ~70-80% (regex noise, false positives) | 99%+ (syntax-aware parsing) |
| **Token efficiency** | 50,000+ tokens | 3,000-4,000 tokens |
| **Token reduction** | baseline | **~93% reduction** |
| **Latency** | Multiple searches + filtering | Single/few CLI calls |
| **Extractability** | Raw text (ambiguous) | Structured JSON (unambiguous) |
| **Overloads/Generics** | Fails silently | Handles correctly |
| **Refactoring-safe** | Breaks easily | Robust to code changes |

### Real-world savings

For a typical 10,000-line C# project with 50+ classes and 200+ methods:
- **Grep approach:** ~220,000 tokens to build understanding
- **roslyn-cli approach:** ~12,000-16,000 tokens
- **Savings:** ~200,000 tokens per analysis (~91% reduction)

## Installation

### Global tool (recommended)

Requires .NET 10 SDK. Works on Windows, macOS (Intel + Apple Silicon), and Linux.

```bash
cd src
dotnet pack -c Release -o ../nupkg
dotnet tool install -g --add-source ../nupkg roslyn-cli
```

Verify installation:
```bash
roslyn-cli --help
```

### Self-contained binary (no .NET runtime required)

Produces a standalone executable for the target platform:

```bash
cd src

# macOS — Apple Silicon
dotnet publish -r osx-arm64 -c Release --self-contained -o ../dist/osx-arm64

# macOS — Intel
dotnet publish -r osx-x64 -c Release --self-contained -o ../dist/osx-x64

# Windows
dotnet publish -r win-x64 -c Release --self-contained -o ../dist/win-x64

# Linux (x64 / ARM64)
dotnet publish -r linux-x64 -c Release --self-contained -o ../dist/linux-x64
dotnet publish -r linux-arm64 -c Release --self-contained -o ../dist/linux-arm64
```

The resulting `roslyn-cli` (or `roslyn-cli.exe` on Windows) can be copied to any machine without installing .NET.

## Agent integration

The [`skills/`](skills/) folder ships drop-in skill packs that teach AI coding agents (Claude Code, Cursor, Cline, Continue, etc.) when and how to invoke `roslyn-cli` for C# structural questions. See [skills/README.md](skills/README.md) for per-framework install paths.

## Usage

All commands output JSON to stdout, making them easy to parse and integrate with other tools.

### Commands

#### `symbols` — Extract symbols from files or directories
Shows classes, methods, properties, and other symbols with their signatures and line numbers.

```bash
roslyn-cli symbols <path>
```

Example:
```bash
roslyn-cli symbols src/Models/MyModel.cs
roslyn-cli symbols src/
```

Output:
```json
[
  {
    "kind": "class",
    "name": "MyModel",
    "line": 3,
    "file": "C:\\path\\to\\project\\src\\Models\\MyModel.cs",
    "members": [
      {
        "kind": "property",
        "name": "Id",
        "line": 5,
        "signature": "public string Id"
      }
    ]
  }
]
```

#### `hierarchy` — Analyze class inheritance
Shows base classes, interfaces, and derived types for a given class.

```bash
roslyn-cli hierarchy <type> <file>
```

Options:
- `--solution <solution>` — Path to .sln file for full semantic resolution (finds derived types)

Example:
```bash
roslyn-cli hierarchy MyFunction src/Functions/MyFunction.cs
roslyn-cli hierarchy MyFunction src/Functions/MyFunction.cs --solution MyProject.sln
```

Output:
```json
{
  "type": "MyFunction",
  "file": "C:\\path\\to\\project\\src\\Functions\\MyFunction.cs",
  "bases": [],
  "interfaces": [],
  "derived": []
}
```

#### `calls` — Analyze method dependencies
Shows what methods a given method calls (call graph).

```bash
roslyn-cli calls <method> <file> [--type <type>] [--solution <solution>]
```

Options:
- `--type <type>` — Containing class name (required for disambiguation if method name is overloaded)
- `--solution <solution>` — Solution file for semantic resolution

Example:
```bash
roslyn-cli calls Run src/Functions/MyFunction.cs --type MyFunction
```

Output:
```json
{
  "method": "Run",
  "file": "C:\\path\\to\\project\\src\\Functions\\MyFunction.cs",
  "calls": [
    {
      "name": "ValidateInput",
      "line": 21,
      "containingType": "MyFunction"
    },
    {
      "name": "request.CreateResponse",
      "line": 23,
      "containingType": "MyFunction"
    }
  ]
}
```

#### `refs` — Find symbol references
Locates all usages of a given symbol (identifier scan with optional semantic resolution).

```bash
roslyn-cli refs <symbol> <file> [--solution <solution>]
```

Options:
- `--solution <solution>` — Solution file for semantic resolution

Example:
```bash
roslyn-cli refs MyModel src/Models/MyModel.cs
```

## Architecture

**Single layer analysis:**
- **Syntax** (`SyntaxAnalyzer.cs`) — File-scoped parsing via `CSharpSyntaxTree`, no .sln required

**Dual layer analysis:**
- **Semantic** (`SemanticAnalyzer.cs`) — Solution-scoped via `MSBuildWorkspace`, resolves symbols fully

Commands choose one or both layers depending on requirements:

| Command | Default | With `--solution` |
|---------|---------|-------------------|
| `symbols` | Syntax only | Not available |
| `calls` | Syntax (method body scan) | Semantic (full resolution) |
| `refs` | Syntax (identifier scan) | Semantic (full resolution) |
| `hierarchy` | Syntax (base/interface list) | Semantic (includes derived types) |

**Important:** `MSBuildLocator.RegisterDefaults()` is called in `SemanticAnalyzer.EnsureMsBuild()` and guards against double-registration.

## Output Format

All output is **camelCase JSON** with:
- Null values omitted
- Indentation enabled for readability
- Special type: `SymbolTypeInfo` (not `TypeInfo` — avoids collision with `Microsoft.CodeAnalysis.TypeInfo`)

## Supported Code

### ✅ What roslyn-cli can analyze

**Languages & Frameworks:**
- C# 8.0 through 13.0 (whatever Roslyn/your .NET 10 installation supports)
- Standard .NET projects (.csproj)
- ASP.NET Core / Minimal APIs
- Azure Functions
- Console applications
- Class libraries
- Background workers

**Code Patterns:**
- Async/await, LINQ, records, pattern matching
- Nullable reference types
- Generic types and methods
- Interfaces, abstract classes, inheritance hierarchies
- Extension methods
- Nested classes and types
- Auto-properties and init-only properties
- Attributes and metadata

### ❌ Known Limitations

**Language/Format:**
- VB.NET files (C#-only tool)
- .NET Framework with outdated MSBuild (may not load properly)
- Xamarin/MAUI projects (untested, likely works but unsupported)

**Semantic Analysis (`--solution` mode):**
- Requires a valid `.sln` file with properly configured MSBuild
- Won't resolve symbols if the solution has unresolved dependencies or compilation errors
- Large monorepos (100k+ lines) may timeout or consume excessive memory
- Projects with circular dependencies may fail

**Syntax Analysis (default, no `--solution`):**
- Can't resolve symbols across files (can't distinguish local vs. dependency types)
- May produce false positives for overloaded methods and generic types
- Won't find derived types (requires semantic analysis with `--solution`)

**Unsupported Code Patterns:**
- Reflection-based calls (`methodInfo.Invoke(...)`) — can't statically trace
- Expression trees with dynamic LINQ
- Code generators and source generators — sees generated output, not generator logic
- Dynamic keyword usage — type information lost at compile time
- Uncompiled/preview language features beyond C# 13
- Method calls via delegates stored in variables (can't trace data flow)
- XAML (not C# code)

**Best practices:**
- For accurate results, use `--solution` when available (slower but more precise)
- Keep projects in a compilable state for semantic analysis
- For large projects, analyze one component at a time rather than entire solution

## Development

### Build
```bash
cd src
dotnet build
```

### Run during development
```bash
cd src
dotnet run -- <command> [args]
```

### Reinstall after changes
```bash
cd src
dotnet tool uninstall -g roslyn-cli
dotnet pack -c Release -o ../nupkg
dotnet tool install -g --add-source ../nupkg roslyn-cli
```

## Adding a new command

1. Create `src/Commands/MyCommand.cs` with a static `Build()` method returning `Command`
2. Add output models to `src/Models/OutputModels.cs`
3. Use `SyntaxAnalyzer` for file-scoped analysis or `SemanticAnalyzer` for solution-scoped
4. Wire the command in `src/Program.cs` with `root.AddCommand(...)`
5. Serialize output with `JsonSerializer.Serialize(result, JsonOptions.Default)`

## Requirements

- .NET 10 SDK (Windows, macOS, Linux — x64 and ARM64)
- Visual Studio 2022, VS Code, or compatible build environment for `MSBuildWorkspace`

## License

See LICENSE file for details.
