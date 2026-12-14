# Execution Plan: Electron Match Replay

## Goal

Deliver Milestone G4.5 of `doc/devleopment-plan-godot-v2.md`. The Godot client opens an Electron `.agentwars` recording and shows every side's view of each recorded turn on the 3D map, with the Electron build's replay panel. It plays, pauses, steps and jumps, and it can be filmed beside the Electron build.

Read the decisions log (`.spec/completed/2026-12/2026-12-14-feature-vg4-5-electron-replay-decisions.md`) first. Its `User` rows are binding.

| Phase | Result | Depends on |
|---|---|---|
| 1 | The core opens a recording safely, or refuses it in one sentence | Nothing |
| 2 | The core turns a recorded turn into a view of every side | 1 |
| 3 | The core turns a recorded result into the playback and the sight lines | 2 |
| 4 | A committed extract without texts or names, and both matches compared on every turn | 3 |
| 5 | The playback timeline keeps Electron's order of stages, also in live matches, and has a sight line stage | 3 |
| 6 | The replay's rules: steps, playing, slider, turn field, labels | Nothing |
| 7 | One recorded turn as boards and an animation, ready to draw | 3, 5 |
| 8 | Shared pieces pulled out of the client, with no change on screen | Nothing |
| 9 | The client opens a recording, shows its last turn and closes it again | 4, 7, 8 |
| 10 | The replay panel's bar: step, play, pause, Follow units | 6, 9 |
| 11 | The slider, the turn field, the keys and moving the panel | 10 |
| 12 | Sight lines on the map | 5, 10 |
| 13 | The result of a finished match | 10 |
| 14 | Both recordings checked whole, frame times, and the documents | All above |

Phases 1 to 7 leave tested libraries. The only one that changes the client is Phase 5: live matches then play missile launches and ranged fire at Electron's times. From Phase 8 on, each phase leaves a client that starts.

## What the Replay Does

This section settles what the phases build. The Electron sources are named in **Where to Look**.

### Opening and Leaving

- The new-game screen's bar gets the button "Watch a recording…". It opens the system's file dialog, filtered to `*.agentwars`.
- The launch option `recording=<file>` opens a recording at once. `recording-turn=<number>` names the turn that it opens on. Without it, a recording opens on its last turn, as in Electron.
- The loading screen shows while the file and the map load. Its Cancel ends the load. A recording that can't be opened shows one sentence there, with Back.
- P, Escape and the "Close recording" button leave at once, also while a turn plays or loads. They go back to the new-game screen with its choices kept.

### Steps and Playing

These rules copy `src/shared/replayNavigation.ts` and `src/renderer/replay/replayPlayback.ts`:

- There is one step for each recorded strategic turn. A turn with a battle has two or more strategic snapshots. Every turn except the last shows its **first** snapshot, and the last turn shows its **newest**.
- **Play is disabled on the last turn.** It doesn't start over. To film a whole match, press Rewind and then Play, or start with `recording-turn=1`.
- Playing holds the current turn for 500 ms, then shows the next turn with the animation that leads into it, and repeats. A turn with nothing to animate still gets its hold. Playing stops by itself on the last turn.
- The label, the slider, the turn field and the top bar change to the next turn when its animation **starts**.
- Pause takes effect when the running animation or hold ends. Its tip says "Stop after this turn."
- Stepping and jumping show the turn at once, without an animation.
- Dragging the slider shows each previewed turn in full: the map, the top bar, the label and the field. Letting go waits for a preview that is still loading, drops the one that waits behind it, and then shows the chosen turn. A drag that comes back to the turn where it began, or that is cancelled, shows that turn again. Only a press without a move changes nothing.
- An animation starts from the **newest** snapshot of the turn before, so units lost in a battle are gone when it starts. Nothing animates those battles. When the newest snapshot can't be read, the animation starts from the first one.

### The End of a Match

Electron shows its results screen over a finished match on the last step only. It is there at opening, goes away on every earlier step, and comes back when the last step is reached by stepping, jumping or playing (`replayResultsScreenAside`). It comes back as soon as the last turn's animation starts, because the step changes then. That screen is a panel at the map's top left, in the minimap's place, and the map beside it stays visible.

The port does the same. The port's "Match over" dialog is a centered dialog with a dark backdrop, which would hide the map. During a replay the same heading, seat flag and sentence appear in a small panel at the map's top left, with no backdrop. The minimap is hidden while it shows, as in Electron. It blocks neither the map nor the replay panel.

The sentence is Electron's (`headingFor` in `src/shared/standings.ts`): "{Winner} wins.", or "No side won.". In a match that a person played, it is "You placed {ordinal} of {n}." when one side won. Electron's standings under the sentence wait for the full results screen (G4.3).

A recording of a match that did not end shows no result. Both of the user's recordings are of that kind.

### What Is Not There

- Battles beat by beat, turn reports, commander messages and charts. The slider's tip therefore drops Electron's half sentence about dialogs.
- A speed setting, and skipping an animation.
- Choosing one side's view. A recording always shows every side, also when a person was still playing.
- Reading the port's own match files (G4.3), and playing on from a recording.

## Working Rules for Every Phase

1. Check `git branch --show-current` first. It must print `feature/vG4.5-electron-replay`. Stop and report if it doesn't.
2. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type and member, except overrides. Copy the layout of `AgentWars.Presentation/Map/WebMercator.cs`. The code in this plan leaves comments out only to save space.
3. Do the phases in order. Commit only if your run's instructions permit it: one commit per phase after its **Verify** section passes, staged by file name. **Never stage this plan.**
4. Never put phase numbers or other labels from this plan in commits, code, `doc/` or the decisions log.
5. **Don't change `AgentWars.Host`, and change no existing file in `AgentWars.Core`.** Milestone G3.6 edits the host's messages, the seat views and the match file in another worktree. All core work here is in the new folder `AgentWars.Core/Recordings`. Phase 5 changes the playback timeline of `AgentWars.Presentation`, which is allowed. If a phase seems to need more, stop and ask.
6. `AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot. The Godot project holds no rules: a decision that could be wrong goes in `AgentWars.Presentation` with a test.
7. Keep files at 600 lines or fewer, and methods, constructors and positional records at six parameters or fewer. `GameClient.cs` is at 581 lines, `CameraRig.cs` at 575, `LobbyScreen.cs` at 571 and `MatchChrome.cs` at 549, so put new work in new files.
8. No type name may end in `Controller`, `Manager`, `Service`, `Processor`, `Utils` or `Impl`. `dotnet test AgentWars.Guardrails.Tests` checks it in seconds. Run it in every phase that adds C# types.
9. `AgentWars.Presentation` doesn't log. Core and client log with `GameLog`.
10. Godot's main thread does no work that takes over a few milliseconds and that a live turn doesn't also do there: reading, unpacking, boards, scripts and line geometry are made on a worker. A worker thread never touches the scene tree. `_Process` polls finished tasks, as `GameClient` does now.
11. Create no mesh, material or node per frame. Build them when a turn starts, and only change shader values and visibility while it plays.
12. Parse and format numbers with `CultureInfo.InvariantCulture`, and compare strings with `StringComparison.Ordinal`.
13. Commit each `.uid` and `.import` file beside its source. After you add a script or a shader, build, then run the import command once.
14. Run only the tests that a phase names. Don't run a full test suite, the `TwoProcess` tests or a baseline.
15. A test never waits a fixed time and never depends on the order of tests. The replay's clock is passed elapsed milliseconds, so no test needs to sleep.
16. When the code must differ from this plan, make the change and log it as a decision.
17. When a phase makes a sentence in `AGENTS.md`, `README.md` or `doc/` wrong, correct it in the same phase. In `doc/devleopment-plan-godot-v2.md` edit only the parts about G4.5.
18. Count the events defined in `doc/agent-effectiveness.md`, and add a table `G4.5 Electron Match Replay` in the layout of the latest one. Name its rows by what they build.

### Private Data

A recorded match holds the prompts and replies of its commanders and is the user's private data.

- The reader selects only the record types `view_snapshot` and `resolution_view`, and only the columns that Phase 1 names. It never selects `display_text` and never reads the `state` frames, whose tables hold the commanders' notes. Only the exporter and one local test of Phase 4 read three named tables of those frames.
- JSON is read into types that declare only the wanted members. Never read a whole payload into a `JsonDocument` or a string, and never log a payload.
- **The only text of a file that reaches the screen is a side's nickname,** and only after `Nicknames.Normalize`. Map and home names come from the installed map. An area code is kept only when it looks like one (two capital letters, then at most a hyphen and three capitals or digits). Otherwise the unit has no flag.
- A nickname is never logged, and never put in the extract or a test.
- An exception can quote the file: `StoredText` and `JsonException` do. Never log such a message and never chain it as an inner exception. Log the `RecordingProblem`, or the exception's type, and the turn.
- Never log the path or the name of a recording. `recording=` can hold a folder name with a person's name in it.
- Two checks need the user's own recordings. The prompt of the run that needs them gives the two full paths. Set them as `AGENT_WARS_RECORDING_FOG_OFF` and `AGENT_WARS_RECORDING_FOG_ON` in the shell command that needs them, and nowhere else: not in a file, not with `setx`, and not as a user variable. Open exactly those two files, and only to copy them into your scratchpad. **Don't list the folder they are in, don't look for other recordings, and never print or write down the paths.** Delete the copies when you are done. If your prompt gives no paths, skip the check and say so in your report.
- Everything else, the screenshots included, uses the files that Phase 4 rebuilds from the extract. They hold no private data.

### Isolation and Screenshots

Don't open, build in or write to `../agent-wars-godot`, and never use `git stash`. Give every client you start `matches=` with a folder in your scratchpad. Stop only processes you started, by process id. `$SCRATCH` below is your scratchpad folder:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
$SCRATCH = '<your scratchpad folder>'
```

Save screenshots to the scratchpad, open each one and describe what you saw. Never commit one. To click and type in the running client, use the `godot-scene` MCP server when your run has it. If it doesn't, list what you couldn't try.

## Where to Look

Read reference files at the tag: `git -C ../agent-wars-public show v3.10.3:<path>`. Never write to that clone.

| Subject | Reference files |
|---|---|
| The whole behavior | `doc/ux/replay-panel.md`, `doc/match-recording.md` |
| Reading steps | `src/main/replay/replayReading.ts`, `src/main/replay/replayRecording.ts`, `src/main/gameDb/matchRecordsTable.ts` |
| Types of a snapshot and a result | `src/shared/ipc/gameStateTypes.ts`, `src/shared/seatRoster.ts`, `src/shared/unitOriginTypes.ts`, `src/shared/ipc/readyTypes.ts`, `combatDiceTypes.ts`, `missileTypes.ts`, `airDropTypes.ts`, `ordersTypes.ts` and `sightCueTypes.ts` beside it |
| Step and slider rules, with tests | `src/shared/replayNavigation.ts`, `src/shared/replaySliderPreview.ts`, `src/shared/panelShiftClamp.ts` |
| Order and length of the stages | `src/renderer/gameplay/resolutionPlaybackPlan.ts`, `src/shared/resolutionPlaybackPhase.ts`, `src/renderer/rendering/resolutionCombatOverlays.ts`, and the returned lists at the end of `src/main/gameActions/meleeInterceptReadyFinalize.ts` |
| Results | `src/renderer/replay/replayResultsScreen.ts`, `src/shared/replayResultsScreenRules.ts`, `src/shared/standings.ts` |
| Panel | `static/index.html` (lines 322 to 338), `static/replayChrome.css`, `src/renderer/replay/replayPanel.ts`, `replayPanelSlider.ts`, `replayPanelDrag.ts` |
| Playing | `src/renderer/replay/replayPlayback.ts`, `src/renderer/replay/replayMode.ts` |
| Sight lines | `src/shared/sightCueDrawModel.ts`, `src/renderer/rendering/sightCueDrawing.ts`, `src/shared/resolutionPlaybackTiming.ts` |

Facts already checked:

- `application_id` is `0x41575356`, and `user_version` is 26 in every release since 2.20, v3.10.3 included. `view_snapshot` and `resolution_view` exist since v3.1.0, both with `format_version` 1. A payload is JSON compressed with zlib (`ZLibStream`).
- The live match of a running Electron is opened with an exclusive lock and an in-memory journal. Saved `.agentwars` files are separate copies with a rollback journal. Electron never writes write-ahead-log files.
- A `view_snapshot` payload is `{ view, seatId, snapshot }`. The row for every side has `visibility` `engine`, in every match. The row of a human seat starts with `seats:` and is not read.
- A `resolution_view` payload is `{ kind, result }`. The animation into turn N comes from the **last** row of kind `strategic` at step `s{N-1}`.
- When a match ends, the turn number still goes up by one, and the last snapshot has `gameOver`, `winner` (a seat ID, or empty for none) and `gameEndReason`.
- Seat IDs are `human`, `opponent`, `opponent2`, `opponent3` and `opponent4`, and Neutral is `neutral`. A match with only AI seats has no `human`: both of the user's recordings start at `opponent`. **Never work out a seat's number from its ID.** Look the ID up in the snapshot's `seats`. Its `seatOrder` starts at 1 and gives the color, so `seatOrder` is the port's `SeatId` number.
- The recordings measured while planning have 14 and 15 recorded turns and up to 178 units, and unpacking and parsing a turn took under 10 ms.

## Phase 1: Open a Recording Safely

### Files

All new, in `AgentWars.Core/Recordings` and `AgentWars.Core.Tests/Recordings`:

| File | Job |
|---|---|
| `RecordingProblem.cs` | The enum of reasons in the table below |
| `RecordingException.cs` | Carries a `RecordingProblem`. Its `Message` is the sentence a player reads. Keep the three standard constructors, like `MatchStorageException` |
| `RecordingMessages.cs` | Public. The one place that holds the sentences |
| `RecordingHeader.cs` | Internal. Reads and judges the first 100 bytes |
| `RecordingRows.cs` | Internal. Opens the database, copies the wanted rows into memory and closes it, and returns them as an internal record: for each turn its first and newest snapshot and every strategic result, still packed |
| `Support/RecordingBuilder.cs` (tests) | Writes a small `.agentwars` file for tests: header values, rows, and damage on request. Phase 7 links it into `AgentWars.Presentation.Tests`, so it may use only public members of `AgentWars.Core` and no `InternalsVisibleTo` |

### Behavior

`RecordingRows.Read(string path, CancellationToken token)` returns the packed rows of the steps and results. **The file is closed before it returns,** so a recording on screen never blocks Electron and may be moved or deleted.

1. Open a `FileStream` with `FileAccess.Read` and `FileShare.ReadWrite | FileShare.Delete`, read 100 bytes and close it. Check, in this order:
   - the text `SQLite format 3` and a zero byte at offset 0
   - `application_id`, a big-endian number at offset 68: `0x41575356` goes on, `0x41574744` is a match of the port, and anything else is not a recording
   - `user_version`, a big-endian number at offset 60: above 26 is newer
   - the bytes at offsets 18 and 19: a 2 in either means a write-ahead log. Refuse it as not closed, because reading it would create side files
2. Open SQLite with `Mode=ReadOnly`, `Pooling=false` and `DefaultTimeout=1`: `MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly)` (internal to Core) builds exactly that. `MatchFile.OpenRead` is the pattern, but **never open read-write**, not even when a journal file lies beside the recording. A hot journal then fails with `SqliteErrorCode` 8 and leaves both files unchanged (tried with the package version used here).
3. Run `PRAGMA trusted_schema=OFF`. Check in `sqlite_master` that `match_records` has type `table` and a `rootpage` above 0, which leaves out views and virtual tables. If it has not, the recording has no turns.
4. Select `record_id, record_type, turn_number, typeof(payload), length(payload)` where `kind = 'event'`, `scope = 'strategic'`, `format_version = 1`, and the row is a `view_snapshot` with `visibility = 'engine'` or a `resolution_view`. Order by `record_id`. Keep the first and the newest snapshot of each turn, and the results.
5. Refuse more than 5,000 turns, or more than 512 MB of packed rows in total, as too large. Judge this from the lengths, before any payload is read. A row whose `typeof(payload)` isn't `blob` is damaged. Then read the kept payloads one by one by `record_id`, checking the token between them.
6. Register the token with `SQLitePCL.raw.sqlite3_interrupt(connection.Handle)`, and dispose the registration before the connection, so that Cancel also ends a long query in a huge file. Tried here with Microsoft.Data.Sqlite 10.0.16: it compiles in `AgentWars.Core` with no new package, a running statement stops within milliseconds with a `SqliteException` whose `SqliteErrorCode` is 9, and the connection stays usable. Turn that exception into `OperationCanceledException` when the token is cancelled. An interrupt between two statements does nothing, which is why the token is also checked between payloads.

`RecordingRows` also has the one method that unpacks a payload. It streams through `ZLibStream` and a small counting stream that throws at 64 MB unpacked into `JsonSerializer`, and that becomes `TooLarge`, so a small file can't fill the memory.

| Problem | When | Sentence |
|---|---|---|
| `CannotOpen` | The file is missing, not readable, or `SQLITE_CANTOPEN` | The file could not be opened. |
| `NotARecording` | Wrong header or application ID | This file is not an Agent Wars recording. |
| `PortMatch` | The port's application ID | This file is a match of the new Agent Wars. Only recordings of the Electron version can be watched. |
| `NewerVersion` | `user_version` above 26 | This recording comes from a newer version of Agent Wars and cannot be read. |
| `NoTurns` | No table or no snapshot | This match has no recorded turns to replay yet. |
| `InUse` | `SQLITE_BUSY`, `SQLITE_LOCKED`, or a sharing violation from the stream | This recording is open in another program. Close it there and try again. |
| `NotClosed` | A write-ahead log, or `SQLITE_READONLY` with a journal to undo | This recording was not saved completely. Open it once in the Electron game, then try again. |
| `Damaged` | `SQLITE_CORRUPT`, `SQLITE_NOTADB`, or a payload that doesn't unpack or parse | This recording is damaged and cannot be watched. |
| `TooLarge` | A limit above | This recording is too large to watch. |

The map's refusals join this table in Phase 2. Log a refusal with `GameLog` and its `RecordingProblem`, without the path.

### Tests

`RecordingRowsTests`, each in its own `TemporaryFolder`:

- A good file gives its rows. With two snapshots in a turn, the first and the newest are there.
- Each problem in the table gives its own value and sentence. Hold the lock for `InUse` with a second connection that began an exclusive transaction. For `Damaged`, test a file cut in half, a file with overwritten pages, a row with random bytes, and a row whose payload is a text. A file with a view named `match_records` has no turns.
- For `NotClosed`, `RecordingBuilder` writes a `<file>-journal` that starts with the magic `d9 d5 05 f9 20 a1 63 d7` and has a nonzero page count at offset 8. For a write-ahead log it sets bytes 18 and 19 to 2.
- After every one of these cases, the folder holds the same file names as before, and the file has the same bytes.
- A good file can be deleted right after the read.
- A player's row (`seats:human`) and a row of another type are never returned, and neither is a battle's row (`scope` `tactical`).
- A cancelled token ends the read with `OperationCanceledException`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recordings"
dotnet test AgentWars.Guardrails.Tests
```

### Commit

`Open Electron recordings read-only and refuse the rest in one sentence`

## Phase 2: A Recorded Turn as a View

### Files

| File in `AgentWars.Core/Recordings` | Job |
|---|---|
| `SnapshotJson.cs` | Internal records with only the members in the table below |
| `SnapshotViews.cs` | Internal. Turns a `SnapshotJson` and a `GameMap` into a `MatchView` |
| `RecordingNames.cs` | Internal. Turns Electron's seat, owner, unit and hex texts into the port's types |
| `MatchRecording.cs` | Public. `Open(path, token)`, `MapId`, `Turns` (the turn numbers), `CheckMap(GameMap)` and `ReadTurn(int index, GameMap map)` |
| `RecordingTurn.cs` | Public record: `TurnNumber`, `View`, `ViewBefore` (null on the first step), and from Phase 3 `Playback` and `Sights` |

### Building the View

Build a `MatchView` directly, with the same parts that `AllSidesView.For` fills. Don't build a `MatchState`: the file gives the number of fortified cells and not the cells themselves, and the state is what G3.6 changes. `Seat` is the first seat, `Own` is empty, and the sightings are empty.

| `MatchView` | Snapshot |
|---|---|
| `MapId` | `gameMap.id`, or `global` when it is missing, as in Electron |
| `TurnNumber` | `turnNumber` |
| `Phase`, `Result` | `gameOver`, `winner`, `gameEndReason`. Ended and a `MatchResult` when the game is over, otherwise Planning and null |
| `Settings` | `gameSize`, `victory`, `fogOfWarEnabled`, the four bonus levels (a missing level is off) and `startMonth`, which the top bar's date needs |
| `Seats` | `seats`, sorted by `seatOrder`: `seatOrder`, `kind`, `homeRegion` (a home ID, or a display name in older files), `nickname`, `outTurn`, `outBy`, `outReasons`, `place`. The nickname goes through `Nicknames.Normalize`. Take the side codes from `SideCode.ForSeats` |
| `Controllers` | `strategicControl`, without the hexes whose controller is null |
| `Fortifications`, `Damage` | `strategicInfrastructure`: `fortifiedCount` above 0, and counts that differ from the map's |
| `OtherUnits` | `units`: `id`, `player`, `h3Index`, `displayOrder`, and `OriginCode` from `origin.birthSubdivisionCode`, else `origin.birthCountryCode` |
| `CityCounts` | As `AllSidesView` does with `CityHexes.Count`, only with a turn limit |

The snapshot also gives `embarkedOnCarrierUnitId`. Keep it for Phase 3 in an internal table and not in the view.

Use the `Parse` methods of `StoredText` where the texts are the same (reasons, size, rules), and turn their exceptions into `Damaged`. A unit, hex or owner that can't be read makes that turn `Damaged`. It is never skipped silently.

These also make the turn `Damaged`, because a later dictionary or the drawing would fail on them: fewer than 2 or more than 6 seats, a `seatOrder` outside 1 to 6, the same seat ID, `seatOrder`, unit ID, controlled hex or infrastructure hex twice, a negative count, a `startMonth` outside 1 to 12, a turn number below 1 or different from the row's, and a list with more than 20,000 entries.

Two refusals join Phase 1's table. `CheckMap` and the client use them:

| Problem | When | Sentence |
|---|---|---|
| `MapNotInstalled` | `MapId` isn't among the installed maps, or the port doesn't know it | This recording needs the map {name}, which is not installed. When the port doesn't know the map: This recording needs a map that is not installed. |
| `MapDiffers` | The last turn has a controlled hex, a unit or a home that the loaded map lacks | This recording does not fit the installed map {name}. |

`{name}` is the port's own name for the map, from the installed map or from `MapNames`, a new table in `RecordingMessages.cs` of the 24 IDs and their names. Take the 23 regional names from `tools/regional_pipeline/region_catalog.py` (or each region pack's manifest) and `Global` for `global`, and test that every ID of `MapCatalog.Ids` has one. The file's `displayName` is never read. `MapId` is compared with `MapCatalog.Exists` before it's used in anything else, and an unknown ID is never logged, shown or made part of a path.

`Open` runs before any map is loaded, so it unpacks and parses only the newest snapshot of the last turn, for `MapId`, `Turns` and `CheckMap`, and keeps it. `ReadTurn` builds the views once the map is there. A damaged turn in the middle throws from `ReadTurn`, and Phase 10 shows Electron's "That turn could not be loaded."

`MatchRecording` is immutable after `Open`, and `ReadTurn` may run on any thread.

### Tests

`MatchRecordingTests`, with small snapshots on `western_europe` from `RecordingBuilder`: each row of the table, a turn with two snapshots (first on an earlier turn, newest on the last), a human seat, a seat that is out, a finished match with a winner, one without, a missing map ID, a hex that is not on the map, each kind of damage named above, a map ID such as `../x`, and a nickname with control characters, markup and 10,000 letters. No refusal's message holds a text of the file. Compare one built view with `AllSidesView.For` of an equal `MatchState` through `MapBoard`'s inputs: the same units, controllers, damage and fortification counts.

### Verify

As in Phase 1.

### Commit

`Read each recorded turn as a view of every side`

## Phase 3: A Recorded Result as Playback

### Files

`ResolutionJson.cs` and `ResolutionPlaybacks.cs` (both internal) and `SightBeam.cs` (public: `SightBeam(SeatId Seat, HexCell From, HexCell To, bool IsNewContact)`), all in `AgentWars.Core/Recordings`.

`RecordingTurn` also gets `Sights` (`sightCues`) and `LostHexes` (`controlLossLightningHexes`: hexes that the person lost without a fight, which Electron marks in the melee stage). They are not in `TurnPlayback`, because the host sends that type in its messages.

### Mapping

| `TurnPlayback` | Result |
|---|---|
| `TurnNumber` | The turn that was resolved, which is the previous step's |
| `Launches` | `missileLaunches`: `player`, `fromH3Index`, `targetH3Index`. Also read `unitId`, which only the rule below about launched missiles uses |
| `Flights` | `airStrikeMoves` (`returnsToBase`), then `airDropMoves`, whose `infantryUnitIds` are `Landed` |
| `Shots` | `rangedResolutionShotLines`. `FromAir` is true for `lineStyle` `airStrike`. The file doesn't name the owner, so it is null, and the line is crimson anyway |
| `Moves` | `humanMoves`, then `aiMoves`, with `pathH3Indexes` |
| `Losses` | `missileStrikeRemovedUnits`, `airStrikeRemovedUnits`, `rangedRemovedUnits` and `meleeRemovedUnits`, with their stages. Then the units that only `removedUnits` names, see below |
| `AirDice`, `RangedDice`, `MeleeDice` | `airStrikeDiceRolls`, `rangedDiceRolls`, `meleeDiceRolls`. `infrastructureCounterFire` is `CounterFire`, `meleeAttack` is `Melee`, and `infrastructureType` is `Defense` |

Rules that the table doesn't show:

- **A move without `player` takes its owner from the unit** in `ViewBefore`, then in `View`. `humanMoves` also holds the ships' cargo of every side, so being in that list says nothing about the owner. Only a unit in neither view belongs to the seat `human`.
- **Units lost outside the four lists.** `removedUnits` names every lost unit, and cargo that went down with its carrier is only there. Give such a unit the stage of its carrier's loss, from the carrier table of the turn before. Any other one, such as an air unit that lost its base, gets `Melee`, as in a live match. Without this they would stand on the map until the end, unmarked.
- **A missile that launched is no loss.** It leaves the view with no row in any list, `removedUnits` included (in the committed combat extracts every launched missile is the only kind of unit missing from the loss lists besides cargo and air units without a base). Give it nothing. Phase 4's check that every removed unit has a loss skips the `unitId` of every launch.
- **A move that the unit didn't live to make is left out,** as in `marchPlayedForUnit`: a unit lost in the missile, air or ranged stage has no move, and one lost in melee has one only when its loss hex is the move's end and not its start.
- **Cargo travels inside its carrier.** Use the carrier table of Phase 2. A move gets `Carrier` from the unit that carries it **after** the turn, when that carrier also moves. This is the live rule (`Carrier = after.Carrier` in `TurnMovement`): a unit that goes ashore glides by itself. For a unit that is gone after the turn, take the carrier of before, and only when both moves have the same start and end. When a carrier moves and a unit that is aboard before and after has no move, add one from the carrier's start to its end with `Carrier` set. Without this, the cargo would stand on its old hex until the movement ends. `UnitTrack.Moving` shows how `Carrier` is drawn.
- `Aboard` of a flight is the cargo of that air unit in `ViewBefore`.
- A unit that is in neither snapshot and in no loss is skipped. It never fails the turn.
- `Playback` is null on the first step, and when no result is recorded. Electron skips a result it can't read and takes the newest one it can. Do the same. When none is left, `Playback` is null, with one log line, because the turn itself can still be shown.
- When the newest snapshot of the turn before can't be read, `ViewBefore` is that turn's first snapshot. When that fails too, `ViewBefore` and `Playback` are null.
- A hex that the map lacks, or a list with more than 20,000 entries, makes a result unreadable.
- Read no other member of the result. `aiStrategy`, the report counts and the texts stay out.

### Tests

`ResolutionPlaybacksTests`: each table row, each rule above (cargo of another side in `humanMoves`, a unit going ashore, cargo lost with its ship, an air unit without a base, a unit shot before its march), damaged results, the last of two results in a turn, and a result of kind `tactical`, which is ignored. `MatchRecordingTests` gains: a recording with a battle turn, where `ViewBefore` is the newest snapshot of the turn before.

### Verify

As in Phase 1.

### Commit

`Read recorded turn results as playback and sight lines`

## Phase 4: The Committed Extract

This phase needs the user's two recordings, because the committed extracts in `reference/recordings/` hold state tables and no `view_snapshot` or `resolution_view`. If your prompt gives no paths, do everything else, leave the two data files and the tests that read them out, report it, and go on with Phase 5. Then `SampleRecordingTests` writes every sample from one small synthetic match that `RecordingBuilder` makes on `western_europe` (three sides, at least five turns: a march, a strike, a missile launch, cargo on a ship, a loss, sight lines, a battle turn with two snapshots), and Phases 7 to 14 run their extract checks on that match instead and say so in the report.

### The Exporter

Write `reference/recordings/extract-recorded-replay.cjs`. Copy the structure of `extract-recorded-turns.cjs`: Node 24, no packages, copies of the files as `fog-off=<copy> fog-on=<copy>`, gzip JSON lines, and a `manifest.json` with `appVersion`, the case counts and the hashes. Output goes to `reference/recordings/replay/`.

Each line is `{ args: [kind, turn, position], result }`, where `position` numbers the rows of a kind in file order:

| `kind` | `result` |
|---|---|
| `view` | The `snapshot` of a `view_snapshot`, cut to the members of Phase 2 |
| `resolution` | The `result` of a `resolution_view`, cut to the members of Phase 3, and Electron's hex lists that decide its stages: `airStrikeHexes`, `airStrikeCasualtyHexes`, `rangedCombatHexes`, `rangedCasualtyHexes`, `meleeCombatHexes`, `meleeCasualtyHexes`, `combatHexes` and `casualtyHexes`. Of every removed unit only `id`, `player` and `h3Index` |
| `expected` | Read from the first `state` frame of the turn (the newest for the last turn), and so independent of the snapshots: `units` (`[id, owner, cell]`), `control` (`[cell, owner]`) and `infrastructure` (`[cell, urban, airports, seaports, fortified]`). From the frame's tables take only `units`, `res_s_control` and `res_s_infrastructure`, and only these columns |

**The exporter refuses texts.** Before it writes anything, it walks every value of the whole output. It throws, and writes no file, unless every property name is on a fixed list and every string is one of these: an H3 index, a unit ID, a seat ID or `neutral`, a map or home ID of the port's maps, an area code such as `US-TX`, or a word on a fixed list of enum texts. Nicknames, area names, country names and model names are left out entirely, not emptied. The error names the property and the turn, and never the value.

`node extract-recorded-replay.cjs --self-check` runs that walk over built-in samples: one clean, one with a nickname, one with a sentence in an enum's place, one with an unknown property. It exits with 1 when a sample gets the wrong verdict.

If the `expected` rows or the snapshots turn out different from what is described here, change the exporter and log it. Never widen the fixed lists to let a free text through.

### The Tests

Add the folder to `AgentWars.Core.Tests.csproj` as `RecordedReplay`, like its siblings.

- **`RecordedReplayFileTests`:** the number of turns in each file, the manifest's hashes, and the proof that no text is in them. Copy `RecordedMatchesFileTests` as the model. It applies the same rule as the exporter, written again in C#: every property name is on the list, and every string has one of the allowed shapes.
- **`Support/ReplayExtract.cs`** turns an extract into an `.agentwars` file with `RecordingBuilder`.
- **`RecordedReplayTests`,** for both matches: rebuild the file, open it, read every turn, and compare units with owners and hexes, territory, damage and fortification counts with `expected`. Units, controllers and damage must match exactly in both directions, so that a dropped row can't pass. Also check that every turn after the first has a playback, that the results of turns 2 to 13 of `fog-on` (the animations into turns 3 to 14) have 5, 1, 15, 23, 28, 11, 58, 47, 62, 104, 68 and 102 sight lines, and that `fog-off` has none. `opponent3`, which goes out on turn 12 of `fog-off`, is out from the next turn on. Every unit that a result removes has a loss in the playback, and every unit that changes its hex has a move or a flight. List the exceptions by turn and reason, such as a unit that appears where it is built.
- **`SampleRecordingTests`** writes files for screenshots when `AGENT_WARS_SAMPLE_RECORDINGS` names a folder, and is skipped otherwise (`Assert.SkipUnless`): `fog-off`, `fog-on`, `finished` (`fog-off` with `gameOver` and a winner in its last snapshot), `no-winner`, `damaged-turn` (one bad row in the middle), `damaged`, `newer`, `port-match` and `unknown-map`.
- **`WholeRecordingTests`** does the comparison of `RecordedReplayTests` on the user's real files when the two environment variables are set, and is skipped otherwise. It copies each named file into a `TemporaryFolder` and reads the expected tables itself, into types that declare only the three tables named above. A failure message may name turns, unit IDs and hexes, never a path.

Describe the folder in `reference/README.md`, and add the exporter to **Reference Data** in `AGENTS.md`.

### Verify

```powershell
node reference/recordings/extract-recorded-replay.cjs --self-check
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recordings|FullyQualifiedName~RecordedReplay"
$env:AGENT_WARS_SAMPLE_RECORDINGS = "$SCRATCH/samples"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
dotnet test AgentWars.Guardrails.Tests
```

Run the exporter twice and check that both runs give the same hashes. Report the size of the two files, which should be well under 1 MB each.

### Commit

`Compare both recorded matches with what the port reads, turn by turn`

## Phase 5: Electron's Order of Stages, and the Sight Lines

The timeline belongs to live matches and to the replay. Today it differs from Electron in two ways that no document decided, and this phase corrects both for both:

- **Missile launches** have a stage of their own. Electron flies them with the air strikes.
- **The ranged stages** are skipped when no ranged fire happened. Electron also plays them when another fight did, and marks that fight's hexes early. This is a bug of the reference (`rangedCombatHexes ?? combatHexes`), and the port copies those.

### Steps

1. In `PlaybackPhase`, remove `MissileStart` and `MissileEnd`. The stages are then:

   | Stage | Has a length when there is |
   |---|---|
   | Outbound | a flight, or a launch with a known start |
   | Air combat | an air die, or a launch |
   | Air casualties | a loss of the stage `Air` or `Missiles` |
   | Return | a flight that returns. Missiles never return |
   | Ranged combat | a shot or a ranged die, or else a melee die |
   | Ranged casualties | a ranged loss, or else a loss of the stage `Air` or `Melee`. A missile's victims don't count here |
   | Movement, melee combat, melee casualties | unchanged |

   `LossEnd` of `Missiles` is the same as that of `Air`. `PlaybackStage.Missiles` stays in the core.
2. In `PlaybackScript`:
   - A launch line is drawn during Outbound, at the pace of the flights.
   - A launch's target has its combat mark from the start of air combat to the start of the return, like a strike's. A launch no longer hides or shows anything at time 0.
   - A loss of the stage `Missiles` is marked with the air casualties.
   - When no ranged fire happened, the ranged combat stage marks the hexes of the melee dice, and only for that stage. When there is no ranged loss, the ranged casualty stage marks the hexes of the `Air` and `Melee` losses, and only for that stage. Units, dice chips and the marks at their own stages don't change.
3. Add `AgentWars.Presentation/Playback/SightFrame.cs`: the moment of the sight stage, from the elapsed time in it. It copies `sightCueFrameAt` without reduced motion: 300 ms to draw in, 900 ms held, 300 ms to fade. `Progress`, `Alpha`, and `RingProgress`, which is null until the lines are drawn.
4. Add `SightLines.cs`: from a list of `SightBeam`, the lines in drawing order (ongoing first, then new contacts), and one ring for each pair of seat and spotted hex **among the new contacts**. An ongoing line has no ring. It also holds the style numbers of `SIGHT_CUE_STYLE`: opacity 0.45 to 0.05 and width 0.5 for an ongoing line, 0.85 to 0.15 and width 0.8 for a new contact, a ring that grows from one to two coin radii while its opacity goes from 0.85 to 0.15, and 0.8 for the white casing. Colors come from `SeatPalettes.Of(seat).Map`.
5. Add the record `PlaybackExtras(ImmutableArray<SightBeam> Sights, ImmutableArray<HexCell> LostHexes)`. `PlaybackScript.Create` and `PlaybackPhase` take it as an optional last argument, so the live client calls them as before. With sights, a sight stage of `StageMs` comes first (`SightStart`, `SightEnd`). Lost hexes get a combat mark in the melee combat stage, which then has a length even without melee dice.
6. Add `SightMs` to `PlaybackMoment` as an `init` property: the time inside the sight stage, or null outside it.
7. In the same change, correct the stage list and "Each stage lasts" in **Stages** of `doc/ux/resolution-playback.md`, items 1 and 2 of §13.1 and the sentence "before missile flights" in `doc/combat-rules-v4.md` (the reference's code has no missile stage, and its own document says otherwise), and add the ranged stages' bug to **Reference Bugs Kept Until the End of the Port** there. Under **Known Deviations** of the first, add that live matches don't mark hexes that were lost without a fight, because the host doesn't name them. Also correct the orienting comments of `PlaybackPhase`, `PlaybackScript` and `PlaybackMoment` ("sight cues left out and the missile stage added in front", the order of stages).

A turn with a melee loss, an air loss or melee dice and no ranged fire now plays one or two more stages, so live turns get 1.5 to 3 s longer. That is Electron's timing and the point of the change.

### Tests

Run the Playback tests first. Every failure should be a timing shift from one of the two rules, such as `PlaybackPhaseTests.OnlyStagesWithRowsTakeTime` (a melee loss now adds a ranged casualty stage before movement) and the `PlaybackScriptTests` with an air or melee loss, with melee dice, or with a launch. Work out each new number by hand from the stage table, never by copying what the code returns, and give a reason for each in the commit. A failure that is not a timing shift is a defect. None of these tests holds a golden value. `PlaybackScriptTests.cs` is 554 lines, so put the new tests in new files, `PlaybackStageOrderTests.cs`, `SightLinesTests.cs` and `SightFrameTests.cs`, and add to `PlaybackPhaseTests` only what fits:

- A launch and a strike in one turn share one Outbound stage, and the total is 1,500 ms shorter than before.
- A launch alone: line, mark at the target, no return. A launch with no known start has no Outbound stage and starts with its mark.
- A based air unit that a missile destroys stands until the air casualties end.
- A turn with only melee has a ranged combat stage with the melee hexes marked, and a ranged casualty stage when melee has losses. With ranged fire or ranged losses, nothing is marked early.
- A turn with only sight lines has content and lasts 1,500 ms. With sight lines, every other stage starts 1,500 ms later, units stand on their start hexes, and no launch line shows. Lost hexes alone give a melee combat stage.

Port the cases of the reference's `sightCueDrawModel` test.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Playback"
dotnet test AgentWars.Guardrails.Tests
```

### Commit

`Play missiles with the air strikes, and give the timeline a stage for sight lines`

## Phase 6: The Replay's Rules

New folder `AgentWars.Presentation/Replay`. Nothing here knows a file or a screen. G4.3 will use the same classes for the port's own matches, so no name says Electron.

| File | Job |
|---|---|
| `ReplayPosition.cs` | Step count, index, `IsBusy`, `IsPlaying`, and the rules `CanStepBack`, `CanStepForward`, `CanPlay` and `CanSeek` |
| `ReplaySequence.cs` | The state machine below |
| `TurnEntry.cs` | Reads the turn field: trimmed, digits only, at least 1, and a recorded turn. Anything else is invalid |
| `SliderPreview.cs` | The slider's preview schedule: at most one start every 250 ms, one at a time, always toward the latest position |
| `ReplayPanelModel.cs` | The label, the enabled state of every control, Play or Pause, and all names and tips |
| `PanelShift.cs` | The clamp of `panelShiftClamp.ts` |

### `ReplaySequence`

A plain class that is told what happened and says what is wanted. It owns no task, no timer and no thread.

```csharp
public sealed class ReplaySequence(int stepCount, int index)
{
    public ReplayPosition Position { get; }
    public int? WantedStep { get; }          // The step to load now, or null.
    public bool IsAnimating { get; }
    public void GoTo(int step);              // Ignored while playing or busy.
    public void Play();
    public void RequestStop();
    public void Preview(int step);           // From the slider. Shows the step like GoTo, also while one loads.
    public ReplayChange StepLoaded(int step, bool hasAnimation);
    public void StepFailed(int step);        // Ends playing and keeps the step on screen.
    public ReplayChange Tick(double milliseconds);
    public void AnimationEnded();
}
```

`ReplayChange` says what the screen must do now: nothing, show a step, or start the animation into a step. While playing, the next step is wanted as soon as the hold begins, so that loading hides inside the 500 ms. The step changes only when the hold is over **and** the step is loaded. A hold that ends before the load waits for it.

`SliderPreview` gets the time as an argument. It also says what letting go means: nothing after a press without a move, otherwise the chosen turn, also when that is the turn where the drag began. It waits for a running preview and drops the waiting one. The tips and names are Electron's, as listed in `replayPanel.ts` and `index.html`. Only the slider's tip differs: "Drag to a turn. The map follows the thumb."

### Tests

Port the cases of `replayNavigation.test.ts` and `replaySliderPreview.test.ts`. For `ReplaySequence`:

- Playing 14 steps visits each once, stops on the last one, and then `CanPlay` is false.
- Each turn is held 500 ms, also one without an animation, and also when its load is slow.
- A stop during a hold or an animation ends playing when that part ends.
- A step that fails to load while playing ends playing on the step before it.
- `GoTo` during playing does nothing. A result for a step that is no longer wanted is ignored.
- Rapid slider moves over 14 steps start at most one load every 250 ms, never two at once, and end on the last position. A drag back to its start, and a cancelled drag, show the start turn again.
- A recording with one step: all four step buttons and Play are disabled.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay"
dotnet test AgentWars.Guardrails.Tests
```

### Commit

`Add the rules of the replay panel`

## Phase 7: A Recorded Turn Ready to Draw

### Steps

1. Add `AgentWars.Presentation/Replay/ReplayFrame.cs`: a record with the turn number, the `MatchView`, its `MapBoard`, the board that the animation starts from, the `PlaybackScript` (null when nothing moves) and the `SightLines`. The script is made here, on the worker, with the turn's `PlaybackExtras`.
2. Add `ReplayFrames.cs`. `ReplayFrames(MatchRecording recording, GameMap map)` has `Turns` and `Read(int step)`. `Read` builds both boards with `MapBoard.Create(map, view, null, observing: true)`. It may run on a worker thread.
3. Keep the last eight frames in a small cache, so that stepping back and forth and slider previews are instant. Guard it with a lock, because a preview and a step can overlap.
4. Add nothing for the camera. The opening view and Follow units use the existing `MapFraming.OpeningFocus` and `UnitFits`.

### Tests

`ReplayFramesTests` uses the extract. Link `RecordingBuilder`, `ReplayExtract`, `TemporaryFolder` and the `RecordedReplay` folder into `AgentWars.Presentation.Tests.csproj`, as that file does for `PackFolder`. Check:

- On every turn of both matches, at time 0 the animation's units are those of the turn before, and at its end they are exactly the units of the board it leads to, with the same hexes and owners.
- No script throws at 50 points spread over its length.
- After a battle turn, the animation starts without the units that the battle removed.
- **The length of each animation against Electron's.** Work out Electron's stages from the extract's hex lists as `resolutionPlaybackPlan.ts` and `getResolutionPlaybackPhase` do: sight lines, outbound, air combat, air casualties, return, ranged, ranged casualties, movement, melee, melee casualties. The stages of both must agree on every turn of both matches. If one differs, find out why and correct Phase 3 or 5. Where the difference is a choice that `doc/ux/resolution-playback.md` records, such as an air unit without a base that is marked with melee, assert that turn and its size, and list it in the replay's document.
- A unit of an AI side and of Neutral is mirrored, a human's is not, and each seat has the color of its `seatOrder`. On the global map, a move over the 180° meridian has the same path as in a live match.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay"
dotnet test AgentWars.Guardrails.Tests
```

### Commit

`Turn recorded turns into boards and animations`

## Phase 8: Shared Pieces of the Client

This phase changes no behavior. It makes room in `GameClient` and gives the replay what the match already has.

### Steps

1. `AgentWars.Godot/Play/TurnAnimation.cs`: a running `PlaybackScript` with its start board and its clock. `Advance(delta)` shows the moment on `MatchMap` and the dice chips and returns true when it is over. `Stop()` clears both. `PlaybackRunner` uses it.
2. `AgentWars.Godot/Play/BackgroundLoad.cs`, generic in its result: owns the task, its cancellation and the step text that the loading screen reads. `Cancel()` returns at once and also frees a result that arrives late, through a callback. A new load may start while an old one is still ending. `GameClient` uses it for starting a match, in place of `_start`, `_startCancellation`, `_step` and `Abandon`.
3. Move the code of `ReturnToLobby`, `Refuse` and `FinishStart` only as far as these two need it. `GameClient.cs` should come out below 560 lines.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 seed=1 matches=$SCRATCH/matches screenshot=$SCRATCH/start.png
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 observe=on seed=1 matches=$SCRATCH/matches measure=$SCRATCH/match.json
```

The measurement plays turns by itself, so it exercises `TurnAnimation`. Read its JSON and the output for errors. Also cancel one load from the new-game screen.

### Commit

`Share the turn animation and the background load`

## Phase 9: Open and Close a Recording

### Launch Options

In `MapLaunchOptions`, add `recording=<file>` and `recording-turn=<number>`, with tests beside the existing ones:

- `recording` works with `screenshot`, `measure`, `view`, `look`, `turn` and `relief`. `turn` stays the camera's rotation.
- `recording` together with `match`, `map`, `select`, `battle`, `busy`, `sides`, `observe`, `seed` or `matches` is a problem. The recording is opened and the other option is ignored. Extend the list that `match` uses to the same shape instead of copying the loop.
- `recording-turn` without `recording` is a problem, and so is a value that isn't a whole number of 1 or more. A turn that the recording doesn't have is reported when the file is open, and the last turn is used.
- `OpensMapProof` is false with `recording`. **No problem text repeats the file's path.** A path with a space and no quotes arrives as several arguments, and the existing `Unknown option '{argument}'` would log the rest of it. With `recording` present, that text becomes "Unknown option. Use name=value, and put a path with spaces in quotes.", and no `Bad option` text names the value of `recording`.

### Files in `AgentWars.Godot/Replay`

| File | Job |
|---|---|
| `RecordingLoader.cs` | On a worker: `MatchRecording.Open`, the check that the map is installed, `MapLoader.Load` with `proof: false` and the same gate that `GameClient` passes for a match, `CheckMap`, and the first frame. Steps "Reading the recording", then the map loader's own |
| `RecordingPicker.cs` | The button "Watch a recording…" and its `FileDialog` (`UseNativeDialog`, `Access.Filesystem`, `OpenFile`, the filter `*.agentwars` named "Agent Wars recording"). Raises the chosen path |
| `ReplayScreen.cs` | A `Node` that owns one open recording: `MatchMap`, `MatchChrome`, the frames, and later the player and the panel. `LeaveRequested`, `IsDrawn` and `Close()` |

### Steps

1. `GameClient` gets `OpenRecording(path)`, kept to about 30 lines because Phase 8 leaves it below 560 and the limit is 600: hide the new-game screen, show the loading screen ("Loading recording"), and start a `BackgroundLoad`. On success it adds a `ReplayScreen`. On a `RecordingException` it shows its sentence with Back. The shared load must let its caller decide what is logged, because a failed match logs the whole exception. Any other error shows "This recording is damaged and cannot be watched." and logs the error's type and not its message, which can hold the path.
2. Check the map **before** loading it, from the installed maps that the new-game screen already read. An unknown map then refuses in under a second.
3. `LobbyScreen` places the picker at the right end of its bar. Give it an event `RecordingChosen`, and nothing else. The button works while the list of maps is still loading, so let the load wait for that list.
4. `MatchChrome` gets `IsReplay`, set before it enters the tree. With it, Ready shows "Ready" and stays disabled (`SetPlayback(true, turn)` already does this, and it also turns off `MapInput`), View as shows "All sides, no fog" and is disabled, the automatic-advance checkbox is hidden, and no selection or observed hex opens. Minimap, scale bar, Settings with the relief choice, pan and zoom work. Pass every seat as ready, so that its chip shows Ready and never a running "Thinking" clock, and a side that is out shows its knockout. `MatchChrome.cs` has room for about 50 lines. Put more than that in a new file.
5. `ReplayScreen` shows the last turn or `recording-turn`, frames it as a watched match's first view, and applies `view`, `look`, `turn` and `relief`.
6. The button "Close recording" goes into a `VBoxContainer` at the map's bottom left, 12 px from the left and the bottom. The replay panel joins it below the button in Phase 10. P and Escape also leave, through `_UnhandledInput`, so an open popup, the Settings dialog or a text field takes Escape first.
7. `Close()` stops the animation, frees the nodes, disposes the elevation pack once no worker uses it (`MapLoader.DisposeWhenIdle` shows how), and drops late results. This holds while a turn plays, a frame loads or the map itself is still loading, and the next recording may be opened at once. Nothing writes to the engine's log after it.
8. `screenshot=` waits for the first frame, and exits with 1 when the recording is refused, as for a match.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptionsTests"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/fog-off.agentwars screenshot=$SCRATCH/last.png
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/fog-on.agentwars recording-turn=5 view=middle screenshot=$SCRATCH/turn5.png
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/newer.agentwars screenshot=$SCRATCH/newer.png
& $env:GODOT_PATH --path AgentWars.Godot -- sides=2 screenshot=$SCRATCH/newgame.png
```

Then, in the running client: open a file with the button, close it with each of the three ways, open a second one, start a normal match after that, cancel a load, and open each refused sample. Search the output for the sample folder's path. It must not appear.

Add the options and an example to **Running the Map** in `AGENTS.md`.

### Commit

`Open an Electron recording and show its last turn`

## Phase 10: Step, Play and Pause

### Files in `AgentWars.Godot/Replay`

| File | Job |
|---|---|
| `ReplayPlayer.cs` | A plain class that joins `ReplaySequence`, the worker that reads frames, `TurnAnimation`, the map and the chrome. `ReplayScreen._Process` ticks it |
| `ReplayPanel.cs` | The panel: the bar now, the slider's row in Phase 11 |

### The Bar

Copy `replayChrome.css` and `index.html`. The panel is 440 px wide (at most the map's width minus 24), with `--chrome-bg`, a 1 px `--chrome-border`, radius 6 and its shadow. The bar is 50 px high with 10 px gaps: the 32 px expand button with a line on its right, Follow units, the label in semi-bold with an ellipsis, Rewind, Step back, Step forward, Play or Pause, and Fast forward, each button 28 px square. Follow units has a raised background and a 3 px accent line at its top while it is on. Use `ChromeColors` and `ChromeTheme`. Add the icons to `ChromeIcons` with the paths from `index.html` and `replayPanel.ts`. Every value on the bar comes from `ReplayPanelModel`.

The expand button appears in this phase but stays disabled until Phase 11 gives it something to show. Log no decision for that, because it is finished in the same milestone.

### Steps

1. `ReplayPlayer` polls the sequence in this order on each tick: a finished read, the animation, then the hold. It reads a frame with `Task.Run` and keeps at most one read at a time.
2. Showing a step: the map gets the frame's board, `MatchChrome.Update` gets its view, and a running animation is stopped first.
3. Starting an animation: update the chrome, the label and the top bar to the new turn at once. Give `TurnAnimation` the frame's start board, and show that board with `MatchMap.Show` first when it isn't the one on the map. After a battle turn it isn't, and the moments of the animation draw only units and lines, so old territory and damage would stay. Show the new board when the animation ends.
4. A failed read shows "That turn could not be loaded." in the toast, not as an error frame, and leaves the last good turn on screen. Test it with the `damaged-turn` sample.
5. **Follow units** is off at first and is remembered until the program closes, also across recordings. It fits the visible units (`MatchMap.FrameUnits`) when it is turned on, after every shown step, previews included, and after each animation. A played turn without an animation is fitted as soon as it shows. The fit that follows an animation comes when it ends, not when it starts. The camera never moves by itself otherwise.
6. When a focused button becomes disabled, move the focus as `keepFocusInPanel` does, so that keys still reach the panel.
7. Space and Enter press only a focused button. No new key is added for Play.

### Verify

Run the checks of Phase 9 without the refusals. Play `fog-off` from `recording-turn=1` to its end, and play part of `fog-on`. Pause during a hold and during an animation, and close the recording during each. Take a screenshot of the bar and compare sizes, icons and order with the CSS.

### Commit

`Play a recording turn by turn`

## Phase 11: Slider, Turn Field, Keys and Moving the Panel

### Steps

1. The row above the bar (`ReplaySeekRow.cs` if `ReplayPanel.cs` gets long): a turn field five characters wide, centered, and the slider over all recorded turns. The expand button opens it upward. Its arrow turns by 180°, and the panel slides open in the time that the console or the panels already use. The panel starts closed.
2. The turn field shows an invalid entry in red (`--chrome-error`) as it is typed. Enter and leaving the field go to the turn. Escape in the field puts back the shown turn **and does not close the recording.** P in the field types nothing and doesn't leave either.
3. Dragging the slider previews through `SliderPreview`, and the field follows the thumb. Letting go and cancelling work as **Steps and Playing** says. The field is not overwritten while it has the focus. A turn that is entered while a turn loads is ignored and stays as typed. Arrow keys, Home, End, Page Up and Page Down move the focused slider directly, without previews.
4. **`KeyPan` polls the arrow keys,** so a focused slider would also move the map. `KeyPan.Step` polls A with Left, D with Right and so on, so give it a parameter that leaves out the arrows, and pass it while a `Range` has the focus. `CameraRig.cs` has room for about 20 lines. W, A, S, D, Q, E and the zoom keys keep working with the slider focused, but none of them with the turn field: today Q and E turn the map while a `LineEdit` has the focus. Home with the slider focused goes to the first turn and must not reset the camera. P and Escape with the slider focused leave the recording.
5. The grip at the panel's top right corner, 14 px square with six dots and a move cursor, moves the panel together with "Close recording". Keep both inside the map's area with `PanelShift`, also after a resize, when the console unfolds and when the slider's row opens. The place is kept until the program closes and is not saved.
6. During playing, the step buttons, the slider and the field are disabled. While a turn loads, only the step buttons are.

### Verify

Run the checks of Phase 9 without the refusals. In the running client try each control and key above, at 1,280 by 720 and at 800 by 600, and with the console open and folded. Take a screenshot of the open panel.

### Commit

`Add the replay's slider, turn field and keys`

## Phase 12: Sight Lines on the Map

### Steps

1. `AgentWars.Godot/Terrain/SightLayer.cs`, an `IGroundLayer`, with `sight_line.gdshader`. Build the lines once for each turn, **merged into one mesh for each terrain column and pass** (white casing, then color). A turn can have over 100 lines, and one node for each would stutter. Each vertex carries its seat's color, its opacity along the line, and its share of the line's length.
2. `RouteLine.Build` and the vertex arrays run on the worker that reads the frame, from the map's `DrawnGround`, which never changes after it is made. Put that code in `AgentWars.Presentation/Replay/SightMesh.cs` with a test. The main thread only makes the meshes from the arrays. A relief change while a turn plays (`Refresh`) makes them again on a worker, and the lines of that turn stay off until they are ready.
3. Progress and fade are two shader values that apply to every line, so each frame sets two numbers on each material. `sight_line.gdshader` compares the share with the progress and multiplies the opacity.
4. Start and end each line one coin radius away from the hex centers, like `insetBeamSegment`: a line shorter than two such insets is cut by a quarter of its length at each end, and one without length is left out. Lines are not drawn at a zoom where the map hides its units. Use the widths of `OrderLineLook` times the width scale. Lines go under the coins and the dice chips, as the order lines do.
5. Draw rings with one `MultiMesh` for each column: flat squares whose shader draws a circle line that grows and fades. Give meshes and `MultiMesh` nodes their own `CustomAabb`.
6. `MatchMap.ShowMoment` passes `SightMs` to the layer, and `EndPlayback` clears it. `TurnAnimation` hands over the frame's `SightLines`. In a live match there are none, so nothing changes there.
7. Where a line is hard to see on the lit terrain, change its width or casing, and list the difference and its reason in the document. Colors and timing stay.

### Verify

Run the build, the guardrail tests, the import and the load check. Play `fog-on` from turn 10. The animations into turns 11 and 12 have 62 and 104 lines. Play them at the wide, middle and close view, and watch the stage. Take screenshots during it through the MCP server. If your run has no server, say that nobody has looked at the stage yet. Check a line across the 180° meridian on the global map. Play a live match's turn too, and check that it looks as before.

### Commit

`Draw a recording's sight lines`

## Phase 13: The Result of a Finished Match

### Steps

1. `AgentWars.Godot/Replay/ReplayResultPanel.cs`: a panel 12 px from the map's left edge and 12 px under the top bar, with the heading "Match over", the winner's numbered seat flag and the sentence of `EndDialogs.MatchOver`. Give that method the human seat as its viewer when the recording has one, which makes the sentence "You placed {ordinal} of {n}." It sits where the minimap is, so hide the minimap while it shows, and bring it back as it was, collapsed or not. It has no button and no backdrop, and passes the wheel and drags outside its frame to the map. Move the row with the flag and the sentence out of `MatchOverDialog` into a small shared control.
2. It shows while the shown step is the last one and the last view has a `Result`. Put that rule in `ReplayPanelModel` with tests: hidden on every other step and during a preview of one. Shown at opening, after stepping, jumping or Fast forward to the last turn, during a preview of it, and from the moment its animation starts.
3. Never call `MatchChrome.Ends.Show` in a replay.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/finished.agentwars screenshot=$SCRATCH/finished.png
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/no-winner.agentwars screenshot=$SCRATCH/tie.png
```

Step back from the last turn and forward again, and play into it from the turn before. Use the replay panel and pan the map while the result shows. End a live match once if a short one is at hand, or check that `MatchOverDialog` still builds the same content.

### Commit

`Show who won at the end of a recording`

## Phase 14: Whole Recordings, Frame Times and Documents

### The Real Recordings

When your prompt gives the two paths, set the variables as **Private Data** says, run `WholeRecordingTests` and report the result. Then play both copies in the client from the first turn to the last. Watch the output for errors. Report only turn numbers and what you saw on the map, not nicknames.

Compare the screen with the Electron build side by side when this machine already has a build of v3.10.3 that can be started without the user's settings. Otherwise compare with its code and style sheets, and say so.

### Frame Times

Let `measure=` work with `recording=`: the recording opens on turn 1, or on `recording-turn`, and plays by itself while the three views are measured. `MeasuredMatch` shows the pattern. When the last turn is reached, it starts again from the first measured turn, so every view is measured while turns play. The JSON gets `recording: true` and no path. Measure `fog-on` from turn 10 on and compare with a watched match on the global map. No frame should take over 100 ms, the limit that `tools.measure_busy_map` uses. Note the numbers and the machine where **Measured Frame Times** in `doc/architecture-v1.md` keeps the others.

### Documents

| Document | Change |
|---|---|
| `doc/ux/replay-panel.md` (new) | The fixed heading set of `doc/ux-specification.md`. Copy what holds from the reference's document and describe the rest. **Known Deviations** lists, with reasons: no battles beat by beat, dialogs, messages, charts or View as; the result as a small panel without the standings; "Close recording"; the slider's tip; what Escape and P return to; no reduced-motion form, if the port still has none; and every change made for the lit map |
| `doc/ux-specification.md` | The routing table links the new document. The Escape order and the list of overlays match what was built |
| `doc/ux/modes-and-transitions.md` | Replay as a mode with its transitions, and the lines that say it isn't built |
| `doc/ux/input-map.md` | P and Escape in a replay, and the keys of the slider and the turn field |
| `doc/ux/new-game-dialog.md`, `doc/ux/top-bar.md` | The button, and the top bar in a replay |
| `doc/ux/resolution-playback.md` | The sight line stage in a replay. Its deviation about sight lines now names live matches only. The order of the stages was corrected with the timeline |
| `doc/ux/notifications-and-feedback.md`, `doc/ux/console.md`, `doc/ux/console-command-bar.md` | The refusal sentences, the failed turn's toast, and the disabled controls. Change them only where they are wrong now |
| `doc/architecture-v1.md` | `AgentWars.Core/Recordings`, what it reads and never reads, `Presentation/Replay`, `ReplayScreen`, and the sentence that says G4.5 **will** use a separate reader |
| `doc/README.md` | The new document, and the **Growing the Suite** table if it names the replay panel |
| `doc/devleopment-plan-godot-v2.md` | Only the G4.5 parts: done, and how |
| `AGENTS.md`, `README.md` | The status lines, the launch options, the exporter and how to run the checks with the user's recordings |
| `doc/agent-effectiveness.md` | The G4.5 table |

Check `THIRD-PARTY-NOTICES.md`. Nothing new ships, so it should need no change.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recordings|FullyQualifiedName~RecordedReplay|FullyQualifiedName~WholeRecordingTests"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Replay|FullyQualifiedName~Playback|FullyQualifiedName~MapLaunchOptionsTests"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
& $env:GODOT_PATH --path AgentWars.Godot -- recording=$SCRATCH/samples/fog-on.agentwars recording-turn=10 measure=$SCRATCH/replay.json
git status --short
git diff --stat
```

The last two commands must show no recording, no sample and no change in `AgentWars.Host`. Search the diff for the names of the user's folders, which must not be there.

### Commit

Two commits: `Measure a playing recording`, then `Describe the replay of Electron recordings`

## Done When

- Both recorded matches play from the first turn to the last, and on every turn the units, territory, damage and fortifications match the file. The committed extract proves it on every pull request, and the local check proves it on the real files.
- A finished recording shows who won, on its last turn only.
- Each kind of bad file gives its one sentence. No file is changed, and nothing is left beside it.
- The committed extract holds no text and no name, and both the exporter and a test refuse one that does.
- Live matches look and save as before, and play as before except that missiles fly with the air strikes and the ranged stages follow Electron.
