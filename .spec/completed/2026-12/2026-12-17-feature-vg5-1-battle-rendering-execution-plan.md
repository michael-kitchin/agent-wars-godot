# Execution Plan: Battle Rendering in the Match

This plan implements **Milestone G5.1, Zoom transition and battle rendering**, in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md). An observer of an all-AI match sees tactical battles on the 3D map: the camera glides to the hex, the battle scene opens, beats play back with their dice, and the world map comes back when the battle ends.

The binding choices are in [the decisions log](2026-12-17-feature-vg5-1-battle-rendering-decisions.md). Read it first. When this plan and a User row disagree, the User row wins.

## How to Work With This Plan

- Do the phases in order. Each one builds, passes its own tests and can be reviewed as one commit.
- Before each phase, read every file that it names. This plan gives names and contracts, and the code gives the details. When a name here does not match the code, use the code's name and log the difference.
- Stop and report when a phase needs something that this plan rules out, above all a bigger host change than phase 1 and phase 2 describe.

### Rules That Are Easy to Break

- **No plan labels** (phase numbers, step names, "G5.1") in code, comments, test names, `doc/`, commit messages or the decisions log. Rule 12 applies. The milestone plan itself is the only document in `doc/` that names milestones this way.
- **600 lines per file and six arguments per method.** These files are close to the limit: `MatchChrome.cs` (595), `CameraRig.cs` (600), `BuildHost.cs` (600), `BattleRunner.cs` (586), `MatchMap.cs` (579), `MapInput.cs` (571), `GameClient.cs` (560), `PlayedMatch.cs` (559), `ConsoleFrame.cs` (545), `UnitLayer.cs` (541). `InspectionLayer.cs` has 593, `LobbyScreen.cs` 560 and `HostedMatch.cs` 549. `AiConsultations.cs` (617) and `CommanderPopover.cs` (661) are already over it on `main`, so do not touch them. Put new code in new files first, and extract only when a file would pass the limit. Never split one class into partial files to get under the limit.
- **Orienting XML comments** on every type and member, private ones included: a summary, then Purpose, When to use, Expected outcome and Exceptions. Copy the form of a neighboring file.
- **The Godot project holds no rules.** Every text, color choice, count and decision goes in `AgentWars.Presentation`, with tests. Godot nodes only draw the result and forward input.
- **The interface matches the reference.** Read the reference at the tag, for example `git -C ../agent-wars-public show v3.10.3:src/renderer/chrome/battleHeader.ts`. Never edit that clone.
- Invariant culture, ordinal comparison and `\n` for text. Keep each file's existing line endings.
- Commit the `.cs.uid` file of each new Godot script. Undo import rewrites with `git checkout -- AgentWars.Godot/Assets`.

### What Must Not Change

A match started without touching the new options must behave exactly as it does today. `BattleSettings.Off` stays the default everywhere. Two tests guard this, and neither may be weakened: the one in `LobbyOptionsTests` that compares `LobbyOptions.Default.ToMatchSettings().Battles` with `BattleSettings.Off`, and `BattleRunnerTests.ATurnWithTheBattlesOffPlaysAsTheCoreTurnDoes`.

### Working Beside the Session That Builds Saved Matches

Another session builds saving, loading and recording (Milestone G3.8) at the same time. Phase 1 is its own commit and can merge first. Phase 2 can follow it in a second one. Add nothing for that milestone here, and keep every edit to a file that it also changes as small as this table says. Do not move, reorder or reformat code in these files.

| Phase | File that the other session also edits | What this plan does there |
|---|---|---|
| 1 | `BattleRunner.cs` | The type of `LastBeat` and the one statement in `ResolveBeat` that sets it. The other session adds members at the end of the class, so add none there |
| 1 | `SessionBroadcast.cs` | The one line of `SendBattle` that reads `LastBeat`, and `SendEnd`. It edits `SendPlaybacks` only |
| 2 | `ClientUpdate.cs` | One new record, and one misplaced comment moved. `ViewArrived` and `MatchFinished` stay as they are, because they get a `Sights` member there |
| 2 | `UpdatePairing.cs` | One new `switch` arm. The turn, view and end paths stay |
| 2 | `SeatClient.cs` | Three new methods, placed together. `ChangeOptionsAsync` stays |
| 6 | `TurnAnimation.cs` | Only the types of the map and of the start board. The sight line code stays |
| 8 | `MatchSession.cs` | Three new methods, placed together. `ChangeOptions` stays |
| 8, 9 | `PlayedMatch.cs` | The additions that these phases list. The statements that build a `PendingView` stay where they are, with only the name of the method they call changed |
| 8 | `GameClient.cs` | One expression in the `match=` path |
| 8 | `MapLaunchOptions.cs` | One property and one call. The options themselves are in a new file |
| 8 | `LobbyOptions.cs` | Two properties placed together after `TurnLimit`, and one line in `ToMatchSettings` |
| 10 | `GameOptionsPopover.cs` | `Victory()`, two fields and one new helper. `Other()` and the Sight cues row stay, and so does `Unavailable`, which that row uses |
| 10 | `MatchTabModel.cs` | The two battle rows |

This plan does not touch `TurnCycle`, `SessionRequests`, `BattleConsultations`, `HostSession`, `TurnPlayed`, `PlaybackRunner`, `MatchStarter`, `MatchOptionsEditor`, `MatchOptionsDraft`, `MatchOptionsEdit`, `MatchField` or `FailureTexts`. `PlaybackScript` changes only the type of its board parameters, in phase 3. Its tests there must pass unchanged.

### Checks for Each Phase

Run only these. A later stage runs every suite and tries the program.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~<class>"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<class>"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~<class>"
```

A phase that touches `AgentWars.Godot` also runs the load check, after the build:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

Godot exits with 0 even when a script fails, so read the output. If Godot cannot run, say so, and do not report the check as passed. Check that the build succeeded before you trust a test run that does not build. New tests wait for conditions with the helpers of `SessionTestHarness` and `TestClient`. They use no fixed waits, no short time limits and no fixed ports. Compare any failure with `.spec/known-test-failures.md`.

## Scope

### In Scope

- Watching AI-only battles in a match where every seat is AI, or where the human was knocked out and watches.
- Battle terrain, infrastructure, rubble, fortification ticks, roads, railways, borders, place names and sub-unit coins.
- The camera glide, the battle camera and its limits, and the return to the world map.
- Beat playback with dice, lost coins, strikes and marches.
- The battle header with the force bar, Exit Battle, and the result notice for AI-only battles.
- AI-only battles and Beat limit on the new-game screen and as launch options, with None as the default.

### Out of Scope

- Battles with a human party, beat orders, ranged targeting, cargo slots, offers with a choice, planning battles, entry markers, the list of battles and beat reports. They belong to the next milestone.
- Selecting or hovering a battle cell, the battle's hex tooltips, and the T key inside a battle. They come with battle interaction. Record each in the documents as a difference that waits for it.
- Battles inside Electron recordings. The milestone plan gets a note that they need a milestone after G5.2.
- The match file format, `StoredStates` and `StrategicTurn`. Another session owns them.
- The map proof's own `battle=` view. It keeps working as it does now.

## Facts to Rely On

- **Order of messages.** Each time, the host sends the views first and the battle update after them.
  - A turn that opens a battle gives the client the offer and then, once it is answered, the turn's playback, the view of the new turn, and the battle at beat 1.
  - Each beat gives a view of the same turn, and then the battle at the next beat with the playback of the beat before.
  - The end gives a view with no battle, and then an update with a null `View`, a notice with `Ended`, and, after phase 1, the playback of the beat that ended the battle. A battle that was left has none.
- **The host waits for the observer.** `LocalMatch` sets `WaitsForObserver`. An offer that nobody answers, or a beat that nobody readies, stops the match. Every path in the client, failures included, must end in an answer.
- **A non-seeing seat gets no battle view**, only one notice without a beat number. An accepted `ObserveRequest` ends in `SendViews`, and the key of `SessionBroadcast.SendBattle` holds the viewer. A client that changes to All sides therefore gets the battle's view right away, for the same beat and without a playback.
- **The same beat can arrive twice**, for example after a change of viewer. Treat that as a refresh of what is on screen and not as a new beat.
- **A battle update may have no playback at any beat.** This happens after a change of viewer, when a viewer loses or gains sight of the hex, and, once matches can be loaded, for the first update of a loaded match, where `LastBeat` starts empty. The first update that a client gets can therefore be a battle at beat 5. Open it at that beat. When the battle is already on screen, show the new board without an animation.
- **A viewer can lose sight of the hex during a battle.** It then gets a notice without a view while its battle is open.
- **A battle can end without a watcher's exit and without a reason**, for example when the host ends it or when the viewer lost sight of the hex.
- **Beat numbers.** `BattleView.Beat` is the beat being planned. The playback that comes with beat N shows beat N − 1.
- **No final view.** The host never sends the units as they stand after the last beat. The client works them out.
- **Sub-unit IDs fit `UnitId`.** `TacticalLossIds.Encode(SubUnitId)` and `Decode` in `AgentWars.Core/Losses` map a sub-unit to a unique stand-in `UnitId`. The unit layers and the playback script can therefore draw sub-units without being rewritten. A stand-in must never reach a text.
- **The beat limit** of the match in play is in `MatchView.Settings.Battles.BeatLimit`.
- **Seat phases.** While a battle runs, its parties have `SeatPhase.InBattle` and the others `Waiting`. Nobody is `Ready`, so the world map's Ready state would say "AI" forever.
- **The client knows when a model-led party plans.** `MatchCommanders.Cards` holds `CommanderPhase.Planning` for it, fed by the news feed also during beats. Scripted parties give no mark, and a mark can be late.
- **Fog stays.** A seat that sees the hex may still not see every sub-unit, so counts, outcomes and playbacks that the client works out can miss units. Never work out the winner from them.

## Design Overview

| Part | Project | Role |
|---|---|---|
| `IUnitBoard` | Presentation, `Board` | What the coin layers and the playback script need from a board. `MapBoard` and `BattleUnitBoard` implement it |
| `BattleUnitBoard` | Presentation, `Battles` | The piles of a `BattleView`, keyed by stand-in IDs |
| `BeatScript` | Presentation, `Battles` | Turns a `BeatPlayback` into a `TurnPlayback`, so that `PlaybackScript` plays it |
| `BattleGround` | Presentation, `Battles` | Cell looks, infrastructure marks, ticks and urban spots of a `BattleView` |
| `BattleHeaderModel`, `BattleResultTexts`, `BattleEndRules`, `BattleReady`, `HeldViews` | Presentation, `Battles` | The texts and decisions of the battle screen |
| `BattleMap` | Godot, `Battles` | The battle scene with its own camera rig |
| `BattleHeader`, `BattleResultDialog` | Godot, `Battles` | The controls |
| `BattleHost` | Godot, `Battles` | Takes battle updates in order, and opens, plays and closes the battle |

Two choices keep this reliable:

- **The battle has its own `CameraRig`.** The strategic map keeps its node, its state and its camera, and is only covered. Views that arrive during a battle cannot move the battle camera.
- **One owner of the sequence.** `BattleHost` alone decides when a battle opens, plays and closes. `PlayedMatch` forwards updates and asks one question, whether a battle is active.

## Phase 1: The Host Says Why a Battle Ended

**Goal:** the last update of a battle carries the reason and the winner, and a playback is never sent twice.

**The condition.** `SendEnd(passed)` sends the last playback, the reason and the winner only when `LastBeat` is not null, belongs to `passed.Id`, and has `LastBeat.Beat == passed.Beat`. `passed` is the battle as it was last told, so `passed.Beat` is the beat that was still being planned then:

| How the battle ends | `LastBeat.Beat` and `passed.Beat` | Sent with the end |
|---|---|---|
| By itself, on beat N | N and N. Nobody was told this playback yet | Playback, reason, winner |
| A watcher leaves after beat N was shown | N and N + 1. The playback went out with beat N + 1 | None of them |
| A watcher leaves at beat 1 | Null, or a beat of an earlier battle | None of them |
| The host ends it through `BattleRunner.End` with no new beat | N and N + 1, or null right after a match was loaded | None of them |

### The Complete Host Change

This is the whole change to shared code in this phase. The coordinator passes this list to the session that owns `AgentWars.Host/Sessions`, which already knows every member except the winner.

| File | Member | Change |
|---|---|---|
| `AgentWars.Core/Views/BattleView.cs` | `BattleNotice` | New optional `BattleEndReason? EndReason { get; init; }` and `Owner? Winner { get; init; }` |
| `AgentWars.Host/Sessions/Battles/ResolvedBeat.cs` (new) | `ResolvedBeat(BattleId Battle, int Beat, BeatPlayback Playback, BattleEndReason? EndReason, Owner? Winner)`, a sealed record with `static ResolvedBeat Of(Battle before, Battle after, BeatPlayback playback)` | Replaces the tuple of `LastBeat`. `Beat` is `before.Beat`, the beat that was planned and has now resolved. `Of` takes the reason from `after.EndReason` and the winner from the sub-units left in `after`, only for `Elimination` and only when one owner is left |
| `AgentWars.Host/Sessions/Battles/BattleRunner.cs` | `LastBeat` | Type becomes `ResolvedBeat?` |
| the same | `ResolveBeat` | The statement that sets `LastBeat` calls `ResolvedBeat.Of(battle, result.Battle, playback)`. **The method still returns the same `BeatStep`**, with its playback, its result and its end |
| `AgentWars.Host/Sessions/SessionBroadcast.cs` | `SendBattle` | Only follows the new type of `LastBeat` |
| the same | `SendEnd(Battle)` | Follows the condition above. Sets the notice's reason and winner for viewers who see the hex |

`BeatStep`, `End`, `Exit`, `ExitAsObserver`, the queue, `TurnCycle`, `BattleConsultations`, the store and the match file stay as they are. If anything else turns out to be needed, stop and ask.

### Steps

1. Add the two properties to `BattleNotice`. The comment of the reason says: null while the battle runs, null when the battle ended without a beat, null for a viewer who does not see the hex, and null for a battle with a human party unless the engine gave a reason. The comment of the winner says that it is set only with `Elimination`, so that a watcher with fog reads the right winner without learning of hidden units.
2. Add `ResolvedBeat` and use it. Count the lines of `BattleRunner.cs` afterward.
3. Write the condition of this phase into `SendEnd`, with a comment that says why the two beat numbers are compared. `SendBattle` already accepts an empty `LastBeat`. Keep that.
4. Use `BattleViews.Sees` for the reason and the winner, for each viewer. Do not change `BattleViews`. A seat that cannot see the hex must learn nothing new.

### Tests

Add `BattleEndNoticeTests` in `AgentWars.Host.Tests/Sessions/Battles`, using `BattleScenes` and `SessionTestHarness` as `BattleBeatRequestTests` does:

- An observer readies one beat, waits for beat 2 with the playback of beat 1, and exits. The ending update has no playback, no reason and no winner, so the playback of beat 1 came exactly once over all updates.
- An observer exits at beat 1. The ending update has none of the three.
- An end with no last beat, as right after a load: make the harness start from a state that already holds a battle at a beat after 1, through its `prepare` parameter, with a state taken from a second `HostedMatch` that played a beat. If `HostSession` cannot start inside a battle yet, do not change it. Drive `SessionBroadcast` alone with such a `HostedMatch` and an observer instead. The first battle update has a view and no playback, and the end has none of the three.
- A battle ends by itself on a new beat. The ending update carries the playback of that beat, the engine's reason and, for `Elimination`, the winner. Count the playbacks over all updates: each beat's came exactly once. Use scripted parties that hold their beats until the battle ends by itself, as `BattleBeatRunTests` does.
- A seat that does not see the hex gets `Ended` with no playback, reason or winner. `BattleViewProtocolTests.StartAsync` shows how to seat such a watcher.
- The notice round-trips through `MessageCodec` with and without a reason and a winner.
- `ResolvedBeat.Of`: one side left gives the winner, nobody left gives none, and a limit, quiet, exit or idle end gives none.

Run `BattleEndNoticeTests`, `BattleViewProtocolTests`, `BattleBeatRequestTests`, `BattleBeatRunTests`, `BattleSessionTests`, and `BattleViewsTests` in Core.

**Documents:** the Battles section and the protocol table of `doc/architecture-v1.md`.

**Done when** the tests pass and the changed Core and Host files are exactly those of the table, plus tests and documents, and `BattleRunner.cs` is at most as long as before.

## Phase 2: Battle Messages Reach the Client

**Goal:** `SeatClient` delivers battle updates and can answer them.

### Steps

1. In `AgentWars.Host/Clients/ClientUpdate.cs`, add `BattleArrived(BattleView? View, BattleNotice? Notice, BeatPlayback? Playback)`. The XML comment of `BattleOffered` now sits between the comment of `RequestRefused` and its record. Put each comment back above its own record.
2. In `UpdatePairing.Accept`, map `BattleUpdate` to `BattleArrived`. Add one `switch` arm. Keep the update in arrival order and do not pair it with a view.
3. In `SeatClient`, add three methods in the style of `ReadyAsync`:
   - `ChooseBattleAsync(int turnNumber, HexCell? fight)` sends `BattleChoiceRequest`.
   - `ReadyBeatAsync(int beat)` sends `BeatReadyRequest(beat, BeatOrders.None)`. Orders come with battle interaction.
   - `ExitBattleAsync()` sends `ExitBattleRequest`.
4. Leave `BattlePaused` alone. Only battles with a human party use it.

### Tests

- A new `UpdatePairingBattleTests` in `AgentWars.Host.Tests/Clients`: a battle update comes out unchanged, and a view comes out before the battle update that follows it.
- A new `SeatClientBattleTests` there, because the other session edits `SeatClientTests`: a `SeatClient` that observes an all-AI match with balanced battles gets the offer, accepts it, gets beat 1, readies it, gets beat 2 with a playback, exits, and gets the ending notice.
- The same match observed as a seat that cannot see the hex gives a notice with no view. After `ObserveAsync(null)`, a `BattleArrived` with a view of the same beat follows.

Run these classes and `BattleOfferProtocolTests`.

**Done when** nothing in `AgentWars.Host` outside `Clients` changed.

## Phase 3: Sub-Units and Beats in the Existing Playback Model

**Goal:** pure code that turns a battle view into piles and a beat into a `PlaybackScript`.

### Steps

1. Add `IUnitBoard` in `AgentWars.Presentation/Board` with `SeatId? Viewer`, `bool IsObserving`, `ImmutableArray<UnitPile> Piles`, `ImmutableArray<LastSeenGroup> LastSeen`, `UnitPile? PileAt(HexCell)` and `bool IsMirrored(Owner)`. `MapBoard` implements it with no change in behavior.
2. Change only the parameter types that need it from `MapBoard` to `IUnitBoard`: `PlaybackScript.Create`, its constructor and `TracksOf`, `HoverOutline.Shows`, and in Godot `CoinLooks`, `HoverOutlines`, `UnitLayer` and `WreckLayer`. If one of them reads another member, find out why before you widen the interface.
3. Add `AgentWars.Presentation/Battles/BattleUnitBoard.cs` with `static BattleUnitBoard Create(BattleView view, SeatId? viewer, IReadOnlySet<SeatId> aiSeats)`.
   - Parse each `BattleUnitView.Id` with `SubUnitId.TryParse` and encode it with `TacticalLossIds.Encode`. Throw `FormatException` for an ID that cannot be read.
   - `DisplayOrder` is the row's index in the view. Set `Carrier` from `EmbarkedOn`, and `IsMercenary`.
   - Build piles with `MapBoard.PileOf`. `LastSeen` is empty.
4. Add `BeatScript` with `static TurnPlayback ToTurn(BeatPlayback playback, int beat, BattleUnitBoard before)`. Read `src/renderer/gameplay/tacticalAnimationStart.ts` at the tag for the order of the stages and for what counts as content, and map:

   | `BeatPlayback` | `TurnPlayback` |
   |---|---|
   | `LeadMoves`, `OpposingMoves` | `Moves`, with the whole path |
   | `StrikeMoves`, `DropMoves` | `Flights`. Each returns only when its own `ReturnsToBase` is true. The infantry of a drop goes in `Landed`, and units carried by the flier in `Aboard` |
   | `ShotLines` | `Shots` with no owner, and `FromAir` when the line's style is the air strike |
   | `AirRemoved`, `RangedRemoved`, `MeleeRemoved` | `Losses` at the stages Air, Ranged and Melee |
   | `AirDice`, `RangedDice`, `MeleeDice` | The same dice lists |

   - `AgentWars.Core/Recordings/ResolutionPlaybacks.cs` maps the same facts of a recorded turn. Follow its choices.
   - A sub-unit that rides on one that marches gets its own `PlaybackMove` with `Carrier` set and the carrier's path, unless the beat already lists one. Without it, the cargo stays behind during the march and jumps at the end.
   - `PlaybackExtras.LostHexes` marks hexes at the melee stage only, and adds that stage's time. Use it for melee combat cells that have no die. A ranged or air combat cell with neither a shot nor a die gets no mark. Record that in `doc/ux/resolution-playback.md` as a difference from Electron if the reference draws one.
   - Do not change how strategic turns play.
5. Add `BattleOutcome.After(BattleView before, BeatPlayback playback)`, which gives the view as it stands after the beat that ended the battle. It removes the lost sub-units and those they carried, and moves the others, their cargo included, to where their last march or drop ended. Its `Beat` is one higher and its `EndReason` is set, so the header reads as it does after any other beat. It does not apply the beat's rubble, destroyed airports or lowered fortifications, because the host sends no final view. Record that in `doc/ux/resolution-playback.md` as a difference that lasts until the battle closes at once after the last beat.
6. `PlaybackScript.Create` throws when the two boards have different viewers. The caller skips the animation in that case.

### Tests

In `AgentWars.Presentation.Tests/Battles`:

- `BattleUnitBoardTests`: two sub-units of one parent get different IDs and stay apart, piles are ordered as on the world map, a carried sub-unit names its carrier, and a bad ID throws.
- `BeatScriptTests`: one test for each row of the table, a march of three cells glides through the middle cell, a strike flies out and back only when it returns, dropped infantry lands, cargo moves with its carrier, and an empty beat has no content.
- `BattleOutcomeTests`: losses, marches and carried sub-units. Where the data allows it, compare with a beat from `reference/battle-rules/beats.jsonl.gz`. Look at `AgentWars.Core.Tests/Support` for how that file is read before you write a reader.
- For every sub-unit in `reference/battle-rules/starts.jsonl.gz`, the type of the sub-unit equals the type of its parent, because `BoardUnit.Type` comes from the ID. If this is false, carry the type from the view in the stand-in ID and log the decision.

Also run `PlaybackScriptTests`, `PlaybackStageOrderTests`, `PlaybackWreckTests`, `RealTurnPlaybackTests` and `CoinOrderTests`. They must pass unchanged. Run the load check, because Godot files changed.

## Phase 4: Battle Texts and Decisions

**Goal:** every word and decision of the battle screen as tested pure code in `AgentWars.Presentation/Battles`.

### The Header

`BattleHeaderModel.Create(BattleHeaderInput input)`, with one input record. Sources: `src/shared/battleHeaderText.ts`, `src/shared/battleForceCounts.ts` and `src/renderer/chrome/battleHeader.ts`.

- AI-only battles are between two active AI seats, so Neutral never fights in them yet. The Neutral rows below are for the battles that come later, and cost only a test.
- **Title:** `Battle at (E8)`, or `Battle` with no code. The caption is the hex name as the world map's texts build it, with its flags.
- **Status:** these parts, in order and joined as in the reference:
  - `Beat N`.
  - ` (M left)` with `AiOnlyBeatLimit.BeatsLeft` and `LeftLabel`, for an AI-only battle with a limit. It is urgent by `AiOnlyBeatLimit.IsUrgent`.
  - ` · Tactical planning`, or ` · Tactical resolution` while a beat plays.
  - ` · Holding fire (q of 3 quiet beats)` when the streak is at least 1 and the battle has not ended. The 3 is `QuietBeats.ToEnd`.
  - ` · ` and the date from `TopBarModel.DateText`.
  - ` · The garrison defends in place` when the opposing side is Neutral.
  - ` · ` and the weather word, with its icon. Leave it out when the weather bonus is off.
- The `BattleView` holds no date, weather, names or beat limit. Take them from the newest world view that the client received, held or not. Leave the weather out when that view does not know the hex's weather.
- During a playback the number is already that of the next beat, as in the reference.
- **Force bar:** caption `Sub-units in battle`, the two names, the two counts with carried units included, and the lead's share, which is 0.5 when both counts are zero. Counts use digit grouping with the invariant culture.
- The caller gives the counts, because the bar keeps the numbers from before the beat until its playback ends. A side with fog counts only the sub-units that it sees.

### The End of a Battle

`BattleResultTexts.Of(reason, winnerName, beats, leftByThisClient)` gives the sentence. The winner is the one of the notice, with the display name that the rest of the interface uses. Never work it out from the units on screen. Reuse `AiOnlyBeatLimit.LimitSentence`, `ExitSentence` and `QuietSentence`.

| Reason | Sentence |
|---|---|
| `Elimination` | `{home name} wins the battle.` |
| `Mutual`, or `Elimination` with no winner | `All units destroyed.` |
| `Exit` | `Disengaged: both commanders left the battle.` |
| `Quiet` | `Disengaged: 3 beats passed with no fighting.` |
| `Idle` | `The battle ended with no orders left to carry out.` |
| `BeatLimit` | `The battle reached its maximum of {N} beats.` with the beats completed |
| null, after this client sent Exit Battle | `The battle was left.` |
| null in any other case | No sentence. The battle closes without a notice |

The beats completed are the beat number of the last view, because that beat resolved and ended the battle.

`BattleEndRules.For(reason, bool autoStart, bool leftByThisClient)` gives a `BattleEndStep`:

| Reason | Checkbox off | Checkbox on |
|---|---|---|
| `BeatLimit`, `Exit`, `Quiet` | `WaitForOk` | `TimedNotice`, 3,000 ms |
| `Elimination`, `Mutual`, `Idle` | `WaitForOk` | `LeaveNow` |
| null, after this client's exit | `WaitForOk` | `LeaveNow` |
| null in any other case | `LeaveNow` | `LeaveNow` |

`BattleNoticeClock` runs the timed notice. `Ok` leaves at once. When the checkbox is cleared during the wait, the notice stays until Ok, and that Ok starts no turn.

### Ready and Automatic Beats

- `BattleReady.Of(BattleReadyInput)` gives the existing `ReadyState`:
  - `Playback` mode and disabled while the battle opens, while a beat plays and while a result shows.
  - `AiThinking` mode with `ReadyState.AiWait(seconds, planning)` and disabled while the commander card of at least one party is `CommanderPhase.Planning`, as in Electron. `planning` is the number of those parties.
  - The same mode after the press, with a count of at least 1, until the next battle update.
  - `NextTurn` mode and enabled in every other case, so a scripted party or a missing mark never locks the button. The host accepts a press while a commander plans, and waits.
  - An enabled battle state carries a new `ReadyPress.NextBeat`, not `NextTurn`. Otherwise a click would reach `PlayedMatch.OnReadyChosen` as a turn Ready, and `AutoAdvance.ShouldPress`, which accepts only `NextTurn`, would press the turn's key. The existing `switch` in `OnReadyChosen` ignores a value it does not know, so `BattleWiring` listens to `MatchChrome.ReadyChosen` for `NextBeat` and calls `ReadyBeat`, and `PlayedMatch` needs no new arm. Add a test that `ReadyState.Of` and `AutoAdvance.ShouldPress` never give or accept `NextBeat` for a world-map input.
- `BattleExit.IsEnabled` is true whenever a battle is on screen and it does not open, play a beat, close or show a result. It stays true while commanders plan and after Ready was pressed, as in Electron.
- `BattleAutoAdvance.ShouldPress` has the battle's ID and beat as its key, and respects the checkbox and `AutoAdvanceHeld`. It does not wait for the commander cards, because a lost mark would then stop the match and the host waits for the commanders anyway. It must not share `AutoAdvance`'s turn key, or the first turn after a battle would not start.
- `BattleOfferAnswer.For(ImmutableArray<HexCell> offered, bool observing)` gives the first offered hex when the client observes, and null otherwise, which declines. It takes cells and not `BattleOffered`, because `AgentWars.Presentation` does not reference `AgentWars.Host`. `BattleHost` passes `offer.Offered.Select(row => row.Hex)` and sends the answer with `offer.TurnNumber`. Every Presentation type of this phase takes only Core and Presentation types, and no Host record. A client must always answer. Only an observer gets an offer between AI seats, and the host accepts an observer's battle requests only from its own process.
- `ViewAsDuringBattle` holds the seat to bring back. `OnNoticeOnly(current)` says whether to change to All sides and remembers the seat. It answers the same for a battle that is not open yet and for one whose viewer just lost sight of the hex. `OnClosed()` gives the remembered seat once.

### Tooltips

Add `ControlTipKind` values and texts for Exit Battle, the result's Ok, the timed Ok and the force bar. Take the texts from `src/renderer/chrome/controlTooltipText.ts` and the modules it imports: `aiOnlyResultOkTooltipText` and `aiOnlyTimedResultOkTooltipText` word for word. `exitBattleTooltipText` speaks of bringing back world-map orders, which an observer has none of, so use `Leave the battle and return to the world map. The button does nothing while a battle turn is resolving or playing back.` and record the difference until a human can fight. Add their rows to `doc/ux/control-tooltips.md`.

### Tests

One test class for each type above, with a theory row for every row of both tables. Include a limit of 30 at beats 24, 25, 30 and 31, an unlimited battle, a Neutral defender, the two zero counts, a checkbox cleared during the timed notice, a null reason with and without an own exit, a planning card before and after the press, and Exit Battle in each state.

## Phase 5: The Battle's Ground as Data

**Goal:** pure code for what lies on the battle cells.

### Steps

1. `BattleGround.Looks(BattleView view, ImmutableArray<HexCell> cells)` gives a `CellLook` for each cell of the surface.
   - The ground comes from the cell's frozen `Terrain`. Reuse the color and material functions that `AgentWars.Presentation/Map/BattleBoard.cs` uses, and move shared code instead of copying it.
   - Every cell of the view is explored, the margin cells included. The map proof fogs the margin, but the reference draws it like the rest, and battles have no fog on the ground.
   - Cells outside the view are `OffMap`. There are no owner borders and no home tint.
2. `BattleGround.Infrastructure(view)` gives `InfraMark` rows: airport, seaport, rubble, and the city disk for a named cell that is not rubble, as `InfraMarks.Close` does.
3. `BattleGround.Ticks(view)` gives `HexMarks` rows for fortified cells, with `FortificationTicks.MaxPerEdge` ticks and the owner's map color. Check the tick color against `fortificationTickColor(owner, true)` in the reference.
4. `BattleGround.UrbanSpots(view, surface)` gives hint spots for urban cells that are not rubble, with the placement that `Board/UrbanSpots.cs` uses. Extract the placement instead of copying it.
5. `AgentWars.Presentation/Lines/LinesNear.cs`: `Within(IEnumerable<GroundLine> lines, LatLng center, double radiusKilometers)` cuts each line into the runs of segments that come near the center, and keeps one more point at each end of a run. **This is needed for correct pictures and not only for speed.** The battle frame is azimuthal, so a segment between two points on the far side of the Earth can be drawn straight across the battle.

### Tests

- `BattleGroundTests`: the frozen terrain wins over the map's own, margin cells are explored, rubble replaces the city disk and the urban block, and tick colors match for a seat and for Neutral.
- `LinesNearTests`: a far line disappears, a long line becomes one short run, a line that passes twice becomes two runs, a long segment whose ends are both outside but which crosses the area stays, and a line across the antimeridian works. Feed a world-spanning line through `LinesNear` and `LineTiles.Build` with a battle frame, and check that no piece of it crosses the frame.
- Run `BattleAreaTests`, `CellLookTests`, and the classes that cover `UrbanSpots` and `LineTiles`.

## Phase 6: The Battle Scene

**Goal:** a Godot node that draws a battle view and plays a script. Nothing opens it yet.

### Steps

1. Add `IPlaybackMap` in `AgentWars.Godot/Play` with exactly what `TurnAnimation` calls: `PreparePlayback`, `PrepareSights`, `ShowMoment`, `EndPlayback`, `CoinBottomOf` and `IsMirrored`. Boards are `IUnitBoard`. `MatchMap` implements it and `TurnAnimation` takes it. Change only the types there, and leave `PlaybackRunner` alone. The battle uses its own `TurnAnimation`.
2. Let `MarkLayer` and `InfraLayer` take data without a `MapBoard`: `MarkLayer.Show(ImmutableArray<HexMarks>)`, and an `InfraLayer` entry that takes the close marks directly and keeps them shown. The `MapBoard` overloads call the same private code. Add a `MapScene.ShowBlocks` overload that takes spots by cell.
3. In `BattleLoader`, add `Load(BattleLoadRequest request, EngineGate gate, CancellationToken cancellation)`, where the request record holds the map, the pack, the `BattleView` and the relief. It reuses `BattleSurface.Build` and `TerrainImages.Create`, takes its looks and hints from `BattleGround`, and gives a `SceneContent` with no proof content. The proof's `Load` keeps its behavior, and both share one private method.
4. Give `MapDetails` the battle's lines and names:
   - Reading a map's line packs can take long on the global map. Keep one `Task<GroundLineData>` for the match, started on a worker when the first battle opens, and pass it in the `MapDetailSource` or in a new sibling record.
   - On the battle frame use `LinesNear.Within`, with a radius that covers the frame's corners.
   - Limit the city names to the cells of the battle. `CityNameTable.Spots` asks about the parent hex of a name, so filter the table's entries by cell.
   - Lines that arrive late simply appear. They never delay the opening.
5. Add `AgentWars.Godot/Battles/BattleMap.cs`, a `Node3D` that implements `IPlaybackMap`:
   - `Build(SceneContent content, LookBands bands, double turn)` makes the scene, its own `CameraRig`, and the layers for units, marks, infrastructure, playback, wrecks and details. It adds no lights and no `WorldEnvironment`, because two environments in one world conflict. It uses the bands of `MatchMap`.
   - `Show(BattleUnitBoard board, BattleView view)` draws the units and the ground marks. Rebuild a layer only when its rows changed.
   - `FitUnits(board)` uses `UnitFits.Of` with the living units, which pads by three hexes.
   - Configure the rig with the frame's width and depth, no wrapping and the view `wide`. `CameraLimits` then keeps the camera on the battle area, and zooming out ends at the whole area.
   - `_Process` does what `MatchMap._Process` does for one scene: columns, bands, hints, pixel size, coin facing, coin size, close detail and details. Extract shared steps into a helper when they would be copied. The detail level is always the close one.
   - Apply `PreferenceEffects` and the console shift as `MatchMap` does, again whenever `Settings.Changed` fires. A change of the relief option reaches the battle scene too.
   - Set the rig's `KeysBlocked` as the match does for its own rig, so that the camera does not turn behind the charts.
   - There is no input node, so clicks do nothing.

### Tests

The new logic here is small. If a helper decides something, put it in Presentation and test it. Run the existing classes for `InfraMarks`, `FortificationTicks`, `CityNameTable` and `CameraLimits`, then the load check. Confirm that the build has no warnings and that no file passed 600 lines.

## Phase 7: Room in the Match Screen

**Goal:** refactors that let the battle plug in. The player sees no difference.

### Steps

1. Move the Ready state, its clock and the automatic press out of `MatchChrome` into `AgentWars.Godot/Play/ReadyControl.cs`: `_ready`, `_askedTurn`, `_waited`, `_shown`, `TickReady` and the press in `_Process`. Give it `Func<ReadyState?>? Battle`. When that returns a state, the control shows it, does not press for the turn, and does not enable map input.
2. Leave `_chimes.Feed` as it is. The ready chime sounds only in `ReadyMode.Ready`, which an observer never has, so a battle makes no chime.
3. Move `FrameUnits`, `FocusOn` and `Frame` of `MatchMap` into `MatchMapFraming.cs`, then add to `MatchMap`:
   - `LookBands Bands`, for the battle scene.
   - `SetCovered(bool covered)`, which hides the scene and the `InspectionLayer`, sets `ProcessMode` to `Disabled` for the terrain, the rig and the input, and makes `_Process` return early. Do not hide the `MatchMap` node itself, because the lights are its children. A disabled node also gets no `_UnhandledInput`.
   - Covering takes `MapDetails` out of `MapMeasurement.LoadingGroup`, and uncovering puts it back when it still loads. Otherwise a screenshot in a battle would wait for it forever.
   - `GlideToward(HexCell cell)`, which uses `FitTo` without `keepZoom`. `CameraRig` is at its line limit, so tell from the pose when the glide has finished, or extract first.
4. In `TopBar`, add `SetBattle(Control? header)`. With a header it hides the sides, View as, the readouts, the date block and the spacer, puts the header between the menu button and Settings, and uses the battle colors. With null it restores all of them. The menu, Settings and Help buttons stay the same nodes, because `GameMenuHost` and the settings dialog hold them.
5. Add `#17141F` and `#4A3247` to `ChromeColors` with names that say what they are for.
6. Add a small `HeldReports` class in `AgentWars.Godot/Play` that keeps the arguments of a `MatchReports.OnView` call and makes the call later. `MatchReports` itself does not change. Electron holds the whole update of the turn, so the Reports entry and the toast both wait until the battle closes.

### Tests

`ReadyStateTests`, `ReadyChimeTests` and the top bar classes pass unchanged. Run the load check. In review, compare the moved code with the old code line by line, because no automated test covers these nodes.

## Phase 8: Battles Open, Play and Close

**Goal:** an observer watches a whole battle, reached through launch options. In this phase a battle that ends returns to the world map at once.

### Launch Options

Add `ai-only-battles=none|balanced|unbalanced|random` and `beat-limit=20|30|40|50|100|unlimited` in a new `AgentWars.Presentation/Map/BattleLaunchOptions.cs`. It holds the values, reads them, and checks the clashes in one place. `MapLaunchOptions` gets one property for it and one call, so that another option can be added beside it without a conflict.

- The values equal the console's (`AiOnlyBattleModes`, `AiOnlyBeatLimit`). Their `FromStored` methods hide bad values, so check the text against the known names first. A bad value is a problem and is ignored.
- `beat-limit` without a mode other than `none` is a problem and is ignored.
- Both need `match=`. Without it they are a problem and are ignored, because the New game button resets the options of the new-game screen.
- Both clash with `recording=`. `ai-only-battles` together with `measure=` is a problem and is ignored, because a battle would cover the views being measured.
- They reach the match through `LobbyOptions`. Add its two fields and the mapping of phase 10, step 1 now. Put them in with `LobbyModel.WithOptions` where `GameClient` builds the model of `match=`, just before it calls `BeginStart`, and not inside `BeginStart`. A match that the player starts later from the new-game screen must follow that screen and not the launch option.
- With `match=`, `observe=on`, `screenshot=` and a mode other than `none`, the client starts turns by itself and takes the picture when the first battle has played one beat and waits for the next. The automatic presses, for beats as well as turns, stop after that beat until the picture is taken, because `MapScreenshot` waits for 30 settled frames and an empty loading group. A battle that ends with its first beat does not count, and the client goes on to the next one. When turn 40 comes without a picture it fails through `HasFailed` with exit code 1 and says so.

### `BattleHost`

In `AgentWars.Godot/Battles/BattleHost.cs`. `PlayedMatch` makes it and forwards to it. `PlayedMatch` has about 40 free lines and the other session also edits it, so move nothing there. It needs only the construction of the host and its `Func`s, one call in the `default` arm of `ReadUpdates`, one call in `_Process`, one in `_ExitTree`, and a `Queue` method that both `Enqueue` statements call instead. That method gives the `PendingView` to the runner, or to `HeldViews` while the host is active. Put the rest of the wiring (key blocking, hex tips, relief, busy flags) in a new `AgentWars.Godot/Battles/BattleWiring.cs`, so that `PlayedMatch` stays under 600 lines with room for the other session's lines.

1. **Offers.** On `BattleOffered`, send `BattleOfferAnswer.For(...)` at once.
2. **Queue.** `BattleArrived` items wait in order. The host is active from the first item until the battle has closed.
3. **View as.** When a notice without a view arrives for a battle that has not ended, use `ViewAsDuringBattle` and observe All sides at once. The view that follows opens the battle, or refreshes it without an animation when it is already on screen. The battle stays as it is in between. When the battle ends before that view, bring the seat back and close.
4. **Opening.** Wait until `PlaybackRunner.Busy` is false, so that the turn finishes playing on the world map. Then:
   1. Capture the strategic camera and glide toward the hex.
   2. Load the scene on a worker with `BattleLoader`, through the `EngineGate`.
   3. When both are done and the battle has not ended meanwhile, build the `BattleMap`, cover the strategic map, make the battle camera current, show the header's place and hide the build markers.
   4. When the checkbox is on, fit the living units. Otherwise show the whole area.
5. **Beats.** An item with a playback plays through `BeatScript`, `PlaybackScript` and `TurnAnimation`, with the dice chips placed by the battle map. Then show the new board, and fit the units when the checkbox is on. An item for the same beat, with no playback, or with a viewer other than the one on screen only refreshes the board.
6. **Ready.** The button (its `ReadyPress.NextBeat`, heard by `BattleWiring`) and the automatic press call `ReadyBeat` with the beat of the view on screen. `MatchSession` gets `ChooseBattle`, `ReadyBeat` and `ExitBattle` in the style of `Ready`.
7. **Ending.** When the ending item has a playback, play it with `BattleOutcome.After` as the board after it, then close. Without one, close. An ending that arrives before the battle opened cancels the load and the glide and closes at once.
8. **Closing.** Remove the battle map, uncover the strategic map, restore its camera, file the held report with its toast, show the held views and bring back the chosen View as seat. When the checkbox is on, call `FrameUnits` directly: `AutoFrameGate` was already used up for this turn and would not fire. When the next battle follows at once, close the first one fully before opening it, and keep the report held while a seat of the newest view is `InBattle`.

### The Rest of the Interface During a Battle

- **Scale bar:** `MapScaleBar` reads the battle map's meters per pixel.
- **Hex tips:** `MapHover` keeps its last hex when its input stops, so `HexTips` returns nothing during a battle.
- **Minimap:** its rectangle stays that of the covered world camera, which the glide left at the battle. The inspection keys do nothing.
- **Messages and chat:** `MatchMessages.Process` and `MatchChat.Process` get `busy` while a battle opens or plays a beat. A message window may show between beats, as in Electron.
- **Status line:** `ConsoleFrame.Show` reads the seats of the last view shown, which is old during a battle. Give it the seats of the newest view received, and compare the wording with the reference's status line for a battle.
- **Relations and statistics** are not views. They are taken at once, as today.

### Views During a Battle

`ViewArrived` and `MatchFinished` that come while the host is active are held. Hold the whole `PendingView`, so that members added to it later come along. A new view replaces the held one only when both have the same turn and viewer and neither has a playback, a report or a birth. Show the held ones in order when the battle closes. A match result therefore never opens over a battle.

The view of the opening turn is shown on the world map before the battle opens. When it lists a seat as `SeatPhase.InBattle`, its report goes to `HeldReports`.

### Failures

- **The scene cannot be loaded.** Log it, toast `The battle could not be shown.`, send `ExitBattle`, and close when the ending notice comes. The match must go on.
- **A request is refused.** The existing toast shows. Return Ready to the state before the press.
- **Exit Battle crosses a beat or the end.** The beat that resolved plays first, and then the battle closes. A `NotInBattle` refusal after the own exit, or after the battle ended, is ignored without a toast. Look at what `RequestRefused` carries to tell it apart.
- **The match is left during a load.** `PlayedMatch._ExitTree` disposes the elevation pack at once today. Cancel the load and use the pattern of `MapLoader.DisposeWhenIdle`, so that a worker never reads a disposed pack.
- **The connection closes.** `MatchStopped` shows over the battle as it does over the map.

### Tests

- A new `BattleLaunchOptionsTests`: every value, every bad value and every clash, read through `MapLaunchOptions.Parse`. The other session edits `MapLaunchOptionsTests`.
- Put the rule for replacing held views in Presentation as a generic `HeldViews<T>` that gets the facts it compares, because `PendingView` is a Godot project type. Test it: replacement, different turns, a view with a playback, and a match result last.
- In `LobbyOptionsTests`: untouched options still give `BattleSettings.Off`, and a chosen mode reaches `MatchSettings.Battles` with `HumanBattles.Off`.
- Run the load check.

**Documents:** the launch options in `AGENTS.md`, in the option lists and the table.

## Phase 9: Header, Exit Battle and the Result

**Goal:** the controls of the battle screen. Write their document first.

### Steps

1. Write `doc/ux/tactical-battle-controls.md` with the headings that `doc/ux-specification.md` asks for. Start from the reference's document of the same name and cover only what this milestone builds. List what waits for battle interaction under Known Deviations. Add its row to the routing table of `doc/ux-specification.md` and to the element table of `doc/README.md`.
2. `BattleHeader` draws `BattleHeaderModel`. The sizes come from `static/frameChrome.css`, lines 248 to 408:
   - **Place block:** at most 430 px wide with padding 0 14 and gap 4. The title is 13.5 px and bold. The caption is 11.5 px, muted, and cut with an ellipsis. The beats left turn `#B91C1C` when urgent (`ChromeColors.Attack`).
   - **Force bar:** centered in the window and 320 px wide, or 160 px without words and caption when the window is 1,099 px or narrower. The caption is 10 px in capitals, the counts are 13 px bold, the track is 8 px high with radius 4, and each side has an 8 px dot. The lead's fill has a 2 px light right edge, which is left out at shares 0 and 1. Colors come from `SeatPalettes.Of(owner).Bar`.
   - **Exit Battle:** beside Settings, 30 px high, with its icon and a 12 px label.
3. Exit Battle follows `BattleExit.IsEnabled`: disabled while the battle opens, plays a beat or closes, hidden while the result shows, and enabled otherwise, also while commanders plan and after Ready was pressed. One press sends one request. Escape does not press it.
4. `BattleResultDialog` uses `ModalDialog`: the sentence and `Ok`. It blocks the map and the chrome behind it. Escape does not close it. Close the Settings dialog and the game menu when it opens, and add it to the `Func`s that block `ChartsHost`, `GameMenuHost`, `ForcesTabHost` and `MatchChat`.
5. Connect the end in `BattleHost`. After the last playback ask `BattleEndRules`, and then leave at once, show the timed notice, or wait for Ok. The battle stays on screen until it is left. Ok never presses Ready while the checkbox is off.
6. The winner comes from the notice. With the checkbox on, the world map's Ready takes over when the battle has closed, and its own turn key starts the next turn.

### Tests

The rules were tested with their types. Add cases for whatever this phase moves into Presentation, such as when Exit Battle is enabled. Run the load check.

**Documents:** `doc/ui-style-guide.md` (battle colors), `doc/ux/top-bar.md`, `doc/ux/input-map.md`, `doc/ux/console.md` and `doc/ux/resolution-playback.md`.

## Phase 10: Options on the New-Game Screen

**Goal:** the player can turn AI-only battles on.

### Steps

1. `LobbyOptions` has `AiOnlyBattles AiOnlyBattles` with the default `None` and `int? BeatLimit` with the default `AiOnlyBeatLimit.DefaultLimit`. `ToMatchSettings` gives `BattleSettings.Off` for None, whatever the remembered limit is, and otherwise the mode, the limit and `HumanBattles.Off`. Phase 8 added these. Check them here.
2. `LobbyOptionTexts` gets the order of the modes (Default, Unbalanced, Random, None) with `AiOnlyBattleModes.Label`, the beat limits (`20 beats` to `100 beats`, then `Unlimited`) and both tips from the reference (`aiOnlyBattlesSelectTooltipText` is the first). Keep them in one block of their own.
3. In `GameOptionsPopover.Victory`, replace the two unavailable rows with working controls. When the mode is None, Beat limit shows `Unlimited` and is disabled, and the chosen limit is remembered. Keep `Other()`, the Sight cues row and `Unavailable` as they are.
4. In `MatchTabModel`, the two rows show the values in force with the same tips. They stay read-only. The host already accepts a change during a match, and the control for it comes with battle interaction.

The reference starts with Default, and the port starts with None. That is the user's decision. Record it as a deviation in `doc/ux/new-game-dialog.md`.

### Tests

`LobbyOptionsTests`: the default equals `BattleSettings.Off`, None with a limit of 50 still equals `BattleSettings.Off`, each mode and limit maps correctly, and the limit is remembered when the mode goes to None and back. Extend the classes of the option texts and of the match tab. Run the load check.

**Documents:** `doc/ux/new-game-dialog.md`, `doc/ux/settings.md`.

## Phase 11: Bring the Documents Up to Date

Each earlier phase updated the documents that it made wrong. This phase covers the rest. Search `doc/`, `README.md` and `AGENTS.md` for `battle`, `tactical` and `G5`, and read each hit.

- `doc/devleopment-plan-godot-v2.md`:
  - The status and the G5.1 row. Exit, the result and watching AI-only battles moved here from G5.2, so change that row too.
  - The note **Before G5 and G6**, which says that every client match has battles off.
  - A note beside "Battles beat by beat, which wait for G5": recorded battles are in neither G5 milestone and need one of their own after G5.2.
  - The three tactical documents: one exists now, and the other two come with their screens.
- `doc/architecture-v1.md`: the status, the Battles section and the client's battle scene.
- `doc/multiplayer-v1.md`: what an observer sees during a battle, including the change to All sides.
- `doc/combat-rules-v4.md`: only the lines that say the client has no battle screen.
- `doc/ux-specification.md` and, in `doc/ux/`, `modes-and-transitions.md`, `map-surface.md`, `resolution-playback.md`, `game-menu.md` and `replay-panel.md`.
- `README.md`, `AGENTS.md` and `doc/README.md`: the status lines. Another session edits these too, so change only the sentences about battles.

Record these differences from Electron, with their reasons:

- AI-only battles start as None.
- A View as seat that cannot see the hex changes to All sides for the battle. A seat that sees it keeps its own fog.
- The camera glides on the world map while the battle loads, and then the scene changes.
- Tooltips, the T key, selection and beat reports in battles wait for battle interaction.
- The automatic press does not wait for the commanders' cards, because the host waits for them.
- A side with fog sees only its own share of the sub-units, also in the force bar and in the playback. Electron's battles have no fog.
- The tooltip of Exit Battle leaves out the world-map orders, because an observer has none.
- The list of units destroyed in battle is missing from the turn report, because the host does not send it. It waits for battle interaction.
- Leaving a battle does not stop the model calls that are still running. The host drops their plans. Electron cancels them.
- The Settings dialog shows the two battle options but does not change them during a match.

**Check:** `dotnet test AgentWars.Guardrails.Tests`. Follow the links you added.

## Notes for the Later Stages

These are not tasks for the implementation phases. Keep all output in the scratch folder.

- A quick way to see a battle:

  ```powershell
  & $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=4 observe=on seed=1 ai-only-battles=balanced matches=$SCRATCH/matches screenshot=$SCRATCH/battle.png
  ```

- Worth trying by hand: the checkbox on and off, Exit Battle in both states, a short beat limit, View as a side that cannot see the battle, leaving the match while a battle loads, changing the relief in a battle, a window narrower than 1,100 px, and a global match, where the lines take longest to read.
- Compare the header, the result notice and the ground with the Electron game side by side.
- An ordinary match with no new option must look and play as before. Check that first.

## Risks

| Risk | Where it is handled |
|---|---|
| The match stops because nobody answers an offer or a beat | Phase 4 always answers, and phase 8 covers every failure |
| A far road or border is drawn across the battle | `LinesNear`, with a test |
| The battle's light differs from the map's, or doubles | One environment, with the bands shared |
| A worker reads the elevation pack after the match was left | Phase 8, Failures |
| The next turn does not start by itself after a battle | Separate keys for beats and turns, with a test |
| A refactor changes ordinary matches | Phases 3 and 7 keep the existing tests unchanged |
| A conflict with the session that builds saved matches | **Working Beside the Session That Builds Saved Matches** lists every shared file, and phase 1 merges first |
| A battle update without a playback, as after a load, stops the client | Facts to Rely On, phase 1's test of an end with no last beat, and phase 8, step 5 |
| A watcher with fog is told of the wrong winner | The notice carries the winner |
