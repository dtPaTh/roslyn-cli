# Skills

Agent-usable knowledge packs for working with `roslyn-cli`. Each subdirectory is a self-contained skill: a `SKILL.md` (YAML frontmatter + markdown body) describing **when** an AI agent should reach for a capability and **how** to use it.

The folder is intentionally framework-neutral — `SKILL.md` is the Anthropic skill convention, but the body is plain markdown and ports to any agent that reads markdown rules.

## What's here

| Skill | What it teaches |
|---|---|
| [`roslyn-cli/`](roslyn-cli/SKILL.md) | Use `roslyn-cli` instead of grep for C# structural questions (symbols, call graph, references, class hierarchy). |

## How to install into a target project

Pick the path for your agent framework. The goal is the same in every case: make the skill body part of the agent's context for that project.

### Claude Code

Drop the skill folder into `.claude/skills/` (project-local) or `~/.claude/skills/` (global). Claude Code auto-discovers any `SKILL.md` under those paths.

```bash
# Project-local — apply only inside this repo
mkdir -p .claude/skills
cp -r /path/to/roslyn-cli/skills/roslyn-cli .claude/skills/

# Or global — apply across every project
cp -r /path/to/roslyn-cli/skills/roslyn-cli ~/.claude/skills/
```

PowerShell equivalent:
```powershell
New-Item -ItemType Directory -Force .claude\skills | Out-Null
Copy-Item -Recurse \path\to\roslyn-cli\skills\roslyn-cli .claude\skills\
```

Symlinks work too if you want the target project to track upstream changes (requires Developer Mode on Windows):
```bash
ln -s /path/to/roslyn-cli/skills/roslyn-cli .claude/skills/roslyn-cli
```

### Cursor

Cursor reads `.cursor/rules/*.mdc` files. The body of `SKILL.md` is portable, but the frontmatter keys differ — Cursor expects `description`, `globs`, and `alwaysApply`.

```bash
mkdir -p .cursor/rules
cp /path/to/roslyn-cli/skills/roslyn-cli/SKILL.md .cursor/rules/roslyn-cli.mdc
```

Then edit the frontmatter:

```yaml
---
description: <one-line summary — copy the description from SKILL.md>
globs: **/*.cs
alwaysApply: false
---
```

Leave the rest of the body untouched.

### Cline / Roo Code / Continue / Windsurf / Aider / others

These typically load a single markdown instruction file (`.clinerules`, `.continue/rules.md`, `.windsurfrules`, `CONVENTIONS.md`, etc.). Two options:

1. **Reference** — add one line to your rules file:
   ```markdown
   When working with C# code, follow ./skills/roslyn-cli/SKILL.md.
   ```
2. **Inline** — append the body of `SKILL.md` (strip the frontmatter) into the existing rules file.

### Generic — AGENTS.md / CLAUDE.md / repo-level instructions

If your agent only reads a single top-level instruction file:

```markdown
## Tools

- **roslyn-cli** — fast C# code analysis. See [skills/roslyn-cli/SKILL.md](skills/roslyn-cli/SKILL.md) for when to use which command.
```

Most modern agents will follow the link and load the body on demand.

## Authoring new skills

To add a new skill to this folder:

1. Create `skills/<skill-name>/SKILL.md`.
2. Frontmatter must include:
   - `name` — short identifier, matches the folder name.
   - `description` — one paragraph stating exactly when the agent should invoke the skill. **This is what the model reads to decide relevance** — be specific about the questions it answers and the triggers that fire it.
3. Body conventions:
   - Lead with a decision table or trigger list ("if the question is X, run command Y").
   - Document every command surface with a realistic invocation and expected output shape.
   - Include a "known limitations" section so agents skip unsupported cases instead of failing repeatedly.
4. Add a row to the table at the top of this README.
