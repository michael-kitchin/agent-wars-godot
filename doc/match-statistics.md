# Match Statistics

What the host records about every side at the start of a match and after each resolved turn, how the charts read it, and what each client may see.

The code is the authority for the port. The symbols named below are the ones to check when this page and the code disagree. The reference page is [match-statistics.md at tag v3.10.3](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/match-statistics.md).

## What Is Recorded

`HostedMatch` keeps one `TurnRecords` (`AgentWars.Host/Sessions/TurnRecords.cs`). It records twice:

- **At the match start.** `StatisticsRecorder.Opened` writes one `SideStatistics` for each seat with the state's turn (1), a cost of 0, `UnitsLost` null and no hexes taken. `RelationsRecorder.Opened` writes each active AI side's default posture into the relations history at turn 0, so the first column of the posture strip shows the reference's "overland by default" outline and not a gray "no report" outline.
- **After each resolved turn.** `StatisticsRecorder.Resolved` writes one `SideStatistics` for each seat, keyed by the turn of the frame it describes: turn N+1 after turn N resolves. This is how the reference's `side_statistics` event is keyed. `RelationsRecorder.Resolved` keeps its own key, the turn that ended.

Both go into the match state (`MatchState.Statistics`, `MatchState.Relations`) and into the match file (`statistics_history`, `relations_history`). Recording the same step twice changes nothing, because a record with the same key replaces the old one (`StatisticsHistory`).

Only strategic turns are recorded, once for each turn, whether it resolved at once or waited for its battle offers (`HostedMatch.Conclude`). A tactical beat writes nothing.

## What Each Number Is

| Field | What it is | Computed by |
| --- | --- | --- |
| `BuiltUnits` | Units the seat owns that are not mercenaries, counted by type: infantry, armor, naval, air, missile | `SideStatisticsReader.Read` |
| `MercenaryUnits` | Mercenaries the seat owns, by type. Its missile count is always 0 | `SideStatisticsReader.Read` |
| `Hexes` | Strategic hexes the seat controls | A count of `MatchState.Control` |
| `ProductionPerTurn` | Urban cells in the controlled hexes, leaving out neutral-border hexes. A damaged hex uses its stored infrastructure, and a negative count gives 0. It is the figure the top bar shows as Production per turn | `SideStatisticsReader.Read` |
| `StoredPoints` | Unspent production points in the controlled hexes | The sum of `HexProduction.StoredPoints` |
| `Treasury` | The seat's credits | `MatchSeat.Credits` |
| `UpkeepPerTurn` | Credits owed for mercenaries each turn | `HireFees.Upkeep` |
| `UnitsLost` | Units the seat had at the last record and no longer has | `StatisticsRecorder.Resolved` |
| `CostUsd` | Model cost so far, 0 for a human seat | `TurnRecords.CostOf` |
| `IsOut` | Whether the seat has left the match | `MatchSeat.Knockout` |

A knocked-out seat is still listed, with `IsOut` set. A side's production per turn is the sum of its urban cells, so there is no separate city-cells-held number.

## When a Value Is Null

`UnitsLost` and the hexes taken are differences from the last record. `TurnRecords` keeps the state of its last record in memory, as the reference keeps each turn's ownership (`rememberTurnOwnership`). They are null on the opening turn, and on the first record of a hosted match that was made from a state that already has statistics, as a match read back from a file is. A value that a commander never reported (trust or threat) is null in the relations history.

`UnitsLost` is an ownership difference. A unit that disappeared or changed owner counts as lost by its old owner, so a mercenary that a human or an AI plan dismisses during planning counts, because it becomes Neutral before the turn resolves. A launched missile does not count, because a launch deletes the missile. The ids of the launched missiles come from `TurnResult.SpentMissiles`. A missile that was destroyed some other way, or that changed owner, still counts.

Hexes taken count a change of control from one seat to another. A hex that fell to no one, or came from or went to Neutral, is not a capture.

## Relationship Metrics

Stances, trust, threat and postures stay in the relations history (`RelationsHistory`) and are not copied into the statistics. The relations history keeps the turn that ended, and the statistics keep the turn of the frame. The charts therefore show the stance and posture entries of turn T−1 in column T. This is the reference's own timing: the statistics are written before that turn's talk round, and a report lands one turn behind. Agreement versions, verdicts and attacks keep their turn unchanged, as an agreement made in a turn's talk appears in that turn.

Hexes taken carry the turn of the frame too. A row of the relationship table sums the captures of the last five turns.

## Who May See It

During a match, a client gets the numbers of every AI side and of its own seat, and nothing of another human's side. This follows the decision in [multiplayer-v1.md](multiplayer-v1.md) (Charts, Relationship Graph and Replay): the player sees the AI sides as the reference shows them, and another human's units, production and credits stay hidden until the match ends. The line charts and the legend leave a hidden human's side out entirely.

`StatisticsVisibility.For` decides what a client may see:

- An observer, and every client after the match has ended, get the whole history.
- Any other client gets the `SideStatistics` of the AI seats and of its own seat, and the `HexesTaken` whose taker is one of those seats. Only AI takers ever appear in the relationship rows, because only AI sides report.
- A knocked-out human that does not observe keeps its seat's filter until the end.

`StatisticsFeed` sends the filtered history in a `statistics` message ([architecture-v1.md](architecture-v1.md), Protocol), in parts of at most 200 records. It flushes right after the relations feed, so a client that redraws on a statistics update already has that turn's relations. It sends a whole history again with the restart flag when a client gains or changes a seat, starts observing, or the match ends, so the numbers of a hidden human arrive at the end.

No prompt contains another side's statistics, and no AI side reads them.

## Where It Is Drawn

The charts dialog on the C key draws these records ([ux/charts-dialog.md](ux/charts-dialog.md)).

## What Is Read From a Recording

An Electron recording holds `side_statistics`, `agreement_recorded`, `agreement_decision` and `losses_attributed` events. The reader takes them in the same pass as the turns, from the strategic scope only, and unpacks them into the histories above when the recording opens (`RecordingCharts`). The last statistics event of a turn wins. Stances and postures are keyed one turn lower than the statistic, as in a live match. A recording with no valid list of postures for a turn marks the turn "not recorded". Attacks are the units of the ranged, air strike and missile strike losses that name the attacker as responsible. An owner that is not a seat, such as Neutral, is passed over. A row that cannot be read is skipped, counted in the log by type, and never refuses the recording. The terms and reasons of agreements, and every message, prompt and reply, are not read.

The replay's end-of-match standings read, from the seats of the last snapshot, each AI seat's cost, consultation count, thinking time, model ID, reasoning effort and doctrine (`RecordedCommanders`), one member at a time, so a value of the wrong kind counts as 0 or as missing and never refuses the recording. Never a key flag, provider sort, prompt, reply, message or path is read, and nothing of these fields is logged.

## Differences From the Reference

- **Losses and captures** compare with the state of the last record, kept in memory, as the reference does. They are null on the opening turn and on the first turn of a match that was made from a state that already has statistics.
- **A console match has no model cost.** Only the client's own match has the commanders' board that sums the costs, so `local` and `host` matches record 0.
- **No end-of-match refresh.** The reference rewrites the last statistics event when it writes a finished recording, so that late model costs and stances are included. In the port no consultation starts after the last resolution, so the last record already holds the costs.
- **No second record after a battle.** The reference writes a second strategic frame, and so a second statistics event for the turn, when a battle ends. The port records each turn once, and the battles it starts are fought while the next turn is planned, so what a battle destroyed or took is counted in the next record by the same comparison with the last one.
- **The end summary is not recorded.** A player's battle shows each beat's losses by cause and a summary of the sub-units lost and destroyed. The client counts them from the beats it saw and files them in Reports. The host writes none of it, so it is in neither the charts nor the match file. The reference has no such summary. The strategic units a battle destroyed come from the end notice and show in the next turn's report.
- **Stances and postures live in the relations history.** The reference copies them into each statistics event.
