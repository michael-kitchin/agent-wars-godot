# Execution Plan: Tactical Battle Rules

## Goal

Build milestone G3.7, Tactical Battle Rules, of `doc/devleopment-plan-godot-v2.md`. When the plan is done:

- The core can fight a contested strategic hex as a tactical battle, as the reference does. It builds the battle area, multiplies units into sub-units and places them on their entry side. It plays beats in the reference's phase order, with movement, ranged fire, air strikes, drops, ferries, boarding and melee. It ends a battle by annihilation, exit, quiet beats or the beat limit, and maps the survivors back to strategic units.
- A turn pauses before melee when a battle can be offered, and finishes with the chosen hexes left out of melee. The battle then runs during the next turn's planning, as in the reference.
- AI commanders fight battles. Model-led seats get the reference's battle prompts, tools, talk and truce text, and scripted seats hold their cells and fire through the automatic sweep.
- The host runs the human side as well:
  - offers after resolution, with Fight and Ignore;
  - a battle started from a contested hex during planning;
  - beat orders and exit;
  - humans who wait;
  - watchers who get beat playback filtered to what their seat may see;
  - the match option for battles with humans;
  - the observer of an all-AI match, who answers the AI-only offer, readies each beat and may end the battle, as in the reference.
  Scripted clients test all of it over both transports.
- Every match starts with battles off until G5. The console can turn them on. The Godot client does not change.
- Battles match the reference. A new set exported from the running reference covers the rules, prompts and talk. A new game-facts extract of the two recordings covers real AI-only battles.

The plan has ten parts and 36 phases. Each phase can be committed and reviewed on its own:

| Part | Phases | Result | State at the Handover |
|---|---|---|---|
| 1. Golden data | 1 to 3 | Battles and battle consultations exported from the reference, and battle facts of the recorded matches | New files, readers and file tests |
| 2. Map data and the battle record | 4 to 6 | Road and railway sides of each cell, the battle area, the battle options and the battle in the state and match file | Nothing starts a battle yet |
| 3. Movement | 7 to 10 | Enter costs, the march planner, order checks, moves and head-on contact in a battle | Exported marches match |
| 4. Battle start | 11 to 12 | Parties, multiplication, placement with its draws, the start of a battle | Exported and recorded placements match |
| 5. Fire and melee in a beat | 13 to 16 | Ranged fire, air strikes, drops, rubble, fortifications, boarding, ferries and melee | Each phase of a beat matches alone |
| 6. Whole beats and ends | 17 to 19 | A human beat, an AI-only beat, every ending and the map-back | Exported and recorded beats match whole |
| 7. The strategic side | 20 to 21 | The probe, the offer, the pause before melee and the finish | Recorded turns run through the real battle path |
| 8. AI in a battle | 22 to 28 | Battle prompts, tools, replies, the consult policy, battle talk and the consultation loop | Every exported battle consultation matches |
| 9. Host and protocol | 29 to 35 | AI-only battles, offers, planning entry, beats, exit, waiting, watching, console options | The milestone works end to end |
| 10. Documents and trial | 36 | The documents, and the short trial with a real model | The milestone is complete |

Take as many phases as you can finish, in order, and stop only between phases. The order is the number order, except in Part 9, which runs 29, 30, 31, 34, 32, 33, 35 (see its introduction). Before you start, run the **Verify** section of the last finished phase.

### Choices the User Made

These are the User rows of `.spec/2026-12-15-feature-vg3-7-tactical-battle-rules-decisions.md`, which bind:

| Topic | Choice |
|---|---|
| Defaults until G5 | Every match starts with battles off: AI-only battles `None` and no battle offered to a human. The console can turn on AI-only battles, the beat limit and the rule for battles with humans. The client keeps its battle options disabled. G5 switches to the reference's defaults, and until then the difference is a known deviation |
| Human side | The host builds all of it: offer after resolution with Fight and Ignore, beat orders, exit by either human party, other humans waiting, and the human-against-AI, every-battle or off option. Scripted clients test it over both transports. Watchers get beat-by-beat playback filtered to what their seat may see |
| Battles per turn | Each human may fight at most one battle a turn, chosen from their own offered hexes. Battles run one after another in seat order. A hex claimed by an earlier battle drops out of later offers. Every other hex resolves with strategic dice |
| Planning-time entry | Any human may start a battle from a contested hex during planning, as in the reference. While it runs, other humans' edits and Ready are refused and AI consultations wait |
| Scripted AI side | No explicit battle orders. Its units hold their cells, fire through the automatic sweep like Neutral's, and never ask to leave |
| Parity | Both a new exported set from a compiled reference copy with a scripted model, and a new game-facts extract of the two recordings |
| Recordings | Agents may read copies of the two recordings, battle prompts and replies included, and compare prompts locally. Only game facts are committed. Nobody has given the folder: the phase that needs the copies stops and asks for it, and its path is never written into the repository |
| Real model | None while building. One short trial at the end: a regional AI-only match with battles on, with `google/gemini-3.5-flash-lite`, on a low-limit key that the user provides through the environment variable only |
| Shape of the work | One branch and one pull request, in parts that each build and pass their tests on their own |
| One battle per human per turn | It counts both a battle taken from an offer and a battle started from a contested hex's marker during planning. A human who has fought a battle this turn may not start another until the next turn |
| Who is in a battle | Every player sees which sides are in a battle while it runs. The sides are public. Only the hex, the units, the beats and the result stay with the parties and the watchers who see the hex |
| Plans made before a planning battle | When a battle started during planning ends, every AI seat plans again on the new state. Other humans keep their Ready and orders, the turn drops orders for units that no longer exist without a message, and a human may take Ready back once the battle has ended |
| The observer of an all-AI match | Built now, gated like turns. A local observer answers the AI-only battle offer (Fight the chosen hex or Ignore), each beat waits for the observer's Ready or for "Start the next turn when every commander is ready", and the observer may end the battle. The console, which has no observer, runs battles on its own |

### Out of Scope

| Left Out | Where It Belongs |
|---|---|
| Battle screens, the battle header, entry markers, the offer dialog, the beat playback animation, and everything a Godot scene draws | G5.1 and G5.2 |
| Switching the client's battle options on and the defaults to the reference's | G5 |
| Saving and loading a match in a battle, statistics events and the recorder's battle records | G3.8 |
| The beat timer. It needs the turn timer, which is not built | With the turn timer |
| Hover previews of marches and ferries (`tacticalMarchHoverPreview`, `tacticalFerryHoverPreview`), march continuations of the human's queued paths (`tacticalMarchContinuations`), transport chord geometry and city overlays | G5. They are presentation. A test of the reference that covers only one of these is skipped with that reason |
| `openRouter/tacticalLightPrecompute.ts` | Never. The reference switches it off (`TACTICAL_LIGHT_PRECOMPUTE_ENABLED = false`) |
| Fixing reference bugs found here | G8.2. Copy each and list it |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment (Purpose, When to use, Expected outcome, Exceptions) on every type and member except an `override`. That includes private fields, constants, enum members, constructors, test helpers and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. The C# in this plan leaves out comments, `using` lines and log lines to save space.
2. Run everything from the repository root, in phase order. Commit only if your run's instructions permit it: one commit per phase, after its **Verify** section passes, staging files by name and never with `git add -A` or `git commit -a`. When they don't, leave every change uncommitted, finish only whole phases, and name the finished phases and their files in your report. Never stage this plan.
3. Never put labels from this plan in commit messages, the pull request, code, tests, comments, `doc/` or the decisions log: no phase or part numbers and no table rows. Milestone names such as G3.7 are allowed only in `doc/`, `README.md` and `AGENTS.md`. Where a comment should name later work, write what is missing, such as "until the battle screens exist".
4. **Port, don't redesign.** Each phase names the reference files. Open each one at the tag before you write its code: `git -C ../agent-wars-public show v3.10.3:<path>`. The clone is read-only, and its working tree is newer. A path here is under `src/main/` unless it starts with `src/`, and every path is written in full from there (for example `openRouter/talk/battleTruceText.ts`). Read its imports too. Before you write a helper, search `AgentWars.Core` for an existing version: the strategic rules, prompts and tools already exist, and most battle code is the same builders with a battle flag.
5. **Never change a golden value, an expected value of a reference test, or a count to make a test pass, and never skip a case.** A difference you can't explain is a bug in the port. If you can't find it, stop and report it. The only exception is the known difference that `ConsultationReplayTests` already names.
6. Copy a bug you find in the reference. Add it to **Reference Bugs Kept Until the End of the Port** in `doc/combat-rules-v4.md` in the same phase.
7. Each phase names reference tests with their number of cases (`it` and `test` calls; an `each` counts once; for files run from a `main`, the number of `test...` functions). Port every case with the same meaning. Skip only cases about code that is out of scope or about TypeScript source text. **Your report lists, for each named test file, the number of cases ported, and each skipped case with its name and the reason.**
8. **Earlier milestones left battle cases out.** Their test files say so in a comment, such as "The cases about battles are not ported". When a phase builds what such a case needs, port it in that phase and remove the sentence. Phase 36 checks that none is left: `grep -rn -i "battle" AgentWars.Core.Tests --include=*.cs | grep -i -E "not ported|left out|later"`.
9. **Text must be exact.** Prompts, headings, refusal reasons, JSON field names, enum strings, table names and `game_config` keys are frozen. Copy a long text with a script from the compiled reference, then compare it.
10. **JavaScript differs from C# in ways that change text and order.** Read **Traps** below.
11. **Every seat is a peer.** Never assume one human, a number of sides, or that a match has an AI. Where the reference says "the human", read the table in `doc/combat-rules-v4.md`, Seats.
12. **Nothing that a seat may not know reaches its prompt, its view, its playback or its messages.** A battle is the hardest case, because its parties see everything inside it (§12.7) and its watchers may not. Read **What Each Viewer Gets** below.
13. `AgentWars.Core` never references Godot. Only the host changes the state, calls models or draws dice.
14. Draw game chance only through `IRandomSources`, in the reference's order and with its purposes and seeds. A battle draws in four places: placement (`BattlePlacement`), the beat's combat stream (`Combat`), head-on contact (`HeadOnContact`) and the probe during Ready (`BattlePlacement`).
15. **Keys, prompts, replies, messages and reasons are private.** Never write any of them to a log, an exception text or a committed file. Log counts, sizes, seats, kinds, turns, beats and battle ids.
16. Log as rule 2 of `.cursor/rules/` says: `GameLog.Debug` at the start of a public method that does work, `GameLog.Trace` in one that only reads, `GameLog.Error` with the exception object. Never log once per sub-unit or cell.
17. Build with no warnings and suppress none, except `CA1031` where a fault of one seat is caught, as `AiConsultations` does. Don't use the null-forgiving `!`. Keep files at 600 lines or fewer and methods at six parameters or fewer. These files are at or over 600 lines, so put new behavior in new types that they call, and add only the calls: `HostSession.cs` (601), `HostedMatch.cs` (591), `AiConsultations.cs` (675), `ReplyOrders.cs` (646), `StoredText.cs` (543), `GameMapLoader.cs` (474, close enough to watch). `HostSession.cs` and `HostedMatch.cs` can't take the battle requests, events and pause even as calls, so phase 29 first moves code out of them without changing behavior (see its step 0). A file already over 600 lines may not grow; one under it may not pass it.
18. Every new member of a stored record must be written to the match file and varied in `StoredStates` in the same phase. `StoredStateCoverageTests` finds one that isn't.
19. Keep temporary files in a new folder of your own in your scratchpad, never in the repository. Below, `$SCRATCH` is that folder. Host runs and tests pass `--matches` with a temporary folder. Stop only programs you started, by their process ID. Never use `git stash`.
20. Run only the tests that each phase names. A later stage runs the full suites. No test may depend on a short time limit, a fixed port, a fixed wait, the order of tests, or the order in which messages from two clients arrive. Wait for a condition, with a limit of minutes that only a hang reaches. A filter that matches no test still ends without an error, so check that each run reports the tests you expect. Confirm that the build succeeded before you trust a test command that doesn't build.
21. **End every phase** with `dotnet test AgentWars.Guardrails.Tests` and the comment check. The check is the script in **Appendix C** of `.spec/completed/2026-12/2026-12-14-feature-vg3-6-commander-messages-execution-plan.md`. Copy it into `$SCRATCH/check_comments.py` once, and run `python $SCRATCH/check_comments.py` from the repository root in Bash. Fix everything it lists, except the length of files that were already over 600 lines. It doesn't see members without an access word, so read your own diff too.
22. Another session builds G7.1 on `feature/vG7.1-terrain-lighting-camera` in `../agent-wars-godot`. Never open, build in or write to that folder. G7.1 changes only the client's map rendering. These files are shared: the status lines of `README.md` and `AGENTS.md`, `doc/README.md` and `doc/devleopment-plan-godot-v2.md`. In them, edit only sentences about this milestone, and add lines instead of moving them. Report any new overlap.
23. Count the events that `doc/agent-effectiveness.md` defines as you work, and fill in a row for your phase. The first phase adds the table `G3.7 Tactical Battle Rules` in the layout of the one for G3.6. Name rows by what they build, and leave the hours blank.
24. If the code must differ from this plan, make the change, then log it as a decision.
25. When a phase makes a sentence in `doc/`, `AGENTS.md`, `README.md` or `reference/README.md` wrong, correct it in the same phase. Phase 36 writes the new documents and checks the rest.

### Traps

| In the Reference | What to Do in C# |
|---|---|
| `a.localeCompare(b)` | `ReferenceOrder.Comparer` |
| `.sort()`, `<` on text | `StringComparer.Ordinal` |
| `.sort((a, b) => ...)` | It is stable. Use LINQ's `OrderBy`, never `List.Sort` |
| `Map`, `Set`, object keys | Keep the order of insertion. Never enumerate a `HashSet` or `Dictionary` into text, rows or draws |
| `gridDisk(cell, k)` order | The road and railway side masks index the neighbors by their place in `gridDisk(from, 1)` without `from`. Use the port's `HexGrid` wrapper, which the H3 golden files prove equal to h3-js. Never sort the neighbors |
| `Math.round`, `toFixed` | Half rounds up in JavaScript. Use the helpers in `AgentWars.Core/Text/ReferenceNumbers.cs` |
| `Math.imul`, `>>> 0` | `unchecked` arithmetic on `uint`. `StableHash` already has FNV-1a |
| `JSON.stringify` | `ReferenceJson.Write` |
| `JSON.parse` of a model's reply | `ReplyJson` and `ReplyJsonText`, never `JsonDocument` directly |
| Truthiness of `''`, `0`, `null` | Write the condition out |
| `Date.now()` in the battle id | Never read the clock. The port's id is `tb-{enclosing hex}-{strategic turn}-{n}`, where `n` counts the battles started in that turn from 1, so a hex fought again after an exit gets a new id. A comparison passes the recorded or exported id in |
| An in-memory module value (`activeTacticalBattleRef`, `tacticalDrafts`, the previous hexes of Ready, the destroyed parents list) | A value in `MatchState` or in the object that owns the battle. Nothing static, because several matches can share one process |
| Reading the database in the middle of a beat | The reference reads rows again after each phase writes. Pass the new state on, and check which state each read sees |

## Facts Checked While Planning

These were read in the reference at the tag and in the port. The exported counts don't exist yet: phase 1 measures them and writes them into `reference/README.md`.

**The data of a battle.**
- `TacticalBattleSnapshot` (`src/shared/tacticalBattleTypes.ts`, 548 lines) holds:
  - `battleId` and the parties `leadPartyId` and `opposingPartyId`, with `quietBeatStreak`, `lastBeatActivity` (`{beatNumber, leadShots, opposingShots, meleeFought}`) and `aiOnlyEndReason` (`elimination`, `mutual`, `quiet`, `exit` or `beat_limit`; `idle` is never written).
  - The area: `enclosingStrategicH3Index`, `tacticalChildH3Indexes` (the footprint) and `coreChildH3Indexes`.
  - `tacticalFortificationOwnerByH3`, `strategicTurnNumber` and `tacticalTurnNumber` (the beat, from 1).
  - The frozen weather and bonus flags, and the terrain of each cell.
  - The airport, seaport, urban, rubble and country of each cell, and the road and railway sides of each cell.
  - `initialPlacedSubUnitCountByParentId` and `subUnits`.
- A sub-unit has `id`, `parentUnitId`, `player`, `unitType`, `h3Index`, `displayName`, and optionally `embarkedOnSubUnitId`, `origin`, `weatherTags`, `techLevel` and `isMercenary`. Its id is `{parent}-s{slot}`, with slots from 1 (`formatTacticalSubUnitId`).
- The reference's battle id is `` `tb-${hex}-${Date.now()}` ``.
- The previous hexes (`strategicUnitPreviousHex.ts`) are a module map from unit to hex. `rememberStrategicHexBeforeMove(unit, from, to)` writes it only when `from` and `to` differ, from three places: the move loop of `gameActions/readyStrategicResolutionPipeline.ts`, `gameActions/airFerryResolution.ts` and `gameActions/sealift.ts`. It is cleared only by `clearStrategicPreviousHexMemory` at a new match and at a load (`saveGame/matchMemoryReset.ts`). Every `resolution_input` record stores it as `strategicPreviousHexes`, sorted by unit.

**Placement draws.**
- The generator is `createSeededRng(hashStringToUint32(id), 'battlePlacement')`: mulberry32 seeded with FNV-1a of the id.
- There is one base stream from the battle id, then one stream for each parent that has a previous hex different from the enclosing hex, seeded from `` `${battleId}|${parent.id}` ``.
- Each core cell draws `0.15 + r*0.05` when it is urban (even when unused), then always `r*0.001`.
- With no previous hex the score is `(urban ? 2.0 : 0) + jitter`. With one, it is the dot product of the normalized latitude and longitude vectors from the center plus `urban` plus the jitter. The cells are sorted by score, descending and stable.
- A parent's cursor walks the ordered cells and wraps, up to three times the cell count.

**A beat's seeds.**
- The combat seed is `(gameSeed + strategicTurn*7919 + beat*104729 + tacticalSubUnitLayoutSeed32(subUnits)) >>> 0`. The layout seed is FNV-1a of the sorted `` `${id}:${h3}` `` texts joined with `|`.
- One combat stream serves, in phase order: air strikes, infrastructure counter-fire, drops, ranged fire, infrastructure-only shots and melee.
- The head-on seed is FNV-1a of `` `${gameSeed}|tactical|${strategicTurn}|${battleId}|${beat}|headOn|${low}|${high}` ``, with purpose `headOnContact`.

**Phase order of a beat with a human.**
1. Opponent marches are checked.
2. The opponent boards.
3. Air strikes and ranged fire, human orders first and then the opponent's (`mergedHumanThenOpponent`): strikes sorted by attacker cell and then unit, then drops, then ranged fire, then infrastructure-only shots.
4. Strategic parents left with no sub-unit are deleted.
5. Head-on contact.
6. Human moves, then opponent moves.
7. The human boards.
8. Human ferries, then opponent ferries.
9. Cargo sync, then melee.
10. The fortification owners are refreshed and the beat number goes up.

An AI-only beat has the same order, with the lead seat in the human's place (`tacticalBattle/aiOnlyTacticalBeat.ts`).

**Before a beat.**
- The tempo sweep (`collectTacticalTempoAttacks`) gives every sub-unit of a non-human player that has no attack order and no hold fire one attack: the nearest legal target, with spared owners left out. A human seat is never swept.
- `sanitizeOpponentTacticalDraftForReadyCommit` drops or retargets rows.

**How an AI-only battle ends.** The checks run in this order after the beat:
1. a side wiped out (`mutual` or `elimination`);
2. a quiet streak of 3 (`QUIET_BEATS_TO_END`);
3. both drafts set `exitBattle`;
4. the beat limit, checked with the beat number before the increment.

`ai_only_battles` is `balanced`, `unbalanced`, `random` or `none`. A missing value reads as `none`, and a new match defaults to `balanced`. `ai_only_beat_limit` is 20, 30, 40, 50, 100 or `unlimited`. A missing value reads as unlimited, and a new match defaults to 30.

**Leaving a battle** (`endTacticalBattleSessionCore`), in order:
1. restore the transport baseline;
2. delete each parent whose `survivors*2 < placed`, when both sides still have sub-units and the end is not annihilation;
3. restore the callback stash;
4. clear the snapshot;
5. return the destroyed parents.

`recordDestroyedBattleParents` writes battle loss notes. Parents never move during a battle.

**The strategic side.**
- Ready resolves up to melee and lists melee candidates, which are hexes with two or more owners.
- In an observed match with AI-only battles on, `buildAiOnlyBattleOffer` and `selectAiOnlyBattle` choose one hex.
- Otherwise, the candidates the human can see that hold exactly the human and one other owner go through the probe: `computeTacticalBattleSnapshot(hex, "melee-intercept-entry-probe|" + hex)`. The probe draws placement streams and never the combat stream.
- The paused turn is kept in memory only (`gameActions/meleeInterceptPendingState.ts`, with a decision token). The resume (`gameActions/meleeInterceptStrategicResolve.ts`, reached through `resolveMeleeIntercept` in `gameActions/gameActionsReadyEntrypoints.ts` and `ipc/meleeInterceptResolveIpc.ts`) checks the token and the turn, opens a **new** combat stream with the same seed and `skippedDraws` equal to the draws made before the pause, runs melee without the chosen hex, finishes the turn through `gameActions/meleeInterceptReadyFinalize.ts` (turn + 1, planning), and returns the hex to start (`tacticalAutoStartH3Index`).
- So the draw log of a paused turn reads: the combat stream up to melee, then the `battlePlacement` streams of the probe, then the combat stream again with its skip. The port's `RandomSequence` already has `SkippedDraws`.
- Whether the human sees an offer is the renderer's "Offer tactical battles" preference (`src/renderer/gameplay/tacticalBattlePromptPreference.ts`, on by default, kept per computer). With it off, the main process still pauses and probes, and the renderer answers Ignore.
- In an observed match the renderer shows the AI-only offer with the chosen hex preselected, unless auto-advance is on (`src/renderer/gameplay/readyHandler.ts`). The observer may Fight it or Ignore. An AI-only beat commits through the same request as a human beat (`commitHumanTacticalDraftOrders`, `ipc/tacticalCommitIpcHandler.ts`), so each beat waits for the observer's Ready. The observer's Exit ends an AI-only battle with `endTacticalBattleSessionForTwoPartyVoluntaryExit` (`main.ts`, `endTacticalBattle`).
- A battle start, a beat, an exit and a melee decision are recorded as `resolution_input` of the kinds `battleStart`, `tacticalBeat`, `battleExit` and `meleeDecision` (`main.ts`, `ipc/tacticalCommitIpcHandler.ts`, `ipc/meleeInterceptResolveIpc.ts`, `recorder/resolutionDetailRecording.ts`). The input holds `tables`, `context` and `strategicPreviousHexes`.
- The battle starts in the next turn's planning, with `strategicTurnNumber = turn + 1`. Strategic Ready is refused while a battle is active.

**AI in a battle.**
- Both seats of an AI-only battle are consulted after each beat, lead first. Both consults run at the same time and share one talk round.
- In a human battle only the AI opposing party is consulted. It gets no exit field and no truce text, and its talk has no recipient (`no_recipients`).
- The documents say an AI may talk in a human battle when AI-to-AI messages are off. The code never lets it, because `battleOpponentSeatId` needs a lead seat. **Port the code, and correct the document.**
- Tools in a battle: the groups `memory`, `orders` and `production` are left out, and so is `assess_hex`.
- A battle reply ignores `agreementDecisions`, `operations`, `campaignTarget` and `posture`. It drops `assign_order`, `cancel_order` and missile launches with a reason.

**In the port today.**
- `StrategicTurn.Resolve` passes an empty set of battle hexes. Only the recorded-turn tests pass a hex, through `ResolveMerged`.
- `RandomPurpose.BattlePlacement` exists and is unused.
- `MatchFileSettings.FormatVersion` is 5.
- `MatchSettings` has no battle member, and `MatchPhase` is Planning, Resolving or Ended.
- `GameMap` reads no road or railway sides. Only the client reads the road and railway vectors.
- `ReplyOrders.Build` throws "Battles come with a later milestone." when `gates.Tactical`.
- `ReplyReader` already reads `ExitBattle`.
- The turn notes, side messages and propaganda tables already have `scope`, `battle_id` and `beat_number` columns, always written as strategic.
- `BattleLossRow` and the loss window take battle rows, and callers pass none.
- `ScriptedPlayer` ignores update kinds it doesn't know. Over a socket, an unknown `kind` makes `MessageCodec.Decode` throw, and `SeatClient` then closes the connection. A new host message must therefore never reach a client that didn't ask for battles. With battles off, none is sent.

### The Battle in the Port

The reference keeps the battle in module values and `game_config`. The port keeps it in the state, so that the host, the store and the views read one value:

```csharp
// AgentWars.Core/Battles/BattleSettings.cs
public enum AiOnlyBattles { None, Balanced, Unbalanced, Random }
public enum HumanBattles { Off, HumanAgainstAi, Every }
public sealed record BattleSettings(AiOnlyBattles AiOnly, int? BeatLimit, HumanBattles WithHumans)
{
    public static BattleSettings Off { get; } = new(AiOnlyBattles.None, 30, HumanBattles.Off);
}
// MatchSettings gains: public BattleSettings Battles { get; init; } = BattleSettings.Off;

// AgentWars.Core/Battles/Battle.cs, one active battle, the port's TacticalBattleSnapshot
public sealed record Battle(BattleId Id, HexCell Hex, int StrategicTurn, BattleArea Area, BattleParties Parties, ImmutableArray<SubUnit> SubUnits) { /* init members for the rest of the snapshot */ }
// MatchState gains: public Battle? Battle { get; init; }  and the in-battle stashes (transport baseline, callback stash)
// MatchSeat gains: public bool OffersBattles { get; init; } = true;   // the reference's "Offer tactical battles", per seat
// MatchState gains: public ImmutableArray<SeatId> FoughtThisTurn   // humans who fought a battle this turn, cleared when a turn resolves
// MatchState gains: public int BattlesThisTurn                      // the n of the next battle id, cleared when a turn resolves
```

Names may change while you port, but the shape may not:
- At most one active battle.
- The battle is part of `MatchState`.
- Everything the reference keeps in memory for a battle is in the battle record or the state.
- The strategic `MatchPhase` stays `Planning` while a battle runs, as in the reference.
- A turn paused for offers is not part of the state. It is an object that the host holds until the offers are answered (`PausedTurn`), as the reference keeps it in memory.

### What Each Viewer Gets

| Viewer | During a battle |
|---|---|
| A party, human or AI | The whole battle, every sub-unit of both sides, every beat (§12.7: no fog inside a battle) |
| A watcher whose seat sees the enclosing hex now (fog off: every watcher) | The same battle view and the same beat playback as a party, with no orders and no exit |
| A watcher whose seat doesn't see the hex | That a battle is being fought, which sides are in it (the sides are public, by the user's choice), the continent names that `UnseenBattles` would give, and that it ended. No hex, unit, beat count or result |
| Every client, in the seat list | Which seats are `InBattle` and which are `Waiting` |
| A model's prompt | Its own battle only. A commander outside the battle learns of it only from its next strategic view and turn notes |

### What Can Happen at the Same Time

Everything below happens on the host's loop, one event after the other. A phase that builds one of these also tests it.

| While | This Happens | Result |
|---|---|---|
| Offers wait for answers | A human drops | Their offer counts as Ignore when they drop, and the next human in seat order gets theirs |
| Offers wait for answers | A human takes Ready back | Refused. The turn is resolving |
| A battle runs | Another human edits, readies, takes Ready back or stages a strategic order | Refused with a new reason, `BattleInProgress`. Messages may still be staged. A human who was Ready before the battle stays Ready with the same orders |
| A battle runs | The host seat changes options or rules | Accepted. It counts from the next strategic resolution, as before. A change of the battle options counts from the next battle offer, and the beat limit from the next beat |
| A battle started during planning ends | AI seats had committed plans or consultations in flight | Every AI seat's commitment is withdrawn and it plans again on the new state: a scripted seat at once, a model-led seat through a new consultation, as the reference restarts its background request |
| A battle started during planning ends | A human is still Ready with orders for a unit that the battle destroyed | The human stays Ready. At resolution the turn drops orders whose unit no longer exists, with no message. The human may take Ready back now that the battle has ended |
| A human has fought a battle this turn | That human sends `startBattle` | Refused with `NoBattleOffer`: one battle per human per turn counts both kinds |
| An observed all-AI match | The offer or a beat is ready | It waits for the local observer's choice or Ready, or goes on at once with "Start the next turn when every commander is ready", by the rule that gates turns. With no observer attached, as in the console, it goes on at once |
| A battle beat waits for plans | A model-led party's consult fails or runs out of time | Its beat plan is empty, and the sweep still fires, as in the reference |
| A battle runs | A party drops | A human party's beat plan is empty until it reclaims the seat. The battle does not wait for a vacant seat, and every beat it misses is empty |
| A human battle runs | The human party sends Exit | The battle ends after the beat in progress resolves, or at once when no beat is committed |
| Two humans fight each other | Both send Exit | One exit is enough |
| A battle ends | The next human's battle in seat order is waiting | It starts at once, then the strategic planning resumes and the consultations of the turn start |

---

# Part 1: Golden Data

## Phase 1: Battles Exported From the Reference

### Steps

1. Create `reference/battle-rules/export-battles.cjs`. Model it on `reference/combat-rules/export-combat.cjs` and `reference/sealift-rules/export-sealift.cjs`: the same `from()` loader, `withTempGameDb`, `captureRandomDraws`, the switch-off of `advanceOperationsAfterTurn`, gzip JSON lines, and a manifest of counts and `sha256`. Seed every made-up choice from a fixed seed with a mulberry32 of the script's own, never `Math.random`. `match` has the fields of `combat-rules/` (`mapId`, `homes`, `kinds`, `levels`, `startMonth`) and `fog`.

   **Every case holds its whole input, so the port can rebuild it without the script.** `before` is a strategic state in the format of `combat-rules/` (`turn`, `units`, `cargo`, `control`, `rubble`, `damaged`, `fortified`, `queues`, `progress`, `credits`, `out`) plus:
   - `standing` in the format of `sealift-rules/`;
   - `previousHexes` (`listStrategicPreviousHexes()`, as `[unit, hex]`);
   - `weather` (the frozen weather of the hexes the case uses);
   - `seats` (`[seatId, kind, active]` in seat order);
   - `spared` (`holdAutomaticFireAgainst` as `[seat, owners]`);
   - `callbacks` (the AI seats' callback subscriptions as stored, which the stash copies).
   A beat or exit case also has `battle`, the snapshot of **Appendix A**, and `stash` and `baseline`, the stored callback stash and transport baseline.

   It must write these files:
   - **`starts`** (at least 60 cases). `args` is `[match, seed, hex, battleId]`, on the global map, `western_europe` and `northern_america`, and the case has `before`. Each case crowds two owners into one hex: human and AI, human and Neutral, or two AI seats. Include previous hexes (`rememberStrategicHexBeforeMove`) for some parents, fortified core cells of the defender, missiles, air on airports, naval on coasts, carriers with cargo, and three cases that must fail. `result` is the snapshot fields in **Appendix A**, the `battlePlacement` draws as `random_draws` streams and draws, and `failure` or null.
   - **`beats`** (at least 120 cases). `args` is `[match, seed, battleId, beatNumber]`. The case has `before`, `battle`, `stash` and `baseline`. `orders` is each party's draft in the reference's field names (moves, ranged, strikes, drops, ferries, embarks, `exitBattle`), and `result` holds:
     - `sweep`, the rows the tempo sweep added;
     - `kept`, the drafts after `sanitizeOpponentTacticalDraftForReadyCommit`;
     - `draws` (all streams);
     - `dice` in the format of `recordings/combat/`;
     - the losses of each stage, `headOn`, `ferries`, `drops`, `rubble`, `fortificationLosses`, `destroyedParents`;
     - `after` (snapshot and strategic state);
     - `activity`, `quietStreak` and `endReason`.
     Cover human battles (drafts given as the renderer's commit payload through `commitHumanTacticalDraftOrders`) and AI-only battles (drafts stored with the draft store, then the commit). Cover every order kind:
     - boarding and slot edits in a battle (`applyTacticalSealiftSlotChangeInSession`);
     - an air strike on units, urban, airport and seaport cells;
     - a strike in the margin, which must be refused;
     - a drop shot down and a drop that lands;
     - a ferry with a lost origin airport;
     - a clamped march and a terrain-bonus march;
     - roads and railways, rubble, mountains between a shooter and its target, and fortification soak;
     - head-on contact;
     - every weather, origin, terrain and tech level at least once;
     - spared owners (`holdAutomaticFireAgainst`).
     Play at least four AI-only battles to their end, so that one ends by each of `elimination` or `mutual`, `quiet`, `exit` and `beat_limit`.
   - **`exits`** (at least 12 cases), each with `before`, `battle`, `stash` and `baseline`, and `mode` naming the reference function called (`endTacticalBattleSession`, `endTacticalBattleSessionForHumanVoluntaryExitBailout` or `endTacticalBattleSessionForTwoPartyVoluntaryExit`): the human's voluntary exit, the AI-only map-back, an observer's early exit of an AI-only battle, annihilation, and a battle with an exact half. `result` is the destroyed parents, the restored cargo and the strategic state after, the loss notes written (`turn_notes` rows of every active AI seat, as JSON) and the restored callbacks.
   - **`offers`** (at least 40 cases): a strategic turn played to its melee pause with `ready`, with `before` and `orders` in the format of `combat-rules/` `turns`, and:
     - the candidates;
     - the turn's `random_draws` as streams and draws, with the combat stream before the pause, the probe streams, and the resumed combat stream with its `skippedDraws`;
     - with the human's "Offer tactical battles" off, the same pause and probe, answered with `ignore`;
     - `buildAiOnlyBattleOffer`, `selectAiOnlyBattle` for each of the four values, and the chosen hex;
     - then `resolveMeleeIntercept` with `fight` or `ignore`, and the whole state after.
     Include a match with a human playing (offers to the human), an observed match (AI-only offer), a hex with three owners, and a hex the human can't see.
   - **`moves`** (at least 300 cases): `args` is `[mapId, unitType, from, to, budgetFlags]` on cells of real battle footprints, and `result` is the planned path, its cost, the first stop and the reason when refused. It covers `planTacticalMarch`, `effectiveTacticalMovementPointBudgetForMarchLeg`, the road and railway links, terrain-bonus entries, weather and fortified cells.
2. Make a compiled copy of the reference at the tag in `$SCRATCH`, as `reference/README.md`, `scenarios/`, describes. Set `TEMP` and `TMP` to a new folder in `$SCRATCH`.
3. In the copy, run `node <repository>/reference/battle-rules/export-battles.cjs <output folder>` twice with Node 24, into two folders in `$SCRATCH`. Both runs must exit with 0 and write the same `manifest.json`. If they differ, something read the clock or `Math.random`. Find it and fix the script. The script must stop with an error when the reference stores anything other than the orders it was given, or when a case meant to reach an outcome doesn't.
4. Copy one output into `reference/battle-rules/`. Link the files in `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj` with the `LinkBase` `ExportedBattles`, like the `ExportedCombat` line.
5. Add `AgentWars.Core.Tests/Support/ExportedBattles.cs`, a reader that returns typed cases for each file, built on `GoldenFile`.
6. Describe the files in `reference/README.md`, in the layout of `combat-rules/`, with the measured counts and the run time. Add the command to `AGENTS.md`, Reference Data, with the run time.

### Tests

`Support/ExportedBattlesFileTests.cs`:
- the hashes and the totals of each file;
- that every end reason, every order kind, every map and each failure listed above appears at least once;
- that no file holds a path or a key (copy the check of `ExportedTalkFileTests`).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedBattlesFileTests"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 2: Battle Consultations Exported From the Reference

### Steps

1. Create `reference/battle-ai/export-battle-ai.cjs`. Model it on `reference/ai-rules/export-ai.cjs` and `reference/talk-rules/export-talk.cjs`: the scripted model server in place of OpenRouter, the line table of texts, and `ONLY=<name>`. It plays four matches, each from a crowded opening (as in Phase 1) to a battle and through it:
   - **`duel`**: an AI-only battle on `western_europe`, with messages off, to a quiet end.
   - **`truce`**: an AI-only battle on the global map, with messages `all` and agreements allowed. The scripted talk records a non-aggression pact before the battle. It ends by both exits. Give it the origin and terrain bonuses at High and the weather bonus at Default.
   - **`player`**: a human battle on `northern_america` against a model-led AI, with messages `human_only`.
   - **`neutral`**: a human battle against Neutral. No model is called, but the file proves that.
2. For each consultation, write in the format of `reference/ai-rules/`:
   - the system and situation messages as line numbers of the table;
   - every request and its settings;
   - every tool call and answer;
   - the reply;
   - what the reply stored: the draft, callbacks, spared owners, propaganda and exit;
   - the drop reasons.
   For each talk, write the format of `reference/talk-rules/`.
   The scripted model must call each battle tool (`plan_route`, `check_distance`, `get_map`, `rules`, `assess_unit`, `estimate_combat`) at least twice. It must answer with:
   - every order action;
   - a forbidden field (`assign_order`, a missile launch, `agreementDecisions`, `memoryUpdates`);
   - a clamped move;
   - a bad target;
   - an exit with no orders;
   - one reply that can't be read.
3. Run it twice in the compiled copy with `TEMP` and `TMP` set, compare the manifests, and copy one output into `reference/battle-ai/`. Link it with the `LinkBase` `ExportedBattleAi`.
4. Generalize `ExportedStepReader` if it needs to, and add `Support/ExportedBattleAi.cs`.
5. Describe the files in `reference/README.md` and add the command to `AGENTS.md`.

### Tests

`Support/ExportedBattleAiFileTests.cs`:
- the hashes and totals;
- that prompts join back into text;
- that every battle tool was called;
- that each of the four matches reached a battle;
- that no file holds a key, a path or a model id other than the scripted one.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedBattleAiFileTests"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 3: Battle Facts of the Recorded Matches

### Steps

1. Create `reference/recordings/extract-recorded-battles.cjs`. Model it on `extract-recorded-combat.cjs`. Read `match_records` with `node:sqlite` read-only. It may read only these record types:
   - `match_started`;
   - `resolution_input` of the kinds `battleStart`, `tacticalBeat`, `battleExit` and `meleeDecision`;
   - `random_draws`;
   - `tactical_orders_committed`;
   - `tactical_resolution`;
   - the `state` frames of tactical steps.
   Never read `consultation_exchange`, `seat_view` or a message table. From the `tables` of an input and from a `state` frame, read only `units`, `unit_transport_assignments`, `res_s_control`, `res_s_infrastructure` (rubble, damage and fortifications), `res_t_feature_overrides`, `turn_state`, and from `game_config` only the keys `tactical_battle_snapshot_json_v1`, `ai_only_battles`, `ai_only_beat_limit`, the four bonus levels and the game seed. Never read `seats` (nicknames), `ai_callback_subscriptions`, `ai_memory` or a message, note or propaganda table. Check each column you read against `src/main/gameDb/` at the tag, and refuse any other table.
2. For each battle, write one case: `args` is `[match, turn, battleId]`, and `result` holds:
   - **`start`**: the snapshot of the first tactical frame, in the fields of **Appendix A** without `tacticalCountryNameByH3` (the port reads the countries from the map), the `battleStart` draws, and from the `battleStart` input the `strategicPreviousHexes` and a strategic state in the format of `combat-rules/` (units, cargo, control, rubble, damaged, fortified), so that a start can be placed again from them.
   - **`beats`**, one entry for each beat:
     - the snapshot before the beat, and the strategic state of the `tacticalBeat` input in the same format;
     - the stored drafts of `context.storedDrafts`, cut to game facts: rows of unit and cell, target type, the `exitBattle` flag, and the spared owners. Leave out `strategy`, `propaganda`, `callbacks` text and every other string;
     - the draws;
     - the dice and losses from `tactical_resolution`;
     - the snapshot after.
   - **`end`**: the end reason, the destroyed parents and the strategic units after.
3. The script refuses to write any string that is not a cell, a unit id, a sub-unit id, a battle id, a seat id, an order action, a unit type, a target type, an end reason, a terrain kind, a weather state, a bonus level or a road and railway side string of `0` and `1`. Each kind is checked against its closed list or its pattern, never accepted for its field name alone. Country names, display names and every other text are left out, not emptied. Give it a `--self-check` that proves the refusal, as `extract-recorded-replay.cjs` does.
4. **Needs the recordings.** Nobody has given their folder. Before you change anything in this phase, ask under your run's question protocol where the two recordings or their copies are, unless an earlier answer already names it, and do steps 1 to 3 only after the answer. Copy them into `$SCRATCH`. Never open the originals with a program that can write. Never write their folder or path into the repository, a log, a test, a commit message or the decisions log.
5. Run `node reference/recordings/extract-recorded-battles.cjs <output folder> fog-off=<copy> fog-on=<copy>` twice with Node 24, and compare the manifests. Copy one output to `reference/recordings/battles/`, link it with the `LinkBase` `RecordedBattles`, and add `Support/RecordedBattles.cs`.
6. Describe the files in `reference/README.md` and add the command to `AGENTS.md`.

### Tests

`Support/RecordedBattlesFileTests.cs`:
- the hashes and totals;
- that the battles and their turns agree with the `battleHex` of `reference/recordings/combat/`;
- that no forbidden text is in the files (copy `TheExtractsHoldNoForbiddenText`);
- that every string field is one of the allowed kinds above.

### Verify

```powershell
node reference/recordings/extract-recorded-battles.cjs --self-check
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedBattlesFileTests|FullyQualifiedName~RecordedCombatFileTests"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 2: Map Data and the Battle Record

## Phase 4: Road and Railway Sides of Each Cell

### Steps

1. Read `src/main/terrainRoadRailSidesLoad.ts`, `src/shared/tacticalTransportLink.ts` and the pack's format in `tools/terrain_pipeline/README.md`.
2. Add `PackPaths.TacticalRoadRailSides` (`terrain_res4_road_rail_sides.json` on the global map, `terrain_res_t_road_rail_sides.json` on a region).
3. Read the pack in `GameMapLoader.Load` through a new type, `RoadRailSidesReader`, so `GameMapLoader.cs` grows only by a call. Store `GameMap.RoadSides` and `GameMap.RailSides` as `FrozenDictionary<HexCell, RoadRailSides>`, where `RoadRailSides` holds the side flags in the pack's order. The reference treats the pack as optional and reads nothing when it is missing. Do the same, and log at `Info` once when it is missing.
4. Give the map proof's sample `GameMap` builders an empty value, so nothing else changes.

### Tests

`Maps/RoadRailSidesTests.cs`:
- the global map and `western_europe` load a known number of cells with sides (measure it once with Python on the zip and write it in the test);
- a cell named in the reference test `tacticalBattle/tacticalTransportLink.test.ts` has the sides it expects;
- a map folder without the pack loads with none.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RoadRailSidesTests|FullyQualifiedName~GameMapLoaderTests"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 5: The Battle Area, Codes, Ranges and Cell Terrain

### Steps

Create `AgentWars.Core/Battles/`. Port:

- `src/shared/tacticalBattleFootprint.ts`: `BattleArea.For(map, hex)`, with `TACTICAL_BATTLE_MARGIN_RINGS = 3`. The core is the tactical children. The margin rings keep only cells whose parent is on the map. Cells go in the stable code order of `sortCellsForStableLlmCodes`. Cache by map and hex, in an instance the map owns, never a static.
- The battle's cell codes (`indexToCode`), next to `Briefings/MapCodes.cs`.
- `src/shared/tacticalRanges.ts` and `src/shared/tacticalSubUnitCounts.ts`: movement 2, 4, 3, 0, 0; ranged 2, 5, 10, 99, 0; sub-units 8, 4, 3, 4, 1.
- `tacticalBattleTerrainKindByCell` and `battleCellTerrainKind`, and `buildTacticalOverrideRows` (`terrainTacticalOverrideRows.ts`): an open-water cell under a coastal hex stays water.
- `unitOrigin/tacticalBirthCountry.ts` and `unitOrigin/tacticalOriginAreas.ts`: the country and origin area of a battle cell. `GameMap.BirthCountries` and `OriginAreas` already hold them. Port only the reading, and leave the reference's caches out.

Reference tests: `src/shared/tacticalBattleFootprint.test.ts` (5), `src/shared/tacticalSubUnitCounts.test.ts` (1), `terrainTacticalOverrideRows.test.ts` (6), `unitOrigin/tacticalBirthCountry.test.ts` (8).

### Tests

The ported cases. `Battles/BattleAreaTests.cs` also checks:
- the footprint and core of every `starts` case of `ExportedBattles` against `tacticalChildH3Indexes` and `coreChildH3Indexes`, in order;
- the terrain kind of every cell.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 6: Battle Options and the Battle in the State and Match File

### Steps

1. Port `src/shared/aiOnlyBattles.ts` and `src/shared/aiOnlyBeatLimit.ts`:
   - `aiOnlyBattlesForRequest`, `aiOnlyBattlesFromStored`, `aiOnlyBeatLimitForRequest`, `aiOnlyBeatLimitFromStored`, `aiOnlyBeatLimitReached` and `aiOnlyBeatsLeft`;
   - the values of `selectAiOnlyBattle`, here only the enum.
   **The port's new-match default is `None`**, by the user's choice, while a stored value follows the reference. Write a comment that names this and the milestone that changes it: "until the battle screens exist".
2. Add `BattleSettings` as **The Battle in the Port** shows. Add `MatchSettings.Battles` as an `init` property with the default `BattleSettings.Off`, so the client's three constructor calls don't change. Check it in `MatchOpening.Checked`.
3. Add the records of the battle: `BattleId`, `SubUnitId`, `SubUnit`, `BattleParties`, `BattleArea`, `Battle` with every field of **Appendix A**, `BeatActivity` and `BattleEndReason`. Add them to `MatchState` with `Battle? Battle`, the transport baseline, the callback stash, `FoughtThisTurn` and `BattlesThisTurn`. Add `MatchSeat.OffersBattles`.
4. The match file:
   - Raise `MatchFileSettings.FormatVersion` from 5 to 6.
   - Add a config group `BattleConfig` with the keys `ai_only_battles`, `ai_only_beat_limit`, `human_battles` (the port's own, for the multi-human option), `tactical_battle_snapshot_json_v1`, `tactical_transport_baseline_json_v1` and `tactical_callback_stash_json_v1`. Write the snapshot in the reference's field names with `ReferenceJson.Write`.
   - Add the seat column `offers_battles` to the seats table.
   - Let `TurnNotesTable`, `SideMessagesTable` and `CommanderPropagandaTable` write and read the tactical scope, which comes with phase 19 and phase 27. Leave their readers as they are until then.
5. Add a sample with an active battle, the battle options on, and a seat that does not offer battles to `StoredStates`. Change the assertion `Assert.Equal(5, MatchFileSettings.FormatVersion)` in `Diplomacy/DiplomacyConfigTests.cs` to 6: it records the version, not a golden value. Later phases add members to the match file under version 6, because the branch ships as one change.

Reference tests: `src/shared/aiOnlyBattles.test.ts` (5), `src/shared/aiOnlyBeatLimit.test.ts` (13).

### Tests

- The ported cases, with the port's default noted in the one case that reads the new-match default (keep the reference's expected value for the stored value, and add a second assertion for the port's default).
- `StoredStateCoverageTests` passes with the new members.
- `Storage/MatchFileVersionTests` (or the existing test of the version) reads 6, and a file of version 5 is refused with the existing message.

### Docs

`doc/multiplayer-v1.md`, Match Options: the three battle options, their port defaults and why.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Storage|FullyQualifiedName~AiOnlyBattle|FullyQualifiedName~BeatLimit"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~MatchOpening"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 3: Movement

## Phase 7: Enter Costs, Budgets and Road and Railway Links

### Steps

Port to `AgentWars.Core/Battles/Movement/`:
- `src/shared/tacticalTerrainMovement.ts` (`tacticalEnterHexMovementCost`, `tacticalLandUnitMayOccupyCellWithoutTransport`).
- `src/shared/tacticalMarchStepCost.ts`.
- `src/shared/tacticalTransportLink.ts`, with the side index from `gridDisk(from, 1)` without `from`, and multipliers 2 and 3.
- `src/shared/tacticalFortificationMovement.ts` (`tacticalMarchSetForMover`).
- `effectiveTacticalMovementPointBudgetForMarchLeg` with the weather budgets. The weather rules already exist in `AgentWars.Core/Bonuses`. Reuse them.
- `src/shared/tacticalLandReachabilityWithinBudget.ts`.
- The terrain-bonus category `terrainBonusMarchCategoryFor` (`src/shared/terrainBonusMarch.ts`).

Reference tests: `src/shared/tacticalMarchStepCost.test.ts` (3), `src/shared/tacticalFortificationMovement.test.ts` (3), `tacticalBattle/tacticalTransportLink.test.ts` (11), `tacticalBattle/tacticalTerrainCombatModifiers.test.ts` (only its movement cases; the rest go to phase 13).

### Tests

The ported cases, and the budgets and first legs of the `moves` cases of `ExportedBattles` that have no path search (budget only).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles.Movement"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 8: The March Planner

### Steps

Port:
- `src/shared/tacticalLandMarchContinuity.ts`: the state search keyed by cell and previous cell.
- `src/shared/tacticalMovementPlanner.ts` (`planTacticalMarch`, `stopIdxWithMinimumOneHexProgress`): the naval search.
- `src/shared/tacticalMarchBeatSearch.ts` (`searchTacticalMarchBeats`, `preferFasterTerrainBonusMarch`).
- `src/shared/tacticalMarchDestinationBlock.ts`.
- `src/shared/collectTacticalLegalMoveDestinationHexes.ts`.
- `tacticalBattle/tacticalMovementPlanningCache.ts`: memo size 64, owned by the battle runner and not static.

Order ties exactly as the reference does: in a priority queue, read which entry comes out first on equal cost, and copy it. The port's `HexRange` has a priority queue that copies the strategic planner's order. Check whether this planner uses the same rule before you reuse it.

Reference tests:
- `tacticalBattle/tacticalMovementPlanner.test.ts` (29)
- `tacticalBattle/tacticalMovementPlannerStepLegality.test.ts` (20)
- `tacticalBattle/tacticalMovementPlanningCache.test.ts` (6)
- `src/shared/tacticalMarchBeatSearch.test.ts` (8)
- `src/shared/tacticalMarchDestinationBlock.test.ts` (3)
- `src/shared/collectTacticalLegalMoveDestinationHexes.test.ts` (6)

### Tests

The ported cases, and every `moves` case of `ExportedBattles`: path, cost, first stop and refusal.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles.Movement"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 9: Order Checks of a Beat

### Steps

1. Define the order set of a beat, `BeatOrders`. Use the rows of `AgentWars.Core/Orders` with battle cells: moves, ranged, air strikes with target type, drops, ferries and embarks, plus `ExitBattle`. It is the port's `TacticalOpponentPlanPayload`, and every seat uses the same type.
2. Port:
   - `tacticalBattle/tacticalSnapshotGuards.ts` (`tacticalComputeMovementOrderOutcomeForPlayer`, in the reference's check order);
   - `tacticalBattle/tacticalOpponentOrderValidation.ts`;
   - `gameActions/tacticalGroupRangedTargetValidation.ts`;
   - `gameActions/tacticalHumanAirStrikeValidation.ts`;
   - `gameActions/tacticalMarchOrderGuards.ts`;
   - `tacticalBattle/tacticalFerryAirportGuards.ts`;
   - `tacticalBattle/tacticalClampedMoveGuards.ts` (`holdsShooterOnClampedMove`);
   - `tacticalBattle/tacticalValidationResult.ts`.
   The reference checks a human's orders and an AI's orders by two paths. Keep the two, chosen by the kind of seat, as `AshoreRules` does for going ashore. Never by "the human".

Reference tests:
- `tacticalBattle/tacticalClampedMoveGuards.test.ts` (7)
- `tacticalBattle/tacticalFerryAirportGuards.test.ts` (13)
- `tacticalBattle/tacticalEmbarkOrderValidation.test.ts` (4)
- `gameActions/tacticalGroupRangedTargetValidation.test.ts` (4)
- `gameActions/tacticalHumanAirStrikeValidation.test.ts` (1)

### Tests

The ported cases.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 10: Moves and Head-On Contact

### Steps

Port:
- `tacticalBattle/tacticalMovementApply.ts`, with `withTacticalMarchStop` and the debark of a land unit that moves on its own;
- `tacticalBattle/tacticalHeadOnContact.ts`, with the head-on seed text of **Facts**, through `IRandomSources` with `RandomPurpose.HeadOnContact`. Reuse the strategic `HeadOnContact` picker with a seed parameter. Don't copy it;
- `tacticalBattle/tacticalPlanStateMovement.ts`;
- `tacticalBattle/tacticalRulesAdapter.ts` and `tacticalBattle/tacticalSpatialAdapter.ts`, which let the strategic rules read battle cells.

Reference tests:
- `tacticalBattle/tacticalMovementApply.test.ts` (14)
- `tacticalBattle/tacticalHeadOnContact.test.ts` (2)
- `tacticalBattle/tacticalRulesAdapter.test.ts` (5)
- `tacticalBattle/tacticalSpatialAdapter.test.ts` (2)
- `tacticalBattle/tacticalPlanStateMovement.test.ts` (1)
- `tacticalBattle/tacticalOpponentMarchConsultationParity.test.ts` (5)

### Tests

The ported cases.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 4: Battle Start

## Phase 11: Parties, Previous Hexes and Placement

### Steps

1. **Previous hexes.** The reference remembers each unit's hex before its move during Ready (`rememberStrategicHexBeforeMove`, `listStrategicPreviousHexes`). It never saves them. The port keeps them in `MatchState.PreviousHexes` (unit to hex, an immutable map), written wherever the reference calls `rememberStrategicHexBeforeMove`: the strategic move loop, the air ferries (`gameActions/airFerryResolution.ts`) and the sealift moves (`gameActions/sealift.ts`), each only when the hex changes, and kept until the unit moves again. It is internal state that decides an entry side. Store it in the match file so that a later load keeps it, vary it in `StoredStates`, and never send it to a view. The reference clears it only at a new match and at a load. Copy that, and keep the entries of units that no longer exist, as the reference does.
   Phase 21 tests it against the recordings: for each recorded battle, the previous hexes that the port's replay of the turn before it writes must equal the `strategicPreviousHexes` of the `battleStart` input for every unit that moved in that turn. Older entries can't be checked from one turn, because each recorded turn starts from its own recorded state.
2. Port:
   - `tacticalBattle/tacticalBattleParties.ts` and `tacticalBattle/opposingParty.ts`;
   - `tacticalBattle/computeTacticalBattleSnapshot.ts`: `orderTacticalCellsForPlacement` with the draws of **Facts**, the parent order and the per-sub-unit loop, `claimInitialPlacementHex` and `placementPassableForSide`;
   - `tacticalBattle/tacticalFortificationPlacement.ts`, `tacticalBattle/tacticalFortificationOwners.ts` and `tacticalBattle/tacticalMissilePlacement.ts`;
   - `src/shared/unitIds.ts` (`formatTacticalSubUnitId`).
   The entry is `BattleStart.Place(map, state, hex, BattleId id, IRandomSources random)`. It returns a `Battle`, or the failure text of the reference.
3. The parties by kind of seat: two owners, one of them a human seat, give `{opposing}`; two AI seats give lead and opposing. This is the reference's shape. Phase 29 adds the human against human shape for the "every battle" option: two human seats give lead and opposing by seat order, as for two AI seats. Write `BattleParties` so that shape fits, and test it here.

Reference tests:
- `tacticalBattle/computeTacticalBattleSnapshot.test.ts` (11)
- `tacticalBattle/computeTacticalBattleSnapshotDb.test.ts` (16)
- `tacticalBattle/opposingParty.test.ts` (2)
- `tacticalBattle/tacticalPartiesSeats.test.ts` (5)
- `tacticalBattle/tacticalFortificationPlacement.test.ts` (4)
- `tacticalBattle/tacticalFortificationOwners.test.ts` (1)
- `tacticalBattle/tacticalMissilePlacement.test.ts` (3)

### Tests

The ported cases. `Battles/ExportedStartTests.cs` checks every `starts` case of `ExportedBattles`: the battle given the case's id, the sub-units in order with their cells, the placed counts, the draws in order with `RememberingRandomSources`, and the failure text.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles|FullyQualifiedName~StoredState|FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~ReplayedTurnTests"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 12: Starting a Battle

### Steps

1. Port the start of `tacticalBattle/tacticalBattleSession.ts` (`startTacticalBattleForEnclosingHex`):
   - clear the destroyed parents;
   - place;
   - set `MatchState.Battle`;
   - clear the tactical turn notes;
   - capture the transport baseline (`tacticalBattle/tacticalTransportBaseline.ts`);
   - stash the callbacks of the AI parties (`openRouter/tacticalCallbackSubscriptionLifecycle.ts`, `stashOpponentCallbackSubscriptionsForTacticalBattle`).
   The entry is `BattleSession.Start(map, state, hex, random)`. It returns the new state, or a refusal. The id is `BattleId.For(hex, state.TurnNumber, state.BattlesThisTurn + 1)`, with the text `tb-{hex}-{turn}-{n}`. Starting a battle raises `BattlesThisTurn` and adds every human party to `FoughtThisTurn`. `StrategicTurn.Finish` clears both, so a battle from an offer is counted in the turn it is fought in.
2. Port `tacticalBattle/tacticalBattlePersistence.ts` as reading and writing the state through phase 6's config group, with the reference's restore checks: phase planning, the same turn, and every parent still present.
3. Port `tacticalBattle/tacticalCallbackStashPersistence.ts` and `filterCallbackSubscriptionsForTacticalBattleRoster`.

Reference tests: `tacticalBattle/tacticalBattleSession.test.ts` (15; the start cases now, and the rest in phases 17 to 19).

### Tests

The ported cases. Recorded starts: for every battle of `RecordedBattles`, `BattleSession.Start` on the recorded state, given the recorded id, gives the recorded start snapshot and draws. The recorded state is the strategic state and the previous hexes that the extract took from the `battleStart` input.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 5: Fire and Melee in a Beat

## Phase 13: Ranged Targets, Line of Sight, Cover and the Sweep

### Steps

Port:
- `src/shared/tacticalTerrainCombatModifiers.ts`: the range cap on forest, urban or rubble, and mountain line of sight with the fallback search across icosahedron faces. The strategic code has a version of that search. Reuse it.
- `tacticalBattle/tacticalRangedTargetResolve.ts`: `pickClosestEnemyTacticalRangedTargetForSubUnit`, `resolveTacticalRangedTargetForSubUnit` and `collectTacticalTempoAttacks`, with spared owners and hold fire.
- `tacticalBattle/tacticalCombatInput.ts`: `buildTacticalReturnFireContext` and the land on carriers that is left out of ranged fire.
- `createTacticalTerrainCoverLookup`, with the battle source of terrain cover in `AgentWars.Core/Terrain/TerrainCoverRules.cs`.

Reference tests:
- `tacticalBattle/tacticalTerrainCombatModifiers.test.ts` (14, less those already ported)
- `tacticalBattle/tacticalRangedTargetResolve.test.ts` (6)
- `tacticalBattle/tacticalRangedBaselineEligibility.test.ts` (2)
- `tacticalBattle/tacticalBattleHoldAutomaticFireAgainst.test.ts` (2)

Also port the return fire cases of the strategic combat tests that G3.3 left for battles.

### Tests

The ported cases, and the `sweep` of every `beats` case of `ExportedBattles`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles|FullyQualifiedName~AgentWars.Core.Tests.Combat"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 14: Air Strikes, Drops, Rubble and Fortifications

### Steps

Port:
- `tacticalBattle/tacticalAirStrikeUnits.ts`;
- the infrastructure strike of a battle in `applyTacticalAirStrikeThenRangedPhaseOnBattle`: core cells only, with the counter-fire thresholds of urban 3, airport 7 and seaport 3;
- `tacticalBattle/tacticalAirDrop.ts`;
- `gameActions/tacticalRangedInfrastructureRubble.ts` and `recordTacticalRangedRubble`;
- `tacticalBattle/tacticalFortificationSoak.ts`.

Reuse the strategic `AirStrikes`, `AntiAirFire`, `AirDrops`, `FortificationCombat` and `InfrastructureDamage` through parameters where the reference reuses its strategic functions. Where the reference has a battle-only function, write a battle-only type.

Keep reference bug 3, the anti-air raw number of a drop, if the battle path calls the same function. Read it and check.

Reference tests:
- `tacticalBattle/tacticalAirDrop.test.ts` (6)
- `tacticalBattle/tacticalFortificationSoak.test.ts` (1)
- `gameActions/tacticalRangedInfrastructureRubble.test.ts` (3)

Also port the strike cases that G3.3 left out: strike footprint checks, a targeted strike, and rubble in a battle.

### Tests

The ported cases.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles|FullyQualifiedName~AgentWars.Core.Tests.Combat"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 15: Boarding, Cargo, Slot Edits and Ferries in a Battle

### Steps

Port:
- `tacticalBattle/tacticalEmbarkedCargoSync.ts`;
- `tacticalBattle/tacticalSealiftSlotUpdate.ts` and `tacticalBattle/tacticalSealiftStackState.ts`;
- the boarding phase (`applyTacticalEmbarkPhaseOnBattle`) and `applyTacticalEmbarkCommittedOrdersToStrategicDb`;
- the ferry phase (`applyTacticalFerryPhaseOnBattle`, `tacticalFerryApplyOutcome`, `withoutFerryForDroppedUnits`);
- `tacticalBattle/tacticalCompositeOrdersApply.ts`.

A slot edit in a battle is open to every party, as the strategic slot edit is to every seat.

Reference tests:
- `tacticalBattle/tacticalEmbarkedCargoSync.test.ts` (3)
- `tacticalBattle/tacticalCompositeOrdersApply.test.ts` (4)
- `tacticalBattle/tacticalRangedCargoRemoval.test.ts` (1)

### Tests

The ported cases.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 16: Melee and the Phases Before It

### Steps

1. Port:
   - `tacticalBattle/tacticalMeleeApply.ts` (`applyTacticalMeleeAfterSupportOrders`, `tacticalSubUnitLayoutSeed32`), which reuses the strategic `Melee` with battle cells;
   - `tacticalBattle/tacticalStrategicOrderPhases.ts` (900 lines; split it by phase into several types, none over 600 lines);
   - `syncStrategicUnitsDbWhenTacticalParentsEliminated` and `deleteStrategicParentUnitAndApplyTransportOutcome`.
2. Add the beat's combat seed of **Facts** as `BeatSeeds.Combat(state, battle)`, and open one `RandomPurpose.Combat` stream for each beat.

Reference tests:
- `tacticalBattle/tacticalMeleeApply.test.ts` (5)
- `tacticalBattle/tacticalStrategicOrderingAlignment.test.ts` (12)
- `src/shared/tacticalQuietBeat.test.ts` (9): port `isQuietBeat` and `anySubUnitMovedCloser` here too, because they read the phase results.

### Tests

The ported cases. Each `beats` case of `ExportedBattles` compared phase by phase, with no whole-beat runner yet:
- run each phase on the exported state before it;
- compare its dice, losses and draws.

Write a test helper that runs the phases in the reference's order. Phase 17 replaces it with the real runner.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 6: Whole Beats and Ends

## Phase 17: A Beat With a Human Party

### Steps

1. Port `applyHumanTacticalDraftBeatInStrategicOrder` and the draft preparation of `gameActions/humanTacticalDraftCommit.ts`:
   - validate;
   - clip the human's marches to their first stop (the continuations of queued paths are G5's);
   - sweep the opponent (never a human seat);
   - `sanitizeOpponentTacticalDraftForReadyCommit`.
   The entry is `BattleBeat.Resolve(map, state, IReadOnlyList<(SeatId Seat, BeatOrders Orders)> plans, random)`. It returns the new state and a `BeatResult`: the phase results, the losses, the dice, the activity, the moves and the infrastructure events.
2. Port `gameActions/tacticalBeatPlayback.ts` as `BeatPlayback`: the shots, flights, moves, losses and dice of a beat, in the shape of `TurnPlayback` with battle cells. Phase 34 filters it by viewer. It holds no presentation timing.
3. Port `reconcileInfrastructureAfterTacticalBeat` and `lossAttribution/tacticalLossAttribution.ts` (`captureTacticalBeatLossNote`), writing turn notes with scope `tactical`, the battle id and the beat. The turn notes reader of the strategic prompt must still read the strategic scope only, as the reference's does.

Reference tests:
- `gameActions/sanitizeOpponentTacticalDraft.test.ts` (4)
- `lossAttribution/tacticalLossAttribution.test.ts` (6)
- `tacticalBattle/tacticalToastKillSlice.test.ts` (2)
- `tacticalOpponentPlanPostBeatMerge.test.ts` (6)
- `tacticalBattle/tacticalBattleSession.test.ts` (the beat cases)

### Tests

The ported cases. `Battles/ExportedBeatTests.cs` covers every human `beats` case whole: the state after, the snapshot after, the dice, the losses and every draw.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 18: An AI-Only Beat and How It Ends

### Steps

1. Port `tacticalBattle/aiOnlyTacticalBeat.ts` (`applyAiOnlyTacticalBeat`, `keptOrdersForSeat`) and `gameActions/aiOnlyTacticalCommit.ts`, as a second path of `BattleBeat.Resolve` chosen by the parties' shape (lead present). Don't key it on "two AI seats", because phase 29's human against human battle uses the lead shape for its order and the human checks for its orders.
2. Port `src/shared/tacticalAnnihilation.ts` and the end reasons in their order.
3. `BattleBeat` sets `aiOnlyEndReason`, `quietBeatStreak` and `lastBeatActivity` as the reference does, only for an AI-only battle.

Reference tests:
- `tacticalBattle/aiOnlyTacticalBeat.test.ts` (18)
- `tacticalBattle/tacticalAnnihilation.test.ts` (9)
- `gameActions/aiOnlyTacticalCommit.test.ts` (2)

### Tests

The ported cases. Every AI-only `beats` case of `ExportedBattles`, whole. Every beat of every battle of `RecordedBattles`, whole, from the recorded snapshot and stored drafts: the snapshot after, the dice, the losses, the draws and the end reason. **This is the most important check of the engine. A mismatch is never accepted.**

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 19: Leaving a Battle

### Steps

1. Port `endTacticalBattleSessionCore` and its three modes, as `BattleSession.End(map, state, BattleEndMode mode)`. It returns the new state and the destroyed parents.
2. Port `tacticalBattle/destroyedBattleParents.ts` (as a value the result returns, not a module list), `tacticalBattle/battleParentLossNotes.ts`, `src/shared/destroyedBattleParent.ts` and `tacticalBattle/tacticalBattleMemoryRelease.ts`.
3. Write the battle loss rows that `BattleLossRow`, `StrategicLossWindow`, `RecentTurnLossLines` and `SideRecordsSection` already read. Pass them in where the callers pass `[]` today: `BriefingFormatter.cs:66` and `OrdersSideSections.cs:53` and `:80`.
4. Port the cases that G3.5 and G3.6 left out about battle losses in the turn notes and side records (see rule 8).

Reference tests:
- `tacticalBattle/battleParentLossNotes.test.ts` (8)
- `src/shared/destroyedInBattleLine.test.ts`
- the end cases of `tacticalBattle/tacticalBattleSession.test.ts`

### Tests

The ported cases. Every `exits` case of `ExportedBattles`, and the end of every battle of `RecordedBattles`: the destroyed parents, the strategic units after and the cargo.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Battles|FullyQualifiedName~AgentWars.Core.Tests.Losses|FullyQualifiedName~AgentWars.Core.Tests.Briefings.Notes"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 7: The Strategic Side

## Phase 20: The Probe, the Offers and the Pause Before Melee

### Steps

1. Split `StrategicTurn` into two steps without changing a result:
   - `StrategicTurn.ResolveToMelee(state, map, orders, random, ledSeats)` returns a `PausedTurn`: plain data with the ledger, the merged orders, the combat seed, the number of combat draws made before melee, and the melee candidates. It holds no open generator.
   - `StrategicTurn.Finish(paused, IReadOnlySet<HexCell> battleHexes, random)` opens the combat stream again with the same seed and `SkippedDraws` equal to that number, as `gameActions/meleeInterceptStrategicResolve.ts` does, then runs melee and everything after through the port of `gameActions/meleeInterceptReadyFinalize.ts` (the port's existing finish code; check it against that file).
   - `StrategicTurn.Resolve` calls `ResolveToMelee` and keeps going on the **same** stream with no battle hexes, with no second stream and no probe, so every existing test, the recorded and exported turns and every match with battles off keep exactly today's draw log. Only a turn that really pauses resumes on a second stream, as the reference's does.
2. Port:
   - `gameActions/meleeInterceptCandidates.ts`;
   - `filterMeleeCandidateHexesWithTacticalEntry` with the probe id `melee-intercept-entry-probe|{hex}`, so its `BattlePlacement` streams appear inside the turn in the reference's order;
   - `gameActions/aiOnlyBattleOffer.ts` and `selectAiOnlyBattle` with its FNV random choice;
   - `gameActions/meleeInterceptPendingState.ts`: what the pause keeps, and `mergeMeleeCandidateHexesIntoHumanFogSnapshot`. While offers are open, each offered seat's view adds its own offered hexes to its visible and explored hexes, and no other seat's view changes. The reference's decision token becomes the turn number of the request;
   - the checks of `gameActions/meleeInterceptStrategicResolve.ts`: the turn, the phase, and that a chosen hex is a candidate, with its refusal texts.
   The entry is `BattleOffers.For(map, paused, BattleSettings settings, seats)`. It returns, for each human seat in seat order, its offerable hexes, and the AI-only choice when no human is still playing. Read **Who Is Offered What** below.
3. `PausedTurn` stays out of `MatchState`, as the reference keeps it in memory.

#### Who Is Offered What

- **AI-only battles.** Only while no human seat is still playing (none, or all out), with `AiOnly` not `None`: the reference's offer, one hex held by exactly two active AI seats. The host gives it to a local observer, who may Fight it or Ignore (phase 29).
- **Humans.** With `WithHumans`:
  - `HumanAgainstAi` offers a seat each candidate it can see that holds that seat and exactly one other owner, an AI seat or Neutral.
  - `Every` also offers hexes with that seat and exactly one other human seat.
  - `Off` offers nothing.
  - A seat with `OffersBattles` off gets no offer. Its hexes still go to the other party when that is a human who offers.
- **When the probe runs.** Never with battles off (`AiOnly` `None` and `WithHumans` `Off`), so the draw log stays as it is today. With `WithHumans` on, every candidate that a playing human seat sees and that holds that seat and one eligible other owner is probed, **even when that seat's `OffersBattles` is off**, because the reference's preference lives in the renderer and its main process still pauses and probes. A seat with offers off is then answered Ignore at once.
- **Probe order.** Each hex is probed once, in the order of the candidates, whichever seats it is offered to.
- **One battle per human per turn.** A human has one answer to give: `BattleChoiceRequest` names one hex or none. Offers are made at the pause of the turn being resolved, and `FoughtThisTurn` still holds the humans who fought during that turn's planning, so `BattleOffers.For` does not read it: the battle taken from an offer is fought in the next turn's planning and belongs to that turn. `StrategicTurn.Finish` clears `FoughtThisTurn` and `BattlesThisTurn`, before any battle of the next turn starts. The set matters for the planning entry of phase 32. When a human chooses a hex that holds another human seat (`Every`), that other human is a party to the battle and fights it, so the other seat's offers are withdrawn at once: a human fights at most one battle in a turn, whichever side started it.
- **One human.** With `HumanAgainstAi` this is exactly the reference. Prove it with the `offers` cases.

Reference tests:
- `gameActions/meleeInterceptCandidates.test.ts` (7)
- `gameActions/meleeInterceptFogMerge.test.ts` (2, about `meleeInterceptPendingState.ts`)
- `src/shared/aiOnlyBattles.test.ts` (the selection cases, if phase 6 left them)

### Tests

The ported cases. Every `offers` case of `ExportedBattles`: the candidates, the offer or choice, the streams and draws of the whole turn in order (combat, probe streams, combat again with its skip), and the state after `Finish` with the chosen hex or with Ignore. Tests of the port's own:
- with battles off, the draw log of a turn with contested hexes is the same as before the split, with no probe stream;
- a seat with offers off is probed and answered Ignore;
- several humans with each option;
- a hex offered to two humans;
- a seat that doesn't offer;
- an offer that names no hex the seat can't see, for three, five and six seats.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~AgentWars.Core.Tests.Combat|FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 21: Recorded Turns Through the Battle Path

### Steps

1. Change `RecordedTurnTests` and `ReplayedTurnTests` to pass the recorded battle hex through `ResolveToMelee` and `Finish` instead of `ResolveMerged` with a set. Keep `ResolveMerged` only if another caller needs it.
2. For each recorded turn with a battle, run the battle of `RecordedBattles` between the turn and the next. Check that the strategic state at the next turn's first frame equals the recording after the battle. This joins the engine with the strategic turn on real data.
3. Check the previous hexes as phase 11 says: for each recorded battle, the previous hexes the port's turn wrote equal the `strategicPreviousHexes` of the `battleStart` input for every unit that moved in that turn.
4. Update `doc/architecture-v1.md`, Limits of the Whole-Turn Comparison: "Nothing checks how such a fight ends" is no longer true.

### Tests

The changed tests, all passing.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 8: AI in a Battle

Every phase here compares with `ExportedBattleAi` and changes no strategic prompt. Each one ends by running `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedAi|FullyQualifiedName~ExportedTalk|FullyQualifiedName~ConsultationReplay"` too, which must stay green.

## Phase 22: The Commander's View of a Battle, and the Battle Tools

### Steps

Port:
- `tacticalBattle/buildTacticalAiPlanState.ts`, as a battle form of `CommanderView`: hexes are the footprint cells, units are sub-units, fog is off, and cargo is placed on its carrier.
- The tool filter (`filterToolNamesForTacticalBattle`: no `memory`, `orders` or `production` groups, and no `assess_hex`).
- The battle forms of the tools: `tools/tacticalPathfinding.ts` (`plan_route`, `check_distance`), `tools/tacticalMarchEstimate.ts`, `tools/tacticalAssessUnit.ts`, `get_map` with radius 0 to 8 and default 2, `estimate_combat` in a battle, and `rules`.
- The battle cell codes in tool arguments and answers.

Reference tests:
- `tools/tacticalAssessUnit.test.ts` (5)
- `tools/tacticalMarchEstimate.test.ts` (3)
- `tools/tacticalPathfinding.test.ts` (7)
- `tools/combatEstimationTactical.test.ts` (8)
- `tacticalBattle/buildTacticalAiPlanState.test.ts` (3)
- `openRouter/tacticalToolPromptText.test.ts` (4)
- `openRouter/openRouterToolGroups.test.ts` (4, the battle cases)

### Tests

The ported cases, and every tool call of `ExportedBattleAi` replayed on the state of its step, with an answer equal as text.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.CommanderTools|FullyQualifiedName~AgentWars.Core.Tests.Battles"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 23: The Battle Briefing

### Steps

Port:
- `openRouter/tacticalBriefingAssessments.ts`;
- `briefing/map/tacticalAsciiGridProjection.ts` (port the first-row indent that the strategic map renderer left out);
- the battle form of the map section (`buildTacticalOperationalMapSectionMarkdown`);
- Best Options for a battle (`collectAggregatedPossibleActionRows` with a battle, `bindBestOptionsOdds`);
- the battle forms of the unit status table, attention flags, armed units (`period: 'beat'`), Recent Beat Notes (`scope: 'tactical'`) and Active Callbacks;
- `openRouter/formatTacticalBriefing.ts`.

Add a battle flag where the reference passes one. Don't fork the builders.

Reference tests:
- `openRouter/tacticalBriefingAssessments.test.ts` (5)
- `openRouter/possibleUnitActionsTacticalInfraApproach.test.ts` (6)
- the battle cases of `briefing/map/briefingMapSection.test.ts`, `openRouter/possibleUnitActions.test.ts` and `recentTurnNotesSection.test.ts` that G3.5 left out

### Tests

The ported cases, and the briefing of every consultation of `ExportedBattleAi`, equal as text.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Briefings"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 24: The Battle System Prompt and the Answer Format

### Steps

Port the battle forms:
- the rules text (`buildRulesSections` and the tactical substitutions; the left-out tests in `GameRuleTextTests` say which);
- `openRouter/promptSpec/coachingTextTactical.ts`;
- `buildContextCoaching`, `buildOrdersGuidanceSection`, the coordinate preamble (`buildTacticalLatLngPreamble`) and the battle goal (`buildTacticalBattleGoalClause`);
- the beats-left paragraph (`formatAiOnlyBeatsLeftPrompt`);
- the role line;
- the envelope (`envelopeFieldsForGates`, `legalOrderActionsForMode('tactical')`, `exitBattle` only in an AI-only battle);
- the answer schema;
- the opening, final and repair requests;
- the battle forms of the hold fire and propaganda paragraphs (`'beat'`) and the side message rule block (`battleTruce`, `battleAgreements`).

The forbidden strings of `TACTICAL_AI_PROMPT_STRATEGIC_SECTION_MARKERS` must never appear.

Reference tests:
- `openRouter/tacticalPromptSectionParity.test.ts` (17)
- `openRouter/tacticalPromptProjection.test.ts` (2, the marker guard)
- the battle cases of `openRouter/promptSpec/coachingText.test.ts` (22), `openRouter/promptSpec/envelopeContract.test.ts` (16), `openRouter/promptSpec/variantConformance.test.ts` (12), `openRouter/promptSpec/consultationContract.test.ts` (10), `openRouter/consultPromptParts.test.ts` (8), `openRouter/promptSpec/sectionHeadings.test.ts` (4), `openRouter/promptContracts.test.ts`, `openRouter/promptSpec/envelopeJsonSchema.test.ts` and `openRouter/promptSpec/envelopeJsonSchemaFieldGates.test.ts`

### Tests

The ported cases. The system prompt and the first request of every consultation of `ExportedBattleAi`, equal as text. `doc/ai-commander-prompts/` gets the reference's `example-tactical-prompt.md` system message as a test fixture, compared with the port's output for the same input if the export holds that case. Otherwise skip that comparison and say so.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Prompts|FullyQualifiedName~AgentWars.Core.Tests.Consultations"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 25: Reading and Applying a Battle Reply

### Steps

1. Replace the throw in `ReplyOrders.Build` with a call to a new type, `BattleReplyOrders`. Port the battle branch of `applyParsedRequestOrders`:
   - moves through `tacticalComputeMovementOrderOutcomeForPlayer` with "held on its firing cell" and "clamped … to first leg";
   - ranged checked after moves;
   - strikes, ferries and embarks with "cannot strike and ferry";
   - drops with `tacticalAirDropRefusal`;
   - missiles dropped;
   - `assign_order` and `cancel_order` dropped with their reasons;
   - callbacks filtered to the battle roster;
   - `holdAutomaticFireAgainst` applied.
2. In battle, the reply ignores `operations`, `campaignTarget`, `posture` and `agreementDecisions`, and writes no memory, standing order or campaign.
3. Port `openRouter/tacticalDraftStore.ts` as the battle plans of the seats in `MatchState.Battle`. A plan is per seat and per battle, never static. Add `tacticalDraftAlreadyDecided`.
4. Store propaganda with the battle id and beat (`CommanderPropagandaTable`, tactical scope).

Reference tests:
- `openRouter/applyParsedOpponentCallbacks.test.ts` (3)
- `openRouter/holdAutomaticFireAgainstConsult.test.ts` (5)
- `openRouter/tacticalDraftStore.test.ts` (1)
- the battle cases of `sideAgreements/sideAgreementDecisionApply.test.ts` (3) and `openRouter/afterResolutionPropaganda.test.ts` (3)

### Tests

The ported cases. Every reply of `ExportedBattleAi` read and applied on its step's state, with the stored plan, the drop reasons, callbacks, spared owners, propaganda and exit equal.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Replies"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 26: When a Battle Commander Is Consulted

### Steps

Port:
- `afterTacticalBeatResolution` (`openRouter/afterResolution.ts`) with its skips in order;
- `evaluateTacticalMandatoryOverrides`;
- `computePostResolutionConsultTriggers` for beats;
- `openRouter/tacticalBeatConsultParticipants.ts`;
- the restore of the callback stash at the end (`restoreOpponentCallbackSubscriptionsAfterTacticalBattle`, `clearTacticalLookingOpponentCallbackSubscriptions`).

The entry gives, for a battle and a beat result, the seats to consult in the reference's order: lead first, then opposing, or only the AI opposing party.

Reference tests:
- `openRouter/afterResolutionTacticalBeat.test.ts` (10)
- `openRouter/consultationPolicyTacticalRangedAirActivity.test.ts` (3)
- `openRouter/requestOrdersSeats.test.ts` (8, the battle cases)
- the battle cases of `callbackEvaluation.test.ts` and `openRouter/afterResolutionConsultationGates.test.ts`

### Tests

The ported cases, and the consult decisions of every beat of `ExportedBattleAi`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Consultations|FullyQualifiedName~AgentWars.Core.Tests.Commanders"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 27: Talk, Truce and Messages in a Battle

### Steps

Port:
- `openRouter/talk/battleTalkGate.ts`, `openRouter/talk/battleOpponentSeat.ts` and `openRouter/talk/battleTruceText.ts`;
- the battle forms of `TalkPromptReader` (recipient only the battle opponent, `no_recipients` against Neutral, a departed side or a human, and no Standings section), `readPropagandaSectionText({battle})`, the orders Messages section (`inBattle`) and `readHoldAutomaticFireAgainstText({battle})`, where an opponent with attack shots counted last beat is flagged.

Keep the code's behavior in a human battle, where the AI talks to nobody, and correct `doc/commander-messages.md`.

A human's drafts are delivered when the sender's next commitment resolves: the strategic turn, or a beat of a battle the sender fights. They then carry the tactical scope, the battle id and the beat (`side_messages`), as the reference sends staged drafts at a beat commit.

Reference tests:
- `openRouter/talk/battleTruceText.test.ts` (7)
- `openRouter/talk/battleTalkGate.test.ts` (1)
- the battle cases of `openRouter/talk/ordersMessagesBlock.test.ts` (19), `openRouter/talk/ordersSideSections.test.ts` (3), `openRouter/talk/propagandaSection.test.ts` (8), `openRouter/talk/talkPromptInput.test.ts` (5) and `openRouter/afterResolutionTalk.test.ts` (3)
- the battle cases G3.6 left out in `TalkPromptTests`, `TalkTextTests`, `OrdersMessagesSectionTests`, `BroadcastsRulesTests` and `DiplomacyRuleTextTests`

### Tests

The ported cases. Every talk of `ExportedBattleAi`: the prompt, the request, the reply and what it stored.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Talk|FullyQualifiedName~AgentWars.Core.Tests.Briefings|FullyQualifiedName~AgentWars.Core.Tests.Prompts"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 28: The Battle Consultation Loop

### Steps

1. Give `Consultation` a battle form, with `ReplyGates(..., Tactical: true)`, the battle prompt, the battle tools and `usePrecomputation` off. Give `ModelCommander` `PlanBeatAsync(map, state, seat)` and the battle form of `TalkAsync`.
2. Port `startTacticalPlanning` and the per-beat consult of `consultSeatsThroughPool`:
   - one talk round for the battle's seats;
   - every talk call settles before any orders call;
   - both consults start together, lead first, and the loop waits for both;
   - a seat whose plan is already decided is skipped.
3. `ScriptedCommander.PlanBeat` returns an empty plan. Its units fire through the sweep and it never sets exit (the user's choice).
4. Replay every consultation and talk of `ExportedBattleAi` with the scripted answers of the export, as `ConsultationReplayTests` does. The requests and the stored state must be equal.
5. **Local check of the recorded prompts.** Add `RecordedBattlePromptTests`, skipped unless `AGENT_WARS_RECORDING_FOG_OFF` or `AGENT_WARS_RECORDING_FOG_ON` names a copy, like `WholeRecordingTests`. For each battle consultation in the copy (`consultation_exchange` of a tactical step), it rebuilds the system and situation messages from the recorded input and compares them. It prints only the match, turn, battle, beat, seat and the offset of the first difference, never the text or the path. Run it with the copies from phase 3 (copy them again from the folder the user named if the scratch copies are gone, asking again if it is unknown), and report its result. It is never part of the pull request checks, because the copies are private.

### Tests

The replay tests. `ScriptedCommanderTests` covers the empty battle plan.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Consultations|FullyQualifiedName~AgentWars.Core.Tests.Commanders|FullyQualifiedName~ConsultationReplay"
$env:AGENT_WARS_RECORDING_FOG_OFF = "$SCRATCH/copies/fog-off.agentwars"
$env:AGENT_WARS_RECORDING_FOG_ON = "$SCRATCH/copies/fog-on.agentwars"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedBattlePromptTests"
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 9: Host and Protocol

**Order of this part: 29, 30, 31, 34, 32, 33, 35.** Phase 34 comes before 32 and 33 because a human party, a watcher and the scripted client can learn that a battle started, which seat fights and which waits, and when a beat is due, only from the battle view and the seat list that phase 34 sends. Phases 29 and 30 test the runner by calling its own methods (choose a hex, commit a beat, exit, start from a hex) and never through a request; phases 31, 32 and 33 add the requests that call those methods, and phase 34 tests its views and its watchers with a battle between scripted seats that needs no request.

The host keeps its shape: `HostSession` reads events and calls helpers, and `HostedMatch` is the only class that changes the state. New behavior goes into new types under `AgentWars.Host/Sessions/Battles/`, and the three long files get only calls.

The protocol additions:

| Direction | Kind | Record | When |
|---|---|---|---|
| Client to host | `battleChoice` | `BattleChoiceRequest(TurnNumber, HexCell? Fight)`. Null is Ignore | Answer to an offer, from the offered human or, for an AI-only offer, from a local observer |
| Client to host | `startBattle` | `StartBattleRequest(TurnNumber, HexCell Hex)` | Planning entry |
| Client to host | `beatReady` | `BeatReadyRequest(BattleId, int Beat, BeatOrders Orders)` | A human party commits a beat. An observer of an AI-only battle sends it with empty orders, as its Ready for that beat |
| Client to host | `beatUnready` | `BeatUnreadyRequest(BattleId, int Beat)` | Takes it back before the beat resolves |
| Client to host | `battleCargoSlot` | `BattleCargoSlotRequest(BattleId, int Beat, SubUnitId Carrier, int Slot, SubUnitId? Unit)` | A slot edit in a battle |
| Client to host | `exitBattle` | `ExitBattleRequest(BattleId)` | A human party leaves, or a local observer ends an AI-only battle |
| Client to host | `offerBattles` | `OfferBattlesRequest(bool Offer)` | The seat's "Offer tactical battles" |
| Host to client | `battleOffer` | `BattleOfferUpdate(TurnNumber, offered hexes with the other side's name and unit summary, the hexes resolved on the map)` | One human at a time, in seat order |
| Host to client | `battleView` | `BattleViewUpdate(BattleView)` | A party or a watcher who sees the hex: at the start and after each beat |
| Host to client | `beatPlayed` | `BeatPlayedUpdate(BeatPlayback)` | After each beat, to a party and a watcher who sees the hex |
| Host to client | `battleNotice` | `BattleNoticeUpdate(bool Running, the party seats, continent names)` | A watcher who doesn't see the hex |
| Host to client | `battleEnded` | `BattleEndedUpdate(BattleId, end reason, destroyed parents of this seat's view)` | Parties and watchers who see the hex |

`RejectionReason` gains `BattleInProgress` (phase 29, because the existing strategic requests are refused with it while a battle runs), `NoBattleOffer` and `StaleBeat` (phase 31), and `NotBattleParty` (phase 33). `SeatPhase` gains `InBattle` and `Waiting`, so every client sees who fights and who waits: the sides are public, by the user's choice. A new message, and a new value of `SeatPhase` or `RejectionReason`, reaches only a client of a match with battles on, so the client of the preview never gets one. The Godot client plays in process, where `UpdatePairing` drops a message it doesn't know. Over a socket an unknown kind closes the connection, so no host may send one to a match with battles off, and phase 35 tests that.

## Phase 29: The Battle Runner in the Host

### Steps

0. **Make room first, with no change of behavior.** `HostSession.cs` (601 lines) and `HostedMatch.cs` (591) can't take the new requests, events and the pause. Move the request switch of `HostSession.HandleRequest` into a new `SessionRequests` type, and the body of `HostSession.ResolveTurn` and the readiness checks (`CanResolve`, `ObserversAllow`) into a new `TurnCycle` type. Move the turn resolution of `HostedMatch.Resolve` into a new type that `HostedMatch` calls. Add the rejection reason `BattleInProgress` here, with the refusals of step 4. Run every existing Host test after the move and before any battle code: `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"`. Both files must end under 600 lines after the whole part, and every later phase adds battle behavior to the new types, never to these two files.
1. Add `HostedMatch.Battles`, a `BattleRunner` that owns the paused turn, the queue of battles to fight this turn, the active battle and each party's beat plan. `HostedMatch.Resolve` calls `StrategicTurn.ResolveToMelee`, asks `BattleOffers.For`, and then does one of two things:
   - With no offer, it finishes at once, as today.
   - With offers, it keeps the paused turn and returns "waiting for choices".
2. Choices are made one human at a time, in seat order. A chosen hex goes to the queue. A hex chosen earlier drops out of later offers. When the last human has answered, or the AI-only choice is made, `StrategicTurn.Finish` runs with the queued hexes. Then the first battle starts (`BattleSession.Start`) in the next turn's planning, then the next, one after another. The strategic consultations of the new turn start only when the last battle has ended (see the table in **What Can Happen at the Same Time**).
3. Human against human. With `Every`, a hex chosen by a human that holds another human seat starts a battle with the lead shape: lead and opposing by seat order. Both are human parties, nobody is swept, each commits beat orders, and either exit ends it. It can't be compared with the reference. Test it with the port's own tests.
4. While a battle is active or offers are open, every strategic edit, Ready and Unready is refused with `BattleInProgress`. Option and rule changes and message staging stay allowed. A human who was Ready before the battle stays Ready with the same orders, and may take Ready back once no battle runs.
5. **When a battle started during planning ends**, the runner withdraws the commitment of every AI seat that is still playing and starts its planning again on the new state: a scripted seat commits at once, and a model-led seat gets a new consultation through `AiConsultations` (one call). A consultation still in flight when the battle starts is cancelled. At resolution, the turn drops the orders of units that no longer exist, with no message and no refusal: check that the strategic merge already does this, and add it in a new type if it doesn't.
6. **The observer of an all-AI match.** The AI-only offer and each AI-only beat wait for the observer by the rule that gates turns, now in `TurnCycle`: with no observer attached and none awaited (the console), they go on at once. A local observer answers the offer with `battleChoice` (the chosen hex or Ignore), readies each beat with `beatReady`, and may end the battle with `exitBattle`, which ends it with the two-party voluntary exit. "Start the next turn when every commander is ready" lets the offer be fought and the beats run with no request, as the reference's auto-advance does.
7. The session resolves a beat when every party is ready and the observer rule allows it: a human with `beatReady`, a model-led AI when its consult has settled, a scripted AI at once, and Neutral never waits. Then `BattleBeat.Resolve`, the playbacks, the views and the consults of the next beat. An ended battle calls `BattleSession.End` and the next one starts.
8. The match file is written when a battle starts, after each beat and when it ends.

### Tests

`AgentWars.Host.Tests/Sessions/Battles/BattleRunnerTests.cs`, in process. No request of the battle protocol exists yet, so these tests call the runner's own methods (answer an offer, commit a beat, exit, start from a hex, observer's Ready) on a `HostedMatch`; only the refusals of edits, Ready and Unready go through the existing strategic requests:
- an AI-only battle between two scripted seats in an observed match ends by quiet beats or the limit, and the turn goes on;
- a human battle against a scripted AI where the scripted client fights two beats and exits;
- two humans with `Every` fight each other, and one exits;
- a human battle against Neutral;
- two battles in one turn for two humans, in seat order;
- a human with two offered hexes may answer with one only, and gets no second battle;
- with `Every`, a human whose hex was chosen by another human fights that battle and so gets no further offer;
- a hex claimed by the first human doesn't reach the second;
- edits, Ready and Unready refused while a battle runs, and a human who was Ready before it still Ready after it, with Unready accepted then;
- a battle started during planning that destroys a unit: every AI seat plans again after it, and a human's Ready orders for the lost unit are dropped at resolution with no refusal;
- an observed all-AI match: the offer waits for the observer, Ignore resolves the hex with strategic dice, each beat waits for the observer's Ready, the auto option runs them with no request, and the observer's exit ends the battle with the two-party mapping;
- a console match with no observer runs an AI-only battle on its own;
- battles off gives exactly the old turns: replay `PlayedMatchResolvesTheSameFromItsCopy` and an existing hosted test with the same seed, and compare the states.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 30: Model-Led Battle Commanders in the Host

### Steps

1. Add `BattleConsultations` beside `AiConsultations`. It starts the consults of a beat through the `CommanderPool` with the pool's deadline, and posts `ConsultationSettled` with the battle id and beat. A plan for an old beat is dropped. `AiConsultations` gets only a call.
2. A failed or timed-out consult gives an empty plan, and the sweep still fires.
3. The talk round of a battle uses `TalkRounds` with the battle's seats.

### Tests

With a scripted model server on this machine, as the G3.6 host tests do:
- an AI-only battle of two model-led seats whose talks and orders are scripted;
- a human battle against a model-led seat;
- a consult that fails;
- a consult that times out (wait for the condition, not a duration);
- a stop during a battle that ends the match cleanly.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 31: Offers and Choices Over the Protocol

### Steps

1. Add the protocol records of the table above for offers: `battleChoice`, `offerBattles`, `battleOffer`, and the rejections. Register the kinds in `MessageCodec`, and map them in `UpdatePairing` to new `ClientUpdate`s.
2. A new `BattleRequests`, called from the `SessionRequests` of phase 29, checks each request: the seat, the turn, that an offer is open for this seat (or, for an AI-only offer, that the client is a local observer), and that the hex is in it, with the refusal texts of `gameActions/meleeInterceptStrategicResolve.ts`.
3. `ScriptedPlayer` answers an offer with Ignore by default. A test option makes it choose its first offered hex.

### Tests

Offers and choices over both transports, in process and over a socket (not `TwoProcess`): a refused choice of each kind, a stale turn, a seat that does not offer, a dropped human whose offer counts as Ignore, and an observer's Fight and Ignore of an AI-only offer.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles|FullyQualifiedName~Protocol&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 32: Starting a Battle During Planning

### Steps

Port the planning entry (`startTacticalBattleForEnclosingHex` from the map's marker):
- a human party may start a battle on an explored contested hex that holds its seat and exactly one other owner, as the battle option allows: with `WithHumans` `Off` it is refused with `NoBattleOffer`, with `HumanAgainstAi` the other owner must be an AI seat or Neutral, and with `Every` it may be another human seat (the reference allows the entry always, and the user's default of battles off is why this differs);
- `startBattle` is refused when the seat is Ready, when a battle is active, or when placement fails, with the reference's texts (`tacticalBattle/tacticalBattleSession.ts`, `src/shared/tacticalStateAssertions.ts`);
- it is refused with `NoBattleOffer` when the seat is in `FoughtThisTurn`: one battle per human per turn counts a battle taken from an offer and a battle started here, by the user's choice. So a human who exits a battle can't fight that hex again this turn, where the reference would let it;
- when the battle ends, the AI seats plan again as phase 29 says.

While it runs, other humans wait, and AI consultations of the turn wait until it ends, then start again with the new state. Read how the reference restarts the background request after a battle (`startBackgroundRequestIfAllowed`), and do the same.

Reference tests: `tacticalEntrySelectionChromeContract.test.ts` and `tacticalPrefetchRestartContract.test.ts` are about the renderer. Port only a case that is about which hexes may be entered or when a consult restarts, and skip the rest with that reason.

### Tests

Planning entry over both transports. A consultation in flight when a battle starts is cancelled, and runs again after the battle on the new state, with a scripted model server. A model-led seat that had already committed plans again after the battle. A watcher waits. A second `startBattle` by the same human in the same turn is refused, after an offered battle and after a planning battle, and is accepted again in the next turn.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 33: Beats, Slot Edits and Exit Over the Protocol

### Steps

1. Add `beatReady`, `beatUnready`, `battleCargoSlot` and `exitBattle`, with their checks. Port the payload checks of `ipc/tacticalCommitIpcHandler.ts` and the reference test `ipcPayloadGuardsTacticalCommit.test.ts` (count its cases and port them) for `beatReady`, and the order of `main.ts`'s `endTacticalBattle` for `exitBattle`: stop the battle's model work, then end it with the two-party mapping when the battle has a lead party, else with the human bailout.
2. Check a human's beat orders as the reference's commit does (phase 17's validation). A bad row refuses the whole `beatReady` with `InvalidOrders` and its reason, as a strategic Ready does.
3. A human party's exit ends the battle with the voluntary exit mapping. In a human against human battle either party may exit. A local observer's exit of an AI-only battle ends it with the two-party mapping.
4. `ScriptedPlayer`, when it is a party, commits an empty beat and exits after its third beat, so a scripted human battle always ends.

### Tests

Over both transports:
- a two-beat human battle against a scripted AI with every order kind;
- a refused row;
- `beatUnready`;
- a slot edit;
- exit by each party of a human against human battle;
- a party that drops and reclaims its seat mid-battle;
- an observer who readies two AI-only beats and then exits.

Add one `TwoProcess` test of a human battle across two processes. It runs in the full suites, not in this phase.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 34: Views, Playback and Watchers

### Steps

1. Add `BattleView` to `AgentWars.Core/Views`: the area, the cells with their terrain, roads, railways, features and codes, every sub-unit, the beat, the parties and the activity.
2. Add `BattleViews.For(map, state, viewer)`, which gives a view, a notice, or nothing as **What Each Viewer Gets** says, and the same for each beat's playback. A strategic `MatchView` gains `ActiveBattle`, a summary with the party seats for everyone and the hex only if the seat sees it. The `SeatStatus` of the host's seat list gains the `InBattle` and `Waiting` phases, sent to every client: the sides are public.
3. `SessionBroadcast` sends battle views, beat playbacks, notices and ends by that rule. An observer of every side gets everything. The continent names come from the existing `UnseenBattles`, which ports `src/shared/unknownBattleContinentNames.ts`. Check the port against it for a single hex.

### Tests

- A watcher who sees the hex gets the same view and playback as a party.
- A watcher who doesn't gets only the notice, with the party seats and continent names, and changing every other hidden fact of the battle (hex within the same continents, units, beats, result) changes nothing it receives (the method of `ManySidesDiplomacyTests`).
- The same over a socket: a watcher who sees the hex and one who doesn't, through `MessageCodec`, get exactly the in-process updates. This is the user's "both transports" for watchers. The battle is one between scripted seats in an observed match, started by the runner, so that no battle request is needed.
- With fog off, every watcher sees it.
- Three, five and six seats.
- An observer of every side.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Views"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Battles|FullyQualifiedName~Broadcast&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 35: Console Options, and the Client Unchanged

### Steps

1. Add the console options in a new `BattleOptions` beside `DiplomacyOptions`, and list them in `UsageText`. A bad value, or any of them with `join`, exits with 2 and the usage line. The options:
   - `--ai-only-battles none|balanced|unbalanced|random`, default `none`;
   - `--beat-limit 20|30|40|50|100|unlimited`, default 30;
   - `--battles off|human-vs-ai|every`, default `off`.
2. `ChangeOptionsRequest` carries the three battle options too, as members that default to null so a request without them is read as before, for the host seat only, as the reference's `gameDb/matchOptionsWrite.ts` lets the Game Options dialog change AI-only battles and the beat limit during a match. A change counts from the next offer, and the beat limit from the next beat. The client never sends them until the battle screens exist.
3. The host logs the three options at the start, and after each battle the battle id, the hex, the beats and the end reason, never a unit list.
4. The client: `LobbyOptions.ToMatchSettings`, `MatchOpening.DefaultSettings` and `MapBusyLoad` keep `BattleSettings.Off` by default and send no battle request. The Godot client needs no change. Prove it:
   - build `AgentWars.Godot`;
   - run `python tools/check_scene.py`;
   - add a presentation test that the settings the lobby builds have battles off.
5. Update `AGENTS.md`, Playing a Match, with the three options and a sample command:

   ```powershell
   dotnet run --project AgentWars.Host -- local --seats ai,ai,ai --map western_europe --ai-only-battles balanced --matches $SCRATCH/m
   ```

### Tests

`RunnerOptionsTests` for each option and each bad value. A change of each battle option by the host seat, and its refusal from another seat. **Battles off sends nothing new:** a hosted match with battles off, contested hexes and two human clients over a socket, where every message that the host sends is decoded with the `MessageCodec` of before this milestone's kinds (a test codec that knows only the old kinds) and no `SeatPhase` or `RejectionReason` value added here appears. A local run in process with `--ai-only-battles balanced` on three scripted AI seats finishes 10 turns with at least one battle. Pick a seed that gives one, and write the seed in the test.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~RunnerOptions|FullyQualifiedName~Battles&Category!=TwoProcess"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Lobby"
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
dotnet test AgentWars.Guardrails.Tests
```

---

# Part 10: Documents and Trial

## Phase 36: Documents, and the Short Trial

### Steps

1. Check rule 8: no battle case is left out in a test comment without a reason that names G5 or another later milestone.
2. Write `doc/ai-commander-prompts/tactical-prompt.md` from the reference's copy, in C# names. Remove "Battle prompts come with G3.7" from the prompt documents and the index.
3. Update these documents, each only where battles change it:
   - `doc/combat-rules-v4.md`: What Is Not Ported Yet, Seats (§10, §12.1, §12.3, §12.6, §12.8 and §12.9 rows), the reference bugs found, and the deviations: no clock in the battle id (`tb-{hex}-{turn}-{n}`), one battle per human per turn counting planning entries (the reference lets a human fight a hex again after an exit), human against human battles, the sides of a battle shown to every player, AI seats planning again after a planning battle, watchers, and the defaults until G5.
   - `doc/multiplayer-v1.md`: Tactical Battles as built, and its status line.
   - `doc/hybrid-ai.md`: battles, and the old note that a stored plan gets no new aim "until battles".
   - `doc/ai-tools.md`: the battle tools.
   - `doc/commander-messages.md`: battle talk and the corrected sentence about a human battle.
   - `doc/architecture-v1.md`: the battle in the state, the runner, the protocol rows and the status line.
   - `doc/ux/new-game-dialog.md` and `doc/ux/settings.md`: the battle options stay disabled until G5, and no longer "until the tactical battles exist".
   - `doc/README.md`: index statuses and Growing the Suite.
   - `doc/devleopment-plan-godot-v2.md`: an Outcome of G3.7 section, the table row, and the status line of step 1.
   - `README.md` and `AGENTS.md`: the status sentences that say battles are not ported.
   - `reference/README.md`.
4. **The trial with a real model.** It needs the user's key. Check only whether `AGENT_WARS_OPENROUTER_KEY` is set, never its value. If it isn't, finish steps 1 to 3 and the checks, and report the trial under HANDOFF as not run, asking the user to set the variable with a low limit; do not stop in the middle of the phase. Never read it in any other way, log it or write it anywhere. Then run one short regional match with no human and AI-only battles on:

   ```powershell
   dotnet run --project AgentWars.Host -- local --seats ai,ai,ai --map western_europe --turns 6 --ai-models google/gemini-3.5-flash-lite --ai-only-battles balanced --beat-limit 20 --matches $SCRATCH/trial
   ```

   Report the number of battles, their beats and end reasons, the consultations, failures and repairs, the refused rows, the tokens and the cost. Check that no key is in the log or the match file. If no battle happened, run once more with another seed, and no more.

### Tests

None new.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
grep -rn -i "battle" AgentWars.Core.Tests --include=*.cs | grep -i -E "not ported|left out|later"
```

---

# Appendix A: The Fields of an Exported Battle

The exporter and the extractor write a battle state with these fields, in this order, and the port's readers read them. Field names are the reference's:

- `battleId`, `enclosingStrategicH3Index`, `strategicTurnNumber`, `tacticalTurnNumber`.
- `leadPartyId` (or null), `opposingPartyId`, `quietBeatStreak` (or null), `lastBeatActivity` (or null), `aiOnlyEndReason` (or null).
- `tacticalChildH3Indexes`, `coreChildH3Indexes`.
- `tacticalFortificationOwnerByH3` as sorted `[cell, owner]` pairs.
- `weather`, `weatherBonusLevel`, `terrainBonusEnabled`, `techBonusLevel`.
- `strategicHexTerrain`, `strategicHexTerrainKind`, `tacticalTerrainKindByH3` as sorted pairs.
- The flags of each cell, `tacticalIsSeaportByH3`, `tacticalIsAirportByH3`, `tacticalIsUrbanByH3` and `tacticalIsRubbleByH3`, each as a sorted list of the cells that are true.
- `tacticalCountryNameByH3` as sorted pairs.
- `tacticalRoadSidesByH3` and `tacticalRailSidesByH3` as sorted `[cell, sides]`, with sides as a string of `0` and `1`.
- `initialPlacedSubUnitCountByParentId` as sorted pairs.
- `subUnits` as `[id, parentUnitId, player, unitType, h3Index, embarkedOnSubUnitId or null, isMercenary]`, in the snapshot's order. Leave out `displayName`, `origin`, `weatherTags` and `techLevel`, which the port derives from the parent.
