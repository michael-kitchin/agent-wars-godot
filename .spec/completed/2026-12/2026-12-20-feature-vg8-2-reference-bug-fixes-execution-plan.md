# Execution Plan: Reference Bug Fixes (G8.2)

This plan fixes the bugs that the port copied from the Electron game on purpose. They are the 13 entries of **Reference Bugs Kept Until the End of the Port** in `doc/combat-rules-v4.md`, plus three found later. Bug 14: an AI side's ferry order in a battle is replaced by an automatic strike. Bug 15: the `plan_route` tool tells a commander that an airport it can't see was destroyed. Bug 16: an AI side's planning of a landing or boarding tells it that a seaport it can't see was destroyed. Below, "bug N" is the entry with that number.

The branch is `feature/vG8.2-reference-bug-fixes`. Decisions are in `.spec/2026-12-20-feature-vg8-2-reference-bug-fixes-decisions.md`, and its **User** rows win over this plan.

## Before You Start

### Rules for Every Phase

- Check `git branch --show-current` first. Stop and report when it isn't the branch above.
- Follow `AGENTS.md` and every file in `.cursor/rules/`. The ones most often missed:
  - Every type and member gets an orienting comment: Purpose, When to use, Expected outcome, Exceptions (rule 04). Tests too.
  - At most 6 parameters (rule 10). Aim for 600 lines in a file and never pass 1,000 (rule 09). `HostedMatch.cs` has 593 lines, `BattleRunner.cs` 595, `BattleReplyOrders.cs` 598 and `ReplyOrders.cs` 646, so put new logic in new small files.
  - No type named Utils, Manager, Helper or Service (rule 14).
  - No phase number, run number or decision label in code, tests, `doc/` or commit messages (rule 12). Say "the ranged stages of the playback", not "bug 8" or "Phase 14".
  - Commit and push only when the stage that runs you allows it (rule 11). Never stage this plan. Never run `git stash`.
- Each phase is one commit that holds the fix, its tests and its documents. Finish a phase before you start the next.
- The documents of a phase include the entry of its bug in the list of `doc/combat-rules-v4.md`. Rewrite that entry in the past tense in the same commit (what the reference does, what the port did, what it does now and where), so that no entry says the port copies a bug it no longer copies. The list keeps its old heading and its introduction until Phase 20, which renames and corrects them.
- Draw random numbers only through the host's interface, in the same order as before. A fix may change how many draws a rule makes only where this plan says so.
- `AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot.
- Fix only these 16 bugs, with one exception that the user allows: where an AI side plans with something it can't see, a *small* fix of the same kind, with a test, may be made without asking. Each such fix gets a row in the decisions log, a test, a line in the list in `doc/combat-rules-v4.md`, and a place in the report. A larger fix, a rule change, and every other bug of the reference are not made: add them to the report and to **Open Reference Bugs** in `doc/combat-rules-v4.md`, and ask. Fixing one more place of that kind that the plan names (the sealift briefing in Phase 10) is already allowed.

### Testing

- Run only the targeted tests that the phase names. A later stage runs every suite, so don't plan or run a baseline, a full suite, `TwoProcess` tests or smoke tests.
- `dotnet build` must show no warnings. Read its result before you trust `--no-build`.
- When `AgentWars.Host.Tests.exe` can't be copied (MSB3021), add `-p:OutDir=F:/Projects/Personal/agent-wars-godot-map/AgentWars.Host.Tests/bin/alt/` to both the build and the test command. That folder is ignored by Git.
- A new test waits for a condition and never for a fixed time. It uses port 0, its own `TemporaryFolder` and `Path.Combine`, doesn't depend on test order, and passes on Windows and Linux.
- Never drop a test, an assertion or a compared case to make something pass. A test that pins a bug is rewritten to pin the corrected rule.
- Tests known to fail on `main` are in `.spec/known-test-failures.md`.

### Safety

These rules bind every phase:

- `../agent-wars-public` is read-only. Exporting new golden data from it means building a compiled copy in a scratch folder, as `reference/README.md` describes. Never edit the clone. This plan needs no new export, and **no file in `reference/` changes**.
- No test calls a real model, and no key is read, logged, saved or written into a test. Model-led behavior is tested only against a server on this machine.
- Recordings and match files are the user's private data. Use only copies, never read or quote prompts, replies or messages from them, and never commit them or their paths.
- Every run of the Godot client, for any purpose, starts with `APPDATA` and `LOCALAPPDATA` set to scratch folders for that one process, so that the user's own game settings are never read or changed. Its log then says "No settings file yet".
- `F:\Data` is read-only, and nothing may depend on it.
- Never open, build in or write to `../agent-wars-godot`. Temporary files go in the scratchpad. Host runs pass `--matches` with a temporary folder. Stop only processes that you started, by process ID.

### Working Beside the Network Session

`feature/vG6.1-network-play` merges to `main` before this branch does.

- Leave `BattleConsultations.cs` alone, add nothing to `PlayedMatch.cs` (589 lines), and don't touch the listener, the connections, the protocol or `SeatRequests`.
- Keep changes to `BattleRunner`, `BattleHost` and other shared files to a few lines. Report any new overlap as a question.
- These files change on both branches, which is allowed. Edit them where a phase says so, change only those lines, and settle any conflict when `main` is merged in:

  | File | This plan | The network branch |
  |---|---|---|
  | `AgentWars.Core/Battles/Beats/AiOnlyBeat.cs` | Phase 11, one line near line 41 | The end reasons, from line 88 |
  | `AgentWars.Presentation/Panels/TopBarModel.cs` | Phase 17, the turn and the date, lines 176 to 190 | The seat chips, from line 216 |
  | `AgentWars.Host.Tests/Sessions/HostSessionCargoTests.cs` | Phase 5, one test and the class remark | The scene helpers move to `CargoScenes` |
  | In `doc/`: `combat-rules-v4.md`, `multiplayer-v1.md`, `architecture-v1.md`, `ux/new-game-dialog.md`, `ux/top-bar.md`, `ux/tactical-battle-controls.md`. Also `README.md` and `AGENTS.md` | Several phases | Other passages |

- Don't merge or copy its commits before they're on `main`.
- It raises the match file format from 8 to 9. This branch doesn't change the format, no test pins the version, and old files must still load.
- After its merge, rules about how a seat's orders are read use `MatchState.IsHuman`, not `CountsAsHuman`. The fixes here keep the `IsHuman` calls they find.

### Naming the Differences From Electron

The parity tests compare the port with results exported from the running Electron game. A fix makes some of them differ. Each difference is named, and everything else must still be equal.

There are two ways, and each phase says which one applies:

1. **Give the test Electron's input.** When the old behavior can be written as an input, such as another map table, a certain die or a draft without one row, the test passes that input to the corrected code, and the whole result must still equal Electron's. This is the stronger check, because the rest of the turn stays compared. The test also counts how often it had to.
2. **List the difference.** When the old behavior can't be an input, the test lists the exact differences. The list is checked both ways: a difference that isn't listed fails, and a listed one that no longer appears fails.

**The lists below were measured, not guessed.** The planner built each fix in scratch clones and ran the parity tests. You can't use those clones, and you don't need them. So for every fix:

- Write the list into the test *before* you run it, from this plan and from the recorded facts that the phase names.
- Then run the test. It should pass.
- **If you have to change a list, that's a finding.** Don't copy in whatever fails. Find the cause in the reference's facts, write it in your report, and change the list only when the fix itself explains the difference. Otherwise your fix is wrong.

What was measured and what wasn't:

| Bugs | What was tried |
|---|---|
| 1, 2, 3, 5, 6, 11, 12 | The fix, with the parity tests of `AgentWars.Core.Tests` |
| 4 | The fix for both paths, with a simpler version of the model path than this plan asks for |
| 7 | The fix, with a line by line comparison of every changed prompt and table |
| 8 | The fix, with the whole of `AgentWars.Presentation.Tests` |
| 13, 14 | The fix, with every battle and draft test |
| 9, 10 | Only read. No parity test compares these texts |
| 15 | The fix, with the tool, consultation, talk and battle match tests: no difference |
| 16 | Only read. The cases that change are found by running, as Phase 10 says |

The planner also ran the whole Host suite without `TwoProcess` on all of these fixes together. Seven of its 754 tests failed, and each phase below names the ones it changes. Two of them only depend on how fights end (Phase 2). The other five pin a bug and are rewritten: one in Phase 5, and one in each of Phases 11 and 12 that runs over both transports.

The plan's reviewer then rebuilt the fixes of bugs 2, 5, 6, 7, 12 and 15 in a separate clone, with the texts of Phase 9, and compared every difference with the lists below. Every listed case agreed. The review added the exact values in Phase 9 and some test classes that the lists had left out. The lists of Phases 2, 4, 5, 13, 14 and 15 were measured once, by the planner, so the step "To confirm it from the facts" matters most there.

## Phase 1: A List of Differences That Is Checked Both Ways

**Goal:** one small type in the test support that the later phases share.

1. Add `AgentWars.Core.Tests/Support/NamedDifferences.cs`, an internal static class, and a record `NamedDifference(string Bug, string Text)`.
   - `NamedDifferences.Check(IReadOnlyCollection<string> found, params IReadOnlyList<NamedDifference> expected)` compares the two as multisets, ordinal.
   - It fails when a found text isn't expected: "Not explained by any corrected bug: …".
   - It fails when an expected text wasn't found: "No longer differs: … ({Bug})".
   - It lists at most 20 of each, whole, with the total counts.
   - `Bug` is a short description, such as "a defender that a strike just destroyed keeps its weather tags".
2. Add `NamedDifferencesTests` beside it: equal lists pass, an unexplained difference fails, a listed one that's gone fails and names its bug, and the same text twice isn't the same as once.

Texts must hold both values ("port …, reference …"), so a list pins *how* a case differs. Where an existing comparison cuts its texts short (`Take(3)`), give the check the whole text and cut only in the message.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~NamedDifferencesTests"`.

## Phase 2: The Origin Bonus on Regional Maps (Bug 1)

**Rule:** a unit gets the origin bonus where the hex's majority area is its own area. On a region that's an ID such as `FR:Normandie`, and on the global map it's the country, as before.

### Code

- `AgentWars.Core/Combat/HitNumbers.cs`, `OriginBonus`: read `map.MajorityAreas` in place of `map.MajorityCountries`.
- `AgentWars.Core/CommanderTools/UnitBonusFields.cs`, `OriginAmount`: it already holds the right rule. Make it call `HitNumbers.OriginBonus`, so there's one rule.
- `GameMap.MajorityCountries` then has no user in the product. Remove it, its line in `GameMapLoader`, and `MajorityAreas.BuildCountries`. The counting is in the private method `MajorityAreas.Majority`. Make that `internal`, so that the test support type below can call it with the country names of `map.BirthCountries`, as `BuildCountries` does today. Don't copy the counting. `HexPlacesTests` uses the keys of the removed table, so point it to the same support type.

Battles already follow the right rule (`BattleHitNumbers.OriginBonus`), and so do the estimates that a commander gets.

### Tests

- `HitNumbersTests`: add a regional case. A unit born in an area gets 2 on Low and 4 on High on a hex of its own area, 0 on a hex of another area of the same country, and 0 with the bonus off. Keep the global case.
- One test that the strategic number, `BattleHitNumbers` and `UnitBonusFields` agree for the same regional unit and hex.

Two Host tests fail because regional fights now end otherwise. Neither tests the origin bonus:

- `BattleOptionsTests.ThreeAiSeatsWithAiOnlyBattlesFightABattle` needs a seed whose match has a battle within ten turns. Change `BattleSeed` from 27 to **7**. It gives a battle on turn 8 with this fix alone and with every later one, and it was the only such seed from 1 to 60.
- `StatisticsRecordingTests.AMercenaryDismissedDuringPlanningIsOneLoss` turns a hired unit Neutral in a hex of its former side. They now fight with other numbers, and the seat loses a second unit. Put the hired unit alone in a controlled hex that no other unit can reach or shoot at, so that only the dismissal can be counted. Don't change the expected 1.

### Differences From Electron: None, by Input

Add `AgentWars.Core.Tests/Support/ElectronOriginMaps.cs`. It returns the map `with { MajorityAreas = <the country majorities> }`, kept in a cache per map, because that's the table Electron compares with. Pass that map **only to the call that resolves the turn** in:

- `ExportedTurnTests`, `ReplayedTurnTests` (both the resolve and the resumed melee), `RecordedTurnTests`
- `ExportedAiTurnTests` at its resolving calls, which `ExportedTalkTurnTests` and the battle match turns share
- `ExportedOfferTests`, `ExportedSealiftTurnTests`

Prompts, tools and battles keep the real map.

**Measured:** with this input all 245 parity tests passed. Without it 13 failed: seven of `ReplayedTurnTests`, and `ExportedTurnTests`, `ExportedAiTurnTests`, `ExportedTalkTurnTests`, `ExportedOfferTests`, `BattleMatchTurnTests` and `BattleMatchPlayedThroughTests`. Use that to confirm that the input matters.

### Documents

Remove the note about the disagreement in `doc/ai-tools.md` (Naming a hex), and correct the origin bonus text in `doc/combat-rules-v4.md` §4.9. Search for `MajorityCountries` in `doc/`.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~HitNumbers|FullyQualifiedName~HexPlaces|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~ExportedTurnTests|FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~ExportedTalkTurnTests|FullyQualifiedName~ExportedOfferTests|FullyQualifiedName~ExportedSealiftTurnTests|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~BattleMatch|FullyQualifiedName~UnitBonus|FullyQualifiedName~Estimate"`, and on `AgentWars.Host.Tests` `--filter "FullyQualifiedName~BattleOptionsTests|FullyQualifiedName~StatisticsRecordingTests"`.

## Phase 3: The Weather Tags of a Destroyed Defender (Bug 2)

**Rule:** a defender that an air strike just destroyed still fires back once, with its own acclimation tags, as every other shot has them.

### Code

- `AntiAirFire.Roll` and `RollNumbers.Ranged` (both in `AgentWars.Core/Combat`): drop the parameters `killed` and `withoutTags`.
- `AirStrikes.AgainstUnits` is the caller that passes `killed`. Keep which unit fires and when.

### Tests

Add a case to the air strike tests: an armored defender born in a cold place, in snow, is destroyed by the strike and fires back with the same hit number as one that survives. Compute the number by hand from `CombatValues` and the weather table, and write the sum in a comment.

### Differences From Electron: Five Shots and What Follows, Listed

Only the number that a shot must roll under changes. The planner measured that the draws of the five listed shots don't change and that no later draw of those turns differs. In general a shot that now hits ends the loop earlier, so the defenders after it no longer draw and the later draws of the turn shift. If your run shows a case like that, it is a finding: report it, and compare that turn by listing its differences, as Phase 4 does for its draws.

`ReplayedTurnTests.AirStrikesHitAsInTheReference`, dice rows (`antiAir` rolls, all by armor):

| Turn | Row | Owner | Hit number | Face | Hex |
|---|---|---|---|---|---|
| `fog-off` turn 3 | 1 | `opponent3` | 12, not 9 | 16 | `812d7ffffffffff` |
| `fog-off` turn 7 | 6 | `opponent4` | 10, not 7 | 6 | `81677ffffffffff` |
| `fog-on` turn 3 | 1 | `opponent2` | 12, not 9 | 12 | `812d7ffffffffff` |
| `fog-on` turn 4 | 2 | `opponent2` | 12, not 9 | 15 | `812d7ffffffffff` |
| Exported case 6 (seed 1006, global) | 1 | `human` | 12, not 9 | 16 | `81593ffffffffff` |

- The shot on `fog-on` turn 3 now hits. So the losses of that turn have one row more, `a1-a1|opponent|812d7ffffffffff`.
- `RecordedTurnTests.EveryRecordedTurnEndsAsRecorded`, only `fog-on` turn 3: the unit `a1-a1|opponent|8120bffffffffff` is missing at the end (76 units, recorded 77). As a result, three hexes in the intel of `opponent` are `stale|3` and not `visible|4`: `810b3ffffffffff`, `81217ffffffffff` and `812cbffffffffff`. The test reports the missing unit twice, because it compares the turn in two ways.

**How it was obtained:** the fix alone, with every other test equal. **To confirm it from the facts,** look at each listed shot: the shooter is armor, its hex has weather that slows its fire, the shooter is acclimated, and the same strike destroyed it. No other recorded shot may have all four.

### Documents

`doc/combat-rules-v4.md`, where §4.1 and the port's notes describe fire from a destroyed defender.

**Verify:** `--filter "FullyQualifiedName~AirStrike|FullyQualifiedName~AntiAir|FullyQualifiedName~RollNumbers|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~ExportedTurnTests|FullyQualifiedName~CrowdedTurnTests"` on `AgentWars.Core.Tests`.

## Phase 4: Fire at an Air Drop (Bug 3)

**Rule (the user's decision):** each defender that can shoot rolls a normal d20 against an air drop, in the usual order, until one hits. When all miss, the infantry lands on the defended hex.

### Code

- `AirDrops.Drop`: call `AntiAirFire.Roll` without `raw: true`. Then remove the parameter `raw` and `DieRolling.RollRaw`.
- Read what happens when infantry lands beside living defenders, and test it: both stand in the hex and fight in the melee of the same turn. Check this in `AirDrops` and `TurnCombat` before you write the test. If the code assumes an empty hex anywhere, report it.
- `DieRoll.Face` may stay a `double` when the exports and the match file read it. Don't change the stored format.
- Battle drops (`BattleAirDrops.ShotDown`) already roll a d20. Don't change them.
- Correct the comments that describe the old rule: `AirDrops` (line 21), `DieRoll` (lines 44 and 96) and `AirDropsTests` (line 99).

### Tests

`AirDropsTests` pins the bug in three places. Rewrite them, with a scripted random source:

- The first defender misses and the second hits: the air unit and its infantry are lost, and two draws were made.
- All miss: the infantry lands, with one draw for each defender that can shoot.
- A defender with weapon range 0, or one that sits out, makes no draw.
- The face is a whole number from 1 to 20.

### Differences From Electron: None, by Input

Electron's raw number is always below the hit number, so it equals a certain hit. Add `AgentWars.Core.Tests/Support/CertainDropFire.cs`, an `IRandomSources` that wraps another one:

- It reads the recorded dice of the turn. An `antiAir` roll with a face below 1 is a shot at a drop.
- It finds the index of that number in the recorded combat draws. It counts from `stream.SkippedDraws`, and it fails when a face isn't found exactly once.
- At those indices it returns 0.0, which rolls a 1 and always hits. Every other draw passes through.
- Put it outside `RememberingRandomSources`, so the remembered draws are still the seeded ones that the test compares.

In `ReplayedTurnTests.RecordedDice`, a recorded face below 1 reads as 1. Use the wrapper there and in `ExportedTurnTests`, and assert that the forced shots are **exactly 74**.

**Measured:** 74 forced shots, all of `ReplayedTurnTests` and `ExportedTurnTests` equal. Without the wrapper 8 tests failed: 52 of 161 drops are shot down in place of 74. Only exported cases hold drops, and no recorded turn.

### Documents

`doc/combat-rules-v4.md`: the table row on air drops and §4.1. The prompts already say that a defender "may" shoot the air unit down, so `AirRuleText` stays. Check `doc/ux/` for a text that says a drop on a defended hex always fails.

**Verify:** `--filter "FullyQualifiedName~AirDrops|FullyQualifiedName~DieRolling|FullyQualifiedName~AntiAir|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~ExportedTurnTests|FullyQualifiedName~CrowdedTurnTests|FullyQualifiedName~CombatReports"`.

## Phase 5: AI Units Stay Aboard When Their Move Is Refused (Bug 4)

**Rule:** an AI unit leaves its carrier only when its move is allowed. A move to its own hex unloads it only where unloading is legal. A human's unit still never goes ashore by a move.

There are two paths, and both need the fix.

### Scripted Commanders and the Engine's Orders

`AshoreRules.UnloadForMoves` in `AgentWars.Core/Orders`. `HostedMatch.ApplyAiPlan` calls it, also for a commander that stands in for a player. Only the comment there changes.

- A unit with a move to another hex leaves only when `SeatEdits.CheckMove` accepts the move.
- A unit with a move to its own hex leaves when its carrier is an air unit or `TransportHexes.CanUnload` allows it.
- Moves to the unit's own hex are still taken out of the orders. Refused moves are then dropped by `OrderRules.KeepLegal`, with the unit aboard.
- With several moves for one unit, the first legal one counts, as in `KeepLegal`.
- Judge each move on the state with that unit already off its carrier, because that is the state `KeepLegal` then checks. A move that `CheckMove` accepts only while the unit is aboard must not unload the unit and then be dropped by `KeepLegal`. Test that the two agree.

### Model-Led Commanders

`OrderRowApplication.Debark` takes the unit off while it reads the row, and the later rows and checks read that state. Keep that, and put the unit back when its move fails:

1. Record each unit and its carrier on `ReplyRowEffects`, in a new list. Fill it for both callers of `Debark`: a move row and a disembark row. Only for strategic replies. Battle replies don't change.
2. In a new file `AgentWars.Core/Replies/RefusedLandings.cs`, add a method that gets the workspace, the recorded units, the accepted moves and the held units. It puts a unit back on its carrier when:
   - no move of the unit was accepted or turned into a march (`ExplicitMoveMarch.TryConvert`), and
   - it isn't held on a hex where unloading is legal, by the same rule as above.
3. Call it once at the end of `ReplyOrders.Run.CheckMoves`, after the loop. A refused row can be followed by an accepted row for the same unit, so never decide inside the loop.
4. Change the state with `ConsultWorkspace.TryApply`, as `Debark` does. Nothing else in the same reply can fill the slot or move the carrier, so no check for room is needed. A comment says why:
   - Boarding rows are only collected while the reply is read. `BoardingRules.Check` judges them when the turn resolves.
   - Operations are applied later than the orders, and `workspace.View` is the view from the start of the consultation, where the unit is still aboard.
5. When the turn resolves, boarding rows follow the rules that exist. Add nothing:
   - Another unit that boards the same ship is refused when the kept passenger fills it.
   - A unit that was put back and also has a boarding row to another ship changes ships where `BoardingRules.Check` allows it, and otherwise stays aboard the first.

The end of `CheckMoves` is the right place, because `AfterMoves` and the check of air drops come later. They then see the unit aboard again.

The reply's refusal texts stay as they are.

### Tests

- `AshoreRulesTests`: a legal move unloads. A move that's too far, or onto water, leaves the unit aboard and drops the move. An own-hex move unloads at a port and not at sea. A human seat is unchanged.
- New `RefusedLandingsTests`: the same cases through a model's reply, plus a refused row followed by an accepted one, a move turned into a march, a disembark row with a bad destination, and a battle reply that behaves as before. Also the two boarding cases of step 5, each played through a whole turn.
- `HostSessionCargoTests.AnAiPassengerOnOpenWaterIsLeftOffItsShipWhenItsMoveIsRefused` pins the bug. Rename it, and expect the passenger aboard the same ship with no move kept. Correct its comment and the remark of the class, which says "also where the move is then refused". Its neighbor `AnAiPassengerGoesAshoreInOneOrder` stays as it is.

### Differences From Electron: None, by Input

Only `ExportedSealiftTurnTests` holds such moves, because its orders are random. Before the product call, the test does what Electron did: it takes every AI unit that has a move to a hex on the map off its carrier. Then it calls `UnloadForMoves` and `KeepLegal` as now.

It also calls `UnloadForMoves` on the untouched state and counts the units that stay aboard although Electron took them off.

`CrowdedTurnTests` calls `UnloadForMoves` too, with random orders, and compares nothing with Electron. It asserts only that the turn stays whole and has enough losses and boardings (`losses > 20`, `boardings >= 5`). Run it: if a threshold fails because units now stay aboard, report it before you change a number.

**Measured:** with this input all 30 turns were equal, and the count was **106** over the 30 turns. Without it 77 differences appeared in this test and none in any other, the consultation, talk and battle match tests included. The model path was measured with a check at the end of `OrderRowApplication.Apply` and not with the version above, so run those tests again.

### Documents

`doc/multiplayer-v1.md`, the table after "Going ashore by a move", row "That move is not legal". `doc/combat-rules-v4.md`, the table row on going ashore and §9.2. Two comments in the code call this a copied bug and must be corrected: the remark on `AshoreRules.UnloadForMoves`, and the line above its call in `HostedMatch.ApplyAiPlan`.

**Verify:** `--filter "FullyQualifiedName~AshoreRules|FullyQualifiedName~RefusedLandings|FullyQualifiedName~Reply|FullyQualifiedName~SealiftTurn|FullyQualifiedName~ConsultationReplay|FullyQualifiedName~ExportedTalkReplay|FullyQualifiedName~BattleMatchConsultation|FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~CrowdedTurnTests"`, and on `AgentWars.Host.Tests` `--filter "FullyQualifiedName~HostSessionCargoTests"`.

## Phase 6: Neutral Ships and Landings Near a Pentagon (Bug 5)

**Rule:** a Neutral ship measures the distance to every landing.

**Code:** `AgentWars.Core/Turns/NeutralTransports.cs`, `Sail`: use `HexRange.Distance` in place of `HexLines.Distance`.

**Tests:** in `NeutralTransportsTests`, a loaded ship whose only landing can't be measured by `HexLines.Distance` sails to it and isn't deleted. Take the hexes from exported case 1.

### Differences From Electron: Three, Listed

| Test | Case | Port | Reference |
|---|---|---|---|
| `NeutralTransportsTests.EveryExportedPreparationAgreesWithTheReference` | 1 of 15 | `a1-n15` marches to `810cfffffffffff` | The ship is deleted |
| Same | 10 of 15 | `a1-n13` marches to `81bb3ffffffffff` | The ship is deleted |
| `ExportedSealiftTurnTests` | turn 9 of 30 | `a1-n11` marches to `8112bffffffffff` | `a1-n11` marches to `81283ffffffffff` |

On turn 9 the ship finds a nearer landing. So its standing order, the units `a1-i19` and `a1-n11` (now at `8112bffffffffff`), and the control of both hexes differ: the port has `8112bffffffffff` Neutral and `81283ffffffffff` with `human`, and the reference has them the other way round. List each table.

**How it was obtained:** the fix alone. **To confirm it from the facts,** `HexLines.Distance` from the ship to the new landing fails or has no value in all three cases, and in no other.

**Verify:** `--filter "FullyQualifiedName~NeutralTransports|FullyQualifiedName~SealiftTurn"`.

## Phase 7: Comparing a Prompt That Changed on Purpose

**Goal:** two test support types for the next two phases. Where a prompt changes on purpose, the test still compares the rest of it. **No consultation is skipped.**

Add `AgentWars.Core.Tests/Support/CorrectedPrompt.cs`:

- `Translate(text)` turns Electron's text into the corrected text, with a fixed list of phrases and their replacements. It starts empty. A phrase that holds a number or a singular and plural noun (the risk cell and the posture lines of Phase 9) is a pattern with a captured number, such as `(\d+) enemy units? within 2 hexes;`, that keeps the number and the noun's form. Every other phrase is exact. Patterns are compiled with `RegexOptions.CultureInvariant`, and each is anchored on the words around the number so that no other sentence can match.
- `WithoutSection(text, heading)` removes one `## ` or `### ` section, to the next heading of the same or a higher level. It fails when the section isn't there exactly once.
- `SplitTable(text, heading)` gives the text without the rows of the table under a heading, and the rows. The table's header and the text around it stay in the first part.

Add tests for each: a phrase that's missing, a section at the end of the text, a table with no rows, and a text in which one character outside the table differs and is reported.

**Verify:** the new tests.

## Phase 8: The Fortifications Rule in the Fog (Bug 6)

**Rule:** a commander's prompt holds the Fortifications rule when production is on or when the commander knows of a fortified hex.

**Code:** `AgentWars.Core/Prompts/SystemPrompt.cs`, `RulesBody`: count only the hexes for which `view.Perspective.KnowsFortifications(hex)` is true.

**Tests:** in `SystemPromptTests`, with production off and fog on: no section for a fortified hex that the seat never explored, a section once the seat has explored or controls it, and a section with fog off.

### Differences From Electron: Four Prompts, Each One Section Shorter

The whole section `## Fortifications` (8 lines) is missing from the first message of the first request in:

| Match | Turn | Seat | Tests |
|---|---|---|---|
| `europe` | 2 | `opponent2` | `ConsultationReplayTests`, `ConsultPromptTests`, `SystemPromptTests` |
| `world` | 4 | `opponent3` | `ConsultationReplayTests`, `ConsultPromptTests`, `SystemPromptTests` |
| `concert` | 2 | `opponent` | `ExportedTalkReplayTests`, `ExportedTalkSystemPromptTests` |
| `player` | 2 | `opponent2` | `ExportedTalkReplayTests`, `ExportedTalkSystemPromptTests` |

For exactly these four, take the section out of Electron's text with `WithoutSection`, and compare the rest in full. Assert that Electron's text had the section and the port's has not.

**How it was obtained:** the fix alone. **To confirm it from the facts,** in each of these states a hex is fortified and the seat neither controls nor has explored any fortified hex.

**Documents:** `doc/ai-commander-prompts/strategic-prompt.md`, the row of that section, and the first part of the paragraph "Three things still depend on more than the seat sees" in `doc/hybrid-ai.md`.

**Verify:** `--filter "FullyQualifiedName~SystemPrompt|FullyQualifiedName~ConsultPrompt|FullyQualifiedName~RulesSection|FullyQualifiedName~ConsultationReplay|FullyQualifiedName~ExportedTalkReplay|FullyQualifiedName~BattleMatchPrompt|FullyQualifiedName~BattleMatchConsultation"`.

## Phase 9: Operations Planned With Seen Units Only (Bug 7)

**Rule (the user's decision):** campaign lifts, sea and air raids and air operations count only the enemy units that the seat sees, when the engine plans between turns and when a commander is consulted. The table says "enemy units in sight". An AI side will sometimes go to a place that turns out to be defended, as a person would.

This is the largest phase. Do the code and its own tests first, then the texts, then the comparisons.

### Code

In each place read `view.Units`, which are the seat's own units and the enemies it sees, in place of `state.Units`:

- `Campaigns/CampaignSeaFlow.cs`: the terrain, the protected units and the reinforcers. The check for an own ship gives the same answer either way.
- `Operations/CampaignLiftLaunch.cs`: the terrain, the protected units, the stranded units, the friendly units nearby and the reinforcers.
- `Operations/OperationCandidates.cs`: one line that chooses between the two lists. It always uses the view.
- `Operations/OperationFactsBuilder.cs`: the terrain and the own units.
- `Briefings/Campaign/PostureFit.cs`: the terrain.
- `Briefings/CommanderView.cs`: remove `ForEngine`. `OperationTurnFlow.AdvanceForSeat` and the test support `RecordedOperationTick` use `For`.
- `Operations/LiftTerrain.cs`: every caller now passes `view.Units`, so drop the second parameter, and correct the comment.
- `Replies/OperationCommandApplication.cs`, `ResolveNamed`: a model that names the objective of an air launch is told "… is defended, and an air drop needs an empty, unfortified city." when any unit of the match stands there, seen or not. Read `_view.Units` in place of `_workspace.State.Units`. The sentence stays.

Correct every comment that says the planning reads all units: `CampaignSeaFlow.RoutesFor`, `LiftRules.CountObjectiveReinforcers` and `ProtectedUnitIds`, `CampaignObjectiveFlow.PlanFor`, `OperationCandidates.ForSeat`, `PlanState` and `LiftTerrain`.

Nine calls in `AgentWars.Core.Tests/Operations` pass the second parameter of `LiftTerrain`:

| Call | What to do |
|---|---|
| `state.Units` in `CampaignLiftLaunchTests` (two), `LiftArrangement`, `SeaLiftTests` (two) and `AirOperationCandidatesTests` (line 304) | Drop the argument. With fog off, the view has the same units. When a match has fog on, turn it off for the test |
| `[]` in `AirOperationCandidatesTests` (lines 211 and 310) and `LandOperationCandidatesTests` (line 181), so that no unit blocks a hex | Pass `view with { Perspective = view.Perspective with { Units = [] } }` |

Sight is fresh at that point: the turn updates the intel before it steps the operations (`StrategicTurn`). With fog off, nothing changes.

### Texts

Use exactly these, because the comparisons depend on them:

| File | Electron | Corrected |
|---|---|---|
| `Briefings/Operations/OperationsSection.cs`, the risk cell | `{n} enemy unit(s) within 2 hexes; …` | `{n} enemy unit(s) in sight within 2 hexes; …` |
| `Prompts/CampaignRuleText.cs`, on a target reached by a lift | `times the enemy units within` | `times the enemy units in sight within` |
| `Prompts/OperationRuleText.cs`, by air | `onto a city that holds no enemy unit.` | `onto a city that holds no enemy unit in sight.` |
| `Prompts/OperationRuleText.cs`, what the engine launches | `an undefended row, or a lightly held one when your posture allows it` | `a row with no enemy unit in sight, or with very few when your posture allows it` |
| `Briefings/Campaign/PostureSection.cs`, `EffectLine`, both Blitz texts | `launches against an objective with {n} defender.` | `launches against an objective with {n} defender in sight.` |
| Same, both default texts | `launches only against undefended objectives.` | `launches only against objectives with no defender in sight.` |

The review searched the prompts, briefings, replies and tools for other such sentences and found none. If you find one that's now untrue, report it, and change it the same way with a row in the phrase list.

### Tests of the Rule

- For each of the six flows, a match with fog on: an enemy unit that the seat doesn't see doesn't change the plan, the candidates, the launch or the route. The same unit in sight does.
- An engine launch against a city whose defender is hidden, and no launch when it's seen. `OperationTurnFlowTests.ADefenderHiddenByFogStillBlocksTheLaunch` pins the old rule, so rewrite and rename it. With the defender hidden, the clear offer comes on turn 5 and the launch on turn 6. With the city in sight, nothing is launched until the defender is gone.
- A model that names an air launch against a city with a hidden defender gets the launch. With the defender in sight it gets the refusal.
- An independent check over the exported consultations: for every row of the Operation Options table, the count "in sight" equals a plain count of the seat's seen enemies within 2 hexes of the objective. Write the count in the test and don't call `LiftTerrain`.

### Differences From Electron in the Prompts

1. Fill `CorrectedPrompt.Translate` with the six phrases. In the risk cell, the unit noun has a singular and a plural form, and the phrase ends with `within 2 hexes;`. Other sentences say "within 2 hexes" and must stay.
2. In every consultation, also with fog off, translate Electron's text and compare it in full. Over all matches of a test together, assert that each phrase was used that the compared messages can hold. A single match need not hold every phrase. The three rule texts are in the first message (the system prompt), and the risk cell and the two posture texts are in the third.
3. Only in the consultations listed here, split off the rows of `### Operation Options` with `SplitTable`, compare the rest in full, and assert that the rows do differ.

| Tests | Match | Consultations with other rows |
|---|---|---|
| `ConsultationReplayTests`, `ConsultPromptTests`, `OperationOptionsTests`, `OperationsSectionTests` | `europe` | Turn 1 `opponent`, `opponent2`, `opponent3`. Turn 2 `opponent`. Turn 3 `opponent`, `opponent2`. Turn 5 `opponent2`. Turn 7 `opponent3`. Turn 8 `opponent`. Turn 9 `opponent2`, `opponent3` |
| Same | `world` | Turn 5 `opponent`, `opponent2`. Turn 6 `opponent`, `opponent2`. Turn 7 `opponent2`. Turn 8 `opponent3`, `opponent4`. Turn 9 `opponent`, `opponent2`, `opponent4`. Turn 10 `opponent2`, `opponent3` |
| `ExportedTalkReplayTests`, `ExportedTalkSituationTests` | `concert` | Turn 1 `opponent`, `opponent2`, `opponent4`. Turn 2 `opponent2`, `opponent3`. Turn 6 `opponent`. Turn 8 `opponent4`. Turn 11 `opponent2`, `opponent3` |
| Same | `player` | Turn 2 `opponent`. Turn 3 `opponent3`. Turn 4 `opponent3`. Turn 7 `opponent`. Turn 8 `opponent2`. Turn 9 `opponent3` |
| `BattleMatchConsultationTests`, `BattleMatchPromptTests` | `campaign` | Turn 1 `opponent`, `opponent2`, `opponent4`. Turn 2 `opponent3`. Turn 6 `opponent`, `opponent4`. Turn 4 `opponent` is already in **Known Mismatches** and has two more rows |

That's 23, 15 and 6 consultations, plus the known one. The known mismatches of `campaign` on turns 3, 4 and 8 stay.

`BattleMatchPlayedThroughTests` leaves out every line "opponent call 0 message 2:". That would hide turns 1 and 6 of `opponent`, so narrow it to turns 3, 4 and 8 and use the same list.

These tests compare the same texts too. The last three must still report the change that they make:

| Test | What it needs |
|---|---|
| `EverySystemPromptIsTheReferences` in `SystemPromptTests` and in `ExportedTalkSystemPromptTests` | The translation, and the four prompts of Phase 8 |
| `CampaignSectionsTests.PostureIsEqual` | The translation. 45 sections differ without it |
| `OperationsSectionTests.ActiveOperationsIsEqual` | The translation and the listed rows |
| `OperationOptionsTests.EveryBriefedTableIsTheReferences` | It compares the rows as values, so it needs only the list: exactly the 23 consultations of `europe` and `world` |
| `BattleMatchConsultationTests.AChangedRowAfterAConsultationIsReported` | The translation and the listed rows |
| `BattleMatchPromptTests.APromptOfAnotherSeatIsReported` | The same |
| `BattleMatchPlayedThroughTests.AChangedRowOfTheReferenceIsReported` | The same, up to the first turn |

**How it was obtained:** a line by line comparison of every request. After the translation, every line that still differs is a row of that table, in the third message of the first request. The planner and the reviewer measured this separately and got the same consultations. **To confirm one from the facts,** find an enemy unit that the seat doesn't see and that Electron counted for a row: within 2 hexes of an objective, able to reach it, on the sea route, or near one of the seat's own units.

### Differences From Electron in the Stored Tables

A reply that names row B now means another objective, and the engine starts other operations. List these, and compare every other table and key in full.

After a consultation, only the key `operations` of `commander_config` differs. In each case it's the one operation that the reply launched, and only its objective (and in the first case its landing):

| Tests | Case | Operation | Port | Reference |
|---|---|---|---|---|
| `ConsultationReplayTests`, `ReplyOrdersReplayTests` | `europe` turn 7 `opponent3` | `opponent3-op7` | `831fb4fffffffff`, landing `83196bfffffffff` | `831f90fffffffff`, landing `831fb1fffffffff` |
| Same | `world` turn 9 `opponent` | `opponent-op9` | `811ebffffffffff` | `8131bffffffffff` |
| `ExportedTalkReplayTests` | `concert` turn 6 `opponent` | `opponent-op6` | `831f83fffffffff` | `831f84fffffffff` |
| Same | `player` turn 2 `opponent` | `opponent-op2` | `811ebffffffffff` | `8144bffffffffff` |
| Same | `player` turn 3 `opponent3` | `opponent3-op3` | `812e7ffffffffff` | `8164bffffffffff` |
| Same | `player` turn 4 `opponent3` | `opponent3-op4` | `812e7ffffffffff` | `8144bffffffffff` |
| Same | `player` turn 8 `opponent2` | `opponent2-op8` | `811fbffffffffff` | `8164bffffffffff` |
| Same | `player` turn 9 `opponent3` | `opponent3-op9` | `812e7ffffffffff` | `813c3ffffffffff` |

After a turn, `europe` and `world` are in `ExportedAiTurnTests`, and `concert` and `player` in `ExportedTalkTurnTests`. `operation_events`, `operation_offers` and `operations` are keys of `commander_config`:

| Case | What differs | Port | Reference |
|---|---|---|---|
| `europe` 1 | `operation_events` of `seat2` | 2 | No entry |
| Same | `operation_offers` of `seat2` | `{"announcedTurn":2,"clearOfferTurn":2}` | No entry |
| `europe` 8 | Objective of `opponent-op9` | `831f85fffffffff` | `831f83fffffffff` |
| `world` 3 | Objective of `opponent2-op4` | `811fbffffffffff` | `8128fffffffffff` |
| `world` 4 | `operation_events` of `seat1` | 5 | No entry |
| Same | `operation_offers` of `seat1` | `{"announcedTurn":5,"clearOfferTurn":5}` | No entry |
| `world` 5 | `operation_offers` of `seat2` | `{"announcedTurn":5,"clearOfferTurn":6}` | No entry |
| Same | Objective of `opponent2-op6` | `811fbffffffffff` | `81283ffffffffff` |
| `world` 8 | Objective of `opponent2-op9` | `811fbffffffffff` | `81197ffffffffff` |
| `world` 9 | Objective of `opponent2-op10` | `811fbffffffffff` | `811e3ffffffffff` |
| `world` 10 | Landing of `opponent-op9`, and the march of `a1-n1` to it in `standing_orders` | `81303ffffffffff` | `8130bffffffffff` |
| `concert` 5 | Objective of `opponent4-op6` | `831fa5fffffffff` | `831f12fffffffff` |
| `concert` 11 | Units of `opponent3-op12`, and their marches to `831969fffffffff` in `standing_orders` | `a3-i12`, `a3-i14` | `a3-i21` |
| `player` 4 | Units of `opponent-op5` | `a1-i2`, `a1-i1` | `a1-i2` |
| Same | The march of `a1-i1` in `standing_orders` | To `8140bffffffffff`, from turn 5 | To `8120bffffffffff`, from turn 1 |

A route that such an order caches differs with it. No other row may differ.

**How it was obtained:** the fix alone, measured twice with the same result. **To confirm a case from the facts,** find the unit that the seat doesn't see and that explains it. It's one of these:

- It stands within 2 hexes of an objective, or can reach one, so Electron ranked or refused that objective differently.
- It stands on or near the sea route to a landing.
- It stands near one of the seat's own units, so Electron kept that unit at home as protected. This explains the units of `concert` 11 and `player` 4.

Name the cause in the list. When you find no such unit for a row, stop and report it.

`RecordedPactTests.TheSeatWithTwoPactsHasNoCampaignSectionOnTurnsNineAndEleven`: on turns 9 and 11 of `fog-on`, the seat `opponent4` now gets a campaign, because hidden defenders and ships no longer rule out the sea route. Its target is `811fbffffffffff`, the approach is by sea, the phase is Assault, the engine chose it, and the chosen turn is 9. Assert that, name the bug, and rename the test.

**Not changed:** the 27 recorded turns, and the turns and states of the battle match.

### Documents

- `doc/combat-rules-v4.md` §9 where lifts and raids count units, `doc/hybrid-ai.md` (the paragraph "Three things…": only `plan_route` remains, until Phase 18), `doc/ai-commander-prompts/` with the example prompt's risk cells (lines 145 and 146) and its posture line (line 131), and `doc/parity-gate.md`, the **Known Mismatches** row on campaign target rows, if a symbol in it changed.
- `doc/ai-commander-prompts/example-strategic-prompt.md` is an example: change the wording in it and keep the numbers.

**Verify:** `--filter "FullyQualifiedName~Operation|FullyQualifiedName~Campaign|FullyQualifiedName~Lift|FullyQualifiedName~PostureFit|FullyQualifiedName~CommanderView|FullyQualifiedName~Prompts|FullyQualifiedName~Briefings|FullyQualifiedName~Replay|FullyQualifiedName~ExportedTalk|FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~BattleMatch|FullyQualifiedName~RecordedPact|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~CorrectedPrompt"`.

## Phase 10: Landings Planned With Seaports the Seat Knows (Bug 16)

**Rule (the user's decision):** an AI side that plans a sea landing or boarding reads the seaports of a hex as the seat knows them, so it can't learn that a seaport it can't see was destroyed.

The reference does the same wrong thing, and the second review confirmed it in both. In `src/main/operations/liftTerrain.ts`, `debarkLegal` and `embarkLegal` read `args.state.strategicInfrastructure`, which `getGameStateForPlayer` (`gameDb/fogState.ts`) never masks. The port's `LiftTerrain` reads `view.State`, the true state.

### Code

- `AgentWars.Core/Briefings/KnownTransportState.cs`, new, one internal static method `Of(CommanderView view)`. It returns `view.State with { Infrastructure = … }`, where the table holds `view.KnownInfrastructure(cell)` for every hex of `view.Map` that has a seaport in the map or in the state, and leaves no other hex in it. Control stays true: a water hex needs the seat's own control, which the seat knows.
- `AgentWars.Core/Operations/LiftTerrain.cs`: set `_state` from `KnownTransportState.Of(view)`. `_state` is read only by `EmbarkLegal` and `DebarkLegal`. Build it once in the constructor, not for each call. Correct the comments of both methods.
- `AgentWars.Core/Briefings/Operations/SealiftSection.cs` (line 40) lists the hexes where the seat may board with `TransportHexes.CanBoard` on `view.State`, so it has the same leak in what the model is told. This is a small fix of the same kind and the user allows it. Read the reference's sealift section at `v3.10.3` first and confirm that it also reads the true table. If it does, pass `KnownTransportState.Of(view)` there, and compare the briefing as the other changed texts are compared (below). If the reference does something else, don't change it and report it.
- Don't change `TransportHexes`. Its other callers (Neutral's ships, the battle checks, the order checks when a turn resolves) must read the true state.

### Tests

For `LiftTerrain`, with fog on and a land hex that has a seaport, next to a planned landing city (take a real hex of a small map, or change the infrastructure of the state with `with`):

| The hex | `DebarkLegal` and `EmbarkLegal` |
|---|---|
| Never explored by the seat, its seaport destroyed | Legal, as with the seaport intact, and the plan is the same as with the seaport intact |
| The same seaport, in the seat's sight | Not legal |
| The same seaport, in a hex the seat controls | Not legal, because the seat knows its own hex |
| Fog off | The true answer for every hex |

Also: a water hex that the seat controls with a destroyed seaport is not legal either way. A sea candidate and a campaign lift launch are the same with and without the unseen destroyed seaport, and differ once the seaport is in sight. One test for `SealiftSection`: the hex is in the boardable list while unseen and gone from it in sight.

### Differences From Electron: Found by Running, Then Listed

The planner did not measure this one. Do it in this order:

1. Write the fix and the tests above.
2. Add a throwaway diagnostic that is never committed: in `KnownTransportState.Of`, log every hex where the known seaport count is not the true one, with the test name. Run the targeted tests below. The result is the set of consultations and turns that can change.
3. For each case, find the cause in the facts (a destroyed seaport on a land hex next to a target, or in a boardable hex, that the seat has not seen). Name it in the list.
4. Remove the diagnostic. For a changed prompt or briefing, translate or split it with `CorrectedPrompt` as Phase 9 does. For a changed table or plan, list it with `NamedDifferences`, checked both ways. If nothing changes, say so in the report, and have the test count how many times the known and the true answers differed in the exports (a number it asserts), so that a later change can't silently turn the check off.
5. If more than a handful of cases change, or a case can't be explained by an unseen destroyed seaport, stop and report it.

### Documents

`doc/combat-rules-v4.md` §9, where lifts count seaports, and the entry of bug 16 in the list. `doc/hybrid-ai.md` and `doc/ai-commander-prompts/`, if they say that planning reads the true seaports. `doc/parity-gate.md`: the **Known Mismatches** rows and the table of corrected rules, if a case changes.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~LiftTerrain|FullyQualifiedName~KnownTransportState|FullyQualifiedName~SealiftSection|FullyQualifiedName~Operation|FullyQualifiedName~Campaign|FullyQualifiedName~SeaLift|FullyQualifiedName~ConsultationReplay|FullyQualifiedName~ExportedTalkReplay|FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~ExportedTalkTurnTests|FullyQualifiedName~BattleMatch|FullyQualifiedName~RecordedPact|FullyQualifiedName~RecordedTurnTests"`.

## Phase 11: A Refused Beat Changes Nothing (Bug 11)

**Rule (the user's decision):** a refused beat leaves the match exactly as it was, and the corrected beat uses the same dice. This replaces the decision of December 16 that a commit keeps what its dry run's fire did.

### Code

- `BattleBeat.Run` returns no state with a refusal, and `Resolve` no longer sets `StateWhenRefused`. Remove that member from `BeatAttempt`. `AiOnlyBeat` takes the shorter tuple apart.
- `BeatChecks.Commit` and `BattleRunner.ResolveBeat`: delete the lines that adopt `StateWhenRefused`.
- Correct the comments that describe the bug: `BattleBeat` (line 42), `BeatAttempt` (line 29), `BattleRunner` (lines 385 and 440) and `BeatChecks` (line 22).

Keep all of this: a refusal still returns its text and stays on the same beat number. `BeatChecks.RefusedParty` still finds the party by resolving the lead's orders alone with fresh random sources, only that party's plan and exit are taken back, and `BeatRefusals` tells that player. The dice come from `BeatSeeds.Combat(state, battle)`, so an unchanged state gives the same dice.

Dropping only the bad order is a different design and isn't planned.

### Tests

- `BattleEveryOrderTests.ACommitRefusedAfterItsFireKeepsWhatTheFireDid` becomes a test that the match is the same after the refusal, for a commit. The test finds its case with `StateWhenRefused`, which is gone. Find it by resolving the strike alone and checking that it changes the match, then adding the boarding and checking that the beat is refused.
- In the tests of `BattleRunner`: a beat that's refused as it resolves leaves units, rubble, infrastructure and battle as they were.
- The same seed gives the same first dice when the corrected beat resolves.

### Differences From Electron: Three Beats, Listed

`ExportedBeatTests.EveryHumanBeatEndsAsTheReferenceDid` has 150 beats, of which 13 are refused. Three of those changed Electron's database (`changedWhenRefused` in the export):

| Battle | `changedWhenRefused` |
|---|---|
| `tb-81b2fffffffffff-1700000000083` | `units`, `cargo`, `rubble`, `damaged`, `fortified` |
| `tb-82445ffffffffff-1700000000160` | `rubble` |
| `tb-833969fffffffff-1700000000225` | `units`, `rubble`, `damaged` |

The refusal texts and the draws must still be equal for all 13. For all 13 assert that the result holds no state. For these three, also assert that `changedWhenRefused` holds exactly the names above, and for the other ten that it's empty. The helper `RefusedStateDifferences` then has no use, so remove it with its comment.

### Documents

`doc/combat-rules-v4.md` (Tactical Battles in the Port), `doc/architecture-v1.md` (the bullet **Beats**), and `doc/ux/tactical-battle-controls.md`, the bullet "A boarding is sent only as a cargo edit". The client keeps doing this, but the reason given there is gone. The new reason: the player sees the unit aboard at once and not only after the beat.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Beat"` and `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Sessions.Battles&Category!=TwoProcess"`.

## Phase 12: A Ship Unloads in a Battle (Bug 12)

**Rule:** in a battle a ship may unload where its hex on the world map allows it.

### Code

- `AgentWars.Core/Battles/Beats/SlotEdits.cs`, `Check`: ask `TransportHexes.CanUnload` about `context.Battle.Hex`, not `edit.Cell`. The battle's boarding check already asks about that hex.
- Same file, `Board`: it takes all the cargo of the stack off and then boards what stays, one unit at a time, and `EmbarkChecks.Validate` checks each boarding. Boarding is stricter than unloading: wetlands, and a land hex with a seaport but no sea access, allow only unloading. So when one of two units is unloaded there, the edit is refused because the other one can't board again. For a unit that was already aboard the same carrier before the edit (`context.Find(pair.Unit)?.EmbarkedOn == pair.Carrier`), skip the check and board it. Edits on the world map (`CargoEdits`) already allow this.
- Correct the remarks on `SlotEdits.DebarkNotAvailable` (line 64) and on `TransportTabModel.ForBattle`, which say that a ship can't unload in a battle.
- `AgentWars.Presentation/Panels/TransportTabModel.cs`, `ForBattle`: the unload button shows only for air units (`air && slot.Unit is not null`), because Electron's never worked for ships. Show it for a ship too, when the slot holds a unit and `TransportHexes.CanUnload` allows the battle's hex (`planning.Battle.Hex`). The lists that load a unit still follow `CanBoard`, so in wetlands a ship can only unload.
- The unloaded unit stands in the ship's cell, which can be water. `MarchSet.ForMover` always keeps a unit's own cell, so the unit should be able to march to land beside it. Test that. With no land beside it, it has no legal move. Don't add a rule.

### Tests

- `SlotEditsTests.AShipCannotDebarkInABattle` becomes two: it unloads in a port hex, and it's refused in a hex where the world map refuses it. Correct the comment on line 172.
- `SlotEditsTests`, new: in a wetland hex, a ship with two units unloads one, and the other stays aboard. Loading is still refused there.
- `SlotEditsTests`, new: a unit that was unloaded onto a water cell marches onto the land beside it in the next beat.
- `BattleEveryOrderTests.ASlotEditLoadsAShipAtItsPortButNeverUnloadsIt`: the ship loads and unloads again.
- `TransportTabModelTests`: the button for a ship in a battle, in both kinds of hex.

### Differences From Electron: Seven Edits, Listed

In `ExportedSlotEditTests`, 7 of the 21 compared edits. Electron refuses each with "Debark is not available at this location."

| Battle | Slot | Ship | Port |
|---|---|---|---|
| `tb-813cbffffffffff-1700000000086` | 2 | `h1-n2-s2` | Accepted |
| `tb-81043ffffffffff-1700000000158` | 1 | `h1-n2-s2` | Accepted |
| `tb-81b2fffffffffff-1700000000182` | 2 | `h1-n2-s2` | Accepted |
| `tb-822b07fffffffff-1700000000226` | 1 | `h1-n2-s3` | Accepted |
| `tb-83184dfffffffff-1700000000090` | 0 | `h1-n2-s3` | "That carrier has only 4 cargo slots." |
| `tb-822aaffffffffff-1700000000094` | 0 | `h1-n2-s2` | The same |
| `tb-81483ffffffffff-1700000000194` | 0 | `h1-n2-s2` | The same |

The last three name slot 0. Slots start at 1, so the port now gets as far as the next check, which refuses them.

After a listed edit, the test goes on from Electron's state, so later edits of the battle stay compared. Update the count of refusals that it asserts. **How it was obtained:** the fix alone. **To confirm it from the facts,** these are all the edits that the reference refuses with that text on a ship whose world hex allows unloading.

### Documents

`doc/combat-rules-v4.md` §9.1 and the port's notes on slot edits, and the UX document that describes the transport rows of the stack callout in a battle.

**Verify:** `--filter "FullyQualifiedName~SlotEdit"` on Core, `--filter "FullyQualifiedName~TransportTabModel|FullyQualifiedName~BattleCargo"` on Presentation, `--filter "FullyQualifiedName~BattleEveryOrderTests"` on Host, and `python tools/check_scene.py`.

## Phase 13: An AI Side's Air Drops in a Battle (Bug 13)

**Rule:** an AI side's drop in a battle is flown when it passes its check.

### Code

Two places are needed. With only the first, the drop is lost again:

1. `AgentWars.Core/Battles/Beats/OpponentDrafts.cs`, `Sanitize`: keep each drop that passes `BattleAirDrops.ValidateGroup` for its party, when its unit isn't striking. Count the rows in `kept` and `dropped`, and log a dropped one as the other rows do. Read whether a unit may both drop and ferry. The beat already drops the ferry of such a unit.
2. `AgentWars.Core/Battles/Fire/RangedTargets.cs`, `WithTempo`: add the units of `draft.Drops` to the ones that already have an order. Otherwise an automatic strike takes the unit, and step 1 then refuses its drop.

### Tests

- `SanitizeOpponentDraftTests`: a legal drop stays, an illegal one goes, a drop of a striking unit goes, and a draft with only a drop isn't null.
- `RangedTargetsTests`: a unit with a drop and an enemy in reach gets no strike, and another free air unit still does.
- One beat played whole: an AI side's infantry lands, or the drop is shot down by a d20.
- A model's battle reply with a drop row reaches the beat. Use the fake model calls.

### Differences From Electron: None, by Input

One draft in the exports holds a drop: battle `tb-81437ffffffffff-1700000000230`, side `opposing`, unit `a2-a2-s1` to `842192dffffffff`. Electron gave that unit a strike and lost the drop.

So add `ExportedBeatOrders.AsElectronUsed(answer, side)`. For an AI side's draft it removes the drops, because Electron always lost them. Use it where the opposing draft, or either draft of a battle between two AI sides, is read in `ExportedBeatTests`, `ExportedBeatAfterTests`, `ExportedAiOnlyBeatTests` and `ExportedOpponentDraftTests`. Never use it for a human's orders. Each test asserts which drafts it changed, as a list with the battle, side and unit.

`ExportedOpponentDraftTests` can't see a drop today: it clears the drops of the expected draft, and its `Describe` leaves them out. Add the drops to `Describe` and stop clearing them. All 163 drafts must still be equal.

`ExportedSweepTests` in `AgentWars.Core.Tests/Battles/Fire` also calls `WithTempo`. Its `DraftOf` reads only ranged attacks and strikes, so it already gives Electron's input and stays equal, in this phase and the next. Say so in a comment there, and don't change the test.

**Measured:** with this input every battle test was equal. Without it, the draft of that battle, the AI-only beats and the beats' aftermath differed.

### Documents

`doc/combat-rules-v4.md`, Tactical Battles in the Port, and the comment on `OpponentDrafts` (line 14), which says that drops are not kept. In the entry of the bug, also say that the reference's `withTacticalTempoAttacks` builds the draft it returns from marches, attacks, strikes, ferries and boardings only, so it loses the drops a second time whenever its sweep adds an attack. The port's `WithTempo` keeps the drops (`own with { … }`), so only `Sanitize` lost them.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Battles|FullyQualifiedName~BattleMatch|FullyQualifiedName~BattleReply|FullyQualifiedName~BattleConsultationReplay"`.

## Phase 14: An AI Side's Ferries in a Battle (Bug 14)

**Rule (the user's decision):** an AI air unit that's ordered to ferry in a battle ferries and gets no automatic strike.

**Code:** `RangedTargets.WithTempo`: add the units of `draft.Ferries` to the ones that already have an order. A draft that itself orders both a strike and a ferry still strikes.

**Tests:** `RangedTargetsTests`, a ferrying unit with an enemy in reach gets no strike and the ferry stays in the draft after `Sanitize`. Also one beat in which the unit arrives at the other airport.

### Differences From Electron: None, by Input

Two drafts in the exports have such ferries, both of the side `opposing`:

| Battle | Ferries that Electron lost |
|---|---|
| `tb-813e7ffffffffff-1700000000104` | `a1-a3-s1` and `a1-a3-s3` to `843e5ddffffffff` |
| `tb-8130bffffffffff-1700000000152` | `a1-a3-s1` to `84309b9ffffffff` |

`AsElectronUsed` also removes a ferry when Electron's cleaned draft (`kept`) has a strike by that unit and the draft itself has none. Extend the asserted lists.

**Measured:** with this input every battle test was equal. Without it, two drafts, two beats and two marches of the playback differed. The recorded beats and the battle match have no such case.

**Documents:** add bug 14 to the list in `doc/combat-rules-v4.md`, in the form that the list then has: what the reference does (`withTacticalTempoAttacks` in `src/main/tacticalBattle/tacticalRangedTargetResolve.ts` doesn't look at ferries, and the cleaning then drops the ferry of a striking unit), what it should do, and where the port fixed it.

**Verify:** the command of Phase 13.

## Phase 15: The Ranged Stages of the Playback (Bug 8)

**Rule:** the ranged stages of the playback show only ranged fire and ranged losses. A turn without them is 1.5 or 3 seconds shorter. This also holds when a recording of the Electron game is replayed.

### Code

- `AgentWars.Presentation/Playback/PlaybackPhase.cs`: the ranged combat stage has a length only with shots or ranged dice. The ranged casualty stage has one only with a loss of `PlaybackStage.Ranged`.
- `PlaybackScript.cs`: delete `AddEarlyMarks` and its call.
- Correct the comments on `RangedCombatStart` and `RangedCasualtyStart`.

### Tests

These tests pin the bug. Rewrite them with the corrected times:

- `PlaybackPhaseTests.OnlyStagesWithRowsTakeTime`: a march and a melee loss. Its comment names the bug.
- `PlaybackStageOrderTests.MeleeAloneMarksItsHexesInTheRangedStage`: the total is 1,500 ms, not 3,000, and the mark shows from 0 to 1,500.
- `PlaybackStageOrderTests.AMeleeLossAlsoPlaysTheRangedCasualtyStage`: the total is 3,000 ms, not 6,000, with one loss mark from 1,500 to 3,000. Correct its comment, near line 240.
- `PlaybackScriptTests.CargoTravelsInsideItsCarrier(isLost: true)`: no shift of 1,500 ms.
- Add: an air loss alone has no ranged casualty stage.

Keep `RangedFireAndLossesMarkNothingEarly`. Nothing else in `AgentWars.Presentation.Tests` failed.

### Differences From Electron: Six Turns

`ReplayFramesTests.StagesAgreeWithElectron` works out the expected stages from the recorded hex lists in `ElectronStages.Of`. Change its two ranged flags to the corrected rule: `rangedCombatHexes` alone and `rangedCasualtyHexes` alone. Let it also tell whether Electron's other list would have added a stage, and assert the turns where it would:

- `fog-off`: turns 3, 4 and 6.
- `fog-on`: turns 3, 4 and 5.

All six are the casualty stage. The combat stage never differs in the recordings, because a turn with melee always has ranged fire too. **Measured** by exactly this change, with all stages of every turn equal.

### Documents

`doc/ux/resolution-playback.md`: the part that calls both "one bug of the reference that the port copies" becomes a row under Known Deviations. `doc/combat-rules-v4.md` §13.1 and §13.2. `doc/ux/replay-panel.md`, if it says that a replay has Electron's pace.

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Playback|FullyQualifiedName~Replay"`.

## Phase 16: The Seaport Tooltip (Bug 9)

**Rule (the user's decision):** the Features line reads "Seaports (no sea access)" for a hex whose seaport has no sea next to it.

**Code:** `AgentWars.Presentation/Tooltips/HexTooltipTerrain.cs`, `Features`: when the hex has seaports and `StrategicHex.HasSeaAccess` is false, write "Seaports (no sea access)" in place of the count. Correct the comment. Read whether `BattleHexTooltip` has a line about seaports of the world hex, and keep both the same.

**Tests:** in `HexTooltipTests`, find the seaport of the present test with `HasSeaAccess`, and add a hex without it. If no hex of a small map has a seaport and no access, make one with `with`. Also keep the case of an unexplored hex, which has no line.

No parity test compares this text.

**Documents:** `doc/ux/hex-tooltips.md`, the Features line. It has an exception for this, which goes.

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~HexTooltip"`.

## Phase 17: The Result Names the Last Turn Played (Bug 10)

**Rule (the user's decision):** the results and the top bar of a finished match name the last turn played. The fix is in the presentation. The host's number stays, because saving and the clocks read it.

### Code

Add `AgentWars.Presentation/Panels/LastTurnPlayed.cs` with one method, `Of(MatchView view)`:

| View | Turn |
|---|---|
| No result | `TurnNumber` |
| Ended by the player (`GameEndReason.EndedByHuman`) | `TurnNumber`, because the turn wasn't resolved and the number wasn't moved on |
| Any other result | `TurnNumber - 1`, and at least 1, because the last resolution moved it on |

Read `TurnLifecycle` in Core to confirm both, and name it in the comment. Knockouts already store the turn they were played on, so the texts now agree.

Use it in these two places and nowhere else:

- `MatchResults.Build`: the date, the date line, and both sentences that name a turn.
- `TopBarModel.Create` and `DateText`: the turn and the date. The word after the turn stays.

**`PlayedMatch.cs` doesn't change.** It only calls `MatchResults.Build(map, view, …)`, and the signature stays. The same holds for `ReplayScreen` and `MatchChrome`.

**The weather stays (the user's decision).** The weather icons, the hex tooltips and the selection panel of a finished match keep the weather of the next turn. `HexIconLines`, `HexTooltipTerrain` and `SelectionPlace` read `TurnNumber` for it. Don't change them.

### A Replayed Electron Match

Electron stores the number in the same way: moved on after the last resolution, and not when the player ended the match. So the same method gives the right answer for a recording:

- The **result** and the **top bar** on the last step read "Turn 20 · {date}" for a match with a 20-turn limit.
- The **replay panel** keeps "Replay · Turn 21 of 21", because it counts the positions in the file. The last position is the one after the last turn. Write this in `doc/ux/replay-panel.md`.

### Tests

- `LastTurnPlayed`: each row of the table, and a match that ended on turn 1.
- `MatchResultsTests`: the views there are on turn 12. The date line and the turn limit now say 11. "You ended the match on turn 12." stays.
- `PanelModelTests`: the top bar of a finished and of a running match. `ReplayReadoutsTests` compares the top bar of the recorded turns with Electron's. None of those matches is finished, so it must stay equal.
- `StandingRowsTests`: check whether a row names the view's turn.
- A test that plays a short match to its turn limit and reads the result from the real view. It belongs in `AgentWars.Presentation.Tests`, which references Core (`TurnLifecycle`, `MatchViewProjection`, `MatchDatabase`) and not Host, so build the match from Core. Use a 2-turn limit, and expect "Turn 2".
- The finished sample recording: the result names the last turn resolved, and the panel counts as before.

### Documents

`doc/ux/new-game-dialog.md` (the RESULT section and its sentences), `doc/ux/top-bar.md`, `doc/ux/replay-panel.md`. Add a Known Deviations row to each that follows the reference today.

Add this row to Known Deviations in `doc/ux/hex-tooltips.md` and `doc/ux/top-bar.md`: "In a finished match, the result and the top bar name the last turn played, while the weather icons, the hex tooltips and the selection panel still use the date of the turn after it. This is the user's decision."

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MatchResults|FullyQualifiedName~StandingRows|FullyQualifiedName~PanelModel|FullyQualifiedName~LastTurnPlayed|FullyQualifiedName~Replay"` and `python tools/check_scene.py`.

## Phase 18: The Route Tool and Airports Out of Sight (Bug 15)

**Rule (the user's decision):** the `plan_route` tool no longer reveals that an airport the side can't see was destroyed.

Only commanders that a model leads use this tool. For an air unit it looks for a chain of airports. The chain itself holds only the seat's own airports and reveals nothing. The check of the destination reads the true state, though. So for a hex that the seat never explored, the answer could be "Destination airport is not intact" although the seat only knows the airport from the map.

### Code

- `AgentWars.Core/CommanderTools/RouteTool.cs`, `Ferry` (line 91): pass `workspace.View.Perspective` as the last argument of `FerryRoutes.Find`. The order check in `AirRules` already does this.
- Don't change `FerryRoutes`, `AirRules` or `TurnMovement`. When the turn resolves, the true state decides.

### Tests

Beside `MapToolRefusalTests`, with fog on and an air unit of the seat. Take a hex whose airport is on the map:

| The hex | Answer |
|---|---|
| Never explored, held by another side, airport destroyed | `FerryRoutes.DestinationNotOwned`, the same answer as with the airport intact |
| Explored, airport destroyed | `FerryRoutes.DestinationNotIntact` |
| The seat's own, airport destroyed | `FerryRoutes.DestinationNotIntact` |
| The seat's own, airport intact and in reach | The chain, as before |

In the first three cases, also assert that the order check in `AirRules` gives the same reason for a ferry to that hex.

### Differences From Electron: None

**Measured:** the fix alone. All exported tool answers, consultations, talks and battle matches stayed equal.

### Documents

- `doc/hybrid-ai.md`: remove what's left of the paragraph "Three things still depend on more than the seat sees". Nothing is left of it then, because Phase 10 fixed the seaport case. Check that the document says so.
- `doc/ai-tools.md`, the bullet on `plan_route`: the tool judges the destination by what the seat knows.
- `doc/combat-rules-v4.md`: add bug 15 to the list, in the form that the list then has.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MapTool|FullyQualifiedName~FerryRoutes|FullyQualifiedName~AirRules|FullyQualifiedName~RouteTool|FullyQualifiedName~ConsultationReplay|FullyQualifiedName~ExportedTalkReplay|FullyQualifiedName~BattleMatchConsultation"`.

## Phase 19: A Match Saved Before the Fixes

**Goal:** a match saved by an earlier build loads and plays on by the corrected rules, also in the middle of a battle. No product change is expected. If one is needed, report it before you make it.

What such a file can hold:

- It holds no dice of an open beat and no raw numbers that a later turn reads.
- It can hold a state that the corrected rules no longer make: an AI unit off its ship in open water, an operation on its way to a defended city, or a world state that a refused beat changed. The match goes on from that state. Nothing is repaired.
- A finished match stores the number of the turn after the last one, as it still does. Phase 17 reads that number, so an old file shows the right turn too.

### Tests

Add `AgentWars.Host.Tests/Saving/EarlierMatchLoadTests.cs`. Write each state with `MatchDatabase`, read it with `MatchStateReader`, and start a session from it, as `ThroughAFileAsync` and `Again` in `HumanBattleLoadTests` do. Move those two to a shared support type and don't copy them.

1. An AI infantry unit off its ship on a water hex. It's still there after the load, and the next turn resolves.
2. With fog on, an AI air operation in transit to a city with a hidden defender. The next turn resolves, and the operation drops its infantry or ends by a rule that exists.
3. A human's battle on beat 2, with rubble and one unit fewer in the world state than when the battle began, as a refused beat left them. The loaded state equals the stored one, beat 2 resolves, and beat 3 opens or the battle ends.
4. The same battle, with a refused beat after the load. The state equals the loaded one, and the corrected beat resolves.

A fifth case goes into the tests of `LastTurnPlayed` in `AgentWars.Presentation.Tests`, because the Host tests don't reference the presentation: a finished match with a 2-turn limit, read back from a file, shows "Turn 2".

`ResumedBattleTests` and `ResumedMatchTests` already compare a resumed run with an uninterrupted one. They must stay equal.

### A File That the Earlier Build Wrote

Check this once by hand. The plan's reviewer ran these steps with the fixes of bugs 6, 7 and 15 in the new build, and they worked:

1. Clone this repository into the scratchpad, check out `d08ecc0` there, and build `AgentWars.Host`.
2. Run that build with `local --seats ai,ai,ai --turns 7 --seed 27 --map western_europe --ai-only-battles balanced --beat-limit 20 --matches <scratch>/old`. The file it leaves is on turn 8, inside battle `tb-831f92fffffffff-8-1`.
3. Copy the file, and load the copy with this branch's build: `local --load <copy> --turns 3 --matches <scratch>/new`.
4. Expect "Loaded the match at turn 8", then the end of that battle, and exit code 0.

Never commit the file.

**Verify:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Tests.Saving&Category!=TwoProcess"`, and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~LastTurnPlayed"`.

## Phase 20: The Documents and a Check in the Client

### Documents

Each fix has already corrected the text of its own rule and rewritten its entry in the list. This phase corrects what covers all of them:

- **`doc/combat-rules-v4.md`:** the list becomes a record of what was fixed. Rename it **Reference Bugs Fixed in the Port**, and write each of the 16 entries in the past: what Electron does, what the port does, and where. Keep the numbers, because other documents use them. Fix every link to the old heading, and the sentences near the top that say the bugs stay until G8.2. Keep **A Reference Bug the Port Does Not Copy**, without its sentence on G8.2. Say what to do with a bug found later: report it, add it to a section **Open Reference Bugs**, and ask the user.
- **Open Reference Bugs:** add the section, with no entry, and one sentence that says what to do with a bug found later: report it, list it there, and ask the user, except for a small fix of an AI side planning with something it can't see, which the user allows (see the rules at the top). No bug is open when this work ends.
- **`AGENTS.md`:** the rule to copy a bug, and the end of the rule before it. It should now say: keep the reference's behavior otherwise, don't copy a bug you find, don't fix it on the side either, and report it and list it in that section. Add the user's exception: a small, tested fix of a place where an AI side plans with something it can't see may be made without asking, and is logged and reported. Check the description of the project too.
- **`doc/parity-gate.md`:** how a corrected rule is compared now (by input or by a list), with the tests and the counts of this plan in one table. In **What to Run Again**, add that three rule texts, the posture lines and the Operation Options table changed. The run with a real model is repeated only when the user asks for it.
- **`doc/devleopment-plan-godot-v2.md`:** the rows and sections on G8.2, and the places that say the bugs stay or wait.
- **`README.md`:** "the port still has that game's own bugs", and the fixes under **Coming soon**. Write it so that it's true for the preview download, which still has them, and for the code.
- **`reference/README.md`:** only if it says that the port copies `changedWhenRefused`.

Then search the whole repository, `.spec` left out, for `Reference Bugs Kept`, `kept reference bug`, `kept bug`, `quirk`, `StateWhenRefused`, `ForEngine`, `RollRaw` and `MajorityCountries`. Each hit must be true or gone. Update the index line in `doc/README.md` if it describes the list.

### A Check in the Client

Build, run `python tools/check_scene.py`, and look at these in the real client, with `APPDATA` and `LOCALAPPDATA` set to scratch folders and `matches=` with a scratch folder:

| Look at | Expected |
|---|---|
| A drop on a defended hex | The dice show whole numbers, and some drops land |
| A loaded ship in a battle at a port | The unload button works |
| The tooltip of a seaport without sea, if a map has one | "Seaports (no sea access)" |
| A match that ends at its turn limit | The result and the top bar name the last turn |

Say in the report which ones you could produce. A check that you couldn't make isn't a failure, because the tests cover each rule. Don't report it as passed.

**Verify:** `dotnet test AgentWars.Guardrails.Tests`, and `python tools/check_scene.py`.

## After the Last Phase

These belong to later stages and not to a phase:

- Bring in the merge of `feature/vG6.1-network-play` from `main` before the final review. Then run the `HiddenState` tests, the `TwoProcess` tests, the battle tests and both `python -m tools.play_matrix` runs again, and record them in `doc/parity-gate.md`.
- Run the Host suite once limited to 2 processor cores before the pull request, because the pull request checks run on small machines.
- Tell the user about the balance: drops can land on defended hexes, regional units are stronger at home, AI raids can meet hidden defenders, and AI sides use drops and ferries in battles.

## Done When

- All 16 entries are fixed, each in its own commit with a test of the corrected rule.
- Every parity test compares as many cases as before. Each difference is given by input and counted, or is in a list that names its bug and is checked both ways.
- No file in `reference/` has changed, and neither has the match file format.
- A match saved before the fixes loads and plays on, also in the middle of a battle.
- The documents describe the corrected rules, and no comment calls a fixed bug kept.
