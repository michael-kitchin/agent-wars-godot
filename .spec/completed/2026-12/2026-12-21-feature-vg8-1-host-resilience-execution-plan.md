# Execution Plan: The Host's Error Paths (Rest of G8.1)

This plan builds what remains of Milestone G8.1 in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md), the row "Settings, first run and resilience". The client's parts are built, and so are the host's error paths for saving and loading. This plan covers the rest of the host's error paths: how the host fails cleanly, tells the players in sentences that point to the log, and keeps a log that a player can find and send.

Read the decisions log first: [2026-12-21-feature-vg8-1-host-resilience-decisions.md](2026-12-21-feature-vg8-1-host-resilience-decisions.md). Its **User** rows bind you. The Agent rows explain the choices in the Design section below. When this plan and a User row disagree, the User row wins.

## How to Work With This Plan

- Do the phases in order. Each phase builds with no warnings, passes its own targeted tests, updates the documents its change makes wrong, and is one commit when your run allows commits.
- Before a phase, read every file and document section it names. This plan gives the contracts and the code gives the details. Type names are proposals. Check each one against rule 14 and `doc/naming-conventions.md`, and when the code already has a better name, use it and log the change as an Agent row.
- Stop and report when a phase seems to need any of these:
  - a change to a User decision
  - a game rule
  - the match file format, which stays at version 9 (no test may pin the version)
  - a file that the other session owns (see Other Work)

### Rules That Are Easy to Break

- **No path, key or password in a log line, a sentence or an exception that is logged.**
  - The home folder is hidden by the log sinks: the client's already, and the host's from Phase 8. Anything else that a player gave, such as a match file's path, must not reach a log line at all. The only exceptions are the two folders that the operator names for the host's own files: the existing `Match database: {path}` line and the new `The log file is {path}` line, which the User row asks for.
  - An exception whose message can hold a path (any `IOException`, `UnauthorizedAccessException`, SQLite or storage exception, or anything from building a match, which opens files) is logged by `LoggedFaults.Outline` (Phase 3): its type and stack, with no message.
  - For network and connection exceptions, log only `exception.GetType().Name`, as the code does today, because their text can quote an address.
  - Tests use made-up names only. **Never write a real home folder or user name into code, tests, docs, commit messages or this plan.** Every new test file that holds a made-up home folder needs a row in `tools/history_scan/allowed.tsv` (see Phase 7 and Phase 8).
- **Only the session's loop changes match state or sends to a client.** A sentence for the clients of a lobby goes through `LobbySession.Tell`, which already exists.
- **`AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot, and Host and Presentation do not reference each other.** That is why the shared log rules move to `AgentWars.Core/Logging` in Phase 7.
- **Orienting XML comments** on every new type and member: a summary, then Purpose, When to use, Expected outcome and Exceptions (rule 04). Copy the form from a neighboring file.
- **No plan labels** (phase numbers, "G8.1", decision numbers) in code, comments, test names, `doc/`, commit messages or the decisions log (rule 12).
- **Invariant culture, `StringComparison.Ordinal` and `\n`** for every text that a test or a file reads.
- **At most six parameters** for each method (rule 10). Use a record when you need more.
- **Keep each file's line endings.** Some files use CRLF.
- **Tests that last.** Wait for a condition, never for a duration. A limit may only catch a hang that lasts minutes. Use no fixed port and no order between tests. Every test must pass on Windows and Linux.
- **`GameLog` is static.** A test that captures log lines must follow the pattern that the existing capturing tests use, such as `ConnectionGateLimitTests.Capture` or `KeyFileTests`. Put the class in `[Collection("SharedLogger")]` (`AgentWars.Host.Tests/Support/SharedLoggerGroup.cs`, and the definition in `AgentWars.Core.Tests/Logging/GameLogTests.cs` for Core), which turns off parallel runs, and set the sink back to `null` in `Dispose`. Read one of them before you write a capture.

### Other Work

Another session builds `feature/vG4.3-save-load` in `../agent-wars-godot`. Never open, build in or write to that folder. Its plan says what it changes in the host:

- `AgentWars.Host/Replay/`, `Sessions/ReplayRequests.cs`, `Protocol/Replay*.cs`
- `Clients/SeatClient.cs`, `ClientUpdate.cs`, `HostMessageLimits.cs`, `UpdatePairing.cs`, `RemoteConnection.cs` (about 15 lines)
- `Runner/LocalMatch.cs` (a `Files` property), one line of `HostSession`
- `AgentWars.Core/Storage/MatchDatabase.cs` and `IMatchStore.cs`
- in the client: `HostLoadFlow.cs`, `LobbyScreen.cs`, `GameClient.cs`, `PlayedMatch.cs`, `MatchChrome.cs`, `MapInput.cs` and the save, load and playback screens

Rules for this plan:

- Do not touch `LobbyScreen.cs`, `JoinFlow.cs` (599 lines), `GameClient.cs`, `PlayedMatch.cs`, `MatchChrome.cs`, `SeatClient.cs`, `MatchDatabase.cs`, or anything in `AgentWars.Host/Replay`, `AgentWars.Host/Saving` or `AgentWars.Host/Recording`.
- Keep the edits to `RemoteConnection.cs` (Phase 10), `HostSession.cs` (Phase 3) and `LocalMatch.cs` (Phase 3) to the few lines named.
- `IMatchStore` may gain members on the other branch. The test store in Phase 3 implements it by passing every member on to a real `MatchDatabase`. If the build breaks after a merge, add the missing members the same way.
- The other branch has already changed these files, which this plan also edits. Keep each edit to the lines named, so the merge stays mechanical: `AgentWars.Godot/Play/MatchUpdateReader.cs` (Phase 3, one line, in the `GoodbyeArrived` case that the other branch moved), `AgentWars.Host/Hosting/HostedRun.cs` and `Runner/LocalMatch.cs` (Phase 3, the `catch` only), `HostSession.cs` (Phase 3), `AgentWars.Presentation/Panels/TitleModel.cs` (Phase 7, a `using` only), and the documents `doc/architecture-v1.md`, `doc/multiplayer-v1.md`, `doc/devleopment-plan-godot-v2.md` and `AGENTS.md`.
- **The protocol number.** The other branch adds four replay messages (`ReplayTurnsRequest`, `ReplayStepRequest`, `ReplayTurnsUpdate`, `ReplayStepUpdate`) and leaves `SignInProtocol.Number` at 1. Phase 3 raises it to 2. No version has been tagged or released with protocol 1, so one rise covers both branches in whichever order they merge: the merged number is 2, not 3, and the branch that merges second words the comment on `Number` so that it names both changes (a goodbye reason and the replay messages). Only a release tagged between the two merges would call for 3. Tell the coordinator, so the other session knows.

### Files Near Their Size Limit

Rule 09: 600 lines is desirable and 1,000 is the hard limit. Don't split one class into `partial` files to stay under it. Check each file you edit with `wc -l` after each phase.

| File | Lines now | Phases | What to do |
|---|---|---|---|
| `AgentWars.Host/Hosting/HostedGame.cs` | 594 | 1, 2, 3, 4, 5 | Phase 1 moves the door's requests out, to 565 or fewer. It must stay at 595 or fewer to the end |
| `AgentWars.Host/Sessions/HostSession.cs` | 593 | 3 | 1 line net at most. The other branch adds 6, so the merged file is 600 |
| `AgentWars.Host/Runner/RunnerOptions.cs` | 536 | 8 | 20 lines at most for `--logs` |
| `AgentWars.Host/Clients/RemoteConnection.cs` | 545 | 10 | 4 lines at most |
| `AgentWars.Host/Lobby/LobbySession.cs` | 460 | 4 | 40 lines at most with the orienting comment of the new field, and the file stays under 600 |
| `AgentWars.Godot/Play/HostLobbyDriver.cs` | 291 | 5 | 15 lines at most |
| `AgentWars.Host.Tests/Hosting/HostedGameTests.cs` | 481 | 2, 4 | New tests go in new files, such as `HostedGameCloseTests.cs` and `HostedGameLobbyFaultTests.cs` |
| `AgentWars.Host.Tests/Clients/RemoteConnectionTests.cs` | 510 | 10 | New test goes in a new file |

### Commands

Run these from the repository root in PowerShell:

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests --no-build
```

- Build first, and stop when the build fails or warns, because a test run on an old build proves nothing.
- If `AgentWars.Host.Tests.exe` fails to copy with MSB3021, build and test that project with `-p:OutDir=F:/Projects/Personal/agent-wars-godot-map/AgentWars.Host.Tests/bin/<a new folder name such as alt10>/`.
- Check that each filter ran at least one test.
- Run `AgentWars.Guardrails.Tests` at the end of every phase that adds or moves a type. It checks names, comments, folders and project references, and it is fast.
- When a phase changes `AgentWars.Godot`, also run `python tools/check_scene.py` after the build, with `GODOT_PATH` read again first: `$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')`. If Godot is not installed, say so in your report and don't call the check passed.
- Run no full suite, no `TwoProcess` test, no end-to-end test and no smoke test. The final review stage runs them all.
- Temporary files go in a new folder under the system temp folder. Every test that makes a match file or a log file passes a temporary folder.

---

## Design

This section settles what the milestone leaves open. Each choice that is not a User row is an Agent row in the decisions log.

### What the Host Says When a Fault Ends Something

| What failed | Who | What they read |
|---|---|---|
| The match's session (turn, battle, pause, request) | Guest | Goodbye `hostFailed`. The dialog: "An error on the host ended the match." / "The host's log has the details. Leave to go back to the title screen." The result strip: "An error on the host ended the match. The host's log has the details. Leave from the game menu to go back to the title screen." |
| The match's session | Host player of a hosted game | Unchanged: "The match stopped" / "An error ended this match, and it cannot go on. The log has the details." |
| The match's session | Solo player | The same as the host player. Today it reads "The host has stopped." |
| The lobby's loop | Everyone in the lobby | The lobby goes on, every time, and everyone's lobby notice shows "Something went wrong on the host, and the last change may not have been made. The host's log has the details." |
| Building the match from the lobby | Everyone in the lobby | "The match could not be started. Nothing was changed. The host's log has the details." |
| The door's listener broke | Host player | The lobby notice and the door dialog show the existing `HostedGame.DoorProblem` sentence |
| Opening the door, port taken | Host player | Unchanged: `OpenToPlayersModel.PortBusy(port)`, now only for `SocketError.AddressAlreadyInUse` |
| Opening the door, port refused (`SocketError.AccessDenied`) | Host player | `ListenTexts.For(AccessDenied, port)`: "This computer does not let the host listen on port {port}. Choose another port." |
| Opening the door, anything else | Host player | "The door could not be opened. The log has the details." |
| Closing the door | Host player | "The door could not be closed. The log has the details." |
| A door request from the lobby failed | Everyone in the lobby | "The door could not be changed. The host's log has the details." |
| A busy or refused port in `host` or `dedicated` | Operator | One line, such as "Port 47800 is already in use on this computer. Choose another port.", and exit 1 |
| A secure connection could not be set up | Joining player | "Something answered at that address, but a secure connection could not be set up. It may not be an Agent Wars host." |

The reference has no network play and shows no sentence for a host fault. It only logs an uncaught error to its `debug.log`. Every sentence above is a Known Deviation in its UX document, with that reason.

### The Fault Reason on the Wire

- `GoodbyeReason.HostFailed` is added **at the end** of the enumeration. The codec writes it as `hostFailed`.
- `SignInProtocol.Number` goes from 1 to 2. A client of the old protocol is then refused at sign-in with the existing "another version" sentence, and never meets a reason it can't read.
- `ConnectionEndCause.HostFailed` is added **between `NoSeat` and `GaveUp`**, because `WaitingAdapter.EndCause` maps a reason by name and only takes causes below `GaveUp`.
- `RemoteTexts.ForgetsToken` includes `HostFailed`, as it does `HostStopped`.
- The session chooses the reason: a fault in `HostSession.RunAsync` sets the stop reason to `HostFailed` before `SessionClosing` runs. A hosted game that a fault ended routes late connections to `ClosedSink(HostFailed)`.

### One Fault, One Full Log Entry

The first place that catches a fault logs it with its stack and marks it as logged. Every outer layer that sees a marked fault writes no second stack:

- `AgentWars.Core/Logging/LoggedFaults.cs` (new, static):
  - `Mark(Exception)` sets `exception.Data["AgentWars.Logged"] = true` unless `Data.IsReadOnly`.
  - `IsMarked(Exception)` reads the mark on the exception and its `InnerException` chain, and through every inner exception of an `AggregateException`, to a depth of 32.
  - `Error(Exception, format, args)` writes `GameLog.Error(exception, format, args)` and then marks the exception, so that the first place that catches a fault needs one line, not two. Copy `GameLog.Error`'s parameters, `[StringSyntax(CompositeFormat)]` included.
  - `Outline(Exception)` gives the exception's type and stack trace, and those of its inner exceptions to the same depth, with no message, joined by `\n`. It is for a fault whose message can hold a path. `GameLog.Error("{0}: {1}", text, LoggedFaults.Outline(exception))` then logs it.
- The session's own fault is logged whole, message included, as it is today. The session writes only to the matches folder that the operator names, which the rules above allow, and the sink hides the home folder. If a test shows a path of another kind in a session fault's message, log it through `Outline` instead and say so in your report.
- Marked first by `HostSession.RunAsync` ("The session failed on turn {0}") and by `LobbySession.RunAsync` ("The lobby failed"), each through `LoggedFaults.Error`.
- Outer layers that see a marked fault log at Debug only:
  - `HostedRun.RunAsync`: "The hosted match ended by the fault logged above"
  - `LocalMatch.RunAsync`: "The local match ended by the fault logged above"
- `Program` logs `Info` "The program stops because of the fault logged above". An unmarked fault is still logged whole, as today.
- `DedicatedHost.PlayAsync` marks the `InvalidOperationException` it throws for a failed run.

### The Host's Log

The User row says what is built. The details:

- **Shared rules in `AgentWars.Core/Logging`** (Phase 7):
  - `LogLines` (Redact and Stamp) and `BuildVersion` move there unchanged, with their tests.
  - A new `LogHeaders.Line(string? version, DateTimeOffset startedAt, IReadOnlyList<string> facts)` writes `Agent Wars {version or "development build"} started {yyyy-MM-dd HH:mm:ss zzz} on {facts joined by ", "}`.
  - The client's `LogHeader.Line(LogHeaderFacts)` stays in Presentation and gives exactly the same line as today, by building the facts `[System, "Godot " + Godot, "renderer " + Renderer, "GPU " + adapter or "no display"]` and calling `LogHeaders.Line`. `LogHeaderTests` must pass unchanged.
- **The host's header line:** `Agent Wars 0.1.0-preview.1 started 2026-12-21 14:03:07 +01:00 on <RuntimeInformation.OSDescription>, <RuntimeInformation.FrameworkDescription>, <mode> host`. The mode is `local`, `host`, `dedicated` or `join`. The version is `BuildVersion.Of` of the host assembly's informational version.
- **Every console line** starts with the local time as `HH:mm:ss.fff` and has the home folder shown as `~`, as in the client.
- **The log file:**
  - Only `local`, `host` and `dedicated` write one. `join` writes to the console only, because the User row names those three modes.
  - The folder is `AgentWars/logs` under the local application data folder, or the folder of the new option `--logs <folder>`. `dedicated` takes the option too.
  - The file name is `host-<UTC yyyyMMdd-HHmmss>-<process id>.log`, so two hosts never share a file and the names sort by time.
  - Before the new file is made, the folder keeps the newest four `host-*.log` files by name and deletes the rest, so five remain with the new one. A file that can't be deleted is skipped with one Info line that gives the exception's type.
  - The file is UTF-8 without a BOM, with `\n` line ends. It is opened with `FileShare.ReadWrite | FileShare.Delete` so it can be read while the host runs, and every line is flushed at once.
  - Its path is logged once after the header: "The log file is {0}". The sink shows the home folder as `~`.
  - If the folder or the file can't be made, one console line says "The log file could not be written ({type}), so the log goes to the console only", and the host goes on. A write that fails later turns the file off with the same line, written only to the console.
- **Unhandled errors.** `Program` subscribes `AppDomain.CurrentDomain.UnhandledException`, which logs "An unhandled error stops the host" with the exception, and `TaskScheduler.UnobservedTaskException`, which logs "A background task failed and nothing handled it" and then calls `SetObserved()`. The client has its own handlers already, so this is for the console program only.
- **Tests and tools pass `--logs`** with a temporary folder wherever they start the host program: the `TwoProcess` tests, `ExitCodeTests` and `tools/play_matrix.py`. In-process tests never make a log file, because only `Program` makes one.
- **The time stamp breaks every reader that expects a line to start with its text.** Today these read the host program's output that way, and each would fail or wait for its whole limit:
  - `ChildProcess.WaitForLineAsync(prefix)` uses `StartsWith`, and its callers cut the port with `line["Listening on port ".Length..]` (`TwoProcessMatchTests`, `TwoProcessJoinTests`, `TwoProcessDedicatedTests`).
  - `Assert.Contains("seat1 finished 10 turns", host.Output)` and the other `Assert.Contains(string, Output)` calls compare whole lines (`TwoProcessMatchTests`, `TwoProcessJoinTests`, `TwoProcessDedicatedTests`), and `TwoProcessJoinTests` uses `line.StartsWith("Stopping:")`.
  - `tools/play_matrix.py`'s `FINISHED_LINE` is `^Match finished after (\d+) turns?\s*$`.

  Phase 8 fixes them in one place each (see its step 6).

---

## Phases

### Phase 1: Make Room in `HostedGame`

**Goal:** `HostedGame.cs` has room for the later phases, and no behavior changes.

1. Read `AgentWars.Host/Hosting/HostedGame.cs` and `HostedDoor.cs` in full.
2. Move the door's request handling into a new `internal sealed class DoorKeeper` in `AgentWars.Host/Hosting/DoorKeeper.cs`. It takes the `HostedDoor` and a `Func<LobbySession?>` that gives the current lobby. It owns:
   - the last opening (`_lastOpening`)
   - `OpenAsync(port, password, scope)`, which opens the door and remembers the opening
   - `AnswerOpenRequestAsync(bool open)`, moved unchanged
   - the door-changed handler (today's `DoorChangedAsync`), with `Problem` and the `Changed` callback
3. `HostedGame` keeps its public members (`DoorChanged`, `DoorProblem`, `IsOpen`, `Port`, `OpenAsync`, `CloseDoorAsync`) as one-line forwards, so neither the client nor the tests change. `CreateLobby` sets `OpenRequested = open => _ = _keeper.AnswerOpenRequestAsync(open)`.
4. Keep the threading as it is. `OpenAsync` still throws `ObjectDisposedException` after the close and `InvalidOperationException` before a lobby. Those checks stay in `HostedGame`.
5. Target: `HostedGame.cs` at 565 lines or fewer.
6. Docs: `doc/architecture-v1.md`, the **One object hosts a game** paragraph (around line 232). Name `DoorKeeper` as the part that remembers the last opening and answers the lobby's open and close requests.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~HostedGame|FullyQualifiedName~HostedDoor|FullyQualifiedName~DedicatedHost)"` and the guardrails.

### Phase 2: A Guest Who Signs In as the Game Closes Gets a Goodbye

**Goal:** the case that the previous milestone left open. A guest whose sign-in finished, but whose attach the host has not posted yet, reads why the game ended. Today the connection is closed without a goodbye.

There are two ways the goodbye is lost today:

- `HostedGame.CloseAsync` cancels `_lifetime` first. An attach that waits in `StageRoute` then throws `OperationCanceledException`, and `HostedGame.AttachAsync` and `SocketAccepting` dispose the transport.
- After the close, and after a failed or cancelled run, the route points at `ClosedSink`, which disposes any transport at once.

Steps:

1. New `internal static class LateGoodbye` in `AgentWars.Host/Hosting/LateGoodbye.cs`, with `public static async Task SayAsync(ITransport<HostMessage, ClientMessage> transport, GoodbyeReason reason)`:
   - Send `new Goodbye(reason)` with a token of its own that ends after `ClientConnection.CloseLimit` (2 seconds, `internal static`). Don't add a second number.
   - Catch any exception except `OutOfMemoryException` and log it at Debug with its type only: "A late goodbye could not be sent ({0})".
   - Dispose the transport in a `finally`.
2. `ClosedSink` gets a primary constructor `ClosedSink(GoodbyeReason reason)`. `AttachAsync` calls `LateGoodbye.SayAsync(transport, reason)` in place of the bare dispose. Update its comment.
3. `HostedGame`:
   - `CloseAsync` routes `new ClosedSink(reason)`, with the `reason` it already computes.
   - `WatchAsync` routes `new ClosedSink(StopReason)` for now. Phase 3 changes it.
   - `AttachAsync`: when the attach did not happen, `local` is false and the game is closed (`Volatile.Read(ref _closed) == 1`), call `LateGoodbye.SayAsync(transport, StopReason)` in place of the bare dispose.
   - The exception still goes on to the caller. `SocketAccepting` disposes again, which must be harmless: check that each transport's `DisposeAsync` can be called twice. If one can't, guard the second call there and say so in your report.
   - Two facts to keep in mind. `CloseAsync` ends with `_lifetime.Dispose()`, so a non-local attach that starts after the close throws `ObjectDisposedException` from `_lifetime.Token` in `TryAttachAsync`, not `OperationCanceledException`, and its goodbye comes from the `AttachAsync` bullet above, not from `ClosedSink`. And the door's close waits for every handshake in flight (`SocketAccepting`'s `finally`), so a peer that does not read can add up to 2 seconds to a close. The dedicated host's 4-second stop limit still ends the program, with its existing line, so this is acceptable. Don't change either.
4. Tests in a new `AgentWars.Host.Tests/Hosting/HostedGameCloseTests.cs`. Read `LobbyCloseTests`, `HostedGameTests` and the `ScriptedTransport` support first, and use their way of making a game and a transport.
   - **A transport that reaches a closed game hears the goodbye.** Close a game that has a lobby. Then call `AttachAsync` with a scripted transport and `local: false`. It throws (`ObjectDisposedException`, see above; assert only that it throws). Wait for the transport to be disposed, with a limit of minutes. It sent exactly one `Goodbye(HostLeft)`, or `HostStopped` for a dedicated lobby if the rig can make one easily.
   - **An attach that waits when the close comes hears the goodbye.** Make a game with no stage yet, so the route waits. Start `AttachAsync` with a scripted transport and `local: false`, and don't await it. It runs up to its wait on the route before the call returns, so it is waiting when `CloseAsync` starts, with no race. The attach ends with `OperationCanceledException`, and the transport sent one goodbye and was disposed.
   - **A local attach that is cancelled says nothing.** It is the host player's own client, which the caller ends.
   - **`ClosedSink` says its reason.** In a new `ClosedSinkTests.cs`: `new ClosedSink(GoodbyeReason.HostFailed).AttachAsync` on a scripted transport sends exactly one `Goodbye(HostFailed)` and disposes it, and `TryAttachAsync` returns true. This is the only test of the route that a failed match leaves (Phase 3).
5. Docs:
   - `doc/architecture-v1.md`, line 200 ("A lobby or a match that closes starts a connection…") and line 239 (**Closing**): a connection that reaches the game after it closed, or that waited for a stage when the close came, is sent the game's goodbye before it is closed.
   - `doc/multiplayer-v1.md`: find the sentence on closing a hosted game, and say the same in one sentence.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~HostedGame|FullyQualifiedName~LobbyClose|FullyQualifiedName~StageRoute|FullyQualifiedName~ClosedSink)"`.

### Phase 3: A Fault Ends the Match Cleanly and Says So

**Goal:** a fault in a match's session is logged once, ends the match with the goodbye `hostFailed`, and leaves the match file at its last kept state. Guests, the host player and a solo player each read the right sentence.

1. `AgentWars.Core/Logging/LoggedFaults.cs`, as described in Design (One Fault, One Full Log Entry). Tests in `AgentWars.Core.Tests/Logging/LoggedFaultsTests.cs`:
   - an unmarked exception is not marked
   - after `Mark`, it is
   - a marked inner exception counts, both inside an `InvalidOperationException` and inside an `AggregateException`
   - a chain of 40 unmarked inner exceptions returns false without a stack overflow
   - `Error` logs the line and marks the exception (in the `SharedLogger` collection)
   - `Outline` of an exception thrown with a made-up path in its message (one that is not a home folder, such as `D:/Saves/example.sqlite`, so the history scan needs no exception), wrapped in another, holds both type names and an `at ` frame, and not the path
2. `AgentWars.Host/Protocol/GoodbyeReason.cs`: add `HostFailed` last, with a summary comment ("An error on the host ended the match").
3. `AgentWars.Host/Protocol/SignInProtocol.cs`: `Number = 2`. Update the comment on why it rises (a goodbye reason was added), and its "Expected outcome: One." to "Two." See Other Work for how this combines with the other branch's replay messages.
4. `AgentWars.Host/Clients/RemoteTexts.cs`:
   - `For(HostFailed)` is "An error on the host ended the match. The host's log has the details."
   - `ForgetsToken` includes `HostFailed`.
   - Add `public static string? ForStopped(GoodbyeReason reason)`. It returns null for `HostFailed` and `For(reason)` otherwise. Its comment says that the player whose own computer ran the match reads the client's sentence about an error, which points to their own log.
5. `AgentWars.Presentation/Players/ConnectionEndCause.cs`: add `HostFailed` between `NoSeat` and `GaveUp`. Then:
   - `ConnectionEndText.Of(HostFailed)` is `View("An error on the host ended the match.", "The host's log has the details. Leave to go back to the title screen.")`.
   - `ResultEndText.Of(HostFailed)` is "An error on the host ended the match. The host's log has the details. Leave from the game menu to go back to the title screen."
   - Search Presentation and the client for every `switch` over `ConnectionEndCause` and `GoodbyeReason`, such as `NetworkResultBar` and `WaitingAdapter`, and check that `HostFailed` takes the right branch. Search for any place that stores a cause as a number. There should be none, and if there is one, stop and report.
6. `AgentWars.Host/Sessions/HostSession.cs`, 1 line net at most:
   - The stop-reason field is no longer `readonly`.
   - In the `catch` of `RunAsync`, set it to `GoodbyeReason.HostFailed`, then replace `GameLog.Error(exception, "The session failed on turn {0}", ...)` with `LoggedFaults.Error(exception, ...)` with the same text, then `throw`.
   - `SessionClosing` then sends `HostFailed`, because it already reads that field through `SessionEnd`.
7. `AgentWars.Host/Hosting/HostedGame.cs`, `WatchAsync`: route `new ClosedSink(run.Failed ? GoodbyeReason.HostFailed : StopReason)`. The gate still refuses new sign-ins with "The match is over.", because the gate refuses before any attach.
8. Log once:
   - `HostedRun.RunAsync` and `LocalMatch.RunAsync`: when `LoggedFaults.IsMarked(exception)`, log the Debug line from Design in place of the second `GameLog.Error`. `HostedRun.Failed` is still set.
   - `DedicatedHost.PlayAsync`: mark the `InvalidOperationException` it throws.
   - `Program.cs`: see Phase 6, which moves its exit mapping into a class that can be tested. Here, change only the final `catch` to the marked or unmarked rule.
9. `AgentWars.Godot/Play/MatchUpdateReader.cs`, case `GoodbyeArrived`: `_goodbye = RemoteTexts.ForStopped(goodbye.Reason);`. A solo match's fault then opens "The match stopped" with `FailureTexts.MatchStopped`. Guests are not affected, because their dialog comes from `MatchWaiting.Ended`, which words the cause.
10. Tests:
    - `GoodbyeReasonPinTests` and `ConnectionEndTextTests` (the enumeration pin): add the new name in its place, and make sure every reason and cause still has a sentence of its own.
    - The codec writes `Goodbye(HostFailed)` as `"hostFailed"` and reads it back. Add it to the existing goodbye round trip in `AgentWars.Host.Tests/Protocol` (search for `Goodbye(` there).
    - `RemoteTexts`: `ForStopped(HostFailed)` is null, `ForStopped(HostLeft)` equals `For(HostLeft)`, and `ForgetsToken(HostFailed)` is true. Put these in a small new test file, or in the pin test file if it stays short.
    - `ResultEndTextTests` and `ConnectionEndTextTests`: the two new sentences, and that both name "log".
    - A new `AgentWars.Host.Tests/Sessions/HostSessionFaultTests.cs`. **The session's fault sends `hostFailed` and leaves the file at its last kept state:**
      - Create a real `MatchDatabase` in a temporary folder, the way `MatchRecordingTests` or `ResumedRun` does.
      - Wrap it in a test `IMatchStore` that passes every member on to the database, except `WaitForRoomAsync`, which throws `InvalidOperationException("A test fault")` on its first call.
      - Start a `SessionTestHarness` with `store:` set to it and one connected client.
      - The session task faults with that exception, which `LoggedFaults.IsMarked` reports as marked. The client received `Goodbye(HostFailed)` as its last message.
      - After disposing the database, `MatchStateReader.Read` of the file gives turn 1, the opening state that `StartRecording` wrote before the loop.
    - A client whose attach event is still in the queue when the fault comes is started and sent the goodbye by `SessionClosing` (it drains the queue first), so the test needs no wait for the attach. Wait only for the session task and the client's goodbye, with limits of minutes.
11. Docs:
    - `doc/architecture-v1.md`: the protocol table (line 303) adds `hostFailed`. The **Goodbyes and Heartbeats** bullet (line 417) says a failed match says `hostFailed` and a cancelled one says the session's own reason. Add one sentence that a fault is logged once with its stack, and that the outer layers only note it.
    - `doc/multiplayer-v1.md`, line 305: a failed match closes its clients with the goodbye that says an error on the host ended it, and guests forget their token. Search the document for other places that list the goodbye reasons.
    - `doc/ux/match-banners.md` (the table of ended connections, around line 49), `doc/ux/notifications-and-feedback.md` (around line 111: the solo player now reads the sentence about an error) and any other UX document that lists the connection-end sentences (search `doc/ux` for "The host has stopped"). Add the new sentences, and a Known Deviation: the reference has no network play and no sentence for a host fault.

**Verify:** `dotnet build`, then:

- `dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~LoggedFaults"`
- `dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~ConnectionEnd|FullyQualifiedName~ResultEnd|FullyQualifiedName~NetworkResult"`
- `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~GoodbyeReason|FullyQualifiedName~MessageCodec|FullyQualifiedName~RemoteTexts|FullyQualifiedName~HostSessionFault|FullyQualifiedName~HostSessionGoodbye|FullyQualifiedName~SignIn|FullyQualifiedName~ConnectionGate|FullyQualifiedName~RemoteConnection|FullyQualifiedName~HostedGame|FullyQualifiedName~DedicatedHost|FullyQualifiedName~LocalMatch)"`
- the guardrails
- `python tools/check_scene.py`

### Phase 4: Faults in the Lobby and in Building the Match

**Goal:** a fault in the lobby's loop no longer freezes the lobby. A build that fails is logged with its cause and points to the log. A failure while moving the players to the match frees the built match.

1. `AgentWars.Host/Lobby/LobbySession.cs`, `RunAsync`:
   - Add a `catch (Exception exception) when (exception is not OperationCanceledException)`. It counts the faults of this lobby in a field (the count outlives each run of `RunAsync`, because it belongs to the `LobbySession`). For the first five, it logs `LoggedFaults.Error(exception, "The lobby failed")`. From the sixth on, it logs only `GameLog.Error("The lobby failed again ({0})", exception.GetType().Name)` and marks the exception, so that a fault that comes back each time cannot fill the log with stacks. Then it rethrows.
   - **Give back the request's room.** Today `done.Client.Handled(done)` runs only after `HandleAsync` returned, so a request whose handling threw would keep its bytes in that client's request budget for good. Move the `Handled` call into a `finally` around `HandleAsync`, for a `RequestReceived`, so the room is given back whether or not the handling threw.
   - Keep the `finally` that stops the seatless release. `RunAsync` makes a new `SeatlessRelease` on each run, and `Reopen` only clears `_start`, so a run after a throw starts clean. Confirm it as you read.
2. `AgentWars.Host/Hosting/HostedGame.cs`, `StartMatchAsync`. Today `await _lobbyRun!.WaitAsync(linked.Token)` lets a lobby fault escape. Wrap that await:
   - On an `OperationCanceledException`, rethrow, as today.
   - On any other exception, call `Resume(lobby, LobbyFault)` and return null, every time. There is no limit that ends the game: the client's `HostingMatchSession.WaitForStartAsync` only logs a fault that escapes and leaves the lobby without a loop, which is the silent freeze this work removes, and nothing in the client would close the game.
   - `LobbyFault` is a private constant with the sentence from Design.
   - The dedicated host and the client's `HostingMatchSession.WaitForStartAsync` already loop on null.
3. The same method, the build's `catch`: log `GameLog.Error("The match could not be built: {0}", LoggedFaults.Outline(exception))`, which gives the type and the stack with no message. A build opens the match file and may open a saved one, so its exception's message can hold a path. The sentence becomes "The match could not be started. Nothing was changed. The host's log has the details."
4. `MoveToMatchAsync`: wrap everything after `lobby.Seal()` up to `_run = run` in a `try`. On any exception, dispose `built.Database` and rethrow. The lobby stays sealed, and `CloseAsync`, which is what cancels the token here, then says goodbye to its clients as it does today. Add a comment that says so.
5. Tests in a new `AgentWars.Host.Tests/Hosting/HostedGameLobbyFaultTests.cs`:
   - **A lobby fault tells everyone, and the lobby goes on.**
     - Make a hosted lobby whose `LobbyContent.FindMap` throws `InvalidOperationException`. Read how `LobbySession` calls `FindMap` (around line 380), and how the existing tests build a `HostedLobby`.
     - Start `StartMatchAsync` in a loop, as the client does. Then send one `LobbyMapRequest` from the host player's own client.
     - The client receives `RequestRejected(LobbyRefused, <the lobby fault sentence>)`.
     - A later ordinary request, such as a name change or a chat line, still gets its normal answer.
   - **Faults that come back keep the lobby up.** Send seven map requests, one at a time, each answered by a fault. Each one brings the lobby sentence, the loop of `StartMatchAsync` never throws, and a chat line after the seventh is still answered.
   - **The sixth fault is logged without a stack.** In the `SharedLogger` collection, with the log captured: after six faults, the captured lines hold five "The lobby failed" lines with a stack and one "The lobby failed again (InvalidOperationException)" line. Filter the captured lines by these texts, because the lobby logs other lines too.
   - **A build that fails names the log.** No test of a failed build exists today (a search of the tests for "could not be started" and "Nothing was changed" finds none), so write one. Make a lobby whose start cannot be built, for example a map whose `LoadMap` throws `InvalidOperationException` with a made-up path in its message, and start it. The players read "The match could not be started. Nothing was changed. The host's log has the details.", the lobby goes on, and with the log captured the "The match could not be built" line holds the exception's type and a stack frame and not the made-up path.
   - Wait for the client's message as the existing lobby tests do, never for a fixed time.
6. Docs:
   - `doc/multiplayer-v1.md`, line 301 ("When that fails, everybody stays in the lobby and reads why in one sentence"): add the log, and that a fault in the lobby's own handling also leaves everybody in the lobby with one sentence, each time.
   - `doc/ux/network-lobby.md`: the two sentences, with a Known Deviation.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~HostedGame|FullyQualifiedName~Lobby|FullyQualifiedName~DedicatedHost)"` and the guardrails.

### Phase 5: Door Problems Reach the Player

**Goal:** a port that can't be opened, a listener that broke, and a door request that failed each give one sentence. The console and dedicated host print a sentence instead of a stack trace.

1. New `AgentWars.Host/Transports/ListenTexts.cs`, a static class with `public static string For(SocketError error, int port)`:
   - `AddressAlreadyInUse`: "Port {port} is already in use on this computer. Choose another port."
   - `AccessDenied`: "This computer does not let the host listen on port {port}. Choose another port."
   - anything else: "The host could not listen on port {port} ({error})."
   - The in-use sentence is the same text as `OpenToPlayersModel.PortBusy` in Presentation, which Host cannot reference and no test project sees together with it. Say so in the comments of both, so that a change to one is made to the other.
2. New `AgentWars.Host/Runner/ListenRefusedException.cs`, an exception with a sentence and an inner `SocketException`.
   - `HostMatch`, at both `new SocketListener(...)` lines, catches `SocketException` and throws `ListenRefusedException(ListenTexts.For(e.SocketErrorCode, options.Port), e)`.
   - `DedicatedHost.RunAsync` does the same around `game.OpenAsync`.
   - `Program` catches `ListenRefusedException` and logs `GameLog.Error("{0}", exception.Message)` with no stack, with exit code 1. Phase 6 moves this into the exit mapping.
3. `HostedGame` and `DoorKeeper`: when `AnswerOpenRequestAsync` fails, call `lobby.Tell(new RequestRejected(RejectionReason.LobbyRefused, "The door could not be changed. The host's log has the details."))` on the current lobby, after the log line it already writes. Log the `SocketErrorCode` for a `SocketException`, and the type for anything else.
4. The client: `AgentWars.Godot/Play/HostDoor.cs`.
   - In `Open`'s catch:
     - a `SocketException` with `SocketErrorCode == SocketError.AddressAlreadyInUse` gives `PortBusy` as today
     - a `SocketException` with `SocketError.AccessDenied` gives `OpenToPlayersPhase.Failed` with `ListenTexts.For(AccessDenied, port)` as its failure text, the console's sentence
     - any other exception gives `OpenToPlayersPhase.Failed` with `OpenToPlayersModel.OpenFailed`
     - log every failure with `GameLog.Error("The door could not be opened ({0})", <SocketErrorCode or type name>)`
   - Catch every exception except `OutOfMemoryException`, so that no fault reaches `Tick` unlogged.
   - In `Close`, catch the same way, log "The door could not be closed ({0})", and give `OpenToPlayersModel.CloseFailed`.
   - `Tick`'s fallback for a faulted task stays as a guard, and uses `OpenFailed`.
5. `AgentWars.Presentation/Network/OpenToPlayersModel.cs`: add `OpenFailed` ("The door could not be opened. The log has the details.") and `CloseFailed` ("The door could not be closed. The log has the details."). Test both in the model's existing test file.
6. `AgentWars.Godot/Play/HostLobbyDriver.cs`, `Tick`: when the door's state changes from open to closed and `game.DoorProblem` is not null, call `screen.ShowNotice(game.DoorProblem)` and keep the sentence for the door dialog's problem line through `door.Show`. Read how `door.Show` and `OpenToPlayersDialog.Apply` take a problem. Add at most 15 lines. Don't touch `NetworkLobbyScreen.cs` or `JoinFlow.cs`.
7. Tests:
   - `AgentWars.Host.Tests/Transports/ListenTextsTests.cs`: the three sentences. No sentence holds an address.
   - **A busy port is one sentence.** Hold a port with a `SocketListener` on port 0 on this computer, read the port it got, and make a second `SocketListener` on the same port inside the code path of `HostMatch`, or call the conversion directly if `HostMatch` can't be reached without a process. The result is a `ListenRefusedException` whose message is the in-use sentence. On some systems the error is `AccessDenied` rather than `AddressAlreadyInUse`, so accept either of those two sentences.
   - **A failed door request tells the lobby.** Make the reopening fail by closing the door, holding its last port with another listener, and then sending the open request from the lobby's client. The client gets the sentence. If the test can't hold the same port reliably on both systems, test `DoorKeeper` with a door that throws, and say so in your report.
8. Docs:
   - `doc/multiplayer-v1.md`, line 300: the host player reads the listener's sentence in the lobby.
   - The same document's dedicated-host section: a busy port prints one sentence and exits with 1.
   - `doc/ux/network-lobby.md`, which describes the Open to players dialog (no UX document holds "already in use" yet, so add the sentences rather than look for them): the new sentences and the lobby notice, with a Known Deviation.

**Verify:** `dotnet build`, then:

- `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~ListenTexts|FullyQualifiedName~HostedGame|FullyQualifiedName~HostedDoor|FullyQualifiedName~DedicatedHost|FullyQualifiedName~HostMatch)"`
- `dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~OpenToPlayers"`
- the guardrails
- `python tools/check_scene.py`

### Phase 6: The Program Never Crashes on a Known Problem

**Goal:** every way `AgentWars.Host` ends maps to one sentence and an exit code, in a class that tests can reach.

1. New `AgentWars.Host/Runner/ProgramExit.cs`, an `internal static class` with `public static int Report(Exception exception)`. It logs and returns:

   | Exception | Line | Code |
   |---|---|---|
   | `LoadRefusedException` | today's two lines | 2 |
   | `JoinRefusedException` | today's line | 1 |
   | `ListenRefusedException` | `GameLog.Error("{0}", message)` | 1 |
   | `OperationCanceledException` | `GameLog.Info("The match was cancelled")`, with no stack | 1 |
   | marked by `LoggedFaults` | `GameLog.Info("The program stops because of the fault logged above")` | 1 |
   | anything else | `GameLog.Error(exception, "The match failed")` | 1 |

   Test the rows in this order, because `LoadRefusedException` is a `FormatException`, `JoinRefusedException` and the dedicated host's failed-run exception are `InvalidOperationException`s, and the dedicated host's exception is marked. `Program.cs` calls it from one `catch (Exception exception)`. The exit codes don't change, and `doc/multiplayer-v1.md` (lines 343 and 350 to 352) already lists them.
2. `AgentWars.Host/Runner/PackFolders.cs`:
   - `Check`: wrap `GameMapLoader.ReadSummary` (around line 91) and turn `InvalidDataException`, `ArgumentException` and `IOException` into `FormatException($"The packs of {options.MapId} cannot be read ({exception.GetType().Name}).")`.
   - The existing message at lines 78 to 81 ("…cannot be read: {exception.Message}") gets the same type-only form, because the message can hold a path.
   - Program's first `catch (FormatException)` then gives exit code 2 for both.
3. Tests:
   - `AgentWars.Host.Tests/Runner/ProgramExitTests.cs`: each row of the table gives its code and its line, and the marked and cancelled rows write no stack trace (the captured line holds no `"   at "`). Use the repository's way of capturing the log, in the `SharedLogger` collection.
   - `PackFolders`: a map folder whose summary file is damaged gives the `FormatException` with the type-only text. Read the existing `PackFolders` or `RunnerOptions` tests to see how they make a pack folder. Make the damaged copy in a temporary folder, never in `data/generated`.
4. Docs: `doc/multiplayer-v1.md`, the dedicated host's ends. A stop asked for is one line and no stack, and a damaged pack is a bad start with code 2. Check whether `AGENTS.md` (the `dedicated` bullet) says anything that is now wrong.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~ProgramExit|FullyQualifiedName~PackFolders|FullyQualifiedName~RunnerOptions|FullyQualifiedName~DedicatedOptions)"` and the guardrails.

### Phase 7: Shared Log Rules Move to Core

**Goal:** the host can use the client's rules for the time, the hidden home folder, the version and the header. The client's log stays exactly the same.

1. Move `AgentWars.Presentation/Diagnostics/LogLines.cs` and `BuildVersion.cs` to `AgentWars.Core/Logging/`, with the namespace `AgentWars.Core.Logging`. Move them, don't copy, because rule 06 allows one copy only. Update every user: `GodotLogSink`, `ClientDiagnostics`, `TitleModel`, `AboutTexts` and any other that a build error shows.
2. Move their tests, `LogLinesTests.cs` and `BuildVersionTests.cs`, to `AgentWars.Core.Tests/Logging/` unchanged, apart from the namespace.
3. Add a row to `tools/history_scan/allowed.tsv` for the new path of `LogLinesTests.cs`. Use the kind `home-folder-path` and the same reason as the existing row. Leave the old row, because the history still holds the old path.
4. New `AgentWars.Core/Logging/LogHeaders.cs`, as described in Design (The Host's Log). `AgentWars.Presentation/Diagnostics/LogHeader.Line` builds its fact list and calls it. `LogHeaderTests` must pass unchanged.
5. Tests: `AgentWars.Core.Tests/Logging/LogHeadersTests.cs`:
   - the exact line for a version, a fixed `DateTimeOffset` with a `+01:00` offset and three facts
   - the development-build wording for a null version
   - no `\n` in the line
6. Docs: `doc/architecture-v1.md`. The `Diagnostics` bullet (line 88) no longer lists the time, the hidden home folder and the version. They are now in Core's logger, and the Core bullet (line 45) says so.

**Verify:** `dotnet build`, then:

- `dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~Logging"`
- `dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~Diagnostics|FullyQualifiedName~TitleModel|FullyQualifiedName~AboutTexts"`
- the guardrails
- `python tools/check_scene.py`, because the client changed

### Phase 8: The Host's Log Has Times, a Header and a File

**Goal:** the console program's log reads like the client's, and `local`, `host` and `dedicated` keep it in a file that the operator can find.

1. New `AgentWars.Host/Runner/HostLogFile.cs`, a `public sealed class HostLogFile : IDisposable`:
   - `public static HostLogFile? Open(string folder, DateTimeOffset now, int processId)` makes the folder, cleans out the old files and opens the new one, as Design says. It returns null after it logs the console line when it can't.
   - `public string Path { get; }`.
   - `public bool TryWrite(string line)` appends the line and `\n` under a lock. On an exception it closes the file and returns false from then on.
   - `Dispose` closes the file.
   - It never throws after `Open`.
2. New `AgentWars.Host/Runner/HostLogSink.cs`, an `ILogSink`:
   - It takes the console sink (`ConsoleLogSink`, unchanged), an optional `HostLogFile`, the home folder and whether to ignore case.
   - `Write` builds `LogLines.Stamp(DateTimeOffset.Now, LogLines.Redact(line, home, ignoreCase))` once, and writes it to the console sink and to the file.
   - When the file write fails for the first time, it writes "The log file could not be written, so the log goes to the console only" to the console sink alone. Never call `GameLog` from inside the sink.
3. New `AgentWars.Host/Runner/LogsFolder.cs`, the default folder `AgentWars/logs` under `Environment.SpecialFolder.LocalApplicationData`, in the style of `MatchesFolder`.
4. `--logs <folder>`:
   - `RunnerOptions` gets `LogsFolder`, parsed like `--matches` for `local`, `host` and `dedicated`. `join` refuses it with the existing unknown-option sentence.
   - `DedicatedOptions` takes it too.
   - Add it to `RunnerOptions.UsageText`.
   - Tests in `RunnerOptionsTests` and `DedicatedOptionsTests`: parsed, refused for `join`, refused twice.
5. New `AgentWars.Host/Runner/HostDiagnostics.cs`:
   - `public static void Begin()`, the first thing `Program` does: configure `GameLog` with a `HostLogSink` that has no file, and subscribe the two unhandled-error handlers from Design.
   - `public static HostLogFile? Start(RunnerOptions options)`, after parsing:
     - open the file for the three modes, in `options.LogsFolder` or the default
     - configure `GameLog` with the options' level and the sink with the file
     - log the header line through `LogHeaders.Line` and then "The log file is {0}"
   - `Program` disposes the file in its `finally`.
6. Every test and tool that starts the host program passes `--logs` with its own temporary folder. Search the tests for `"--matches"`, which lists `TwoProcess*Tests`, `ExitCodeTests` and `DedicatedHostTests`, and edit the ones that start a process. Edit `tools/play_matrix.py` near line 176, and its unit test in `tools/tests/test_play_matrix.py` if it checks the command. Change no test's meaning. Don't run the `TwoProcess` tests here. Do run `python -m unittest tools.tests.test_play_matrix`.
   - **Readers of the output** (see Design, The Host's Log). `AgentWars.Host.Tests/Support/ChildProcess.cs` removes a leading time stamp (`^\d\d:\d\d:\d\d\.\d{3} `, a `[GeneratedRegex]`) from each line before it stores the line in `Output` and in the channel that `WaitForLineAsync` reads, and keeps the raw lines in a second property, such as `RawOutput`. Then every existing `StartsWith`, `Contains` and port cut works unchanged, and no test changes its meaning.
   - `ExitCodeTests`' run of a `local` match also asserts that its raw lines start with the time stamp, that a `host-*.log` file is in its `--logs` folder, and that the file holds the header line.
   - `tools/play_matrix.py`: `FINISHED_LINE` takes an optional stamp, `^(?:\d\d:\d\d:\d\d\.\d{3} )?Match finished after (\d+) turns?\s*$`. Add a stamped line to its unit test.
   - Search the tests and `tools/` again for other readers of the host program's lines (`Output`, `WaitForLineAsync`, `stdout`) and treat each the same way.
7. Tests:
   - `AgentWars.Host.Tests/Runner/HostLogFileTests.cs`, in a temporary folder:
     - the name pattern
     - with six old `host-*.log` files, `Open` leaves the newest four, and five in all with the new one
     - other files in the folder are untouched
     - a folder path that is an existing file gives null and one console line (it logs through `GameLog`, so this class is in the `SharedLogger` collection)
     - two lines written are read back with `\n` and no BOM
     - the file can be read while it is open
   - `HostLogSinkTests.cs`:
     - with a made-up home folder, a line that holds it is written with `~` to both outputs, and starts with a time matching `^\d\d:\d\d:\d\d\.\d{3} `
     - a sink whose file fails still writes to the console
     - Capture the console through a test `ConsoleLogSink` stand-in if the sink takes an `ILogSink`, which is better than redirecting `Console`. If it needs `ConsoleLogSink` itself, give the sink an `ILogSink` for the console part instead.
   - Add `tools/history_scan/allowed.tsv` rows for the new test files that hold made-up home folders, with the kind `home-folder-path` and the reason "Made-up home folders that test how the host hides the home folder in its log."
8. Docs:
   - `doc/architecture-v1.md`: a short paragraph near the logger's or the runner's description. It covers the console's time and `~`, the header line, the file and its folder, the newest five, `--logs`, and the two unhandled-error handlers.
   - `doc/multiplayer-v1.md`, Dedicated Hosts: where the log is, and that the start prints the path.
   - `AGENTS.md`: the `--logs <folder>` option in the `local`, `host` and `dedicated` bullets. Say there that tests and checks pass a temporary folder, as they do for `--matches`.
   - `README.md`, Reporting a problem: a person who runs the host program attaches the newest `host-*.log` from `%LOCALAPPDATA%\AgentWars\logs`.
   - `doc/release-checklist.md`: the release notes' **The log** line says the same in one sentence.

**Verify:** `dotnet build`, then:

- `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~HostLog|FullyQualifiedName~RunnerOptions|FullyQualifiedName~DedicatedOptions|FullyQualifiedName~ProgramExit)"`
- `python -m unittest tools.tests.test_play_matrix`
- the guardrails
- `dotnet build` of the test project that holds the `TwoProcess` tests, so their edits compile
- not `ExitCodeTests`, which is in the `TwoProcess` category, so the final review runs it with the rest

### Phase 9: Model Failures in the Log of Console Hosts

**Goal:** a console or dedicated host's log says when a model call failed, for example a bad key, no credits or a time-out. The client and guests are unchanged.

1. `AgentWars.Host/Commanders/CommanderStatusBoard.cs`: add `public bool LogsFailures { get; init; }`.
   - When it is true, `Line` with `isError` true writes `GameLog.Info("Commander of seat {0}: {1}", <seat number or "none">, text)`.
   - `Stopped` writes `GameLog.Info("{0}", sentence)`.
   - Both still post to the news.
   - The texts are fixed sentences, redacted at their source (see the `CommanderNews` bullet of `doc/architecture-v1.md`). Read `SeatWatcher` and `RedactingConsultWatcher` to confirm that before you log them. If any path can bring an unredacted line, pass it through the same `ApiKey.Redact` at the board, and say so in your report.
2. Set `LogsFailures = true` where no screen reads the news:
   - `ModelWiring.cs` lines 111 and 161, the console's `local` and `host` with models
   - `MatchBuilder.cs` line 128 when `parts.Dedicated`
   - `MatchRunner.cs` line 93's fallback board, for symmetry
   - Leave `LocalMatch.cs` and the non-dedicated hosted game alone, because the client shows those lines.
3. Tests in a new `AgentWars.Host.Tests/Commanders/CommanderStatusBoardLogTests.cs`, with the log captured:
   - a board with `LogsFailures` logs an error line and a stop sentence, and still posts both
   - a board without it logs nothing
   - a line that is not an error is not logged
4. Docs: `doc/architecture-v1.md`, the `CommanderNews` bullet (line 137). A console or dedicated host also writes the error lines and stop sentences to its log. Also `doc/ux/ai-activity-log.md` if it says where those lines go.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~CommanderStatusBoard|FullyQualifiedName~ModelWiring|FullyQualifiedName~MatchBuilder)"`.

### Phase 10: A Failed Secure Connection Is Named

**Goal:** a joining player whose connection reached something that is not an Agent Wars host reads that, and not "No host answered at that address."

1. `AgentWars.Host/Clients/RemoteTexts.cs`: `public const string NotSecure = "Something answered at that address, but a secure connection could not be set up. It may not be an Agent Wars host.";`
2. `AgentWars.Host/Clients/RemoteConnection.cs`, around line 155: catch `SecureChannelException` before the shared catch and end with `NotSecure`. Change nothing else, and add 4 lines at most.
3. Test in a new `AgentWars.Host.Tests/Clients/RemoteConnectionSecureTests.cs`:
   - Use a plain `TcpListener` on the loopback address and port 0 that accepts one client, writes a line of plain text and closes.
   - Connecting there ends with `NotSecure`.
   - Read `SecureChannelTests` first for how it makes a handshake fail. If the failure comes back as another exception type on one system, stop and report it rather than widening the catch.
4. Docs: `doc/ux/join-screen.md` gets the sentence, with a Known Deviation. No document holds "No host answered" yet, so add the failure sentences where the screen's status texts are listed.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&(FullyQualifiedName~RemoteConnection|FullyQualifiedName~RemoteTexts)"`.

### Phase 11: Status Lines and a Last Search

**Goal:** the documents say that the host's error paths are built, and nothing that the earlier phases changed is still described the old way.

1. `doc/devleopment-plan-godot-v2.md`, the G8.1 row: replace "The rest of the host's error paths wait" with one or two sentences, dated the day you finish:
   - the host's faults end a match or a lobby step with a sentence that points to the log
   - guests read that an error on the host ended the match
   - the console and dedicated host keep a log file with times and a header
   - console hosts log model failures

   Keep the edit to that row, because the other branch shares this file.
2. `AGENTS.md`, The Project: change a sentence only if it says that something this plan built is missing.
3. Search `doc/`, `README.md` and `AGENTS.md` for:
   - "The host has stopped"
   - "hostStopped"
   - "could not be started. Nothing was changed"
   - "already in use"
   - "No host answered"
   - "The match failed"
   - "ConsoleLogSink"
   - "LogLines"
   - "goodbye"

   Fix anything that the earlier phases left wrong.
4. Read each edited paragraph once against **How to Write `doc/` Changes** in `doc/README.md`.

**Verify:** no code changed, so `dotnet build` is enough.

---

## After the Phases

- **The try stage** starts the programs, with `AGENT_WARS_OPENROUTER_KEY` removed from each one's environment, `APPDATA` and `LOCALAPPDATA` set to scratch folders for the client, and `--matches` and `--logs` set to scratch folders for the host. It checks:
  - **The log file.** `dotnet run --project AgentWars.Host -- local --seats ai,ai --map western_europe --turns 2 --matches <scratch> --logs <scratch>` writes a `host-*.log` with the header, timed lines and `~` for the home folder. Six runs leave five files.
  - **A busy port.** Start a `host` on a port, and a second `host` on the same port. The second prints one sentence and exits with 1.
  - **The client's door.** Open to players on a port that another program holds. The dialog shows the in-use sentence.
  - **A guest at the close.** With the client hosting and a console `join` signing in, close the host as the join signs in. Try a few times. The join prints the goodbye's sentence, or signs in normally, and never only "The connection to the host was lost."
  - If a run needs a fault on purpose, use only the tests' seams. Never change the code to try it.
- **The final review stage** runs every suite, the `TwoProcess` tests included, and `python tools/check_scene.py`. The `TwoProcess` tests are the first run of the time-stamped output through `ChildProcess`, so a failure there points first at Phase 8's stamp removal.
- **Left out on purpose:** see the decisions log.
  - Connections that the host cuts off for a bad message, a full queue or a lost heartbeat get no goodbye. A seated guest reconnects.
  - Real key storage on Linux and macOS waits for their downloads.
  - There is no macOS check machine.
  - No report is ever sent over the network.
