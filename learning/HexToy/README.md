# HexToy

HexToy is a disposable learning project for the Godot 4.7.2 .NET toolchain. It is a flat board of hexes under a tilted camera, with selection, one token, a background task and a message exchange between two copies.

It is thrown away when the learning is done. Do not reuse its code in the port, and do not reference it from outside this folder. What lasts is the Godot rules file, the MCP setup and the numbers in [doc/agent-effectiveness.md](../../doc/agent-effectiveness.md).

## Commands

Run these in PowerShell from the repository root. Start with the first line, because a shell started before `GODOT_PATH` was set does not see it. Build before every import or load check, because Godot runs the last built assembly.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build learning/HexToy/HexToy.slnx
dotnet test learning/HexToy/HexToy.Logic.Tests
& $env:GODOT_PATH --headless --path learning/HexToy/HexToy.Client --import
python learning/HexToy/check_scene.py
```

The last line is the load check. Godot exits with code 0 even when a script throws, so the check reads the output and fails on error lines or a missing `HexToy ready` line.

## Controls

Later changes fill this in.
