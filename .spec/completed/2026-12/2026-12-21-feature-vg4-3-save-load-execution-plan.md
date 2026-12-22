# Execution Plan: Saving, Loading and the Replay of the Port's Own Matches

This plan builds what remains of **Milestone G4.3** in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md): Save game…, Load game… with its list of recent matches and Browse…, Continue on the title screen, and the replay of the port's own matches through Playback… and the P key. The charts and the full end-of-match screen of G4.3 are already built.

The binding choices are in [the decisions log](2026-12-21-feature-vg4-3-save-load-decisions.md). Read it first. When this plan and a User row disagree, the User row wins. The Agent rows written with this plan explain the choices below that the user did not make.

## How to Work With This Plan

- Do the phases in order. Each phase builds, passes its own tests and can be reviewed as one commit.
- Before a phase, read every file and document section it names. This plan gives the contracts, and the code gives the details. Names of new types are proposals. Check them against rule 14 and the neighboring files, and when the code already has a better name, use it and log the change.
- Update the named documents in the same phase as the behavior. The last phase only closes gaps.
- Stop and report when a phase seems to need a change to a User decision, to game rules, or to the match file format.

### Rules That Are Easy to Break

- **The host decides what a client sees.** A replay step reaches a client only through the host, projected for the client's seat with fog, unless the client observes every side or the match is over. A step never goes to another client. Each new host message gets a test that says who gets it and what it leaves out.
- **No path in a log line, an exception message that is logged, or a protocol message.** A folder name can hold a person's name. Log a refusal by its problem or exception type, never with the file's name. The toasts "Saved {file name}." and "Loaded {file name}." show only the file name, on screen, and never reach the log or the Reports tab.
- **A save never crosses the network.** Saving is in-process for the player whose computer hosts the match. No client message carries a path.
- **The match file's format does not change.** No table, column or stored value is added, so the version stays 9. Reading the records of an open file goes through the writer's own connection.
- **Only the session's event loop changes match state or sends to a client.** Work done on another thread posts a session event, and the loop sends the answer.
- **`AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot, and Host and Presentation do not reference each other.** Every sentence, count and decision goes in `AgentWars.Presentation` or `AgentWars.Host`, with tests. The Godot project has no test project and holds no rules. A Presentation model takes an input record that Presentation owns, and the Godot side copies host values into it.
- **The interface matches the reference.** Take wording, order and behavior from the reference at `v3.10.3` (`doc/ux/save-and-load.md`, `doc/ux/replay-panel.md`, `doc/ux/game-menu.md`, `doc/ux/control-tooltips.md`). The exact reference sentences this plan uses are quoted below. Every difference goes under Known Deviations in the element document, with its reason.
- **No plan labels** (phase numbers, "G4.3", decision numbers) in code, comments, test names, commit messages or the decisions log.
- **600 lines per file, and at most six arguments per method.** See Files at the Limit. Put new behavior in new classes. Never use partial files to get under the limit.
- **Orienting XML comments** on every type and member: a summary, then Purpose, When to use, Expected outcome and Exceptions. Copy the form from a neighboring file.
- Use invariant culture, ordinal comparison and `\n` for text. Keep each file's existing line endings, because some files use CRLF (`GameClient.cs` does).
- Commit the `.cs.uid` file of each new Godot script. Undo import rewrites with `git checkout -- AgentWars.Godot/Assets`.
- **Overlap with other work.** PR #37 changes `AgentWars.Host/Saving/OpenedMatch.cs`, `SavedMatch.cs`, `Hosting/MatchBuilder.cs`, `Runner/LoadedRun.cs`, `Runner/LocalMatch.cs`, `AgentWars.Godot/Play/MatchReports.cs` and `PlayedMatch.cs`, and splits `AgentWars.Godot/Chrome/CommanderPopover.cs`. The next G8.1 work touches `AgentWars.Host/Saving` and `AgentWars.Host/Recording`. Do not edit `OpenedMatch.cs`, `SavedMatch.cs`, `MatchBuilder.cs`, `LoadedRun.cs` or anything in `AgentWars.Host/Recording`. Keep the edits to `LocalMatch.cs` and `PlayedMatch.cs` to the few lines named below.

### Files at the Limit

These are the line counts on the branch today. Before a phase adds to one of these files, it first moves one whole responsibility out, into a class of its own (never a partial file), until the file is at the "Room first" size. Then it adds at most the "Adds" lines. The same limit holds for test files. Count with `wc -l` after each phase.

| File | Lines | Phases that touch it | Room first | Adds, at most |
|---|---|---|---|---|
| `AgentWars.Godot/Play/GameClient.cs` | 572 | 7, 8 | 7 moves the saved-match load (`BeginLoad`, the load half of `FinishStart`) into `SoloLoadFlow`, down to 540 or fewer | 25 in all |
| `AgentWars.Godot/Play/PlayedMatch.cs` | 595 | 6, 10, 11 | 6 moves one responsibility out, to 560 or fewer (the end-of-match handling around `_chrome.Ends` is a candidate) | 25 in all |
| `AgentWars.Godot/Play/MatchChrome.cs` | 558 | 10 | none | 20 |
| `AgentWars.Host/Sessions/HostSession.cs` | 593 | 2, 3 | none | 6 in all (1 in phase 2 for the map, 5 in phase 3). If more is needed, move a responsibility out first |
| `AgentWars.Godot/Chrome/LobbyScreen.cs` | 596 | 7 | 7 moves the new-game bar (the `PanelContainer` built with Back, the title, Load game…, Settings and the recording picker) into a class of its own, such as `NewGameBar`, down to 560 or fewer | 15 |
| `AgentWars.Host/Hosting/HostedGame.cs` | 594 | none | none | 0. `HostedGame.Run` is already public, so add to `HostedRun.cs` instead |
| `AgentWars.Core/Storage/MatchDatabase.cs` | 585 | 1 | 1 moves `DeleteQuietly` and the copy helper (`Copy`) or another private block into a helper class, to 540 or fewer | 45 |
| `AgentWars.Godot/Play/MapInput.cs` | 571 | 10 | none | 10 |
| `AgentWars.Host/Clients/SeatClient.cs` | 561 | 3 | none | 15 |
| `AgentWars.Godot/Replay/ReplayPlayer.cs` | 567 | 9 | none | 10 net. Moving the frame read into the source should make it shorter |
| `AgentWars.Host/Clients/RemoteConnection.cs` | 545 | 3 | none | 15 |

### Checks for Each Phase

Run only the targeted tests that the phase names. Build first, and stop if the build fails, because a test run on an old build proves nothing:

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~<name>"
```

- Check that each filter runs at least one test.
- When a phase adds a public type, also run `dotnet test AgentWars.Guardrails.Tests --no-build`, which is fast.
- A phase that changes `AgentWars.Godot` is checked by the build and by the tests of its Presentation models. Do not start the client in these phases. A later stage runs it.
- Tests must last. Use no fixed ports, no short time limits, no sleeps, and no dependence on test order. Wait for a condition, and give a hang limit of minutes. Use `TemporaryFolder`, a fake `TimeProvider` where time matters, and the harnesses in `AgentWars.Host.Tests/Support` (`SessionTestHarness`, `TestClient`, `InProcessTopology`, `MapFixture`, `HostedGameRig`).
- Tests that need a match file with records can play a short scripted match into a `TemporaryFolder`, as `AgentWars.Host.Tests/Recording/MatchRecordingTests.cs` does, or create one with `MatchDatabase.CreateAsync` as `AgentWars.Core.Tests/Storage/MatchDatabaseTests.cs` does.

## Scope

**In:**

- The game menu's Save game…, Load game… and Playback….
- The title screen's Continue and Load game.
- The new-game screen's Load game…, which is shown disabled today.
- A load of a `.agentwars` file always works on a copy, wherever the file is.
- The Load panel with the recent matches and Browse….
- The seat dialog for a solo load.
- The P key.
- The replay of strategic turns, over a running match and over a finished match.
- Telling `.agentwars` files of the two programs apart.
- Removing the solo questions before Leave match, Quit and Start.
- The documents.

**Out:**

- Replaying battle beats. Inside a battle, P is refused with a sentence.
- How to play.
- A screen for handing a seat over during a match.
- Replay for a guest after the match has ended.
- The reference's replayed update dialog and message dialog on each step.
- The replay's commander-card and Orders-tab details listed in phase 10.

Each one left out is listed as a Known Deviation with its reason.

## What the Reference Says, Quoted

Use these sentences exactly. They come from `src/shared/saveLoadAvailability.ts`, `src/shared/replayNavigation.ts`, `src/renderer/replay/replayMode.ts`, `src/renderer/gameplay/saveLoadMenu.ts` and `doc/ux/control-tooltips.md` at `v3.10.3`.

| Where | Sentence |
|---|---|
| Save, no match | There is no match to save. |
| Save, new-game screen over a live match | Close the new-game screen to save the match under it. |
| Save, resolving | Save game is available again once this turn or beat finishes resolving. |
| Save, can be clicked | Save this match to a file. |
| Save, finished match | Save this finished match to a file, to load and replay it later. |
| Load, resolving | Load game is available again once this turn or beat finishes resolving. |
| Load, over a live match | Open a saved game from a file. The match in progress is replaced. |
| Load, otherwise | Open a saved game from a file. |
| Load question | Title "Load a saved game?", body "The match in progress will be replaced. Save it first if you want to keep it.", buttons "Load…" and "Cancel", with Cancel focused |
| Toasts | Saved {file name}. · Loaded {file name}. · The game could not be saved. |
| Playback… tip | Check to step through the turns already played. Uncheck to return to the live match. Same as the P key. |
| Replay refused while resolving | Replay is available once this turn finishes resolving. |
| Replay with no turns | This match has no recorded turns to replay yet. |
| A step that fails | That turn could not be loaded. |

The port's own sentences, which are new:

| Where | Sentence |
|---|---|
| Save, a guest of a match between computers | Only the player who hosts this match can save it. |
| Load, a match between computers | Leave the match first. Loading here would end this match for the other players. |
| Replay refused inside a battle | Replay shows the turns of the world map. It is available again once this battle ends. |
| Playback for a guest after the match ended | The replay of a finished match is available on the computer that hosted it. |
| A port match file given to Watch a recording | This file is a saved match of this version of Agent Wars. Open it with Load game. |
| An Electron recording given to a load | This file is a recording of the Electron version of Agent Wars. Open it with Watch a recording. |
| Load panel, no saved match | No saved matches yet. |
| A replay request while another of the same client is loading (never shown in normal play) | Wait for the turn that is loading. |

## Phases

### Phase 1: Reading the Records of an Open Match File, and Telling the Two `.agentwars` Kinds Apart

**Goal.** The host can read recorded steps while its match file is open and locked. A load refuses an Electron recording with a sentence that names the right button, and Watch a recording does the same for a port match.

**Read first:**
- `doc/save-files.md` (The Recorder, When a File Is Refused).
- `AgentWars.Core/Storage/MatchDatabase.cs`, `MatchFile.cs`, `MatchFileChecks.cs`, `MatchFileMessages.cs`, `MatchFileProblem.cs`.
- `AgentWars.Core/Storage/Records/MatchRecordReader.cs` and `StepKey.cs`.
- `AgentWars.Core/Recordings/RecordingHeader.cs` and `RecordingMessages.cs`.
- `AgentWars.Presentation/Diagnostics/FailureTexts.cs`.

**Do:**

1. Make room in `MatchDatabase.cs` (see Files at the Limit).
2. Let `MatchRecordReader` work over a connection that it does not own:
   - Add an internal factory, such as `MatchRecordReader.Over(SqliteConnection connection)`.
   - It must not list the steps when it is made, because it runs on the writer's loop for every replay request, and `Open`'s list uses a `List.Contains` check that is quadratic in the number of steps. Make `Steps` lazy for a reader made by `Over` (read on first use), or leave it empty and document that `Over` readers use only `StrategicTurns`, `EventsOf`, `Payload` and `FrameAt`. Choose one and test it.
   - Its `Dispose` must not close the connection. Keep `Open` as it is.
3. Add `MatchRecordReader.StrategicTurns()`:
   - It returns, in ascending order, the turn numbers of the step keys that have no battle and have at least one `frame` row.
   - It uses one query (`SELECT DISTINCT step_key FROM match_records WHERE kind = 'frame'`) and parses with `StepKey.TryParse`.
   - A key that does not parse throws `MatchStorageException`, as `Open` does.
4. Add `Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken)` to `MatchDatabase`:
   - It runs on the writer's loop, after the waiting steps are written, the same way a copy runs. Add a read delegate to the private `Request`.
   - It gives `read` a reader made with `Over` on the file's own connection.
   - An exception from `read` faults only the returned task. It must not stop the loop and must not set `_fatal`.
   - A closed database throws `MatchStorageException`, as `SaveCopyAsync` does.
5. Add `MatchFileProblem.ElectronRecording`:
   - `MatchFileChecks.CheckFirstBytes` returns it when the SQLite header's application id is the Electron one, `0x41575356`. Move that constant from `RecordingHeader` into a shared, internal or public `const` in `AgentWars.Core/Storage`, and use it from both places.
   - `MatchFileMessages.For` gives the new sentence from the table above.
   - Search every `switch` over `MatchFileProblem`, including the client's `FailureTexts.ForLoad`, and handle the new value.
6. Change `RecordingMessages`' `PortMatch` sentence to the new one from the table.
7. In `AgentWars.Godot/Play/HostLoadFlow.cs`, add `*.agentwars` to the "Saved match" filter, so the lobby's Load saved match accepts a saved copy.
8. Keep the path that the player chooses for a save out of the log and out of exception messages. Today `SaveCopyAsync` logs the target at Debug (line 326), `Copy` logs it at Info and Error (lines 544, 549), and both put it in a `MatchStorageException` message (lines 330, 551). Log and say "a copy of the match file" instead, with the exception type for a failure. The automatic saves share `Copy`, so this also covers them. The match file's own path may stay, as it does in the other lines of the class.
9. A `.agentwars` file always loads from a copy, wherever it lies (the user's decision). In `AgentWars.Core/Storage/MatchFileCopy.cs`, `Prepare` returns the path unchanged only when the file lies directly in the matches folder **and** its extension is not `.agentwars` (ordinal ignore-case). Every other file is copied as now, with a new match ID. This applies to the console's `--load`, the client's `load=`, the lobby's Load saved match, and every load this plan adds.

**Tests:**
- `MatchDatabaseTests` or a new `MatchDatabaseReadTests` in `AgentWars.Core.Tests/Storage`:
  - A read of an open database sees a step that was appended just before it.
  - A throwing read faults its task, and a later `FlushAsync` still succeeds.
  - A read after `DisposeAsync` throws `MatchStorageException`.
- `MatchRecordReaderTests`: `StrategicTurns` leaves out battle steps and turns with no frame, and `Over` does not close the borrowed connection.
- `MatchFileChecksTests`: a file with the Electron application id is refused as `ElectronRecording`, and a random SQLite file is still `NotAMatchFile`.
- The tests of `RecordingMessages` and `FailureTexts` that check sentences.
- `MatchDatabaseTests`: a failed copy's exception message does not hold the target folder's name.
- `MatchFileCopyTests` (or the existing tests of `MatchFileCopy`): a `.agentwars` file directly in the matches folder is copied under a new name with a new match ID and stays unchanged, and a `.sqlite` file there is still opened in place.

**Documents:** in `doc/save-files.md`, add the new row to the When a File Is Refused table, and in Where a Loaded Match Writes and Differences From the Reference, say that a `.agentwars` file is always copied first, as the reference does. In `doc/ux/replay-panel.md`, update the refused-files row for a port match.

**Checks:** Core tests filtered on `MatchDatabase|MatchRecordReader|MatchFileChecks|MatchFileCopy|RecordingMessages`, Presentation tests filtered on `FailureTexts`, and Guardrails.

### Phase 2: Building a Replay Step on the Host, and the Host Player's File Access

**Goal.** One pure host type turns a recorded turn into what a viewer may see. The client process that hosts a match gets an in-process handle for saving a copy and for reading steps.

**Read first:**
- `AgentWars.Core/Views/MatchViewProjection.cs`, `AllSidesView.cs` and `UnitBirths.cs`.
- `AgentWars.Host/Recording/RecordTypes.cs`, `SeatPlaybackFacts.cs`, `StrategicResolutionFacts.cs` and `SightCuesFacts.cs`. Read them only, and do not edit them.
- `AgentWars.Host/Runner/LocalMatch.cs` and `AgentWars.Host/Hosting/HostedRun.cs`.
- `doc/save-files.md` (Steps and Frames, The Events, Who May See a Row).

**Do:**

1. Add `ReplayViewer` in `AgentWars.Host/Replay/`, a small record: either a seat, or every side.
2. Add `ReplayStep` in `AgentWars.Host/Replay/`, the host's value for one step:
   - `Turn`
   - `View`: the `MatchView` of frame `s{Turn}`
   - `ViewBefore`: the `MatchView` of frame `s{Turn-1}`, or null on the first turn or when that frame is missing
   - `Playback`: `TurnPlayback?`
   - `Sights`: `ImmutableArray<SightBeam>`
   - `Births`: `ImmutableArray<UnitBirth>`

   Use `required` init properties, because there are more than six members.
3. Add `ReplaySteps` in `AgentWars.Host/Replay/`, a static class with:
   - `ImmutableArray<int> Turns(MatchRecordReader reader)`, which returns `StrategicTurns()`.
   - `ReplayStep Build(MatchRecordReader reader, GameMap map, int turn, ReplayViewer viewer)`, with these rules:
     - **Views.** Read `FrameAt(new StepKey(turn, null, 0), map)`, and the frame of `turn - 1` when that turn is in `Turns`. For a seat, project each frame with `MatchViewProjection.For(map, state, seat)`. For every side, use `AllSidesView.For(map, state)`.
     - **Playback.** Take it from the events of step `s{turn-1}`. A seat viewer uses the `seat_playback` row whose `seat_id` is that seat. Every side uses the playback of `strategic_resolution`. A missing row gives a null playback, so the step shows without an animation.
     - **Sights.** Only for every side: the lines of every `sight_cues` row of step `s{turn-1}`. A seat viewer gets none.
     - **Births.** `UnitBirths.Of(map, state, view, an empty dictionary, seat or null)` on the frame of `turn`.
     - **A turn that is not in `Turns`.** Throw `MatchStorageException`. The message holds no path.
   - Read the record types through `RecordTypes` and the payload types through the reader's `Payload<T>`. Do not add record types.
4. Add `MatchFileAccess` in `AgentWars.Host/Replay/`. It wraps a `MatchDatabase` and a `GameMap` for the process that hosts the match:
   - `Task SaveCopyAsync(string path, CancellationToken)`.
   - `Task<ImmutableArray<int>> TurnsAsync(CancellationToken)`.
   - `Task<ReplayStep> StepAsync(int turn, ReplayViewer viewer, CancellationToken)`. Both reads go through `ReadRecordsAsync`.
5. Expose `MatchFileAccess` from `LocalMatch` (a property, at most 6 lines added) and from `HostedRun`.
   - `HostedRun` holds the database but no map, and `BuiltMatch` comes from `MatchBuilder.cs`, which this plan does not edit. Take the map from the session: add one internal line to `HostSession`, such as `internal GameMap Map => _match.Map;` (`HostedMatch.Map` exists).
   - `HostedGame.Run` is already public, so the client's `HostingMatchSession` reaches the access through `Game.Run`. `HostedGame.cs` needs no edit.
   - It stays usable after the session ends and until the match object is disposed, because the database stays open until then.
   - Its calls throw `MatchStorageException` after disposal.

**Tests:** `ReplayStepsTests` in `AgentWars.Host.Tests/Replay`. Play a short scripted match of two seats with fog on the Western Europe fixture into a `TemporaryFolder`, then:
- `Turns` lists 1 to N.
- A seat's step leaves out an enemy unit that the seat could not see in that frame, and the every-sides step includes it.
- The seat's playback equals that seat's `seat_playback` record.
- Turn 1 has no `ViewBefore`.
- A turn that is not recorded throws.
- A seat step has no sights.

`MatchFileAccessTests`:
- Save a copy during a running `LocalMatch` and open the copy with `MatchFileInspector.Inspect`.
- Read a step from an open match.
- After disposal, both calls throw.

**Documents:** none yet. Phase 12 describes the access.

**Checks:** Host tests filtered on `ReplayStepsTests|MatchFileAccessTests`, and Guardrails.

### Phase 3: Replay Requests in the Protocol

**Goal.** A client asks the host for the recorded turns and for one step, and gets only what its seat may see.

**Read first:**
- `doc/multiplayer-v1.md` (Charts, Relationship Graph and Replay).
- `doc/architecture-v1.md` (the protocol table).
- `AgentWars.Host/Protocol/ClientMessage.cs`, `HostMessage.cs`, `MessageCodec.cs`, `RequestRejected.cs` and `RejectionReason.cs`.
- `AgentWars.Host/Sessions/SessionRequests.cs`, `HostSession.cs` (`HandleAsync`), `SessionQueue.cs`, `Observers.cs`, `SeatClaims.cs` and `ConsultationSettled.cs` (the shape of a posted event).
- `AgentWars.Host/Clients/SeatClient.cs`, `UpdatePairing.cs` and `RemoteConnection.cs`.
- `AgentWars.Host/Clients/HostMessageLimits.cs`.

**Do:**

1. Add two client messages, each with its `JsonDerivedType`:
   - `ReplayTurnsRequest(int Request)`.
   - `ReplayStepRequest(int Request, int Turn)`.

   `Request` is a number that the client counts up, so that it can drop a stale answer.
2. Add two host messages:
   - `ReplayTurnsUpdate(int Request, ImmutableArray<int> Turns)`, with init properties `Failed` and `Refusal`.
   - `ReplayStepUpdate(int Request, int Turn, MatchView? View)`, with init properties `ViewBefore`, `Playback`, `Sights`, `Births`, `IsAllSides`, `Failed` and `Refusal`. With `Failed` true or a `Refusal`, the view is null or the minimal value that the codec allows. Choose the simplest valid form and test it.
   - `Refusal` is a sentence for the player, set when the host refuses the request. **Every replay request is answered with one of these two messages, carrying its `Request` number, never with a bare `RequestRejected`**, because a `RequestRejected` has no request number and would leave the client's read waiting.
   - Add bounds for both in `HostMessageLimits.Accepts`: the turn list at most a generous number of turns (such as 10,000), `Sights` and `Births` bounded as the live view's are, and `Refusal` within `MaxTextLength`.
3. Add `ReplayRequests` in `AgentWars.Host/Sessions`:
   - In the loop, `SessionRequests.Handle` passes any replay request to it at the top, before the seat switch, as it does for the clocks, and returns.
   - **Who is the viewer.** An observer, or a client that the existing rules let see every side, is every side. A seated client is its seat. A client with neither gets the replay answer with `Refusal = "Claim a seat first."`.
   - **One read at a time per client.** The request budget is released as soon as the loop handles a request, but the read then runs on the writer's loop, so a client could queue any number of frame reads and hold back the writing of turns. `ReplayRequests` keeps the clients that have a read in flight. A request from such a client is answered at once with `Refusal = "Wait for the turn that is loading."` and starts no read. The client's `HostReplaySource` sends one request at a time, so this never shows in normal play. The entry is removed when the answer is sent or the client drops.
   - **The read.** Start `ReadRecordsAsync` with `ReplaySteps.Turns` or `ReplaySteps.Build`. When it ends, still on the worker, encode the answer with `MessageCodec` and check its size. When it is larger than `SocketLimits.MaxLineBytes` less a margin, answer with `Failed = true` instead and log the turn and the size, because a line that is too long would end the connection. Then post a new session event `ReplayAnswered(ClientConnection Client, HostMessage Answer)` to the queue.
   - **A failed read** is logged with the turn and the exception type only. It answers with `Failed = true`.
   - **Sending.** `HostSession.HandleAsync` sends the answer to the client if the client is still attached, and adds no more than 5 lines (the phase 2 line uses the sixth).
   - **What it never does.** It never changes the state and never broadcasts.
   - **Budget.** Replay requests count against the request budget like any other request. Check that they do.
4. Give the session the store and the map that `ReplayRequests` needs. `HostSession` already holds the `IMatchStore`. Add `ReadRecordsAsync` to `IMatchStore` and to its test doubles (`RecordingMatchStore`, `TracingStore` and the one in `MatchRecordingTests`). A test double may answer with a `MatchStorageException`.
5. A finished match that is only shown (`FinishedMatchServing`) answers a replay request with the replay answer and `Refusal = "The match is over."`, not with its usual `RequestRejected`, for the reason above. The client uses `MatchFileAccess` after the end (phase 11).
6. On the client side:
   - Add `SeatClient.ReplayTurnsAsync(int request)` and `ReplayStepAsync(int request, int turn)`.
   - Add the two `ClientUpdate` kinds in `UpdatePairing`, such as `ReplayTurnsArrived` and `ReplayStepArrived`.
   - Make sure `RemoteConnection` passes them on.
   - A step holds two views. Measure the encoded size of an every-side step of the global map with six sides (a test that prints nothing but asserts it is under `SocketLimits.MaxLineBytes`). If it is not, stop and report, because the remedy (sending `ViewBefore` apart, or a smaller form) changes the protocol of this plan.

**Tests:** `ReplayRequestTests` with `SessionTestHarness`. The harness's default `RecordingMatchStore` has no file, so pass a real `MatchDatabase` made in a `TemporaryFolder` through the harness's `store` argument, and dispose it at the end:
- A seated client's step leaves out the enemy unit that its seat did not see.
- An observer's step holds it, and `IsAllSides` is true.
- A client with no seat gets a `Refusal` with its request number.
- An unknown turn answers with `Failed`.
- A second request while the first is in flight gets the wait `Refusal`, and a request after the answer is served.
- A second client gets nothing when the first asks.
- A request does not change the state or send a view to anybody.
- A finished match that is only shown answers with the over `Refusal` and its request number.

Add a codec round trip for the four messages to the existing message codec tests, and one test through `InProcessTopology` that a joined client gets its step.

**Documents:**
- `doc/architecture-v1.md`, the protocol table: replay requests are built, and save is in-process for the host player and is no client message.
- `doc/multiplayer-v1.md`: one sentence on how the replay rule is enforced.

**Checks:** Host tests filtered on `ReplayRequestTests|MessageCodec|UpdatePairing`, and Guardrails.

### Phase 4: The Rules of the Menu, the Title and the Questions

**Goal.** Every enabled state, tip and entry is decided in Presentation, with tests, before any screen uses it.

**Read first:**
- `AgentWars.Presentation/Panels/GameMenuModel.cs`, `GameMenuState.cs`, `TitleModel.cs`, `TitleEntry.cs` and `TitleAction.cs`.
- `AgentWars.Presentation/Players/LeaveMatchText.cs`, `ConfirmText.cs` and `LeaveKind.cs`.
- `AgentWars.Godot/Play/StartQuestions.cs`.
- The reference's `doc/ux/save-and-load.md` and `doc/ux/game-menu.md`.

**Do:**

1. Add `SaveLoadAvailability` in `AgentWars.Presentation/Panels`. It takes an input record with:
   - `MatchLoaded`
   - `MatchOver`
   - `Resolving`, true while Ready or a beat is in flight or its playback runs. Phase 6 fills it from the client's real sources (see there)
   - `NewGameScreenOver`
   - `Kind` (`LeaveKind`)
   - `ReplayOn`

   It returns `(bool Enabled, string Tip)` for Save and for Load, following the reference's order: the first rule that applies wins. Load stays enabled while the new-game screen is open, as in the reference, because the new-game screen's own Load game… uses the same rule (phase 7). It also returns whether a load must ask first (`loadNeedsConfirm`: a match is loaded and not over). Save and Load are disabled in a match between computers as follows:
   - Save is enabled for the host player and disabled with the guest sentence for a guest.
   - Load is disabled with its sentence in a match between computers, for host and guest alike.
2. Add `ReplayAvailability` in `AgentWars.Presentation/Replay`. It returns null when replay may start, or the refusal sentence:
   - Inside a battle, the battle sentence.
   - While resolving, the busy sentence.
   - A guest after the end gets the guest sentence.
   - "No turns" is decided later, by the answer.

   It also gives the tip of Playback…, which is the reference's tip when enabled and the refusal when not.
3. Extend `GameMenuState` with the values these need, and make `GameMenuModel.Create` use them. Save game…, Load game… and Playback… become real entries:
   - Playback… is a checkbox, checked while replay is on.
   - Remove the `Waiting` use for those three. How to play stays waiting.
4. Change the Leave tip: "End this match and open the new-game screen. It is saved, and Load game opens it again."
5. In `LeaveMatchText`, solo play asks no question. Add `bool Asks(LeaveKind kind)`, which is false for `Solo`, and remove `SoloBody`. Keep the network bodies.
6. In `StartQuestions`, remove the question about ending a running match. Keep the question about sides with no model or key.
7. In `TitleModel`:
   - Add `TitleAction.Continue` and `TitleAction.LoadGame`.
   - Change `EntriesFor` to take a `ContinueEntry?`, an input record with the map name, turn and save time, plus the host and join flags.
   - The order follows board 1: Continue (only when given), New game, Host multiplayer, Join multiplayer, Load game, Watch a recording, Settings, Quit.
   - The caption of Continue is "{Map} · Turn {N} · saved {ago}", with the ago text from `RecentGameRows.Ago`. Load game has no caption. Watch a recording keeps "Electron recordings".

**Tests:**
- `SaveLoadAvailabilityTests`: each row of the reference's order, and the network cases.
- `ReplayAvailabilityTests`.
- Update `GameMenuAndReadoutTipsTests` and `TitleModelTests`.
- Update `ConfirmTextTests` for the solo case.

**Documents:** none yet. Phases 7, 8 and 11 document the behavior when the screens use it.

**Checks:** Presentation tests filtered on `SaveLoadAvailability|ReplayAvailability|GameMenu|TitleModel|ConfirmText`.

### Phase 5: The List of Saved Matches, the Save File Name and the Solo Seat Choice

**Goal.** The Load panel's rows, Continue's choice, the suggested save name and the solo seat dialog are decided and tested outside Godot.

**Read first:**
- `AgentWars.Core/Storage/MatchFileInspector.cs`, `MatchFileHeader.cs`, `MatchFileSeat.cs` and `AutosaveFolder.cs`.
- `AgentWars.Presentation/Lobby/LoadHandoverModel.cs`.
- `AgentWars.Presentation/Network/RecentGameRows.cs`.
- `AgentWars.Godot/Chrome/LoadSavedDialog.cs`.
- Board 13 (`.spec/mockups/13-game-menu-settings.png`), whose save list decides the look of a row.

**Do:**

1. Add `SavedMatchFiles` in `AgentWars.Core/Storage`, with `ImmutableArray<SavedMatchFile> Newest(string matchesFolder, int count)`:
   - It takes the files directly in the folder, not in `autosaves`, with the extension `.sqlite` or `.agentwars`, ordered by last write time, newest first.
   - It inspects them in that order with `MatchFileInspector.Inspect` until it has `count` readable ones.
   - A file that cannot be inspected is skipped and logged with its problem only. This includes the running match's own file, which is in use.
   - A missing folder gives an empty list.
   - `SavedMatchFile` holds the path, the last write time (UTC) and the `MatchFileHeader`.
   - Add `NewestUnfinished(string matchesFolder, int scanLimit)`, which inspects at most `scanLimit` files (40) newest first and returns the first readable unfinished one, or null. Continue uses it, so eight finished matches in a row do not hide an older unfinished one. Test it.
2. Add `SavedMatchRows` in `AgentWars.Presentation/Lobby`. It turns an input record per file (map name, turn, finished, seat counts, save time) into rows:
   - **Heading:** "{Map} · turn {N}".
   - **Detail:** "{when} · {who}". `{when}` is "Now" under a minute, the time of day today, "Yesterday", or "Dec 8", all in invariant English. `{who}` is "solo" for one human seat, "{h} humans, {a} AI" for several humans, or "observed" for none. The detail ends with " · Finished" for a finished match.
   - **Empty list:** the sentence "No saved matches yet."
   - **Continue:** `SavedMatchRows.ContinueOf(...)` turns the file that `NewestUnfinished` found into the Continue entry's caption input.
   - Give `now` as an argument, a local `DateTimeOffset`, so tests fix the time. Convert each file's UTC write time to `now`'s offset before deciding "today" and "Yesterday", and test a time just before and just after local midnight with a non-zero offset.
3. Add `SaveFileName` in `AgentWars.Presentation/Lobby`:
   - `Suggest(string mapName, int turn, int? battleBeat)` gives "{Map} turn {N}.agentwars", or "{Map} turn {N} battle turn {T}.agentwars".
   - `WithExtension(string chosen)` adds `.agentwars` when the name does not already end in it (ordinal ignore-case).
   - Each character in `Path.GetInvalidFileNameChars()` plus `<>:"/\|?*` becomes a hyphen, so the result is the same on both systems. Trailing dots and spaces are removed.
4. Add a solo form of the seat dialog's rows in `LoadHandoverModel`: `SoloRows(MatchFileHeader header)` and `SoloConfirmable(choices)`.
   - The choices are `Me` and `Ai` only.
   - The rows are the active human seats and the active AI seats that a person held.
   - The default is `Me` on the first active human seat and `Ai` elsewhere.
   - It confirms only with exactly one `Me`.
   - `Resolve` walks the lobby's `Rows(header)` by index, so it would pair solo choices with the wrong seats. Add `SoloResolve(header, choices)` that walks `SoloRows(header)`, or let `Resolve` take the rows the choices belong to. Do not change what the lobby's dialog gets.
   - Add `bool NeedsSoloChoice(MatchFileHeader header)`, which is true when more than one active human seat exists. A file with one or none loads at once, as `load=` does. A file with one human seat and a seat a person held loads at once too, and that seat stays AI.
   - Test that the solo path gives the right `ToAi` and `ToHuman`, including `Me` on an AI seat that a person held.

**Tests:**
- `SavedMatchFilesTests` in Core: real files made with `MatchDatabase.CreateAsync` in a `TemporaryFolder`, an `autosaves` subfolder that is ignored, a damaged file that is skipped, the order, the count, and a missing folder.
- `SavedMatchRowsTests`.
- `SaveFileNameTests`.
- `LoadHandoverModelTests` for the solo rows.

**Documents:** none yet.

**Checks:** Core tests filtered on `SavedMatchFiles`, Presentation tests filtered on `SavedMatchRows|SaveFileName|LoadHandover`, and Guardrails.

### Phase 6: Save Game…

**Goal.** The game menu's Save game… writes a copy with the system's Save dialog.

**Read first:**
- `AgentWars.Godot/Play/GameMenuHost.cs`, `PlayedMatch.cs`, `IMatchSession.cs`, `MatchSession.cs`, `HostingMatchSession.cs` and `JoinedMatchSession.cs`.
- `AgentWars.Godot/Play/ClientSettings.cs`.
- `AgentWars.Godot/Replay/RecordingPicker.cs`, for the native dialog.
- `AgentWars.Godot/Play/MatchChrome.cs`, for the map toast.

**Do:**

1. Make room in `PlayedMatch.cs` (see Files at the Limit).
2. Add `MatchFileAccess? Files { get; }` to `IMatchSession`:
   - `MatchSession` returns the `LocalMatch`'s access.
   - `HostingMatchSession` returns the hosted run's access.
   - `JoinedMatchSession` returns null.
3. Add `SaveFolder` to `ClientSettings`, saved like the nickname. It is the last folder of a manual save or open outside the `autosaves` folder.
4. Add `SaveGameFlow`, a node in `AgentWars.Godot/Play`:
   - **The dialog.** It owns a native `FileDialog` in `SaveFile` mode, with the filter `*.agentwars` named "Agent Wars save" and the name from `SaveFileName.Suggest`. It starts in `SaveFolder` when that is still a folder, otherwise in the user's documents folder (`OS.GetSystemDir(OS.SystemDir.Documents)`).
   - **When a file is chosen.** It applies `SaveFileName.WithExtension`, calls `Files.SaveCopyAsync` on a worker, and polls the task in `_Process`.
   - **The result.** On success it shows "Saved {file name}." and remembers the folder. On failure it shows "The game could not be saved." and logs the exception type only. Cancel shows nothing.
5. In `GameMenuHost`, run Save game… through the flow. The menu state comes from `SaveLoadAvailability` (phase 4), with:
   - `Resolving` from the client's real signals. `AutomaticReadySources.Busy` (`PlayedMatch.cs` line 349) reads `_battles.Active`, `_runner.Busy` and `_waiting.Holds`, and `MatchReadiness` is not among them. Use those three, plus the viewer's own seat having pressed Ready for the open turn or beat (its `SeatPhase.Ready` in the newest seat list), which is the port's form of the reference's Ready in flight. Put the combination in one small function that Save, Load and replay all use, so the three never disagree.
   - The new-game screen state.
   - The leave kind.
6. Leave match and Quit in solo play act at once (`LeaveMatchText.Asks`).

**Tests:** the Presentation tests of phases 4 and 5 cover the decisions. Add no Godot tests. Run the build.

**Documents:**
- Add `doc/ux/save-and-load.md`, with the heading set of `doc/ux-specification.md`. This phase describes Save. Phases 7 and 8 add Load, the panel and Continue.
- Register it in `doc/ux-specification.md`'s routing table, replacing the `save-and-load.md` design row, and in `doc/README.md`.
- In `doc/ux/game-menu.md`: Save works, Leave and Quit ask only in a match between computers, and the old deviations about the questions and `load=` are gone.
- In `doc/ux/new-game-dialog.md`: the Known Deviation "Start over a match asks, which the reference does not" (line 92 today) goes, because phase 4 removed that question.
- In `doc/ux/control-tooltips.md`: the Save tips.

**Checks:** `dotnet build`, plus the Presentation filters of phase 4.

### Phase 7: Load Game… From the Game Menu

**Goal.** A player loads a saved match from the game menu, from the list or by Browse…, with the reference's question over a running match and the seat dialog when it is needed.

**Read first:**
- `AgentWars.Godot/Play/GameClient.cs` (`BeginLoad`, `FinishStart`, `ShowMatch`, `BeginStart`).
- `SavedMatchStarter.cs` (`SavedMatchPlan`), `HostLoadFlow.cs`, `MatchLaunch.cs` (`FailureSentence`).
- `AgentWars.Godot/Chrome/LoadSavedDialog.cs` and `ConfirmDialog.cs`.
- `AgentWars.Godot/Play/NewGameOverMatch.cs`.
- `AgentWars.Godot/Chrome/LobbyScreen.cs` (the new-game bar) and `doc/ux/new-game-dialog.md`.

**Do:**

1. Make room in `GameClient.cs`: move the saved-match load into `SoloLoadFlow` in `AgentWars.Godot/Play`, with no change in behavior.
2. Change `SavedMatchPlan` so that it names the file and the seat lists itself:
   - Add `File`, `ToAi` and `ToHuman`.
   - Make `RunAsync` use them instead of `Options.Load`, `Options.AiSeats` and `Options.HumanSeats`.
   - `load=` fills them from the options, so it behaves as before.
3. Add `LoadGamePanel` in `AgentWars.Godot/Chrome`. It is a modal panel in the look of board 13's Save game panel and the new-game screen's panels:
   - **Heading:** "Load game".
   - **Rows:** up to eight rows from `SavedMatchRows`, each with a Load button. The empty sentence shows when there are none.
   - **Buttons:** Browse… and Cancel. Escape is Cancel.
   - **Reading the list.** It reads `SavedMatchFiles.Newest(matches folder, 8)` on a worker each time it opens, and shows the rows when the read ends.
4. Add `LoadGameFlow` in `AgentWars.Godot/Play`. It owns the panel, the native Open dialog and the seat dialog:
   - **The Open dialog.** It is native, with the filters `*.agentwars, *.sqlite` named "Agent Wars save" and `*` named "Any file". It starts in `SaveFolder` when that is still a folder, otherwise in the matches folder.
   - **A chosen file.** A file from either source is inspected on a worker (`MatchFileInspector.Inspect`). A problem shows its `MatchFileMessages` sentence in the panel, and the running match is untouched.
   - **The seat dialog.** When `NeedsSoloChoice`, the flow shows the seat dialog with `SoloRows`. The dialog needs a solo mode with only the two choices and with Confirm enabled only when `SoloConfirmable`. Add that mode to `LoadSavedDialog` without changing the lobby's mode.
   - **Over a running match.** The question "Load a saved game?" comes first, before the panel opens, as in the reference. Cancel leaves everything as it was.
   - **The load itself.** It raises `LoadChosen(file, LoadHandover)`. `GameClient` frees the running match, as `BeginStart` does, and starts `SoloLoadFlow`.
   - **The folder.** A file chosen by Browse… outside the `autosaves` folder updates `SaveFolder`.
5. After a load that started from the client (`load=` included), the map toast reads "Loaded {file name}." once the first view is drawn.
6. In `GameMenuHost`, run Load game… through the flow. It is disabled in a match between computers (phase 4).
7. Turn on the new-game screen's Load game… (the user's decision). It is a disabled placeholder today (`LobbyScreen.cs` line 379).
   - First make room in `LobbyScreen.cs` (see Files at the Limit).
   - The button opens `LoadGameFlow`, with the state and tip from `SaveLoadAvailability`. Over a live match under the screen it asks "Load a saved game?" first. Over no match or a finished match it does not ask, as in the reference.
   - In a match between computers the new-game screen cannot open over the match, so the button never needs the network sentence there. Check that, and use the same rule if it can.

**Tests:** none new in Godot. The decisions were tested in phases 4 and 5. Run the build and the `SavedMatchStarter`-related Presentation tests, if any exist (`FailureTexts`).

**Documents:**
- In `doc/ux/save-and-load.md`: Load, the panel, the question, the seat dialog and the toasts.
- In `doc/ux/game-menu.md`: Load works.
- In `doc/ux/new-game-dialog.md` and `doc/ux/top-bar.md`: the new-game bar's Load game… works (line 59 of the dialog document today).
- In `doc/save-files.md`: One screen so far, Nobody has to save, and What Is Not Built.
- In `AGENTS.md`: the sentence "There is no other screen for saving or loading yet" becomes what is built.

**Checks:** `dotnet build`, and Presentation tests filtered on `FailureTexts|SavedMatchRows|LoadHandover`.

### Phase 8: Continue and Load Game on the Title Screen

**Goal.** The title screen offers Continue when an unfinished match exists, and Load game.

**Read first:** `AgentWars.Godot/Chrome/TitleScreen.cs`, `AgentWars.Godot/Play/TitleRouter.cs`, `GameClient.cs` (where the title is built and shown) and `doc/ux/title-screen.md`.

**Do:**

1. Each time the title shows, `TitleRouter` reads `SavedMatchFiles.NewestUnfinished(matches folder, 40)` on a worker. It builds the Continue entry from the result and gives it to `TitleScreen`. A file whose map pack is missing still shows Continue, and its refusal appears on the loading screen.
   - Until the read ends, Continue is not shown. The screen does not wait for it.
   - Focus goes to the first button, as now. When Continue appears it becomes the first button, and it gets the focus only if the player has not moved focus yet.
2. Continue loads its file through `LoadGameFlow` without the panel: inspect it, show the seat dialog when needed, then load.
   - A problem found at that point shows its sentence on the loading screen with Back. Back leads to the title, as other refused loads do.
3. Load game opens `LoadGameFlow`'s panel over the title.
4. `TitleRouter` grows by at most 30 lines. If it would pass 150, put the reading of the list in its own class.

**Tests:** none new. `TitleModelTests` and `SavedMatchRowsTests` cover the words and the choice.

**Documents:**
- In `doc/ux/title-screen.md`: the buttons, States, and Known Deviations. Continue and Load game are built. The deviation about recent games names the Load panel and the join screen.
- In `doc/ux-specification.md`: Front Screen and Status lines.

**Checks:** `dotnet build`, and Presentation tests filtered on `TitleModel`.

### Phase 9: A Frame Source for the Replay Player

**Goal.** `ReplayPlayer` reads frames from an interface, so a host can feed it. The Electron replay does not change.

**Read first:** `AgentWars.Godot/Replay/ReplayPlayer.cs`, `ReplayScreen.cs`, `RecordingHost.cs`, `AgentWars.Presentation/Replay/ReplayFrames.cs`, `ReplayFrame.cs` and `ReplaySequence.cs`.

**Do:**

1. Add `IReplayFrameSource` in `AgentWars.Presentation/Replay`, with:
   - `ImmutableArray<int> Turns { get; }`
   - `Task<ReplayFrame> ReadAsync(int step, CancellationToken cancellationToken)`, where `step` is an index into `Turns`, as `ReplayFrames.Read` takes now.
2. `ReplayFrames` implements it with `Task.Run(() => Read(step))`.
3. `ReplayPlayer` takes the interface and calls `ReadAsync` where it calls `Task.Run(() => frames.Read(wanted))`. Nothing else changes.
4. Add `ReplayFrameBuilder` in `AgentWars.Presentation/Replay`. It moves the part of `ReplayFrames.Build` that makes boards and the script into a static method. `ReplayFrames` and phase 10's source both use it.
   - Its inputs are the map, the turn, the view, the view before, the playback, the sights, the lost hexes, the hired units, the viewer and whether it observes. That is more than six, so it takes one input record that Presentation owns, such as `ReplayFrameInput`, with `required` init properties.
   - `ReplayFrames` passes the viewer null and observing true, as today. The host's source passes its seat, or null and true for every side, and no lost hexes, as the live `PlaybackRunner` does.

**Tests:** the existing `ReplayFramesTests`, `ReplayFramesSampleTests` and `ReplaySequenceTests` pass unchanged. Add one `ReplayFrameBuilderTests` case: with a view before and a playback, the frame has a script. Without a view before, it has none.

**Documents:** in `doc/architecture-v1.md`, the Replay line of `AgentWars.Presentation`.

**Checks:** Presentation tests filtered on `ReplayFrame|ReplaySequence`, and Guardrails.

### Phase 10: Playback Over a Running Match

**Goal.** P turns the replay on and off over a running match. The panel steps through the strategic turns that the host sends for this client's seat, and leaving shows the present.

**Read first:**
- The reference's `doc/ux/replay-panel.md`.
- The port's `doc/ux/replay-panel.md` and `doc/ux/input-map.md`.
- `AgentWars.Godot/Replay/ReplayScreen.cs` (how the panel, the grip, the seek row and the player are put together), `ReplayPanel.cs`, `ReplaySeekRow.cs` and `ReplayGrip.cs`.
- `AgentWars.Godot/Play/PlayedMatch.cs` (`_map.Show`), `MatchUpdateReader.cs`, `PlaybackRunner.cs`, `MapInput.cs`, `ChartsHost.cs`, `AutomaticReadyHost.cs`, `ReadyControl.cs` and `MatchChrome.cs` (`Update`).

**Do:**

1. Add `HostReplaySource` in `AgentWars.Godot/Play`, an `IReplayFrameSource`:
   - **Opening.** It asks `ReplayTurnsRequest` first. Its `Turns` are fixed at that answer.
   - **Reading.** `ReadAsync` sends `ReplayStepRequest` with the next request number and completes when the matching `ReplayStepArrived` comes. It builds the frame on a worker with `ReplayFrameBuilder` and `MapBoard.Create(map, view, viewer, observing: IsAllSides, hired)`.
   - **Stale, failed and refused answers.** An answer with an old request number is dropped. `Failed` faults the read with `MatchStorageException`. A `Refusal` faults the read too, and `LiveReplay` shows the sentence as a toast and leaves the replay when it was opening.
   - **One request at a time.** It sends the next request only after the answer to the last one, so the host's one-read-per-client rule never refuses it.
   - **When the match goes away.** When the match ends, the connection ends or the replay closes, every pending read is faulted or canceled, so the player never waits forever.
   - `MatchUpdateReader` hands it the two new updates.
2. Add `LiveReplay`, a node in `AgentWars.Godot/Play`, which owns the replay over a played match. It builds `ReplayPanel`, `ReplaySeekRow`, `ReplayGrip` and `ReplayPlayer` as `ReplayScreen` does, in the selection panel's place (the reference's), and adds the following:
   - **Turning it on.** On, when `ReplayAvailability` allows, it asks for the turns. When the list is empty it shows the no-turns toast and stays off. Otherwise it opens on the last turn. A refusal shows its sentence as a toast.
   - **While it is on:**
     - `PlaybackRunner` starts no queued view, so a turn that resolves meanwhile waits, as the reference's live snapshot does.
     - The automatic Ready waits: add replay to its `Busy` source.
     - Ready is disabled.
     - `MapInput` gives no orders and selects nothing. The selection is cleared on entry and is not restored.
     - Order lines and draft overlays are hidden.
     - The tactical entry markers (the magnifiers), the build entry buttons and the chat panel are hidden, as in the reference, so no click on the past picture starts a battle or a build.
     - **Live updates wait.** A turn can still resolve during replay, through the turn timer of a match between computers or AI-only battles. Views already wait in `PlaybackRunner`. `BattleOffered` and `BattleArrived` reach `MatchBattles` and `BattleHost` directly (`MatchUpdateReader.cs` line 157), so `LiveReplay` holds them in arrival order while replay is on and hands them on when it leaves, as the reference never lets a live snapshot replace the past picture. The end of the match already comes through the runner's queue and waits with it; check that the result screen opens only after the leave.
     - The commanders' message window does not open over a past turn. What arrives meanwhile is still filed in Reports, and the window opens after the leave. `PlayedMatch` passes `_runner.Busy || _battles.Busy` to `_messages.Process` and `_chat.Process` (lines 441 and 442); add replay being on to that one condition, inside the `PlayedMatch` allowance.
     - The top bar shows the step's turn, through the player's chrome callback.
   - **Leaving.** P, Escape and Close leave. Leaving stops the player, puts the live board back with `_map.Show` and the newest live view, updates the chrome from that view, and lets `PlaybackRunner` go on. A failed last step does not block the leave.
   - **Charts.** While replay is on, the charts are cut at the replay's turn with `ChartsTurnCap`, as over a recording, and they follow the slider.
3. P toggles it in `PlayedMatch`'s input handling, beside C, unless a text field has focus. Escape leaves it when nothing above is open. Keep `PlayedMatch` within its allowance, so `LiveReplay` does the work.
4. Inside a battle, P shows the battle sentence and stays off.

**Tests:**
- Add `ReplayAvailability` cases for P inside a battle and while resolving.
- Add a small Presentation model for the request numbering and stale-answer rule, such as `ReplayRequestCounter`, if the logic is more than a counter. Test it.
- Run the build.

**Documents:**
- In `doc/ux/replay-panel.md`: rewrite Purpose and Availability for both replays. Inputs, States and Invariants cover the replay over a match.
- Known Deviations, each with its reason:
  - No battle beats (the user's decision, later milestone).
  - No replayed update dialog and message dialog (not built yet).
  - Commander cards and the Orders tab are not made inert (not built yet).
  - The selection is not restored.
- In `doc/ux/input-map.md`: P in a match.
- In `doc/ux/modes-and-transitions.md`: the replay mode over a match.

**Checks:** `dotnet build`, and Presentation tests filtered on `ReplayAvailability|ReplayRequest`.

### Phase 11: Playback… in the Menu, and the Replay of a Finished Match

**Goal.** The game menu's Playback… works. After a match ends, the player whose computer hosted it replays every side, also from a loaded finished match.

**Read first:**
- `AgentWars.Godot/Play/GameMenuHost.cs`, `NewGameOverMatch.cs` and `NetworkResultFlow.cs`.
- The result screen code that `PlayedMatch` opens at the end.
- The reference's replay-panel "Other" section on the results screen.

**Do:**

1. Playback… in the menu calls the same toggle as P. It is checked while replay is on, and its tip and state come from `ReplayAvailability`.
2. Add `FileReplaySource`, an `IReplayFrameSource` over `MatchFileAccess` with the every-sides viewer. `LiveReplay` uses it when the match is over and `Files` is not null. With `Files` null, a guest after the end, Playback is disabled with the guest sentence.
3. Over the result screen:
   - P opens the replay on the last turn with the result shown.
   - An earlier turn hides the result screen without closing it.
   - The last turn shows it again.
   - Leaving shows it as it was.

   The result screen's own controls keep working on the last turn. If `NewGameOverMatch` cannot hide and show the screen without closing it, add the smallest method that can, and note it in the decisions log.
4. Save game… stays enabled on every step over a finished match, as in the reference. Save, Load and New game leave the replay first, and then run.

**Tests:** extend `ReplayAvailabilityTests` and `SaveLoadAvailabilityTests` for a finished match with replay on. Run the build.

**Documents:**
- In `doc/ux/replay-panel.md`: over a finished match, plus the guest deviation (several humans: the file is on the host's computer).
- In `doc/ux/game-menu.md`: Playback works.
- In `doc/ux/control-tooltips.md`: the Playback tip.
- In `doc/ux/new-game-dialog.md`: the result state under replay, and the deviation "No results page of its own" (line 118 today), which says the replay of the port's own matches is not built.

**Checks:** `dotnet build`, and Presentation tests filtered on `ReplayAvailability|SaveLoadAvailability|GameMenu`.

### Phase 12: Documents and Status Lines

**Goal.** Every document says what is built, and nothing says that saving or loading needs `load=`.

**Do:**

1. Search `doc/`, `README.md` and `AGENTS.md` for the following, and fix each hit:
   - "G4.3"
   - "load="
   - "cannot be opened again"
   - "not available in this version"
   - "Save game"
   - "Load game"
   - "Playback"
   - "replay of the port"
   - "port's own matches"
   - "not built yet"
   - "screens for loading"
   - "loads in place" and "goes on in that file", which now hold only for `.sqlite` files
   - "Continue"
   - "recent games"
2. Update these documents:
   - `doc/save-files.md`: What Is Not Built, the replay paragraphs of The Recorder and Who May See a Row (now enforced by the host), and how `.agentwars` copies load.
   - `doc/devleopment-plan-godot-v2.md`: the G4.3 row and the G3.8 "Waits for G4.3" note become built, with today's date. Also The Preview Release item, and the README note.
   - `doc/ux-specification.md`: the Version line, the Save and load row, the Front Screen, and the Status lines about what is not built.
   - `doc/architecture-v1.md`: What Each Project Holds So Far for `AgentWars.Host/Replay`, `MatchFileAccess`, `LiveReplay`, `SaveGameFlow` and `LoadGameFlow`.
   - `AGENTS.md`: The Project, and Running the Map, where `load=` stays and the menus are mentioned.
3. Check that every new element document is in `doc/README.md` and in `doc/ux-specification.md`'s routing table.

**Checks:** `dotnet test AgentWars.Guardrails.Tests`, which covers the document checks that exist. No other tests.

## Handoff Notes

- `ReplayPlayer` counts steps as indexes into `Turns`, and turn numbers are the values. Keep the two apart in every new method name (`step` against `turn`).
- The frame `s{N}` of a turn that started a battle is written when the last battle ends. `FrameAt` takes the newest frame of a key, so a turn with a battle shows the map after the battles. While a battle of the current turn is open, the current turn has no frame yet, so the replay's last turn is the turn before. This is expected, and the leave shows the present.
- A load of a `.sqlite` file directly in the matches folder writes to that file. Any other file, and every `.agentwars` file wherever it lies, is copied into the matches folder under a new `.sqlite` name and a new match ID first (`MatchFileCopy`, changed in phase 1 by the user's decision). So a save copy is never written to, and two files never share a match ID.
- The running match's own file is locked. The Load panel skips it, and Browse… onto it gets the "already open" sentence. This is accepted.
