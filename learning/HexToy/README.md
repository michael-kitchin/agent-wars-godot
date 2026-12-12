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

## Two Copies

Use two PowerShell terminals, both at the repository root. Each command holds its terminal until that copy's window closes, so pasting both into one terminal never runs them together.

Start either copy first. The joiner tries for 30 seconds, then logs `No host found` and stops trying; restart it once a host is running.

Each copy sends one ready message when it connects, and logs `HexToy peer ready:` followed by the other copy's role. The `--` is required, because Godot's user arguments are the ones after it. The port defaults to 47820, and the link accepts only connections from the same machine.

Terminal 1, the host:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --path learning/HexToy/HexToy.Client -- --role=host --port=47820
```

Terminal 2, the joiner:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --path learning/HexToy/HexToy.Client -- --role=join --port=47820
```

## Cursor Checklist

Only the user ticks these boxes.

- [ ] Restart Cursor after `GODOT_PATH` is set, then enable both servers.
- [ ] Ask Cursor's agent to run the toy with `godot-run` and quote the `HexToy ready` line.
- [ ] Ask it to read `Main.tscn` with `godot-scene` and list the nodes.
- [ ] Optional: approve both servers in Claude Code, then run `claude mcp list`.

## Controls

- **W, A, S, D or the arrow keys:** pan the camera.
- **Mouse wheel:** zoom in and out.
- **Left click on a hex:** select it. The right-hand panel describes it.
- **Right click on a neighboring hex:** move the token there. A distant hex is ignored.
- **Start survey button:** runs a four-second background survey. Press it again to cancel. The top-left panel shows the longest frame of the last second, which should stay small during a survey.
