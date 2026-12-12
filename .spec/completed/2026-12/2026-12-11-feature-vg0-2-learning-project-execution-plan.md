# Execution Plan: Godot .NET Learning Project

## Goal

Deliver Milestone G0.2 of `doc/devleopment-plan-godot-v2.md`: a working Godot 4.7.2 .NET toolchain, two Godot MCP servers, a disposable hex toy in `learning/HexToy/`, additions to the Godot rules file, and a first set of agent-effectiveness numbers.

Read the decisions log (`.spec/2026-12-11-feature-vg0-2-learning-project-decisions.md`) first. Its `User` rows are binding.

### Out of Scope

- Any `AgentWars.*` project, H3, game rules, or reference code.
- Code meant for reuse in the port. Nothing may reference `learning/HexToy/` from outside it.
- Art, audio, export presets, Godot's multiplayer API, and connections from other machines.

## Working Rules for Every Phase

1. Follow all rules in `.cursor/rules/`. Rule 4 needs a full orienting comment on every member that isn't an `override`, including private fields, record members, enum members and test methods. The tables below leave comments out only to save space.
2. Commit only if your run's instructions permit it, one commit per phase. Never put phase numbers from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G0.2 out of code and configuration too.
3. `agent-wars-godot.code-workspace` carries the user's own staged edit. Don't revert or change it.
4. Run targeted checks only. Don't run the toy as two copies, and don't do a full play-through, before the final review stage. The load check below isn't a smoke test of features: it only proves that the scene and its scripts load, which a build can't, and the milestone's runtime-error count depends on it.
5. Keep temporary files in your scratchpad, not the repository. Stop any Godot process you start, and no other.
6. As you work, count the events defined under **Learning Record** below. They can't be reconstructed later, and a later run can't see yours. From Phase 2 on, fill in the phase's row of `doc/agent-effectiveness.md` as part of the phase, and repeat the counts in your report.
7. When you make a Godot version mistake that rule 17 doesn't cover, add it to rule 17 in the same phase.

### Commands

Run these in PowerShell from the repository root. A shell started before the installation doesn't see the new variable, so always start with the first line.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build learning/HexToy/HexToy.slnx
dotnet test learning/HexToy/HexToy.Logic.Tests
& $env:GODOT_PATH --headless --path learning/HexToy/HexToy.Client --import
python learning/HexToy/check_scene.py
```

Below, **build** is line 2, **logic tests** is line 3, **import** is line 4, and **load check** is line 5. Build before every import, load check or scene edit, because Godot runs the last built assembly. Read the import's output for errors too.

### Facts Checked While Planning

These were tried on this machine on December 11, 2026, with the real 4.7.2 release. Trust them over older examples.

| Fact | Consequence |
|---|---|
| Godot exits with code 0 even when a script throws or can't be loaded | Never treat the exit code as proof. The load check reads the output |
| If `HexToy.Client.csproj` has no `TargetFramework` of its own, Godot's import rewrites the file and leaves a `.csproj.old` | Set `net8.0` in that file, even though `Directory.Build.props` also sets it |
| A `net8.0` client builds with SDK 10.0.102 and runs on .NET 10.0.2 | Use `net8.0`, which is C# 12. No SDK installation is needed |
| `dotnet test` with the package `xunit.v3` 4.0.4 fails on SDK 10, because of Microsoft.Testing.Platform | Use the package `xunit.v3.mtp-off` 4.0.4, which works from the repository root |
| `GenerateDocumentationFile` makes the compiler demand comments on `override` members | Don't turn it on. Rule 4 exempts overrides |
| The analyzers fail the build on underscores in member names (CA1707), test methods included, and on number parsing or formatting without a culture (CA1305) | Name tests in PascalCase, such as `SelectOffBoardClearsSelection`, and pass `CultureInfo.InvariantCulture` |
| Godot writes errors to standard error and `GD.Print` text to standard output | Read both streams |
| A headless run draws about 145 frames a second, so `--quit-after 120` lasts about 1 second and 1800 about 12 seconds | Choose frame counts with this in mind |
| On Windows, a connection to a closed loopback port takes about 2 seconds to be refused | A shorter timeout must cancel the attempt in progress, not only the wait between attempts |
| Python's piped output here is cp1252, and printing a character it lacks throws | Set the output encoding in `check_scene.py` |
| Analyzer CA1725 fails an input override whose parameter isn't named `@event` | Write `_UnhandledInput(InputEvent @event)` |
| Import writes the `.cs.uid` files | Import after adding a script, and keep the `.uid` files with their sources |
| `@tugcantopaloglu/godot-mcp` is on npm only up to 3.4.0. The 3.5.0 tag on GitHub isn't published | Pin 3.4.0. It can't add linked scene instances, so the toy uses one scene |
| That server's `attach_script` works with C# files, although its help mentions only `.gd` | The class must be built first, or it fails with "associated class could not be found" |

## Target Layout

```text
.cursor/mcp.json
.mcp.json
doc/agent-effectiveness.md
learning/HexToy/
  README.md
  Directory.Build.props
  HexToy.slnx
  check_scene.py
  HexToy.Logic/          engine-free: hexes, board state, survey, peer messages
  HexToy.Logic.Tests/
  HexToy.Client/         Godot project: one scene, Main.tscn, and its scripts
```

`HexToy.Logic` never references Godot. The client is named `HexToy.Client` rather than `HexToy.Godot`, because a namespace ending in `.Godot` hides the engine's `Godot` namespace in qualified names.

## Phase 1: Install Godot and Document the Setup

**Purpose:** every later phase needs the engine, found the same way.

1. Check whether `E:\Tools\Godot\4.7.2` or the user variable `GODOT_PATH` already exists. If both exist and the program reports `4.7.2.stable.mono`, skip to step 5. If only the folder exists and its program reports that version, set the variable as in step 4 and go on. If either holds something else, stop and report it. Don't overwrite it.
2. Download `Godot_v4.7.2-stable_mono_win64.zip` and `SHA512-SUMS.txt` to the scratchpad from `https://github.com/godotengine/godot/releases/download/4.7.2-stable/`.
3. Compare `Get-FileHash -Algorithm SHA512` with the zip's line in the sums file. If they differ, delete the zip, stop and report.
4. Extract the zip to `E:\Tools\Godot\4.7.2`. Set the user variable to the **console** program, which is the one that returns its output:

   ```powershell
   $godot = 'E:\Tools\Godot\4.7.2\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
   [Environment]::SetEnvironmentVariable('GODOT_PATH', $godot, 'User')
   ```

5. In `AGENTS.md`, add a `### Godot Setup` section under **Building and Testing**. Say which release to download, to check its SHA-512 sum, and that `GODOT_PATH` must name the console program. Don't commit a machine path.
6. Create `doc/agent-effectiveness.md` as described under **Learning Record**, with only the toolchain setup row filled in, and add its row to the index table in `doc/README.md`. Creating it here lets this phase record its own counts before they are lost.

**Verify:** `& $env:GODOT_PATH --version` prints a value starting with `4.7.2.stable.mono`.

**Suggested commit:** "Document the Godot 4.7.2 .NET setup and start the agent-effectiveness record".

## Phase 2: Create the Solution Skeleton and Load Check

**Purpose:** an empty toy that builds and loads, so that later failures have one cause.

1. Create `Directory.Build.props` with `TargetFramework` `net8.0`, `Nullable` and `ImplicitUsings` `enable`, `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` `true`, and `AnalysisLevel` `latest-recommended`.
2. Create the three projects:
   - `HexToy.Logic.csproj`: `<Project Sdk="Microsoft.NET.Sdk" />`.
   - `HexToy.Logic.Tests.csproj`: `OutputType` `Exe`, `IsPackable` `false`, a reference to the logic project, and packages `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.v3.mtp-off` 4.0.4 and `xunit.runner.visualstudio` 4.0.2 (with `PrivateAssets="all"`).
   - `HexToy.Client.csproj`: SDK `Godot.NET.Sdk/4.7.2`, `TargetFramework` `net8.0`, `EnableDynamicLoading` `true`, and a reference to the logic project.
3. Create the solution with `dotnet new sln -n HexToy --format slnx`, then `dotnet sln add` for each project.
4. Create `HexToy.Client/project.godot`:

   ```ini
   config_version=5

   [application]

   config/name="HexToy"
   run/main_scene="res://Main.tscn"
   config/features=PackedStringArray("4.7", "C#", "Forward Plus")

   [dotnet]

   project/assembly_name="HexToy.Client"
   ```

5. Create `Main.tscn` with one `Node3D` named `Main`, using `res://Main.cs`.
6. Create `ToyLog.cs`, a static class with `Info(string)` and `Error(string, Exception)`. It is the only file that may call `GD.Print` or `GD.PushError`. `Error` must include the exception's full text.
7. Create `Main.cs`, a `sealed partial` class deriving from `Node3D`. At the end of `_Ready` it calls `ToyLog.Info("HexToy ready")`. Keep that call last in every later phase, because the load check waits for it.
8. Create `check_scene.py` with type hints, `pathlib` and `Final` constants. It must:
   - find the client folder relative to its own file, and exit 1 with a clear message when `GODOT_PATH` is unset;
   - run `GODOT_PATH --headless --path <client> --quit-after 120` with a 60-second limit, reading standard output and standard error as UTF-8 with `errors="replace"`;
   - call `sys.stdout.reconfigure(encoding="utf-8", errors="replace")` before printing;
   - print both streams, and exit 1 on a nonzero code, a timeout, a missing `HexToy ready`, or any line whose trimmed text starts with `ERROR:`, `SCRIPT ERROR:`, `USER ERROR:`, `WARNING:` or `USER WARNING:`.
9. Write `learning/HexToy/README.md`: what the toy is, that it is disposable and must not be reused, the commands above, and the controls (filled in by later phases).
10. In rule 17, after the first paragraph's claim that `AgentWars.Godot` is the only project that may reference Godot, add one line: the disposable toy in `learning/HexToy/` is the exception, and these rules apply to its client too. Add a matching line to rule 2: the toy's `ToyLog` class is its only output point and stands in for the port's logger, which the toy can't share.
11. Fill in the project skeleton row of `doc/agent-effectiveness.md`.
12. Add the toy's commands to **Building and Testing** in `AGENTS.md`. Say that the port's own solution doesn't exist yet.

**Verify:**

- Build has no warnings. There are no logic tests yet, so don't run them.
- Import, then confirm `Main.cs.uid` exists and no `.csproj.old` appeared.
- The load check passes. Then temporarily throw from `Main._Ready`, rebuild, and confirm the load check fails. Undo it, rebuild, and confirm it passes again. This proves the check can fail.
- `git status` shows no `bin`, `obj` or `.godot` files.

**Suggested commit:** "Add the HexToy skeleton and a load check that reads Godot's output".

## Phase 3: Configure and Test the MCP Servers

**Purpose:** give agents run, output and scene tools before they write scenes.

1. Create `.cursor/mcp.json`:

   ```json
   {
     "mcpServers": {
       "godot-run": {
         "command": "npx",
         "args": ["--yes", "@coding-solo/godot-mcp@0.1.1"],
         "env": { "GODOT_PATH": "${env:GODOT_PATH}" }
       },
       "godot-scene": {
         "command": "npx",
         "args": ["--yes", "@tugcantopaloglu/godot-mcp@3.4.0"],
         "env": {
           "GODOT_PATH": "${env:GODOT_PATH}",
           "GODOT_MCP_TOOL_MODE": "compact",
           "GODOT_MCP_ALLOWED_DIRS": "${workspaceFolder}"
         }
       }
     }
   }
   ```

2. Create `.mcp.json` for Claude Code with the same servers and these differences: `"command": "cmd"` with `"/c", "npx"` placed before the other arguments, `${GODOT_PATH}` instead of `${env:GODOT_PATH}`, and `${CLAUDE_PROJECT_DIR:-.}` instead of `${workspaceFolder}`. The `cmd /c` form avoids depending on how the client starts `npx` on Windows, which is the only development platform today.
3. Save the probe from the **Appendix** to your scratchpad. Don't commit it. With `GODOT_PATH` set, test each server:
   - `@coding-solo/godot-mcp@0.1.1`: call `get_godot_version`, then `run_project` on the absolute client path, wait 20 seconds, then `get_debug_output` and `stop_project`. A window opens briefly. Expect `4.7.2` and `HexToy ready`. Output arrives late, and a 5-second wait missed it during planning.
   - `@tugcantopaloglu/godot-mcp@3.4.0`, with `GODOT_MCP_TOOL_MODE=compact` and `GODOT_MCP_ALLOWED_DIRS` set to the repository root: use `godot_call` with `op` `read_scene` on `Main.tscn`. Then copy the whole `learning/HexToy` folder to the scratchpad, build the copy, set the allowed folder to match, use `add_node` there to add a `Camera3D`, and confirm it with `read_scene`.
4. Add an `### MCP Servers` section to `AGENTS.md`: what each server is for, that versions are pinned and changed on purpose, that `godot-scene` uses `godot_catalog` and `godot_call`, that scripts must be built before `attach_script`, and that the scene server can run code in the game, so it must only be used on this repository.
5. Add this checklist to `learning/HexToy/README.md`, all boxes empty. Only the user may tick them.
   - Restart Cursor after `GODOT_PATH` is set, then enable both servers.
   - Ask Cursor's agent to run the toy with `godot-run` and quote the `HexToy ready` line.
   - Ask it to read `Main.tscn` with `godot-scene` and list the nodes.
   - Optional: approve both servers in Claude Code, then run `claude mcp list`.

**Verify:** both JSON files parse, both direct tests give the expected text, the repository's `Main.tscn` is unchanged, and no Godot process you started is left. Report the Cursor check as **not done**.

**Suggested commit:** "Configure pinned Godot MCP servers for Cursor and Claude Code".

## Phase 4: Add Hex Math

**Purpose:** settle and test the geometry before anything draws it.

Add these to `HexToy.Logic`, one type per file:

| Type | Contract |
|---|---|
| `HexCoordinate(int Q, int R)` | `readonly record struct`. `DistanceTo(other)` returns steps, and `IsNeighborOf(other)` is a distance of exactly 1 |
| `PlanePoint(double X, double Z)` | `readonly record struct`, a point on the ground plane |
| `HexLayout` | `sealed`. The constructor takes the hex size (center to corner) and throws `ArgumentOutOfRangeException` unless it is finite and positive. `CenterOf(hex)`, `HexAt(point)`, and `CornersOf(hex)`, which returns six points |
| `HexBoard` | `sealed`. `CreateHexagon(int radius)` builds every hex within the radius of the origin, ordered by Q then R, and throws for a negative radius. `Hexes` is an `ImmutableArray<HexCoordinate>`, and `Contains(hex)` is a set lookup |

Use pointy-top axial hexes:

- Center: `x = size * sqrt(3) * (q + r / 2)` and `z = size * 1.5 * r`. Divide as `double`.
- Inverse: `q = (sqrt(3) / 3 * x - z / 3) / size` and `r = (2 / 3 * z) / size`, with floating-point constants. Then round as cube coordinates: round q, r and `s = -q - r` separately, find the one that rounding changed most, and recompute it from the other two. Rounding q and r alone is wrong near corners.
- Corners: angles of `60 * i - 30` degrees.

**Tests:** distance and neighbors, with negative coordinates; `HexAt(CenterOf(hex))` returns each hex of a radius-3 board; a point 90% of the way from a center to each corner still maps to that hex; a radius of 3 gives 37 hexes; invalid size and radius throw.

**Verify:** build and logic tests.

**Suggested commit:** "Add tested axial hex geometry to HexToy".

## Phase 5: Draw the Board and Camera

**Purpose:** a flat plane of 37 hexes under a tilted camera.

1. Write and build the two scripts below first. Then add to `Main.tscn` with the `godot-scene` server: `HexBoardView` (`Node3D`), `CameraRig` (`Node3D`) with a child `Camera` (`Camera3D`), and a `DirectionalLight3D` angled downward. Attach the scripts. If the server isn't available in your session, use the probe. Hand edits are a last resort and need a load check.
2. `HexBoardView.cs`: `Build(HexBoard board, HexLayout layout)` creates one `MeshInstance3D` per hex from an `ArrayMesh` or `SurfaceTool` triangle fan on the plane Y = 0. Shrink the drawn hex to about 95% so that borders show. Share one mesh across hexes and position each instance. Wind triangles clockwise as seen from above, because Godot treats clockwise faces as front faces. Don't hide a mistake by disabling culling.
3. `CameraRig.cs`:
   - `[Export]` settings for pan speed, zoom step, and nearest and farthest distance.
   - The camera looks at the rig's origin, tilted about 55 degrees down.
   - In `_Process`, pan the rig over X and Z with WASD and the arrow keys, scaled by `delta`. Clamp it to the board's extent plus a margin. `SetBounds(double extent)` receives the extent, so the rig doesn't need to know the board.
   - In `_UnhandledInput`, the mouse wheel changes the distance within its limits.
   - `PlanePoint? PickPlane(Vector2 screenPosition)` uses `ProjectRayOrigin`, `ProjectRayNormal`, and `new Plane(Vector3.Up, 0).IntersectsRay(...)`. It returns `null` when the ray misses.
4. `Main._Ready` creates a radius-3 board with size 1.0, builds the view, and passes the largest distance of a hex center from the origin to `CameraRig.SetBounds`.

**Verify:** build, import, and load check. Read the scene back with `read_scene` and compare node names and types. Looks and input are checked in the final review, so say that they weren't checked here.

**Suggested commit:** "Draw the HexToy board under a tilted pan and zoom camera".

## Phase 6: Add Selection, the Token and the Side Panel

**Purpose:** one path from input, through engine-free state, to the display.

1. In `HexToy.Logic`, add `BoardState`, a `sealed record` with `Board`, `Token` (`HexCoordinate`) and `Selected` (`HexCoordinate?`), all `init`-only.
   - `Create(board, token)` throws `ArgumentException` when the token is off the board.
   - `Select(HexCoordinate? hex)` returns a new state. A hex off the board, or `null`, clears the selection.
   - `MoveToken(HexCoordinate target)` returns a new state with the token on the target and the target selected when it is on the board and next to the token. Otherwise it returns the same state.
2. Add `SelectionText.Describe(BoardState state)`. It returns `No hex selected`, or the coordinates, the distance from the token, and whether the token is there. Format numbers with `CultureInfo.InvariantCulture`.
3. Add to the scene: `Interface` (`CanvasLayer`), with `SelectionPanel` (`PanelContainer`) anchored to the right edge and a `Details` (`Label`) in it. Add `Token` (`MeshInstance3D`, a short cylinder) under `HexBoardView`.
4. `SelectionPanel.cs` has `ShowState(BoardState state)`. `HexBoardView.ShowState(BoardState state)` places the token and highlights the selected hex with a material override. Both only display. Create the token's mesh and the materials in `HexBoardView.cs`, so that the scene file holds only nodes, layout and scripts.
5. `Main` owns the current state. In `_UnhandledInput`, a left click selects and a right click moves the token. Convert the click with `PickPlane`, then `HexAt`. Apply the new state through one method, `ApplyState`. Using `_UnhandledInput` keeps clicks on a panel from reaching the board.

**Tests:** select on and off the board; move to a neighbor, to a distant hex, and from the edge to off the board; an invalid starting token; text for no selection, the token's hex and another hex.

**Verify:** build, logic tests, import, and load check. Add the controls to the toy's README.

**Suggested commit:** "Let players select hexes and move one token".

## Phase 7: Add the Background Survey and Frame Readout

**Purpose:** show that work off the main thread can report back without stalling the interface.

1. In `HexToy.Logic`, add `SurveyProgress(int Completed, int Total)`, a `readonly record struct`, and the static method `BoardSurvey.Run(HexBoard board, TimeSpan workPerHex, Action<SurveyProgress> report, CancellationToken cancellationToken)`. It is synchronous and keeps the CPU busy: for each hex it repeatedly sums distances to the other hexes until `workPerHex` has passed, checking the cancellation token inside that loop and before each hex, then reports. Real work matters, because a delay wouldn't prove that the main thread is free.
2. Add `StatusPanel` (`PanelContainer`) under `Interface`, at the top left, with rows for frame time, survey progress, a `SurveyButton`, and the peer status. Set the button's `focus_mode` to none, or the arrow keys and the space bar act on it after a click. It declares `[Signal] public delegate void SurveyToggledEventHandler()`. In `_Process` it tracks the longest frame of the last second with plain arithmetic, and updates its label once a second.
3. Add a `SurveyRunner` (`Node`) that owns the `CancellationTokenSource`.
   - `Toggle()` starts a survey, or cancels the running one.
   - The work runs in `Task.Run`. Each report returns through `Callable.From(() => ...).CallDeferred()`, and the callback checks `IsInstanceValid(this)` first. Don't use `Progress<T>`, so that the route back to the main thread stays visible.
   - Results go to `Main` through a C# `event`. Ignore late reports from a survey that was cancelled or replaced.
   - Cancellation is a normal result, shown as `Survey cancelled`. Log any other exception with `ToyLog.Error` and show `Survey failed`.
   - `_ExitTree` cancels without waiting. Dispose each source once, after its task ends.
4. `Main` connects these with `+=`. Use 100 ms for each hex, about 4 seconds in all.

**Tests:** progress is reported once for each hex and reaches the total, with zero work time; cancelling from inside the report callback throws `OperationCanceledException` and stops reporting.

**Verify:** build, logic tests, import, and load check. Search the client's `.cs` files, outside `.godot`, for `\.Result\b`, `\.Wait\(` and `Thread\.Sleep`, and expect no match.

**Suggested commit:** "Run a cancellable survey off the main thread with a frame readout".

## Phase 8: Add Peer Messages and the Loopback Link

**Purpose:** test the socket code without an engine or a second process.

Add to `HexToy.Logic`:

| Type | Contract |
|---|---|
| `PeerRole` | `Solo`, `Host`, `Join` |
| `LaunchOptions(PeerRole Role, int Port)` | `Parse(IReadOnlyList<string> arguments)` reads `--role=host` or `--role=join`, and `--port=N`. Defaults are `Solo` and 47820. An unknown argument, unknown role, or port outside 1 to 65535 throws `ArgumentException` naming the argument |
| `PeerMessageKind` | `Ready` |
| `PeerMessage` | `sealed record` with `required` `Kind` and `Sender` (`PeerRole`), so that missing fields are rejected |
| `PeerMessageCodec` | `Encode` returns one line of JSON with no line break. `Decode` throws `FormatException` for bad JSON, `null`, missing fields or unknown names. Write enums as names, with `JsonStringEnumConverter` and integer values disallowed |
| `PeerListener` | `sealed`, `IDisposable`. Listens on `IPAddress.Loopback` only. Port 0 picks a free port, and `Port` returns the real one. `AcceptAsync(cancellationToken)` returns a `PeerLink` |
| `PeerLink` | `sealed`, `IDisposable`. `ConnectAsync(port, timeout, cancellationToken)` retries a refused connection every 250 ms, with a new `TcpClient` each time, and throws `TimeoutException` when the timeout passes, even in the middle of an attempt. `SendAsync(message, cancellationToken)`. `ReceiveAsync(cancellationToken)` returns `null` when the other side closes |

Use UTF-8 without a byte order mark and `\n` line endings. Dispose the failed `TcpClient` on every path. Tell the caller's cancellation apart from the timeout: cancellation stays `OperationCanceledException`. The link doesn't limit line length, which is acceptable only for a loopback toy, so say so in its comment.

**Tests:** option defaults, both roles, and each kind of invalid argument; codec round trip and each kind of rejected line; over a real loopback link on port 0, a `Ready` message in each direction, then `null` after the other side closes (read both messages first, because closing with unread data resets the connection); a connection that times out; cancelling a waiting accept. For the last one, get a free port by opening and disposing a listener, and use a 600 ms timeout. Never use a fixed port in tests. Pass `TestContext.Current.CancellationToken` to asynchronous calls.

**Verify:** build and logic tests.

**Suggested commit:** "Add a tested loopback message link to HexToy".

## Phase 9: Exchange Ready Between Two Copies

**Purpose:** connect the link to the interface without blocking it.

1. Add a `PeerSession` (`Node`) with `Start(LaunchOptions options)`.
   - `Solo` opens no socket and shows `Playing alone`.
   - `Host` and `Join` do their network work in `Task.Run`, so nothing depends on Godot's synchronization context.
   - `Host` listens and accepts one peer. `Join` connects with a 30-second timeout, so either copy may start first.
   - Once connected, each side sends one `Ready` message with its role, then reads until the other side closes.
   - Status goes to `StatusPanel` through a C# `event`, raised on the main thread with the same deferred pattern as `SurveyRunner`.
   - On a received message, call `ToyLog.Info` with exactly `HexToy peer ready: Host` or `HexToy peer ready: Join`, naming the sender. The final review searches for these lines.
   - Show `Peer disconnected` when the other side closes. An abrupt close can raise `IOException` instead of returning `null`, so treat that one as a disconnection, and log it as an `Info` line. Cancellation on exit is silent. Log other exceptions, including a port in use or a timeout, with `ToyLog.Error`, and show a short failure text. The board must stay usable.
   - `_ExitTree` cancels, which must also end a waiting accept, connect or read.
2. `Main` passes `OS.GetCmdlineUserArgs()` to `LaunchOptions.Parse`. On `ArgumentException`, log it, show the message, and continue as `Solo`.
3. Document both commands in the toy's README. The `--` is required, because Godot's user arguments are the ones after it:

   ```powershell
   & $env:GODOT_PATH --path learning/HexToy/HexToy.Client -- --role=host --port=47820
   & $env:GODOT_PATH --path learning/HexToy/HexToy.Client -- --role=join --port=47820
   ```

**Verify:** build, logic tests for the peer types, import, and load check, which runs as `Solo`. Don't start two copies here. Say in your report that the exchange between two processes is not yet checked.

**Suggested commit:** "Exchange a ready message between two HexToy copies".

## Phase 10: Record What Was Learned

**Purpose:** leave the results that outlast the toy.

1. Check that `doc/agent-effectiveness.md` has a row for each task, and add the learning record's own row. Write `Not recorded` where a count is missing. Don't estimate.
2. Review rule 17 against the mistakes made and the **Facts Checked While Planning** table. Add only what will also apply to the port:
   - Godot's exit code is 0 after a script error, so read the output.
   - Set `TargetFramework` in the Godot project file itself.
   - Build before loading a scene or attaching a script.
   - Name input override parameters `@event`.
   - A namespace ending in `.Godot` hides the engine's namespace, so use `using Godot;` at the top of the file and avoid qualified `Godot.` names.
3. In `doc/devleopment-plan-godot-v2.md`, add an **Outcome so far** paragraph to G0.2, like the one in G1.2: what exists, that Godot 4.8 came out on December 10, 2026 and the project stays on 4.7.2, the .NET versions used, that the windowed and two-copy checks wait for the final review, and that the Cursor check and the hypothesis wait for the user. Correct "current stable" on the 4.7.2 line. Don't mark the milestone complete.
4. Add a row for `learning/` to the solution layout table in `doc/architecture-v1.md`: disposable, not part of the port, referenced by nothing.
5. Check status lines in `README.md`, `AGENTS.md` and `doc/README.md`. "No port code exists yet" is still true. Mention the toy only where a reader would otherwise be misled.

`THIRD-PARTY-NOTICES.md` isn't needed, because the toy doesn't ship.

**Verify:** links and headings in the changed markdown are correct, and a search of `AGENTS.md`, `.cursor/`, `doc/` and `learning/` finds no label from this plan. Run the load check only if client code changed.

**Suggested commit:** "Record the Godot toolchain lessons and agent numbers".

## Learning Record

`doc/agent-effectiveness.md` opens with its purpose: the G2 gate compares audit-fix cycles with these numbers. It then defines the counts, so that later milestones count the same way:

- **Build-fix loops:** failed builds or analyzer runs that needed a code change.
- **Runtime-error loops:** Godot runs, including load checks, whose output showed an error that needed a change. Leave out deliberate failures.
- **Audit-fix cycles:** review passes that led to a code change for that task.
- **Correction prompts:** messages from the user that corrected an agent's work on that task.

Use one table under a G0.2 heading, with the columns Task, Build-Fix Loops, Runtime-Error Loops, Audit-Fix Cycles, Correction Prompts, and Hours (User). Name tasks by what they build: toolchain setup, project skeleton, MCP servers, hex geometry, board and camera, selection and token, background survey, peer link, ready exchange, and learning record. Review runs update the audit-fix column. If a cycle spans tasks, count it for each task it changed.

Below the table, add a **Hypothesis** section with both G0.2 claims. The first (predicting where a Godot concept lives) and all hours stay blank, marked `To be filled in by the user`. For the second, state the runtime-error loops of the first and last client tasks, without a verdict.

Milestone names such as G0.2 are allowed in this document, because rule 12 permits them in `doc/`.

## Checks Reserved for the Final Review

The final review stage runs these, not the implementation phases:

1. A build without warnings, all tests in `learning/HexToy/HexToy.slnx`, and the load check.
2. One windowed run through `godot-scene`, with `run_project` and `waitForBridge`. Use `game_screenshot`, `game_click` (button 1 to select, button 2 to move), `game_scroll`, `game_key_hold` with W and an arrow key, and the survey button. Check that the board is visible, the camera pans and zooms and stops at its limits, a right click on a distant hex doesn't move the token, a second press of the survey button cancels it, selection and movement match the panel, a click on a panel doesn't select a hex, and the longest frame stays under 100 ms during a survey after startup has settled. Then use `get_debug_output` and `stop_project`.
3. Two headless copies with the README's role arguments, `--headless`, `--quit-after 3600` (about 25 seconds), and a free port other than 47820. Put Godot's own options before the `--`. Capture each output to the scratchpad. The host must log `HexToy peer ready: Join`, and the other copy `HexToy peer ready: Host`. Start the second copy within 10 seconds of the first. Neither output may contain an error line. Repeat with the joining copy started first. Stop only these two processes.
4. `git status` after the runs, to confirm that neither Godot nor an MCP server left changes in the project. The scene server adds a temporary autoload to `project.godot` during a run and removes it when the run stops.
5. After these pass, update the **Outcome so far** paragraph of G0.2 and the audit-fix column in `doc/agent-effectiveness.md`. If a check can't run, the paragraph must say so.

The user still has to do the Cursor checklist, the hours and the hypothesis verdict.

## Risks

| Risk | Response |
|---|---|
| A download or checksum fails | Stop. Don't use another source or Godot 4.6.3 or 4.8 |
| An MCP server fails its direct test | Record the exact output and continue with command-line checks and hand edits. Don't replace the server or change its version without the user |
| A scene tool rewrites more than intended | Review the `.tscn` diff after each edit. New `uid` and `unique_id` values are normal |
| A background callback arrives after the scene closes | Cancel in `_ExitTree` and check `IsInstanceValid` |
| The load check fails on a harmless engine warning at exit, such as a leak notice from a quick quit | Record the exact text, and allow that one text narrowly in `check_scene.py`. Don't loosen the `WARNING:` rule in general |
| The toy grows | Cut polish first. The milestone's budget is 10 to 15 hours |

## Appendix: MCP Probe

Save as `probe.mjs` in the scratchpad. The first argument is the package, the second is a file holding a JSON array of `[tool, arguments, waitMilliseconds]` entries. A file avoids PowerShell's quoting problems. The server inherits your environment, so set its variables first.

```javascript
import { spawn } from 'node:child_process';
import { readFileSync } from 'node:fs';

const [packageName, callsFile] = process.argv.slice(2);
const calls = JSON.parse(readFileSync(callsFile, 'utf8').replace(/^\uFEFF/, ''));
const server = spawn(`npx --yes ${packageName}`, { shell: true });
const pending = new Map();
let buffer = '';
let lastId = 0;

server.stderr.pipe(process.stderr);
server.stdout.on('data', (chunk) => {
  buffer += chunk;
  const lines = buffer.split('\n');
  buffer = lines.pop();
  for (const line of lines.filter((text) => text.trim().startsWith('{'))) {
    const message = JSON.parse(line);
    pending.get(message.id)?.(message);
  }
});

const send = (message) => server.stdin.write(JSON.stringify({ jsonrpc: '2.0', ...message }) + '\n');
const request = (method, params) => new Promise((resolve) => {
  const id = ++lastId;
  pending.set(id, resolve);
  send({ id, method, params });
});
const timer = setTimeout(() => {
  console.error('Timed out');
  server.stdin.end();
  process.exit(1);
}, 120000);

await request('initialize', {
  protocolVersion: '2025-06-18',
  capabilities: {},
  clientInfo: { name: 'probe', version: '1' },
});
send({ method: 'notifications/initialized' });
for (const [name, args, wait = 0] of calls) {
  const reply = await request('tools/call', { name, arguments: args });
  console.log(name, JSON.stringify(reply.result ?? reply.error));
  await new Promise((resolve) => setTimeout(resolve, wait));
}
clearTimeout(timer);
server.stdin.end();
setTimeout(() => process.exit(0), 1500);
```

Example calls file for the scene server:

```json
[["godot_call", { "op": "read_scene", "params": { "projectPath": "<absolute client path>", "scenePath": "Main.tscn" } }]]
```

Always end a list that calls `run_project` with `stop_project`. If the probe times out, check for a Godot process that it started.
