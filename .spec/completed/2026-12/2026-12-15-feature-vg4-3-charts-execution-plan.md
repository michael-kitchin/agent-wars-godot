# Execution Plan: Milestone G4.3, Charts

This plan builds the charts dialog and the relationship graph, and the host's per-turn side statistics that they read. It also makes the charts work while an Electron recording plays. Replay of the port's own matches, the save and load screens and the full end-of-match screen are out of scope. They wait for save and load, which waits for the tactical battle rules to merge.

The decisions log is `.spec/2026-12-15-feature-vg4-3-charts-decisions.md`. Its User rows are binding. Read it before each phase.

## Goal

A human in a match presses C, or ticks Charts… in the game menu, and sees the reference's charts dialog:

- the relationship stacks, with a spoke graph and a row card for each side that an AI commander reports on;
- the stance, agreement and posture strips;
- a legend and nine line charts of every side over every turn.

The numbers come from statistics that the host records at the match start and after every resolved turn. The host stores them in the match state and the match file, and sends each client only what its seat may see. The same dialog opens over an Electron recording and follows the replay's turn.

## Binding Decisions

These are the User rows of the decisions log, in short:

1. Build only the charts dialog, the relationship graph and the statistics they read.
2. Keep the statistics in `MatchState.Statistics` and in a match-file table of their own, as the relations history is kept. Raise `MatchFileSettings.FormatVersion` by one from whatever main holds at merge time. Whichever branch merges second bumps the version again.
3. During a match, leave another human's side out of the line charts and the legend entirely until the match ends. The host never sends those numbers.
4. Make the charts work over an Electron recording and follow the replay, as the last phase. That phase reads the recording's `side_statistics`, `agreement_recorded`, `agreement_decision` and `losses_attributed` events through the existing recording reader. It never reads or keeps a prompt, a reply or a message, and it never logs a path.
5. The host pushes statistics to each client, filtered for that client's seat, and the dialog redraws when a turn's records arrive. Statistics are recorded at the match start and after each resolution. `doc/match-statistics.md` and `doc/ux/charts-dialog.md` are added, and the development plan moves per-turn statistics from G3.8 to G4.3.

## Design Calls Made While Planning

These calls are logged as Agent rows. Follow them unless one proves wrong. If it does, log the reversal as a new row.

- **Turn keys.**
  - A statistics record carries the turn of the frame it describes, as Electron's `side_statistics` event does: turn 1 at the match start, and turn N+1 after turn N resolves. Write it as `before.TurnNumber + 1`, and don't read it from the state after.
  - The relations history keeps its own key, the turn that ended. So the charts adapter shows the stance and posture entries of turn T−1 in column T. This is the reference's own timing: "statistics are written before that turn's talk round and a report lands one turn behind" (`relationshipStrip` in `src/shared/matchChartSeries.ts`).
  - Agreement versions, verdicts and attacks keep their turn unchanged. In the reference, an agreement made in a turn's talk appears in that turn.
- **Opening postures.** At the match start, the host records each active AI side's posture in the relations history with turn 0. The first column then shows the reference's "overland by default" outline and not a gray "no report" outline.
- **No duplicate relations.** Stances, trust, threat and postures stay in the relations history and are not copied into the statistics. The statistics hold only the side numbers and the hexes taken.
- **Units lost and hexes taken** compare the state after the resolution with the state of the **last statistics record**, which a `TurnRecords` instance keeps in memory, as Electron's `rememberTurnOwnership` does. They are not compared with the state at the start of `Resolve`: a mercenary that a human or an AI plan dismisses during planning becomes Neutral before `Resolve`, and the reference counts it as a loss to its old owner. Battles fought during planning, which the tactical battle rules branch adds, are then counted too. A hosted match made from a state that already has statistics has no remembered state, so its first record has null losses and unknown hexes taken, as the reference has after a load. A missile launched this turn is not a loss. Its unit ID comes from the new `TurnResult.SpentMissiles`.
- **No end-of-match refresh.** The reference rewrites the last statistics event when it writes a finished recording, so that late model costs and stances are included. In the port, no consultation starts after the last resolution, so the last record already holds the costs. Record the difference in `doc/match-statistics.md`.
- **Push feed.** The statistics travel in a new `statistics` host message from a `StatisticsFeed` that the message feed flushes **after** `RelationsFeed`, so a client that redraws on a statistics update already has that turn's relations. The feed resends the whole history when a client's visibility changes: when it gains or changes a seat, starts observing, or the match ends.
- **Redraw.** The open dialog redraws when a statistics update arrives, at most once per frame, and not on a relations update alone. This is the reference's "again after each strategic turn resolves".
- **Posture "not recorded".** A turn's postures are null ("not recorded") only when the snapshot builder is told that the turn has no posture list. A live match never says so: the host records every active AI side's posture each turn, and a turn with no active AI side has an empty list, whose cells read "out of the match" or "no report", as the reference's `readPostureReports` gives `[]`. Over a recording, the turns whose `side_statistics` has no valid `postures` list are passed in.
- **Hexes taken for a hidden human.** A client receives the hexes-taken entries whose taker is a side that it may see. Only AI takers ever appear in the relationship rows, because only AI sides report.
- **Recording text.** For a recording, the agreement reader keeps the facts and drops `terms`, `reason` and any other written text. Its data types do not declare those fields. An agreement tooltip over a recording therefore has no "Terms" line and no decision reason. List this under Known Deviations.
- **One sorted-record helper.** The keyed, sorted list logic of `RelationsHistory` (`Replace`, `Union`, `Length`) moves into one internal helper that both histories use (rule 06).
- **Godot checks.** The phases that change `AgentWars.Godot` build it. The Godot import and the load check (`python tools/check_scene.py`) run in the final review stage, as the testing policy requires.

## Shared Work With the Tactical Battle Rules Branch

The other worktree, `../agent-wars-godot-map` on `feature/vG3.7-tactical-battle-rules`, also changes the match file. It raises `FormatVersion` from 5 to 6, adds battle state and `MatchSeat.OffersBattles`, and adds samples to `StoredStates`. It writes no statistics. Keep this branch's edits to the shared files small and self-contained:

| Shared file | This branch's edit | At merge |
|---|---|---|
| `AgentWars.Core/Storage/MatchFileSettings.cs` | `FormatVersion` from 5 to 6, with one remark line that names the statistics table | If the other branch has merged first, main already holds 6. Then set 7, and say in the remark that 7 adds the statistics table |
| `AgentWars.Core.Tests/Diplomacy/DiplomacyConfigTests.cs` | The literal 5 in `Assert.Equal(5, MatchFileSettings.FormatVersion)` becomes 6 | Take max + 1 |
| `AgentWars.Core.Tests/Support/StoredStates.cs` | One new helper method `Statistics()` beside `History()`, and one `Statistics = Statistics(),` line in the sample that sets `Relations = History()` | Keep both branches' lines |
| `AgentWars.Core/Storage/MatchTables.cs` | One line that registers the new table | Keep both |
| `AgentWars.Core/Turns/TurnReport.cs` | `TurnResult` gains one init property, `SpentMissiles` | Keep both |
| `AgentWars.Core/Turns/StrategicTurn.cs` | One line in the `new TurnResult(...)` initializer of `Resolve`: `SpentMissiles = [.. ledger.Launches.Select(launch => launch.Unit)]` | The other branch splits `Resolve` into `ResolveToMelee` and `Finish`. Carry the line to wherever the `TurnResult` is built |
| `AgentWars.Host/Sessions/HostedMatch.cs` | `WithDiplomacy` and the three `OpeningState` overloads move to the new `OpeningStates.cs`. A `TurnRecords` field, the opening call in the constructor that takes a `MatchState`, and the `CostOf` hook are added. In `Resolve`, only the line that records the relations changes, and it stays one separate call | The other branch moves `Resolve`'s body to a new type. Carry the one recording call with it. `DeliverDrafts` stays where it is |
| `AgentWars.Host/Sessions/HostSession.cs` | `CloseAsync` moves to the new `SessionClosing.cs`. One constructor line sets the cost hook | The other branch moves `HandleRequest`'s switch, `ResolveTurn`, `CanResolve` and `ObserversAllow`. This branch moves none of them, and `IsLocalObserver` and `AnyHumanPlays` stay |
| `AgentWars.Host.Tests/Sessions/RelationsRecordingTests.cs` | One assertion changes, because the opening adds turn-0 postures | Keep both |
| `README.md`, `AGENTS.md`, `doc/README.md`, `doc/devleopment-plan-godot-v2.md` | Status sentences about charts and statistics only | Keep both branches' sentences |

Read the other branch's plan, `../agent-wars-godot-map/.spec/2026-12-15-feature-vg3-7-tactical-battle-rules-execution-plan.md`, only when you need to check that an edit does not overlap. Never write in that folder.

## Reference Sources

Read the reference at tag `v3.10.3` with `git -C ../agent-wars-public show v3.10.3:<path>`. Port each rule from the code, and port each module's test cases from its `.test.ts` file beside it.

| Area | Reference files |
|---|---|
| What is recorded | `doc/match-statistics.md`, `src/shared/matchStatistics.ts`, `src/main/matchStatistics/statisticsRecording.ts`, `sideStatisticsRead.ts`, `turnDifferences.ts`, `postureReportsRead.ts` |
| The dialog | `doc/ux/charts-dialog.md`, `static/chartsChrome.css`, `static/shellChrome.css` (colors), `doc/media/charts-*.png` |
| Line charts, zoom and turn window | `src/shared/matchChartSeries.ts`, `matchChartSeriesTypes.ts`, `chartTurnWindow.ts`, `chartsDialogState.ts`, `src/renderer/charts/chartZoom.ts`, `lineChart.ts` |
| Relationship stacks and the stance strip | `src/shared/matchChartSeries.ts` (`relationshipRows`, `relationshipSubjectSeatIds`, `relationshipStrip`, `spokePositions`), `src/renderer/charts/relationshipStack.ts`, `relationshipTimeline.ts` |
| Agreement strip | `src/shared/agreementStrip.ts`, `agreementStripText.ts`, `agreementHistoryTypes.ts`, `sideAgreements.ts` (`sideAgreementStanding` and the labels, both already ported as `AgreementRules.Standing` and `AgreementNames.Label` in `AgentWars.Core/Diplomacy`), `src/renderer/charts/agreementTimeline.ts`, `agreementStripBlock.ts` |
| Posture strip | `src/shared/postureStrip.ts`, `src/renderer/charts/postureTimeline.ts`, `postureStripBlock.ts` |
| Strip drawing, zoom, pan and tooltips | `src/renderer/charts/stripTimelineCore.ts`, `stripTimelineTypes.ts` |
| Opening, closing and refreshing | `src/renderer/charts/chartsDialog.ts`, `chartsDialogBlocks.ts`, `src/renderer/chrome/blockingDialogGuards.ts`, `modalDialogKit.ts`, `gameMenuActions.ts` |
| Recordings | `doc/match-recording.md` (the event table), `src/main/matchStatistics/agreementHistoryRead.ts`, `statisticsHistory.ts`, `src/shared/chartsTurnCap.ts` |

Port the code in this repository to read first:

- `AgentWars.Core/Relations/*`, the pattern to copy: `RelationsHistory`, `RelationsRecorder`, `RelationsPostures`.
- `AgentWars.Core/Storage/Tables/RelationsHistoryTable.cs`, `MatchTables.cs` and `MatchFileSettings.cs`.
- `AgentWars.Host/Sessions/HostedMatch.cs`: the `State` setter and `Resolve`.
- `AgentWars.Host/Sessions/RelationsFeed.cs`, `MessageFeed.cs`, `AgentWars.Host/Protocol/RelationsUpdate.cs`, `HostMessage.cs`, and `AgentWars.Host/Clients/ClientUpdate.cs` and `UpdatePairing.cs`.
- `AgentWars.Presentation/Relations/RelationsRecord.cs` and `AgentWars.Godot/Play/PlayedMatch.cs`, which applies `RelationsArrived`.
- `AgentWars.Presentation/Panels/GameMenuModel.cs`, `AgentWars.Godot/Play/GameMenuHost.cs`, `AgentWars.Godot/Chrome/ModalDialog.cs` and `SettingsDialog.cs`.
- `AgentWars.Core/Recordings/RecordingRows.cs` and `MatchRecording.cs`, `AgentWars.Core.Tests/Recordings/Support/RecordingBuilder.cs`, and `AgentWars.Godot/Replay/ReplayScreen.cs`.

## Rules for Every Phase

- Follow every rule in `.cursor/rules/`. Pay special attention to these:
  - Orienting comments (04): every type and member gets the `<summary>` and the Purpose, When to use, Expected outcome and Exceptions remarks, as the existing files have.
  - Logging (02): use `GameLog` at debug level for each recording and each feed send, with counts only and never a text or a path.
  - File size (09): 600 lines desired, 1,000 at most. `HostedMatch.cs` has 591 lines, `HostSession.cs` 601, `MatchChrome.cs` 595, `MapInput.cs` 571 and `GameClient.cs` 560. Before you add lines to one of these, move a cohesive group of members to a new helper class. Don't pack lines.
  - Arguments (10): at most 6. A record with more than 6 members uses `required` `init` properties.
  - Naming (14): read `doc/naming-conventions.md`.
  - No plan labels (12): no phase names in code, documents, commit messages or the decisions log.
- Core, Host and Presentation never reference Godot. Godot holds no rules. Every rule, number, label and tooltip text lives in Presentation, and Godot only draws it.
- Use `CultureInfo.InvariantCulture` and `StringComparison.Ordinal`. JavaScript's `Math.round` rounds halves up, so use `Math.Round(x, MidpointRounding.AwayFromZero)` only where the value is positive. Check each place the reference rounds.
- Seat order is side order. Iterate in a stated order. Never rely on the order of a `Dictionary` or a `HashSet`.
- Each phase ends with `dotnet build` passing with no warnings, and the targeted tests it names. Don't run the whole solution, the `TwoProcess` tests or the Godot load check before the final review stage.
- Update the documents that a phase makes wrong in that phase, as listed in it.
- This run has no commit permission. A later run commits each phase on its own when it is allowed to. The phase titles below are not commit subjects. Describe the work instead.

---

## Phase 1: Side Statistics in Core, as Pure Rules

**Goal:** the data types and the recorder that compute every side's numbers from match states. Nothing calls them yet, and `MatchState` does not change.

**Files:**

- New `AgentWars.Core/State/KeyedRecords.cs`, an internal static class. Move `Replace`, `Union` and `Length` out of `RelationsHistory` unchanged, as generic `internal static` methods. Change `RelationsHistory` to call them. Its behavior must not change, and `RelationsRecorderTests` and `RelationsRecordTests` must still pass untouched.
- New folder `AgentWars.Core/Statistics/`:
  - `UnitTally.cs`: a record with `Infantry`, `Armor`, `Naval`, `Air` and `Missile` counts and `Total`. Mercenary tallies leave `Missile` at 0, as Electron's `STATISTIC_MERCENARY_TYPES` has no missile.
  - `SideStatistics.cs`: a record with required init properties:
    - `Seat` and `TurnNumber`;
    - `BuiltUnits` and `MercenaryUnits` (`UnitTally`);
    - `Hexes`, `ProductionPerTurn`, `StoredPoints`, `Treasury` and `UpkeepPerTurn` (int);
    - `UnitsLost` (int?);
    - `CostUsd` (double);
    - `IsOut` (bool).
  - `HexesTaken.cs`: `HexesTaken(int TurnNumber, SeatId By, SeatId From, int Hexes)`.
  - `StatisticsHistory.cs`: `Sides`, sorted by turn then seat number, and `Taken`, sorted by turn, then taker, then loser. It has `Empty`, `Count`, `Sorted()`, `Merge(part)` and `Put` for each kind, as `RelationsHistory` has, built on `KeyedRecords`. State the convention in its remarks: a turn's hexes taken are known when that turn's side records have `UnitsLost` set, because the recorder fills both from the same comparison.
  - `SideStatisticsReader.cs`, internal: `Read(GameMap map, MatchState state, int turn, Func<SeatId, double> costOf)` returns one `SideStatistics` per seat in seat-number order, every seat including the ones knocked out, with `UnitsLost` null. Port `readSideStatistics` (`sideStatisticsRead.ts`):
    - Units are counted by `MatchUnit.Owner` and `IsMercenary`.
    - `Hexes` counts the cells in `state.Control` whose owner is the seat.
    - `ProductionPerTurn` sums `Math.Max(0, urban cells)` over the controlled hexes, without `HexRole.NeutralBorder` ones. Read the urban cells from `state.Infrastructure` when the hex has a row, otherwise from `map.Hexes[cell].Infrastructure`, as `TopBarReadouts.Create` does. Put this sum in one Core helper, and change `TopBarReadouts` to call it only if that is a one-line change. Otherwise leave the top bar alone.
    - `StoredPoints` sums `state.Production[cell].StoredPoints` over the controlled hexes.
    - `Treasury` is `MatchSeat.Credits`.
    - `UpkeepPerTurn` comes from `HireFees.Upkeep(map, state, seat).Upkeep`.
    - `IsOut` is `seat.Knockout is not null`.
  - `StatisticsRecorder.cs`, public static:
    - `Opened(StatisticsHistory history, GameMap map, MatchState state)` records turn `state.TurnNumber` with cost 0, `UnitsLost` null and no hexes taken.
    - `Resolved(StatisticsHistory history, GameMap map, StatisticsStep step)`, where the record `StatisticsStep` holds `Previous` (`MatchState?`, the state of the last record, or null when it is not known), `Turn` (the turn the record describes), `After`, `SpentMissiles` (`IReadOnlySet<UnitId>`) and `CostOf`. It records turn `Turn` from `After`, with `UnitsLost` from `unitsLostBySeat` and the hexes taken from `hexesTakenBetween` (`turnDifferences.ts`), both compared with `Previous`. With `Previous` null, `UnitsLost` stays null and no hexes taken are recorded. Neutral is never a seat, so it never loses or takes. Only seats are counted.
  - Recording the same step twice leaves the history as it was.
- `AgentWars.Core/Turns/TurnReport.cs` and `StrategicTurn.cs`: add `public ImmutableArray<UnitId> SpentMissiles { get; init; } = [];` to `TurnResult`, with remarks, and fill it with one line in the `new TurnResult(...)` initializer of `StrategicTurn.Resolve`: `SpentMissiles = [.. ledger.Launches.Select(launch => launch.Unit)]`. Nothing else in the resolver changes. `result.Facts` can't serve: `LaunchFact` and `TurnLossFacts` are internal, and `Facts` is filled only when a model-led seat is active. See Shared Work.
- `AgentWars.Core/Relations/RelationsRecorder.cs`: add `Opened(RelationsHistory history, MatchState state)`. It puts `RelationsPostures.Read(state, 0, null)`, so every active AI seat has a turn-0 posture entry. Update the `RelationsHistory` remarks to say that turn 0 holds the opening postures.

**Tests**, new `AgentWars.Core.Tests/Statistics/`:

- `SideStatisticsReaderTests`:
  - built units against mercenaries, by type;
  - a neutral-border hex adds no production;
  - a damaged hex uses its stored infrastructure;
  - a negative urban count gives 0;
  - stored points from controlled hexes only;
  - credits and upkeep agree with `HireFees`;
  - a knocked-out seat is still listed, with `IsOut`;
  - seat order.
- `StatisticsRecorderTests`:
  - the opening turn is 1 with null losses;
  - after a resolution the record has turn N+1;
  - a destroyed unit and a unit that changed owner are each one loss to the old owner;
  - a mercenary dismissed between the previous record and the resolution is one loss, because the comparison is with `Previous`;
  - with `Previous` null, `UnitsLost` is null and no hexes taken are recorded;
  - a spent missile is no loss, but a missile destroyed some other way is one;
  - hexes taken count seat-to-seat changes only, not from or to Neutral;
  - recording the same step twice changes nothing;
  - `costOf` is read for each seat.
- `StatisticsHistoryTests`: `Merge` replaces by key, `Sorted` orders the lists, and `Count`.
- Extend `AgentWars.Core.Tests/Relations/RelationsRecorderTests.cs` with `Opened`: one turn-0 entry for each active AI seat, `Declared` false, the default posture, and none for a human.
- A test in `AgentWars.Core.Tests/Turns` (beside the existing `StrategicTurn` tests) that a turn with a missile launch lists that missile's ID in `SpentMissiles`, and a turn without one lists none.

Build the states with the existing helpers in `AgentWars.Core.Tests/Support` and the existing tests of `RelationsRecorder`.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Statistics|FullyQualifiedName~Relations|FullyQualifiedName~StrategicTurn"`.

**Documents:** none yet. Phase 3 writes `doc/match-statistics.md` once the host records.

---

## Phase 2: Statistics in the Match State and the Match File

**Goal:** `MatchState.Statistics` exists and survives a write and a read.

**Files:**

- `AgentWars.Core/State/MatchState.cs`: add `public StatisticsHistory Statistics { get; init; } = StatisticsHistory.Empty;`, with remarks like those of `Relations`. Change it only through `StatisticsRecorder`, and never put it in a prompt or a view.
- New `AgentWars.Core/Storage/Tables/StatisticsHistoryTable.cs`, modeled on `RelationsHistoryTable`:
  - table `statistics_history` with `kind` (`'side'` or `'taken'`), `turn_number`, `key_a`, `key_b` and `record_json`, and the primary key `(kind, turn_number, key_a, key_b)`;
  - `Read` returns `Sorted()`.
- `AgentWars.Core/Storage/MatchTables.cs`: register it, one line.
- `AgentWars.Core/Storage/MatchFileSettings.cs`: `FormatVersion = 6`. Its remark says 6 adds the statistics table. See Shared Work above.
- `AgentWars.Core.Tests/Diplomacy/DiplomacyConfigTests.cs`: the version check becomes 6.
- `AgentWars.Core.Tests/Support/StoredStates.cs`: add a `Statistics()` helper with values that vary: two turns, two seats, a null and a non-null `UnitsLost`, a non-zero cost, one `IsOut`, and two `HexesTaken` entries. Use it in the same sample that uses `History()`. `StoredStateCoverageTests` requires every new member to take two values across the samples, so give each member of `SideStatistics`, `UnitTally` and `HexesTaken` two values.
- Add a converter to `StoredEnumConverter` only if a new enum is stored. This plan stores none.

**Tests:** `StoredStateCoverageTests`, `StoredStateRoundTripTests` and `MatchFileTests` cover the change. Add nothing unless one of them cannot see the new table.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage|FullyQualifiedName~DiplomacyConfig"`.

**Documents:** `doc/architecture-v1.md`, in the match file section beside `relations_history`: one sentence on `statistics_history`, and the format version is 6.

---

## Phase 3: The Host Records the Statistics

**Goal:** a hosted match records turn 1 at the start and turn N+1 after each resolution, with each AI seat's model cost.

**Files:**

- Make room first, with no change of behavior, before any recording code. The tactical battle rules branch moves `HostSession.HandleRequest`'s switch, `ResolveTurn`, `CanResolve`, `ObserversAllow` and `HostedMatch.Resolve`'s body, so this branch moves none of them, and `DeliverDrafts`, `IsLocalObserver` and `AnyHumanPlays` stay where they are:
  - `HostedMatch.cs`: move `WithDiplomacy` and the three private static `OpeningState` overloads, with their remarks, to a new internal static class `OpeningStates` in `AgentWars.Host/Sessions/OpeningStates.cs`. Keep their names and bodies. The constructors and `Create` call `OpeningStates.OpeningState(...)` and `OpeningStates.WithDiplomacy(...)`.
  - `HostSession.cs`: move `CloseAsync`, with its remarks, to a new internal static class `SessionClosing` in `AgentWars.Host/Sessions/SessionClosing.cs`, as `SessionClosing.CloseAsync(SessionQueue queue, List<ClientConnection> clients, TimeProvider time, AiConsultations consultations, bool endedNormally)`. The `finally` of `RunAsync` calls it.
  - Run `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~HostSession|FullyQualifiedName~HostedMatch|FullyQualifiedName~Session)"` after the moves, before the next step.
- New `AgentWars.Host/Sessions/TurnRecords.cs`, an internal sealed class that `HostedMatch` owns in one field:
  - It remembers the state of its last statistics record (`MatchState?`), null until it records.
  - `Opened(GameMap map, MatchState state)` returns the state with `RelationsRecorder.Opened` and `StatisticsRecorder.Opened` applied, and remembers it, but only when `state.Statistics.Count == 0`. A state that already has statistics is a match that was read back. It is left alone, and nothing is remembered, so the first record after it has null losses.
  - `Resolved(GameMap map, TurnRecordStep step)` returns `After` with `RelationsRecorder.Resolved` (moved from `Resolve`) and `StatisticsRecorder.Resolved` applied, the latter with the remembered state as `Previous` and turn `Before.TurnNumber + 1`, and then remembers the result. `TurnRecordStep` is a record of `Before`, `After`, `Playback` and `SpentMissiles`.
  - `CostOf` (`Func<SeatId, double>`, default `static _ => 0`), with remarks.
- `AgentWars.Host/Sessions/HostedMatch.cs`:
  - All four constructors end in the one that takes a `MatchState`, so call `Opened` there once, where it sets `State`.
  - In `Resolve`, only today's `RelationsRecorder.Resolved` line changes. It becomes one separate call, `State = _records.Resolved(_map, new TurnRecordStep(...))`, with `result.SpentMissiles` and `result.FullPlayback`, so the other branch can carry it when it moves the body.
  - Add `internal Func<SeatId, double> CostOf { set => _records.CostOf = value; }` or an equivalent one-member hook, with remarks. The file must end at or under 600 lines.
- `AgentWars.Host/Commanders/CommanderStatusBoard.cs`: add `public double CostOf(SeatId seat)`, which reads `CostUsd` under the lock and is 0 for an unknown seat.
- `AgentWars.Host/Sessions/HostSession.cs`: one constructor line sets `match.CostOf` from `options.Commanders.Board` when there is one. The file must end at or under 600 lines. A console `local` or `host` match has no board, so its recorded cost is 0. Say so in `doc/match-statistics.md`.
- `AgentWars.Host.Tests/Sessions/RelationsRecordingTests.cs`: `AResolvedTurnRecordsTheStancesAndThePostures` asserts that every posture has turn 1, and the turn-0 opening postures break that. Change it to check the turn-1 entries, and add nothing else to it.
- `AgentWars.Host.Tests/Sessions/CommanderSecretsTests.cs` (`EveryHumanClientHasTheNoteWhileNoAiSideDoes`): `relations.Postures[0]` is the first posture in turn order, and with the turn-0 opening postures that entry is the default posture and not the Strangle that the test marks. Select the turn-1 entry instead (`Postures.Single(entry => entry.TurnNumber == 1 && ...)` or the first of turn 1), and change nothing else. Before this phase ends, search `AgentWars.Host.Tests`, `AgentWars.Presentation.Tests` and `AgentWars.Core.Tests` for any other assertion on `Relations.Postures`, `Postures[`, or a count of a new hosted match's relations records, and fix each the same way.

**Tests**, new `AgentWars.Host.Tests/Sessions/StatisticsRecordingTests.cs`, modeled on `RelationsRecordingTests.cs`:

- A new hosted match has turn-1 statistics for every seat and turn-0 postures for its AI seats.
- After one resolved turn there is a turn-2 record for every seat.
- A seat's cost is the board's cost at the time of the resolution.
- A hosted match made from a state that has statistics records no second opening, and its first resolution records null losses.
- A mercenary dismissed during planning counts as one loss in the next record.
- A launched missile is not a loss.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~StatisticsRecording|FullyQualifiedName~RelationsRecording|FullyQualifiedName~CommanderSecrets|FullyQualifiedName~HostedMatch|FullyQualifiedName~HostSession|FullyQualifiedName~Session)"`.

**Documents:**

- New `doc/match-statistics.md`. Follow **How to Write `doc/` Changes** in `doc/README.md` and rule 16. Port the reference page's structure: What Is Recorded, What Each Number Is (with the C# symbols), When a Value Is Null, Relationship Metrics (read from the relations history, with the turn shift explained), Who May See It (filled in by phase 4), Where It Is Drawn, and Differences From the Reference. The differences are:
  - compared with the state of the last record kept in memory, as the reference does, so a value is null on the opening turn and on the first turn of a match made from a state that already has statistics;
  - a console match has no model cost, because only the client's own match has the commanders' board;
  - no end-of-match refresh;
  - no tactical steps yet;
  - stances and postures live in the relations history.
- Register the page in the index of `doc/README.md`. Update the **Growing the Suite** row that lists `match-statistics.md`, so that only `save-files.md` and `match-recording.md` remain for later.
- `doc/commander-messages.md`: the match-file list (`relations_history`) says the table "is never sent to a client", which contradicts the `RelationsUpdate` paragraph above it. Correct it, and say that the opening postures have turn 0.
- `doc/architecture-v1.md`: one sentence that `HostedMatch` records statistics at the start and after each resolution (`TurnRecords`). Search `doc/` for `CloseAsync` and `OpeningState` and fix any mention the moves made wrong.

---

## Phase 4: The Host Sends Each Client What It May See

**Goal:** a new `statistics` host message carries the statistics, filtered for each client's seat.

**Files:**

- New `AgentWars.Host/Protocol/StatisticsUpdate.cs`: `StatisticsUpdate(bool IsRestart) : HostMessage` with `Sides` and `Taken`, and `Records()` that returns a `StatisticsHistory`. Register it in `HostMessage.cs` as `[JsonDerivedType(typeof(StatisticsUpdate), "statistics")]`.
- `AgentWars.Host/Clients/ClientUpdate.cs`: add `StatisticsArrived(bool IsRestart, StatisticsHistory Records)`. Map it in `UpdatePairing.cs`.
- New `AgentWars.Host/Sessions/StatisticsVisibility.cs`, internal static and pure: `For(MatchState state, SeatId? own, bool observer)` returns the filtered `StatisticsHistory`:
  - When the match has ended, or the client observes: everything.
  - Otherwise, the `SideStatistics` whose seat is an AI seat or `own`, and the `HexesTaken` whose `By` is such a seat.
  - A knocked-out human that does not observe keeps its seat's filter until the end.
- New `AgentWars.Host/Sessions/StatisticsFeed.cs`, modeled on `RelationsFeed`:
  - It remembers for each client the visibility key (`own`, `observer`, `IsEnded`) and the filtered history it was sent.
  - A changed key, or a first send, sends a whole history with `IsRestart`.
  - Otherwise it sends the records that are new or changed.
  - It sends parts of at most 200 records.
- `AgentWars.Host/Sessions/MessageFeed.cs`: hold a `StatisticsFeed`, and call its `Flush` right after `_relations.Flush()` and its `Forget` beside `_relations`. `RunAsync` already flushes the message feed before `SendEnd`, so the end-of-match restart arrives before the end.

**Tests:**

- New `AgentWars.Host.Tests/Sessions/StatisticsVisibilityTests.cs`:
  - one human and two AI seats, where the human gets everything;
  - two humans and one AI seat, where each human gets its own records and the AI's but not the other human's, until the match ends;
  - an observer gets everything;
  - hexes taken by a hidden human are left out.
- New `AgentWars.Host.Tests/Sessions/StatisticsFeedTests.cs`, modeled on `RelationsFeedTests.cs`:
  - the first flush sends a whole history;
  - the next flush sends only the new turn;
  - nothing is sent when nothing changed;
  - the end of the match restarts each human client with every side;
  - parts of at most 200;
  - `Forget` makes the next flush whole.
- `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`: a `StatisticsUpdate` round trip. `MessageSizeTests`: a 200-record part of six sides stays under the line limit.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Statistics|FullyQualifiedName~MessageCodec|FullyQualifiedName~MessageSize|FullyQualifiedName~RelationsFeed|FullyQualifiedName~MessageFeed)"`, then `dotnet test AgentWars.Guardrails.Tests`, which is fast and checks names and projects.

**Documents:**

- `doc/architecture-v1.md`: the `statistics` message in the protocol section.
- `doc/multiplayer-v1.md`, Charts, Relationship Graph and Replay: replace "G4.3 builds the charts" with what is built: the host's `statistics` message, its filter and the restart at the end.
- `doc/match-statistics.md`: fill in Who May See It.

---

## Phase 5: The Client's Store and the Charts Snapshot

**Goal:** Presentation holds the statistics and builds one snapshot that every chart reads, the port's answer to Electron's `MatchChartsSnapshot`. There is no Godot change yet.

**Files**, new folder `AgentWars.Presentation/Charts/`:

- `StatisticsRecord.cs`: the store, modeled on `RelationsRecord`, with `Empty` and `Apply(isRestart, part)`.
- `ChartSeat.cs`: `Seat`, `IsAi`, `Name` (the side's display name, as the top bar and chat name sides), `Code` (for the flag) and `OutTurn` (int?, from `SeatKnockout.Turn`). Check that `SeatKnockout.Turn` means the same as the reference's `outTurn`, the last turn the seat played, and note the result in the remarks.
- `ChartTurn.cs`: one recorded turn. It holds the turn number, the `SideStatistics` of each side the client has, the stances (relations entries of turn − 1, as `RelationsRecord.StancesAt(turn − 1)` gives them), the hexes taken, whether those are known, and the postures (relations entries of turn − 1, as `RelationsRecord.PosturesAt(turn − 1)` gives them). The postures list is null, which the reference calls "not recorded", only when the turn is in the builder's set of turns without postures. Otherwise it is the entries, which may be empty.
- `ChartsSnapshot.cs`: `Seats` in side order, `Turns` in turn order, `CurrentTurn`, `Agreements` (`RelationsRecord.Agreements()`), and `IsEmpty` when no turn is recorded.
- `ChartsSnapshotBuilder.cs`: `Build(ImmutableArray<ChartSeat> seats, StatisticsRecord statistics, RelationsRecord relations, int currentTurn, IReadOnlySet<int>? turnsWithoutPostures = null)`. A live match passes no set. The recording phase passes the turns whose `side_statistics` had no valid `postures` list. The turns are the turns of the statistics records. The line-chart sides are the seats that have at least one `SideStatistics`. That rule leaves out a hidden human, as the user decided.
- `ChartsTurnCap.cs`: port `capChartsSnapshot` (`chartsTurnCap.ts`). It cuts turns, agreement versions, verdicts and attacks after a turn, and keeps a side that left later. Only the recording phase uses it, but it belongs with the snapshot rules.

**Tests**, new `AgentWars.Presentation.Tests/Charts/`:

- `StatisticsRecordTests`: restart and merge.
- `ChartsSnapshotBuilderTests`:
  - the turn shift for stances and postures;
  - the opening postures show in column 1;
  - a turn with no posture entry is an empty list, not "not recorded", unless it is in the set of turns without postures;
  - a seat with no records is not a line-chart side, but it is still a seat, so the stacks and dropdowns can name it;
  - a turn's hexes taken are known only when its `UnitsLost` is set.
- `ChartsTurnCapTests`: ported from `chartsTurnCap.test.ts`.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts"`.

**Documents:** none.

---

## Phase 6: Chart Rules, Line Charts, Zoom and Relationships

**Goal:** every rule of the line charts, the turn window, zoom and pan, and the relationship stacks and stance strip, in Presentation with tests. Port each from its reference module and test file.

**Files** in `AgentWars.Presentation/Charts/`. Split by purpose and keep each file under 600 lines:

- `TurnRange.cs` and `ChartTurnWindow.cs`:
  - `INITIAL_VISIBLE_TURNS` (12);
  - `initialTurnWindow`, `zoomExtentTurnRange`, `sameTurnRange` and `refreshedTurnView`;
  - `zoomedTurnRange` and `pannedTurnRange`;
  - `wholeTurnRange`;
  - `MIN_ZOOM_SPAN_TURNS` (2, the last turn shown minus the first) and `WHEEL_ZOOM_IN_FACTOR` (0.8) from `chartZoom.ts`.
- `LineChartKind.cs` and `LineSeries.cs`, ported from `lineChartData` and `LINE_CHART_DEFINITIONS` (`chartsDialogState.ts`), for the nine charts in order: Built units, Mercenary units, Hexes held, Production per turn, Stored production points, Credits, Upkeep per turn, Units lost per turn, and Model cost so far (USD).
  - Each chart has its title, its unit filter (Total, Infantry, Armor, Naval, Air, Missile, or the four mercenary types), and the series of each side with a gap for a missing value.
  - Model cost lists AI sides only.
- `LineChartTooltip.cs`: "Turn {n}", one line per side with its value or "no data", and a "Total" over the values that exist. Cost prints two decimals and every other chart whole numbers, all with the invariant culture.
- `RelationshipRules.cs`:
  - `relationshipSubjectSeatIds`, `relationshipRows` (the age rule with `RELATIONSHIP_OLD_AFTER_TURNS` = 3, and taken in the window `HEXES_TAKEN_WINDOW_TURNS` = 5);
  - `relationshipStrip`, with the first-turn `reportedThisTurn` rule;
  - `spokePositions`;
  - the texts: the spoke hover sentence, "How they see you" and "How they see {name}", "no report", the stance strip tooltip lines, and "No AI commander reports on any side."
  - With an observer and no seat, every stack is "How they see {name}".
- `ChartsLayout.cs`: `chartBlockHeight` and `chartPlotHeight`, the rule that a block is at most a quarter of the dialog's height (`chartsDialogState.ts`), and the strip row height of 22 px that shrinks to no less than 10 (`ROW_HEIGHT_MAX`, `ROW_HEIGHT_MIN` and the row-height rule in `src/renderer/charts/stripTimelineCore.ts`).
- `ChartsOpening.cs`: `chartsDialogMayOpen` (a match is loaded and no blocking dialog is open), which the Godot host calls.
- `ChartsText.cs`: every fixed sentence of the dialog: "Charts", "No turns have been recorded yet.", "The charts could not be loaded.", the dropdown labels, and the legend texts of the strips. Copy them from the reference word for word.

**Tests:** one test class for each file, ported case by case from `chartTurnWindow.test.ts`, `matchChartSeries.test.ts` and `chartsDialogState.test.ts`. Name the reference test that each case comes from in a comment.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts"`.

**Documents:** none.

---

## Phase 7: Chart Rules, the Agreement and Posture Strips

**Goal:** the rules of the agreement strip and the posture strip, with tests.

**Files** in `AgentWars.Presentation/Charts/`:

- `AgreementStandingAt.cs`: the standing of one agreement at one turn, as `agreementStrip.ts` works it out.
  - It rebuilds the state from the versions up to and including the turn.
  - It calls the existing `AgreementRules.Standing` (`AgentWars.Core/Diplomacy`), the port of `sideAgreementStanding`, and returns the existing `AgreementStanding` enum. Don't port either again, and don't name a new type `AgreementStanding`, which is the Core enum's name (rules 06 and 14).
  - An agreement lapses after the counterpart's or the keeper's out turn.
  - Expired is worked out on read.
- `AgreementStrip.cs`:
  - one row per AI commander in side order, with no row for the `With` side or for a human;
  - a cell counts the active agreements that match `Kind` and `With`, and the proposals apart;
  - a breach is an attack under an active agreement, or a `break` verdict in that turn;
  - a mismatch is checked against the other AI side's proposed or active agreement of the same kind, ignoring the dropdowns;
  - the fill (`--agreement-1`, `-2` or `-3`), the proposal outline, the hatching and the corner triangle with its leg rule.
  - Split it into two files if it passes 600 lines. The reference file has 601.
- `AgreementStripText.cs`:
  - `agreementCellLabel` and `agreementCellShortLabel` with their fit rule;
  - `agreementCellTooltip` lines, each a lead or a bullet;
  - the kind and intent labels from `SIDE_AGREEMENT_KIND_LABELS` and `SIDE_AGREEMENT_INTENT_LABELS`, read through the existing `AgreementNames.Label` overloads. Check that their words equal the reference's, and fix `AgreementNames` only if they don't;
  - side codes printed as display names.
  - When a version has no terms and a verdict has no reason, as over a recording, leave that line or suffix out.
- `PostureStrip.cs`:
  - the four cell drawings: full, 45% opacity, colored outline and gray outline;
  - "not recorded" for a turn whose posture list is null;
  - "out of the match" from the out turn;
  - `postureCellTooltipText`;
  - the legend text;
  - "No AI commander has a posture." and "No AI commander to show."
- `AgentWars.Presentation/Style/ChartColors.cs`, new, with the reference's values from `static/shellChrome.css`:
  - stances: hostile `#E24B4A`, wary `#EF9F27`, neutral `#9AA5A3`, cordial `#5DCAA5` and friendly `#7FB93A`;
  - postures: overland `#C08A4E`, maritime `#4BA3E3`, strangle `#B07CD8` and blitz `#F2C14E`;
  - agreements: 1 `#4f6f99`, 2 `#7d9cc4` and 3 `#b3c9e6`.
  - The muted, accent-edge and error chrome colors and the seat bar colors already exist in `ChromeColors` and `SeatPalettes`, so reuse them.

**Tests:** ported case by case from `agreementStrip.test.ts`, `agreementStripText.test.ts` and `postureStrip.test.ts`, plus a test that the color values equal the reference's.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts|FullyQualifiedName~Style"`.

**Documents:** `doc/ui-style-guide.md`: add the stance, posture and agreement colors where it says that charts and stance colors come with their screens.

---

## Phase 8: The Charts Dialog in Godot, With the Legend and the Line Charts

**Goal:** C and the game menu's Charts… open a working dialog with the legend and the nine line charts, refreshed as turns arrive.

**Files:**

- `AgentWars.Presentation/Panels/GameMenuModel.cs`: Charts… is enabled while a match is loaded, and checked while the dialog is open. Update its remarks and the tests in `AgentWars.Presentation.Tests/Panels` that expect it disabled.
- `AgentWars.Godot/Play/PlayedMatch.cs`: hold a `StatisticsRecord`, and apply `StatisticsArrived` beside `RelationsArrived`, before the `default` branch that hands other updates to `MatchMessages`. Raise one event when statistics arrived during a `ReadUpdates` pass, at most once per frame. A relations update alone raises nothing. The dialog redraws on that event.
- New folder `AgentWars.Godot/Charts/`:
  - `ChartsDialog.cs`: a modal `Control` at 90% of the window, centered, over everything, with a dimmed backdrop.
    - The header holds "Charts" and a close control.
    - The body is a `ScrollContainer` that scrolls vertically only.
    - States: Closed, Open and empty (the one sentence), and Open.
    - It keeps each chart's turn view, each dropdown's choice and the scroll position when it redraws.
    - It opens with a fresh 12-turn window every time.
    - It closes on the close control, on a backdrop click whose press began on the backdrop, on Escape, and on C.
    - Tab stays inside it, and focus returns where it was when it closes.
    - A click, wheel or drag inside it never reaches the map.
  - `ChartLegend.cs`: the swatch, flag and name of each line-chart side.
  - `LineChartView.cs`: a `Control` with `_Draw`.
    - It draws the axes with whole-turn ticks, a line for each side in its `SeatPalettes` bar color, and gaps.
    - The wheel zooms around the pointer, a drag pans, and a double-click zooms all the way out.
    - The dropdown for the unit types uses the field colors.
    - The tooltip appears only over a recorded turn.
    - Every rule comes from phase 6. The view only draws and forwards input.
  - `ChartTooltip.cs`: a tooltip panel that wraps, takes bold lead lines and bullets, and opens above the pointer when it would pass the bottom of the dialog body.
- Opening and closing, in `AgentWars.Godot/Play`. Put the new code in a new `ChartsHost.cs` so that `MatchChrome.cs` and `MapInput.cs` stay under 600 lines.
  - The C key opens and closes the dialog, but not while a text field or a dropdown has focus.
  - C also works while the new-game screen is open over a running or finished match (`NewGameOverMatch`), because the reference lists "New game over a running match" and "Game over" among the states where it opens. The dialog is then moved above the new-game screen, which `NewGameOverMatch` moves to the top.
  - While the dialog is open, no map key acts.
  - The dialog does not open while a dialog that needs a choice shows: the knocked-out dialog, the match-stopped dialog, a confirm dialog, the Game Options popover, a commander popover, or the Settings dialog. List the port's equivalents of `blockingDialogIsOpen` in the remarks, and decide through `ChartsOpening`.
  - The game menu's Charts… opens and closes it, and its check mark follows the dialog.
  - Escape closes the charts first, before any popup.
  - When the knocked-out dialog opens, or a new match starts, the charts close first.
  - At game over the dialog opens over the new-game screen's result, from the statistics the client still holds.
  - Hooking this up may add a few lines to `GameClient.cs` (560) and `MatchChrome.cs` (595). If either would pass 600 lines, move a cohesive group of its members to a new helper first, and name it in the report.

**Tests:** `GameMenuModel` tests in Presentation. Godot has no unit tests, so put every rule that needs one in Presentation.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts|FullyQualifiedName~Panels"`. The Godot load check waits for the final review stage.

**Documents:**

- `doc/ux/game-menu.md`: Charts… is built. Remove it from Not Built Yet.
- `doc/ux/input-map.md`: the C key.
- `doc/ux-specification.md`: the "What is not built yet" list no longer names Charts.
- New `doc/ux/charts-dialog.md`, started here. Use the heading set of `doc/ux-specification.md`, and port the reference page's text with the port's symbols. Fill in the stacks and strips in phase 9. Known Deviations:
  - drawn in Godot, so CSS variables are named by their color;
  - another human's side is left out until the match ends;
  - no replay of the port's own matches yet;
  - no tactical battles yet, so a battle beat cannot refresh the dialog.
- Add the page's row to the routing table in `doc/ux-specification.md`, and point the charts row of its Element table at it.

---

## Phase 9: The Relationship Stacks and the Three Strips

**Goal:** the dialog shows everything the reference's does, in order: the relationship stacks, the stance strip, the agreement strip, the posture strip, the legend and the nine charts.

**Files** in `AgentWars.Godot/Charts/`:

- `RelationshipStackView.cs`, with the spoke graph and the row card.
  - Spoke graph: the subject in the center with its side number. Each reporter sits on a ring with its number and name. A spoke's color is the stance, its width grows with trust, it is dashed when the report is old or missing, and the reporter's circle has a dashed outline with "no report" when it has not reported.
  - Row card: the columns Side, Stance (a pill), Trust and Threat (a five-step bar and a number, or a dashed empty bar and a dash), Taken, and As of, which adds "(old)" to an old report. A long name ends in an ellipsis.
  - The stacks are columns as wide as their content, spread evenly, and wrap onto another row when the dialog is narrow.
- `StripView.cs`: the base the three strips share, as `stripTimelineCore.ts` is in the reference.
  - a label column with flags and names;
  - cells that fill whole turns;
  - a turn axis;
  - zoom, pan and double-click, with each strip zooming on its own;
  - hover over a turn, or over a cell for the agreement strip.
- `StanceStripView.cs`: the "How they see" dropdown, solid and lighter cells, empty outlines, and the first letter in a cell at least 14 px wide.
- `AgreementStripView.cs`: the `Kind` and `With` dropdowns, the fill, the outlines, the hatching, the triangle, the labels, the text legend and the cell tooltip.
- `PostureStripView.cs`: the four cell drawings and the text legend.
- `ChartsDialog.cs`: add the blocks in the reference's order. Each strip and line chart block is at most a quarter of the dialog's height, with rows that shrink, as phase 6's `ChartsLayout` says.

**Tests:** none in Godot. The rules are already tested in Presentation. If a drawing needs a new rule, add it to Presentation with a test.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts"`.

**Documents:**

- `doc/ux/charts-dialog.md`: complete it. Every section of the reference page is now described as built. Compare it with `doc/media/charts-*.png` at the tag and with `.spec/mockups/11-charts.png`, and list each remaining difference with its reason.
- Status lines: `README.md`, `AGENTS.md` (The Project), and `doc/README.md` now say that the charts dialog and the relationship graph are built, and the "keeps the history … for the charts milestone" wording goes.
- `doc/devleopment-plan-godot-v2.md`:
  - G3.8's row loses "per-turn statistics";
  - G4.3's row says what is built: the charts dialog and relationship graph and the per-turn statistics. Replay of the port's own matches, the end-of-match screen and the save and load screens move after G3.8;
  - the Order of Work notes the changed order;
  - the in-match disabled list (Save, Load, Charts, Playback …) no longer names Charts.
- `doc/ux-specification.md`: the charts row of the Element table and the multiplayer paragraph say what is built.

---

## Phase 10: Charts Over an Electron Recording

**Goal:** while a recording plays, C opens the charts. They show the recorded match up to the replay's turn and follow the slider.

**Files:**

- New `AgentWars.Core/Recordings/RecordingCharts.cs`, public: `RecordingCharts.Read(MatchRecording recording)` or `MatchRecording.ReadCharts()`, whichever fits the existing reader better. It returns a `StatisticsHistory` and a `RelationsHistory` built from the recording:
  - `side_statistics`: use the last event of each turn. Map `sides` to `SideStatistics`, `hexesTaken` to `HexesTaken`, `relationships` to `StanceEntry` keyed turn − 1 (so the charts adapter shifts them back), and `postures` to `PostureEntry` keyed turn − 1. `postures` is missing in old recordings, and a bad list makes that turn "not recorded": return those turns as a set, which the replay passes to `ChartsSnapshotBuilder.Build` as `turnsWithoutPostures`. An entry with an unknown posture or a missing flag is dropped, so that cell reads "no report".
  - `agreement_recorded`, `agreement_decision` and `losses_attributed`: rebuild the agreements, versions, verdicts and attacks as `readAgreementHistory` (`agreementHistoryRead.ts`) does, keeping only facts. Keep the IDs, the seats, the kind, the zone hexes, the turns, the status, the intent and the decision. **Never keep `terms`, `reason`, or any message, prompt or reply text.** The JSON data types declare no such fields, so the deserializer skips them.
  - `MatchRecording` keeps packed rows, not the file's path, so read these rows in the same pass as the turns, inside `RecordingRows.Read`, with a query of their own: the four record types, `kind = 'event'`, `scope = 'strategic'` (as `agreementHistoryRead.ts` filters), format version 1 and any visibility. Read only the `payload` column, never `display_text`. Count their bytes in the existing size limits.
  - Unpack them during `MatchRecording.Open` into the fact-only types, and drop their packed bytes, so no term or reason is held after `Open`.
  - A damaged row is skipped and logged by type and count only. One bad row must not empty the charts, and no chart row ever makes the recording refused.
  - The reference skips an `agreement_recorded` row whose `terms` or `reason` is not a string, and an `agreement_decision` row whose `reason` is not one. The port doesn't read those fields, so it keeps such a row. List this under Known Deviations.
  - Map Electron seat IDs to `SeatId` the way the snapshot reader already does.
- `AgentWars.Godot/Replay/ReplayScreen.cs` and a new small `ReplayCharts.cs`:
  - C opens the same `ChartsDialog` over the replay, built from `RecordingCharts`, with every side shown and the seats from the recording.
  - It is cut with `ChartsTurnCap` at the replay's turn and re-cut as the slider moves, keeping zoom, dropdowns and scroll.
  - A failed read shows "The charts could not be loaded."
  - Escape closes the charts before it acts on the replay.
- `AgentWars.Core.Tests/Recordings/Support/RecordingBuilder.cs`: a way to add event rows.

**Tests:**

- New `AgentWars.Core.Tests/Recordings/RecordingChartsTests.cs`:
  - statistics and postures with the key shift;
  - the last event of a turn wins;
  - a recording before 3.4.0 with no postures gives "not recorded" turns;
  - agreements with versions, verdicts and attacks;
  - **terms and reasons are not kept:** write a row whose terms and reason hold a marker string, and assert that the marker is nowhere in the result's JSON and nowhere in the opened `MatchRecording`'s kept chart data;
  - a recording whose chart rows are all damaged still opens, with empty charts;
  - a damaged row is skipped and the others are read.
- `AgentWars.Presentation.Tests/Charts`: a cut snapshot follows the replay's turn.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recording"`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Charts"`.

**Documents:**

- `doc/ux/replay-panel.md`: the charts are no longer missing. Say that a recording's agreement terms and reasons are not read.
- `doc/ux/charts-dialog.md`: the replay paragraph, and the Known Deviations for terms and reasons over a recording and for keeping an agreement row whose terms or reason is not a string.
- `doc/match-statistics.md`: what is read from a recording.

---

## After the Phases

The final review stage, which is not part of this plan's phases, runs:

- every suite (`dotnet test` on the solution, `TwoProcess` included);
- the Godot import and `python tools/check_scene.py`;
- a match with `match=western_europe sides=3`, opening the charts on several turns and comparing them with the Electron game's dialog side by side;
- a recording with `recording=` and C.

Compare failures with `.spec/known-test-failures.md`.

## Risks to Watch

- **Turn alignment** is the easiest thing to get wrong. Write the shift once, in `ChartsSnapshotBuilder`, and test it there. Phase 10's recording mapping keys entries so that the same shift works.
- **Leaking a hidden human's numbers.** Only `StatisticsVisibility` decides what a client gets. Never send the whole history to a seat-holding client during a match.
- **File sizes** of the five large files listed under Rules for Every Phase.
- **The format version** at merge time. See Shared Work.
- **The reference's `agreementStrip.ts`** is long and subtle. Port its tests first, then the code.
- **The other branch's moves.** It moves `HostSession.HandleRequest`'s switch, `ResolveTurn`, `CanResolve`, `ObserversAllow` and `HostedMatch.Resolve`'s body. Never move or reshape those here, and keep the recording in `Resolve` one separate call.
