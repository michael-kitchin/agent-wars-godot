# Agent Effectiveness Record

This record holds the first set of numbers on how well coding agents do Godot .NET work in this repository. The G2 gate compares the audit-fix cycles of later milestones with the numbers here, so every milestone counts the same way.

## What Is Counted

- **Build-fix loops:** failed builds or analyzer runs that needed a code change.
- **Runtime-error loops:** Godot runs, including load checks, whose output or exit code showed an error that needed a change. Deliberate failures are left out.
- **Audit-fix cycles:** review passes that led to a code change for that task.
- **Correction prompts:** messages from the user that corrected an agent's work on that task.

Name a task by what it builds. Where a count is missing, write `Not recorded` and do not estimate. If an audit-fix cycle spans tasks, count it for each task it changed.

## G0.2 Learning Project

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Toolchain setup | 0 | 0 | 0 | 0 | |
| Project skeleton | 0 | 0 | 1 | 0 | |
| MCP servers | 0 | 0 | 0 | 0 | |
| Hex geometry | 1 | 0 | 2 | 0 | |
| Board and camera | 0 | 0 | 1 | 0 | |
| Selection and token | 0 | 0 | 1 | 0 | |
| Background survey | 0 | 0 | 2 | 0 | |
| Peer link | 0 | 0 | 1 | 0 | |
| Ready exchange | 0 | 1 | 2 | 1 | |
| Learning record | 0 | 0 | 0 | 0 | |

## G0.2 Hypothesis

The G0.2 milestone makes two claims. Neither has a verdict yet. The user fills in both verdicts, and the hours in the table above.

- **Predicting where a Godot concept lives:** by the end, you can predict whether a concept belongs in a scene or a script, a node or a resource, a signal or a direct call. To be filled in by the user.
- **Runtime-error loops per task fall between the first and last tasks:** the first client task, board and camera, had 0 runtime-error loops, and the last, ready exchange, had 1. It was a crash when a copy closed while its network task was still waiting, found in the final review.

## G2.1 Solution Skeleton and Host Loop

| Task | Build-Fix Loops | Runtime-Error Loops | Audit-Fix Cycles | Correction Prompts | Hours (User) |
|---|---|---|---|---|---|
| Solution and logger | 1 | 0 | 0 | 0 | |
| Godot shell | Not recorded | Not recorded | Not recorded | Not recorded | |
| Seats and stub game | Not recorded | Not recorded | Not recorded | Not recorded | |
| Views and commanders | Not recorded | Not recorded | Not recorded | Not recorded | |
| Protocol and in-process transport | Not recorded | Not recorded | Not recorded | Not recorded | |
| Host session | Not recorded | Not recorded | Not recorded | Not recorded | |
| Console runner | Not recorded | Not recorded | Not recorded | Not recorded | |
| Socket transport and two processes | Not recorded | Not recorded | Not recorded | Not recorded | |
| Documentation | Not recorded | Not recorded | Not recorded | Not recorded | |
