# Unified Playback Through Battles Execution Plan

## Goal

Playback becomes one ordered history of the match: the turns of the world map and the beats of its tactical battles, in the order in which they came on screen. The panel's count, slider and number field cover all of it. Moving between a turn and a beat glides the camera between the world map and the battle's map.

The panel calls each entry a **step**. Everything else keeps saying turn or beat.

Two battles of 10 and 20 beats among 30 turns give 60 steps.

The user's words for the aim are: "recreate the experience of stepping through a complete recording of the match, including the strategic turns and battles that the user (or users) actually saw."

The decisions log is `2027-01-01-feature-battle-playback-1-decisions.md`.

**Order of authority:** User rows in the decisions log, then this plan, then the documents in `doc/`. When a User row turns out to be impossible or wrong, stop that part and report it as a question. Don't change it silently.

**Not in scope:** the Electron game, the match file format, any rule of the game, a replay of a finished network match for guests, and a release.

## Facts Measured on the Branch

These were read in the code. Check a fact again when your work depends on it and the code looks different.

### How a Match File Orders a Battle

`AgentWars.Core/Storage/Records` holds the records. A `StepKey(Turn, BattleId?, Beat)` is written as `s12` or `s12-b<id>-t3`. Every row has a growing `sequence`. A frame is a full `MatchState`.

- Resolving turn T writes its events at `s{T}`. The next turn's frame is at `s{T+1}`.
- **A battle picked after Ready** starts when turn T has resolved. Its frames are `s{T+1}-b<id>-t1`, `t2` and so on, and the first `s{T+1}` frame comes only after the last such battle has ended.
- **A battle started from a map marker** comes after the first `s{T}` frame. Another `s{T}` frame follows when it ends.
- `MatchRecordReader.FrameAt(key)` returns the **last** frame of a key. For `s{T}` that is the map after the marker battles.
- A battle with N beats has frames `t1` to `tN`. The opening position is `t1`. The playback of the last beat and the `battle_ended` event are events at `tN`, and no frame shows the board after it. A battle that one person leaves at once with Exit Battle has no playback for its last beat. When the other party had already pressed Ready, the exit resolves that beat first, so there is a playback.
- The events of beat B are at `tB`, and they lead to the frame `tB+1`.
- The events of turn T are written before a battle picked after Ready plays its first beat, in the same write as the battle's `t1` frame (`TurnCycle.Resume`, then `Complete`). The live client also plays the turn's dice before it opens that battle (`BattleOpening`). So the turn's lead-in belongs before the battle, also in playback.
- A load that hands no seat over writes no frame. A frame can be written again for the same key, and the last one counts.
- The preview release writes the same records as this branch. Files from before it can hold beats with no frame.
- `FrameAt` is slow: it fills an SQLite database in memory for each frame. On the development machine, in a Debug build, it took about 65 ms for the 842 hexes of the global map with only 20 units, and 61 ms in a Release build, so 200 frames take at least 12 seconds one after another. With six workers it took about 18 ms a frame, or 4 seconds for 200. It runs on the match file's only writer loop, so a long read also holds up saves. The sight rule on a state that is already in memory takes about 0.5 ms for each seat.
- Nothing records who pressed Watch. Nothing needs to, because a side's playback holds every battle that the side could see.

### What Exists Now

| Part | Where |
|---|---|
| Steps from a file | `AgentWars.Host/Replay/ReplaySteps.cs`, `ReplayStep`, `ReplayBeat`, `ReplayViewer`, `MatchFileAccess` |
| Requests | `AgentWars.Host/Sessions/ReplayRequests.cs`, messages `replayTurns`, `replayStep`, `replayBeats`, `replayBeat` |
| Sight rule of a battle | `AgentWars.Core/Views/BattleViews.cs`: `Sees`, `For`, `Final`, `PlaybackFor` |
| Panel, sequence, wording | `AgentWars.Presentation/Replay` |
| Replay over a match | `AgentWars.Godot/Play/LiveReplay.cs`, `HostReplaySource.cs`, `FileReplaySource.cs`, and for beats `Battles/BeatReplay.cs`, `HostBeatSource.cs`, `BeatReplayLinks.cs` |
| Replay of a recording | `AgentWars.Godot/Replay/RecordingHost.cs`, `RecordingLoader.cs`, `ReplayScreen.cs`, over `AgentWars.Core/Recordings` |
| A battle's scene | `AgentWars.Godot/Battles/BattleLoading.cs`, `BattleOpener.cs`, `BattleWiring.cs`, `BattlePlayer.cs`, `BattleHost.cs`; `AgentWars.Godot/Terrain/BattleLoader.cs` |

`AgentWars.Presentation` references only `AgentWars.Core`, so a type that the host and the panel share belongs in Core.

Files near the limit of 600 lines: `HostSession.cs` 600, `MatchMap.cs` 598, `PlayedMatch.cs` 596, `BattleHost.cs` 593, `MatchDatabase.cs` 592, `SeatClient.cs` 589, `ReplayPlayer.cs` 566, `LiveReplay.cs` 520, `RecordingRows.cs` 520, `BeatReplay.cs` 519. Put new code in new files and take code out of these.

**Traps in the client.** Each one is in the code today, and a later phase names what to do about it:

- `PlayTheater` holds the live battle's input, face and tips. `EnterBattle`, `WatchInput` and `LeaveBattle` replace or drop them, and `Theater.Battle` feeds the selection panel and the popups.
- `LookBands` is one object that the world map and every battle scene share, with the season in it.
- `CameraRig.Restore` cuts. A live battle glides only when it opens, and its close cuts back.
- `BattleOthers.TimedBeat` sends the drafts when the beat timer runs out, but only in `BattleStage.Planning`, and the stage is `Playing` while playback is on. The drafts are then lost today.
- `HexTips` shows the world map's tips only while `BattleHost.Active` is false.
- `PlayedMatch._ExitTree` and `ReplayScreen.Close` dispose the elevation pack when the named workers are idle. A battle that loads reads that pack.
- `ReplaySequence` treats a shown step as done at once. Only an animated step takes time.
- `BattleWatching.EscapeUsed` keeps the Escape that left playback from leaving the watched battle too.

### What an Electron Recording Holds

Read with `git -C ../agent-wars-public show v3.10.3:<path>`. The clone is read-only.

- Battle rows have `scope = 'tactical'`, a `battle_id`, a `beat_number` and the key `s{T}-b{id}-t{beat}`. The all-sides row has `visibility = 'engine'`.
- A `view_snapshot` payload is `{view, seatId, snapshot}`, and the battle is `snapshot.tacticalBattleSession`.
- A beat's result is a `resolution_view` of `{kind: 'tactical', result: {success, tacticalBattle, tacticalResolutionPlayback}}`. The event `tactical_resolution` holds the same playback on its own.
- After the last played beat N, Electron also writes a frame `tN+1` with the final board, which stays up until the player exits.
- Every snapshot of a beat holds the whole match state too, without the hex list, so the world map of a beat can be built from it.
- `RecordingRows.Plan` keeps only the first and the newest strategic snapshot of a turn. A turn with both kinds of battle has one between them.
- The player can end the match during a turn, so the final snapshot with the result can come after the last battle and belong to the same turn.
- Between two AI sides `humanMoves` is empty. The unit's owner tells the side of a move in every kind of battle.
- Every recording has the present form of sub-unit IDs, `h1-t3-s2`. The form `parent:NN` was gone in August 2026, and Electron has recorded matches since November 2026.
- A turn with a battle has a strategic snapshot before and after it. Electron writes the new turn's snapshot **before** a battle picked after Ready. The turn's strategic `resolution_view` result then holds `tacticalAutoStartH3Index`, the battle's hex. A marker battle has no such field.
- The two recorded matches that the extracts come from hold 10 battles each, of 0 to 30 played beats. The extracts hold cut facts of the frames and not the stored snapshots, and no record IDs. So they can test the board and the beats, and not the order. An entry with 0 beats is a battle that was still open, with one frame.

## Design

### Words

| Word | Meaning |
|---|---|
| Step | One entry of the timeline: a turn or a beat |
| Timeline | The ordered steps that one viewer may see |
| Viewer | `ReplayViewer`: a seat, or every side |
| Turn lead-in | The playback of the turn before, on the world map |
| Battle end | The playback of a battle's last beat, which has no frame after it |

### Order of the Steps

Each turn has exactly one step, and each recorded beat has one.

1. A turn's place is the `sequence` of the **first** `s{T}` frame.
2. A battle's place is the `sequence` of its first frame. Its beats follow one another in rising order and nothing comes between them.
3. Sort turns and battles by their place.

This puts a battle picked after Ready before the new turn's step, and a marker battle after its turn's step, with no special case.

**Example.** Turn 1, then turn 2 with a marker battle A of 2 beats, then a battle B of 1 beat picked after Ready of turn 2:

`turn 1`, `turn 2`, `A beat 1`, `A beat 2`, `B beat 1`, `turn 3`

**What a turn's step shows.** The last `s{T}` frame that comes before the first battle of turn T whose place is after the turn's own place. With no such battle, the last `s{T}` frame. So the step before a marker battle shows the map that the player clicked on. The map after a marker battle is not a step. It is seen as the start of the next turn's lead-in.

When a match ends in the turn of a marker battle, its final map comes after the battle and has no step of its own. The last step is then a beat. The result belongs to the match and not to the step's view, so it still shows on that last step.

**Beats with no frame** are left out, so a battle's beats can have a gap. This is for older files. Today no beat resolves until every AI side that was asked has answered (`TurnCycle.PlayBattle`), so each beat gets its frame.

### Who Sees Which Battle

The host decides, for the viewer that it finds from the connection, as `ReplayRequests.Handle` does today.

- Every side: every beat.
- A seat: exactly the beats whose own frame passes `BattleViews.Sees`. That is every beat for a party. A battle with none is left out.

**A seat's list must not need the frames of hidden beats.** Reading them takes many seconds, holds up saves, and its length would tell the seat how much it is not shown. So the host keeps a **sight index**, `BattleSightIndex`: for each recorded beat, the seats that saw it.

- The index answers only for the seats of people, `MatchSeat.CountsAsHuman`, because no other seat can ask. That covers a seat that the stand-in plays and a knocked-out seat, and no other seat becomes a person's while a session runs. A seat that a load hands to a person counts from that load on.
- A party sees every beat of its battle, so the index keeps each battle's parties and no frame is read for them. A match that runs takes them from the open battle, and a loaded one from the `battle_started` events.
- While a match runs, `SessionKeeper.Write` notes the state that it writes, just before it appends a step with a frame and an open battle. A beat that is written again is noted again, and the later note replaces the earlier one.
- A loaded match that plays on reads the frames of the older beats only for the battles in which one of those seats did not fight (or whose `battle_started` is missing), once for all of them, **before** the session writes its first record or serves its first client. So no request ever waits for it, and no answer's time depends on the battles that a seat could not see. The longer load is the same for everybody. A solo match whose one person fought every battle reads no frame. A finished match needs no index, because it is served to every side.
- For a seat that did not fight, a beat that is not in the index, or whose frame does not read, counts as not seen.

**A request for one step** takes the same path for every step: read the frame marks, build the viewer's list with the index, and look the step up in it. Only a step in the list goes on to read a frame. So a hidden step and an unknown step get the **same** refusal after the same work. The list never says how many steps were left out, and no log line that a player can read names a step that was refused. Every view is cut with `BattleViews.For`, `Final` and `PlaybackFor`, as now.

Playback follows the seat: a person who takes over a seat sees that seat's history.

### A Long List on the Wire

One line of the connection is 1 MiB, so the host sends the steps as runs, not one by one. A run is either `Count` turns in a row from `Turn`, or `Count` beats in a row from `Beat` of one battle. A gap starts a new run. The client unpacks the runs into the same list.

The list is whole or it is refused, and it is never cut. Over 10,000 runs or 100,000 steps the host answers with the refusal "This match's history is too long to replay.", which the client shows as it shows any refusal. A finished match that the client reads from its file has no such limit.

### What a Step Carries

The answer for one step, named `ReplayStep` in the host and `ReplayStepUpdate` on the wire:

| Field | For a turn | For a beat |
|---|---|---|
| `Step` | `TimelineStep(T, null, 0)` | `TimelineStep(T, battle, beat)` |
| `View` | The map of the turn | The world map projected from the beat's own frame |
| `ViewBefore`, `Playback` | As today: the last frame of T-1 and its resolution | The same pair, only when `PlaysTurn` is true |
| `PlaysTurn` | True when this is the viewer's first step of turn T and T-1 has a frame | The same rule |
| `Reports`, `Births` | As today | Births only |
| `Sights` | For every side, the lines of the turn before, only when `PlaysTurn` is true | The same rule |
| `Battle` | null | `BattlePart(View, ViewBefore, Playback)`: the beat, and the beat before when that one is visible too |
| `BattleEnd` | Set when the step before is the last recorded beat of a battle that has ended and has a last playback | The same rule, when the step before belongs to another battle |

"The step before" is the one in the viewer's own list. A seat that lost sight before the last beat gets no `BattleEnd`.

`BattleEnd` is `BattlePart` with no `ViewBefore`, plus `EndReason`. The client works out the board after it with `BattleOutcome.After`.

A turn's step that follows its Ready battle keeps `ViewBefore` and `Playback`, because the toast and the reports read them, but has `PlaysTurn` false, so the turn is not played twice. Its sight lines moved to the beat that plays the turn.

### Camera and Animation

**Showing a step** (buttons, keys, typed number, letting go of the slider) shows its map at once, with no dice, as today. When the map changes, the camera glides:

| From | To | What happens |
|---|---|---|
| World map | Beat | Glide toward the battle's hex while a worker loads the battle's scene, then the scene covers the map, as a live battle opens |
| Beat | World map | The scene goes, the world camera stands at the battle's hex and glides back to where it was before the first battle step. This needs a new glide to a saved camera, because `CameraRig.Restore` cuts |
| Beat | Beat of another battle | Back to the world map, then toward the other hex |
| Beat | Beat of the same battle | No glide |

The glide is `CameraGlide.FitSeconds`, as for a live battle. With Follow units on, the glide back ends at the fitted view.

A new step that is asked for while a glide or a load still runs takes over from what is on screen. It never waits for the old one. The pose to glide back to is saved once, when the first battle step covers the world map, so an interrupted glide does not become the new saved pose.

When a battle's scene cannot be made, the step counts as failed: the toast says "That step could not be loaded.", and the last step stays on screen.

**Dragging the slider** and **Reduce motion** cut from map to map. While a dragged-to battle still loads, the last picture stays. Letting go of the slider ends on the step under the thumb, and runs the glide when the map of that step differs from the map on screen.

**Play** runs the parts below before it holds on a step. Each part is left out when its data is missing.

1. `BattleEnd`: the last beat's dice and movement in the battle's scene, then back to the world map.
2. The turn lead-in when `PlaysTurn` is true: `ViewBefore` to `View` on the world map.
3. For a beat of another battle: the glide and the scene. For the next beat of the same battle: that beat's animation.

Pause lets the running part finish, then shows the step, as today. Play that starts on any step works the same way.

### What Shows During a Step

| | On a turn | On a beat |
|---|---|---|
| Panel | "Replay · Step 12 of 60" | The same |
| Top bar | The turn, as today | The battle header with its beat |
| Charts | Cut at the turn | Cut at the battle's turn |
| Toast and messages | The turn's, as today | The beat's, as today, so none on a battle's first beat |
| Sight lines | For every side, at the start of the turn's lead-in | None, except in a turn's lead-in that plays before the beat |
| Result screen or panel | Only on the last step of the timeline, with the result of the match | The same rule |

### Opening and Leaving

- From the world map, playback opens on the newest **turn** step. After a marker battle in the open turn, that step shows the map from before the battle, and Step forward goes into the battle. Over a finished match it opens on the last step, where the result is. Inside a battle that the client shows, it opens on the beat on screen.
- Steps recorded after playback opened are not in it. They show the next time it opens, as today. A turn that resolves or a beat that plays meanwhile changes nothing on the screen: the count, the slider and the step shown stay. The update waits and plays when playback is left.
- Leaving returns to what was there before: the world map with its camera and selection, or the live battle with its camera, selection and draft orders.
- Views, offers and battle updates that arrive are held, as today. A battle that ends meanwhile does **not** close playback. Its updates play when playback is left.
- When a turn timer or beat timer runs out during playback, the client still sends the drafts that the player had, as it does outside playback.
- Escape leaves playback only. It does not also leave a watched battle.
- The end of the match or of the connection still closes a playback that the host serves, with the sentence of today.
- While the client resolves a turn or a beat, plays one, or has pressed Ready, playback is refused, as today.

### The Live Battle Under Playback

Playback always uses its **own** battle scene, also for beats of the live battle. The live scene is hidden and stopped, and is not freed. This keeps its orders, camera and board untouched and removes the special links into `BattleHost`. At most one past scene exists at a time.

The past scene must stay away from what it shares with the live one:

- It never calls `PlayTheater`. It puts its own tips on the `TooltipLayer` and gives back the source that was there.
- `PlayTheater` gets `Suspended`. While it is set, `Battle` and `PopupBattle` are null, `Input` is the world's, and nothing is unsubscribed or cleared.
- The header, the markers, the scale bar, the cover of the world map, the current camera and the season of the shared `LookBands` are set again for the live battle when it comes back.

### The Version Check

The check exists and works. `ConnectionGate` refuses a client whose protocol number or game version differs from the host's, and `RefusalTexts` says: "This host runs another version of Agent Wars. The host has version {v} (protocol {n}) and you have version {v} (protocol {n})." The host makes the check in both directions, so an old host refuses a new client as well.

- **Change:** `SignInProtocol.Number` from 6 to 7. The preview was released with 6.
- **No change of the game's version number on this branch.** The protocol number alone makes the two refuse each other, also while both builds still say `0.1.0-preview.1`. `doc/releasing.md` raises the version when a release is made.
- The sentence already names both protocol numbers, so its text stays.

### Types

| Type | Project | Purpose |
|---|---|---|
| `TimelineStep(int Turn, string? Battle, int Beat)` | Core, `Timelines` | One step, a `readonly record struct`, so that a client's message cannot make it null. `IsBeat` is true when `Battle` is set |
| `TimelineMark(TimelineStep Step, long Sequence)` | Core, `Timelines` | A recorded frame and its place |
| `TimelineOrder.Of(marks)` | Core, `Timelines` | The order rules above, pure |
| `TimelineRun(int Turn, string? Battle, int Beat, int Count)`, `TimelineRuns.Pack` and `Unpack` | Core, `Timelines` | The list of steps as it goes on the wire |
| `BattleSightIndex` | Host, `Replay` | Which seats saw each recorded beat |
| `BattlePart`, `BattleEndPart` | Host, `Replay`, sent as they are | The battle facts of a step |
| `ReplayTimelineRequest/Update` | Host, `Protocol` | Asks for the steps and answers |
| `BattleFrame`, `BattleEndFrame` | Presentation, `Replay` | The same for the client |
| `StepPlan`, `StepPlans.For(...)` | Presentation, `Replay` | Which parts run into a step, pure |
| `PastBattleStage` | Godot, `Replay` | One past battle's scene, header, tips and animation |

## Rules for Every Phase

- Check `git branch --show-current` prints `feature/battle-playback-1` before you change anything. Stop and report if it does not.
- Never stage, change, move or delete `.spec/2027-01-01-web-client-execution-plan.md`. Leave any other change that you did not make alone too, such as one in `agent-wars-godot.code-workspace`.
- Commit only when the run that gives you the phase gives permission. The commit message says what changed and holds no phase number, run number or decision ID. Neither does code, `doc/` or the decisions log.
- Read the files that a phase names before you write. Follow `.cursor/rules/`: files up to 600 lines, up to 6 parameters, the orienting comments of the code around you, immutable records.
- Core, Host and Presentation never reference Godot. Rules that can be tested go there, and the Godot project only draws and takes input.
- Every phase and every part of a phase (6A, 6B, 6C, 7A, 7B) ends with a solution that builds and a client that works. Finish one before you start the next. When a run cannot finish a part, leave the part before it whole and say so.
- Run `dotnet build` with no warnings, then the targeted tests that the phase names. Don't run whole suites, the `TwoProcess` tests or a baseline. A later stage runs every suite.
- A test waits for a condition, never for a fixed time, and depends on no order, port or file left by another test. Use temporary folders and `Path.Combine`. Tests pass on Windows and Linux.
- Test the happy path and the failures named here. Don't add a test for every branch.
- After a change to `AgentWars.Godot`: build, `& $env:GODOT_PATH --headless --path AgentWars.Godot --import`, then `python tools/check_scene.py`. Commit the `.uid` file of each new script.
- Every start of the client uses a scratch `APPDATA` and `LOCALAPPDATA`, a scratch `matches=` folder outside the repository, and no model key. Stop only programs that you started.
- Match files and recordings of the owner are private. Read only scratch copies and quote nothing from them.
- Update the documents that a phase makes wrong in the same phase. Write in the plain style of `doc/`.
- Log a decision of your own in the decisions log, one row, one sentence each for the decision and the reason.
- A failure that also exists on `main` is in `doc/known-test-failures.md`.

## Phase 1: The Order of the Timeline

**Goal:** Core can list the steps of a match file in order, without reading a frame.

**Build**

1. `AgentWars.Core/Timelines/TimelineStep.cs`, `TimelineMark.cs` and `TimelineOrder.cs`. `TimelineOrder.Of` takes the marks of all frames in any order and returns the ordered steps, one for each distinct step. Break a tie of two places by turn, then battle ID (ordinal), then beat.
2. In `AgentWars.Core/Storage/Records/MatchRecordReader.cs`:
   - `FrameMarks()` reads `sequence` and `step_key` of rows with `kind = 'frame'`, and no payload. A key that does not parse throws `MatchStorageException`, as the other reads do.
   - `FrameAt(StepKey step, GameMap map, long before)` reads the last frame of a key whose sequence is lower than `before`. Share the body with the present `FrameAt`.
   - `EventsOfType(string type)` lists the step key and row of every event of one type, in the order written. Phase 2 reads `battle_started` with it.
3. `AgentWars.Core/Timelines/TimelineRun.cs` and `TimelineRuns.cs`: `Pack` and `Unpack`, by the rule under A Long List on the Wire, pure. Unpacking what was packed gives the same list.
4. `TimelineOrder.TurnFrameLimit(marks, turn)` returns the `sequence` of the first battle frame of that turn that comes after the turn's first frame, or null. Phase 2 passes it to `FrameAt`.

**Tests** in `AgentWars.Core.Tests/Timelines/TimelineOrderTests.cs`: the example above, 30 turns with battles of 10 and 20 beats give 60 steps, two Ready battles in a row, two marker battles in one turn, a frame written twice counts once, a battle with a missing beat keeps the rest, runs that pack and unpack to the same list (with a gap in the beats), and the frame limit with and without a marker battle. Add one reader test to `AgentWars.Core.Tests/Storage/MatchRecordsTests.cs` for `FrameMarks` and the limited `FrameAt`.

**Check:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Timeline|FullyQualifiedName~MatchRecords"`

**Documents:** the record reader's part of `doc/save-files.md`, if it lists the reads. The file format does not change.

## Phase 2: Steps From a Match File

**Goal:** the host code builds the timeline and any step of it for any viewer.

**Build**

1. `AgentWars.Host/Replay/BattleSightIndex.cs`, by the rules under Who Sees Which Battle:
   - `Note(MatchState)` keeps the open battle's parties, and the seats of people that pass `BattleViews.Sees` for its beat. It does nothing with no battle open.
   - `FillAsync(IMatchStore, MatchState, token)` takes each battle's parties from `battle_started`, reads through `ReadRecordsAsync`, a few at a time, the stored frames of the beats that the rules above need, and returns how many frames it read. It restores them on workers outside the writer's loop (`StateFrames.Restore`, at most half the processors). Keep no state after its seats are noted. A frame that fails to read is logged by turn only and skipped, so one damaged beat never stops a load. Cancelling the session cancels the fill.
   - `SawBeat(seat, step)` answers from memory. The session and the workers both use it, so make it safe for that.
   - `SessionKeeper` owns it and calls `Note` with the built state that it appends. `StartRecording.Write` becomes `WriteAsync` and awaits the fill of a loaded match first. `HostSession.cs` has no free line, so only change the line of that call. `LobbySession` and the client show what they show today while a match loads.
   - `AgentWars.Host/Replay/ReplayTimeline.cs`: `For(marks, viewer, sights)` returns the viewer's `ImmutableArray<TimelineStep>`, pure. Every side needs no index.
2. `AgentWars.Host/Replay/ReplaySteps.cs`: a new `Build(reader, map, TimelineStep step, ReplayViewer viewer, ...)`, beside the old `Build(..., int turn, ...)`, `Turns`, `Beats` and `BuildBeat`, which stay until Phase 6C, returns the extended `ReplayStep` of the table above. Put the battle parts into a new `ReplayBattleParts.cs`. When more than six arguments are needed, pass one request record.
   - `Battle.Playback` comes from the events of the beat before, as `BuildBeat` does now.
   - `BattleEnd.View` is the last beat as the viewer sees it, its playback is the `tactical_resolution` event at that beat, and the reason comes from `battle_ended`.
   - A step that is not in the viewer's timeline throws `TimelineStepMissingException`, for both a hidden and an unknown step.
   - A beat's `Births` are made from its frame as for a turn, because the unit tips and the board read them.
3. `MatchFileAccess`: `TimelineAsync(token)` and `StepAsync(TimelineStep, token)`, for every side only, because only a finished match is read this way. Keep the old methods until Phase 6C removes them.

**Tests** in `AgentWars.Host.Tests/Replay/ReplayTimelineTests.cs` and `ReplayTimelineStepTests.cs`. Make the files with `SessionTestHarness`, `BattleScenes.Contested` and `BattleSession.Start`, as `ReplayBeatsTests` does:

- A Ready battle comes before the new turn and a marker battle after its turn. Get both battles through a running session (answer the offer after Ready, and start one from the turn's planning as the marker does), so that the test reads the order that the host really writes.
- A battle that has played N beats has N + 1 steps in the list, the opening position included.
- The turn's step before a marker battle shows the map before it, and `ViewBefore` of the next turn shows the map after it.
- A party, every side, a person's seat that sees the hex and a person's seat that does not: the last one's list holds no beat of it.
- A seat that loses sight of the hex during the battle gets only the beats that it saw, and no `BattleEnd`. Write the frames of this test directly, with the watching unit gone in a later one, because no rule of the game removes it during a battle.
- The index of a loaded match answers as the index of the same match while it ran, for every seat of a person. A solo match whose person fought every battle reads no frame on load. `SawBeat` is false, for a seat that did not fight, for a beat whose frame is damaged. After a load that hands an AI seat to a person, that seat has the beats that it could see.
- For every side, the sight lines are on the step that plays the turn.
- A hidden step and an unknown step fail in the same way.
- `PlaysTurn` is true exactly once for a turn with a Ready battle, and on its first beat.
- `BattleEnd` is there for a battle that was fought to its end, and missing for one that a player left at once.
- A battle that is still open lists its beats up to the present one.

**Measure once:** the time that the fill adds to a load with at least 200 beats on the global map, in a match where a second person did not fight, so that the frames are read. Write it in the run's report. When it is over 10 seconds, say so there and don't move the fill behind a request.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~AgentWars.Host.Tests.Replay"`

**Documents:** `doc/architecture-v1.md` (the `Replay` part of `AgentWars.Host`), `doc/save-files.md` (Who May See a Row).

## Phase 3: The Requests and the Protocol Number

**Goal:** a client can ask for the timeline and for any step, and the preview and this version refuse each other.

**Build**

1. `AgentWars.Host/Protocol`: `ReplayTimelineRequest(int Request)` and `ReplayTimelineUpdate(int Request, ImmutableArray<TimelineRun> Runs)` with `Failed` and `Refusal`. JSON name `replayTimeline` in both directions.
2. Change `ReplayStepRequest` to `(int Request, TimelineStep Step)` and `ReplayStepUpdate` to carry the fields of What a Step Carries. To keep the client building in this phase, `HostReplaySource` sends `new TimelineStep(turn, null, 0)` and reads what it read before.
3. `ReplayRequests`:
   - Serve both for the viewer of the connection. Keep one read in flight for each client.
   - A missing or hidden step answers with the refusal "This step is not in your side's history.". Never write a battle ID that a client sent to the log.
   - `ServiceRecordAccess.Without` strips the births when the client may not see the service records, as now. The views of every side hold none.
   - When an answer is over the line limit, leave parts out in this order until it fits: `Reports`, `BattleEnd`, then for a beat `ViewBefore` with `Playback`, `Sights` and `PlaysTurn`. An answer that is still too long is a failed answer, as now.
4. `AgentWars.Host/Clients/HostMessageLimits.cs`: add `MaxTimelineRuns = 10_000` and `MaxTimelineSteps = 100_000`, by A Long List on the Wire. A list is accepted only when its runs and the sum of their counts (added as `long`) are within them and each count is at least 1. Limit the text of each battle ID, and check the new parts of a step. The host answers a longer list with the refusal of that section, never with a shorter list. `MaxReplayTurns` stays until Phase 6C takes out the messages that use it.
5. Follow each place that names a replay message: `ClientMessage`, `HostMessage`, `Clients/ReplayAsks`, `ClientUpdate`, `UpdatePairing`, `SeatClient`, `SessionRequests`, `LobbySession`, `FinishedMatchServing`, and `IMatchSession` with its implementations. Find them with a search for `ReplayBeat` and `ReplayTurns`.
6. The old `replayTurns`, `replayBeats` and `replayBeat` stay until Phase 6C.
7. `SignInProtocol.Number = 7`, with the reason in its comment: the replay messages carry one timeline of turns and beats. Leave every version string as it is.

**Tests**

- `Protocol/ReplayMessageTests.cs`: a round trip of the new messages with a battle part, and the every-side step of the global map with six sides plus a battle part and a battle end fits a line after the host's trimming. A list of 10,000 runs, each with the longest ID that `BattleId.For` makes (turn 9,999, battle 999, beat 9,999), fits a line.
- `Sessions/ReplayRequestTests.cs`: a seat gets its timeline and a beat, a seat that cannot see the battle gets the same refusal as for an unknown step and no beat in its list, a store that counts its reads sees the same number for both refusals and for the lists of a seat that sees the battle and one that does not, a loaded match serves nobody before its index is filled, a step with no battle name or a very long one is refused and stops nothing, a history over a limit is refused with its sentence, a battle that has ended is still served, a too long answer loses its parts in order, and a second request while one runs is refused.
- `Connections/SignInTests.cs`: a client with protocol 6 and the **same** game version is refused with `OtherVersion`. `Protocol/RefusalTextsTests`: its sentence holds "protocol 7" and "protocol 6".
- `Lobby/LobbySessionTests.cs`: the new request before a match gets the sentence of today.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~SignIn|FullyQualifiedName~RefusalTexts|FullyQualifiedName~LobbySession|FullyQualifiedName~HostSessionSeatless"`

**Documents:** `doc/architecture-v1.md` (the message tables and the history of the protocol number), `doc/multiplayer-v1.md` (The versions and the map, Replay).

## Phase 4: The Panel's Words and the Rules of Playing

**Goal:** everything about steps that needs no Godot, tested.

**Build** in `AgentWars.Presentation/Replay`:

1. `ReplayPanelModel`: positions count from 1 to N, and the words below. Take out the `noun` with `ReplayNoun`, and the list of turn numbers. `BeatReplay` says step too until Part 6B deletes it. `ReplayFrames.Steps` and today's world-only playback keep working in this phase, and ignore `PlaysTurn`.

   | Where | Text |
   |---|---|
   | Label | "Replay · Step 12 of 60", and "Replay · Step 0 of 0" with no step |
   | Rewind | "Rewind to the first step", tip "Go to the first step." |
   | Step back | "Step back", tip "Go back one step." |
   | Step forward | "Step forward", tip "Go forward one step." |
   | Fast forward | "Fast forward to the last step", tip "Go to the last step." |
   | Field and slider name | "Step" |
   | Field tip | "Type a step number and press Enter to go to that step." |
   | Slider tip | "Drag to a step. The map follows the thumb." |
   | Play tip | "Play the steps forward with their animations." |
   | Pause tip | "Stop after this step." |
   | Expand | "Show the step slider", tip "Show the slider and the step field." |
   | Collapse | "Hide the step slider", tip "Hide the slider and the step field." |

   `ShowsResult` compares positions: true on the last step of a replay whose match has a result. The result comes from the match and not from the step's view.
2. Rename `TurnEntry` to `StepEntry`. It takes the count and returns an index for 1 to N.
3. `ReplayFrame` gets `Step`, `PlaysTurn`, `Battle` and `BattleEnd`, with `ReplayFrameInput` and `ReplayFrameBuilder`. `IReplayFrameSource` offers `ImmutableArray<TimelineStep> Steps` in place of `Turns`. `ReplayFrames` of recordings maps each turn to a step for now.
4. `StepPlans.For(frame, shown, isPlaying, cuts)` returns a `StepPlan`: the ordered parts of Camera and Animation. `shown` is the map on screen: the world, or a battle ID. `cuts` is true for a drag and for Reduce motion. Parts: `PlayBattleEnd`, `LeaveBattle`, `PlayTurn`, `EnterBattle`, `PlayBeat`, `Show`.
5. `OpeningStep.Of(steps, battleOnScreen, beatOnScreen, isFinished)`: the rule of Opening and Leaving. When the beat on screen is not recorded, use the newest recorded beat of that battle, and with none the newest turn step. Over a finished match it is the last step.
6. `ReplayAvailability`:
   - Playback tip: "Check to step through the turns and battles already played. Uncheck to return to the live match. Same as the P key."
   - `InsideBattle`: "Playback is available again once this battle ends." for a battle that is open and that this client does not show.
   - `StepFailed`: "That step could not be loaded.", for the panel's toast too.
   - `NoTurns`: "This match has no recorded steps to replay yet." Keep the recording's own sentence, which has other rules.
   - Take out `NoBeats`, `BeatFailed` and `BattleEnded` in Phase 6C, when their last caller goes.

Where the Godot project has to change so that it builds, change only names and arguments.

**Tests** in `AgentWars.Presentation.Tests/Replay`: change `ReplayPanelModelTests`, `TurnEntryTests` (renamed), `ReplayAvailabilityTests` and `ReplayFramesTests`, and add `StepPlansTests` and `OpeningStepTests`. Cover a plan for each row of the camera table, a Play from the last beat of one battle into the next battle, a turn step after its Ready battle that plays no turn, and a cut for a drag and for Reduce motion.

**Check:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~SaveLoadAvailability"`, then the load check.

**Documents:** `doc/ux/replay-panel.md` (Information Displayed, Inputs and Responses), `doc/ux/game-menu.md` (the tip).

## Phase 5: A Past Battle on the Screen

**Goal:** a Godot component that can show any past beat, with no live battle, session or theater behind it, so that a match and a recording can both use it. Nothing uses it yet, so this phase is checked by the build, the load check and a review.

**Read first:** `BattleLoading`, `BattleOpener.FinishOpen`, `BattleWiring`, `BattlePlayer`, `BattleUnitBoard.Create`, `BattleHeaderFacts`, `BattleWatchTips`, and `BeatReplay` for what a past beat shows today.

**Build**

1. Make `BattleLoading` and `BattlePlayer` take only what they use. Give each a small record (`BattleLoadingParts`: world map, map, loaded pack, gate, relief, pack folder, parent; the player needs only the chips) and let `BattleHostParts` make it. The live battle must behave as before.
2. `AgentWars.Godot/Replay/PastBattleStage.cs`, with its parts in `PastBattleStageParts.cs`:
   - `ShowAsync(BattleFrame, MatchView world, StageEntry entry)`, where `entry` is `Glide` or `Cut`. It loads the scene of a new battle on a worker and covers the world map. For the battle that it already holds, it only draws the new board.
   - `Play(BattleFrame)` runs the animation from the beat before, and `PlayEnd(BattleEndFrame)` the last beat's, with `BattleOutcome.After`.
   - `Leave(StageEntry)` frees the scene, uncovers the world map and glides or cuts the camera back. It restores the header, markers and scale bar.
   - `Advance(delta)`, `Close()`, `Battle` (the ID that it shows, or null) and `IsWorking`.
   - A newer request cancels one that is still loading, and the stale scene is never shown. Follow the abandoned-load handling of `BattleLoading`, because a worker may still read the elevation pack.
   - The header shows the beat with no Exit button. Hex tips are the read-only ones of a watched battle. No unit can be selected. Weather, season and lights come from `world`.
   - It follows the rules under The Live Battle Under Playback for everything that it shares, and never calls `PlayTheater`.
   - `Workers` names every load that still runs, for the owner that disposes the pack.
   - A scene that cannot be made gives a failure to the caller, with nothing left behind on the screen.
   - Zoom, pan and turn stay free. The camera of the scene is kept while steps of the same battle follow one another. Follow units fits the battle's units.
3. `MatchMap.GlideBack(saved)` and a glide to a saved pose in `CameraRig`, which end at the same camera as `RestoreView`. `MatchMap.cs` has two free lines, so move code out of it first. The live battle's own close still cuts.
4. Split into a second file when the stage passes 400 lines, for example `PastBattleDressing.cs` for the header, tips, weather and scale bar. Share the code that `BattleWiring` already has for these. Don't copy it.

**Threads:** the scene's content is made on a worker, and nodes only on the main thread. `_ExitTree` of the owner calls `Close`, which ends the workers' route back. A scene is freed once.

**Check:** `dotnet build`, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Battles"`, the import and `python tools/check_scene.py`. Then write the present sample battles (`AGENT_WARS_SAMPLE_BATTLES`, **Running the Map** in `AGENTS.md`), open `two-humans-seen.sqlite` with `load=` and `ai-seats=2,3`, and check that a **live** battle still opens, plays a beat and closes as before.

## Phase 6: One Playback Over a Match

**Goal:** P opens the one timeline in a live match, in a live battle and over a finished match.

This phase has three parts. Each one builds, works and is checked before the next one starts. Three separate runs can do them.

### Part 6A: From the World Map and Over a Finished Match

P on the world map and over a finished match opens the one timeline. P **inside a live battle still opens the old beat replay**, unchanged, until Part 6B.

1. `HostReplaySource` and `FileReplaySource` use the timeline and the step requests of Phases 2 and 3. `HostReplaySource` unpacks the runs. Keep at most 8 frames, as `ReplayFrames` does, and no scene. The list is read once, when playback opens, so steps that the match adds meanwhile show the next time.
2. `ReplayStepFrames` builds the `BattleFrame` and `BattleEndFrame` with the world frame on a worker.
3. `AgentWars.Godot/Replay/StepDirector.cs` runs a `StepPlan`: it owns the order of the parts, the `PastBattleStage` and the world's `TurnAnimation`. `ReplayPlayer` hands it each loaded frame and asks it only whether it is done. Move `ReplayPlayer`'s animation code there, so that the player gets shorter. `ReplayScreen` also makes a `ReplayPlayer`, so the director works with no `PastBattleStage`, which no frame of a recording asks for until Phase 8.
   - The player tells `ReplaySequence` that a loaded step has an animation when its `StepPlan` has any part that takes time: a glide, a scene that loads, a turn or a beat. Play then waits for it, and Pause still works.
   - A step that is asked for by a button, key or typed number while such a part runs must not be ignored. `ReplaySequence` ignores it today only while a step is being fetched. The director cancels the parts of the older step and starts the newer one from what is on screen.
   - `ReplayPlayer.FailedToast` goes. Use `ReplayAvailability.StepFailed`.
4. `LiveReplay.Toggle` asks `ReplayAvailability` and starts the one playback from the world map. It opens by `OpeningStep`, and the first step cuts. Leaving puts the world camera back where it was when playback opened only if a past battle moved it. A camera that the player moved on a world step stays, as today.
5. Hex tips follow what playback shows. `HexTips` gives the world map's tips on a turn step and none while a past battle covers the map.
6. `PlayedMatch`: `_chartData.ReplayTurn` reads the step's turn. `_ExitTree` and the finished replay name the stage's `Workers` when they dispose the pack. Don't let the file grow.
7. The result screen is set aside by position, with `ShowsResult`.
8. `ReplayDialogs` shows the toast of the step's kind. For a beat it uses the names and the world view of that **step**, and not of the live match. Add this beside the present `Beat(BeatFrame, ...)`, which the old beat replay calls until Part 6B. The first step of the timeline and the first beat of each battle show none, as today.

**Hand checks:** points 2 to 6, 8 and 9 below, from the world map (in `battle-history.sqlite`, leave the open battle with Exit Battle first). Also open a sample recording with `recording=` and see that it steps, plays and drags as before.

### Part 6B: Inside a Live Battle

1. `PlayTheater.Suspended`, by the rules under The Live Battle Under Playback. Read every reader of `Theater.InBattle`, `Battle`, `PopupBattle` and `Input` first, and decide for each what it does while playback is on.
2. `BattleHost` gets `Suspend()` and `Resume()`. Suspend hides the live scene, stops its processing and input, and hides its orders, tips and header. Resume puts them back with the same camera, selection and drafts. Put the work in a new `BattlePause.cs`, because `BattleHost.cs` is near its limit.
   - `BattleHost.Process` still runs while suspended, because updates arrive. It must not draw a header, a Ready state, a tip or a popup, and must not start an animation, open or close a battle, press Ready by itself or take Escape.
   - Playback opened inside a battle calls `Suspend` only when the first past scene is ready and stands at the live camera's pose, so that the screen does not jump. When that scene fails, playback does not open, the toast says so, and the live battle was never hidden.
   - When the opening step is a turn, because the battle has no recorded beat, `Suspend` is called when that turn's frame is ready.
   - Leaving calls `Resume`, then releases the held updates in order. A battle that ended meanwhile then plays its last beat and its result as if playback had not been on.
   - The live battle's close still puts the world camera back where it was before the battle. So `LiveReplay` restores the world camera, its selection and the cover of the world map before `Resume`.
3. `BattleOthers.TimedBeat` uses the live battle's stage without playback, so that the host's request for the beat's orders gets the drafts while playback is on. Put the choice in a pure function of `AgentWars.Presentation` with tests: planning sends the drafts with and without playback, and a beat that is playing or already sent sends nothing.
4. The readers of `BeatsOn` read the one `On`. Hex tips of the live battle stay off while it is suspended.
5. Escape leaves playback and calls `EscapeUsed`, so that the same press does not leave a watched battle.
6. Nothing starts the old beat replay any more, so delete it in this part: `BeatReplay`, `BeatReplayParts`, `BeatReplayLinks` and `HostBeatSource`, and then `Replay`, `ShowPast` and `RedrawLive` of `BattleHost`, which only they used.

**Hand checks:** points 1, 2, 7, 10, 11 and 12 below.

### Part 6C: Take the Old Way Out

**Delete** what has no caller left: `ReplayDialogs.Beat(BeatFrame, ...)`, `BeatFrame` when `BattleFrame` replaces it, `InBattle` in `ReplayInput` if unused, the messages `replayTurns`, `replayBeats` and `replayBeat` with their client events and limits (`MaxReplayTurns` too), the sentences named in Phase 4, `ReplaySteps.Turns`, `Beats` and `BuildBeat`, `ReplayBeat`, and the old methods of `MatchFileAccess`. Move the tests whose rule still holds to the new types, and delete the rest. The protocol number stays 7, because no released version had these parts.

Then write the documents of this phase, and repeat points 1, 2 and 7.

### Samples and Checks for All Parts

**Sample matches:** in `SampleBattleMatchTests` add `battle-history.sqlite`: one human seat, at least five turns, one battle picked after Ready and one from a marker that have both ended, and a third one that is open. Play it with the session harness and a fixed seed, because a stored state alone has no history. Make it in Part 6A. Add `battle-history-finished.sqlite`, the same match with a result.

**Tests:** `Host.Tests` and `Presentation.Tests` as far as types moved. The Godot part is checked by hand:

```powershell
$env:AGENT_WARS_SAMPLE_BATTLES = "$SCRATCH/battles"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~SampleBattleMatchTests"
$env:APPDATA = "$SCRATCH/appdata"; $env:LOCALAPPDATA = "$SCRATCH/localappdata"
& $env:GODOT_PATH --path AgentWars.Godot -- load=$SCRATCH/battles/battle-history.sqlite matches=$SCRATCH/matches
```

Look at each of these and write what you saw in the report:

1. P inside the open battle opens on the beat on screen, with the count of all steps.
2. Step back through the battle, out to the world map and into the battle before. The camera glides each way.
3. Type 1, then the last number. Press Rewind and Fast forward.
4. Play from step 1 to the end. Each turn plays once, each beat once, and a battle's last beat plays before the world map returns.
5. Drag the slider fast from end to end. The maps switch with no glide, nothing flickers through an old scene, and letting go ends on the right step.
6. Turn on Reduce motion and step across a battle's edge. The maps switch at once.
7. Draft an order in the open battle, press P, look around, and press P again. The draft, the camera and the selection are still there.
8. Open Charts on a beat. It ends at that battle's turn.
9. The finished sample shows its result only on the last step.
10. In `two-humans-timer.sqlite`, opened with `host=on load=` and `network=this-computer`, with a second client as `join=`, draft an order, open playback and wait until the beat's time is up. The beat resolves with the draft in it.
11. While playback is on inside a battle that a second client plays, let a beat or the end of the battle arrive. Playback stays. Leaving it plays what was held, and the world camera is right after the battle closes.
12. Open playback in a watched battle and press Escape once. Playback closes and the battle stays. Hover hexes before, during and after: each tip belongs to the map on screen.

Also run `observe=on ai-only-battles=balanced` with a seed that gives a battle, and check the every-side history.

When nobody can work the window in your run, drive it with the `godot-scene` tools or add steps to the picture scene of `ReplayDocShots`. Say in the report which points you could not check. Don't report them as passed.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~SampleBattleMatch"`, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~Battles"`, the import and the load check.

**Documents:** `doc/ux/replay-panel.md` (Availability, Inside a Battle, Over a Finished Match, States, Invariants, Strategic and Tactical Differences, Known Deviations, Code Entry Points), `doc/ux/modes-and-transitions.md` (Replay over a Match, the table of transitions), `doc/ux/tactical-battle-controls.md` and `doc/ux/charts-dialog.md` where they name the beat replay, `doc/architecture-v1.md` and `doc/multiplayer-v1.md` where they name deleted messages and classes.

**Commits:** when commits are allowed, make one for each part.

## Phase 7: Battles in Electron Recordings, Read by Core

**Goal:** `AgentWars.Core/Recordings` gives a recording a timeline with its battles, and never refuses a recording because of them.

Part 7A turns one stored battle into views and beats, and nothing uses it yet. Part 7B puts the battles in order and into `MatchRecording`. Two separate runs can do them.

### Part 7A: Read One Battle

1. `RecordedBattleRows.cs` lists the tactical `engine` snapshots and results with their `record_id`, `battle_id`, `beat_number` and packed size. Follow `ReadChartRows`: it uses only what is left of the 512 MiB budget and gives up quietly. Leave the strategic rows and their refusals as they are. Never read a prompt, a reply, a message or a seat's view.
2. `SnapshotBattleJson.cs` for `tacticalBattleSession` and `ResolutionBattleJson.cs` for the beat's playback. Check every list with `RecordingNames.Guard`.
3. `RecordedBattleViews.cs` makes a `BattleView` of the engine's snapshot, and `RecordedBeatPlaybacks.cs` a `BeatPlayback`.
   - The lead is `leadPartyId`. When it is missing, the lead is the human side.
   - Electron's `humanMoves` and `opponentMoves` become the moves of the lead and of the opposing side. Between two AI sides every move is in `opponentMoves`, so split them by the unit's owner.
   - Parse sub-unit IDs as the port does. A battle with an ID that does not parse does not fit.
   - The end reasons `elimination`, `mutual`, `idle`, `quiet`, `exit` and `beat_limit` map to `BattleEndReason`. Any other text does not fit.
   - A beat's world view comes from the same snapshot, through `SnapshotViews`.
   - Electron has no step losses, so units have none.

**Tests of this part:** `RecordedBattleTests` for the conversion (the split by owner, no step losses, the end reasons) and the extracts below.

### Part 7B: Order the Battles and Keep Recordings Safe

4. `RecordedBattles.cs` checks each battle once the map is loaded: beats count up from 1 with no gap (a battle that was loaded half-way starts later and does not fit), every snapshot and playback parses, and the hex, cells and owners fit the map. A battle that fails **any** check is left out whole, with one log line that names the turn and the kind of problem and no path or content. Its turn shows as today. Check battles on the loading worker, in parallel, and stop on cancel.
5. **The extra frame.** The last frame `tN+1` is not a beat when the battle had ended: one side has no sub-unit left, or `aiOnlyEndReason` is set. Use it as the board after the last beat. Otherwise the battle was exited or was still open, and the frame is a beat like the others.
6. **Order.** Use `TimelineOrder` with `record_id` as the place, with one difference: when a battle's hex is the `tacticalAutoStartH3Index` of the result that led to its turn, and it is that turn's first battle, give it a place just before the turn's first snapshot. The step of a turn with battles shows the last strategic snapshot before the first battle that **follows** the turn in this order. With none, it shows the turn's newest snapshot. `RecordingRows.Plan` keeps only the first and the newest, so read that one extra payload with the battle rows and their budget. When it cannot be read, use the turn's first snapshot. A turn with no battle shows what it shows today. `RecordingRows.cs` has 80 free lines, so put the choice in `RecordedBattleRows.cs`.
7. `MatchRecording` gets `Steps` and reads a step by `TimelineStep`. `Turns` stays for `recording-turn=` and for the result.

**Tests:** extend `RecordingBuilder` with a battle ID and a beat number, and `SnapshotFactory` with a battle.

- `Recordings/RecordedBattleTests.cs`: the order of a Ready battle and of a marker battle, a fought-out battle whose extra frame is no beat, an exited one whose extra frame is, a turn with both kinds of battle whose step shows the snapshot between them, a result snapshot after the last battle that still shows on the last step, an AI-only battle whose moves are split by owner, and no step losses.
- `Recordings/RecordedBattleFailureTests.cs`: a gap in the beats, a battle that starts at beat 3, an unknown end reason, a damaged payload, a cell off the map, an unknown owner, and battles over the budget. Each one opens, keeps all its turns and leaves that battle out. A second, sound battle stays.
- `RecordedReplay`: each battle of `reference/recordings/battles/{fog-off,fog-on}.jsonl.gz` converts through the new code. Compare the number of beats and the end board with the extract. Read how the extracts store a battle first (`AgentWars.Core.Tests/Support/RecordedBattles.cs`). They hold cut facts and not whole snapshots, so a test helper builds the recorded JSON around them with fixed values for what was cut. They say nothing about the order.
- `SampleRecordingTests` writes `battles.agentwars`, a short recording with one Ready battle and one marker battle.
- `WholeRecordingTests` also reads every step. It prints counts only.

**Check:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recordings|FullyQualifiedName~RecordedReplay|FullyQualifiedName~Timeline"`

## Phase 8: Recordings in the Client

**Goal:** a recording plays through its battles with the same panel, stage and director as a match.

**Build**

1. `RecordingLoader` runs the battle check after the map has loaded and shows it in the progress text. Cancel works during it.
2. `ReplayFrames` serves every step, with its cache of 8 frames. A step that fails to load shows "That step could not be loaded." and playback stays where it is, as today.
3. `ReplayScreen` uses `StepDirector` and `PastBattleStage`. Take code out of it where the director now does the work. Its `Close` names the stage's `Workers` when it disposes the pack.
4. Charts are cut at the step's turn. Sight lines show at the start of a turn's lead-in only, also when it leads into a battle. The result panel shows on the last step only.
5. `recording-turn=` still names a **turn** and opens that turn's step. Without it, the recording opens on the last step. `measure=` loops from the step of the turn that it names.

**Tests** in `AgentWars.Presentation.Tests/Replay/ReplayFramesTests.cs`: a timeline with a battle, and a step that fails. The loader is in the Godot project, which has no tests, so put the choice of the opening step for `recording-turn=` into `OpeningStep` and test it there, also for a turn that follows a battle and for a turn that the recording lacks.

**Check by hand,** with the scratch profile of Phase 6:

```powershell
$env:AGENT_WARS_SAMPLE_RECORDINGS = "$SCRATCH/samples"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/battles.agentwars
```

Step and Play through the whole recording, drag the slider, and open `fog-on.agentwars` and `damaged-turn.agentwars` to see that recordings with no battles look as before. Run `recording=` once with `measure=` and compare its frame times with the same run on the branch's base. Report both.

**Check:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~Recording"`, the import and the load check.

**Documents:** `doc/ux/replay-panel.md` (recordings; take the deviation "No battles beat by beat" out, and add that a battle that cannot be read shows only as part of its turn), `doc/ux/new-game-dialog.md` if it describes the loading text.

## Phase 9: Guides, Pictures and a Last Search

**Goal:** the documents and pictures agree with what was built.

1. `doc/how-to-play.md` (Replay): one history of turns and battles, the word step, the glide, what playback inside a battle does, and that recordings of the Electron game include their battles.
2. `README.md` and the project summary of `AGENTS.md`: playback goes through the battles of the match, and so do recordings. Correct the sentence on `recording-turn=` only where it is wrong.
3. `doc/README.md`: the index row of the replay panel, if its text no longer fits.
4. `doc/ux/replay-panel.md`, Known Deviations: the Electron panel says turn and has a separate replay for a battle, and the port has one timeline of steps by the user's decision.
5. Search `doc/`, `README.md`, `AGENTS.md` and the code comments for `replayBeats`, `replayBeat`, `replayTurns`, `BeatReplay`, `HostBeatSource`, `ReplayNoun`, `TurnEntry`, "Replay · Turn", "Replay · Beat", "turn slider" and "protocol is number 6". Correct each one that is left. The notes of the preview release in `doc/release-notes/` stay as they are.
6. Make the pictures again and look at each one:

   ```powershell
   python -m tools.doc_shots --scratch <folder outside the repository> --only playback-whole-screen.png,playback-expanded.png,playback-last-turn.png,recording-replay.png
   python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media
   ```

   Change a caption or an alt text that says "turn 12 of 13". When the pictures cannot be made, say so in the report, because the old ones show the old label.

**Check:** the two Python tests above, `dotnet test AgentWars.Guardrails.Tests`, and a read of each changed document against rules 05 and 16.

## Risks and What Guards Them

| Risk | Guard |
|---|---|
| A seat learns of a battle that it could not see | One rule in the host for the list and for each step, the same refusal for hidden and unknown, tests in Phases 2 and 3 |
| The wait for an answer tells a seat how much is hidden | The sight index is complete before a client is served, and the tests count the reads of an answer |
| Loading a match with many beats takes longer | The frames are restored on workers, and the added time is measured in Phase 2 |
| A turn plays twice or never | `PlaysTurn` comes from the host, with its own test |
| An old scene shows after fast steps | One stage, newer requests cancel older ones, point 5 of Phase 6 |
| Draft orders are lost | The live scene is only hidden, and the beat timer still sends the drafts, points 7 and 10 of Phase 6 |
| A past battle takes the live battle's tips or input | The past stage never calls `PlayTheater`, point 12 of Phase 6 |
| A worker reads a pack that was disposed | Every owner names the stage's `Workers`, a review in Phases 6A and 8 |
| An answer is too long for a line | Parts are left out in a fixed order, tests in Phase 3 |
| A long match opens slowly | A list reads no frame |
| A long history is cut without a word | The list goes as runs, and past the limits it is refused with a sentence, tests in Phase 3 |
| A damaged battle spoils a recording | Each battle stands alone and is left out whole |
| Memory grows | One past scene, 8 frames |

## Done When

- All nine phases, with the parts of Phases 6 and 7, are built, with their targeted tests, load checks and documents.
- The example of 30 turns with battles of 10 and 20 beats gives 60 steps in a test.
- The preview and this version refuse each other with the sentence that names both protocol numbers.
- Nothing names the old beat replay any more.
