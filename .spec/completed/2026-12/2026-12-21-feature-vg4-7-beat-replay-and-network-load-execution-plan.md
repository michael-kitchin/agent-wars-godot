# Execution Plan: Beat Replay, Loading in a Networked Match, and a Clearer `ai-seats=` Refusal

This plan closes three gaps left after the save, load and replay work (PR #39):

1. **Replay of a tactical battle's beats.** The reference has it. The port's replay covers only the turns of the world map.
2. **Load game… in a match between computers.** Today it is disabled for everyone ([doc/multiplayer-v1.md](../doc/multiplayer-v1.md), Not Built Yet).
3. **The `load=` refusal with `ai-seats=`.** It is not a bug. The sample file `two-humans-seen.sqlite` has three human seats ("HHH"), so `ai-seats=2` leaves two human seats and the client is right to refuse. The work is to make the sentence name the seats and suggest a list, and to correct the documents.

Read the decisions log first: [.spec/2026-12-21-feature-vg4-7-beat-replay-and-network-load-decisions.md](2026-12-21-feature-vg4-7-beat-replay-and-network-load-decisions.md). Its User rows bind this plan. The archived plan and log of the save and load work are in `.spec/completed/2026-12/2026-12-21-feature-vg4-3-save-load-*.md`, and their decisions also bind.

## Ground Rules for Every Phase

- **Branch.** Work on `feature/vG4.7-beat-replay-and-network-load`. Check it with `git branch --show-current` before you change anything.
- **Labels.** The phase labels of this plan never go into code, comments, documents, commit messages or the decisions log (rule 12).
- **File size.** Rule 09: a source file stays at or under 600 lines. Several files you will touch are close to it:

  | File | Lines | Note |
  |---|---|---|
  | `AgentWars.Godot/Play/GameClient.cs` | 599 | Do not add lines |
  | `AgentWars.Godot/Battles/BattleHost.cs` | 598 | The beat replay phase makes room first |
  | `AgentWars.Host/Sessions/HostSession.cs` | 599 here, 600 on main | Change at most the existing `ReplayRequests` constructor call on line 309, with no new lines |
  | `AgentWars.Host/Hosting/HostedGame.cs` | 594 | Do not touch |
  | `AgentWars.Godot/Play/PlayedMatch.cs` | 589 | Add at most a few lines |
  | `AgentWars.Host/Clients/SeatClient.cs` | 582 | |
  | `AgentWars.Godot/Play/LiveReplay.cs` | 501 | |
  | `AgentWars.Host/Lobby/LobbySession.cs` | 460 here, 484 on main | Main changed `RunAsync`; keep this branch's edit inside `Handle` |

  `GameClient.cs` may still change an existing line in place (Phase 9 does, on lines 536 and 575), as long as the count stays at 599.

  When a file would pass 600, move a whole method with one clear purpose into the class that owns its data. Never pack code onto fewer lines or delete comments to stay under the limit.
- **Comments.** Every new type and member gets the repository's XML comment with Purpose, When to use, Expected outcome and Exceptions (rule 04), as the surrounding code does.
- **Tests.** Each phase runs only the targeted tests it names, plus `dotnet build` with no warnings. No baseline, no full suite, no end-to-end or smoke runs. A later stage runs everything.
  - Godot code has no test project. Put the logic you can test in `AgentWars.Presentation` and test it there, and keep the Godot side thin.
  - Do not start the Godot client in these phases. The "Try the feature" stage does that.
- **Tests that last.** No fixed waits, no short time limits, no fixed ports. Wait for a condition, such as `harness.WaitUntilAsync` and `client.WaitForAsync`, as the existing tests do.
- **Locked test program.** On this machine, `dotnet test AgentWars.Host.Tests` once failed with `MSB3021 … Access to the path '…AgentWars.Host.Tests.exe' is denied`.
  - Another worktree runs its own host tests. Never stop a process you did not start.
  - Wait a minute and try again. If it keeps failing, say so in the report.
- **Wall-clock test.** `TurnClockTests.ASeatThatDoesNotAnswerCommitsNothingAfterFiveSeconds` failed once on main with "Value not in range (4-7), Actual: 3", because it depends on the wall clock. If a phase touches it, or it fails in a run of yours, make it use the session's `TimeProvider` or a fake time instead of real seconds, and log the change.
- **Main has moved.** Main now holds the host resilience work (PR #40, merge `8fe35a28`). It brings:
  - a `hostFailed` goodbye, a host log file with `--logs`, and time stamps on console lines;
  - `LoggedFaults` and `FaultTexts`;
  - changes to `HostedGame`;
  - `HostSession.cs` at exactly 600 lines.

  This branch merges main before its final review. To keep that merge small:
  - do not edit `HostedGame.cs`;
  - do not add lines to `HostSession.cs`;
  - keep edits to `LobbySession.cs` to a few lines at the top of `Handle`.
- **Protocol number.** It stays 2 (user decision). Add the new message types without raising `SignInProtocol.Number`. Main rewrote that constant's comment (it now names the `hostFailed` goodbye too), so leave the comment alone here and let the merge take main's text.
- **Decisions log.** Append an Agent row for every judgment call, using the format in the log's header. Stage the log in every commit, with the `Decisions:` section the preamble describes.
- **Documents.** Each phase updates the `doc/` sentences that its change makes wrong, in the same commit. Search `doc/`, `AGENTS.md`, `README.md` and `doc/release-checklist.md` for the old wording.

## Phase 1: Name the Seats When `ai-seats=` Leaves More Than One Player

Today `load=<file>` with a list that leaves two active human seats goes all the way to `LocalMatch.LoadAsync`. That method throws `ArgumentException(nameof(load))`, and `FailureTexts.ForLoad` turns it into the fixed sentence "This match has more than one player. Choose the seats for the AI with ai-seats=.". This happens after the map was loaded.

### What to Build

1. **A pure seat check** in `AgentWars.Presentation/Lobby/SoloLoadSeats.cs`, a static class with:
   - `ImmutableArray<int> StillHuman(MatchFileHeader header, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)`.
     - It returns, in ascending order, the seat numbers that would be active human seats after the lists apply: an active human seat not in `toAi`, plus every seat in `toHuman`.
     - A finished match returns an empty array, because a finished match only shows its result.
     - Read how `LoadHandoverModel.Rows(header)` reads the header's seats, and reuse that reading.
   - `string? Refusal(MatchFileHeader header, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)`. It returns null when `StillHuman` has at most one seat, and the sentence otherwise.
2. **The sentence.** Add it to `FailureTexts` as a formatting method beside `MoreThanOnePlayer`:

   > Seats 1 and 3 would still have players, and solo play keeps one. Choose the seats for the AI with ai-seats=, such as ai-seats=2,3.

   - The seat list reads "1 and 3" for two seats and "1, 3 and 4" for more. Format it with `CultureInfo.InvariantCulture`.
   - The suggested list is the seats the player already named in `ai-seats=`, plus every seat in `StillHuman` except the one the player keeps, sorted ascending and without repeats. The player keeps the lowest seat, as `LocalMatch.LoadAsync` would pick the first active human seat.
   - A seat named in `human-seats=` is never put in the suggestion, because naming it in both lists contradicts itself. When `toHuman` holds exactly one seat, the player keeps that seat, and the others in `StillHuman` go into the suggestion. When `toHuman` holds two or more seats, no `ai-seats=` list can help: the sentence then reads "Seats 2 and 4 would still have players, and solo play keeps one. Give back at most one seat with human-seats=." Add that as a second formatting method.
   - Keep `MoreThanOnePlayer` as the fallback for the old exception.
3. **An exception that carries the sentence.** Add `LoadSeatsException : Exception` in `AgentWars.Presentation/Diagnostics`, with a `Sentence` property, a message equal to the sentence, and the three standard constructors. The sentence holds no path.
   - `FailureTexts.ForLoad` returns `Sentence` when it finds this exception in the chain. Put that case before the `ArgumentException` cases.
4. **The early check.** In `AgentWars.Godot/Play/SavedMatchStarter.RunAsync`, right after `MatchFileInspector.Inspect(file)` and before `LoadMap`, call `SoloLoadSeats.Refusal(header, plan.ToAi, plan.ToHuman)`. When it returns a sentence, throw `new LoadSeatsException(sentence)`. The map is then never loaded for a file that will be refused.
   - Leave the check in `LocalMatch.LoadAsync` as it is, as a safety net.
   - Check the paths that also reach `SavedMatchStarter`: the Load panel, Continue and the seat dialog. They already hand the other seats to the AI, so the check must pass for them. Read `SoloLoadFlow.Begin` and `LoadGameFlow` to confirm that.

### Documents

- [doc/save-files.md](../doc/save-files.md):
  - In "When a File Is Refused", replace the first bullet of "The client adds three sentences" with the new sentence and a short example.
  - In "Opening a Match From the Console and the Client", make the bullet "The client plays one human seat." say that `ai-seats=` must name every active human seat but one, and that the check runs before the map is loaded.
- [AGENTS.md](../AGENTS.md):
  - In the `load=` bullets under Running the Map, say the same.
  - In the paragraph about `AGENT_WARS_SAMPLE_BATTLES`, say that the `two-humans-…` files have three human seats, two of which fight, so a solo load of one needs `ai-seats=` with two seats.
- [doc/multiplayer-v1.md](../doc/multiplayer-v1.md), Save and Load: make "needs that seat given to the AI" read "needs every other active human seat given to the AI".

### Tests

New `AgentWars.Presentation.Tests/Lobby/SoloLoadSeatsTests.cs`:

- Three human seats with `toAi = [2]` give `StillHuman = [1, 3]` and the sentence with "such as ai-seats=2,3".
- Three human seats with `toAi = [2, 3]` give no refusal.
- Two human seats with `toAi = [2]` give no refusal.
- A seat in `toHuman` counts as human.
- One human seat (1) and `toHuman = [3]`, with seat 3 an AI seat a person held: the player keeps seat 3 and the suggestion is "ai-seats=1".
- Two seats in `toHuman` give the `human-seats=` sentence.
- A knocked-out human seat does not count.
- A finished match gives no refusal.
- Four still-human seats read "1, 3 and 4".

Build the headers the way `LoadHandoverModelTests` does.

Extend `FailureTexts` tests, if there are any (search `AgentWars.Presentation.Tests` for `ForLoad`), with one case that a `LoadSeatsException` inside an `AggregateException` gives its sentence.

Run:

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SoloLoadSeats|FullyQualifiedName~FailureTexts"
```

### Commit

"Name the seats that stay human when ai-seats= leaves more than one player"

## Phase 2: Answer Replay Requests in the Lobby

A `LobbySession` answers a request it does not know with a bare `RequestRejected` ("The match has not started."), which carries no request number. Since PR #39, every replay request should be answered with a replay message that carries its number (decision log of PR #39).

The client today abandons a replay read when the match ends or the connection closes, so it does not hang. A request that arrives at a lobby is still possible: the host player presses New match while a guest's request is in flight. So the lobby should keep the rule.

### What to Build

1. In `AgentWars.Host/Lobby/LobbySession.cs`, in `Handle` (line 324 here, 345 on main), answer `ReplayTurnsRequest or ReplayStepRequest` with `ReplayRequests.Refuse(client, request, "The match has not started.")` and send no `RequestRejected`.
   - Use a named constant for the sentence. `ReplayRequests` may own it, as `NotStarted`.
   - Keep the change inside `Handle`, because main changed `RunAsync` in this file.
   - Do not put it inside the `request switch` as an arm that yields null. A null rejection falls through to the code after the switch, which sends the lobby's state to every client. Put a guard at the top of `Handle` instead: `if (request is ReplayTurnsRequest or ReplayStepRequest) { ReplayRequests.Refuse(…); return; }`.
2. Phase 4 adds the two beat requests. When it does, it adds them to this same guard and to `ReplayRequests.Refused`/`Failed`.

### Tests

Add one test to the lobby session tests. Find them with `Grep` for `class LobbySession.*Tests` in `AgentWars.Host.Tests`. The test signs in a client to a lobby, sends a `ReplayTurnsRequest(5)`, and waits for a `ReplayTurnsUpdate` with `Request == 5` and the refusal sentence.

Run:

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~LobbySession"
```

### Commit

"Answer replay requests in the lobby with the replay message's refusal"

## Phase 3: Read a Battle's Beats From the Match File

The file already holds what a beat replay needs ([doc/save-files.md](../doc/save-files.md), The Recorder):

- `battle_started` comes with a frame.
- After each resolved beat, `TurnCycle` calls `KeepStep`, which writes a frame keyed to the state after the beat: `s{turn}-b{battle}-t{beat+1}`.
- `tactical_resolution` with the full `BeatPlayback` is keyed to the beat that resolved: `s{turn}-b{battle}-t{beat}`.
- A handover writes another frame at the same key, and `FrameAt` already takes the newest.

So step N of a battle shows frame `t{N}`, animates from frame `t{N-1}`, and plays the `tactical_resolution` of `t{N-1}`. This is the same scheme as the strategic steps in `ReplaySteps.Build`.

Settled while the plan was reviewed:

- **The first frame is beat 1.** `Battle.Beat` starts at 1 (`AgentWars.Core/Battles/Battle.cs`), and `MatchRecorder.Observe` keys `battle_started` and its frame with `StepKey.Of(state)`. A battle that has played two beats has frames `t1`, `t2` and `t3`, and the open battle's last frame is the beat on screen. Step 1 has no view before and no playback.
- **The beat that ends a battle has no battle frame.** The state after it has no battle (or the next one), so its frame is keyed to the strategic step. That does not matter here, because only the open battle is served.
- **Beats can be missing from the file.** `SessionKeeper.Write` writes `Build(_base ?? match.State)`, and the step key comes from that state. While AI sides still plan with a planning base held (`BeginPlanning` … `PlansToWrite` drops it when every side has answered), a beat writes the base, whose battle stays at the beat it had when the base was taken. Those beats leave no frame of their own. So the list can have gaps, can stop short of the beat on screen, and can be empty. The replay must cope: `Beats` lists what is there, `BuildBeat` leaves `ViewBefore` and `Playback` null when beat N−1 has no frame, and an empty list is refused (see Phase 4). Confirm this in a test if `BattlePlanningTests` gives an easy way to hold a base during a battle; otherwise log it and move on.

### What to Build

1. **`MatchRecordReader.BattleSteps(BattleId battle)`** in `AgentWars.Core/Storage/Records/MatchRecordReader.cs`. Model it on `StrategicTurns()`.
   - It returns `ImmutableArray<StepKey>`: every distinct frame step key whose `Battle` equals the given battle, ordered by `Beat` ascending.
   - Read the step keys with `SELECT DISTINCT step_key FROM match_records WHERE kind = 'frame'`, parse each with `StepKey.TryParse`, and keep the matches. A key that does not parse throws `MatchStorageException`, as `StrategicTurns` does.
   - Comparing battle ids in SQL by text is fragile, so filter in C# after parsing.
2. **`ReplayBeat`**, a new record in `AgentWars.Host/Replay/ReplayBeat.cs`, modeled on `ReplayStep`:
   - `required int Beat`;
   - `required BattleView? View`, null when the viewer did not see the battle at that beat. This is `AgentWars.Core.Views.BattleView`; there is a second `BattleView` in `AgentWars.Core.Battles.Tools`, so qualify it where both are in scope;
   - `required BattleView? ViewBefore`;
   - `required BeatPlayback? Playback`.
3. **In `AgentWars.Host/Replay/ReplaySteps.cs`:**
   - `public static ImmutableArray<int> Beats(MatchRecordReader reader, BattleId battle)` returns the `Beat` of each key from `BattleSteps`.
   - `public static ReplayBeat BuildBeat(MatchRecordReader reader, GameMap map, BattleId battle, int beat, ReplayViewer viewer)`:
     - Throw `MatchStorageException("The match file holds no replay step for that beat.")` when the beat is not in `BattleSteps`.
     - `MatchState after = reader.FrameAt(key, map)` with the key from the list.
     - `View = BattleViews.For(map, after, viewer.Seat)?.View`. Read `AgentWars.Core/Views/BattleViews.cs`: `For` with a null viewer is an observer of every side, and it returns a sight whose `View` is null for a viewer who only gets the notice.
     - `ViewBefore` is the same projection of the frame of the previous key in the list, when there is one and its beat is `beat - 1`. Otherwise it is null.
     - `Playback`: read the `tactical_resolution` row in `reader.EventsOf(new StepKey(key.Turn, battle, beat - 1))`, unpack it as `BeatPlayback`, and project it with `BattleViews.PlaybackFor(map, after, after.Battle!, viewer.Seat, playback)`. The live host does the same in `SessionBroadcast` with the state after the beat. Null when there is no row, or when `after.Battle` is null.
   - Split the file if it would pass about 250 lines. A `ReplayBeats` class beside `ReplaySteps` is fine.
4. Log at Debug "Building the replay step of beat {0}", as the turn step does. Never log a path.

### Tests

- **`AgentWars.Core.Tests`.** The tests of `MatchRecordReader.StrategicTurns` are in `AgentWars.Core.Tests/Storage/MatchDatabaseReadTests.cs`. Add a case for `BattleSteps` there: it lists only frames of the named battle, in beat order, and ignores frames of another battle and of strategic steps.
- **`AgentWars.Host.Tests/Replay/ReplayStepsTests.cs`.** Add cases built like `AgentWars.Host.Tests/Recording/BattleRecordingTests.cs` (its `Fighting` helper and `SessionTestHarness`), with a match file the reader can open. Read how the existing `ReplayStepsTests` get a file.
  1. A battle played for two beats lists beats `[1, 2, 3]`. Write that numbering into the doc comment of `Beats`. The step of the last beat has a view, a view before, and the playback of the beat before it. Step 1 has neither.
  2. A party's view of a beat equals `BattleViews.For` of the same frame for that seat.
  3. A seat that is no party and does not see the hex gets `View == null`. Use the `ContestedOn` helper in `AgentWars.Host.Tests/Sessions/Battles/BattleScenes.cs` to place a seat near or away from the battle.
  4. A beat that is not recorded throws `MatchStorageException`.

Run:

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MatchDatabaseRead"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ReplaySteps"
```

### Commit

"Read the recorded beats of a battle for a replay viewer"

## Phase 4: Serve Beat Steps to the Client

### Messages

Add them in `AgentWars.Host/Protocol`, each in its own file, with comments like `ReplayStepRequest.cs`:

- `ReplayBeatsRequest(int Request, string Battle) : ClientMessage`. It asks for the beats of the battle with that id (`BattleView.Id`).
- `ReplayBeatRequest(int Request, string Battle, int Beat) : ClientMessage`.
- `ReplayBeatsUpdate(int Request, string Battle, ImmutableArray<int> Beats) : HostMessage`, with `Refusal` and `Failed` init properties as `ReplayTurnsUpdate` has.
- `ReplayBeatUpdate(int Request, int Beat, BattleView? View) : HostMessage`, with `ViewBefore`, `Playback`, `Refusal` and `Failed`.

Register each in the `JsonDerivedType` lists of `ClientMessage.cs` and `HostMessage.cs`, with the names `replayBeats` and `replayBeat`.

Leave `SignInProtocol.Number` at 2.

### Host Side

1. **`ReplayRequests`** (`AgentWars.Host/Sessions/ReplayRequests.cs`):
   - Its constructor takes the `HostedMatch` in place of the `GameMap`, so it can read the open battle. Change the one call in `HostSession.cs` line 309 from `match.Map` to `match`, with no new line, and use `match.Map` inside.
   - `Handle` takes the two new requests too. For both, after the seat and in-flight checks, refuse at once with the new constant `BattleNotOpen = "The battle is over, so the replay was closed."` when:
     - `match.State.Battle` is null;
     - its id's text differs from `request.Battle` (compare with `StringComparison.Ordinal`);
     - or `BattleViews.Sees(match.Map, match.State, battle, viewer.Seat)` is false.

     This check runs on the session loop before the read, so the state is consistent.
   - `ReadAsync` reads with `ReplaySteps.Beats` and `ReplaySteps.BuildBeat`. When the built step's `View` is null, answer with `Refusal = NotInSight`, a new constant "This beat was out of your side's sight.".
   - An empty beat list is a normal answer with no beats. The client then toasts a new `ReplayAvailability.NoBeats = "This battle has no recorded beats to replay yet."` and stays off (Phase 5 and Phase 7), as it does with `NoTurns` for turns.
   - `Refused`, `Failed` and the size check cover the new messages. Log a beat number where the turn is logged now.
2. **`SessionRequests.cs`** line 115: route `ReplayBeatsRequest or ReplayBeatRequest` to `Replays.Handle` too.
3. **`FinishedMatchServing.cs`** line 76: refuse the two new requests with "The match is over." too.
4. **`LobbySession`**: add the two new requests to the guard from Phase 2.

### Client Library Side

1. **`AgentWars.Host/Clients/ClientUpdate.cs`**: add `ReplayBeatsArrived(ReplayBeatsUpdate Answer)` and `ReplayBeatArrived(ReplayBeatUpdate Answer)`, modeled on `ReplayStepArrived`.
2. **`UpdatePairing.cs`**: map the two host messages to them.
3. **`HostMessageLimits.cs`**: accept `ReplayBeatsUpdate` when its beat list is within `MaxReplayTurns`, its `Battle` is within the text limit and its refusal, if any, is too. Accept `ReplayBeatUpdate` when its refusal, if any, is within the text limit. `BattleUpdate` has no case there (it falls to `_ => true`), so a beat's view and playback get no item checks either; the host's byte check in `ReadAsync` still covers size.
4. **`SeatClient.cs`**: add `ReplayBeatsAsync(int request, string battle)` and `ReplayBeatAsync(int request, string battle, int beat)` beside `ReplayStepAsync`. If the file would pass 600 lines, first move the replay sends into a small partial-free helper. The private `SendAsync` is the only sender, so the clean move is to keep the four methods together in `SeatClient` and move some other self-contained block out instead. Log what you moved.

### Tests

Extend `AgentWars.Host.Tests/Sessions/ReplayRequestTests.cs`, using its existing helpers:

- A party of an open battle gets the beat list and a step with a view.
- A beat the asking seat did not see gets `NotInSight`.
- A request that names another battle id is refused with `BattleNotOpen` and carries its request number.
- A seat that does not see the battle is refused with `BattleNotOpen`.
- An observer of every side gets every beat.
- A second request while one is in flight gets `Waiting`.
- After the match ends, a beat request gets "The match is over.".
- In a lobby, a beat request gets "The match has not started." (extend the Phase 2 test).

Run:

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ReplayRequest|FullyQualifiedName~LobbySession|FullyQualifiedName~ReplaySteps|FullyQualifiedName~ReplayMessage"
```

The replay messages' codec tests are in `AgentWars.Host.Tests/Protocol/ReplayMessageTests.cs`. Add round trips for the four new types there, and also `Grep` for `JsonDerivedType` or `AllMessages` in `AgentWars.Host.Tests` in case a test lists every message type. Run them with `--filter "FullyQualifiedName~ReplayMessage"`.

### Documents

- [doc/architecture-v1.md](../doc/architecture-v1.md): add the beat replay requests to the protocol table's "replay and chart requests".
- [doc/save-files.md](../doc/save-files.md), Who May See a Row: say that a beat step is cut with the battle's own sight rule (`BattleViews`), and that beats played while a planning base was held have no frame of their own and are left out of the replay.
- [doc/multiplayer-v1.md](../doc/multiplayer-v1.md), the Replay paragraph (near line 548): add that `replayBeats` and `replayBeat` serve only the open battle, cut by the battle's sight rule.

### Commit

"Serve the beats of the open battle to the replay"

## Phase 5: The Rules of the Beat Replay in Presentation

### What to Build

1. **`ReplayInput`** (`AgentWars.Presentation/Replay/ReplayInput.cs`) gets two init properties that default to false:
   - `ShowsBattle`: the battle scene is on screen for this client.
   - `BeatBusy`: the battle on screen is opening, playing a beat, showing its result, holding updates not yet applied, or this client has pressed Ready for the beat on screen.
2. **`ReplayAvailability.Refusal`** becomes:
   - when `InBattle` is true: return `InsideBattle` if `!ShowsBattle`, return `WhileResolving` if `BeatBusy`, otherwise null;
   - otherwise keep today's order (guest after the end, then resolving).

   Keep the sentences as they are. The reference uses the same busy sentence inside a battle.
3. **`ReplayAvailability`** gets two new constants: `NoBeats = "This battle has no recorded beats to replay yet."` (Phase 4) and `BeatFailed = "That beat could not be loaded."`, which a failed beat step toasts in place of the turn-worded `StepFailed`. It also gets `BattleEnded = "The battle is over, so the replay was closed."`. Use the same text as the host's `BattleNotOpen`. `AgentWars.Host` and `AgentWars.Presentation` both reference only `AgentWars.Core`, and neither may reference the other, so keep two constants. Give each a comment that names the other. `AgentWars.Presentation.Tests` references only Presentation, and `ReplayRequests` is internal, so add no test that compares them.
4. **`ReplayPanelModel`**:
   - Add a `ReplayNoun` enum (`Turn`, `Beat`) in its own file, and a `noun` parameter to `ReplayPanelModel.Of(…)` that defaults to `Turn`.
   - With `Beat`, the label reads "Replay · Beat N of M", and a new property `FieldName` reads "Beat" (it is "Turn" otherwise). The panel and the seek row use it as the accessible name and placeholder in place of `TurnName`.
   - The button names and tips stay turn-worded, as in the reference (`replayPanel.ts` changes only the label, the field and the slider).
   - `TurnFieldTip` and `SliderTip` stay as they are.
5. **`BeatFrame`**, a new record in `AgentWars.Presentation/Replay/BeatFrame.cs`: `int Beat`, `BattleView View`, `BattleView? Before`, `BeatPlayback? Playback`. It is what a beat source hands the player.

### Tests

In `AgentWars.Presentation.Tests/Replay/`, `ReplayAvailabilityTests` (extend):

- Inside a battle that is not shown: `InsideBattle`.
- Shown and busy: `WhileResolving`.
- Shown and idle: null.
- `Playback(...)` is enabled with the tip while beat replay is on.

`ReplayPanelModelTests` (extend):

- The label "Replay · Beat 2 of 5".
- `FieldName` is "Beat" for beats and "Turn" for turns.
- The button names are unchanged for beats.

Run:

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay"
```

### Commit

"Add the rules and wording of the beat replay"

## Phase 6: Let the Battle Screen Pause for a Replay

`BattleHost` owns the battle scene, at 598 lines. The beat replay needs from it:

- the scene (`BattleMap`);
- a way to make a unit board for a view (`BoardOf`);
- a way to draw a past view without changing `_shown`;
- a way to draw the live view again;
- whether it may start (for `BeatBusy` and `ShowsBattle`);
- and that it waits while the replay is on: no update applied, no automatic Ready, Ready and Exit Battle disabled.

### What to Build

1. **Make room.** Move `Conclude` (`BattleHost.cs` lines 522 to 547) into `BattleEnding` as a method. Pass it what it reads: the watching flag, the human battle, the exit flag, the world view and a way to close. Or, if that is cleaner, move `Queue` and `HoldReport` into `BattleHolds`. Pick one, keep its behavior exactly, and log the choice. Aim to free at least 20 lines.
2. **`BeatReplayLinks`**, a new record in `AgentWars.Godot/Battles/BeatReplayLinks.cs`, made in the `BattleHost` constructor from lambdas, the way `BattleOthersLinks` is:
   - `Func<BattleMap?> Scene`;
   - `Func<BattleView?> Shown`;
   - `Func<BattleView, BattleUnitBoard> BoardOf`;
   - `Action<BattleView, BattleUnitBoard> ShowPast`, which calls `_map.Show(board, view)` and `_wiring.ShowView(_map, view, board, _world)`, and does not touch `_shown`, `_board` or `_human`;
   - `Action RedrawLive`, which calls `Present(_shown)` when a view is shown;
   - `Func<bool> CanStart`, true when the scene is on screen, the stage is Planning, the ending is not showing, no update waits in `_items` and `_desk.Pressed` is false;
   - `Func<bool> InBattleScene`, true when the scene is on screen (`_map is not null`);
   - `Func<BattlePlayer> NewPlayer`, which returns `new BattlePlayer(_parts)`. The beat replay lives under `LiveReplay` and has no `BattleHostParts` of its own, and `BattlePlayer` needs them for the dice chips;
   - `Action EscapeUsed`, which tells `BattleWatching` that Escape is already down (see step 3).

   Expose it as `public BeatReplayLinks Replay { get; }`.
3. **Wait while replay is on.** Add `required Func<bool> ReplayOn { get; init; }` to `BattleHostParts`.
   - At the top of `BattleHost.Process`, return when it is true and no beat of the live battle plays (`!_player.Playing`). The beat replay never starts while a live beat plays, because `CanStart` is false then.
   - This keeps queued updates, the automatic press and the escape check of a watch waiting.
   - **Escape.** `BattleWatching.EscapePressed` polls `Input.IsKeyPressed(Key.Escape)` and fires on the edge from up to down, using `_escapeDown` from its last call. `LiveReplay._UnhandledInput` handles Escape, and Godot delivers input before `_Process`. So on the frame of the press the replay is already off when `BattleHost.Process` runs, and with `_escapeDown` still false from before, the same press would also leave the watch. Skipping `Process` does not cover it. Add `BattleWatching.EscapeUsed()`, which sets `_escapeDown = true` so the edge is not seen until the key is released, and have the beat replay call it through `BeatReplayLinks.EscapeUsed` whenever it leaves on Escape. While replay is on, also call `_watching.EscapePressed(true)` at the top of `Process` before returning, so `_escapeDown` follows the key.
4. **Ready and Exit Battle disabled.** Find where the battle's Ready state and the Exit Battle button are enabled (`BeatPress.ReadyNow`, `BattleWiring`, `BattleHeader`). While `ReplayOn()` is true, Ready shows disabled, and Exit Battle is disabled, as the reference does. The order input of `HumanBattle` and `BattleOrderInput` takes no clicks, and the drafts' lines are hidden.
   - `ShowPast` draws without them. `RedrawLive` brings them back, because `Present` calls `_wiring.ShowView` and `_human.Shown`.
   - Read `HumanBattle.Shown` to confirm.
5. In `PlayedMatch.cs` line 427, pass `ReplayOn = () => _replay?.BeatsOn == true` in the parts. `BeatsOn` comes in Phase 7. Until then, pass `() => false` and change it there.

Nothing in this phase changes behavior while no replay runs.

### Tests

No test project covers Godot. Run:

```powershell
dotnet build
```

It must have no warnings. Check that `BattleHost.cs` is at or under 600 lines with `(Get-Content AgentWars.Godot/Battles/BattleHost.cs).Count`.

### Commit

"Let the battle screen pause and draw a past beat"

## Phase 7: The Beat Replay in the Client

### What to Build

1. **`IMatchSession` and `SeatRequestSession`.** Add `ReplayBeats(int request, string battle)` and `ReplayBeat(int request, string battle, int beat)` beside `ReplayTurns` and `ReplayStep`. Find every implementer with `Grep` for `IMatchSession` and give each the same body pattern.
2. **`HostBeatSource`** in `AgentWars.Godot/Battles/HostBeatSource.cs`, modeled on `AgentWars.Godot/Play/HostReplaySource.cs`, with a `ReplayRequestCounter`:
   - `Task<string?> OpenAsync(string battle)` fixes `Beats`.
   - `Task<BeatFrame> ReadAsync(int index, CancellationToken token)`. A refusal or a failure faults the task with `MatchStorageException` carrying the refusal sentence or `ReplayAvailability.BeatFailed`.
   - `bool Take(ClientUpdate update)` for `ReplayBeatsArrived` and `ReplayBeatArrived`, and `Close()`.
   - A step whose refusal is `BattleNotOpen` must be told apart. Give the source a `BattleEnded` flag that is set when any answer carries that sentence.
3. **`BeatReplay`**, a `Node` in `AgentWars.Godot/Battles/BeatReplay.cs`. It drives one `ReplaySequence` (Presentation) the way `ReplayPlayer` drives it for turns.
   - Read `AgentWars.Godot/Replay/ReplayPlayer.cs` for the use of `GoTo`, `Preview`, `Play`, `RequestStop`, `StepLoaded`, `StepFailed`, `Tick` and `AnimationEnded`. Do not copy its world-map drawing.
   - It owns a `ReplayPanel` set to `ReplayNoun.Beat`, placed and moved with its grip as `LiveReplay` places its panel (`PlaceCorner`, `_shift`). It also owns its own `BattlePlayer`, from `links.NewPlayer()`, and advances it in its own `_Process`.
   - **Start** (from `Toggle`): ask the source for the beats of `links.Shown().Id`. On the answer, open on the last beat, showing it at once with no animation. An empty list toasts `ReplayAvailability.NoBeats` and stays off. The last recorded beat can be older than the beat on screen (Phase 3), and the label then counts the recorded beats.
   - **Show a step:** make the boards with `links.BoardOf`, then call `links.ShowPast(view, board)`. With an animation (Play), call `player.Start(scene, BoardOf(before), BoardOf(view), playback, beat - 1, then)` and `ShowPast` at its end, as `BattleHost.Apply` does for a live beat.
   - **Follow units** fits with `scene.FitUnits(board)` after each shown step while it is on. Share the remembered toggle with the turn replay: move `LiveReplay._follow` into a small static `ReplayFollow` class that both read.
   - **Leave** (P, Escape, the menu's Playback…, and the leave before Save, Load and New game): stop the player, close the source, remove the panel, call `links.RedrawLive()`, and release the held updates in order through the same `Release` that `LiveReplay` uses.
   - **Hold updates.** While on, `Holds(update)` keeps every `BattleOffered` and `BattleArrived`. When a held `BattleArrived` carries an ended notice for this battle, or the source's `BattleEnded` flag is set, leave on the next frame with the toast `ReplayAvailability.BattleEnded`. The held updates then play the battle's end.
   - When the match ends or the connection closes under the replay, leave with `ReplayAvailability.EndedUnderReplay`, as `LiveReplay` does (see its `_Process`).
   - A step that fails toasts `ReplayAvailability.BeatFailed`, or the refusal sentence when one came, and stays on the step shown. `HostBeatSource` faults with `BeatFailed`, not the turn-worded `StepFailed`.
4. **Wire it into `LiveReplay`.** Keep `LiveReplay` the one entry point for P, Escape and the menu.
   - `LiveReplayParts` gets `required Func<BeatReplayLinks?> Battle`. `PlayedMatch` passes `() => _battles?.Replay`, because `_battles` is made after `_replay`.
   - `LiveReplay` makes the `BeatReplay` as its child in `_Ready` or the constructor, and exposes `public bool BeatsOn`.
   - `Toggle()`: when beats are on, leave them. Otherwise, when `Facts()` says `InBattle && ShowsBattle`, check `ReplayAvailability.Refusal` and start the beats. Otherwise keep today's code.
   - `Holds` and `Take` hand updates to the beats while they are on. `Leave()` also leaves the beats.
   - `_UnhandledInput` keeps its shape, but its Escape test reads `On || BeatsOn`. Today it is `key.Keycode == Key.Escape && On`, and `On` reads only the turn replay's stage, so Escape would not leave the beats. When Escape leaves the beats, call `links.EscapeUsed()` (Phase 6).
5. **`MatchUpdateReader.cs`** line 184: route `ReplayBeatsArrived or ReplayBeatArrived` to `sinks.Replay.Take` too.
6. **The facts.** In `PlayedMatch.cs` line 376, inside `ReplayLinks`:
   - make `On` read `_replay?.On == true || _replay?.BeatsOn == true`;
   - give `MatchFileMenu.ReplayFacts()` the two new inputs: add a `Func<(bool Shows, bool Busy)>?` init property to `ReplayLinks`, read from `_battles?.Replay` (`InBattleScene()` and `!CanStart()`);
   - change `ReplayOn` in the `BattleHostParts` to `() => _replay?.BeatsOn == true`.

   Keep `PlayedMatch` under 600 lines. Its long construction lines can take new arguments without new lines.

### Tests

The rules are tested in Phase 5. Run:

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay"
```

Check every touched Godot file for its line count.

### Documents

[doc/ux/replay-panel.md](../doc/ux/replay-panel.md):

- Add a section "Inside a Battle" under Availability. It covers:
  - who may replay: any client that shows the battle, through its own fog;
  - the label, the field and the slider;
  - that the button names stay turn-worded;
  - that Exit Battle and Ready are disabled and the drafts come back;
  - that held updates play after the leave;
  - that a battle that ends under the replay closes it with "The battle is over, so the replay was closed.";
  - that a beat out of the seat's sight answers "This beat was out of your side's sight.".
- Replace the row "Replay shows the turns of the world map…" with "While a battle opens, plays a beat or shows its result, and for a client that does not show the battle".
- Remove the Known Deviation "No battle beats", and add one for the left-out update and message dialogs of each beat, and one for beats that have no frame of their own (played while AI sides still planned), which the replay skips.
- Line 31 ("The recorded turns are the turns of the world map…"): say that inside a battle the steps are its beats.
- Change "Strategic and Tactical Differences" from "Strategic only" to the reference's one-level rule.
- Add `BeatReplay`, `BeatReplayLinks` and `HostBeatSource` to the Code Entry Points, plus `ReplayBeat` and `ReplayNoun`.

### Commit

"Replay the beats of the battle on screen"

## Phase 8: The Rules of Load Game… in a Match Between Computers

### What to Build

1. **`SaveLoadInput`** gets an init property `Hosted` (default false). It is true when this computer hosts the network game of the running match, also with no guest connected.
   - Note what `Kind` says today. `PlayersFeedModel.LeaveOf` gives `HostWithGuests` only while another human seat is held, so a hosted match with no guest reads `Solo`. That is why `Hosted` is needed and `Kind` alone is not enough.
2. **`SaveLoadAvailability.Load`:**
   - `MatchLoaded && Kind == LeaveKind.Guest`: disabled, with the new constant `LoadGuest = "Only the player who hosts this match can load a saved match."`.
   - `MatchLoaded && Hosted`: when resolving, disabled with `LoadWhileResolving`. Otherwise enabled with the new tip `LoadHosted = "Open a saved game from a file. This match ends for everyone and the saved match opens in a new lobby."`, or, when the match has ended, with the plain `LoadTip`, because nothing is left to end.
   - Remove `LoadNetwork`, and every use of it, after `Grep`. `SaveLoadAvailabilityTests` line 66 holds its text.
   - Solo keeps today's rules.
3. **`SaveLoadAvailability.NeedsConfirm`** returns false when `Hosted` is true. `LoadGameFlow.Open` asks the solo question ("The match in progress will be replaced…") before the panel whenever `NeedsConfirm` is true. A hosted load asks its own question after the seat dialog instead (decisions log), so without this change the host would be asked twice.
4. **The question.** Add its texts to `AgentWars.Presentation/Lobby/SaveLoadMessages.cs`, beside the solo question's `LoadQuestionHeading`, `LoadQuestionBody` and `LoadQuestionConfirm`:
   - `HostedLoadHeading`: "Load a saved game?";
   - `HostedLoadBody`: "This match ends for everyone and is saved. The players who joined are sent back and can join the saved match's lobby once you open it to players.";
   - `HostedLoadConfirm`: "Load". `ConfirmDialog` has a fixed Cancel button.
   - Ask it only while the hosted match has not ended, as the solo question is asked only over a live match (`NeedsConfirm` without the `Hosted` exception). A finished match loads after the seat dialog with no question.

### Tests

Extend `SaveLoadAvailabilityTests`:

- A guest is disabled with `LoadGuest`.
- A host with guests, and a hosted match with no guests, are enabled with `LoadHosted`.
- A hosted match that resolves is disabled.
- A hosted match that has ended is enabled with `LoadTip`.
- `NeedsConfirm` is false for a hosted match and unchanged for solo.
- Solo is unchanged.

Run:

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SaveLoad"
```

### Commit

"Decide Load game for the host and the guests of a networked match"

## Phase 9: Load a Saved Match From the Menus of a Hosted Match

The user chose this flow:

1. The host player's Load game… opens the Load panel.
2. The chosen file shows the lobby's seat dialog (Me, Open human seat, Play as AI).
3. The client asks the question.
4. The running match is saved and ended.
5. The saved match's lobby opens as Load saved match does: guests are told the host left, and join again.

### What Was Found in the Code

The planning stage asked for three checks. They are settled:

- **The menu's Load game… does nothing in a hosted match today.** `GameClient.ShowMatch` passes `FileLinks = joined ? null : _soloLoad.Links()`, and a hosted match comes through `_join.MatchReady` with `joined` true, so `MatchFileMenu._load` is null. A hosted match with no guest even shows the entry enabled, because its `Kind` reads `Solo`.
- **The Load panel reads `GameClient.LoadFacts()`, not the menu's facts.** `SoloLoadFlow` hands `LoadFacts` to `LoadGameFlow`, and `LoadGameFlow.Open` refuses when `SaveLoadAvailability.Load(_facts())` is disabled. `LoadFacts` gives `Guest` whenever `_joined` is true, which includes the host. So `LoadFacts` must change, even though it is in `GameClient`.
- **The lobby's seat dialog does not show over a match.** `ModalDialog` is a `Control`, and `HostedLobbyOpener.Prepare` adds `HostLoadFlow.Dialog` to the `NetworkLobbyScreen`, which is hidden while a match runs. But `LoadGameFlow` has its own `LoadSavedDialog` (`_seats`) and `ConfirmDialog` (`_question`) under the interface root, and they already show over a running solo match. So the hosted flow uses those, and `HostLoadFlow` is not involved.
- **How the hosted game is freed.** During a match `JoinFlow._session` is null (`FinishLoad` let go of it), and the `PlayedMatch` owns the `HostingMatchSession`. `GameClient.FreeMatch()` calls `_match.Free()`, whose `_ExitTree` calls `_session.Close()`. That runs `HostingMatchSession.CloseAsync` through `MatchSession.Closings`: `_game.LeaveAsync(_client)` ends the hosted game for everyone, with the host-left goodbye, and leaves the open turn in the file. This is what Leave match does too (`ReturnToLobby` frees the match the same way, then shows the title screen, which a load must not do). `FreeMatch` is already in `SoloLoadParts`.
- **`Stage.BeginLoaded` after the free.** `HostedLobbyOpener.ReplaceWithSaved` already runs `ResetFlow` and then `BeginLoaded` without waiting, and the new game opens a different file. But the old game's listener and file close on the thread pool, and `TitleContinue` already waits for `MatchSession.Closings.Count == 0` before it reads the folder for the same reason. Wait the same way, with the loading screen up, before `BeginLoaded`. `Stage.IsStarting` is false and `FlowIsIdle()` is true during a match, so nothing else blocks the start.
- **The new lobby's door starts shut** ([doc/ux/network-lobby.md](../doc/ux/network-lobby.md)), as after the lobby's own Load saved match. Guests join again once the host presses Open to players.

### What to Build

1. **Facts, in two places.**
   - `MatchFileMenu.SaveLoad()`: set `Hosted`. Pass it through `MatchFileSources` as a new init `Func<bool> Hosted`, set on the existing line 376 of `PlayedMatch` as `Hosted = () => _session is HostingMatchSession`.
   - `GameClient.LoadFacts()` (line 575): edit the one line in place. With `bool hosted = _match?.Network is not null` (`HostedLobbyOpener.PlayFor` gives a `NetworkPlay` only for a `HostingMatchSession`), the kind is `Guest` only when `_joined && !hosted`, and the record gets `{ Hosted = _match?.Network is not null }`. The line count must stay at 599.
2. **The links.** In `GameClient.ShowMatch` (line 536), give a hosted match the load link on the same line: `FileLinks = joined && started.Session is not HostingMatchSession ? null : …`. For a hosted session pass `_soloLoad.Links() with { LoadedName = null }`, because `SoloLoadFlow.IsLoading` stays true after a solo load until the next start, and the hosted match would toast an old file's name.
3. **The Load panel in hosted mode.** In `LoadGameFlow`, when `_facts().Hosted` is true:
   - `Open()` asks nothing before the panel (Phase 8 makes `NeedsConfirm` false);
   - after a file was inspected without a problem, a finished match is refused in the panel with `AgentWars.Host.Lobby.LobbyRefusedException.FinishedMatch`, as `HostLoadFlow.ShowHeader` does;
   - otherwise it shows `_seats.ShowRows(subtitle, LoadHandoverModel.Rows(header), wasHuman)`, the lobby's rows (Me, Open human seat, Play as AI), also when only one human seat is active. Remember which mode the dialog was opened in, and on `Confirmed` resolve with `LoadHandoverModel.Resolve(header, choices)` in hosted mode and `SoloResolve` in solo mode;
   - after the seat dialog, while the match has not ended, ask the Phase 8 question with a second `ConfirmDialog` (`_hostedQuestion`), because `_question.Confirmed` is wired to `ShowPanel`. On its Load, or at once for a finished match, raise `LoadChosen(file, handover)`;
   - Cancel in the panel, the seat dialog or the question leaves the match running and costs nothing.
   - The running match's own file is already skipped by `SavedMatchFiles.Newest` and refused as in use by `MatchFileInspector`, as in solo.
   - `LoadGameFlow` is at 291 lines, so this fits. Keep the rules that can be tested (which rows, when to ask) in Presentation, for example a `LoadHandoverModel.Hosted…` helper, with tests.
4. **Routing.** `SoloLoadFlow.Begin(file, handover)` starts a solo load today.
   - Add `required Action<string, LoadHandover> HostedLoad { get; init; }` to `SoloLoadParts`.
   - At the top of `Begin`, after the `Start.IsRunning` check, when `_parts.Facts().Hosted` is true: call `_parts.FreeMatch()`, then `_parts.HostedLoad(file, handover)`, and return.
   - In `GameClient` line 209, the parts are one line. Add `HostedLoad = (file, handover) => _join.Hosting.ReplaceMatchWithSaved(file, handover)` on that line. `_join` is made on line 212, after this line, but the lambda reads it only when it runs.
5. **`HostedLobbyOpener.ReplaceMatchWithSaved(string file, LoadHandover handover)`:**
   - Return when `Stage.IsStarting`.
   - Call `Prepare()`, so the driver, the host player's name and Load saved match are wired as for any hosted lobby.
   - Show the loading screen (`ShowLoading()`), then wait in `_Process` until `MatchSession.Closings.Count == 0`, as `TitleContinue` does, and then call `Stage.Driver?.Reset()`, set `Stage.FullDetail` and call `Stage.BeginLoaded(Packs(), Maps(), Options().Matches, Commanders, file, handover)`. A failure shows on the loading screen through the existing `ShowFailure`, and Back there goes to the title screen.
   - It needs no `ResetFlow`, because `JoinFlow` holds no session during a match; calling it does no harm.
6. **A failed hosted start.** The file was inspected in the panel, so a damaged or unfit file is refused there while the match still runs. A failure after that point (a pack that cannot be read, a file that went away) shows on the loading screen with the old match already ended. The old match's file keeps its open turn, so Continue can reopen it. Say this in [doc/ux/save-and-load.md](../doc/ux/save-and-load.md).
7. **Guests.** The menu shows Load game… disabled with `LoadGuest`. The new-game bar is hidden over a match, so nothing else changes.
### Tests

The rules are tested in Phase 8. Add tests for any Presentation helper this phase adds (such as which rows the hosted panel shows, and when it asks), in `LoadHandoverModelTests` or beside it. Run:

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SaveLoad|FullyQualifiedName~LoadHandover"
```

Check the line counts of `GameClient.cs`, `HostedLobbyOpener.cs` and `LoadGameFlow.cs`.

### Documents

- [doc/multiplayer-v1.md](../doc/multiplayer-v1.md):
  - Remove "Replay of a battle's beats" and "Loading from the menus of a match between computers" from Not Built Yet.
  - In Save and Load, and in The Lobby of a Saved Match, say that the host player's Load game… opens the saved match's lobby in the same way, after the question, and that a guest cannot load.
  - Correct Charts, Relationship Graph and Replay if it says beats are not replayed.
- [doc/ux/save-and-load.md](../doc/ux/save-and-load.md):
  - Replace the line "In a match between computers: disabled, …" and the paragraph "Load game… loads in solo play only." with the host and guest rules, the panel's hosted mode, the seat dialog, the question and the lobby.
  - Update "A guest's sentences are new…" under Known Deviations.
- [doc/ux/game-menu.md](../doc/ux/game-menu.md): "in solo play only" becomes the host rule.
- [doc/ux/network-lobby.md](../doc/ux/network-lobby.md), Load Saved Match: say that the same seat dialog also opens from the game menu's Load game… during a hosted match, that the match then ends for everyone after the question, and that the new lobby's door starts shut, so guests join again once the host opens it.

### Commit

"Let the host player load a saved match from the menus of a networked match"

## Phase 10: Status Lines and Release Notes

Update every sentence that says beats are not replayed or that a networked match cannot load. `Grep` for "beats are not replayed", "Battle beats are not replayed", "replay of a battle's beats", "can't be reopened" and "in solo play" in `doc/`, `AGENTS.md` and `README.md`. The known places:

- [AGENTS.md](../AGENTS.md), The Project:
  - Remove "Battle beats are not replayed." and say that inside a battle P steps through its beats.
  - Say that the host player of a networked match loads a saved match into a new lobby from the game menu.
- [README.md](../README.md):
  - The status paragraph, the same two changes.
  - "Coming soon": drop the replay of a battle's beats.
- [doc/README.md](../doc/README.md):
  - The status paragraph.
  - The `save-files.md` row: "The replay of a battle's beats is not" goes.
- [doc/save-files.md](../doc/save-files.md):
  - What Is Not Built: remove the beat replay bullet.
  - "Fewer recorded events" stays.
- [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md), lines near 27, 162 and 520: say the beat replay is built.
- [doc/release-checklist.md](../doc/release-checklist.md), Release Notes:
  - Remove "Replaying the beats of a battle is not built yet."
  - Replace "**A match can't be reopened.** …" with the truth: the game saves every match, Continue and Load game open it again, and the host of a networked match opens it in a new lobby.
  - Read the notes as they are on main, because main changed the file.
- [doc/ux-specification.md](../doc/ux-specification.md): check the game menu row, which says "Save is host-only, and not built", and correct whatever is wrong.
- Places the grep above misses, because they say "turns of the world map only" or "does not reach the battle":
  - [doc/combat-rules-v4.md](../doc/combat-rules-v4.md) line 150, "The replay of a battle." (check whether it sits in a list of reference behavior the port lacks, and remove or reword it);
  - [doc/ux/modes-and-transitions.md](../doc/ux/modes-and-transitions.md) line 190, "Replay over a match covers the turns of the world map only…";
  - [doc/ux/tactical-battle-controls.md](../doc/ux/tactical-battle-controls.md) line 108, the Known Deviation "Replay does not reach the battle."
  Also `Grep` for "world map only" and "Replay does not reach".

Run `dotnet build` only to confirm that nothing else changed.

### Commit

"Say that the beat replay and the networked load are built"

## Order and Dependencies

| Phase | Depends on | Independently verifiable by |
|---|---|---|
| 1 | None | Presentation tests |
| 2 | None | Host lobby test |
| 3 | None | Core and Host replay-step tests |
| 4 | 2, 3 | Host replay request tests |
| 5 | None | Presentation replay tests |
| 6 | None | Build |
| 7 | 4, 5, 6 | Build and Presentation tests. The client is tried in the "Try the feature" stage |
| 8 | None | Presentation tests |
| 9 | 8 | Build and Presentation tests. The client is tried in the "Try the feature" stage |
| 10 | 7, 9 | Build |

## What the "Try the Feature" Stage Should Look At

Use scratch `APPDATA` and `LOCALAPPDATA`, and a scratch `matches=`.

- **Beat replay as a party.** `match=western_europe sides=3`, fight a battle from the list, play two beats, then:
  - press P: the label reads "Replay · Beat 3 of 3";
  - step back, play;
  - check that Exit Battle and Ready are disabled;
  - leave, and check that the drafts are back.
- **Beat replay as an observer.** `observe=on ai-only-battles=balanced`, with P inside a battle. Leave the replay with Escape and check that the battle stays on screen (the watch is not left by the same press).
- **The battle ends under a replay.** Leave a two-human battle from the other client while one replays: `host=on load=…two-humans-seen.sqlite network=this-computer` and a `join=`.
- **The networked load.** In a hosted match with a guest:
  - Load game… → panel → seat dialog → question → the guest's goodbye → the new lobby → Open to players → the guest joins again;
  - the same with no guest connected, which today shows the entry enabled and does nothing;
  - Cancel at each of the three dialogs leaves the match running;
  - a damaged file and the running match's own file are refused in the panel with the match still running;
  - the host's own result strip or goodbye handling shows nothing wrong when `FreeMatch` closes the hosted session (the `NetworkResultFlow` watches `_match`);
  - the guest's Load game… is disabled with its tip.
- **The `ai-seats=` refusal.** `load=…two-humans-seen.sqlite ai-seats=2` shows the new sentence on the loading screen, and the log has no "Map western_europe loaded" line before it. `ai-seats=2,3` loads.

The sample battle files come from `SampleBattleMatchTests` with `AGENT_WARS_SAMPLE_BATTLES` set (AGENTS.md).
