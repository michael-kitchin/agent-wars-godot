# Agent Effectiveness Record

This record holds the first set of numbers on how well coding agents do Godot .NET work in this repository. The G2 gate compares the audit-fix cycles of later milestones with the numbers here, so every milestone counts the same way.

## What Is Counted

- **Build-fix loops:** failed builds or analyzer runs that needed a code change.
- **Runtime-error loops:** Godot runs, including load checks, whose output showed an error that needed a change. Deliberate failures are left out.
- **Audit-fix cycles:** review passes that led to a code change for that task.
- **Correction prompts:** messages from the user that corrected an agent's work on that task.

Name a task by what it builds. Where a count is missing, write `Not recorded` and do not estimate. If an audit-fix cycle spans tasks, count it for each task it changed.

## G0.2 Learning Project

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Toolchain setup | 0 | 0 | 0 | 0 | |
| Project skeleton | 0 | 0 | 0 | 0 | |
| MCP servers | 0 | 0 | 0 | 0 | |
| Hex geometry | 1 | 0 | 0 | 0 | |
| Board and camera | 0 | 0 | 0 | 0 | |
| Selection and token | 0 | 0 | 0 | 0 | |
| Background survey | 0 | 0 | 0 | 0 | |
| Peer link | 0 | 0 | 0 | 0 | |
| Ready exchange | 0 | 0 | 0 | 0 | |
