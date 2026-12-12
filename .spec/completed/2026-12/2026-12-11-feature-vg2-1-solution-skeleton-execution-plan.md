# Execution Plan: Solution Skeleton, Seats and the Host Loop

## Goal

Deliver Milestone G2.1 of `doc/devleopment-plan-godot-v2.md`: the port's solution, a host that runs two to four human and AI seats through ready, commit and resolve with one view per seat, and a console program that plays ten turns in one process or across two processes over a socket.

It must answer the milestone's two claims:

1. Adding a seat, human or AI, needs no change outside the seat list.
2. A client never receives state its seat may not see.

Read the decisions log (`.spec/2026-12-11-feature-vg2-1-solution-skeleton-decisions.md`) first. Its `User` rows are binding.

### Out of Scope

- Reference game rules, H3, maps, recordings, replayed random draws, persistence, and model calls.
- The turn timer, the "Pause and ask the host" option, handing a seat to an AI, chat, and battles.
- Play between machines, sign-in, and reconnect logic in clients. A seat can be reclaimed, but no client retries by itself.
- The naming check, `.editorconfig`, and the check that keeps Godot out of the core.
- Any real Godot screen.
- An actor framework, message bus, or dependency injection container.

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs a full orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. The code in the **Appendix** leaves comments out only to save space. Copied without them, it breaks the rule.
2. Commit only if your run's instructions permit it, one commit per phase. Never put phase numbers from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G2.1 out of code, comments and configuration.
3. Put one main type in each file, with the same name, and make the namespace match the folder. The Appendix sometimes shows several types in one block; split them.
4. Log as rule 2 says: debug on each public method call, trace on getter-style methods, error with the exception object in each `catch`. Pass values as arguments, never as an interpolated string. Tests don't log.
5. In backend code, put `.ConfigureAwait(false)` on every `await`. In tests, leave it out.
6. Run targeted checks only: `dotnet build`, then `dotnet test` on the one test project the phase names. Don't run `dotnet test` on the solution, and don't run the two-process tests. The final review does both.
7. Keep temporary files in your scratchpad. Stop only processes you started.
8. Count the events defined in `doc/agent-effectiveness.md` as you work. Fill in the phase's row before you commit, because a later run can't see your counts. Leave the hours blank.
9. If code must differ from this plan, make the change, then log it as a decision.

### Commands

Run these in PowerShell from the repository root. The client commands exist from Phase 2 on.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Core.Tests
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

Below, **build**, **core tests**, **host tests**, **import** and **load check** mean lines 2 to 6.

### Facts Checked While Planning

A throwaway prototype of this design was built and run on this machine on December 11, 2026. Trust these over older examples.

| Fact | Consequence |
|---|---|
| Godot 4.7.2 builds, imports and loads a `net10.0` project on SDK 10.0.102 | `net10.0` everywhere, which is C# 14 |
| The Godot project can reference `AgentWars.Host` although that project is an executable, and loads its types at run time | No separate runner project is needed. A Godot export wasn't tested |
| `Directory.Build.props` is read from the nearest folder only, and HexToy has its own | A file at the repository root doesn't change HexToy. Don't add `Directory.Packages.props` at the root, because HexToy would pick it up |
| `dotnet test` needs the package `xunit.v3.mtp-off`, not `xunit.v3`, on SDK 10 | Use the versions in Phase 1 |
| A test project with no tests passes with the message "No test is available" | Check the passed count, not only the exit code |
| `System.Text.Json` writes the `kind` field only when the static type is the base record | Always encode as `ClientMessage` or `HostMessage`, never as a derived type |
| The codec options in the Appendix reject a missing or null field, but accept a null entry inside a list | The order check must reject null entries, or one client could crash the host |
| Two records that hold an `ImmutableArray` are equal only when they share the same array | In tests, compare the arrays' contents, not whole views or envelopes |
| Closing a socket that still has unread data can discard what was sent last | At the end, the host sends, then waits up to 2 seconds for each client to close first. `ScriptedPlayer` closes its transport when it finishes, or every match would end 2 seconds late |
| Building `AgentWars.Host.Tests` copies a runnable `AgentWars.Host.dll` beside the tests | The two-process test starts `dotnet AgentWars.Host.dll` from `AppContext.BaseDirectory` |
| On Windows, a client that connects and resets before it is accepted makes the next accept throw `SocketException` with `ConnectionReset` | `SocketListener.AcceptAsync` skips that client and keeps listening, so one bad client can't end the match |
| A seat can be reclaimed while its old orders still count, so the turn can resolve before the new client's Ready arrives. A trial with the first `ScriptedPlayer` failed this way 198 times in 200 | `ScriptedPlayer` ignores a `StaleTurn` rejection, because the host has already sent it the newer view |
| CA1001 fails a class that keeps a `CancellationTokenSource` and isn't disposable | `ClientConnection` implements `IAsyncDisposable` |

## Design

### Projects

```text
AgentWars.slnx
Directory.Build.props
THIRD-PARTY-NOTICES.md
tools/check_scene.py
AgentWars.Core/           Logging, Seats, Randomness, State, Orders, Turns, Views, Commanders
AgentWars.Core.Tests/
AgentWars.Host/           Protocol, Transports, Sessions, Clients, Runner, Program.cs
AgentWars.Host.Tests/
AgentWars.Presentation/   empty shell
AgentWars.Godot/          one scene that logs a ready line
```

References go one way: Host and Presentation to Core, and Godot to Host and Presentation.

### Who Runs What

`HostSession.RunAsync` is the only code that touches the game state. It reads one bounded queue of session events and handles them one at a time, so nothing needs a lock.

| Task | What it does | How it reaches the session |
|---|---|---|
| Session loop | Seat claims, commitments, resolution, views | Reads the queue |
| One reader per client | Receives requests | Posts `RequestReceived`, then `ClientDropped` when the connection ends |
| One writer per client | Sends what the session queued for that client | Never posts. On failure it cancels the connection, which ends the reader |
| One consultation per AI seat per turn | Runs the commander against its deadline | Posts `ConsultationSettled` |

A slow client must never stall the loop. `ClientConnection.Send` only queues, and a full queue cuts that client off.

### The Loop's Rules

- The first turn waits until every human seat has been claimed once. Otherwise the turns would run out before anyone joined.
- A turn resolves when every seat has committed or is a vacant human seat.
- Ready carries the seat's orders. Sending it again replaces them. Un-ready withdraws them. Both name the turn, and a wrong turn is rejected.
- When a client drops, its seat is vacant at once. Orders it had already committed still count for that turn. Otherwise the seat gives no orders. If every human leaves, the match runs on.
- Any client may claim a vacant human seat. It gets the current view.
- A consultation that times out, fails or returns illegal orders counts as a commitment with no orders.
- The host decides which seat a request is for from the connection. Requests other than a claim never name a seat.
- A rejected request changes nothing and goes back only to its sender. The text never says whether a hidden unit exists.
- After the last turn, each seated client gets `MatchEnded` with its own final view, not another planning view.

### The Stub Game

- The line has 6 cells per seat, numbered from 0. The seat at index `i` starts with three units on cells `6i + 1` to `6i + 3`, named like `seat2-unit1`. Units may share a cell.
- An order moves one unit exactly one cell. A unit gets at most one order each turn.
- Resolution draws once every turn: `1 + floor(next * 6)`. On a 1, a storm stops every move that turn. Everyone sees the roll.
- A seat sees its own units, and any enemy within one cell of one of them.

Mark the stub types in their orienting comments as stand-ins for the real rules.

## Phase 1: Create the Solution and the Logger

**Purpose:** every project builds under strict settings, and the one logger exists before any code needs it.

1. Create `Directory.Build.props` at the root with `TargetFramework` `net10.0`, `Nullable` and `ImplicitUsings` `enable`, `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` `true`, and `AnalysisLevel` `latest-recommended`.
2. Create these projects:
   - `AgentWars.Core` and `AgentWars.Presentation` as plain `Microsoft.NET.Sdk` libraries. Presentation references Core and has no source files yet.
   - `AgentWars.Host` with `OutputType` `Exe`, referencing Core.
   - `AgentWars.Core.Tests` and `AgentWars.Host.Tests`, each with `OutputType` `Exe`, `IsPackable` `false`, a global `Using` of `Xunit`, a reference to its project, and the packages `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.v3.mtp-off` 4.0.4 and `xunit.runner.visualstudio` 4.0.2 (with `PrivateAssets="all"`).
3. Run `dotnet new sln -n AgentWars --format slnx`, then `dotnet sln add` for each project.
4. In `AgentWars.Core/Logging`, add `LogLevel` (`Trace`, `Debug`, `Info`, `Error`), `ILogSink` and the static class `GameLog` from the Appendix. With no sink set, nothing is written.
5. Add `ConsoleLogSink` in `AgentWars.Host/Runner`. It writes errors to standard error and everything else to standard output. It is the only host file that may call `Console` output methods. Make it `public`: the Godot client names it in Phase 2. In general, a type is `public` only when another assembly or a test project uses it, and `internal` otherwise.
6. Add a placeholder `Program.cs` that sets the sink and logs one line. Phase 7 replaces it.
7. Add `GameLogTests`. Put it in an xUnit collection marked `DisableParallelization = true`, because the logger is shared, and reset the sink after each test. Cover:
   - a message below the minimum isn't written or formatted (pass an argument whose `ToString` throws);
   - numbers format the same under a culture with decimal commas;
   - braces in a message with no arguments are kept;
   - an error line includes the exception.
8. Add `*.csproj.old` to the root `.gitignore`. Godot's import can leave one behind.
9. Update documents:
   - Rule 2: replace the "The logger does not exist yet" paragraph with the type `AgentWars.Core.Logging.GameLog`, its path, and that each program sets a sink at startup.
   - `AGENTS.md`: correct "no port code exists yet", "once the solution exists" and "the port's own solution does not exist yet", and add the commands above that now exist, with what the `TwoProcess` category is for.
   - `README.md` and `doc/README.md`: the status lines, and the "Nothing built yet" cells of the architecture and multiplayer rows.
   - The status lines at the top of `doc/architecture-v1.md` and `doc/multiplayer-v1.md`. Say that the solution exists and the host loop is being built. Phase 9 settles the wording.
   - `doc/licensing-and-data-v1.md`, Tools That Do Not Ship: the same test packages are now used by the port's own test projects.
   - `doc/agent-effectiveness.md`: rename the last section to `## G0.2 Hypothesis`, and add `## G2.1 Solution Skeleton and Host Loop` after it, with the same columns and one row for each task: solution and logger, Godot shell, seats and stub game, views and commanders, protocol and in-process transport, host session, console runner, socket transport and two processes, documentation. Fill in the first row and put `Not recorded` in the others until they are done.

**Verify:** build with no warnings, core tests pass with a nonzero count, and `git status` shows no `bin` or `obj` files.

**Suggested commit:** "Create the port's solution with strict analysis and one logger".

## Phase 2: Add the Godot Shell and Load Check

**Purpose:** prove that the whole reference graph loads in the engine before more code depends on it.

1. Create `AgentWars.Godot/AgentWars.Godot.csproj` with SDK `Godot.NET.Sdk/4.7.2`, `TargetFramework` `net10.0` (rule 17 needs it in this file), `EnableDynamicLoading` `true`, and references to Host and Presentation. Add it to the solution.
2. Create `project.godot`:

   ```ini
   config_version=5

   [application]

   config/name="Agent Wars"
   run/main_scene="res://Main.tscn"
   config/features=PackedStringArray("4.7", "C#", "Forward Plus")

   [dotnet]

   project/assembly_name="AgentWars.Godot"
   ```

3. Create `Main.tscn` with one `Node3D` named `Main` that uses `res://Main.cs`.
4. Create `GodotLogSink.cs`. Errors go to `GD.PushError` and everything else to `GD.Print`. It is the only client file that may call them.
5. Create `Main.cs`, a `sealed partial` class deriving from `Node3D`. `_Ready` sets the sink, then logs `Agent Wars client ready with {0}`, passing `typeof(ConsoleLogSink).Assembly.GetName().Name`. Naming a host type makes the engine load the host assembly. In both files, write `using Godot;` at the top of the file and avoid qualified `Godot.` names.
6. Create `tools/check_scene.py`. Use `learning/HexToy/check_scene.py` as a model, but don't import it. It must:
   - find `AgentWars.Godot` relative to its own file, and exit 1 with a clear message when `GODOT_PATH` is unset;
   - run the client headless with `--quit-after 120` and a 60-second limit, and read both streams as UTF-8 with replacement;
   - print both streams, and exit 1 on a nonzero code, a timeout, a missing `Agent Wars client ready with AgentWars.Host`, or a line that starts with `ERROR:`, `SCRIPT ERROR:`, `USER ERROR:`, `WARNING:` or `USER WARNING:`.
7. Build, then import. Keep the `.cs.uid` files that import writes.
8. Create `THIRD-PARTY-NOTICES.md`, because `GodotSharp` 4.7.2 (MIT) is the first package that ships. Copy the license text and copyright lines from `LICENSE.txt` at Godot's `4.7.2-stable` tag; don't write them from memory. Say that a release must also carry the engine's `COPYRIGHT.txt` and the .NET notices, as `doc/licensing-and-data-v1.md` requires. Mention the file in the licensing document and in the License section of `README.md`.
9. Add the import and load check commands to `AGENTS.md`, and the load check to the `tools/` row of the architecture document's layout table. Fill in the effectiveness row.

**Verify:** build, import, load check. Then throw from `Main._Ready`, rebuild, and confirm that the load check fails. Undo it, rebuild, and confirm that it passes. No `.csproj.old` appears. Don't count the deliberate failure.

**Suggested commit:** "Add an empty Godot client and a check that it loads".

## Phase 3: Add Seats, the Stub Game and Turn Resolution

**Purpose:** settle the pure rules before anything is asynchronous.

Add to `AgentWars.Core`:

| Folder | Type | Contract |
|---|---|---|
| Seats | `SeatKind` | `Human`, `Ai` |
| Seats | `SeatId` | `readonly record struct` around a number from 1 to 4. The constructor throws outside that range. `Number` returns it. `ToString` gives `seat1`. `TryParse` returns null for anything but those four exact strings |
| Seats | `Seat(SeatId Id, SeatKind Kind, string Nickname)` | Immutable. The map side and commander settings come later |
| Seats | `SeatList` | `sealed`. `MinSeats` is 2 and `MaxSeats` is 4. `Create(params IEnumerable<SeatKind>)` numbers seats from 1 with nicknames `Player 1` and so on, and throws `ArgumentException` for a wrong count. `Seats` is an `ImmutableArray<Seat>`. `Find(id)` returns null for a seat not in the match |
| Randomness | `IRandomSource` | `double NextDouble()`, at least 0 and below 1 |
| Randomness | `SeededRandomSource(uint seed)` | The reference's mulberry32 generator, in the Appendix |
| State | `GameUnit(string Id, SeatId Owner, int Cell)` | Immutable |
| State | `GameState(int TurnNumber, int CellCount, ImmutableArray<GameUnit> Units, int? LastRoll)` | Immutable. `LastRoll` is null before the first resolution |
| State | `StubScenario` | `CreateInitialState(SeatList)`, as under **The Stub Game** |
| Orders | `MoveOrder(string UnitId, int ToCell)` | Immutable |
| Orders | `OrderEnvelope(SeatId Seat, int TurnNumber, ImmutableArray<MoveOrder> Orders)` | One seat's orders for one turn, with `Empty(seat, turnNumber)` |
| Orders | `OrderGuards` | `FindProblem(state, envelope)` returns null, or one sentence |
| Turns | `TurnResolution` | `Resolve(state, envelopes, random)` returns the next state |

`OrderGuards.FindProblem` checks, in this order:

1. The list is missing (`IsDefault`) or holds a null entry. Nothing else may touch the list first.
2. The turn is wrong.
3. A unit has two orders.
4. The seat doesn't own the unit. Give the same text whether the unit belongs to someone else or doesn't exist, and don't repeat the sent ID, because it can be long and untrusted.
5. The cell is off the line, or isn't exactly one step away. Subtract as `long`, because the sent cell can be any integer.

`TurnResolution.Resolve` throws `ArgumentException` for an envelope with a problem. It draws exactly once, even when nobody moves, and keeps the order of `Units`.

**Core tests:**

- Seat counts 1 and 5 throw, counts 2 to 4 work, and `SeatId` parses `seat4` but not `seat5`, `SEAT1` or null.
- Seed 1 gives draws that, multiplied by 4294967296, equal 2693262067, 11749833, 2265367787 and 4213581821. Seed 4294967295 gives 3850105811, 813802916, 3073704848 and 4054706436. These came from running the reference's algorithm in Node. Never change them to make a test pass.
- The starting units for two and four seats.
- Each order problem, including that another seat's unit and an unknown unit give identical text.
- Two seats' moves apply together, a roll of 1 stops them, and one draw is used each time. Use a small scripted `IRandomSource` in the test project.

**Verify:** build and core tests.

**Suggested commit:** "Add the seat list and a small stub game that resolves turns".

## Phase 4: Add Seat Views and Commanders

**Purpose:** enforce fog where the data is made, and settle how a consultation ends.

| Folder | Type | Contract |
|---|---|---|
| Views | `SeatView(SeatId Seat, int TurnNumber, int CellCount, ImmutableArray<GameUnit> OwnUnits, ImmutableArray<GameUnit> VisibleEnemyUnits, int? LastRoll)` | Immutable, and holds nothing the seat can't see |
| Views | `SeatViewProjection` | `ProjectFor(state, seat)`, with `SightRange` 1 |
| Commanders | `ICommander` | `Task<ImmutableArray<MoveOrder>> PlanAsync(SeatView view, CancellationToken)`. It gets a view, never the state |
| Commanders | `StubOrderScript` | `ChooseOrders(view)`: take own unit `(TurnNumber - 1) % OwnUnits.Length` and move it one cell toward `CellCount / 2`, or give no order if it is there. Return no orders when the seat has no units |
| Commanders | `ScriptedCommander(TimeSpan thinkingTime)` | Waits, then uses the script |
| Commanders | `CommanderPool(ICommander commander, TimeSpan deadline)` | `ConsultAsync(view, cancellationToken)`, in the Appendix |

`CommanderPool` must settle at its deadline even if the commander ignores its token. A timeout or failure gives an empty envelope and an error log. Only the caller's own cancellation is thrown.

**Core tests:**

- An enemy at distance 1 is visible and one at distance 2 isn't. Sight from any own unit counts.
- The same state gives each of two seats only its own side of the fog.
- The pool returns the commander's orders, returns an empty envelope for a commander that never finishes and for one that throws, and throws when the caller cancels.

For the commander that never finishes, await a `TaskCompletionSource` nobody completes, with a 50 ms deadline.

**Verify:** build and core tests.

**Suggested commit:** "Give each seat its own view and each AI seat a commander with a deadline".

## Phase 5: Add the Protocol and the In-Process Transport

**Purpose:** fix what may cross the host and client boundary.

1. In `AgentWars.Host/Protocol`, add the messages. All are immutable records.

   | Direction | `kind` | Record |
   |---|---|---|
   | Client to host (`ClientMessage`) | `claimSeat` | `ClaimSeatRequest(SeatId Seat)` |
   | Client to host | `ready` | `ReadyRequest(int TurnNumber, ImmutableArray<MoveOrder> Orders)` |
   | Client to host | `unready` | `UnreadyRequest(int TurnNumber)` |
   | Host to client (`HostMessage`) | `seatView` | `SeatViewUpdate(SeatView View, ImmutableArray<SeatStatus> Seats)` |
   | Host to client | `rejected` | `RequestRejected(RejectionReason Reason, string Detail)` |
   | Host to client | `matchEnded` | `MatchEnded(SeatView FinalView)` |

   `SeatStatus(SeatId Seat, SeatKind Kind, string Nickname, SeatPhase Phase)` is public to every seat. `SeatPhase` is `Vacant`, `Planning` or `Ready`. `RejectionReason` is `UnknownSeat`, `SeatNotHuman`, `SeatTaken`, `AlreadySeated`, `NoSeat`, `StaleTurn` or `InvalidOrders`.

2. Add `SeatIdJsonConverter` and `MessageCodec` from the Appendix. Both base records carry `[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]` and one `[JsonDerivedType]` per message. `Decode` turns every bad input into a `FormatException`. Keep message text out of the log.
3. In `AgentWars.Host/Transports`, add `ITransport<TOutgoing, TIncoming>`, `InProcessTransport` and `InProcessConnection` from the Appendix. The contract:
   - one task sends and one task receives at a time;
   - `ReceiveAsync` returns null when the other side has closed, after everything it sent has been read;
   - disposing either end closes both directions, and sending after an orderly close of an in-process pair throws `IOException`. A socket may accept a send or two before it notices.

**Host tests:**

- `ReadyRequest` encodes to `{"kind":"ready","turnNumber":2,"orders":[{"unitId":"seat1-unit1","toCell":2}]}`, and a `SeatViewUpdate` survives encoding and decoding.
- Each of these throws `FormatException`: no `orders`, `orders` null, a null `unitId`, an unknown `kind`, no `kind`, `seat5`, a claim with no seat, `null`, and `xx`.
- The in-process pair carries messages both ways, delivers what was sent before a close and then returns null, and refuses a send after it.

**Verify:** build and host tests.

**Suggested commit:** "Define the host and client messages and an in-process transport".

## Phase 6: Add the Host Session

**Purpose:** the loop itself, with every seat a peer.

1. In `AgentWars.Host/Sessions`, add these from the Appendix. Only `HostSession` is public.

   | Type | Job |
   |---|---|
   | `SessionEvent` and its four records | What can reach the loop |
   | `TurnCommitments` | The envelopes committed for the current turn |
   | `SeatClaims` | Which client holds which seat, and which seats were ever claimed |
   | `ClientConnection` | One client's reader, writer and outgoing queue |
   | `HostSession` | The loop |

2. Add `ScriptedPlayer` in `AgentWars.Host/Clients`, from the Appendix. It owns the transport it is given and closes it however it ends. It claims a seat, readies once per turn with `StubOrderScript`, and returns its final view. A `StaleTurn` rejection is ignored, and any other rejection or an early close throws.
3. Don't special-case a seat or a count in the session. The only checks on a seat's kind are that AI seats are consulted and human seats can be claimed or vacant. If a seat count needs a code change, the milestone's first claim has failed: stop and report it.

**Host tests**, through public types only. Give every test a time limit with a linked token, so a fault can't hang the run. Put shared setup in a `SessionTestHarness` helper. Name each test file after the type it covers, as rule 3 says, and when `HostSessionTests` would pass 600 lines, move whole groups into files named for the type and the group, such as `HostSessionSeatListTests`, because every test needs its comment.

- **Seat lists:** one theory plays ten turns for human and AI, AI and AI, three humans, human with two AIs, and two humans with two AIs. Only the seat list differs. Every player and the session end after ten turns.
- **Same seed, same result:** two runs of the same human and AI list end with the same units and roll.
- **Hidden state:** three human clients ready with no orders for three turns. Encode every message each one receives. Every view contains the seat's own unit IDs, and no text contains another seat's, such as `seat2-unit`. No one moves, so no one is ever in sight.
- **Ready can be taken back:** with two humans, the first readies and un-readies, then the second readies. The second sees the first as `Planning`, and the turn doesn't advance until the first readies again.
- **Requests that change nothing:** each rejection reason. After an illegal order, the turn and the seat's phase are unchanged.
- **A dropped client:** its seat shows as `Vacant`, the other player's turns continue, and a new client claims it and gets the current turn.
- **A drop after Ready:** the committed move still happens. Wait until a view shows the seat as `Ready` before closing, because a close can overtake a request the host hasn't read. Choose a seed whose first roll isn't 1; seed 1 rolls a 4.
- **Reclaiming a seat that had committed:** while the other human is still planning, a `ScriptedPlayer` reclaims the seat, then the other human readies. The new player finishes the match.
- **A client that stops reading:** a test `ITransport` whose `SendAsync` waits until cancelled, and whose `ReceiveAsync` returns 400 claims for one seat, then waits until cancelled. It is cut off, its transport is disposed, and the other player finishes the match.
- **A commander that never finishes** doesn't stop an AI match.
- **Cancelling** the run ends it with `OperationCanceledException`, and clients receive null.

Wait for a view that satisfies a condition. Never wait by sleeping.

**Verify:** build, then run the host tests five times in a row, because timing faults may not show in one run.

**Suggested commit:** "Run seats through ready, commit and resolve in one host session".

## Phase 7: Add the Console Runner

**Purpose:** something a person can run and read.

1. Add `RunnerOptions` and `RunnerMode` in `AgentWars.Host/Runner`. `Parse(args)` returns immutable options or throws `FormatException` with a one-line reason. This phase builds only `local`, and Phase 8 adds the other two modes.

   | Mode | Options |
   |---|---|
   | `local` | `--seats human,ai` (default), `--turns 10`, `--seed 1` |
   | `host` | The same, plus `--port 47800`. Port 0 picks a free one |
   | `join` | `--seat 2` (required), `--port 47800` |

   All modes take `--log-level info`. Reject unknown options, a repeated option, a missing value, and any option the mode doesn't use. Parse numbers with the invariant culture, and accept only the names `human` and `ai` for seats, because `Enum.Parse` also accepts numbers. Accept only the logger's four level names in the same way.

   The mode is required and comes first. `--turns` is at least 1, `--seed` is a `uint`, and a port is at most 65535 and, for `join`, at least 1. A seat count that `SeatList` would refuse, or a `--seat` that `SeatId.TryParse` refuses after adding the `seat` prefix, is also a `FormatException`, so it ends with exit code 2 and not 1.

2. Add `MatchRunner`. In `local` mode it creates a session with a `SeededRandomSource` and a `CommanderPool` (20 ms thinking time, 5-second deadline), then attaches one `ScriptedPlayer` per human seat through `InProcessConnection`.
   - Await the session and the players with `await foreach (Task task in Task.WhenEach(tasks)) await task;`, so the first failure is seen at once. In a `finally`, cancel the rest and wait for them with `ConfigureAwaitOptions.SuppressThrowing`. A failed player must never leave the session waiting.
   - The session may have no human seat, such as `--seats ai,ai`. It then plays with no players.
   - Make `MatchRunner` public. Its run method returns the number of turns played, so a test can check it without reading the log.
   - Log one line per player in this process, `seat1 finished 10 turns`, and then `Match finished after 10 turns`. The number of turns is the final view's `TurnNumber - 1`, because a joiner doesn't know the turn limit. The two-process test reads these, so keep the text.
3. Replace `Program.cs`. It sets the sink, handles Ctrl+C by cancelling, and returns 0 when the match finishes, 1 on a failure or Ctrl+C, and 2 with a usage text for bad options. All output goes through `GameLog`.
4. Add the local command to `AGENTS.md`: `dotnet run --project AgentWars.Host -- local --seats human,ai,human`.

**Host tests:** defaults, a full valid line, and one case for each kind of rejection in step 1. Also run `MatchRunner` in `local` mode for `human,human` and for `human,ai,human`, and expect 10 turns from each. Don't test `Program.cs`.

**Verify:** build and host tests. Don't run the program by hand here, because that is a smoke test. The final review does it.

**Suggested commit:** "Play a ten-turn stub match from the console".

## Phase 8: Add the Socket Transport and Two Processes

**Purpose:** the same loop, unchanged, across a process boundary.

1. In `AgentWars.Host/Transports`, add `SocketLimits`, `SocketTransport`, `SocketListener` and `SocketConnector` from the Appendix. Each message is one line of UTF-8 JSON ending in `\n`, at most 64 KB. The listener uses the loopback address only. `HostSession` must not change.
2. Add `host` mode. It logs `Listening on port N`, plays the first human seat, if there is one, in its own process, and accepts clients in a loop that attaches each one. The other human seats wait for joiners. The session keeps accepting during the match, so a seat can be reclaimed. A client that resets before it is accepted is skipped. If the listener itself fails, log the error and cancel the match. Stop accepting when the match ends, without logging that normal stop as an error.
3. Add `join` mode. It connects with a 30-second limit, so either process may start first, and runs one `ScriptedPlayer`. It logs `seat2 finished 10 turns`.
4. Add both commands to `AGENTS.md`.

**Host tests**, inside one test process, always on port 0:

- The socket pair carries messages both ways and reports a close as null.
- Two messages that arrive in one write are read as two. One message that arrives in two writes is read as one. Use a plain `TcpClient` for the sending side.
- A line over the limit and a line that isn't a message throw `FormatException`.
- Connecting to a closed port times out, and cancelling an accept ends it.
- A client that connects and resets at once (`LingerOption(true, 0)`, then close) doesn't stop the listener from accepting the next one.
- The seat-list theory also runs over sockets, with three humans and with two humans and two AIs. Share the harness with Phase 6.
- The hidden-state test also runs over sockets.
- A client that claims a seat and then sends a bad line is dropped, and the match goes on without it.

**Two-process test:** add `TwoProcessMatchTests` with `[Trait("Category", "TwoProcess")]`.

- Start `dotnet AgentWars.Host.dll host --port 0` from `AppContext.BaseDirectory`, read the port from its output, and start the joiner with it.
- Cover `human,human`; `human,human,ai`; and `human,human,human` with two joiners. Expect exit code 0 and the finished lines from every process.
- Read both output streams of every process at the same time, and limit the test to 30 seconds. In a `finally`, kill any process the test started that is still running, with its child processes.

**Verify:** build, then run the host tests with the filter five times. Don't run the two-process tests. Report them as written, compiled and not run.

**Suggested commit:** "Carry the host protocol over a loopback socket between processes".

## Phase 9: Bring the Documents Up to Date

**Purpose:** the documents say what exists. Phase and milestone names from the development plan are fine in `doc/`.

1. `doc/devleopment-plan-godot-v2.md`, Milestone G2.1:
   - Correct the **Build** text: the seat list, stub state, turn resolution, views, orders and commanders are in `AgentWars.Core`, and the session, protocol and both transports are in `AgentWars.Host`.
   - Add an **Outcome so far** paragraph in the style of the G0.2 one, with what exists and which tests support each claim. Say that the two-process tests wait for the final review and the hours for the user. Don't write a verdict on the milestone.
2. `doc/architecture-v1.md`:
   - The status line and layout table: what is built, that the projects target `net10.0`, and that `AgentWars.Host` is an executable with three modes.
   - Where the commander pool and the session sit, the one event queue, the writer queue that cuts off a slow client, and the line format, limit and loopback-only listener. Keep target and built behavior clearly apart.
   - Guardrails: strict analysis is in place. The naming, reference and notices checks aren't.
3. `doc/multiplayer-v1.md`: the status line. Under **The Turn With Several Humans**, add that the first turn waits until every human seat has been claimed once, and that orders committed before a disconnect still count.
4. Check `AGENTS.md`, `README.md`, `doc/README.md` and rule 2 against the code, and search all Markdown outside `.spec/` for statements that nothing is built.
5. Fill in the last effectiveness row, and check that no finished row still says `Not recorded`.

**Verify:** every named type, path and command exists, links resolve, headings nest in order, and build passes.

**Suggested commit:** "Describe the host loop in the architecture and the plan".

## What the Final Review Must Run

These are not implementation work. They are listed so nothing is lost.

- `dotnet test` on the whole solution, which includes the two-process tests.
- Import and load check of the client.
- `local` once with `human,human` and once with `human,ai,human`: each ends with `Match finished after 10 turns` and exit code 0. No test covers `Program.cs`.
- `host` and `join` by hand in two terminals, with the joiner started first once.
- HexToy's own build and tests, to confirm the root files didn't affect them.

Every review that changes code also adds one audit-fix cycle to each task it changed in `doc/agent-effectiveness.md`, because the gate after this phase of the development plan compares those numbers.

## Appendix: Prototype Code

This code compiled with no warnings under the settings in Phase 1, and passed prototype tests of the loop, both transports, reclaiming a seat, a stuck commander, bad messages and two processes. The plan review added the skipped reset, the ignored stale rejection, the closing player and the ordered envelopes, and ran them in a copy of the prototype with the same result.

It lacks orienting comments, most logging, and argument checks. Add those, split the types into files, and replace placeholder log and exception text with useful messages. Keep the structure and the order of operations, which several facts above depend on.

### Logger

```csharp
public enum LogLevel { Trace, Debug, Info, Error }
public interface ILogSink { void Write(LogLevel level, string line); }
public static class GameLog
{
    private sealed record Settings(LogLevel Minimum, ILogSink? Sink);
    private static volatile Settings _settings = new(LogLevel.Info, null);
    public static void Configure(LogLevel minimum, ILogSink? sink) => _settings = new Settings(minimum, sink);
    public static void Trace([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) => Write(LogLevel.Trace, null, format, args);
    public static void Debug([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) => Write(LogLevel.Debug, null, format, args);
    public static void Info([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) => Write(LogLevel.Info, null, format, args);
    public static void Error(Exception exception, [StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) => Write(LogLevel.Error, exception, format, args);
    private static void Write(LogLevel level, Exception? exception, string format, ReadOnlySpan<object?> args)
    {
        Settings settings = _settings;
        if (settings.Sink is null || level < settings.Minimum) return;
        string message = args.IsEmpty ? format : string.Format(CultureInfo.InvariantCulture, format, args);
        settings.Sink.Write(level, exception is null ? message : $"{message}: {exception}");
    }
}
```

### Seeded Random Source

```csharp
public sealed class SeededRandomSource(uint seed) : IRandomSource
{
    private uint _state = seed;
    public double NextDouble()
    {
        unchecked
        {
            _state += 0x6D2B79F5;
            uint t = _state;
            t = (t ^ (t >> 15)) * (t | 1);
            t ^= t + ((t ^ (t >> 7)) * (t | 61));
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
```

### Commander Pool

```csharp
public sealed class CommanderPool(ICommander commander, TimeSpan deadline)
{
    public async Task<OrderEnvelope> ConsultAsync(SeatView view, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            // Read the token now, because a late start must not touch a disposed source.
            CancellationToken token = limit.Token;
            // Task.Run keeps a commander that blocks before its first await off the caller's thread.
            Task<ImmutableArray<MoveOrder>> planning = Task.Run(() => commander.PlanAsync(view, token), token);
            ImmutableArray<MoveOrder> orders = await planning.WaitAsync(deadline, cancellationToken).ConfigureAwait(false);
            return new OrderEnvelope(view.Seat, view.TurnNumber, orders);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Error(exception, "Consultation for {0} on turn {1} gave no orders", view.Seat, view.TurnNumber);
            return OrderEnvelope.Empty(view.Seat, view.TurnNumber);
        }
        finally
        {
            await limit.CancelAsync().ConfigureAwait(false);
        }
    }
}
```

### Message Codec

```csharp
public sealed class SeatIdJsonConverter : JsonConverter<SeatId>
{
    public override SeatId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        (reader.TokenType == JsonTokenType.String ? SeatId.TryParse(reader.GetString()) : null) ?? throw new JsonException("Not a seat ID.");
    public override void Write(Utf8JsonWriter writer, SeatId value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}
public static class MessageCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new SeatIdJsonConverter(), new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };
    public static byte[] Encode<TMessage>(TMessage message) where TMessage : class => JsonSerializer.SerializeToUtf8Bytes(message, Options);
    public static TMessage Decode<TMessage>(ReadOnlySpan<byte> utf8Json) where TMessage : class
    {
        try
        {
            return JsonSerializer.Deserialize<TMessage>(utf8Json, Options) ?? throw new FormatException("The line holds no message.");
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            GameLog.Error(exception, "A received line is not a valid message");
            throw new FormatException("The line is not a valid message.", exception);
        }
    }
}
```

### In-Process Transport

```csharp
public interface ITransport<in TOutgoing, TIncoming> : IAsyncDisposable where TOutgoing : class where TIncoming : class
{
    Task SendAsync(TOutgoing message, CancellationToken cancellationToken);
    Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken);
}
public sealed class InProcessTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming> where TOutgoing : class where TIncoming : class
{
    private readonly Channel<TOutgoing> _outgoing;
    private readonly Channel<TIncoming> _incoming;
    internal InProcessTransport(Channel<TOutgoing> outgoing, Channel<TIncoming> incoming) { _outgoing = outgoing; _incoming = incoming; }
    public async Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        try { await _outgoing.Writer.WriteAsync(message, cancellationToken).ConfigureAwait(false); }
        catch (ChannelClosedException exception) { throw new IOException("The other side has closed the connection.", exception); }
    }
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        while (await _incoming.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            if (_incoming.Reader.TryRead(out TIncoming? message)) return message;
        return null;
    }
    public ValueTask DisposeAsync() { _outgoing.Writer.TryComplete(); _incoming.Writer.TryComplete(); return ValueTask.CompletedTask; }
}
public sealed record InProcessConnection(ITransport<HostMessage, ClientMessage> HostEnd, ITransport<ClientMessage, HostMessage> ClientEnd)
{
    public static InProcessConnection Create()
    {
        Channel<HostMessage> toClient = Channel.CreateUnbounded<HostMessage>();
        Channel<ClientMessage> toHost = Channel.CreateUnbounded<ClientMessage>();
        return new(new InProcessTransport<HostMessage, ClientMessage>(toClient, toHost), new InProcessTransport<ClientMessage, HostMessage>(toHost, toClient));
    }
}
```

### Session Events, Commitments and Claims

```csharp
internal abstract record SessionEvent;
internal sealed record ClientAttached(ClientConnection Client) : SessionEvent;
internal sealed record RequestReceived(ClientConnection Client, ClientMessage Request) : SessionEvent;
internal sealed record ClientDropped(ClientConnection Client) : SessionEvent;
internal sealed record ConsultationSettled(OrderEnvelope Envelope) : SessionEvent;

internal sealed class TurnCommitments
{
    private readonly Dictionary<SeatId, OrderEnvelope> _envelopes = [];
    // Seat order, because arrival order changes from run to run.
    public ImmutableArray<OrderEnvelope> Envelopes => [.. _envelopes.Values.OrderBy(e => e.Seat.Number)];
    public void Commit(OrderEnvelope envelope) => _envelopes[envelope.Seat] = envelope;
    public void Withdraw(SeatId seat) => _envelopes.Remove(seat);
    public bool HasCommitted(SeatId seat) => _envelopes.ContainsKey(seat);
}

internal sealed class SeatClaims(SeatList seats)
{
    private readonly Dictionary<SeatId, ClientConnection> _holders = [];
    private readonly HashSet<SeatId> _everClaimed = [];
    public bool EveryHumanSeatWasClaimed => seats.Seats.Where(s => s.Kind == SeatKind.Human).All(s => _everClaimed.Contains(s.Id));
    public IReadOnlyCollection<KeyValuePair<SeatId, ClientConnection>> Holders => _holders;
    public RejectionReason? TryClaim(ClientConnection client, SeatId seat)
    {
        if (SeatOf(client) is not null) return RejectionReason.AlreadySeated;
        switch (seats.Find(seat))
        {
            case null: return RejectionReason.UnknownSeat;
            case { Kind: not SeatKind.Human }: return RejectionReason.SeatNotHuman;
        }
        if (!_holders.TryAdd(seat, client)) return RejectionReason.SeatTaken;
        _everClaimed.Add(seat);
        return null;
    }
    public SeatId? Release(ClientConnection client)
    {
        SeatId? seat = SeatOf(client);
        if (seat is { } held) _holders.Remove(held);
        return seat;
    }
    public SeatId? SeatOf(ClientConnection client)
    {
        foreach ((SeatId seat, ClientConnection holder) in _holders) if (ReferenceEquals(holder, client)) return seat;
        return null;
    }
    public bool IsVacant(Seat seat) => seat.Kind == SeatKind.Human && !_holders.ContainsKey(seat.Id);
}
```

### Client Connection

```csharp
internal sealed class ClientConnection(ITransport<HostMessage, ClientMessage> transport, Func<SessionEvent, Task> postAsync) : IAsyncDisposable
{
    private const int MaxQueuedMessages = 256;
    private readonly Channel<HostMessage> _outgoing = Channel.CreateBounded<HostMessage>(MaxQueuedMessages);
    private readonly CancellationTokenSource _stop = new();
    private Task _reading = Task.CompletedTask;
    private Task _writing = Task.CompletedTask;
    public void Start()
    {
        _reading = Task.Run(ReadAllAsync);
        _writing = Task.Run(WriteAllAsync);
    }
    public void Send(HostMessage message)
    {
        if (!_outgoing.Writer.TryWrite(message)) _stop.Cancel();
    }
    public async Task FlushAsync(TimeSpan limit)
    {
        _outgoing.Writer.TryComplete();
        await Task.WhenAny(Task.WhenAll(_writing, _reading), Task.Delay(limit)).ConfigureAwait(false);
    }
    public async ValueTask DisposeAsync()
    {
        _outgoing.Writer.TryComplete();
        await _stop.CancelAsync().ConfigureAwait(false);
        await Task.WhenAll(_writing, _reading).ConfigureAwait(false);
        await transport.DisposeAsync().ConfigureAwait(false);
        _stop.Dispose();
    }
    private async Task ReadAllAsync()
    {
        try
        {
            while (await transport.ReceiveAsync(_stop.Token).ConfigureAwait(false) is { } message)
                await postAsync(new RequestReceived(this, message)).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsConnectionFailure(exception)) { GameLog.Error(exception, "Stopped reading"); }
        await postAsync(new ClientDropped(this)).ConfigureAwait(false);
    }
    private async Task WriteAllAsync()
    {
        try
        {
            await foreach (HostMessage message in _outgoing.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(false))
                await transport.SendAsync(message, _stop.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            GameLog.Error(exception, "Stopped writing");
            await _stop.CancelAsync().ConfigureAwait(false);
        }
    }
    private static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or SocketException or FormatException or InvalidOperationException or OperationCanceledException;
}
```

### Host Session

```csharp
public sealed class HostSession
{
    private const int MaxQueuedEvents = 1024;
    private static readonly TimeSpan FlushLimit = TimeSpan.FromSeconds(2);
    private readonly Channel<SessionEvent> _events = Channel.CreateBounded<SessionEvent>(MaxQueuedEvents);
    private readonly SeatList _seats;
    private readonly int _turnLimit;
    private readonly CommanderPool _commanders;
    private readonly IRandomSource _random;
    private readonly SeatClaims _claims;
    private readonly List<ClientConnection> _clients = [];
    private readonly List<Task> _consultations = [];
    private GameState _state;
    private TurnCommitments _commitments = new();
    private int _started;
    public HostSession(SeatList seats, int turnLimit, CommanderPool commanders, IRandomSource random)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(turnLimit, 1);
        _seats = seats; _turnLimit = turnLimit; _commanders = commanders; _random = random;
        _claims = new SeatClaims(seats);
        _state = StubScenario.CreateInitialState(seats);
    }
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken)
    {
        var client = new ClientConnection(transport, PostAsync);
        bool attached = false;
        try
        {
            attached = await TryPostAsync(new ClientAttached(client), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (!attached) await client.DisposeAsync().ConfigureAwait(false);
        }
    }
    public async Task<GameState> RunAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) throw new InvalidOperationException("The session has already run.");
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        TimeSpan flushLimit = TimeSpan.Zero;
        try
        {
            StartConsultations(stop.Token);
            while (_state.TurnNumber <= _turnLimit)
            {
                if (CanResolve()) { ResolveTurn(stop.Token); continue; }
                await HandleAsync(await _events.Reader.ReadAsync(stop.Token).ConfigureAwait(false)).ConfigureAwait(false);
            }
            foreach ((SeatId seat, ClientConnection client) in _claims.Holders)
                client.Send(new MatchEnded(SeatViewProjection.ProjectFor(_state, seat)));
            flushLimit = FlushLimit;
            return _state;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            await CloseAsync(flushLimit).ConfigureAwait(false);
        }
    }
    private bool CanResolve() => _claims.EveryHumanSeatWasClaimed && _seats.Seats.All(s => _commitments.HasCommitted(s.Id) || _claims.IsVacant(s));
    private void ResolveTurn(CancellationToken stop)
    {
        _state = TurnResolution.Resolve(_state, _commitments.Envelopes, _random);
        _commitments = new TurnCommitments();
        if (_state.TurnNumber > _turnLimit) return;
        StartConsultations(stop);
        SendViews();
    }
    private void StartConsultations(CancellationToken stop)
    {
        _consultations.RemoveAll(t => t.IsCompleted);
        _consultations.AddRange(_seats.Seats.Where(s => s.Kind == SeatKind.Ai)
            .Select(s => ConsultAsync(SeatViewProjection.ProjectFor(_state, s.Id), stop)));
    }
    private async Task ConsultAsync(SeatView view, CancellationToken stop)
    {
        OrderEnvelope envelope = await _commanders.ConsultAsync(view, stop).ConfigureAwait(false);
        await PostAsync(new ConsultationSettled(envelope)).ConfigureAwait(false);
    }
    private async Task PostAsync(SessionEvent sessionEvent)
    {
        if (!await TryPostAsync(sessionEvent, CancellationToken.None).ConfigureAwait(false)) GameLog.Trace("late {0}", sessionEvent.GetType().Name);
    }
    private async Task<bool> TryPostAsync(SessionEvent sessionEvent, CancellationToken cancellationToken)
    {
        while (await _events.Writer.WaitToWriteAsync(cancellationToken).ConfigureAwait(false))
            if (_events.Writer.TryWrite(sessionEvent)) return true;
        return false;
    }
    private async Task HandleAsync(SessionEvent sessionEvent)
    {
        switch (sessionEvent)
        {
            case ClientAttached attached: _clients.Add(attached.Client); attached.Client.Start(); break;
            case RequestReceived received: HandleRequest(received.Client, received.Request); break;
            case ClientDropped dropped: await DropAsync(dropped.Client).ConfigureAwait(false); break;
            case ConsultationSettled settled: CommitCommanderOrders(settled.Envelope); SendViews(); break;
            default: throw new InvalidOperationException($"Unknown event {sessionEvent.GetType().Name}.");
        }
    }
    private async Task DropAsync(ClientConnection client)
    {
        _clients.Remove(client);
        if (_claims.Release(client) is { } seat) { GameLog.Info("{0} vacant", seat); SendViews(); }
        await client.DisposeAsync().ConfigureAwait(false);
    }
    private void CommitCommanderOrders(OrderEnvelope envelope)
    {
        bool valid = OrderGuards.FindProblem(_state, envelope) is null;
        _commitments.Commit(valid ? envelope : OrderEnvelope.Empty(envelope.Seat, _state.TurnNumber));
    }
    private void HandleRequest(ClientConnection client, ClientMessage request)
    {
        RequestRejected? rejection = (request, _claims.SeatOf(client)) switch
        {
            (ClaimSeatRequest claim, _) => Claim(client, claim.Seat),
            (_, null) => new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."),
            (ReadyRequest ready, { } seat) => Commit(seat, ready),
            (UnreadyRequest unready, { } seat) => Withdraw(seat, unready),
            _ => throw new InvalidOperationException($"Unknown request {request.GetType().Name}."),
        };
        if (rejection is not null) { client.Send(rejection); return; }
        SendViews();
    }
    private RequestRejected? Claim(ClientConnection client, SeatId seat) =>
        _claims.TryClaim(client, seat) is { } reason ? new RequestRejected(reason, $"{seat} cannot be claimed.") : null;
    private RequestRejected? Commit(SeatId seat, ReadyRequest ready)
    {
        if (ready.TurnNumber != _state.TurnNumber) return new(RejectionReason.StaleTurn, "stale");
        var envelope = new OrderEnvelope(seat, ready.TurnNumber, ready.Orders);
        if (OrderGuards.FindProblem(_state, envelope) is { } problem) return new(RejectionReason.InvalidOrders, problem);
        _commitments.Commit(envelope);
        return null;
    }
    private RequestRejected? Withdraw(SeatId seat, UnreadyRequest unready)
    {
        if (unready.TurnNumber != _state.TurnNumber) return new(RejectionReason.StaleTurn, "stale");
        _commitments.Withdraw(seat);
        return null;
    }
    private void SendViews()
    {
        ImmutableArray<SeatStatus> statuses = [.. _seats.Seats.Select(s => new SeatStatus(s.Id, s.Kind, s.Nickname,
            _claims.IsVacant(s) ? SeatPhase.Vacant : _commitments.HasCommitted(s.Id) ? SeatPhase.Ready : SeatPhase.Planning))];
        foreach ((SeatId seat, ClientConnection client) in _claims.Holders)
            client.Send(new SeatViewUpdate(SeatViewProjection.ProjectFor(_state, seat), statuses));
    }
    private async Task CloseAsync(TimeSpan flushLimit)
    {
        _events.Writer.TryComplete();
        while (_events.Reader.TryRead(out SessionEvent? pending))
            if (pending is ClientAttached attached) _clients.Add(attached.Client);
        await Task.WhenAll(_clients.Select(async c => { await c.FlushAsync(flushLimit).ConfigureAwait(false); await c.DisposeAsync().ConfigureAwait(false); })).ConfigureAwait(false);
        await Task.WhenAll(_consultations).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
```

### Scripted Player

```csharp
public static class ScriptedPlayer
{
    public static async Task<SeatView> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, CancellationToken cancellationToken)
    {
        await using ConfiguredAsyncDisposable closing = transport.ConfigureAwait(false);
        await transport.SendAsync(new ClaimSeatRequest(seat), cancellationToken).ConfigureAwait(false);
        int lastPlannedTurn = 0;
        while (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false) is { } message)
        {
            switch (message)
            {
                case MatchEnded ended: return ended.FinalView;
                // The turn resolved first, and the newer view has already arrived.
                case RequestRejected { Reason: RejectionReason.StaleTurn }: break;
                case RequestRejected rejected: throw new InvalidOperationException($"The host rejected a request: {rejected.Reason}. {rejected.Detail}");
                case SeatViewUpdate update when update.View.TurnNumber > lastPlannedTurn:
                    lastPlannedTurn = update.View.TurnNumber;
                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, StubOrderScript.ChooseOrders(update.View)), cancellationToken).ConfigureAwait(false);
                    break;
            }
        }
        throw new IOException("The host closed the connection before the match ended.");
    }
}
```

### Socket Transport

```csharp
public sealed class SocketTransport<TOutgoing, TIncoming> : ITransport<TOutgoing, TIncoming> where TOutgoing : class where TIncoming : class
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly PipeReader _reader;
    internal SocketTransport(TcpClient client)
    {
        _client = client; _client.NoDelay = true; _stream = client.GetStream(); _reader = PipeReader.Create(_stream);
    }
    public async Task SendAsync(TOutgoing message, CancellationToken cancellationToken)
    {
        byte[] body = MessageCodec.Encode(message);
        if (body.Length > SocketLimits.MaxLineBytes) throw new InvalidOperationException("too long");
        byte[] line = [.. body, (byte)'\n'];
        await _stream.WriteAsync(line, cancellationToken).ConfigureAwait(false);
    }
    public async Task<TIncoming?> ReceiveAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            ReadResult result = await _reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            ReadOnlySequence<byte> buffer = result.Buffer;
            SequencePosition? end = buffer.PositionOf((byte)'\n');
            ReadOnlySequence<byte> line = end is { } e ? buffer.Slice(0, e) : buffer;
            if (line.Length > SocketLimits.MaxLineBytes) throw new FormatException("A received line is too long.");
            if (end is { } newline)
            {
                TIncoming message = MessageCodec.Decode<TIncoming>(line.ToArray());
                _reader.AdvanceTo(buffer.GetPosition(1, newline));
                return message;
            }
            _reader.AdvanceTo(buffer.Start, buffer.End);
            if (result.IsCompleted) return null;
        }
    }
    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _reader.CompleteAsync().ConfigureAwait(false);
    }
}
public static class SocketLimits { public const int MaxLineBytes = 64 * 1024; }
public sealed class SocketListener : IDisposable
{
    private readonly TcpListener _listener;
    public SocketListener(int port) { _listener = new TcpListener(IPAddress.Loopback, port); _listener.Start(); }
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public async Task<ITransport<HostMessage, ClientMessage>> AcceptAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            TcpClient? client = null;
            try
            {
                client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                return new SocketTransport<HostMessage, ClientMessage>(client);
            }
            catch (Exception exception) when (client is not null || exception is SocketException { SocketErrorCode: SocketError.ConnectionReset })
            {
                // Only this client is gone, so keep listening for the others.
                GameLog.Error(exception, "A client left before its connection was set up");
                client?.Dispose();
            }
        }
    }
    public void Dispose() => _listener.Dispose();
}
public static class SocketConnector
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);
    public static async Task<ITransport<ClientMessage, HostMessage>> ConnectAsync(int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            while (true)
            {
                var client = new TcpClient();
                bool kept = false;
                try
                {
                    await client.ConnectAsync(IPAddress.Loopback, port, limit.Token).ConfigureAwait(false);
                    var transport = new SocketTransport<ClientMessage, HostMessage>(client);
                    kept = true;
                    return transport;
                }
                catch (SocketException exception) { GameLog.Error(exception, "No host on port {0} yet", port); }
                finally { if (!kept) client.Dispose(); }
                await Task.Delay(RetryDelay, limit.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested) { throw new TimeoutException("No host.", exception); }
    }
}
```
