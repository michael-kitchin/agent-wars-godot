# Execution Plan: The Hybrid AI

## Goal

Build Milestone G3.5 of `doc/devleopment-plan-godot-v2.md`. When it's done:

- A model can lead an AI seat through OpenRouter. The host writes its briefing, runs its tools, reads its reply and turns that into legal orders, as the reference does at `v3.10.3` with messages switched off.
- The engine keeps each commander's memory between turns: notes, campaign, posture, operations, callbacks and the sides it spares.
- Prompts, tool answers, orders and whole turns are compared exactly with 140 consultations exported from the running reference.
- The console host takes a model for each AI seat, and a key from the environment. A match with no model named still plays with the scripted commanders. A match of humans only never calls a model.

This is a large port, so it has 34 small phases in five parts. Each phase builds and passes with the ones before it.

| Part | Phases | Result | State at the handover |
|---|---|---|---|
| 1. Golden data and memory | 1 to 6 | Exported and recorded data, the commander's memory and its storage, loss notes | The exported turns replay, and memory survives a save file |
| 2. Prompt text and tools | 7 to 13 | The system prompt and all 13 tools | Every system prompt, tool list and tool answer matches |
| 3. Campaigns and operations | 14 to 19 | Campaigns, postures, operations, automatic attacks, complete order sets | Every exported turn ends whole in the reference's state, and the 63 recorded cargo differences are gone |
| 4. The briefing | 20 to 26 | Every section of the situation text | Every prompt matches exactly |
| 5. Replies, consultation and host | 27 to 34 | Reading and applying replies, the consultation loop, the host, the documents | A model-led match runs against a local scripted server |

Take as many phases as you can finish, in order, and stop only at the end of a phase. The ends of the parts are the best places to stop. **Before you start, run the Verify section of the last finished phase.** The next agent has only this file, the code, the decisions log and your report, so your report must say what is finished and what surprised you.

### Choices the User Made

These are settled. Don't reopen them.

| Subject | Choice |
|---|---|
| Size | One plan, one branch, one pull request |
| Broadcasts | The `propaganda` reply field, its storage, and the `Broadcasts` and `Side Records` sections are ported now |
| Host options | Model, reasoning effort, provider order and doctrine for each AI seat, on the console. The key comes only from an environment variable. No model named means a scripted commander |
| When to consult | Both modes. Event-driven is the default, and an option consults every turn |
| Recorded matches | You may read their prompts and replies from copies on this machine, and never commit them. Only operation facts (units, ships, hexes, turns) join the committed extracts |
| Real model calls | **None while building.** Not one, not even to test a key |
| Documents | Port `hybrid-ai.md`, `ai-tools.md` and the strategic prompt documents, rewritten for C#. Leave the battle and message documents, and drop the two maps of the TypeScript source |
| Loaded mercenary ships | Only an AI commander is refused, as in the reference. List it as a known difference |
| Two orders of one kind for a unit | An AI's last one counts, boardings included |
| Battles | Off until G3.7. The prompts keep the reference's wording about them |
| Playable-map branch | It owns `HexCodes.cs` and `HexCodesTests.cs`, which are copied exactly. It also shows consultations in the client. Keep changes to shared files small |

### Out of Scope

| Left out | Where it belongs |
|---|---|
| Messages, the talk round, stances, agreements, pact partners, and the prompt text that shows only when messages are on | G3.6 |
| Battle prompts and replies, beat consultations, battle variants of the tools | G3.7 |
| Loading a save, `ai_pending_orders`, match records, statistics tables, the consult exchange log | G3.8 |
| Showing consultations, commander settings screens, stored keys, the model picker | G4 |
| The stand-in commander for a dropped human | G6 |

The reference mixes these into files you port. Leave those branches out, and say so in the orienting comment. Don't port a dead branch, such as a `tacticalBattle` case.

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment (Purpose, When to use, Expected outcome, Exceptions) on every type and member except an `override`, including private fields, enum members, constructors and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. The C# in this plan leaves out comments, `using` lines and log lines to save space.
2. Run everything from the repository root, in phase order. Commit only if your run's instructions permit it: one commit per phase, after its **Verify** section passes, staging files by name and never with `git add -A` or `git commit -a`. Rule 11 of `.cursor/rules/` forbids commits unless the run says otherwise. When it doesn't, leave every change uncommitted, finish only whole phases, and name the finished phases and the files they touched in your report, because the next agent starts from your working tree.
3. Never put labels from this plan (phase or part numbers, table rows) in commit messages, the pull request, code, tests, comments, `doc/` or the decisions log. Milestone names such as G3.5 are allowed only in `doc/`, `README.md` and `AGENTS.md`, never in code or comments. Where this plan says a comment should name a later milestone, write what is missing instead, such as "until agreements are ported".
4. **Port, don't redesign.** Each phase names the reference files. Open each one at the tag before you write its code: `git -C ../agent-wars-public show v3.10.3:<path>`. The clone is read-only and its working tree is newer. Unless a path starts with `src/`, it is under `src/main/`. Read each file's imports too, because a helper in `src/shared/` that this plan doesn't name may be missing in the port. Search `AgentWars.Core` for an existing version first.
5. **Never change a golden value, an expected value of a reference test, or a count to make a test pass, and never skip a case.** A difference you can't explain is a bug in the port. If you can't find it, stop and report it. The only exceptions are the ones this plan names.
6. Copy a bug you find in the reference, and add it to **Reference Bugs Kept Until the End of the Port** in `doc/combat-rules-v4.md` in the same phase.
7. Each phase names reference tests. Port their cases with the same meaning. "The tests beside them" means every `<file>.test.ts` next to a file the phase ports. Skip only cases whose code is out of scope or that check TypeScript source text, and name each one in your report with the number of cases you ported.
8. **Text must be exact.** Prompts, headings, tool names, JSON field names, action strings, database names and `game_config` keys are frozen. Copy a long text with a script, not by hand, then compare.
9. **JavaScript differs from C# in ways that change text and order.** Read **Traps** below, and use the helpers of Phase 5.
10. **Every seat is a peer.** Never assume one human seat, a number of sides, or that a match has an AI seat.
11. **Nothing that a seat may not know reaches its prompt**, except what the lift planner reads (see **Facts Checked While Planning**). Read other seats through `CommanderView` (Phase 5), never straight from `MatchState.Units`.
12. `AgentWars.Core` never references Godot. Only `AgentWars.Core/Geometry` uses the H3 library.
13. A consultation never draws a game random number. If a draw count changes, you have a bug.
14. **Keys and prompts are private.** Never write a key to a log, an exception, a view, a save file or a protocol message. Log the sizes of prompts and replies, never their text. Test keys are made up and clearly fake, and appear only in test code.
15. Log as rule 2 of `.cursor/rules/` says: `GameLog.Debug` at the start of a public method that does work, `GameLog.Trace` in one that only reads, and never once per hex, unit or row.
16. Build with no warnings. Don't suppress one, and don't use the null-forgiving `!`. Keep files at 600 lines or fewer and methods at six parameters or fewer. Split a longer reference file along its own functions, and group long parameter lists in an immutable record. `HostSession.cs` is close to the limit, so put new behavior in other types that it calls.
17. Keep temporary files in a new folder of your own in your scratchpad, never in the repository. Below, `$SCRATCH` is that folder. Stop only programs you started, by their process ID.
18. Run only the tests that each phase names. A later stage runs the full suites. No test may depend on a short time limit, a fixed port, a fixed wait or the order of tests. Wait for a condition, with a limit of minutes that only a hang reaches. A filter that matches no test still ends without an error, so check that each run reports the tests you expect, and adjust the filter if you chose other names. **In every phase that adds or renames a C# type or file, also run `dotnet test AgentWars.Guardrails.Tests`**, which checks names, references and notices, even when the phase's **Verify** doesn't list it.
19. `feature/vG4.1-playable-map` is being built in a separate worktree of this repository. Only read it. When you touch a file that it also changes (`git diff --name-only origin/main...feature/vG4.1-playable-map`), add lines instead of moving them. Report any new overlap. It already changes `CombatLedger`, `StrategicTurn`, `TurnCombat`, `TurnMovement`, `HostSession`, `HostedMatch`, `MatchRunner` and `LocalMatch`, so keep your edits there few and small.
20. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase. The first phase adds the table `G3.5 The Hybrid AI`, in the layout of the one for G3.4. Name rows by what they build, and leave the hours blank.
21. If the code must differ from this plan, make the change, then log it as a decision.
22. When a phase makes a statement in `doc/`, `AGENTS.md`, `README.md` or `reference/README.md` wrong, correct it in the same phase. Keep edits to status paragraphs short, because the other branch edits them too.

### Traps

| JavaScript | What to do in C# |
|---|---|
| `a.localeCompare(b)` | Not ordinal order, and not the machine's culture. Use `ReferenceOrder.Comparer` (Phase 5) |
| `.sort()` with no comparer, `<` on text, `compareCodeUnits` | `StringComparer.Ordinal` |
| `.sort((a, b) => ...)` | Stable. Use LINQ's `OrderBy`, which is stable, and never `List.Sort`, which isn't |
| `Math.round(x)` | Rounds halves toward positive infinity. `Math.Round` doesn't. Use `ReferenceNumbers.Round` |
| `x.toFixed(n)` | `ToString("F" + n, InvariantCulture)`, but JavaScript writes negative zero as `0`. Use `ReferenceNumbers.Fixed` |
| `Map` and `Set` | Keep the order of insertion. Use a list, or a dictionary with a list of its keys. Never enumerate a `HashSet` or `Dictionary` into text or orders |
| `JSON.stringify` | Leaves out `undefined` fields, keeps `null`, writes `5` for `5.0`, and doesn't escape `é`, `'` or `<`. Use `ReferenceJson.Write` |
| Rows from SQLite | `units` come in the order of `MatchState.Units`. Other tables come in the order of their query, so read the query |
| Grid distance | The reference has a plain distance and one that falls back to a path. Check which one the code calls |
| The snapshot and the live tables | Tools read units and the map from the snapshot made when the consultation began. They read queues, memory, orders and hires live |

## Facts Checked While Planning

- **The exporter in Phase 1 was run three times** in a compiled copy of the reference at `v3.10.3` and gave the same files each time. It takes about four minutes, calls no model and needs no key or network.
- **What it holds:** four matches, 50 turns, 140 consultations, 255 model requests and 931 tool calls. The answers hold 713 moves, 151 ranged attacks, 78 air strikes, 70 ferries, 17 boardings, 7 missile launches and 5 air drops, with 21 too-long moves that became marches. 133 consultations succeed. Seven fail, because their model never answers with JSON. One side is knocked out.
- **The extractor in Phase 2 was run twice** on copies of both recorded matches, with the same result. All 48 units that go aboard after a recorded turn belong to a stored operation. `RecordedTurnTests` accepts those 48 differences today.
- **Both outputs were searched** for a key, a user name and a machine path. Nothing was found.
- **Battles don't show in the prompts while none is offered.** *AI-only battles* was tested: three turns of prompts were the same text for None, Balanced and All. *Offer tactical battles* was **not** run. It is a setting of the reference's window, and no file in `src/main` or `src/shared` reads it, so it should not be able to change a prompt. Phase 33 checks it.
- **The reference plans lifts with more than a seat can see.** `operations/operationTurnFlow.ts` and `openRouter/campaignSeaFlow.ts` read every unit on the map (`listUnitsForSnapshot`). Copy that, and list it with the kept reference bugs.
- **The port has no automatic attack sweep.** The reference gives idle AI units an attack in range each turn (`collectTempoRuleAttacks`). Phase 19 adds it for model-led seats.
- **No C# was built or run for this plan.** Its designs are untested, so trust the golden data over them.

### What Each Check Covers

| Rule | Exported | Only in ported or new tests |
|---|---|---|
| System prompts and situation texts | 140 of each | More than one human, five or six sides |
| Tool answers | 931 calls to all 13 tools, some with bad arguments | The rarest refusals. `assess_unit`, `assess_hex` and `estimate_combat` have only 11 to 15 calls each |
| Answer format (JSON schema) | 56 consultations with a model that supports it | |
| Models without tools | 27 consultations | |
| Replies | 140, with bad rows, final rounds and 7 failures | A budget that runs out, the wall clock limit, transport errors |
| Events that cause a consultation | 1,245 overrides and 15 subscriptions | **An evaluation that ends with no consultation**, and `deadman` |
| Orders of a seat that has no plan | The 7 failures | |
| Operations by air and sea, raids and campaign lifts | Muster, transit and assault, from the engine and from commanders | The return phase |
| Whole turns with AI memory | 50 | Several human seats |

---

# Part 1: Golden Data and Memory

## Phase 1: Consultations Exported From the Reference

### Steps

1. Create `reference/ai-rules/export-ai.cjs` with exactly the text in **Appendix A**. Copy it with a script.
2. Make a compiled copy of the reference at the tag in `$SCRATCH`, as `reference/README.md` describes. Set `TEMP` and `TMP` to a new folder in `$SCRATCH`, because the script makes temporary folders.
3. In the copy, run `node <repository>/reference/ai-rules/export-ai.cjs <output folder>` twice with Node 24, into two folders in `$SCRATCH`. The reference logs refused arguments on the error stream, which is expected. Both runs must exit with 0.
4. Compare both `manifest.json` files with each other and with this one, then copy one output into `reference/ai-rules/`:

```json
{
  "appVersion": "3.10.3",
  "files": {
    "europe": {
      "cases": 61,
      "sha256": "0625067f815f162f5921c0991f2faf04f3557264b5f6c915cfd8be18b7f4b703"
    },
    "world": {
      "cases": 61,
      "sha256": "67ba4120370b13184e4cec4e200a24285864e7fe608947f61272dffa272a8c61"
    },
    "islands": {
      "cases": 93,
      "sha256": "0932cc230c92def4f5ad9d9846051c876a09a693d76a0977d47edbd5ba86e00e"
    },
    "with-human": {
      "cases": 31,
      "sha256": "3b79298426babc5ef286ceeaa5dc99d07f2301f676c39fb88d2e5140083a8037"
    },
    "lines": {
      "cases": 13816,
      "sha256": "577487b61cceb8986f432c338022b59bc3d04f97fbe3fb66e2d055bc6b6fadbe"
    }
  }
}
```

   If yours agree with each other but not with this one, find the first step that differs and report it before you go on. A different Node version can cause it.

5. Link the files in `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj` with the `LinkBase` `ExportedAi`, like the `ExportedSealift` line.
6. Add `AgentWars.Core.Tests/Support/ExportedAi.cs`, which reads the files through `GoldenFile`:

```csharp
internal static class ExportedAi
{
    public static IReadOnlyList<string> MatchNames { get; } = ["europe", "world", "islands", "with-human"];
    public static ExportedAiMatch Match(string name);
}

internal sealed record ExportedAiMatch(string Name, JsonElement Setup, ImmutableArray<ExportedAiStep> Steps);

internal sealed record ExportedAiStep(string Match, string Kind, JsonElement Json, AiTables Before, AiTables After);

/// <summary>The rows of every exported table, by table name, in the exported order. Define it here, in `Support/`.</summary>
internal sealed record AiTables(ImmutableDictionary<string, ImmutableArray<JsonElement>> Rows);
```

   The format:

| Part | Meaning |
|---|---|
| A line | `{"args": ...}`, so that `GoldenFile` can read it |
| The first line of a match | `match`, its setup, and `opening`, every table as rows |
| `step` in the others | `consult`, `gather`, `turn`, and in `islands` also `losses` and `coup`, which take units and hexes from the side that falls |
| `changes` | For each table that changed, its whole new row list. A number is the place of an unchanged row in the table before, and an object is a new row |
| `lines.jsonl.gz` | The table of text lines. A text is a list of places in it, joined with `\n` |
| `consult` | The consulted `seat`, its `overrides` and `subscriptions`, the three `prompt` messages, the first `request`, the `exchanges` with each reply, and the `answer` |
| `gather` | The complete orders of each AI seat, and the human's moves |
| `turn` | The `draws` with their purpose, and the `facts` of the turn |

   `Before` of a step is `After` of the one before it, and `After` is `Before` with the step's `changes` applied: a table that isn't in `changes` is unchanged, and a number in a changed table is the place of a row in the table before. Test that applying all changes of a match ends in the same tables each time. Cache the parsed matches in a `Lazy`, because many tests read them.

7. Add a section on `ai-rules/` to `reference/README.md` with this format, what was left out and why, and how to write the files again.

### Tests

`Support/ExportedAiFileTests.cs`: the manifest hashes, the counts in **Facts Checked While Planning**, every step kind, all 13 tools, and that no line or row holds `sk-or-`, `openrouter_api_key`, a drive path or a home-folder prefix.

### Docs

`reference/README.md`, the reference data paragraphs of `AGENTS.md`, and the new table in `doc/agent-effectiveness.md`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedAiFileTests"
```

---

## Phase 2: Operations of the Recorded Matches

### Steps

1. Create `reference/recordings/extract-recorded-operations.cjs` with exactly the text in **Appendix B**.
2. Copy the two recorded matches into `$SCRATCH`. If you don't know where they are, stop and report it under the question protocol of your run. Never open the originals with a program that can write, and never commit a copy or its path.
3. In the compiled copy of the reference, run `node <repository>/reference/recordings/extract-recorded-operations.cjs <output folder> fog-off=<copy> fog-on=<copy>` twice. Compare with this manifest, then copy one output to `reference/recordings/operations/`:

```json
{
  "files": {
    "fog-off": {
      "cases": 14,
      "sha256": "af5410dd14076bc160b6a396e2bbf4648927763c8f51be63c9a52fef21972a12"
    },
    "fog-on": {
      "cases": 13,
      "sha256": "39fba64ceb879858c09712295c62b2445a88f98500062edd7f568da79e194d36"
    }
  }
}
```

4. Link the files with the `LinkBase` `RecordedOperations`, and add `Support/RecordedOperations.cs` to read them. Each row has `turn`, and the operations, standing orders and cargo before and after it.
5. Describe the files in `reference/README.md`.

### Tests

`Support/RecordedOperationsFileTests.cs`: the hashes, 14 and 13 turns, 48 units newly aboard, and every one of them in an operation stored before or after that turn. The rows hold only the fields that the extractor names, so no postures, agreements or campaign targets.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedOperationsFileTests"
```

---

## Phase 3: Exported Tables as a Match State

This phase shows that the port can play the exported turns before any AI code exists.

### Steps

1. Add `Support/AiStates.cs`, which builds a `MatchState` from an `ExportedAiMatch` and an `AiTables`. Start the way `CombatStates` does, with the setup of the match. Then replace units, cargo, control, rubble, fortifications, infrastructure, queues, progress, credits, hire orders, intel, paused queues, standing orders, seats that are out and the turn. Reuse `CombatStates`, `ExportedTurnTables` and `RecordedStates`, and move shared code into a common helper instead of copying it.
2. Add `Support/AiComparison.cs`. It compares named tables of a state with the exported ones, and describes each difference with the match, turn, table and row.
3. Add `Turns/ExportedAiTurnTests.cs`. For each `turn` step, take the state before it, the orders of the `gather` step before it, and that step's `humanMoves`. Play it with `StrategicTurn.ResolveMerged` and the recorded draws, as the tests of `reference/sealift-rules/` do. An AI seat's rows in `gather` are complete: use them in their order, and generate standing orders only for Neutral and humans.

### Tests

- Building a state from any step's tables and comparing it with the same tables finds no difference.
- All 50 turns: units, control, rubble, infrastructure, queues, progress, credits, hire orders and seats match, and every draw is used once with its purpose. **Leave out, with a comment:** cargo, standing orders, the positions of units that an operation unloads, intel, and the AI's own tables. Operations change those after the turn. A later phase removes this exception, and the comment must say what makes it go, not name the phase. Any other difference is a bug.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~AiStatesTests"
```

---

## Phase 4: The Commander's Memory

### Steps

1. Read `src/shared/operationTypes.ts`, `campaignTypes.ts` and `postureTypes.ts`, and these stores in `gameDb/`: `aiState.ts`, `campaignObjectiveMemory.ts`, `operationMemory.ts`, `postureMemory.ts`, `holdAutomaticFireAgainstMemory.ts`, `holdAutomaticFireAgainstPlanPicks.ts`, `turnNotesHistory.ts` and `commanderPropagandaStore.ts`.
2. Add immutable records for what they hold:

| Folder of `AgentWars.Core` | Holds |
|---|---|
| `Memories` | `CommanderMemory`, which is everything below for one seat. Memory entries, callback subscriptions, turn notes, loss events, combat since the last consultation, new contacts, broadcasts, the spared sides with the turn each was listed, the automatic attacks of the stored plan, the last consultation turn, the tool limit mark and the last attack mix |
| `Campaigns` | The campaign with its source, phase and approach, and the posture with its settings table |
| `Operations` | An operation with its method, purpose, phase, source, units, ships and sail watch, and the stored offer, event turn and note |

   Don't give a type the name of its namespace.

3. Give `MatchSeat` one new property, `CommanderMemory Memory`, which is `CommanderMemory.Empty` for a seat that no model leads. Don't spread these fields over `MatchSeat`.
4. Store it:
   - The tables `ai_memory`, `ai_callback_subscriptions`, `ai_combat_since_consultation`, `ai_loss_events_since_consultation`, `turn_notes_history` and `commander_propaganda` keep the reference's names and columns.
   - The rest goes to `game_config` under the reference's keys: `campaign_objectives`, `postures`, `operations`, `operation_offers`, `operation_events`, `operation_notes`, `hold_automatic_fire_against`, `hold_automatic_fire_against_plan_picks`, `ai_last_consultation_turn_<seat>`, `fog_new_contacts_<seat>` and `ai_tool_limit_exceeded_last_turn_<seat>`.
   - The reference keeps the attack mix only in memory. Store it under the new key `attack_mixes`, so that a loaded match goes on as it would have, and say in its comment that the reference has no such key.
   - Follow the existing tables and config groups (`IMatchTable`, `IConfigGroup`, `StoredText`, `StoredJson`). Raise `MatchFileSettings.FormatVersion` by one. Add samples to `StoredStates`, because `StoredStateCoverageTests` fails until every new property is covered.
5. Extend `KnockoutConsequences` from `gameActions/knockoutConsequences.ts`. It clears the fallen seat's memory entries, callbacks, combat and loss events, new contacts, operations, offer, event turn, note and posture, and removes the seat from every list of spared sides. **It doesn't clear turn notes, broadcasts, the campaign or the last consultation turn.** Keep what it keeps. Agreements come with G3.6.
6. Let `AiStates` and `AiComparison` read and compare the new tables.

### Tests

Port `gameDb/campaignObjectiveMemory.test.ts`, `operationMemory.test.ts`, `postureMemory.test.ts`, and the memory cases of `gameActions/knockoutConsequences.test.ts`. Extend the round trip and knockout tests. Memory must never reach a view: fill every field, project every seat's `MatchView`, and search its JSON.

### Docs

`doc/architecture-v1.md` (the file format and its version) and `doc/combat-rules-v4.md` (what a knockout clears).

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage|FullyQualifiedName~Memories|FullyQualifiedName~StoredState|FullyQualifiedName~Knockout|FullyQualifiedName~MatchViewProjection|FullyQualifiedName~AiStatesTests"
```

---

## Phase 5: Text, Hex Codes and the Commander's View

### Steps

1. Copy `AgentWars.Core/Maps/HexCodes.cs` and `AgentWars.Core.Tests/Maps/HexCodesTests.cs` **byte for byte** from the other branch, from `git show feature/vG4.1-playable-map:<path>`. Check both with `git hash-object` against `git rev-parse feature/vG4.1-playable-map:<path>`. If a file needs something that this branch doesn't have, stop and report. Never edit either file.
2. Add `Briefings/MapCodes.cs`: both directions of `HexCodes.For(map)`, built once for each map. Read `briefing/map/hexCoordinates.ts`, `hexCodeTranslator.ts` and `tools/toolHexArgument.ts`, which also say how a wrong code is refused.
3. Add a folder `Text` with:
   - `ReferenceOrder.Comparer`, which gives JavaScript's `localeCompare`. In Node 24 the order of ASCII characters is a space, then ``_-,;:!?.'"()[]{}@*/\&#%`^+<=>|~$0123456789``, then letters as `aAbBcC`. Compare the whole text first with case and accents ignored, then by accent, then by case with lower case first. Don't use a `CultureInfo` comparer.
   - `ReferenceNumbers`: `Round`, `Fixed` and number to text.
   - `ReferenceJson.Write`, the text of `JSON.stringify`.
   - Markdown tables, from `briefing/briefingMarkdown.ts`.
4. Add `Briefings/CommanderView.cs`: what one seat's commander sees. Find the function that makes the snapshot for a consultation in `openRouter/requestOrdersFlow.ts`, follow it into `gameDb/`, and port its filtering of enemy units, contacts, control, infrastructure and terrain. Build it on `SeatPerspective`, and keep units in state order.

### Tests

Port `briefing/map/hexCodeTranslator.test.ts` and `hexCoordinates.test.ts`. Test `ReferenceOrder` with the whole ASCII order, with words that differ only in case, and with two names that differ only in an accent. Test rounding of `2.5`, `-2.5` and `0.5`. For every exported consultation with fog, no enemy unit that the seat's `player_unit_intel` rows leave out is in the view.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~HexCodes|FullyQualifiedName~MapCodes|FullyQualifiedName~Core.Tests.Text|FullyQualifiedName~CommanderView"
```

---

## Phase 6: What a Turn Leaves Behind for a Commander

### Steps

1. Add `Turns/TurnFacts.cs`, the part of a turn's result that a commander's events read: the units that fought, the units each seat lost, every unit removed, destroyed infrastructure, marches, and whether a seat did something that others could observe. Read `openRouter/afterResolution.ts` and `consultationPolicy.ts` to see exactly what they use. Fill it in `StrategicTurn.ResolveMerged`, and return it as a new `init` property of `TurnResult`. It isn't stored, and it never reaches a client. Derive it from what the ledger already records, the merged orders, and the units before and after the turn. The other branch adds its own records of moves, flights and shots to `CombatLedger` and `TurnResult` for playback. Don't add copies of them here.
2. Port the loss notes: `gameActions/captureTurnLossNote.ts`, `lossAttribution/lossAttributionCore.ts`, `lossAttribution/strategicLossAttribution.ts`, `gameActions/strategicLossNoteCapture.ts`, and what they use of `src/shared/lossSummaryFromResolution.ts`.
3. Port the other rows that a turn writes: combat since the last consultation, loss events and new contacts. Find each writer with `git grep` at the tag. If `afterResolution` writes one, not the turn, leave it for Phase 30.
4. Port `briefing/sideCombatRecord.ts`, `sideCombatRecordRead.ts` and `strategicLossWindow.ts`.
5. **Led seats.** Only a seat that a model leads has memory work after a turn. Pass those seats to `StrategicTurn.Resolve` and `ResolveMerged` as one set, with an overload that passes an empty one, so scripted matches don't change. The exported tests pass every AI seat.

### Tests

Port the tests beside those files. In `ExportedAiTurnTests`, add turn notes, loss events, combat since consultation and new contacts to the compared tables, and compare `TurnFacts` with the step's `facts` for all 50 turns.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Turns|FullyQualifiedName~Memories|FullyQualifiedName~SideCombatRecord|FullyQualifiedName~LossWindow"
```

**Handover:** the exported turns replay, and memory is stored. Nothing uses a model yet.

---

# Part 2: Prompt Text and Tools

## Phase 7: The Rules Text

### Steps

1. Port into `Prompts/` from `openRouter/promptSpec/`: `gameRuleText.ts`, the `gameRule...Text.ts` files beside it, `gameRuleSituationGates.ts`, `sectionHeadings.ts`, `subsectionHeadings.ts` and `sideSectionHeadings.ts`. Also port `openRouter/promptContracts.ts`.
2. Where the reference takes a number in a text from a constant, take it from the port's constant.
3. Port `tools/referenceTools.ts`, the `rules` tool, into `CommanderTools/`.
4. Add two test helpers that later phases use. One returns a named section of an exported prompt, up to the next heading of the same or a higher level. The other returns the exported calls of a tool with their arguments and answers.

### Tests

Port the tests beside those files. Compare the rules sections of all 140 system prompts, and all 102 answers of the `rules` tool.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Prompts|FullyQualifiedName~RulesTool"
```

---

## Phase 8: The Rest of the System Prompt

### Steps

1. Port from `openRouter/promptSpec/`: `briefingGuideText`, `callbackVocabularyText`, `campaignRuleText`, `coachingGates`, `coachingText`, `coachingTextStrategic`, `consultationText`, `doctrineText`, `envelopeContract`, `envelopeExampleRows`, `holdAutomaticFireAgainstRuleText`, `operationRuleText`, `optionCopyText`, `postureRuleText`, `productionSubmitText`, `propagandaRuleText` and `sidesBlock`. From `openRouter/`: `promptText.ts`, `scenarioGoals.ts`, `seatBuildCapabilities.ts` and `openRouterToolGroups.ts`, and the prompt lines of `openRouterToolCatalog.ts`.
2. Add `Prompts/SystemPrompt.cs` from the system half of `openRouter/consultPromptParts.ts`. Its input is an immutable record of everything that half reads. Some of those facts come from the briefing, such as whether it has a Best Options table or operation options. Until Phase 26 builds the briefing, the tests read them from the exported situation text.

### Tests

Port the tests beside those files, with `promptSpec/consultationContract.test.ts`, `systemPromptStability.test.ts`, and the strategic cases of `promptOutline.test.ts` and `variantConformance.test.ts`. **All 140 system prompts must be equal.** A failure prints the first line that differs and its section.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Prompts"
```

---

## Phase 9: The Answer Format

### Steps

Port `promptSpec/envelopeJsonSchema.ts` into `Prompts/`. It returns a `JsonObject` for the same gates as the contract text. The order of its properties matters.

### Tests

Port the three tests whose names start with `envelopeJsonSchema`. Compare the `response_format` of the 56 consultations that have one, as text.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AnswerFormat"
```

---

## Phase 10: The Workspace, and the Tools That Change Something

### Steps

1. Add `Consultations/ConsultWorkspace.cs`. A consultation works on its own copy of the match:

```csharp
public sealed class ConsultWorkspace(GameMap map, MatchState state, SeatId seat)
{
    public GameMap Map { get; }
    public SeatId Seat { get; }
    public MatchState State { get; }
    public CommanderView View { get; }
    public bool TryApply(Func<MatchState, MatchState> change);
    public MatchState Close();
}
```

   `View` is the snapshot from the start and doesn't change. `State` is what tools and replies change, under a `Lock`. After `Close`, `TryApply` changes nothing and returns false, so a consultation that outlives its deadline can't change what the host took.

2. Add `Consultations/ConsultPreparation.cs`: what the reference does to the tables before it writes a prompt. For now that is the refresh of standing orders and the expiry of memory (`expireAndUpdateStatus`). Phase 14 adds the campaign.
3. Port `openRouter/openRouterToolArgsHex.ts` and `openRouterToolResultHex.ts`, because every tool answer passes through them.
4. Port into `CommanderTools/`: `tools/memory.ts`, the query part of `tools/standingOrders*.ts`, `tools/productionTools.ts` and `tools/mercenaryTools.ts`. These are `memory_read`, `query_orders`, `query_production`, `set_build_queue`, `query_mercenaries` and `hire_mercenaries`. Use the port's rules for queues and hires, and don't write a second version of one.
5. A tool never throws for bad arguments. It returns the reference's error object.

### Tests

Port the tests beside those files. Run every exported call of these six tools in the order of its consultation, on one workspace for each consultation, and compare the answers as text. Test that a closed workspace refuses changes.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CommanderTools|FullyQualifiedName~ConsultWorkspace|FullyQualifiedName~ConsultPreparation"
```

---

## Phase 11: The Map and the Route Tools

### Steps

1. Port `briefing/map/` without the two `bestOptions` parts: the bounding box, both grid projections, `longitudeCircle`, `strategicMapWindow`, `hexMapRenderer`, `briefingTables`, `coordinateContext` and `briefingMapSection`, with the `get_map` tool.
2. Port `tools/pathfinding.ts` and the `pathfinding...` helpers beside it, `nearestLegalEngagement.ts` and `h3LatLng.ts`: the tools `plan_route` and `check_distance`. The port already has the searches for routes, orders and ferries. Port only what the tools add to them.

### Tests

Port the tests beside those files, with `tools/pathfindingAirFerry.test.ts`. Compare all answers of `get_map` (92), `plan_route` (87) and `check_distance` (87), and the section `## Operational Map` without its Best Options table in all 140 situations.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings|FullyQualifiedName~CommanderTools"
```

---

## Phase 12: Assessment and Combat Estimates

### Steps

1. Port `tools/assessUnitProximity.ts`, `assessment.ts`, `hexNeighborTerrain.ts`, `originBonusAssessment.ts` and `missileHoldOrder.ts`, and `precomputation.ts`: `assess_unit` and `assess_hex`.
2. Port the `tools/combatEstimation...` files, `tools/rangedTargetOdds.ts` and `briefing/map/bestOptionsOdds.ts`: `estimate_combat` and the Odds column. Take hit numbers from the port's combat rules.

### Tests

Port the tests beside those files. Compare all answers of `assess_unit` (11), `assess_hex` (15) and `estimate_combat` (11). They are few, so the ported tests matter more here than elsewhere. Port every case.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CommanderTools|FullyQualifiedName~Odds"
```

---

## Phase 13: The Tool List

### Steps

1. Port the JSON of `openRouterToolCatalog.ts` into `CommanderTools/ToolCatalog.cs`, with the filter for precomputation: with it on, the assessment and estimation tools aren't offered.
2. Add `CommanderTools/ToolRunner.cs` from `openRouter/requestOrdersToolDispatch.ts`. It takes the workspace, a tool name and the arguments as text, and returns the answer as text. An unknown tool, one that isn't enabled, and arguments that aren't JSON give the reference's error text.

### Tests

Port `openRouterToolGroups.test.ts`. Compare the tool list in the first request of all 113 consultations that offer tools. Then run **all 931 calls** through `ToolRunner` in order, with one workspace for each consultation.

### Docs

Create `doc/ai-tools.md` from the reference copy, rewritten with C# names and without the battle parts. Register it in `doc/README.md`.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CommanderTools"
```

**Handover:** the system prompt and all tools match. The situation text is missing.

---

# Part 3: Campaigns and Operations

## Phase 14: Postures and Campaigns by Land

### Steps

1. Port into `Campaigns/`: `openRouter/campaignRules.ts`, `campaignTargetSelection.ts`, `campaignLastEnemyTarget.ts`, `campaignObjectiveResolution.ts`, `campaignObjectiveFlow.ts` and `campaignTargetOverride.ts`. For `campaignPactPartners.ts`, add one method that returns an empty set, with a comment that agreements fill it once they are ported.
2. Port `operations/postureChoice.ts`.
3. Where the land code asks for sea routes, call one method that returns none until the next phase.
4. Add the campaign to `ConsultPreparation`.

### Tests

Port the tests beside those files, with `postureSettings.test.ts`. For the consultations in `europe` and `with-human`, compare the prepared campaign's target, staging hex and phase with the section `## Campaign Objective`. The stored row after the consultation also holds what the reply changed, so don't compare that one here. If a case differs because it needs the sea, list it in the test, and empty the list in the next phase.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Campaigns"
```

---

## Phase 15: Campaigns by Sea and Lifts

### Steps

1. Port `openRouter/campaignSeaConstants.ts`, `campaignSeaRules.ts` and `campaignSeaFlow.ts` into `Campaigns/`.
2. Port `operations/operationRules.ts`, `operationForce.ts`, `liftRules.ts`, `liftTerrain.ts` and `seaOperationCandidates.ts` into `Operations/`. Use the port's rules for boarding, landing and sea routes.
3. Lifts read every unit on the map, as **Facts Checked While Planning** says. Pass all units there on purpose, say so in the comment, and add it to the kept reference bugs in `doc/combat-rules-v4.md`.

### Tests

Port the tests beside those files. Repeat the campaign comparison for every consultation of all four matches, now with the approach, and with no exceptions.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Campaigns|FullyQualifiedName~Core.Tests.Operations"
```

---

## Phase 16: Operation Choices

### Steps

Port `operations/landOperationCandidates.ts`, `airOperationCandidates.ts`, `operationCandidates.ts`, `operationOffer.ts`, `campaignStrandedUnits.ts` and `campaignLiftLaunch.ts`. Keep the order of the candidates, because a commander picks one by its place in the briefing.

### Tests

Port the tests beside those files. Compare the candidates with the rows of `### Operation Options` in every exported situation that has the table.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Operations"
```

---

## Phase 17: One Step of an Operation

### Steps

1. Port `operations/airOperationAdvance.ts`, `seaMusterRules.ts`, the `seaOperation...` files that Phase 15 left, and `operationAdvance.ts`. Each takes an operation and facts, and returns the next stage and a list of actions.
2. Port `operationActions.ts`: board, unload, and give or cancel standing orders. Use the port's rules for cargo and standing orders.
3. Port the part of `operationTurnFlow.ts` that gathers the facts.

### Tests

Port the tests beside those files. Add a recorded test for the 27 recorded turns: step each operation that was stored before the turn, and compare its phase, landing hex, units and ships with the row after it. **Count which phases the recorded and exported data reach**, and report the ones that only ported tests cover.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Operations"
```

---

## Phase 18: Operations After a Turn

### Steps

1. Port `advanceOperationsAfterTurn` and what it calls in `operations/operationTurnFlow.ts`. Keep the order of seats, of stored operations (by ID), of offers, launches and the campaign lift, and the limit of one launch by the engine for each turn. Keep what happens when one seat's operations fail.
2. The reference calls it in `gameActions/meleeInterceptReadyFinalize.ts`, **after** the turn number goes up, knockouts are applied and fog is refreshed. Call it in the same place for the led seats. It clears the operations of seats that are out.
3. Commanders see operation IDs such as `opponent2-op3`. Use `ReferenceSeatText` for the seat's name in them.

### Tests

- Port `operations/operationTurnFlow.test.ts`.
- **In `ExportedAiTurnTests`, remove the exception from Phase 3.** Every table must match after all 50 turns.
- **In `RecordedTurnTests`, the counts 48 and 15 become 0.** Campaigns, postures and agreements of the recorded matches aren't committed, so the engine's own launches can't be repeated. Instead, give the state the recorded operations from before the turn, add each operation that appears after it as just launched, step them all, and compare the cargo. Rewrite the comment that explains the old counts. If a count can't reach 0 because of a fact that isn't in the extract, stop and report which one.

### Docs

`doc/combat-rules-v4.md` (what isn't ported) and `doc/architecture-v1.md` (the limits of the whole-turn comparison).

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Turns|FullyQualifiedName~Core.Tests.Operations"
```

---

## Phase 19: Automatic Attacks and Complete Order Sets

### Steps

1. **Spared sides.** `tools/standingOrdersGeneration.ts` and `nearestLegalEngagement.ts` skip targets of sides that the seat spares. Give the port's automatic fire that list. A human seat's list is empty.
2. **The sweep.** Port `tools/tempoRuleAttacks.ts`, with the stored picks of `holdAutomaticFireAgainstPlanPicks`.
3. **Ferries and operation orders.** Port `tools/tempoRuleAirFerry.ts` and `operations/operationTurnOrders.ts`.
4. Add `Consultations/TurnOrders.cs` from `openRouter/commanderReadyGather.ts`. From the state, a seat and its plan or none, it returns the changed state and the seat's complete orders. It deletes standing orders of units the seat doesn't own, takes the plan or builds the orders of a seat without one, adds the operation orders, and keeps only rows of units the seat owns.
5. **Complete sets.** A led seat's set already holds what its standing orders give. `OrderMerge.Merge` must not generate orders for it again, and must keep the order of its rows, because the dice are rolled in that order. Every other owner keeps today's path.

### Tests

Port the tests beside those files, with `standingOrdersHoldAutomaticFireAgainst.test.ts`. Compare every `gather` step: pass the `answer` of that turn's successful consultation as the plan, or none after a failed one, and compare all rows **in order** and all tables. Then replay the 50 turns through the public `StrategicTurn.Resolve`. The existing tests of order merging and of crowded turns must pass unchanged.

### Docs

`doc/combat-rules-v4.md` and **To Settle in G3.5** in the development plan.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Orders|FullyQualifiedName~Core.Tests.Turns|FullyQualifiedName~TurnOrders"
```

**Handover:** the engine's side of the AI is complete, and whole turns with operations match.

---

# Part 4: The Briefing

In this part, build each text from the workspace after `ConsultPreparation`, and compare the named sections in all 140 situations.

## Phase 20: Possible Actions

### Steps

Port into `Briefings/Options/`: `openRouter/possibleUnitActions.ts`, with its `IndexedState`, `Destinations`, `StrategicRanged`, `AirDrop` and `Partition` helpers, `rangeSupport.ts` and `tools/stayPutFriendlyOccupancy.ts`. The result is a list of option records with no text.

### Tests

Port the `possibleUnitActions...` tests that cover these files. For every row of every `### Best Options This Turn` table, the list holds an option with that action, unit and hex.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Briefings.Options"
```

---

## Phase 21: The Best Options Table

### Steps

Port `openRouter/possibleUnitActionsBestOptionsInterest.ts`, `possibleUnitActionsTableAssembly.ts`, and the part of `briefingMapSection.ts` that writes the table with its Odds column.

### Tests

Port the tests beside those files, with `possibleUnitActionsStrategicBestOptions.test.ts`. `## Operational Map` must match whole in all 140 situations, the order of rows included. One situation has no table.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings"
```

---

## Phase 22: Units, Attention and Callbacks

### Steps

1. Port from `briefing/`: `unitStatusTable`, `briefingArmedUnits`, `briefingUnitRules`, `briefingDistanceCaveat`, `strategicNarrative`, `briefingPerspective`, `activeCallbacksSection` and `attentionFlags`. Port `callbackSubscriptions.ts`.
2. Attention flags also come from production, mercenaries and other sections. Make the list of flags an input, so later phases can add theirs.

### Tests

Port the tests beside those files. Compare `## Unit Status and Threats`, `## Active Callbacks` and the opening lines of `# Commander's Briefing`. `## Attention Flags` is compared whole in Phase 26.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings"
```

---

## Phase 23: Standing Orders and Memory

### Steps

Port `tools/orderlessUnitSuggestions.ts`, `standingMarchReceding.ts`, `standingOrdersInjectionText.ts`, `briefing/briefingOrderlessMission.ts`, and the memory text of `openRouter/requestOrdersInjection.ts`.

### Tests

Port the tests beside those files, with `standingOrdersInjectionMission.test.ts` and `standingOrdersNextMove.test.ts`. Compare `## Your Strategic Memory` and `## Standing Order Status` with their sub-sections.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings"
```

---

## Phase 24: Production and Mercenaries

### Steps

Port from `openRouter/`: `briefingSections.ts`, the four `production...` and `pausedProduction...` files that build attention, exposure and priorities, `treasuryForecast.ts`, `briefingSectionsMercenaries.ts`, `briefingSectionsMercenaryFiring.ts` and `mercenaryRaiseAttention.ts`. Take prices, pay and the risk of firing from the port's mercenary rules.

### Tests

Port the tests beside those files, with `productionPrioritiesCredits.test.ts`. Compare `## Production Status` and `## Mercenaries` with every sub-section.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings"
```

---

## Phase 25: Campaign, Operations, Transport, Missiles and Records

### Steps

1. Port from `openRouter/`: the `Campaign`, `Posture`, `Operations`, `AirOps`, `Sealift` and `Missiles` files that start with `briefingSections`, `postureFit.ts` and `cityHexStandingsText.ts`.
2. Port `briefing/recentTurnLossLines.ts`, `recentTurnNotesSection.ts`, `sideCombatRecordText.ts` and `openRouter/talk/propagandaSection.ts`. From `talk/ordersSideSections.ts` port only the broadcasts.
3. Every commander reads every side's broadcasts. That isn't a leak, because broadcasts are public by design.

### Tests

Port the tests beside those files, with `briefingSectionsOperationsLift.test.ts`. Compare `## Campaign Objective`, `## Posture`, `## Active Operations`, `## Air Operations Status`, `## Naval Transport Status`, `## Missile Forces`, `## Supplemental Hex Intelligence`, `## Scenario Progress`, `## Recent Turn Notes`, `## Broadcasts` and `## Side Records`.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Briefings"
```

---

## Phase 26: The Whole Prompt

### Steps

1. Port `briefingFormatter.ts`, and from `openRouter/` the rest of `requestOrdersInjection.ts`, the situation half of `consultPromptParts.ts`, `consultPromptPartsHelpers.ts`, `consultPromptMessages.ts` and `requestOrdersConsultSetup.ts`. Building the prompt also changes the match: it reads the tool limit mark and clears it (`getAndClearAiToolLimitExceededLastTurn`). Do that through the workspace, once for each consultation.
2. Add `Consultations/ConsultPrompt.cs`, which returns the three messages from a workspace and the settings of the consultation: the enabled tool groups, precomputation and the request profile.
3. Give the system prompt the facts that its tests read from the exported text until now.

### Tests

Port `briefingFormatter.test.ts`, `briefingSeats.test.ts`, `promptSeats.test.ts`, `consultPromptParts.test.ts`, `promptHexExclusiveAudit.test.ts` and `cityHexStandingsPrompts.test.ts`. **All three messages of all 140 consultations must be equal, character by character, with nothing normalized.** A failure prints the match, turn, seat, section and first different line.

Add a leak test for every exported consultation with fog: no message names a unit of another side that `CommanderView` hides.

### Optional Check on This Machine

If copies of the recorded matches are at hand, a throwaway program in `$SCRATCH` can rebuild a few of their prompts and compare the sections that don't depend on messages. Commit neither the program nor any text, and report only section names and counts. Skip it if it takes more than an hour.

### Docs

Create the strategic documents of `doc/ai-commander-prompts/` from the reference copies, rewritten with C# names: `README.md`, `assembly-contract.md`, `strategic-prompt.md`, `variants.md`, `information-decision-model.md`, `example-strategic-prompt.md` and `example-strategic-response.md`. Take the examples from the exported data, not from a recorded match. Say in its README that battle and message prompts come with G3.7 and G3.6. Register them in `doc/README.md`.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ConsultPrompt|FullyQualifiedName~Core.Tests.Briefings|FullyQualifiedName~Core.Tests.Prompts"
```

**Handover:** every prompt matches. Nothing reads a reply yet.

---

# Part 5: Replies, Consultation and Host

## Phase 27: Reading a Reply

### Steps

Port into `Replies/`, as functions that change nothing: `openRouter/orderResponseJsonText.ts`, `orderResponseParsing.ts`, `orderEntryNormalization.ts`, `envelopeOrderRows.ts`, `assignOrderHexParams.ts`, `missileLaunchOrderParsing.ts`, `airDropOrderRows.ts`, `operationCommandParsing.ts`, `holdAutomaticFireAgainstParsing.ts` and `propagandaReplyField.ts`, and `productionOrders.ts`.

**In the reference, reading also changes the match.** It gives and cancels standing orders, takes units off ships, edits queues, hires and dismisses. Split it: the reader returns typed rows in their order with the reasons for rows it drops, and Phase 28 applies them in that order. A row that is refused because of what an earlier row changed is refused in Phase 28. Keep the order of drop reasons across both: order rows, production, air strikes, ferries, air drops, missiles, operations, the campaign target, the posture, and the sides to spare.

**The repair of a reply depends on what its rows did.** The reference repairs a reply when every actor row was dropped and no production row was applied, and it knows that only after applying them (`everyActorRowDropped`, `appliedStandingOrderCount`, `productionAppliedCount`). So the reader can't decide it alone. Phase 28 applies those rows in a separate first stage that returns these facts.

### Tests

Port the tests beside those files, with `orderResponseHoldAutomaticFireAgainst.test.ts` and `orderResponsePropaganda.test.ts`. Read the replies of all 140 consultations: 133 give the `strategy` and `propaganda` of the `answer`, and the seven failed ones are unreadable.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Replies"
```

---

## Phase 28: What a Reply Changes

### Steps

1. Add `Replies/ReplyApplication.cs`, which works on a `ConsultWorkspace`. **The order is part of the behavior.** It is this, from `requestOrdersApplyParsed.ts`:

| Step | What happens |
|---|---|
| 1 | While reading: standing orders, cargo, queues, hires and dismissals, in the order of the rows |
| 2 | Callbacks |
| 3 | The sides to spare |
| 4 | Operation commands |
| 5 | The posture |
| 6 | The note about refused operations, from all drop reasons so far |
| 7 | Standing orders give their moves and attacks |
| 8 | Missile launches |
| 9 | Duplicate rows are reported, and the last of each is kept |
| 10 | Attacks from the model, standing orders and the sweep are merged |
| 11 | Moves are checked. One that is too long becomes a march |
| 12 | Standing orders whose move was refused for its distance are cancelled |
| 13 | Defend posts move with their unit |
| 14 | Units that the reply took leave their operation |
| 15 | Ranged attacks are checked, then ferries |
| 16 | Memory updates |
| 17 | The campaign target |
| 18 | The consultation is marked as done, with its strategy and broadcast |
| 19 | Air drops are checked, and refused ones are dropped. Boardings aren't checked here: only their duplicates are removed |

2. **Make step 1 a method of its own, and steps 2 to 19 another.** The consultation runs step 1 on each reply as it is read, then decides whether to ask for a repair. Steps 2 to 19 run once, on the final reply. What step 1 applied from a first reply stays, even when a repair follows or fails. When the repair gives nothing readable, the first reply is the final one. If the repaired reply leaves out `holdAutomaticFireAgainst`, the first reply's choice counts (`keepEarlierHoldAutomaticFireAgainstChoice`).
3. This phase builds steps 1 to 6 and 14, 16, 17 and 18, from `productionOrdersApply.ts`, `applyParsedCallbackSubscriptions.ts`, `holdAutomaticFireAgainstApply.ts`, `applyParsedMemoryUpdates.ts` and `requestOrdersConsultationMarks.ts`, and from `operations/` `operationCommands.ts`, `operationCancelCommand.ts` and `operationReplyRelease.ts`. Put the table in the class comment without the step numbers of this plan's phases.
4. A commander can't dismiss a mercenary ship with units aboard (`A ship with units aboard cannot be fired. Unload it first.`), nor a mercenary that is aboard one. Put a refusal that human seats don't have here, and not in the shared dismissal rule.

### Tests

Port the tests beside those files, with `operationCommandsLand.test.ts`, `applyParsedOpponentCallbacks.test.ts` and `envelopeOrderRowsOperationCargo.test.ts`. The comparison with the export needs the moves too, so it comes next.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Replies"
```

---

## Phase 29: The Orders of a Reply

### Steps

1. Build the remaining steps of that table from `openRouter/requestOrdersApplyParsed.ts`, `explicitMoveMarch.ts`, `requestOrdersFlowSupport.ts` and `holdAutomaticFireAgainstStoredPlan.ts`, with the check of air drops in step 19, after the consultation is marked. From `holdAutomaticFireAgainstStoredPlan.ts`, port only what stores the picks of a successful consultation (`storeConsultedPlan`, `commitPlanAttackPicks`). Leave out `repickStoredPlanAttacks` and its test cases: it acts only when the spared sides change while an earlier plan is stored, which can't happen until battles come with G3.7. Say so in your report.
2. **The last of two rows counts** for moves, ranged attacks, strikes, ferries, drops and boardings, with the reference's `Duplicate ...` reason for each one dropped. The port's `OrderRules` keep the first row, and stay as they are for other seats. A model's orders never go through them.
3. Return an immutable outcome: the complete orders, strategy, broadcast, drop reasons, and the units held and converted to marches.

### Tests

- Port the tests beside those files.
- **For the 133 consultations with an answer:** prepare the workspace, run the recorded tool calls, apply the last reply, then compare every row of the `answer` in order, its drop reasons in order, and **all tables** after the step.
- For the seven failures, compare all tables. What the tools changed stays changed.
- For consultations with a repair, run the first stage on the first reply and then both stages on the repaired one, as `requestOrdersRepairExchange.ts` does.

### Docs

**To Settle in G3.5** in the development plan: duplicate rows and loaded mercenary ships are settled.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Replies"
```

---

## Phase 30: When to Consult

### Steps

1. Port `callbackEvaluation.ts`, `openRouter/consultationPolicy.ts` and the event part of `afterResolution.ts` into `Consultations/ConsultEvents.cs`. From the map, the state, a seat, the last turn's facts and the mode, it returns the changed state (an evaluation consumes new contacts and adds combat even when it ends without a consultation), the events that fired, and whether to consult.
2. The mode is event-driven or every-turn. Read in `afterResolution.ts` and `commanderReadyGather.ts` what the reference skips when its event-driven switch is off. In every-turn mode, it starts the consultation without calling `afterResolution`. So no event is evaluated, new contacts aren't consumed, and no combat is added.
3. It runs at the opening of each planning turn. The first turn has no facts of a last one, and `first_consultation` fires. After a match is loaded there are none either, once loading is ported. Say so in the comment.
4. Where the reference asks whether the enemy did something in sight, ask it of every other owner.

### Tests

Port the tests beside those files, with `callbackSubscriptions.test.ts`, `afterResolutionConsultationGates.test.ts` and the strategic cases of `afterResolutionSeats.test.ts`. Compare `overrides` and `subscriptions` of all 140 consultations, with their order. No exported evaluation ends without a consultation, so write cases for an idle seat, for a seat with orders and no enemy action in sight, for every-turn mode, and for `deadman` after five turns.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ConsultEvents"
```

---

## Phase 31: The Consultation Loop

### Steps

1. Port `openRouter/requestOrdersFlow.ts`, `requestOrdersToolLoop.ts`, `requestOrdersFinalOrdersRound.ts`, `requestOrdersRepairExchange.ts`, `malformedCompletionRetry.ts`, `orderFlowRoundShape.ts`, `consultTelemetry.ts` and what `OpenRouterClient` doesn't do yet of `ordersChatRequestHelpers.ts`, as `Consultations/Consultation.cs` with one helper for each stage.
2. Model calls go through a narrow interface, which `OpenRouterClient` implements:

```csharp
public interface IModelCalls
{
    Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken);
}
```

3. Keep the limits: 20 tool rounds, 600,000 ms for a consultation, a final round without tools, and one repair. The 600,000 ms are checked only at the start of a round and before the final round. Decide on a repair after the first stage of Phase 28. Measure time with an injected `TimeProvider`. `OpenRouterClient` already has the retry and timeout of one request and the fallbacks for tool choice and answer format. Read it first, and don't do them twice.
4. A missing key, a missing model, no credits and no units behave as in the reference. A budget that runs out counts as a successful consultation without orders.
5. The random wait between retries uses the client's own source of chance, never the match's.
6. Log one line at info level for each consultation: seat, turn, model, rounds, tool names, tokens, cost, duration and outcome. Never log text, arguments or a key.

### Tests

- Port the tests beside those files, with `requestOrdersRoundCap.test.ts`, the strategic cases of `openRouter.test.ts` and `requestOrdersSeats.test.ts`, and the cases of `ordersChatRequestHelpers.test.ts` that the client's tests don't cover.
- **Replay all 140 consultations** with an `IModelCalls` that gives the exported replies. Each request must equal the exported one: messages, tools, tool choice and answer format. Then compare the answer and all tables.
- One consultation through the real client against `ScriptedModelServer`, to show that the two fit.
- Cancelling before and during a call starts no further call.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Core.Tests.Consultations|FullyQualifiedName~ModelCalls"
```

---

## Phase 32: Commanders in the Host

### Steps

1. **Add a seam beside the existing one, and leave `ICommander`, `CommanderPlan`, `ScriptedPlay` and `CommanderPool.ConsultAsync(view, map, token)` as they are.** The playable-map branch and its tests (`CommanderPoolTests`, `CountingCommander`, `IllegalCommander`, `MixedPlanCommander`, `NeverFinishingCommander`, `SessionTestHarness`) build on the current signature, so changing it would break that branch when the two merge.

```csharp
public sealed record ConsultRequest(ConsultWorkspace Workspace, TurnFacts? LastTurn);

public sealed record ModelPlan(OrderSet? Orders, SeatPlanning Planning);

public interface IModelCommander
{
    Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken);
}
```

   `ModelCommander` implements `IModelCommander`. It decides with `ConsultEvents`, runs `Consultation`, and returns its orders, or none when it wasn't consulted or failed. `CommanderPool` gets a second method, `ConsultModelAsync`, that takes an `IModelCommander`, the request and the deadline. Scripted seats keep going through `ConsultAsync`, unchanged. The other branch's `LocalMatch` calls `MatchRunner.CreateCommanderPool()` without arguments. If the method doesn't exist yet, add it with that name, no parameters and only scripted commanders. Add an overload for seats led by models, and don't change the first one. Report any other overlap with the playable-map branch instead of working around it.

2. Add `Consultations/SeatPlanning.cs`: the seat's own part of a state. That is its memory, credits, hire orders, the number of its next hire (`MatchSeat.NextHireNumber`, or numbers repeat), paused queues, standing orders, the production of hexes it controls, the cargo of its units, and the mercenaries it dismissed. One method takes it out of the workspace's state, and one puts it into the live state, where other seats have edited meanwhile. It changes nothing that another seat owns. Repeat a dismissal on the live state through the dismissal rule, instead of copying its result. Two seats may ask to rehire the same Neutral unit, as today: `HireFilling` decides at the end of the turn.
3. `CommanderPool` runs a model-led seat's commander through `ConsultModelAsync`, with a workspace made for it, and enforces the deadline. For a model it is 675,000 ms. Write it as the reference's sum: 600,000 ms for a consultation (`AI_CONSULTATION_WALL_CLOCK_MS`) and 75,000 ms for the talk round (`AI_TALK_ROUND_TIMEOUT_MS`), which the reference adds even with messages off. `openRouter/commanderPool.ts` also has a longer wait of 1,395,000 ms, but the shorter timer always ends the consultation first. At the deadline, or on an exception, the pool closes the workspace and returns the planning so far without orders. What a tool changed survives a failure, as in the reference. The scripted deadline stays as it is.
4. `HostedMatch.ApplyAiPlan` keeps its form for scripted seats, and gets an overload that takes a `ModelPlan`. For a led seat it applies the planning and keeps the orders without the checks for other seats, which the reply already had. `Resolve` calls `TurnOrders` for each led seat, passes the led seats to `StrategicTurn.Resolve`, and keeps the turn's facts for the next consultations. A plan for an earlier turn, or of a seat that is out, is dropped as today.
5. `HostSession` still only starts consultations and commits what settles. Human edits and Ready work during a consultation.

### Tests

- Taking a seat's part out and putting it back into the same state changes nothing. Edits by two other seats during a consultation survive, and so do the commander's own. No property that belongs to another seat changes.
- Port the cases of `commanderPool.test.ts` and `commanderPoolSupport.test.ts` about deadlines, cancelling and several seats at once. Use a settable clock, not real waiting.
- Sessions with two human seats and a led AI seat that a fake `IModelCalls` answers: a plan is played. A failed consultation plays standing orders and automatic attacks. A queue that a tool set survives the failure. A hire made in one turn and another in the next get different numbers. A human edits and readies while the model thinks. A session stops while a model thinks. A seat that is knocked out isn't consulted.
- No view or message of any seat holds memory, strategy, a prompt or a key. Extend the host's existing tests for hidden state and hidden keys.
- Existing session and pool tests pass without any edit.

### Docs

`doc/architecture-v1.md` (the pool, the workspace, what comes back to the host) and `doc/multiplayer-v1.md` (plans and Ready).

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SeatPlanning|FullyQualifiedName~Commanders"
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~Sessions"
```

---

## Phase 33: Choosing Models on the Console

### Steps

1. Add these options to `local` and `host`, in a new file beside `RunnerOptions.cs`:

| Option | Value |
|---|---|
| `--ai-models` | A comma separated list with one entry for each AI seat, in seat order: `scripted` or a model ID. One entry alone applies to all AI seats. The default is `scripted` |
| `--ai-efforts` | Reasoning efforts in the same form |
| `--ai-sorts` | Provider orders in the same form: `throughput` (the default), `price` or `latency` |
| `--ai-doctrines` | `aggressive`, `balanced`, `cautious` or `random` (the default) in the same form |
| `--consult` | `events` (the default) or `every-turn` |

2. The key comes from the environment variable `AGENT_WARS_OPENROUTER_KEY` and from nowhere else. There is no option for it. When a model is named and the variable is missing or empty, the program names the variable, never its value, prints the usage line and exits with 2. When every commander is scripted, it doesn't read the variable.
3. When a model is named, load the model list once before the match, so that each seat gets its request profile. If that fails, log it and use the baseline profile. A match with no model makes no request at all.
4. Only `internal` code for tests can point the client at a loopback address. There is no option for it.
5. **Check the battle settings.** Run `git -C ../agent-wars-public grep -n "tacticalBattlePromptPreference" v3.10.3 -- src` and confirm that only files in `src/renderer` match, so *Offer tactical battles* can't reach a prompt. Then, in `$SCRATCH` only, add `battles: 'balanced'` to a match in a copy of the exporter, and compare its first prompts with the committed ones. Record the result in the development plan.

### Tests

- Options: every form, a wrong number of entries, an unknown value, and a model without the variable. Inject the reader of environment variables instead of setting one.
- `ScriptedModelServer` is in `AgentWars.Core.Tests/Support`. If the host's tests can't use it yet, link the file in their project instead of copying it.
- A short `local` match on `western_europe` with one human and two AI seats led by a model that `ScriptedModelServer` plays. The log holds no key and no prompt text, and the match file holds no key.
- A match with `human,human` and a key present makes no request. Check it with a server that counts.
- A match with the default options plays as before.

### Docs

`AGENTS.md` (**Playing a Match** and the status paragraphs), `README.md` if its status changes, and `doc/licensing-and-data-v1.md` if it lists what leaves the machine.

### Verify

```powershell
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~Runner"
```

---

## Phase 34: Several Humans, Many Sides, and the Documents

### Steps

1. **Wording.** Search the ported prompt texts for "the player", "human" and text that assumes one opponent. With messages off, the reference's strategic prompts appear to hold none, so there may be nothing to change. If a text does speak of the one human, change it only for matches with more than one human, as `doc/architecture-v1.md` says. Every exported prompt must still match.
2. **Five and six sides.** Build prompts and play turns with five and six seats on the global map and a fake model.
3. **Leaks.** For crowded states with three, five and six seats, human and AI, with fog: no message and no tool answer names a hidden unit, and asking a tool about a hidden unit gives the same answer as asking about one that doesn't exist. If the reference itself differs there, keep its behavior and list it with the kept bugs.
4. **Documents:**
   - Create `doc/hybrid-ai.md` from the reference copy, rewritten with C# names and without battles, messages and agreements. Add `consultation-flow.md` to `doc/ai-commander-prompts/`.
   - `doc/README.md`: the index and **Growing the Suite**.
   - `doc/devleopment-plan-godot-v2.md`: an **Outcome of G3.5** in the style of the one for G3.4, the milestone's status, and what is left of **To Settle in G3.5**. Say what was compared, what only ported tests cover, which reference tests were left out, and that **no real model has been called**.
   - `doc/multiplayer-v1.md`: an AI can't dismiss a loaded mercenary ship and a human can, to be looked at after the port.
   - `doc/combat-rules-v4.md`, `doc/architecture-v1.md`, `AGENTS.md` and `README.md`: search for "not ported", "no AI seat", "G3.5" and "scripted", and correct what is wrong now.
   - Check that every link in the new documents works.

### Tests

New cases in the prompt, tool and crowded turn tests for steps 1 to 3. The guardrail checks, because files and names changed.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ConsultPrompt|FullyQualifiedName~CommanderTools|FullyQualifiedName~CrowdedTurn"
dotnet test AgentWars.Guardrails.Tests
```

**Handover:** the milestone is ready for review. A real match against a model is a separate, later step: one short regional match, only if the user has set up a key with a spending limit and named an inexpensive model by then. Otherwise it is skipped and reported.

---

# Appendix A: `reference/ai-rules/export-ai.cjs`

```js
// Exports what the reference's AI commanders are told, what they may answer and what the engine does with it.
// Run it in a compiled copy of the reference at its tag. It calls no model and needs no key or network.
// Usage: node export-ai.cjs <output folder>
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const Module = require('node:module');

// With messages off, the reference leaves out messages, the talk round, stances and agreements.
process.env.AGENT_WARS_DISABLE_TALK = '1';
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-user-'));
const loadModule = Module._load;
Module._load = function load(request, parent, isMain) {
  if (request === 'electron') return { app: { getPath: () => userData }, safeStorage: { isEncryptionAvailable: () => false } };
  return loadModule.call(this, request, parent, isMain);
};

const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const gameDb = from('main/gameDb');
const openRouter = from('main/openRouter/openRouter');
const capabilities = from('main/openRouter/openRouterModelCapabilities');
const callbackEvaluation = from('main/callbackEvaluation');
const { afterResolution } = from('main/openRouter/afterResolution');
const { gatherCommanderOrdersForReady } = from('main/openRouter/commanderReadyGather');
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { createSeededRng } = from('main/seededRng');

const output = process.argv[2];
const MODEL = 'test/model';
/** What the stand-in model is said to support, in turn: nothing known, an answer format, and no tools. */
const PROFILES = [null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], ['temperature']];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** The tables of the match file that a commander, a tool or a turn reads or changes. Secrets, times and the recorder's rows stay out. */
const TABLES = {
  units: 'SELECT * FROM units ORDER BY rowid',
  turn_state: 'SELECT * FROM turn_state',
  seats: 'SELECT seat_id, seat_order, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place FROM seats ORDER BY seat_order',
  unit_transport_assignments: 'SELECT * FROM unit_transport_assignments ORDER BY land_unit_id',
  standing_orders: 'SELECT * FROM standing_orders ORDER BY player_id, unit_id',
  ai_memory: 'SELECT * FROM ai_memory ORDER BY player_id, key',
  ai_callback_subscriptions: 'SELECT player_id, event_type, params, subscribed_turn FROM ai_callback_subscriptions ORDER BY id',
  ai_combat_since_consultation: 'SELECT * FROM ai_combat_since_consultation ORDER BY player_id, unit_id',
  ai_loss_events_since_consultation: 'SELECT * FROM ai_loss_events_since_consultation ORDER BY player_id, turn_number, victim_unit_id',
  turn_notes_history: 'SELECT * FROM turn_notes_history ORDER BY seat_id, scope, battle_id, turn_number',
  commander_propaganda: 'SELECT seat_id, turn_number, battle_id, body FROM commander_propaganda ORDER BY seat_id, turn_number, battle_id',
  player_hex_intel: 'SELECT * FROM player_hex_intel ORDER BY player_id, h3_index',
  player_unit_intel: 'SELECT * FROM player_unit_intel ORDER BY player_id, enemy_unit_id',
  res_s_control: 'SELECT * FROM res_s_control ORDER BY h3_index',
  res_s_build_queue: 'SELECT h3_index, queue_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index',
  res_s_build_progress: 'SELECT * FROM res_s_build_progress ORDER BY h3_index',
  res_s_treasury: 'SELECT * FROM res_s_treasury ORDER BY player_id',
  res_s_hire_orders: 'SELECT * FROM res_s_hire_orders ORDER BY id',
  rubble: 'SELECT * FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1 ORDER BY h3_index',
  infrastructure: `SELECT * FROM res_s_infrastructure WHERE h3_index IN
    (SELECT parent_h3_index FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1) ORDER BY h3_index`,
  game_config: "SELECT key, value FROM game_config WHERE key NOT LIKE 'openrouter%' AND key NOT IN ('match_id', 'playthrough_id') ORDER BY key",
};

/** Reads every table as rows with their column names, so that a schema difference shows in the file. */
const readTables = () => Object.fromEntries(Object.entries(TABLES).map(([name, sql]) => [name, all(sql)]));

/** Returns the rows that were added or changed and the keys of rows that are gone, for each table that differs. */
function changesBetween(before, after) {
  const changes = {};
  for (const name of Object.keys(TABLES)) {
    const old = before[name].map((row) => JSON.stringify(row));
    const now = after[name].map((row) => JSON.stringify(row));
    if (old.length === now.length && old.every((row, index) => row === now[index])) continue;
    const kept = new Map();
    old.forEach((row, index) => { if (!kept.has(row)) kept.set(row, index); });
    // A number is the place of an unchanged row in the table before, and an object is a new row.
    changes[name] = now.map((row, index) => kept.get(row) ?? after[name][index]);
  }
  return changes;
}

/** Holds every line of every text once, because the prompts of one match repeat most of their lines. */
function createLineTable() {
  const places = new Map();
  const lines = [];
  return {
    lines,
    add: (text) => text.split('\n').map((line) => {
      if (!places.has(line)) { places.set(line, lines.length); lines.push(line); }
      return places.get(line);
    }),
  };
}

/** Reads the rows of the Markdown table that follows `heading` in a briefing. */
function tableAfter(text, heading) {
  const start = text.indexOf(`${heading}\n`);
  if (start < 0) return [];
  const rows = [];
  for (const line of text.slice(start + heading.length + 1).split('\n')) {
    if (line.startsWith('#')) break;
    if (line.startsWith('| ') && !line.startsWith('| ---')) rows.push(line.slice(2, -2).split(' | '));
  }
  return rows.slice(1);
}

/** Reads the second table of the missile section, which lists the targets. */
function missileTargets(text) {
  const start = text.indexOf('| Target | Owner | City Cells |');
  return start < 0 ? [] : tableAfter(`## Targets\n${text.slice(start)}`, '## Targets');
}

/** A stand-in for a model. It reads the briefing as a model would and answers with a mix of good, odd and bad rows. */
function createScriptedModel(random, style) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const codesIn = (text) => [...new Set([...text.matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((match) => match[1]))].filter((code) => /[A-Z]/.test(code));

  /** Asks each offered tool for something that the briefing names, and sometimes for nonsense. */
  function toolCalls(body, text) {
    const units = tableAfter(text, '## Unit Status and Threats').map((row) => row[0]);
    const codes = codesIn(text);
    const unit = () => (chance(0.1) ? 'x9-i9' : pick(units) ?? 'x9-i9');
    const code = () => (chance(0.08) ? 'ZZ' : pick(codes) ?? 'ZZ');
    const args = {
      plan_route: () => ({ unitId: unit(), destination: code(), ...(chance(0.4) ? { options: { avoidEnemies: chance(0.5), maxTurns: 1 + Math.floor(random() * 6) } } : {}) }),
      check_distance: () => ({ from: code(), to: code(), unitType: pick(['infantry', 'armor', 'naval', 'air']) }),
      get_map: () => ({ center: code(), ...(chance(0.7) ? { radius: Math.floor(random() * 10) } : {}) }),
      rules: () => ({ topic: pick(body.tools.find((tool) => tool.function.name === 'rules').function.parameters.properties.topic.enum) }),
      assess_unit: () => ({ unitId: unit(), ...(chance(0.5) ? { radius: 1 + Math.floor(random() * 6) } : {}) }),
      assess_hex: () => ({ position: code(), ...(chance(0.5) ? { forUnitType: pick(['infantry', 'armor', 'naval', 'air', 'missile']) } : {}) }),
      estimate_combat: () => ({ engagementType: pick(['ranged', 'melee']), attackers: chance(0.7) ? { units: [unit(), unit()] } : { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] },
        targetHex: code(), ...(chance(0.6) ? { defenders: { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] } } : {}) }),
      memory_read: () => pick([{ all: true }, { tier: 'persistent' }, { key: 'plan' }, {}]),
      query_orders: () => (chance(0.5) ? { all: true } : { unitId: unit() }),
      query_production: () => (chance(0.4) ? { all: true } : { hex: code() }),
      set_build_queue: () => ({ hex: code(), unitType: pick(['infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits']), count: pick([1, 2, 3, 0, 100]) }),
      query_mercenaries: () => (chance(0.5) ? {} : { hex: code() }),
      hire_mercenaries: () => pick([{ action: 'raise', hex: code(), unitType: pick(['infantry', 'armor']), count: 1 }, { action: 'cancel', orderId: 1 }, { action: 'rehire', unitId: unit() }]),
    };
    return (body.tools ?? []).filter(() => chance(0.75)).flatMap((tool) => Array.from({ length: chance(0.3) ? 2 : 1 }, () => [tool.function.name, args[tool.function.name]()]));
  }

  /** Writes one answer with every field that the reply format offers. */
  function envelope(body, text) {
    const turn = Number(text.match(/Current turn: (\d+)/)[1]);
    const orders = [];
    const airStrikes = [];
    const ferryOrders = [];
    const airDrops = [];
    const missileLaunches = [];
    const codes = codesIn(text);
    for (const [ids, action, hexes] of tableAfter(text, '### Best Options This Turn')) {
      const unitIds = ids.split(', ');
      const target = pick(hexes.split(', '));
      if (chance(style.idle)) continue;
      if (action === 'air strike') airStrikes.push({ unitIds, targetHexCode: target, targetType: pick(['units', 'urban', 'airport', 'seaport']) });
      else if (action === 'ferry') ferryOrders.push({ unitIds, destination: target });
      else if (action === 'air drop') airDrops.push({ unitIds, destination: target });
      else if (action.includes('ranged')) orders.push({ action: 'ranged_attack', unitIds, targetHexCode: target });
      else orders.push({ action: 'explicit_move', unitIds, destination: target });
    }
    for (const [target, , , , , , , missiles] of missileTargets(text)) {
      if (chance(0.15)) missileLaunches.push({ unitId: pick(missiles.split(', ')), targetHexCode: target });
    }
    for (const [unit, type, destination] of tableAfter(text, '### Units Without Standing Orders')) {
      const to = /^[A-Z0-9]{2}$/.test(destination ?? '') ? destination : pick(codes);
      const order = type === 'air' || type === 'missile' ? { type: 'hold_fire' } : pick([
        { type: 'march', destination: to }, { type: 'march', destination: to, engageEnRoute: true, avoidEnemies: chance(0.5) },
        { type: 'defend', defendHex: to }, { type: 'patrol', waypoints: [to, pick(codes)] }, { type: 'hold_fire' }]);
      if (chance(0.7)) orders.push({ action: 'assign_order', unitId: unit, order });
    }
    const roster = tableAfter(text, '## Unit Status and Threats');
    const ships = roster.filter((row) => row[1] === 'naval' || row[1] === 'air');
    for (const [unit, type, hex] of roster) {
      const ship = ships.find((row) => row[2] === hex);
      if (ship && (type === 'infantry' || type === 'armor') && chance(0.35 * style.noise)) orders.push({ action: 'embark', unitId: unit, navalUnitId: ship[0] });
      if (chance(0.08 * style.noise)) orders.push({ action: 'cancel_order', unitId: unit });
      if (chance(0.1 * style.noise)) orders.push({ action: 'explicit_move', unitId: unit, destination: pick(codes) });
      if (chance(0.05 * style.noise)) orders.push({ action: pick(['disembark', 'transport_move', 'dance']), unitId: unit, destination: pick(codes), navalUnitId: ships[0]?.[0] });
    }
    for (const [unit, , , campaign] of tableAfter(text, '### Campaign Orders')) {
      const to = campaign?.match(/\b([A-Z0-9]{2})\b(?!.*\b[A-Z0-9]{2}\b)/)?.[1];
      if (unit !== '—' && to && chance(0.8)) orders.push({ action: 'assign_order', unitId: unit, order: { type: 'march', destination: to } });
    }
    const queues = tableAfter(text, '### Controlled Hex Queues').filter(() => chance(0.5)).map(([hex, , , , , , types]) =>
      ({ action: 'set_build_queue', hex, unitType: chance(0.95) ? pick(types.split(', ')) : 'zeppelin', count: 1 + Math.floor(random() * 3) }));
    const raises = tableAfter(text, '### Raise Options').filter(() => chance(0.2))
      .map(([hex, , , , , , types]) => ({ action: 'raise_mercenaries', hex, unitType: chance(0.9) ? pick(types.split('; ')).split(' ')[0] : 'armor', count: 1 }));
    const rehires = tableAfter(text, '### Rehire Candidates').filter(() => chance(0.4)).map(([unitId]) => ({ action: 'rehire_mercenary', unitId }));
    const dismissals = tableAfter(text, '### Your Mercenaries').filter((row) => chance(0.15) || (turn === 1 && row[1] === 'naval')).map(([unitId]) => ({ action: 'dismiss_mercenary', unitId }));
    const options = tableAfter(text, '### Operation Options').map((row) => row[0]);
    const active = [...text.matchAll(/^- (campaign|[a-z0-9]+-op\d+): /gm)].map((match) => match[1]);
    const operations = chance(0.6 * style.noise) && options.length > 0 ? [{ action: 'launch', option: pick(options) }]
      : chance(0.25 * style.noise) && active.length > 0 ? [{ action: 'cancel', id: pick(active) }] : chance(0.2) ? [{ action: 'launch', objective: pick(codes), method: pick(['land', 'sea', 'air']) }] : [];
    const others = [...text.matchAll(/^- .*\(([ah]\d)\): Record/gm)].map((match) => match[1]);
    return {
      strategy: `Turn ${turn}: take ${pick(codes)} and hold ${pick(codes)}.`,
      propaganda: `Day ${turn}. ${pick(['Our lines hold.', 'The enemy tires.', 'Forward!'])}`,
      orders: chance(0.5) ? orders : orders.reverse(), airStrikes, ferryOrders, airDrops, missileLaunches,
      callbacks: [pick(['turns(2)', 'unit_destroyed(own)', { event: 'turns', params: { n: 3 } }, { event: 'unit_arrived', params: { unitId: roster[0]?.[0] } }, { event: 'infrastructure_destroyed', params: { targetType: 'urban' } }, { event: 'weather' }])],
      memoryUpdates: [pick([{ action: 'write', key: 'plan', content: `Turn ${turn}: press on.`, tier: 'persistent' }, { action: 'write', key: `note_${turn}`, content: 'Seen.', tier: 'stored' }, { action: 'delete', key: 'plan' }, { action: 'write', key: 'bad key', content: 'x', tier: 'stored' }])],
      productionOrders: [...queues, ...raises, ...rehires, ...dismissals],
      ...(chance(0.2 * style.noise) ? { campaignTarget: pick([...codes, 'nowhere']) } : {}),
      operations,
      posture: pick(style.postures),
      ...(chance(0.4) ? { holdAutomaticFireAgainst: pick([['none'], [], others.slice(0, 1), ['q7']]) } : {}),
    };
  }

  // A mute model never answers with JSON, so its consultation fails after the repair.
  const mute = chance(0.05);
  let rounds = 0;
  return {
    reply(body) {
      const text = body.messages.map((message) => message.content ?? '').find((content) => content.includes('# Current Situation')) ?? '';
      rounds += 1;
      const calls = rounds === 1 && (body.tools ?? []).length > 0 && chance(0.8) ? toolCalls(body, text) : [];
      if (calls.length > 0) {
        return { content: null, tool_calls: calls.map(([name, args], index) => ({ id: `call_${index}`, type: 'function', function: { name, arguments: JSON.stringify(args) } })) };
      }
      if (mute || (rounds <= 2 && chance(0.08))) return { content: 'I will hold the line. No JSON today.' };
      const json = JSON.stringify(envelope(body, text));
      return { content: pick([json, json, json, `Here is my plan.\n\`\`\`json\n${json}\n\`\`\``]) };
    },
  };
}

/** Gives each AI seat the ships, land units, missiles and credits that the match asks for, on its own ports and cities. */
function equip(match) {
  for (const { seat_id: seat } of all("SELECT seat_id FROM seats WHERE kind = 'ai' ORDER BY seat_order")) {
    const held = (column) => values(`SELECT c.h3_index FROM res_s_control c JOIN res_s_infrastructure i ON i.h3_index = c.h3_index
      WHERE c.controller_player_id = ? AND i.${column} > 0 ORDER BY c.h3_index`, [seat]).map(([cell]) => cell);
    const ports = held('seaport_count');
    const cities = held('urban_hex_count');
    for (const [unitType, count] of Object.entries(match.extra ?? {})) {
      const places = unitType === 'missile' ? cities : unitType === 'air' ? held('airport_count') : ports;
      for (let made = 0; made < count && places.length > 0; made += 1) {
        // The first three units of a kind share a port, so that a lift has a force to load.
        createStrategicUnit({ owner: seat, unitType, h3Index: places[Math.floor(made / 3) % places.length], turnNumber: 1, isMercenary: false });
      }
    }
    if (match.loadedMercenaryShip && ports.length > 0) {
      // A commander may not dismiss a mercenary ship that carries a unit.
      const ship = createStrategicUnit({ owner: seat, unitType: 'naval', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      const passenger = createStrategicUnit({ owner: seat, unitType: 'infantry', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, ship]);
    }
    if (match.credits) gameDbOps.run('INSERT OR REPLACE INTO res_s_treasury (player_id, credits) VALUES (?, ?)', [seat, match.credits]);
  }
  gameDb.refreshFogOfWarIntelFromCurrentState();
}

/** Plays one match and returns its steps: the consultations and the turns, in order. */
async function playMatch(match, lines) {
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: MODEL, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = match.levels;
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-'));
  gameDb.openGameDatabaseAtPathForTests(path.join(folder, 't.sqlite'));
  try {
    gameDb.resetGameForNewMatch({
      gameMapId: match.mapId, gameSeed: match.seed, gameSize: match.size, fogOfWarEnabled: match.fog, startMonth: match.startMonth,
      originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, aiOnlyBattles: match.battles ?? 'none', turnLimit: match.turnLimit,
      ...(match.turnLimit ? { victoryRule: 'most_city_hexes_at_turn_limit' } : {}),
      seats: match.homes.map((home, index) => (match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home })),
    });
    openRouter.saveKey('test-key');
    openRouter.setSelectedModel(MODEL);
    const random = createSeededRng(match.seed);
    const groups = openRouter.TOOL_GROUP_REGISTRY.map((group) => group.id);
    equip(match);
    const opening = readTables();
    let stored = opening;
    const steps = [];
    const note = (step) => {
      const now = readTables();
      steps.push({ ...step, changes: changesBetween(stored, now) });
      stored = now;
    };
    let consults = 0;
    let last = { success: true };
    for (let turn = 1; turn <= match.turns; turn += 1) {
      if (match.coup?.turn === turn + 1) {
        // The side that falls next turn plays one turn without a unit, because a commander without units is still consulted.
        gameDbOps.run('DELETE FROM unit_transport_assignments WHERE land_unit_id IN (SELECT id FROM units WHERE player = ?)', [match.coup.from]);
        gameDbOps.run('DELETE FROM units WHERE player = ?', [match.coup.from]);
        note({ step: 'losses', turn });
      }
      const active = () => all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
      for (const seat of active()) {
        const exchanges = [];
        const model = createScriptedModel(random, match.style);
        openRouter.setChatTransportOverrideForTests(async (payload) => {
          const body = payload.body;
          const message = model.reply(body);
          exchanges.push({ body: JSON.parse(JSON.stringify(body)), message });
          return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message, finish_reason: message.tool_calls ? 'tool_calls' : 'stop' }] }) };
        });
        // Every fourth consultation leaves one tool group out, and every seventh is offered the assessment tools that the briefing normally replaces, so that each variant of the prompts is seen.
        const number = consults;
        consults += 1;
        const enabled = groups.filter((group) => number % 4 !== 3 || group !== groups[1 + (Math.floor(number / 4) % (groups.length - 1))]);
        const usePrecomputation = number % 7 !== 2;
        const parameters = PROFILES[number % PROFILES.length];
        capabilities.resetOpenRouterModelCapabilitiesForTests();
        if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
        // The caller adds the campaign and operation events to this list later, so it is written out only at the end.
        const fired = {};
        for (const name of ['evaluateMandatoryOverrides', 'evaluateSubscriptionEvents']) {
          const original = callbackEvaluation[name].original ?? callbackEvaluation[name];
          callbackEvaluation[name] = (...args) => { const rows = original(...args); fired[name] = rows; return rows; };
          callbackEvaluation[name].original = original;
        }
        let answer = null;
        const result = await afterResolution(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), last, {
          modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(enabled), hasKey: () => true,
          requestOrders: async (state, modelId, options) => { answer = await openRouter.requestOrders(state, modelId, { ...options, usePrecomputation }); return answer; },
        }, seat);
        const first = exchanges[0]?.body;
        note({
          step: 'consult', turn, seat, groups: enabled, usePrecomputation, parameters, overrides: fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents,
          consulted: result.consulted,
          ...(first ? {
            prompt: first.messages.map((message) => [message.role, lines.add(message.content)]),
            request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: exchanges.map(({ body, message }, index) => ({
              // The messages that this request added to the one before it.
              added: index === 0 ? [] : body.messages.slice(exchanges[index - 1].body.messages.length).map((row) => ({ ...row, content: row.content === null ? null : lines.add(row.content) })),
              toolChoice: body.tool_choice ?? null, offersTools: (body.tools ?? []).length > 0, hasFormat: body.response_format !== undefined,
              reply: message,
            })),
            answer: { ...answer, wallClockMs: undefined },
          } : {}),
        });
      }
      if (match.coup?.turn === turn) {
        // One side loses every hex it holds to another, so that the turn knocks it out.
        gameDbOps.run('UPDATE res_s_control SET controller_player_id = ? WHERE controller_player_id = ?', [match.coup.to, match.coup.from]);
        note({ step: 'coup', turn });
      }
      const humans = all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'human'").map((row) => row.seat_id);
      for (const seat of humans) {
        const state = gameDb.getGameState();
        const moves = state.units.filter((unit) => unit.player === seat && ['infantry', 'armor', 'naval'].includes(unit.unitType) && random() < 0.6).flatMap((unit) => {
          const to = getValidDestinations(unit, state).filter((cell) => cell !== unit.h3Index).sort(byText);
          return to.length > 0 ? [{ unitId: unit.id, toH3Index: to[Math.floor(random() * to.length)] }] : [];
        });
        const submitted = submitOrders({ movementOrders: moves });
        if (!submitted.success) throw new Error(`The reference refused the human moves: ${submitted.reason}`);
      }
      const humanMoves = values('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY unit_id');
      const orders = await gatherCommanderOrdersForReady({ useEventDriven: true, turnNumber: turn, aiPlanningRunEnabled: true, hasKey: true,
        getGameStateForPlayer: (seat) => gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }) });
      note({ step: 'gather', turn, orders: [...orders], humanMoves });
      const logs = [];
      const run = (action) => {
        const { result, log } = captureRandomDraws(action);
        logs.push(log);
        if (!result.success) throw new Error(`Turn ${turn} failed: ${result.reason}`);
        return result;
      };
      last = run(() => ready(orders));
      const draws = () => logs.flatMap((log) => log.streams.map((stream, index) => [stream.purpose, stream.seed, log.draws.filter(([at]) => at === index).map(([, value]) => value)]));
      if (last.awaitingMeleeDecision) {
        const { meleeDecisionToken } = last;
        last = run(() => resolveMeleeIntercept({ decision: 'ignore', meleeDecisionToken }));
      }
      note({ step: 'turn', turn, draws: draws(), facts: { combatants: last.combatParticipantUnitIdsBySeat ?? {}, removed: last.removedUnitIds ?? [], removedBySeat: last.removedUnitIdsBySeat ?? {},
        destroyed: last.infrastructureDestroyedEvents ?? [], marched: last.hadStrategicMarchResolutionBySeat ?? {} } });
      if (last.gameOver || active().length === 0) break;
    }
    return { match, opening, steps };
  } finally {
    openRouter.setChatTransportOverrideForTests(null);
    gameDb.closeGameDatabaseForTests();
    fs.rmSync(folder, { recursive: true, force: true });
  }
}

/** How the stand-in for a model plays. `idle` is the share of offered actions it leaves out, and `noise` scales its odd and bad rows. */
const BUSY = { postures: ['overland', 'maritime', 'strangle', 'blitz', 'blitz', 'siege'], idle: 0.45, noise: 1 };
const SAILOR = { postures: ['maritime'], idle: 0.97, noise: 0.05 };

const MATCHES = [
  { name: 'europe', mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'], kinds: ['ai', 'ai', 'ai'],
    size: 'small', fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 7001, turns: 12, style: BUSY, credits: 150, loadedMercenaryShip: true },
  { name: 'world', mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa', 'Western Europe'], kinds: ['ai', 'ai', 'ai', 'ai'],
    size: 'medium', fog: true, levels: ['high', 'low', 'high', 'low'], startMonth: 6, seed: 7002, turns: 10, style: BUSY },
  { name: 'islands', mapId: 'caribbean', homes: ['puerto_rico_leeward_islands', 'hispaniola', 'cuba_jamaica_bahamas'], kinds: ['ai', 'ai', 'ai'],
    size: 'large', fog: false, levels: ['low', 'high', 'low', 'high'], startMonth: 9, seed: 7004, turns: 18, style: SAILOR, credits: 60,
    extra: { naval: 4, infantry: 6, armor: 2, missile: 1 }, coup: { turn: 16, from: 'opponent3', to: 'opponent2' } },
  { name: 'with-human', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'],
    size: 'small', fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 1, seed: 7003, turns: 10, turnLimit: 30, style: BUSY },
];

/** Writes one golden file and returns its manifest entry. */
function write(name, rows) {
  const text = rows.map((entry) => `${JSON.stringify({ args: entry })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

async function main() {
  if (process.env.AGENT_WARS_DISABLE_TALK !== '1') throw new Error('The reference still has messages on');
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  const lines = createLineTable();
  const only = process.env.ONLY;
  for (const match of MATCHES.filter((row) => !only || row.name === only)) {
    const started = Date.now();
    const { opening, steps } = await playMatch(match, lines);
    files[match.name] = write(match.name, [{ match, opening }, ...steps]);
    console.error(match.name, steps.length, 'steps', Date.now() - started, 'ms');
  }
  files.lines = write('lines', lines.lines);
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
  fs.rmSync(userData, { recursive: true, force: true });
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
```

# Appendix B: `reference/recordings/extract-recorded-operations.cjs`

```js
// Extracts the AI's operations from full-detail saved matches: their units, ships, hexes and turns. It reads no prompt, reply, message or plan text.
// Run it in a compiled copy of the reference, which holds h3-js.
// Usage: node extract-recorded-operations.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');
const { latLngToCell } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

const [output, ...matches] = process.argv.slice(2);
const STRATEGIC_RESOLUTION = 1;
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** Turns one recorded table, which is a column list and rows, into objects. */
const table = (tables, name) => tables[name].rows.map((row) => Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

/** Keeps the fields of one operation that name units, ships, hexes, turns and its stage. */
const operationFacts = (operation) => ({
  id: operation.id, method: operation.method, purpose: operation.purpose ?? null, phase: operation.phase, source: operation.source,
  objective: operation.objectiveH3, muster: operation.musterH3, landing: operation.landingH3, units: operation.unitIds, carriers: operation.carrierIds,
  launchedTurn: operation.launchedTurn, phaseTurn: operation.phaseTurn, minGroundUnits: operation.minGroundUnits ?? null,
  sailWatch: operation.sailWatch ?? null, landingRepicked: operation.landingRepicked === true,
});

/** Reads the stored operations of every seat from a recorded state. */
function operationsOf(tables) {
  const row = table(tables, 'game_config').find((entry) => entry.key === 'operations');
  const stored = row ? JSON.parse(row.value) : {};
  return Object.keys(stored).sort(byText).map((seat) => [seat, stored[seat].map(operationFacts)]);
}

/** Reads the kind and target hex of the standing orders of the units that an operation uses. */
function ordersOf(tables, unitIds) {
  return table(tables, 'standing_orders').filter((row) => unitIds.has(row.unit_id)).map((row) => {
    const params = JSON.parse(row.params);
    const target = params.destination ?? params.defendHex;
    return [row.unit_id, row.order_type, target ? latLngToCell(target[0], target[1], STRATEGIC_RESOLUTION) : null, row.status];
  }).sort((left, right) => byText(left[0], right[0]));
}

/** Reads the units aboard a carrier. */
const cargoOf = (tables) => table(tables, 'unit_transport_assignments').map((row) => [row.land_unit_id, row.naval_unit_id]).sort((left, right) => byText(left[0], right[0]));

/** Compares the last state of each turn's planning with the first state of the next turn. */
function extract(file) {
  const db = new DatabaseSync(file, { readOnly: true });
  const states = db.prepare("SELECT turn_number, payload FROM match_records WHERE record_type = 'state' AND scope = 'strategic' ORDER BY record_id").all()
    .map((row) => ({ turn: row.turn_number, tables: JSON.parse(zlib.inflateSync(row.payload).toString('utf8')).tables }));
  db.close();
  const rows = [];
  for (let index = 1; index < states.length; index += 1) {
    const [before, after] = [states[index - 1], states[index]];
    if (after.turn !== before.turn + 1) continue;
    const stored = operationsOf(before.tables);
    const next = operationsOf(after.tables);
    const units = new Set([...stored, ...next].flatMap(([, operations]) => operations.flatMap((operation) => [...operation.units, ...operation.carriers])));
    rows.push({ args: { turn: before.turn }, result: { before: stored, after: next, ordersBefore: ordersOf(before.tables, units), ordersAfter: ordersOf(after.tables, units), cargoBefore: cargoOf(before.tables), cargoAfter: cargoOf(after.tables) } });
  }
  return rows;
}

const files = {};
fs.mkdirSync(output, { recursive: true });
for (const match of matches) {
  const [name, file] = match.split('=');
  const rows = extract(file);
  const text = rows.map((row) => `${JSON.stringify(row)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  files[name] = { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ files }, null, 2)}\n`);
```
