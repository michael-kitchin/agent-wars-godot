# Execution Plan: Saving, Loading, the Recorder and Sight Cues

This plan implements Milestone G3.8, in the current milestone plan, on the branch `feature/vG3.8-save-load`. It gives the host its whole save format, lets a match be loaded and rejoined, records every turn and every beat, and adds the Sight cues match option.

The decisions are in `.spec/completed/2026-12/2026-12-17-feature-vg3-8-save-load-decisions.md`. Its **User** rows bind you. When this plan and a User row disagree, the User row wins.

## Before You Start

### Rules for Every Phase

- Check `git branch --show-current` first. Stop and report when it isn't `feature/vG3.8-save-load`.
- Follow `AGENTS.md` and every file in `.cursor/rules/`. The ones most often missed:
  - Every type and member gets an orienting comment in the house form: Purpose, When to use, Expected outcome, Exceptions (rule 04).
  - At most 6 parameters (rule 10). Aim for 600 lines in a file, and never pass 1,000 (rule 09).
  - No type named Utils, Manager, Helper or Service (rule 14). No `GD.Print` outside the log sinks, and `AgentWars.Presentation` writes no log.
  - No phase number, run number or decision label in code, tests, documents or commit messages (rule 12).
  - Commit and push only when the stage that runs you allows it (rule 11). Never stage this plan. Never run `git stash`.
- `AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot.
- Use `CultureInfo.InvariantCulture`, `\n` and `StringComparison.Ordinal` for everything written to a file.
- Every seat is a peer. Never assume that seat 1 is the human seat.

### Privacy Rules

These apply to every phase, and breaking one blocks the work.

- No test calls a real model. No key is read, logged, saved or written into a test. Model-led behavior is tested only with `FakeModelCalls`, `ScriptedModelServer` or another server on this machine, with a made-up key.
- A loaded match names real model IDs, so a load is the easiest way to make a real call by mistake. Five rules stop it:
  - `RunnerOptions` keeps the environment reader that was passed to `Parse(args, environment)`, and the later read of the key at a load uses that reader. Only the program's own command line uses the real environment.
  - A test that loads a match passes its own reader, or a fake `IModelCalls`. When it gives a key, `ModelServiceAddress` is a loopback address.
  - A test that starts the program as a process removes `AGENT_WARS_OPENROUTER_KEY` from the child's environment.
  - A run by hand of the console with `--load` removes the variable from that shell first. A run by hand of the client with `load=` uses a file without models, or `models=` with a loopback address.
  - No test reads the real key store of this computer.
- Match files and recordings are private data. Use only files that your own test made. Never commit one, and never quote a prompt, reply or message from a real one.
- No prompt, reply, message or draw ever enters a log line, an exception message or a test fixture. Log only counts, seats, turns and kinds.
- A path that a player gave the **client** never enters a message, a log line or a launch problem, as for `recording=`. The console host may log paths, as it already does for `Match database:`. The shared load code (`MatchFile`, `MatchFileInspector`, `MatchFileCopy`, `MatchStorageException`, `SavedMatch`) serves both, so it never logs a path that it was given, and never puts one in an exception's text. The console runner logs its own path itself.
- Nothing may write to `../agent-wars-public`, `../agent-wars-godot` or `F:\Data`.
- Tests and runs write only to a new system temp folder or the scratchpad. Every host run passes `--matches` with such a folder.

### Read These

| Read | For |
|---|---|
| `doc/architecture-v1.md`, the storage, session and battle sections | State ownership, `MatchDatabase`, `TurnCycle` |
| `doc/multiplayer-v1.md` | Vacant seats, the host seat, "Nothing is saved or loaded yet" |
| `git -C ../agent-wars-public show v3.10.3:doc/save-files.md` | What a save holds, the refusals, automatic saves |
| `git -C ../agent-wars-public show v3.10.3:doc/match-recording.md` | Record names, steps, frames, visibility, full detail |
| `git -C ../agent-wars-public show v3.10.3:doc/ux/save-and-load.md` | Sentences that a player reads |
| `src/main/sightCues/*` with its tests, `src/shared/sightCueSettings.ts`, `src/shared/sightCuesFogRule.ts` and `src/renderer/gameplay/newGameSightCuesUi.ts` at `v3.10.3` | Sight cues |

### What Already Exists and Must Not Be Rebuilt

| Exists | Use it for |
|---|---|
| `MatchDatabase`, `MatchFile`, `MatchTables`, `ConfigGroups`, `MatchStateReader` in `AgentWars.Core/Storage` | All file work. Extend them |
| `StoredStateCoverageTests`, `StoredStates` and `StoredBattleStates` in `AgentWars.Core.Tests` | They fail when a state member isn't stored |
| `TurnRecords`, `StatisticsFeed`, `statistics_history`, `relations_history`, `turn_notes_history`, `commander_propaganda` | Turn-by-turn history. The recorder doesn't copy these growing tables |
| `BattleSession.RestoreIfConsistent(state)` | Dropping a stored battle that no longer fits |
| `AgreementEnforcement.Enforce` | Ending agreements that the options don't allow |
| `HostedMatch`'s constructor that takes a `MatchState` | Starting a session from a state |
| `SeatEdits.Apply`, `HumanDrafts`, `DiplomacyOptionChange`, `BattleOptionChange`, `RuleOptionChange` | Pure functions that apply a player's change to a state. Phase 3B applies each change to a second state with them |
| `AiOnlyBeat`, `QuietBeats`, `BattleRequests.AsObserver` | The whole path of a battle between two AI sides, observer included. A battle that a handover leaves without a human uses it |
| `SeatClaims.EveryHumanSeatWasClaimed` | It makes a session wait for every human seat. Phase 5B limits it to active seats |
| `TurnResult.Playbacks`, `TurnResult.FullPlayback`, and the `BeatStep` that `BattleRunner.ResolveBeat` returns | What replay needs of a turn and of a beat |
| `IModelCalls`, `IConsultWatcher`, `ApiKey.Redact`, `ConsultTelemetry` | Watching model calls |
| `IRandomSources`, `RandomSequence`, `RandomDraw`, `RandomDrawLog` | Draws. Keep the order of `Open` and `NextDouble` unchanged |
| `SightBeam`, `SightLines`, `PlaybackExtras`, `MatchMap.PrepareSights` | Drawing sight lines. The replay already uses them |
| `FailureTexts` in `AgentWars.Presentation/Diagnostics` | Sentences for a failed start |

### Working Beside the Battle Screen

A second session builds the battle screen (Milestone G5.1 of the same plan) at the same time. Its first two commits are on `feature/vG5.1-battle-rendering`, and its reviews may still adjust them:

| Its change | What you do |
|---|---|
| `BattleNotice` in `AgentWars.Core/Views/BattleView.cs` gets an optional `EndReason` and an optional `Winner` | Nothing. Don't edit this file |
| A new record `ResolvedBeat` in `AgentWars.Host/Sessions/Battles` (battle, beat, playback, end reason, winner) | **Never create or use it** |
| `BattleRunner.LastBeat` has that type. `ResolveBeat` still returns the same `BeatStep` | Don't edit or read `LastBeat`. Don't edit `ResolveBeat`. Use the `BeatStep` it returns, and read the battle's id and beat number from the state **before** the call |
| `SessionBroadcast.SendEnd(Battle)` changes | Edit only `SendPlaybacks` in this file |
| A new `BattleArrived` in `ClientUpdate.cs`, where one misplaced comment also moves. `UpdatePairing.Accept` passes battle updates on | Add only a `Sights` member to `ViewArrived` and `MatchFinished`, and edit only the `TurnPlayed`, view and end paths of `UpdatePairing` |
| `SeatClient` gets `ChooseBattleAsync`, `ReadyBeatAsync` and `ExitBattleAsync` | Edit only `ChangeOptionsAsync` |

Its client draws only battles between AI sides, watched by an observer. It accepts each offer by itself, and it sends `beatReady` from the Ready button or the auto-start checkbox.

- No phase waits for that commit. This plan's code compiles and works with and without it.
- Don't change `BattleViews`, `BattleUpdate` or `BattleWatch`. What a handover changes for the battle screen is under **What a Handover Means for the Battle Screen**.
- Keep every change to a file named in **Files the Battle Screen Work Could Also Touch** as small as this plan says. Don't reformat, reorder or move code there.

### Files Near Their Size Limit

| File | Lines now | What to do |
|---|---|---|
| `AgentWars.Host/Sessions/AiConsultations.cs` | 617 | Add at most one small method |
| `AgentWars.Godot/Play/MatchChrome.cs`, `BuildHost.cs` | 595, 600 | No change |
| `AgentWars.Host/Sessions/Battles/BattleRunner.cs` | 586 | Four small new members only, at the end of the class |
| `AgentWars.Godot/Play/GameClient.cs`, `PlayedMatch.cs` | 560, 559 | At most 35 new lines each. New code goes into new files |
| `AgentWars.Host/Sessions/HostedMatch.cs` | 549 | At most 30 new lines |
| `AgentWars.Core/Storage/StoredText.cs` | 543 | Only new enum names |
| `AgentWars.Core.Tests/Support/StoredStates.cs` | 496 | New samples go into a new file beside it |
| `HostSession.cs`, `MatchDatabase.cs`, `RunnerOptions.cs` | 432, 429, 417 | New types hold the new work |

### Commands

Verify each phase with the targeted filters it names, and nothing wider. Don't run a baseline, the whole solution's tests, the `TwoProcess` tests (Phase 1 names the one exception) or a smoke test. A later stage runs every suite.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~X"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~X&Category!=TwoProcess"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~X"
dotnet test AgentWars.Guardrails.Tests
# Only for phases that change AgentWars.Godot, after the build:
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
python tools/check_scene.py
```

- Every phase ends with a `dotnet build` without warnings, its own filters, and `AgentWars.Guardrails.Tests` when it added a type.
- To join filters, put brackets around them: `(FullyQualifiedName~A|FullyQualifiedName~B)&Category!=TwoProcess`. The **Verify** lines below give only the names.
- Confirm that a build succeeded, and that a filter found tests, before you trust a result.
- If the copy of `AgentWars.Host.Tests.exe` fails with MSB3021, build and test that project with `-p:OutDir=<repository root>/AgentWars.Host.Tests/bin/alt/`.
- Stop only processes that you started, by id.
- Tests wait for a condition, and never for a fixed time. They use no fixed port, no test order and no leftover file, and work on Windows and Linux.

## Design

### The Match File

One SQLite file holds a match. `MatchFileSettings.FormatVersion` rises by one **from whatever `main` holds when this branch merges** (7 today, so 8), once for the whole branch. A file of any other version is refused and never upgraded.

The stored state gains:

| Member | Holds | Table |
|---|---|---|
| `MatchSeat.Code` (exists) | The side code, read back instead of recomputed | `seats.side_code TEXT NOT NULL` |
| `MatchSeat.Commander`: `SeatCommander(string? ModelId, string? Effort, ProviderSort Sort)?` | The model settings, without a key | `seats.model_id`, `reasoning_effort`, `provider_sort` (exist, unused) |
| `MatchSeat.Tally`: `CommanderTally(double CostUsd, int Consultations, TimeSpan ThinkTime)` | What the commander has used | `seats.cost_usd`, `consultation_count`, `think_time_ms` (exist, unused) |
| `MatchSeat.BattleNotes`: `ImmutableArray<BattleBeatNote>` | The beat notes of the open battle | `turn_notes_history`, tactical scope |
| `MatchSeat.FormerPlayer`: `FormerPlayer(string? Nickname)?` | That a person held this AI seat before, and their nickname | New columns `seats.was_human INTEGER NOT NULL DEFAULT 0` and `seats.former_nickname TEXT` |
| `MatchState.ChosenBattles`: `ImmutableArray<HexCell>` | The battles that were chosen and not yet fought, in order | A new config group |
| `MatchSettings.SightCues`, `MatchState.SightCueMemory` | The option, and the units each seat saw last turn | Config groups `sight_cues`, `sight_cue_seen_units` |
| `Battle.DestroyedParents`, `CommanderMemory.BattleBeats`, `CommanderMemory.BattleLosses`, `SideMessage.Battle`, `SideMessage.Beat` (all exist) | What `StoredStateCoverageTests.CannotVary` lists as not stored | As Phase 2 says |

Some of these live outside `MatchState` while a match runs: the settings in `CommanderRoster`, the tally in `CommanderStatusBoard`, the notes in `BattleConsultations` and the chosen battles in `BattleRunner`. A new `SessionKeeper` copies them into the state just before it's written. That doesn't change the live state. `FormerPlayer` is never sent to a client.

### What a Load Brings Back

A load restarts the turn or the beat it finds, and brings back what the players had already changed in that turn. The reference does the same.

| Comes back | Is lost |
|---|---|
| Standing orders, build queues, hires, dismissals and cargo edits that the host accepted this turn | Moves and attacks that a human drafted or committed. The player gives them and presses Ready again |
| Unsent messages and their cancellation, the options, the rules, and the commanders' names, doctrines, models and efforts, as changed this turn | Everything the AI sides did this turn. Their talks and consultations start again |
| An open battle at its stored beat, with its notes, its slot edits and the battles that wait after it | Plans already given for that beat. Every model-led party is asked again |

- A battle that doesn't fit is dropped by `RestoreIfConsistent`, and the next chosen battle starts.
- `BattleRunner.LastBeat` starts empty, so the first battle update after a load has no playback.
- The first turn after a load has no "lost last turn" figures, because the file holds none. `doc/match-statistics.md` already says so.

**The live state can't be written in the middle of a turn.** When the AI sides start to plan, `HostedMatch` already clears their new contacts and sets their last attack mix, and talks and finished plans change it further. A file with half of that would give the AI sides a different turn. So `SessionKeeper` holds a second state, the **planning base**:

- It's the state from just before the turn's consultations start.
- Each change of a human seat or of the host that the live match accepts is applied to the base too, by the same pure function. When the base refuses it, which can happen when an AI plan made room for it, the base stays as it was, and one Debug line gives the kind of change.
- Every write during planning writes the base, and never the live state. So the results of AI plans reach the file only with the resolved turn.
- While a battle is open there is no base, and the live state is written, as today. When the turn's consultations start after a battle, the base is taken again.

### The Console's Turn Limit

`--turns` ends the console's run and not the match. The clients still get their result at the limit, as today, but the last thing written is the open state of the next turn, with any battle that had started. A later `--load` plays on from there. Only a match that its own victory rule ended is stored as finished.

### A Seat That Changes Hands

The host can turn a human seat into an AI seat while it loads, or on request while the loaded match waits for its players. A later load can turn it back.

| | Human to AI | Back to human, only at a load |
|---|---|---|
| Who may be named | An active human seat | An active AI seat with a `FormerPlayer` |
| Side code, units, orders, builds, credits, tally, sent messages, agreement records | Stay | Stay |
| Nickname | Cleared, so the side shows its home's name. Kept in `FormerPlayer` | Restored from `FormerPlayer`, which becomes null |
| Doctrine | Balanced | None |
| Commander | Scripted, until the host picks a model | `Commander` is cleared |
| Unsent drafts | Cleared | None exist |
| Commander memory | Stays as it is. It's empty when no AI led the seat before | Stays, except that its callbacks, spared sides, planned attacks and battle notes are cleared, so that no AI promise holds a person's fire |

Agreements of a seat that goes back to a person stay in the records and bind nobody on that side. `doc/multiplayer-v1.md` already decides this for the stand-in commander.

### A Seat That Changes Hands in a Battle

The AI fights on. The parties of the open battle are worked out again from the new kinds, and the battle then follows the existing rules for its new shape. **No beat rule changes, and no new way to play a beat is added.**

| Before | After | What then applies |
|---|---|---|
| Human against AI | Two AI sides, `TwoParty` | The path of a battle between AI sides: both drafts are cleaned and swept, and it ends by elimination, three quiet beats, both leaving, or the beat limit |
| Human against Neutral | AI against Neutral, `TwoParty` with the seat as lead | The same path. Neutral holds its cells and fires through the sweep, because `BattleBeat` already plays it that way |
| Two humans, one handed over | `WithHuman`, and the other human leads | The rules of a human against an AI side |
| Two humans, both handed over | `TwoParty`, the lower seat leads | As in the first row |
| Two AI sides, one goes back to a person | `WithHuman`, and that person leads | The rules of a human against an AI side |
| Human against AI, and the AI goes back to a person | `TwoParty`, two humans | The rules of two humans |
| AI against Neutral, and the AI goes back to a person | `WithHuman` | The rules of a human against Neutral |

- `BattleParties.For` stays as it is, because it also decides which battles may **start**, and an AI side still never starts one against Neutral.
- A changed shape sets `QuietBeatStreak` to 0 for `TwoParty` and null for `WithHuman`, and clears `LastBeatActivity`, because the lead can change. `EndReason` is null in an open battle.
- The callback stash follows the kinds. A new AI party gets an entry with its present callbacks, which are then cleared. A party that goes back to a person loses its entry.
- The sub-units, the beat number, the battle's id, the transports and the destroyed list stay. The dice of a beat come from the seed, the turn, the beat and the unit layout, so a handover draws no number itself.
- The beat limit counts all beats of the battle, from its start. A battle that is already past the match's limit when the AI takes over ends after one more beat.
- A scripted AI party commits empty orders, so it doesn't march, and the sweep fires for it. Two scripted parties out of range end the battle after three quiet beats. A model-led party isn't asked about a battle against Neutral, because `BattleConsults` gives `NeutralParty` for it.

**How its beats advance:**

- With an observer, each beat waits for the observer's `beatReady`, the same request as for every battle between AI sides. `BattleRequests.AsObserver` must also accept a battle whose other party is Neutral.
- In the console without an observer, the beats play by themselves, as today.
- While another human seat still plays, nobody may observe, so nobody could ever ready the beat, and the match would hang. Then the beats play by themselves, once every human seat was claimed. No match without a handover can reach this case, because battles between AI sides are offered only when no human plays.

A battle that was chosen and hasn't started when its human side is handed over starts as a battle between two AI sides. Against Neutral it can't start, and the next one in the queue does.

### What a Handover Means for the Battle Screen

| What | Change |
|---|---|
| Message types (`BattleUpdate`, `BattleOfferUpdate`, `beatReady`, `beatUnready`, `exitBattle`) | None |
| Battle types (`Battle`, `BattleParties`, `BattleView`, `BattleNotice`, `BeatPlayback`, `BattleShape`, `BattleEndReason`) | No member changes |
| Values of `BattleView.Shape`, `Lead`, `Opposing` and `QuietBeatStreak` | Can change between two views of one battle id, after a handover while the match waits. Until now they were fixed for a battle |
| `BattleView.Opposing` | Can be Neutral in a `TwoParty` battle that an observer watches |
| The first `BattleView` after a load | Its `Beat` can be above 1, it comes without a playback, and no offer comes before it |
| Observer controls | The same three requests, which now also work in a battle of an AI side against Neutral |

### Steps, Frames and Events

The recorder fills one append-only table, `match_records`, which `MatchTables.Replace` never clears:

```sql
CREATE TABLE IF NOT EXISTS match_records (
  sequence INTEGER PRIMARY KEY AUTOINCREMENT,
  step_key TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('frame', 'event')),
  record_type TEXT NOT NULL,
  record_version INTEGER NOT NULL,
  scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
  turn_number INTEGER NOT NULL,
  battle_id TEXT NOT NULL DEFAULT '',
  beat_number INTEGER NOT NULL DEFAULT 0,
  seat_id TEXT,
  payload BLOB NOT NULL
)
```

- The step key is `s{turn}`, or `s{turn}-b{battle}-t{beat}` inside a battle, as in the reference.
- An **event** carries the key of the step in which it happened. A **frame** carries the key of the state that it shows. So resolving turn 4 writes events at `s4` and a frame at `s5`.
- When the resolved turn starts a battle at once, the frame shows the battle and its key is the battle's, such as `s5-b…-t1`. The frame `s5` then comes with the step that ends the last battle.
- A frame shows the opening of its turn. What a player changes later in that turn is in the state tables at once, and in the next frame.
- `seat_id` names the only seat that may see the row. Null means that the row holds facts of every side and is only for an all-sides observer. Nothing in this milestone sends a row to a client.
- The payload is compressed JSON.

### A Queue That Never Drops a Turn

`MatchDatabase.Store(state)` keeps only the newest waiting state, so it can skip a turn. That stays right for changes inside a turn. Whole steps use a second way in:

- `IMatchStore.Append(MatchStep step)` puts the step at the end of a list and wakes the writer. A waiting step leaves the list only through its own successful write. Nothing replaces it.
- The writer takes steps in order. Each step is **one transaction**: replace the state tables, insert the events, insert the frame. The step leaves the list only after the commit.
- A failed write leaves the step at the head. The next wake, flush, copy or close tries it again. Later steps wait behind it.
- `Append` discards an older state waiting in `Store`, because the step is newer. A state stored after the step is written after it.

### Who Leads the AI Sides After a Load

The stored settings count when there is a key. In the console the key comes from `AGENT_WARS_OPENROUTER_KEY`, and stored models play at once. In the client it's the remembered key, and **planning is off after a load until the player presses Start**, as in the reference. Until then the AI sides with a model follow their standing orders, also inside a battle, and no model call is made. `--ai-models scripted` says scripted for every AI seat, and a list names each seat. The host logs one line for each AI seat at load:

```text
seat2 will be led by the model openai/gpt-4o, as the match file says
seat3 will be led by a scripted commander, as --ai-models says
seat4 will be led by a scripted commander: the file names the model openai/gpt-4o, but AGENT_WARS_OPENROUTER_KEY holds no key
seat5 will be led by a scripted commander
seat5 was played by a person before. --human-seats 5 gives it back
```

A key that is set but can't be used, such as one with a space in it, counts as no key for a stored model. The line then says `holds no usable key`, and no line ever quotes it.

## Phase 1: Find and Fix the Two Failing Tests

Two host tests fail now and then when every suite runs at once: `ExitCodeTests.PlayedMatchExitsWithZero` (in `AgentWars.Host.Tests/Transports`) and `BattleTurnScenarioTests.AnOrderForAUnitThatNoLongerExistsIsDroppedQuietly`. **Find the cause before raising any limit.** Two earlier time-outs in this test project were real races.

What is known:

- The played match takes about five seconds by hand, and the test allows 60 seconds. So plain slowness is an unlikely cause.
- The battle test calls `harness.Match.Adopt(...)` from the **test's** thread after the battle ends. At that moment the session loop restarts the AI seat's consultation and may adopt its plan, so either write can undo the other.
- `SessionTestHarness` allows 30 seconds for a test, and one minute for the session to stop. A failure near 60 seconds could be a session that doesn't stop. `SessionClosing.CloseAsync` waits for the clients, then for `AiConsultations.WhenAllAsync` and `BattleConsultations.WhenAllAsync`.

Steps:

1. Build once. Then run each of the two tests 30 times in a row with `--no-build`, while another shell runs `AgentWars.Core.Tests` in a loop as load. `PlayedMatchExitsWithZero` is in the `TwoProcess` category, and running this one test by name is allowed in this phase. Stop the load by its process id.
2. When a test fails, find where each side waits. Add temporary `GameLog.Debug` lines with the turn, the seats' phases, `_held`, `_consultationsWait`, `Battles.Busy` and each step of `SessionClosing.CloseAsync`. For the started program, keep its output and print it when the test fails. Remove the temporary lines at the end.
3. Fix the cause in the product when it's there. Write a test that fails without the fix and doesn't depend on load, for example with a commander or transport that a `TaskCompletionSource` holds.
4. In the battle test, stop changing the state while the loop may work. After the battle, wait for a view that shows seat 2 (the AI) as `SeatPhase.Ready`, and only then call `Adopt`. The loop then only reads its queue. It's the only test that calls `Match.Adopt`, so check that no other test changes the state from its own thread some other way.
5. Raise a limit only when the log proves that the test was working the whole time, and write that reason in the comment.
6. When neither test fails in its 30 runs, still make the fix in step 4, make `PlayedMatchExitsWithZero` report the program's output on a time-out, leave the limits alone, and say in your report that the cause wasn't reproduced.

Verify: `BattleTurnScenarioTests`, the new test, and each of the two tests 30 times under load.

Done when: both tests pass 30 of 30 runs under load, and the report names the cause or says that it wasn't found.

## Phase 2: Store Everything a Load Needs

Core only. Work in `AgentWars.Core/State`, `AgentWars.Core/Storage` and `AgentWars.Core.Tests`.

1. Raise `MatchFileSettings.FormatVersion` by one. Search the tests and `doc/` for the old number.
2. Add `SeatCommander` and `CommanderTally` (with a static `Empty`) in `AgentWars.Core/State`, `FormerPlayer`, and the members `Commander`, `Tally`, `BattleNotes` and `FormerPlayer` on `MatchSeat`. None of them has a place for a key. Think time is stored in whole milliseconds, rounded down.
3. Add `MatchState.ChosenBattles`, empty by default.
4. `SeatsTable`: add `side_code`, write and read the new columns, and take the code from the file. Add `SideCode.TryParse(string)`. A missing, bad or repeated code throws `MatchStorageException`. Delete the recomputation through `SideCode.ForSeats` in the reader. A `FormerPlayer` on a seat that isn't an AI seat is also a `MatchStorageException`.
   `SideCodeText.Names` in `AgentWars.Presentation/Messages` works the codes out from the kinds too, and would name the wrong side after a handover. Make it take each seat's stored `SideCode`, and pass `seat.Code` in `ChatSides`, `MatchMessages` and `ChartTimelines`. Opening a new match and reading a recording keep `ForSeats`.
5. `SideMessagesTable`: write and read `scope`, `battle_id` and `beat_number` from `SideMessage.Battle` and `SideMessage.Beat`.
6. Commander memory inside battles. `AiMemoryStates.cs` in `AgentWars.Core.Tests/Support` already reads the reference's tables into these members, so follow its mapping:
   - `BattleLosses`: strategic rows of `turn_notes_history` with a battle id.
   - `BattleBeats`: the tactical rows of `commander_propaganda`. Its `Strategy` has no column there, so it goes into `strategy_text` of the tactical `turn_notes_history` row with the same seat, battle and beat (`turn_number` holds the beat there).
   - `BattleNotes`: the same tactical row, in a new nullable column `beat_note_json` that holds the whole `BattleBeatNote`. A seat, battle and beat therefore have **one** row, written from both lists together. A row without `beat_note_json` is no note, and a row without `strategy_text` gives a `Strategy` of null. Notes are read only for the battle that is open.
   - The existing strategic readers must now leave out rows with a battle id.
7. `Battle.DestroyedParents`: store the whole `MatchUnit` and the display name in the battle's JSON (`StoredBattle`, `BattleJson`), with its weather tags and tech tier.
8. Add a config group for `ChosenBattles`, as a JSON list of cells in order.
9. Remove the five entries from `StoredStateCoverageTests.CannotVary` that are stored now. Add samples with values that differ from the defaults, in a new file beside `StoredStates.cs`.

Tests:

- The coverage and round-trip tests pass with the five entries gone.
- A state whose seat has kind `Ai` and code `h2` comes back with code `h2`, and the next unit it makes is numbered with that code.
- A match with two messages, one from beat 3 of a battle and one strategic, comes back with both unchanged. The same holds for memory rows: the strategic readers return only the strategic ones.
- A beat with both a `BattleBeats` entry and a note, one with only an entry, one with only a note, and an entry whose strategy differs from the note's all come back unchanged. A `BattleId` holds hyphens, so one sample uses a real id.
- `SideCodeText`: with a seat of kind `Ai` and code `h2`, the text `h2` becomes that side's name, and `a1` still names the first AI side.
- A file with the old version number is refused.
- **No leak:** take a state whose seat 2 has a model ID, a cost and beat notes. Neither the JSON of `MatchViewProjection.For` for seat 1 nor that of `AllSidesView.For` holds the model ID, a note's text or a former nickname.

Verify: `Storage`, `SideCode`, `Views`, `UnitId` in Core, and `Messages`, `Reports`, `Chat` in Presentation, then `python tools/check_scene.py`.

Done when: no state that a running match needs is listed as "kept in memory only".

## Phase 3A: Keep the Session's Own Facts in the File

Host only. This phase fills the new members from the running session and moves every write into `SessionKeeper`. Phase 3B adds the planning base to the same class. Phase 3A is complete and committable without it: `Keep()` then writes the live state.

1. `CommanderStatusBoard`: make the `CommanderNews` parameter nullable, so a console match can have a board that nobody reads. Add `TallyOf(SeatId)` and `Seed(SeatId, CommanderTally)`. `Seed` sets the starting values and posts one status.
2. `CommanderRoster`: make an entry for **every** setup given, including one that cannot plan. Compute the first value of `AnyModel` from the entries that can plan, and no longer from the entry count. Add `SettingsOf(SeatId)`, which returns the wanted setup as a `SeatCommander`, without its key.
3. `ModelWiring`: also return the `CommanderSetup` of every model-led seat, and pass them on through `CommanderOptions`. `MatchRunner.CreateSession` gives the session a board without news. A model-led console match now has a real cost in its statistics, where it had 0. `SeatLeads.Lead` in `ModelWiring` gets a watcher on that board for each seat, because without one the cost stays 0.
4. `BattleConsultations`: add `NotesOf(SeatId)` and `Restore(BattleId, notes by seat)`. `BattleRunner`: add `Chosen`, the waiting hexes in order, and `Restore(ImmutableArray<HexCell>)`, which fills the queue and calls `StartNext` when no battle is open.
5. New `AgentWars.Host/Saving/SessionKeeper.cs`. It takes the match, the roster, the battle consultations and the store. `Keep()` builds the stored state from the live one and calls `Store`. Seats that the roster doesn't know keep what the state holds. Replace every `Store(...Match.State)` in `HostSession` (lines near 283 and 366) and `TurnCycle` (the four in `StartBattle`, `PlayBattle` twice and `Complete`) with it. Leave out of `SeatCommander` any model ID or effort that contains a key of this session, so that a key pasted into the wrong box never reaches the file. Log the seat and that a setting was left out, and nothing else.

6. `HostSession.HandleAsync` keeps writing after a request that touches a battle, as it does now, and also calls `Keep()` after a commander command that changed a commander's settings. A Ready and an Unready write nothing.
7. Don't write while a turn is held, that is, from a paused resolution until `TurnCycle.Complete`. `Complete` follows at once and writes the whole turn. Without this, a file could hold a resolved turn that the recorder never saw. Expose the held state as a property of `TurnCycle`. The write in `TurnCycle.PlayBattle` after `AnswerAiOnly(true)` lies in this window too, so remove it.
8. The run limit: in `TurnCycle.Complete`, write the resolved state first, and only then call `EndByHost` and `Battles.Abandon()`. After that the keeper writes nothing more, so the file keeps the open turn. The clients' messages don't change. Adjust `HostSessionLifecycleTests.SessionStoresTheOpeningAndEachResolvedTurn` and `MatchRunnerTests.FinishedLocalMatchLeavesOneFileThatReadsAsEnded`, which expect an ended file today.
9. When `HostSession` is made from a state with these members filled, seed the board and the roster, and restore the notes and the chosen battles. Do it before the first consultation starts.

Tests, with `SessionTestHarness`, `RecordingMatchStore` and `FakeModelCalls`:

- With two chosen battles and the first still being fought, the stored state names the second hex. A new session from that state fights it after the first one ends.
- After a beat, the stored state holds the beat note of each model-led party. A new session passes them to the next consultation.
- The stored tally equals the board's. A new session starts from it and adds to it.
- Changing a commander during the match changes the stored `SeatCommander` at the next write.
- While offers are open, and between the last answer and `Complete`, no state is stored.
- The same with a battle between AI sides that the console accepts by itself.
- A session with a run limit of 3 returns an ended match, and its last stored state is turn 4 in planning. One that ends by its victory rule stores an ended state.
- A model ID that contains the made-up key isn't stored.

Verify: `SessionKeeper`, `CommanderRoster`, `CommanderStatusBoard`, `HostSessionLifecycle`, `MatchRunner`, `Sessions.Battles` in Host.

Done when: every write of the session goes through `SessionKeeper`, and the tests above pass.

## Phase 3B: The Planning Base

Host only, in `SessionKeeper` and the request classes. The design's **What a Load Brings Back** says why.

1. `SessionKeeper` holds the planning base of the design:
   - `BeginPlanning()` takes the base from the live state. Call it just before every start of a whole turn's consultations: at the opening (`HostSession.RunAsync`, before `StartConsultations`), in `TurnCycle.StartConsultations` when it starts them, and in `TurnCycle.Resume` where it starts them after a battle. Put those starts into one method of `TurnCycle`, so that no path misses it. `StartBattle` only cancels consultations, and `Complete` reaches them through `StartConsultations`.
   - `Changed(kind, Func<MatchState, MatchState?>)` applies a change to the base, and null means refused. Call it after the live match accepted the change, from `SeatRequests.Edit` (with `SeatEdits.Apply`), `MessageRequests`, `OptionRequests`, `RuleRequests`, `BattleRequests.Offering` and the `CommanderDescribed` case of `CommanderEvents`. An AI plan's edits never go this way.
   - `Keep()` writes the base while there is one, and the live state otherwise. Resolving a turn and `StartBattle` drop the base **before** their next write, so the base of an old turn is never written.
2. `HostSession.HandleAsync` calls `Keep()` after every request that `Changed` accepted, besides the writes of Phase 3A.

Tests, with `SessionTestHarness`, `RecordingMatchStore` and `FakeModelCalls`:

- In a match whose AI plan is held by a `TaskCompletionSource`: a build, a hire, a message, an option and a commander's new name are each in the stored state after the request. The stored AI seat still has the new contacts and the attack mix of the turn's opening, also after its plan is adopted.
- A change that the base refuses leaves the base as it was, and the live match keeps it.
- A new session from that stored state consults every AI seat for the turn, and the human's build is there.

Verify: `SessionKeeper`, `HostSessionLifecycle` in Host.

## Phase 4: Inspect, Copy and Reopen a Match File

Core only, in `AgentWars.Core/Storage`.

1. Add the enum `MatchFileProblem`: `Missing`, `NotAMatchFile`, `OtherVersion`, `NoMatch`, `UnknownMap`, `InUse`, `Damaged`. Give `MatchStorageException` a nullable `Problem`. Add `MatchFileMessages.For(MatchFileProblem)` with one sentence each and **no path**:

   | Problem | Sentence |
   |---|---|
   | `Missing` | The match file was not found. |
   | `NotAMatchFile` | This file is not an Agent Wars match. |
   | `OtherVersion` | This match was saved by a different version of Agent Wars. This version cannot load it. |
   | `NoMatch` | This file has no match in it. |
   | `UnknownMap` | This match uses a map that is not installed. |
   | `InUse` | This match is already open in another window or program. |
   | `Damaged` | This match file is damaged and cannot be loaded. |

2. `MatchFileHeader(string MapId, int TurnNumber, bool IsFinished, ImmutableArray<MatchFileSeat> Seats)`, where a seat has its ID, kind, code, nickname, model ID, whether it's active and whether a person held it before. `MatchFileInspector.Inspect(path)` reads it without a map. `UnknownMap` here means an ID that `MapCatalog` doesn't list. A listed map whose packs aren't on this computer is found by the loader in Phase 5B, which throws the same problem. It reports the first check that fails: missing, in use, not a match file, other version, no match, unknown map. A file whose contents can't be read is `Damaged`. A full disk, a missing permission or a folder that can't be made isn't: it has a null `Problem`, and the callers show their general sentence. Share the checks with `MatchStateReader`, so there is one set.
3. `MatchFile.OpenWrite(path)` opens an existing file for writing and never creates one. It sets the same connection pragmas as `Create`, but **neither** `application_id` nor `user_version`, and checks both. It takes the exclusive lock at once with an empty exclusive transaction. A busy file is `InUse`.
4. `MatchDatabase.OpenAsync(path, map, ct)` returns the database and its `MatchState`, both read through the same connection.
5. `MatchFileCopy.PrepareAsync(path, matchesFolder, ct)` returns the path to open:
   - A file that lies **directly** in the matches folder is opened where it is. Compare full paths, ignoring case on Windows only. A file in a subfolder, such as an automatic save, counts as outside.
   - Any other file is copied. Copy it under a `.partial` name in the matches folder, together with its `-journal` file when there is one. Check the **copy**, then give it a new match file name and a new match ID. When a check fails, delete the copy.
   - Never open the original for writing, because SQLite would then undo an unfinished write inside it. Before copying, open the original read-only and read one row. A busy answer means `InUse`. With a journal beside it, a read-only connection can instead report that it needs to recover. That's the file of a program that stopped, and copying both files is right.
   - Never overwrite a file that exists.

Tests, each in its own temp folder:

- Each problem is reported for a file made to have it: a text file, a file with another version, a fresh file without a state, a truncated file, an unknown map ID, and a file held by an open `MatchDatabase`.
- Opening in place, storing turn 6 and closing: reading the file gives turn 6, and the match ID is the same.
- Loading from outside leaves the original's bytes the same (compare a SHA-256 hash). The copy has another match ID and the same state.
- A copy with a journal of an unfinished write gives the last committed state, and the original and its journal are unchanged. Make such a pair by copying both files while a second connection has a transaction open.
- No sentence of `MatchFileMessages` holds a path.
- A matches folder that can't be made (a file has its name) gives a null `Problem`. No exception text or log line of this phase holds the path that was given: use a file name with a marker and search for it.

Verify: `Storage` in Core.

## Phase 5A: Hand Over a Seat in the State

Pure functions in Core only. The items keep their numbers, because Phase 5B continues them.

1. `SeatHandover` in `AgentWars.Core/Seats`, with `ToAi(MatchState, SeatId)` and `ToHuman(MatchState, SeatId)`. They do what the table **A Seat That Changes Hands** says. A seat that may not be named throws `ArgumentException`. Both finish with `BattleHandover.Apply(MatchState)`, in `AgentWars.Core/Battles`:
   - It works out the parties of the open battle again, as the table **A Seat That Changes Hands in a Battle** says: `BattleParties.For` first, and for an AI seat against Neutral `TwoParty` with the seat as lead. It sets the streak, the activity and the callback stash.
   - It returns the same state object when no battle is open or the parties stay as they were. It ends no battle and draws no number.
   - Don't change `BattleParties.For`, `BattleBeat`, `AiOnlyBeat`, `BattleEnd`, `BattleConsults` or `BattleJson`.
2. `LoadedStates.Prepare(GameMap, MatchState, ImmutableArray<SeatId> aiSeats, ImmutableArray<SeatId> humanSeats)`, also pure. A finished match is returned unchanged, and naming a seat for it is refused. A seat in both lists is refused. Otherwise it runs `RestoreIfConsistent`, changes the named seats, clears the battle notes when no battle is left, then runs `AgreementEnforcement.Enforce` with the `OptionsChanged` cause.
## Phase 5B: Start a Session From a Match File

Host, in the folder `AgentWars.Host/Saving`. It uses Phases 3A, 4 and 5A.

3. `SavedMatch.OpenAsync(MatchLoadRequest, CancellationToken)`. `MatchLoadRequest` holds the path, the matches folder, the seats for the AI, the seats for people, and a function that loads a map by its ID. The method joins Phase 4's steps: prepare the copy, inspect, load the map that the header names, open, `LoadedStates.Prepare`. It returns an `OpenedMatch` with the map, the database, the prepared state and the header. It disposes the database on a failure.
4. Add `SessionOptions.IsLoaded`. The seat list is `SeatList.Create(kinds of the state's seats in seat order)`, which names its seats `Player N` as today. Nicknames stay in the state, so `SeatList` gets no new member here. The host seat is the first active human seat. The turn limit of a run counts from the loaded turn: `--turns 5` on a match at turn 8 plays turns 8 to 12.
5. A **finished** match: `HostSession.RunAsync` writes nothing and starts no consultation. It reads its queue until one client has claimed a seat or asked to observe. It sends that client its view, history and `MatchEnded`, and returns the state. Any request that would change the match is refused.
6. `LocalMatch.LoadAsync(LocalMatchLoad, CancellationToken)`. `LocalMatchLoad` holds the `OpenedMatch`, a function that gives a seat's key or null, the model shelf and `AutoStartAi`, which a client load sets to false. Share the code after the state is known with `StartAsync`. More than one **active** human seat is refused. A finished match is never refused for its seats. Add `LocalMatch.HumanSeat`, the first active human seat (in a finished match, the first human seat) or null, because it isn't always seat 1.
7. Seats wait as they do in a new match: the turn doesn't resolve until every human seat was claimed once. `SeatClaims.EveryHumanSeatWasClaimed` counts only **active** human seats from now on, because a knocked-out player who doesn't come back must not block a loaded match. Nothing changes in a new match, where no seat can be out before the first turn.
8. Three small host changes let a battle go on after a handover:
   - `TurnCycle.PlayBattle`: a battle of AI parties only also plays without `ObserverReady` while `AnyHumanPlays()` and every human seat was claimed. Leave the rest of the condition as it is.
   - `BattleRequests.AsObserver`: accept a `TwoParty` battle whose lead is an AI seat and whose other party is an AI seat or Neutral.
   - `BattleConsultations.Wants`: false for a battle whose other party is Neutral, so no model is asked.
9. A model must not be asked in a battle either while planning is off. Today `BattleConsultations` ignores the planning switch, so a client that loads a file with an open battle would call the stored model at once:
   - `Wants` is also false while `roster.PlanningOn` is false. The AI party then commits empty orders and the sweep fires for it. The reference asks its tactical commanders only while its Run button is on, too.
   - When planning is started during a battle, take back the beat plan of each model-led party that **wasn't asked** for this beat, so that it's asked now. A party that was asked keeps its plan, because it isn't asked twice and the beat would wait forever.

Tests of Phase 5A, in Core, written with its code:

- Handing over a seat keeps its code and units, shows no nickname, and stores the former one. Handing it back restores the nickname and the kind, and clears the doctrine, the commander and the spared sides. A seat that was never human is refused, and so are a knocked-out one and one in both lists.
- `BattleHandover`, one case for each row of the table, with the lead, the shape, the streak and the stash. Each result round-trips through the file and passes `RestoreIfConsistent`. A state without a changed party is the same object.
- A beat after a handover, in Core: an AI side against Neutral, and two AI sides. Resolved twice from the same state, each gives the same result.
- `LoadedStates.Prepare`: a finished match is unchanged, a seat in both lists is refused, an agreement kind that is switched off in the stored options is ended.

Verify 5A: `SeatHandover`, `Battles`, `LoadedStates` in Core. Done when they pass and `dotnet build` is clean.

Tests of Phase 5B:

- Play a few turns with a real `MatchDatabase`, cancel, load, play on: the turn number continues, and the file holds the later turn.
- The same for a file with an open battle: the battle goes on at its beat.
- A loaded match with two human seats doesn't resolve while one is unclaimed, and does after the claim.
- A battle of a human against an AI side, and one against Neutral, loaded with the seat handed over, go on at their beat and end, and the turn then resolves. Do each with an observer who readies the beats, in the console without one, and with a second human seat that still plays.
- In that last case no beat is played before the second human has claimed the seat.
- A seat handed back in the middle of a battle gets the battle's view and readies its beat.
- The existing battle tests and the parity tests pass **without a change to them**, so a match without a handover keeps its draws.
- A loaded match with a knocked-out human seat that nobody claims plays on.
- The builds and messages of the unresolved turn are there after a load, and the human has to press Ready again.
- A match that its run limit stopped loads and plays on, and one that its victory rule ended loads as finished.
- An agreement kind that is switched off in the stored options is ended by the load.
- A finished match sends its result, and the file's bytes stay the same.
- A loaded model-led seat calls `FakeModelCalls`. The same load without a key plays scripted and keeps the stored `SeatCommander`.

Verify 5B: `Saving`, `LocalMatch`, `HostSessionLifecycle`, `SeatClaims`, `Sessions.Battles` in Host.

## Phase 6: Load in the Console

1. `local` and `host` take `--load <file>`:
   - Allowed beside it: `--turns`, `--data`, `--matches`, `--port` (host), `--log-level`, `--ai-models`, `--ai-efforts`, `--ai-sorts`, `--consult`, and the new `--ai-seats <numbers>` and `--human-seats <numbers>`.
   - Refused with the usage line and exit code 2, because the file already holds them: `--seats`, `--map`, `--seed`, `--ai-doctrines` and every message, agreement and battle option. Name the option in the sentence.
   - `--ai-seats 2,3` hands those human seats to the AI. `--human-seats 2` gives a seat back that a person held before. A seat that neither option names stays what the file says. Without `--load` both are refused. Put this parsing in a new `LoadOptions.cs`, as `BattleOptions` does.
2. The number of AI seats is known only after the file is inspected, so a list in `--ai-models` is counted then, after the seats have changed hands. A wrong count, a bad seat in either list, a seat in both, and every `MatchFileProblem` end with exit code 2 and one sentence.
3. The key is read only when a model would lead a seat: one named by `--ai-models`, or one stored in the file and not overridden. The read goes through the options' own environment reader. A missing key is an error for a model named in the command, as today. For a stored model it's only the log line shown in the design.
4. An override is stored as the seat's new setting. A stored model that plays scripted only because the key is missing stays stored. `--ai-efforts` and `--ai-sorts` without `--ai-models` change only those values of the stored settings.
5. Log the lines for the AI seats and for seats that can be given back, as in the design and without any nickname, then `Loaded the match at turn N` and the usual `Match database:` line.
6. A finished match logs its result and `The match is finished and cannot be played on`, and exits with 0. It starts no session, because the session of a finished match answers one client only. A run that stops at `--turns` keeps its usual last line and then logs `The match is not finished. --load continues it`.
7. Update `RunnerOptions.UsageText`.

Tests:

- `RunnerOptionsTests` for every rule above, and `LoadOptionsTests`.
- A `MatchRunner` test plays two turns, cancels, and loads with the loopback model server, checking which seats called it.
- The same with `--ai-models scripted`: the server gets no call.
- `local --turns 2`, then `--load` of its file with `--turns 2`, plays turns 3 and 4.
- `--ai-seats 1`, and later `--human-seats 1` on the same file.
- A load with a stored model and an environment reader that gives nothing, an empty text and an unusable text plays scripted. The unusable text is in no log line.
- A test searches the log lines and the file's bytes for the made-up key and finds nothing.

Verify: `Runner` in Host.

## Phase 7: Hand Over a Seat While the Match Waits

1. New `HandSeatToAiRequest(SeatId Seat) : ClientMessage`, registered in `ClientMessage` and checked by `MessageCodecTests`. New `RejectionReason` value `SeatCannotBeHandedOver`.
2. The host accepts it only when all of these hold: it comes from the host seat (`OptionRequests.MayChange`), the match was loaded and is still being played, some human seat has never been claimed, and the named seat is human, active and itself never claimed. Each failed check gives a rejection with its own sentence.
3. The seat list can now change during a session. `SeatList` (in `AgentWars.Core/Seats`) is immutable and can only be made from kinds, so `SessionSeats.HandOver(SeatId)` builds the next one with `SeatList.Create` from the present kinds with that seat's kind changed to `Ai`. Replace the `SeatList` that `HostSession`, `SeatClaims` and `TurnCycle`'s `parts.Seats` each hold with one shared `SessionSeats` object, whose `Current` is the list. Keep `parts.Seats` as a property that returns `Current`, so the many `parts.Seats.Seats` reads and calls such as `AiConsultations.Start(seats, stop)` stay as they are and see the new list. Only the session loop touches it. `TurnCycle.IsAi` then follows a handover by itself. Other classes that took a `SeatList` in their constructor (`SeatLeads.Led`, `OpeningStates`, `HostedMatch`) only use it at the opening and stay as they are.
4. On success: adopt `SeatHandover.ToAi`, change `SessionSeats`, start that one seat's consultation unless consultations wait for a battle, `Keep()`, and send views. The seat is scripted until the host gives it a model. The planning base gets the same `SeatHandover.ToAi`.
5. When the seat is a party of the open battle, the AI fights on. `SeatHandover` has already given the battle its new parties. Add `BattleRunner.Reshaped()`, which clears the plans of the beat and `ObserverReady`, because the plans were checked under the old parties. The loop then goes on by the rules of Phase 5B, and a human who had already readied the beat readies it again. No battle end is sent, and the next view shows the new parties.
6. Nothing turns a seat back in a running match. That needs a load.
7. No screen and no `SeatClient` method in this milestone. Later screens will send the request.

Tests: each refusal; a match with a seat that never returns plays on after the request; the other players' next view shows the seat as AI; the request is refused after everyone has claimed; after a handover during the seat's battle, the battle goes on at the same beat and ends by the rules of its new shape, and the turn then resolves; a second human party has to ready that beat again; the file holds the changed seat and its former player, and a load that names the seat for a person gives it back.

Verify: `SeatHandover`, `MessageCodec`, `SeatClaims`, `HostSession` in Host.

## Phase 8: The Recorder's Table, Queue and Frames

Core only, in a new folder `AgentWars.Core/Storage/Records`.

1. `MatchRecordsTable`, with the layout above and an index on `(turn_number, battle_id, beat_number)`. `MatchTables.Initialize` creates it. It isn't in `MatchTables.All`, so `Replace` doesn't clear it.
2. `StepKey(int Turn, BattleId? Battle, int Beat)` with `Of(MatchState)`, `ToString` and `TryParse`. A battle's id has the form `tb-{hex}-{turn}-{number}`, so find `-t` from the end of the text. `MatchRecord(StepKey Step, string Type, SeatId? Seat, object Payload)`. `MatchStep(MatchState State, ImmutableArray<MatchRecord> Records, bool WithFrame)`.
3. `RecordPayload`: JSON with the converters of `ViewJson` and enum **names**, then compression with the base library. Reading is the reverse. A payload of a version it doesn't know throws `MatchStorageException`.
4. A frame: after the state tables are written, read every column of every row of the frame tables inside the same transaction, in `rowid` order, and store them as JSON by table name. The frame tables are all of `MatchTables.All` except `turn_notes_history`, `side_messages`, `commander_propaganda`, `relations_history` and `statistics_history`. The file keeps those whole, so replay reads them from there. `hexes` isn't a frame table either, because it never changes.
5. `MatchRecordReader.Open(path)` gives the steps in order, the events of a step, and `FrameAt(StepKey, GameMap)`. `FrameAt` fills an in-memory SQLite database that has the same tables and reads it with the normal table readers. When a step has several frames, the last one counts.
6. `IMatchStore.Append(MatchStep)` and the queue of the design. Put the waiting state and the steps in a new `StoreQueue` class with one lock. Update `RecordingMatchStore` and every other implementation in the tests.
7. A payload that can't be turned into JSON must not block the file. Write a `record_failed` event with the record's type in its place, and log the record's type, the turn and the type name of the exception, but never its text, which can quote the payload. A storage failure keeps the whole step waiting.
8. When more than 50 steps wait, log one Error line with the count. Still drop nothing. Steps that are still waiting when the file closes are tried once more, and what's left is logged with its turns.

Tests:

- Append 200 steps at once and dispose at once. The file holds 200 frames in order.
- Make writes fail through a test seam, append three steps, then let writes work. All three are there, in order and once each.
- `Append` followed by `Store` ends with the stored state. `Store` followed by `Append` ends with the step's state.
- A step is atomic: when the frame fails, neither its events nor its state are in the file.
- `FrameAt` gives back every sample of `StoredStates`, apart from the excluded histories.
- `SaveCopyAsync` right after `Append` holds the step.

Verify: `Storage` in Core.

## Phase 9A: Record Turns and Orders

Host, in a new folder `AgentWars.Host/Recording`. Payload types go in `AgentWars.Core/Storage/Records`. This phase covers the events of the strategic turn. Phase 9B adds the battle events. The items keep their numbers.

1. `MatchRecorder` collects events on the session loop and gives them to `SessionKeeper`, which appends them with the state. `SessionKeeper` gets `KeepStep()` beside `Keep()`.
2. The events. Names that the reference has too are the reference's:

   | Type | Written | Seat | Payload |
   |---|---|---|---|
   | `match_started` | With the first frame of a new match | null | Program version, map ID, whether full detail is on |
   | `match_loaded` | At the start of a loaded match. With a frame only when preparing the load changed the state | null | The same, and the seats that changed hands, by number |
   | `orders_committed` | With the turn, one for each seat that committed | The seat | Its `OrderSet` |
   | `strategic_resolution` | With the turn | null | `TurnResult.FullPlayback` with its dice, every report (losses included) and the spent missiles |
   | `seat_playback` | With the turn, one for each seat | The seat | Its `TurnPlayback` and report |
   | `battle_started` | With the write that starts a battle, with a frame | null | Battle ID, hex, parties |
   | `seat_handed_over` | With a handover while the match waits, with a frame | null | The seat's number, and the battle's new parties when it was in one |
   | `tactical_orders_committed` | With the beat, one for each party | The party | Its `BeatOrders` |
   | `tactical_resolution` | With the beat | null | `BeatPlayback` with its dice |
   | `battle_ended` | With the step that ended it | null | Battle ID, reason, destroyed parents |
   | `match_ended` | With the last frame of a match that its victory rule ended, and never for a run limit | null | `MatchResult`, and each seat's place and tally |

3. `TurnCycle.Complete` records the turn and uses `KeepStep()`. Take the orders from `Commitments.Orders` **before** the commitments are replaced. When a held turn starts a battle, the turn's events come first in the step, then `battle_started`.
## Phase 9B: Record Beats and Battles

Host, in the same folder. It uses Phase 9A's `MatchRecorder`.

4. A beat is recorded in `TurnCycle.PlayBattle`:
   - Read the battle's id and beat number from the state **before** `ResolveBeat`, and the playback and the end reason from the `BeatStep` it returns (`Playback`, `Result.Battle.EndReason`, `End.Destroyed`). Don't read `LastBeat`.
   - The runner clears its plans inside `ResolveBeat`. Collect each party's `BeatOrders` in `TurnCycle` and where a request commits a beat, or read them through one small new accessor of `BattleRunner` before the call. Pick the one that needs the smaller change.
   - A refused beat records nothing.
5. A battle can also end without a beat, by an exit. The recorder notices it by comparing the battle's id before and after each event of the session loop, and takes the reason (null for an exit) and the destroyed parents from the last state that held the battle. It writes one `battle_ended`, and never a second one for a battle that a beat ended. A run limit and a handover end no battle in the file.
6. Keep the recorder free of rules: it reads results, and changes neither the state nor any draw.

Tests of Phase 9A:

- A three-turn match without battles gives frames `s1` to `s4` without a gap, and each turn's events.
- After a load the same file goes on with the next step, and no step is resolved twice. The same holds after a run limit, and the file then has no `match_ended`.
- A match played with a real file and one played with a store that ignores steps end in the same state, so recording changes no draw.
- Events with a `seat_id` hold only that seat's orders and playback.

Verify 9A: `Recording`, `HostSessionPlayback` in Host. Done when they pass.

Tests of Phase 9B:

- When turn 2 starts a battle, the frame `s3` comes once, after the battle's last beat.
- A held turn with two chosen battles gives its turn, then each battle, in order.
- A file with an open battle goes on with the next beat after a load, and no beat is resolved twice.
- Each way for a battle to end gives exactly one `battle_ended`.

Verify 9B: `Recording`, `Sessions.Battles` in Host.

## Phase 10A: Record Consultation Summaries

Items 1 to 4. Phase 10B adds the full-detail switch and keeps the item numbers. The tests of 10A are listed after the items of 10B, under their own heading. Finish 10A, with its tests, before you start 10B.

1. In `AgentWars.Core/Consultations`, add `IConsultLog`: `bool KeepsExchanges`, `Finished(ConsultSummary)` and `Exchanged(ModelExchange)`. `ModelCommander` takes one as its sixth, optional constructor parameter.
2. `ConsultSummary` holds the seat, the kind (`Orders`, `Talk`, `BeatOrders`, `BeatTalk`), turn, battle, beat, model ID, effort, provider sort, outcome, elapsed time, number of calls and attempts, tokens in, out and cached, the cost, tool counts and the number of orders by kind. **It holds no free text.** A failure is stored as a kind and an HTTP status, never as the provider's words, because those can name an account. Group the fields in a few small records.
3. Each of the four methods of `ModelCommander` wraps its calls for that one run in a new `LoggedModelCalls`. It adds up the usage and, when `KeepsExchanges` is on, reports each exchange. The method reports the summary in a `finally`, so a run that failed, timed out or was cancelled has one too. `ModelPlan` and `TalkResult` stay as they are. Don't wrap the client in the roster, because it checks `_calls is OpenRouterClient`.
4. `ConsultRecords` in `AgentWars.Host/Recording` is the thread-safe `IConsultLog` of one session. The recorder empties it into each step as `consultation` events, one for each summary, with the seat. An answer that comes late goes into the next step, with its own turn in the payload. `SeatLeads.Lead` and the roster hand the log to every `ModelCommander` they make.
## Phase 10B: The Full-Detail Switch

It uses Phase 10A's `IConsultLog` and `ConsultRecords`.

5. The switch:
   - Console: `--full-detail on|off`, off by default, allowed with and without `--load`.
   - Client: the launch option `full-detail=on|off`, off by default, for `match=`, `load=` and the new-game screen. It gets no row in Settings.
   - It counts for one run and isn't kept in the file as a setting. `match_started` and `match_loaded` say whether it was on.
   - When it's on, log once: `Full detail is on: this match file will hold every prompt, reply and random draw`.
   - Describe it in the same words in the usage notes of `AGENTS.md` and in the document of Phase 14:

     > Off by default. When it is on, the match file also holds every prompt that was sent to a model, every reply, and every random draw. The file grows much larger and holds everything that every commander was told, so share it only with people who may read all of it. A key is never stored.

6. With the switch on there are two more events. `consultation_exchange`, with the seat, holds the request and the reply as JSON, the status and the elapsed time. `random_draws`, with no seat, holds the sequences and draws since the last step, in the shape of `RandomDrawLog`. Draws come from a `RecordingRandomSources` around the sources, made before the match opens so that the opening draws count too. With the switch off, nothing is wrapped and no exchange object is made.
7. Every string of an exchange goes through `ApiKey.Redact`. The request JSON never includes headers. `Redact` is a plain text search, so a key inside escaped JSON could pass it:
   - Redact the **decoded** strings, also those of JSON inside a reply, such as a tool call's arguments. Then search the finished payload for the key and for its JSON-escaped form.
   - A payload that still holds either isn't written. A `record_failed` event takes its place.
   - A failed call keeps its status and elapsed time, and not its body, also with the switch on.

Tests of Phase 10A, only with made-up text and a made-up key:

- With the switch off, the decompressed records hold neither a marker from the made-up reply nor any line of the prompt. The summary is there with its tokens and cost. What other tables keep on purpose, such as a sent message, isn't part of this check.
- A timed-out and a cancelled consultation each leave one summary.
- A provider's error text isn't in the file. Its status is.

Verify 10A: `Consultations`, `Commanders` in Core, `Recording` in Host. Done when they pass.

Tests of Phase 10B, with the same care:

- With the switch on, both are there and the key is nowhere, also when the fake reply and the fake error repeat the key: plain, inside a tool call's arguments, and with characters that JSON escapes.
- A log sink that collects every line during a full-detail match holds no marker and no key.
- The recorded draws, played back through `ReplayRandomSources`, resolve the same turn to the same state.
- The made-up key is in neither the bytes nor the decompressed records of the match file and of a `SaveCopyAsync` copy.

Verify 10B: `Recording`, `RunnerOptions` in Host.

## Phase 11: Sight Cues in the Rules and the Host

1. `AgentWars.Core/Sight/SightCues.cs`, a port of the reference's `sightCueBeams.ts` and `sightCueMemory.ts`. Read them first. For each **active AI** seat, in seat order:
   - Units that aren't missiles are grouped by hex. Each hex sees what its units see together.
   - One line runs from each such hex to every hex it sees that holds another owner's unit. None runs to the same hex.
   - A line is a new contact when any unit on its target wasn't on the seat's list from the turn before.
   - Lines are sorted by origin, then target. The list of seen units, the own hex included, is sorted too.
   - It returns `ImmutableArray<SightBeam>` and the new `SightCueMemory` (seat to unit IDs). `SightBeam` stays in its file and namespace.
2. Compute on the planning positions, at the very start of resolving and **before** `NeutralTransports.Prepare` moves anything. Do it in `HostedMatch.Resolve`, from the state it's about to resolve. It draws no random number. Keep the lines across a turn that waits for battle offers.
3. When the option and fog of war are both on, the memory is rewritten every turn, also while humans play. Turning the option on during a match, after it was off, clears the memory first. A fault in the computation is logged, and the turn goes on without lines.
4. `MatchSettings.SightCues`, `true` by default for a new match. Config groups `sight_cues` (`1` or `0`) and `sight_cue_seen_units`. A missing `sight_cues` row reads as off, as in the reference. The stored sample uses `false`.
5. Protocol: `TurnPlayed` gets `ImmutableArray<SightBeam> Sights`, empty by default. Only an observer gets lines, and only while no active seat is human. One who views as a seat gets that seat's lines only. `SessionBroadcast.SendPlaybacks` is the only method of that class to change. `ChangeOptionsRequest` gets `bool? SightCues = null`, where null keeps the value, and `OptionRequests` applies it.
6. Console: `--sight-cues on|off`, on by default, refused with `join` and `--load`. Log the number of lines after a turn at Debug.
7. `MatchRecorder` adds a `sight_cues` event for each seat with lines, whoever watches.

Tests:

- Port the cases of `sightCueBeams.test.ts` and `sightCueReadyStage.test.ts`. Don't export new golden data for this.
- An observer viewing as seat 2 gets no line of seat 3. A seated player gets none.
- The memory survives a load, so an old contact isn't new again.
- The option round-trips through the file and the protocol.

Verify: `Sight`, `Storage` in Core, and `Sight`, `HostSessionOptions`, `MessageCodec`, `RunnerOptions` in Host.

## Phase 12: Sight Cues in the Client

Follow the reference's wording and order exactly. Read `newGameSightCuesUi.ts` and `matchOptionsControls.ts` in `src/renderer/gameplay`, and `doc/ux/game-menu.md`, all at `v3.10.3`.

1. `AgentWars.Presentation`: `LobbyOptions` gets `SightCues`, on by default, and passes it on in `ToMatchSettings`. `MatchOptionsDraft`, `MatchOptionsEdit` and `MatchField` get it as an option that isn't a rule, so it goes with `ChangeOptionsRequest`. The `SightCues` row of `MatchTabModel` becomes a real row.
2. Fog of war off: the checkbox is disabled and shown unchecked, its chosen value is remembered, and its tip reads `Sight cues need Fog of war. Check Fog of war to use them.`
3. `AgentWars.Godot`: enable the checkbox in `GameOptionsPopover.cs` (about line 450) and the row in `MatchOptionsEditor.cs`. `SeatClient.ChangeOptionsAsync` gets an optional last parameter `bool? sightCues = null`, and `MatchSession.ChangeOptions` passes it.
4. Lines on the map. Carry `TurnPlayed.Sights` beside the playback through `UpdatePairing`, `ViewArrived` and `MatchFinished` (both in `ClientUpdate.cs`), then through `PlaybackRunner.PendingView`. `PlaybackRunner.Begin` passes them to `PlaybackScript.Create` as `PlaybackExtras` with an empty list of lost hexes, and gives `TurnAnimation` the matching `SightLines`, as `ReplayFrames` does. A turn whose only content is sight lines still plays.
5. A match without lines looks and plays exactly as it does now.

Tests: `MatchOptionsEditTests` (change the test that expects the row to be unavailable), `LobbyOptions` and `MatchTabRowTests` for fog on and off, `SeatClientTests` for a turn with lines, and a `PlaybackScript` test with only sight lines.

Verify: `MatchOptions`, `MatchTab`, `Lobby`, `Playback` in Presentation, `SeatClient` in Host, then `python tools/check_scene.py`.

## Phase 13A: Automatic Saves

1. `AutosaveFolder` in `AgentWars.Core/Storage` is the folder `autosaves` inside the matches folder. The reference uses local time in the name. UTC keeps the order right when a clock changes, because pruning sorts by name. The name is `autosave-YYYYMMDD-HHMMSS-mmm-turn-N.sqlite` in UTC, with `-battle-turn-T` before the extension inside a battle. `Prune` deletes all but the newest five files **whose whole name has that form**, by name in ordinal order, and nothing else. It never deletes the file just written, also when the computer's clock went back.
2. `MatchDatabase` takes an optional `AutosaveFolder` when it's made or opened. After its writer has written the waiting steps, it copies the file once for the newest step, with the existing copy code, then prunes. A step key that was already saved isn't saved again. Opening a match sets that key to the loaded step, so a load alone writes no automatic save.
3. A failed automatic save is logged and changes nothing else. It never fails a step, a flush or a close.
4. `LocalMatch` passes the folder. The console never does.

Tests of Phase 13A:

- `AutosaveFolder`: six saves leave five, and a foreign file with a similar name stays. Names sort by time. A battle turn's name has its part.
- `MatchDatabase`: an automatic save after each step that is awaited, none after a load alone, and an unwritable folder doesn't stop the match file. Loading an automatic save copies it into the matches folder and leaves it unchanged.
- `LocalMatch` writes automatic saves, and a console run leaves no `autosaves` folder.
- With a clock that went back, the file just written stays.
- After a full-detail match, no automatic save holds the made-up key.

Verify 13A: `Storage` in Core, `LocalMatch` in Host. Done when they pass.

## Phase 13B: The `load=` Option

It uses Phases 5B and 13A.

1. `MapLaunchOptions`: `load=<file>`, and `ai-seats=<numbers>` and `human-seats=<numbers>`, which need `load=` and mean the same as in the console. The client plays one active human seat, so `human-seats=` also needs `ai-seats=` when the file has another one.
   - `matches`, `models`, `full-detail`, `screenshot`, `measure`, `view`, `look`, `turn` and `relief` work with it.
   - `match`, `map`, `select`, `battle`, `busy`, `sides`, `observe` and `seed` are a problem beside it and are ignored. `recording=` wins over `load=`.
   - No problem text holds the path. Take the same care as for `recording=` when a path with a space arrives in pieces.
2. A new `SavedMatchStarter` in `AgentWars.Godot/Play` runs in the background load: prepare and inspect the file, load the map it names, open it, start `LocalMatch.LoadAsync`. `GameClient` only calls it where it handles `match=` today, and shows the loading screen, then `PlayedMatch`.
3. Who leads: every AI seat with a stored model gets the client's remembered key when there is one, but **planning is off after a load**. `SavedMatchStarter` passes `AutoStartAi` as false, so no model is called until the player presses Start. The commander cards show the stored model, effort, provider and cost (`CommanderSeed`), and the Start button looks as it does after Stop. This also holds for a match that the client observes. Loading doesn't change the remembered last game.
4. `MatchSession` claims `LocalMatch.HumanSeat`, not seat 1. Without a human seat it observes.
5. Refusals. `FailureTexts.ForLoad(exception)` returns the sentence of the `MatchFileProblem`, or `The saved game could not be loaded. The log has the details.` More than one active human seat gives `This match has more than one player. Choose the seats for the AI with ai-seats=.` A bad seat in either list gives `The seats named for this match do not fit it.` Show them on the loading screen, as a failed start does. With `screenshot=`, the client exits with 1. Log lines about a load name the turn, the map and the kind of problem, never the path or an exception text that holds it.
6. A finished match opens with its result on the new-game screen, as a match that has just ended does.

Tests of Phase 13B:

- `LocalMatch.LoadAsync` with a stored model, a made-up key and `FakeModelCalls`: no call and no talk until planning is started, also when the player readies a turn first, and also when the file has an open battle with a model-led party. After Start the model is called, in the battle for the beat that is open.
- `MapLaunchOptionsTests` for every clash, and for a path that must not appear in a problem. `FailureTextsTests` for each problem.

Verify 13B: `LocalMatch`, `Runner` in Host, `MapLaunchOptions`, `FailureTexts` in Presentation, then `python tools/check_scene.py`.

## Phase 14: Documents

When a phase makes a document wrong, change the document in that phase. This phase finishes them and checks the whole set.

1. **New document** `doc/save-files.md`: what a match file holds and leaves out, the format version, where a loaded match writes, refusals, what a load brings back, who leads the AI seats, handing over a seat and giving it back, a battle after a handover, what `--turns` leaves, automatic saves, and the recorder (steps, frames, the event table, who may see a row, the queue, the full-detail switch with its exact description). Say which record types of the reference have no counterpart and where their facts are instead. Register it in the index of `doc/README.md`, and update the rows for `save-files.md` and `match-recording.md` in **Growing the Suite**.
2. **`doc/README.md`:** line 5, the project's status. Line 37, the row of `ux/replay-panel.md`, says that replaying the port's own matches "comes with G4.3". Correct it: that replay waited for this recorder, the recorder is built now, and the replay of the port's own matches still has to be built on it.
3. Search `doc/`, `README.md` and `AGENTS.md` for `cannot load`, `not saved`, `saved or loaded`, `G3.8`, `recorder`, `Sight cues`, `sight cue`, `format version`, `kept in memory` and `SideCode.ForSeats`. The known places:
   - `README.md` line 5. `AGENTS.md`: the status text, the host's options (`--load`, `--ai-seats`, `--human-seats`, `--full-detail`, `--sight-cues`) and the client's (`load`, `ai-seats`, `human-seats`, `full-detail`).
   - `doc/architecture-v1.md`: storage, the session, the battle runner, the protocol table.
   - `doc/multiplayer-v1.md`: "Nothing is saved or loaded yet", the decision table (its row on converting seats at a load), and seats that nobody claims. Keep the stand-in commander apart: it belongs to networked play, and a person gets that seat back without a load.
   - `doc/combat-rules-v4.md`: beat notes under **Not Ported Yet**, sight cues near line 1035, the battle of an AI side against Neutral that only a handover makes, and any reference bug that you copied.
   - `doc/commander-messages.md`, `doc/hybrid-ai.md`, `doc/ai-tools.md`, `doc/ai-commander-prompts/tactical-prompt.md`: battle notes and messages that weren't stored. `doc/commander-messages.md` says near line 182 that a draft or a changed option reaches the file with the next resolution. It now does at once.
   - `doc/match-statistics.md`: the console's cost, and the first turn after a load.
   - `doc/ux/game-menu.md`, `map-overlays.md`, `new-game-dialog.md`, `title-screen.md`, `settings.md`, `replay-panel.md`, and `doc/ux-specification.md`: Sight cues is built, and there's still no save or load screen.
   - `doc/devleopment-plan-godot-v2.md`: the milestone's row, its built section, and later milestones that wait for the recorder. The row of G8.1 says that the host's error paths wait for save and load. Say which are built here (refused files, a failed write that is tried again, a failed automatic save) and leave the rest there.
4. In the four files that the battle screen work also edits (`README.md`, `AGENTS.md`, `doc/README.md`, `doc/devleopment-plan-godot-v2.md`), change only the sentences about this milestone, so a merge stays simple.

Verify: `dotnet test AgentWars.Guardrails.Tests`, and check every link you added.

## Files the Battle Screen Work Could Also Touch

**`SeatClient` changes in one place:** `ChangeOptionsAsync` gets an optional last parameter. The turn updates that it hands out also carry sight lines. Battle updates aren't touched.

**No battle view changes:** `BattleView.cs`, `BattleViews`, `BattleUpdate`, `BattleWatch` and every battle type in `AgentWars.Presentation` stay as they are. Values that a handover can change are listed under **What a Handover Means for the Battle Screen**.

| Project | Files and types | What changes here |
|---|---|---|
| `AgentWars.Host/Clients` | `SeatClient` (`ChangeOptionsAsync`), `UpdatePairing` (turn, view and end paths), `ClientUpdate.cs` (`ViewArrived`, `MatchFinished`) | The optional parameter, and a `Sights` member beside `Playback` |
| `AgentWars.Host/Protocol` | `TurnPlayed`, `ChangeOptionsRequest`, `ClientMessage`, `RejectionReason` | `Sights`, `SightCues`, the new `HandSeatToAiRequest` and one reason |
| `AgentWars.Host/Sessions` | `HostSession`, `HostedMatch`, `TurnCycle`, `SessionBroadcast` (`SendPlaybacks` only), `SessionRequests`, `SeatRequests`, `MessageRequests`, `OptionRequests`, `RuleRequests`, `CommanderEvents`, `SeatClaims`, `SessionOptions` | Keeping, the planning base, recording, loading, the shared seat list, and when a battle between AI sides plays on (`TurnCycle.PlayBattle`) |
| `AgentWars.Host/Sessions/Battles` | `BattleRunner`, `BattleConsultations`, `BattleRequests` | `BattleRunner`: new `Chosen`, `Restore` and `Reshaped`, and at most one accessor for the plans. `BattleConsultations`: new `NotesOf` and `Restore`, and two checks in `Wants`. `BattleRequests`: the condition of `AsObserver`, and the planning base in `Offering`. `LastBeat` and `ResolveBeat` aren't changed |
| `AgentWars.Host/Runner`, `AgentWars.Host/Commanders` | `LocalMatch`, `LocalMatchRequest`, `CommanderRoster`, `CommanderStatusBoard`, `SeatLeads` | Loading, `HumanSeat`, settings and tallies |
| `AgentWars.Core` | `StoredBattle`, `BattleJson`, `MatchSeat`, `MatchState`, `MatchSettings`, `ModelCommander` | New members, and `Battle.DestroyedParents` is stored. New `SeatHandover` and `BattleHandover`. `Battle`, `BattleParties`, `BattleSettings` and the beat rules don't change |
| `AgentWars.Presentation` | `MapLaunchOptions`, `LobbyOptions`, `MatchTabModel`, `MatchField`, `MatchOptionsDraft`, `MatchOptionsEdit`, `FailureTexts`, `SideCodeText`, `ChatSides`, and `PlaybackScript` only if needed | Sight cues, the launch options, load sentences, stored side codes |
| `AgentWars.Godot/Play` | `GameClient`, `MatchStarter`, `MatchSession`, `PlayedMatch` (where it queues a `PendingView`), `PlaybackRunner`, `TurnAnimation`, `MatchOptionsEditor`, `MatchMessages`, `CommanderDesk`, `CommanderKeys` | `load=`, the claimed seat, sight lines, stored commanders |
| `AgentWars.Godot/Chrome`, `AgentWars.Godot/Charts` | `GameOptionsPopover`, `ChartTimelines` | The Sight cues checkbox, stored side codes |
| Tests | `SessionTestHarness`, `RecordingMatchStore`, `BattleTurnScenarioTests`, `MessageCodecTests`, `SeatClientTests`, `StoredStates`, `MatchOptionsEditTests`, `MatchTabRowTests`, `MapLaunchOptionsTests`, `FailureTextsTests` | As the phases say |
| Documents | `README.md`, `AGENTS.md`, `doc/README.md`, `doc/devleopment-plan-godot-v2.md`, `doc/architecture-v1.md`, `doc/multiplayer-v1.md`, `doc/combat-rules-v4.md`, `doc/ux-specification.md`, `doc/ux/map-overlays.md`, `doc/ux/settings.md`, `doc/ux/game-menu.md`, `doc/ux/new-game-dialog.md` | Status and behavior of this milestone only |
