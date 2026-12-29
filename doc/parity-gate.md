# Core Parity Gate Evidence

This document holds the evidence for the core parity gate (G3 in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)). The gate has six criteria. Each one names the tests or runs that prove it, its latest result, and what it leaves out.

## Status

**Passed** on December 19, 2026, on top of commit `483d53e`, by the user's decision. Each of the six criteria has its evidence below, the run with a real model included, and every row of Known Mismatches has a reason.

From this date the C# engine is first authority on rules and mechanics, as [README.md](README.md) says. Until then the reference at tag `v3.10.3` was.

| Criterion | Evidence |
|---|---|
| 1. Recorded turns and exported results | The golden suites over `reference/` and `WholeRecordingTests` over both private recordings, with the mismatches listed under Known Mismatches |
| 2. H3 against h3-js | The golden set, 40 of 40 |
| 3. AI-only matches | The matrix of 50 matches, `ManySeatRunTests`, and the run of seven matches with a real model, which is recorded below |
| 4. Save, load and finish | Every comparison from a saved point, with the model-led and battle runs. For a message draft written before the AI sides have planned, only the final state is compared |
| 5. All-human matches | The matrix of ten matches, and `ManySeatRunTests` |
| 6. Hidden state over sockets | The checks with real play, the extra rules, and the two runs that differ only in hidden facts, in process and over sockets, with the views that the pair comparison cannot pair read alone |

### What Has Run, and What Has Not

When the gate was declared, the evidence was the targeted checks that each criterion names. The reviews of the branch had not run, and neither had the full test suites of the solution.

Both have run since, on December 19, 2026, on Windows. The reviews found the faults that the next section lists. After their fixes, everything that the pull request checks run passed on one machine:

| Check | Result |
|---|---|
| `dotnet test AgentWars.slnx`, the `TwoProcess` tests included | 5,001 passed, 0 failed, 3 skipped |
| `python -m tools.generated_packs verify` | Every pack matches |
| The unit tests of `tools/tests` and the five pipelines | 378 passed, 0 failed |
| `python tools/check_scene.py`, which the pull request checks leave out | Passed |

The three skipped tests read or write private or sample recordings, and run only when a variable names a folder or a copy. Two of them are the whole recordings of criterion 1, which passed on their own.

The pull request checks themselves, on their Windows and Linux machines, have no result recorded here yet.

### Found After the Declaration

The reviews found five faults in what the criteria cover. Each is fixed, and each has a test:

| Fault | Criterion | Test |
|---|---|---|
| A prompt listed the battle broadcasts of one turn by beat number, so two battles in one turn mixed their beats. They now stand in the order they were written, as in the reference | 1 | `BroadcastsRulesTests` |
| After a player left the battle that opened the turn, while an AI side still planned, the file held the turn's talks without that side's plan. A load then stored its messages twice | 4 | `OpeningTalkSaveTests` |
| A load of a file that held the talks and only some of the plans started a second round of talks | 4 | `OpeningTalkSaveTests` |
| When the stored copy could not take a player's exit from that battle, the file held the talks without the plans. No real match is known to have reached this | 4 | `OpeningTalkSaveTests` |
| A `turn_plans` or `consult_basis` value with a missing or repeated part failed later in the load. The file is now refused as damaged | 4 | `TurnPlansConfigTests`, `ConsultBasisConfigTests` |

The matrices, the whole recordings and the full suites ran again after these fixes. The run with a real model was not repeated then, so it used the code from before them. Three of its matches were played again later on the corrected rules (**Run Again on the Corrected Rules**).

### After the Network Work Merges

The network work merged second, on December 21, 2026, and ran the checks again. The bug fixes merged after it. What to Run Again, at the end, lists the checks with their results.

## Criteria

### 1. Recorded Turns and Exported Results

**Read as:** the verification suite passes for every turn of the recorded matches and every exported result, or each remaining mismatch is documented and explained below.

**Proven by:** the golden tests over `reference/`, which cover:

- The scenarios and the strategic rules.
- The 87 turns of combat draws, and the 27 recorded, 60 combat and 30 sealift turns compared whole.
- The 50 turns of `ai-rules`, and every strategic and talk prompt.
- Battles, battle prompts and the recorded replay.
- Fog, routes, orders and agreements.

Two more tests play matches on from their own states:

- `TurnParityTests.AnExportedMatchPlaysTheSameTurns` plays three exported matches.
- `BattleMatchPlayedThroughTests` plays the three matches with battles from the opening to the end, without taking a state from the file. They hold 62 strategic and 95 battle consultations, 75 talks, 22 turns, and 13 battles of 42 beats. Orders, replies, talk results, draws and beats come in file order, and every table is compared after every step. `BattleMatchEventTests` compares the triggers of every evaluation.

The tests for whole private recordings run only when their variables name a copy ([Whole Recordings](#whole-recordings)).

#### What the Comparisons Cover

- **Consultations.** Every exported consultation is replayed from the exported tables. The port's prompt, tool results, parsed answer and tables after it are compared with the reference's.
- **Whole turns.** The turns of `ai-rules` and `talk-rules` are compared on every table of `AiComparison`, in both directions. That includes:
  - The standing orders, with each route's waypoint index, turns remaining and next move.
  - The commander config, where every key is compared or named in a list of exclusions that has a reason.
  - The seat facts: knockout reason, doctrine, nickname and phase.
  - The sight cue memory, on every turn.
- **Battle consultations.** The replay compares every table, the battle broadcasts of `propaganda` and the tables after the one failed call included.

Every comparison function has a test that changes one value and shows that the difference is reported: `ExportedExitTests`, `ExportedBeatAfterTests`, `ExportedSlotEditTests`, `AiComparisonCanFailTests` and `BattleConsultationReplayTests`.

#### Latest Result of Criterion 1

- **Whole recordings.** `WholeRecordingTests` read every turn of both private recordings (fog off and fog on) on December 19, 2026, on the code after the reviews: 2 passed, 0 failed, 11 seconds. They passed again on December 21, 2026, on the code with the network play work and the bug fixes: 2 passed, 10 seconds.
- **The golden suites** over `reference/` passed in the full run of the solution on the same code, as part of `AgentWars.Core.Tests`.

### 2. H3 Against h3-js

**Read as:** pocketken.H3 matches h3-js on the golden set, or every mismatch has a verified workaround.

**Proven by:** `GoldenCoverageTests`, the tests beside it, and `HexRangeTests`. All 18 functions of the golden set pass. Coordinates are compared to 1e-9 degrees and cells exactly. Four library differences are fixed in the port, and one h3-js bug is copied (**Hex Geometry as Built** in [architecture-v1.md](architecture-v1.md)).

**Latest result:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Geometry"` passed 40 of 40 on December 18, 2026, at the commit that adds this document, and the full run of December 19 includes these tests.

### 3. AI-Only Matches

**Read as:** the console runner completes AI-only matches on the global map and on at least five regional maps with two to four sides, and with five and six sides on the global map and on one region that allows six. Scripted commanders finish all of them first. The final run uses a real, inexpensive model after the user's go-ahead.

**Proven by:** `MatchRunnerTests.LocalModePlaysTenTurns`, `HostSessionSeatListTests`, `ModelMatchTests` and `ManySidesSessionTests`, the matrix `python -m tools.play_matrix ai`, `ManySeatRunTests`, and the run with a real model below.

**Latest result:** `python -m tools.play_matrix ai` on December 19, 2026, on the code after the reviews: 50 runs, 50 passed, 0 failed, 80 tactical battles fought. The run at commit `26cfb75`, before the reviews, had the same number of battles in every row. Every run played 20 turns with scripted commanders, `--ai-only-battles random`, seeds 1 and 2, with no model option and no key in the environment, and ended with a file that holds the next turn's open state and no consultation record. The global map ran with two to six seats, and Western Europe, the Caribbean, Eastern Asia, Southern Africa and Western Asia North with two to four. Southern Europe, which takes six, ran with two to six. A match that ends by a victory rule is played by `ManySeatRunTests.AMatchEndsByItsVictoryRule`. The run with a real model is recorded below.

| Map | Seats | Seed | Turns | Battles | Seconds | Result |
|---|---|---|---|---|---|---|
| global | 2 | 1 | 20 | 0 | 11 | pass |
| global | 3 | 1 | 20 | 0 | 11 | pass |
| global | 4 | 1 | 20 | 0 | 11 | pass |
| global | 5 | 1 | 20 | 11 | 17 | pass |
| global | 6 | 1 | 20 | 11 | 21 | pass |
| western_europe | 2 | 1 | 20 | 1 | 14 | pass |
| western_europe | 3 | 1 | 20 | 0 | 14 | pass |
| western_europe | 4 | 1 | 20 | 0 | 13 | pass |
| caribbean | 2 | 1 | 20 | 0 | 7 | pass |
| caribbean | 3 | 1 | 20 | 0 | 7 | pass |
| caribbean | 4 | 1 | 20 | 0 | 7 | pass |
| eastern_asia | 2 | 1 | 20 | 0 | 8 | pass |
| eastern_asia | 3 | 1 | 20 | 1 | 9 | pass |
| eastern_asia | 4 | 1 | 20 | 0 | 8 | pass |
| southern_africa | 2 | 1 | 20 | 1 | 8 | pass |
| southern_africa | 3 | 1 | 20 | 1 | 8 | pass |
| southern_africa | 4 | 1 | 20 | 1 | 8 | pass |
| western_asia_north | 2 | 1 | 20 | 0 | 7 | pass |
| western_asia_north | 3 | 1 | 20 | 0 | 8 | pass |
| western_asia_north | 4 | 1 | 20 | 0 | 8 | pass |
| southern_europe | 2 | 1 | 20 | 0 | 9 | pass |
| southern_europe | 3 | 1 | 20 | 0 | 10 | pass |
| southern_europe | 4 | 1 | 20 | 2 | 13 | pass |
| southern_europe | 5 | 1 | 20 | 5 | 15 | pass |
| southern_europe | 6 | 1 | 20 | 5 | 16 | pass |
| global | 2 | 2 | 20 | 0 | 15 | pass |
| global | 3 | 2 | 20 | 0 | 17 | pass |
| global | 4 | 2 | 20 | 0 | 16 | pass |
| global | 5 | 2 | 20 | 11 | 23 | pass |
| global | 6 | 2 | 20 | 11 | 22 | pass |
| western_europe | 2 | 2 | 20 | 0 | 10 | pass |
| western_europe | 3 | 2 | 20 | 0 | 10 | pass |
| western_europe | 4 | 2 | 20 | 0 | 10 | pass |
| caribbean | 2 | 2 | 20 | 0 | 7 | pass |
| caribbean | 3 | 2 | 20 | 0 | 7 | pass |
| caribbean | 4 | 2 | 20 | 0 | 7 | pass |
| eastern_asia | 2 | 2 | 20 | 0 | 7 | pass |
| eastern_asia | 3 | 2 | 20 | 1 | 9 | pass |
| eastern_asia | 4 | 2 | 20 | 2 | 11 | pass |
| southern_africa | 2 | 2 | 20 | 1 | 9 | pass |
| southern_africa | 3 | 2 | 20 | 1 | 13 | pass |
| southern_africa | 4 | 2 | 20 | 1 | 15 | pass |
| western_asia_north | 2 | 2 | 20 | 0 | 13 | pass |
| western_asia_north | 3 | 2 | 20 | 0 | 13 | pass |
| western_asia_north | 4 | 2 | 20 | 0 | 10 | pass |
| southern_europe | 2 | 2 | 20 | 1 | 10 | pass |
| southern_europe | 3 | 2 | 20 | 1 | 10 | pass |
| southern_europe | 4 | 2 | 20 | 6 | 19 | pass |
| southern_europe | 5 | 2 | 20 | 3 | 12 | pass |
| southern_europe | 6 | 2 | 20 | 2 | 10 | pass |

#### The Run With a Real Model

Played on December 19, 2026 at commit `05d9071`, from a copy of the program in a scratch folder, so nothing was built during a match.

- **The model** was `google/gemini-3.5-flash-lite` on the cheapest provider sort. Its list price was $0.30 for a million tokens in and $2.50 for a million out.
- **The matches** had only AI seats, with `--full-detail on`. Every match is a new start with seed 1, and none was played twice.
- **The consultation mode** was `--consult every-turn`, except in match 3, which ran in the default mode.

| # | Map | Sides | Turns | Options | Calls | Tokens in | Tokens out | Cost (USD) | Wall time (s) | Outcomes |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | maghreb | 2 | 4 | every-turn | 16 | 162,810 | 5,400 | 0.0365 | not timed (30 s of calls) | 8 of 8 orders and 8 of 8 talks finished |
| 2 | western_europe | 3 | 6 | every-turn, AI-only battles balanced, beat limit 20 | 152 | 1,157,600 | 40,032 | 0.2848 | 124 | 76 of 76 orders and 76 of 76 talks finished (18 strategic and 58 in battles) |
| 3 | global | 6 | 6 | events (default) | 72 | 867,040 | 37,569 | 0.2349 | 51 | 36 of 36 orders and 36 of 36 talks finished |
| 4 | global | 4 | 4 | every-turn | 32 | 334,122 | 14,167 | 0.0823 | 30 | 16 and 16 finished |
| 5 | eastern_asia | 4 | 4 | every-turn | 32 | 390,958 | 23,966 | 0.1231 | 33 | 16 and 16 finished |
| 6 | caribbean | 3 | 4 | every-turn | 24 | 239,412 | 8,221 | 0.0477 | 22 | 12 and 12 finished |
| 7 | southern_africa | 3 | 4 | every-turn | 24 | 247,692 | 12,777 | 0.0674 | 27 | 12 and 12 finished |
| | Total | | | | 352 | 3,399,634 | 142,132 | 0.8767 | | |

##### What the Run Cost

The match files add up to $0.8767, and the key's own usage rose by the same $0.8767 over the seven matches. The estimate beforehand was about $1.50 for 380 calls.

The recorded cost is lower than the list price. The tokens above times the list price give $1.38, so the recorded cost is about 0.64 of that, and between 0.52 and 0.70 in each match. Why it is lower was not examined.

##### What Happened in the Matches

- **Each run** exited with 0 and played all its turns. `figures` shows a consultation of every living seat on every turn, in match 3 as well. Every consultation finished in one round with no tool call. None timed out or failed.
- **A battle led by a model.** Match 2 played three battles of 11, 12 and 8 beats. A fourth was offered as the run ended and was left with no beat. The two led parties of the three were consulted 58 times, each with its talk.
- **Nothing private.** The console logs hold no key, prompt or reply (their longest line is 206 characters). A search of every match file for the start of an OpenRouter key found none. Each file holds one `consultation_exchange` record for each consultation: 16, 152, 72, 32, 32, 24 and 24. The match files stay on the owner's computer.
- **Time.** A call took 1.4 to 2.6 seconds on average. Costs and times depend on the model, so they are recorded without judgment.

##### Prompt Sizes Against the Recorded Matches

Another model led the recorded matches. The tokens in for one call were:

| Call | This run | Recorded matches |
|---|---|---|
| Strategic orders, average of each match | 17,000 to 21,000 | 13,200 to 14,500 |
| Talk | 1,500 to 3,900 | 3,400 to 3,500 |
| Battle orders | About 9,800 | About 6,700 |

The strategic prompt grows by about 700 to 1,000 tokens a turn (18,056 on turn 1 to 21,807 on turn 6 in match 3). The largest prompts, 23,000 tokens and more, came on turns 5 and 6, so a strategic prompt is over half as large again as a recorded one only late in a match. There were no tool rounds to add to them.

**The port sends no more text than the reference for the same state.** This was checked without a model call:

- **Strategic messages.** The tests compare every message of the first request of the 140 exported consultations letter for letter (`ConsultationReplayTests`).
- **Tools and response format.** For the 113 consultations that offer tools, the tool list (`ToolCatalogTests`) and the response format (`AnswerFormatTests`) are compared as text. The rest of a request, such as the model and the token limit, is about 50 characters.
- **Strategic sizes.** The messages of the reference's own exports average 61,000 to 68,000 characters in the four matches, with 9,200 to 9,600 more for the tools and the response format. At four characters a token that is about 18,000 to 19,000 tokens, close to this run.
- **Battle sizes.** The messages of the 21 exported battle consultations average 36,100 characters, with 3,900 for the tools and 1,100 for the response format, or about 10,000 tokens. The messages (`BattleConsultationReplayTests`) and the tools (`ExportedBattleToolTests`) are compared with the reference's text. The battle response format is not.

So nothing is added or repeated. What remains of the gap comes from the maps and states of the matches, and from how another model counts tokens.

##### What the Run Proves

A real model can lead every side of a short match on these maps. The host and the consultation loop handle its replies without a fault, and a model can lead the parties of a tactical battle.

It doesn't prove that a match with a model ends in a victory, or that the model plays well.

##### Run Again on the Corrected Rules

The corrected rules change what an AI commander is told: it plans with only the enemy units in sight, and its drops, ferries and battle boardings changed. So the first three matches were played again on December 21, 2026 at commit `065691a`, with the same model, provider sort, seed and options, from a copy of the program in a scratch folder. The public model list gave the same list price before the run.

| # | Map | Sides | Turns | Options | Calls | Tokens in | Tokens out | Cost (USD) | Wall time (s) | Outcomes |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | maghreb | 2 | 4 | every-turn | 16 | 167,984 | 7,027 | 0.0451 | 30 | 8 of 8 orders and 8 of 8 talks finished |
| 2 | western_europe | 3 | 6 | every-turn, AI-only battles balanced, beat limit 20 | 100 | 829,892 | 33,851 | 0.2217 | 98 | 50 of 50 orders and 50 of 50 talks finished (18 strategic and 32 in battles) |
| 3 | global | 6 | 6 | events (default) | 72 | 928,742 | 36,384 | 0.2570 | 54 | 36 of 36 orders and 36 of 36 talks finished |
| | Total | | | | 188 | 1,926,618 | 77,262 | 0.5238 | | |

The wall time runs from the match file's creation to the console's last line. The key's own usage rose by the same $0.5238.

Each run exited with 0 and played all its turns, and every consultation finished in one round with no tool call. Match 2 played two battles, of 9 beats, which ended by elimination, and 8 beats, which ended quiet, and its two led parties were consulted 16 times each, with a talk each time. The console logs hold no key, prompt or reply (their longest line is 206 characters), and no OpenRouter key prefix is in any match file, in its bytes or in its decompressed records. The files hold 16, 100 and 72 `consultation_exchange` records.

### 4. Save, Load and Finish

**Read as:** from the open turn or beat of any saved state, the same player orders and the same recorded AI replies give exactly the same final state, and loading itself changes nothing.

A load drops unresolved orders and plans afresh by design. In a turn that opens with a battle, the match file also keeps the AI sides' plans, so a load there asks nobody again and applies no hire or build twice. [save-files.md](save-files.md) describes what a load brings back.

**Proven by:**

- **Loads in general:** `SavedMatchTests`, `HumanBattleLoadTests`, `LoadedModelMatchTests`, `SessionKeeperTests`, `PlanningBaseTests`, `BattlePlanningTests`, `LoadRunTests`, `HandoverLoadTests` and `FullDetailTests.RecordedDrawsPlayBackToTheSameState`.
- **The kept plans:** `TurnPlansTests`, `TurnPlansLoadTests` and `TurnPlansPrivacyTests`.
- **A player who leaves the battle that opened the turn:** `OpeningTalkSaveTests`.
- **Whom a load asks:** `LoadedConsultBasisTests`.
- **The comparison from every saved point:** `ResumedMatchTests`, `ResumedBattleTests` and `ResumedModelMatchTests`, below.

#### The Comparison From Every Saved Point

The `Resumed` tests play a match once with every random draw kept, and write its file as it stood after each stored write. They load that file and play on with the same player and the same draws. Then they compare the final state, every state table and the random draws that the loaded run took.

They cover:

- Scripted commanders, and a human match with queue, hire and standing-order edits.
- An AI-only battle, and a human battle, both from the offer and from a battle that the player starts from the map.
- A file that a loaded run wrote, loaded again inside a battle.
- Led seats that a replaying call answers from the consultation log.

**The replaying calls** (`ReplayedModelCalls`) answer a request only when it is word for word in the log. They report the seat, label, line and column of the first difference, and every logged exchange of the open turn or beat that was not asked.

**The allowed differences.** `ResumeDifferences.Allowed` lists, with a reason, each difference that loading causes on purpose: the match ID, the lost-unit and taken-hex counts of the first statistics record after a load, one more load record, and the surrogate row numbers of four tables.

**Stored states around battles.** Every battle run checks that each stored state is in planning, that no turn number goes back, and that the match played at least two turns past its last battle, so a lost battle note or queue shows. No state falls between the pause of a held turn and its end, because the keeper writes nothing while a turn is held (`SessionKeeperTests.NothingIsStoredWhileOffersAreOpenOrBeforeTheTurnEnds`). The human runs fight only the offers of the first turn, because a contested hex is offered again every turn.

#### Loads of a Model-Led Match

The led seats of `ResumedModelMatchTests` give real orders (moves, standing orders, strikes, queues, hires, memory writes and callbacks). They call a tool, answer unreadably once, fail once, talk, and offer and end an agreement. The test asserts that each of those happened in the first run (`ModelRunFacts`).

The consultation mode that waits for events is played with standing orders, so a seat is skipped on a later turn. A human's draft written during planning and two battles with led parties are loaded too.

#### Whom a Load Asks

The match file keeps what decides whom to consult, in the key `consult_basis`: the facts of the last turn (who marched, fought or was seen) for each led seat, and the led parties that the open battle's next beat leaves alone. A load therefore asks exactly the seats and parties that the uninterrupted match asks. The comparison loads every stored state, also those of a turn or a beat where a seat or party was skipped.

`LoadedConsultBasisTests` loads such a state with planning off, presses Start, and counts the models asked, with the key and without it. A seat that changes hands at a load is asked, and a file without the key asks every led seat.

#### Faults Found and Fixed

- **Battle notes kept twice.** A loaded match kept its waiting battles and the notes of an open battle in its state as well as in the host's queue and notes, so its state differed from a match that was never loaded. `SessionRestore` now hands both to the host only.
- **A load after the talks of a turn,** a fault of the test harness and not of the host. `ADraftWrittenDuringPlanningResumes` failed about 1 time in 25.
  - **The cause:** a load during planning plays the turn's talks again, and the draws of agreement limits that the first run took for them are in the file already. The harness handed the loaded run only the draws after the end of the file, so the loaded run ended the talks differently. A real match draws these numbers afresh from an unseeded source, so only a test with full detail can compare them.
  - **The fix:** for a state of a planning turn, the harness counts the draws from the end of the write that opened the turn. `ADraftWrittenAfterTheLedSeatsPlannedResumes` makes the order happen in every run. It failed at 11 of the 15 writes before the change, and passes with it.
- **Messages doubled by a load,** found after the declaration. The players of the comparison never leave a battle while the AI sides plan and never take a plan away, so it missed both cases in Found After the Declaration. The file now keeps the state from before the talks until every asked side has answered, and a load that brings plans back starts no second round of talks. `OpeningTalkSaveTests` failed in all four of its cases before the changes and passes with them.

#### Limits of Criterion 4

- **One rare case opens a battle again.** When a player leaves the battle that opened the turn while an AI side still plans, the battle must also end in the stored copy of the state from before the talks. If the battle functions fail on that copy alone, the file keeps the copy with that battle open until every side has answered. A load in that time brings the battle back, and no message is doubled (`OpeningTalkSaveTests.ACopyThatRefusesTheExitStaysInTheFile`). No real match is known to have reached this case.
- **Planning is off in the client after a load,** so the criterion holds there once Start is pressed and before any order is given (`LoadedModelMatchTests` covers the off state).
- **A seat that changes hands at a load** is not compared, because a handover changes the match by design.
- **A message draft written before the AI sides have planned** is compared only in the final state (`ADraftWrittenDuringPlanningResumes`). After the load the led seats plan with the draft in the state, while the first run asked them before it was written, so a prompt could differ by design. A draft written after they have planned is compared in full.
- **The console's `--load` of a model-led match** is covered by `LoadRunTests`, whose scripted model server replies from a queue, so it does not compare the questions with a log.

#### Latest Result of Criterion 4

- All 78 tests of the `Saving` namespace passed on December 19, 2026, on the code after the reviews. They include the `Resumed` tests, `OpeningTalkSaveTests` and the tests of the kept plans.
- At commit `f5f7b92` on the same day, `ADraftWrittenDuringPlanningResumes` and `ADraftWrittenAfterTheLedSeatsPlannedResumes` passed in 10 rounds of five test programs side by side (50 of 50).

### 5. All-Human Matches

**Read as:** matches finish with every number of scripted players from two to six, on the global map and on one region that allows six, with no key and no model call.

**Proven by:** `LocalModePlaysTenTurns("hh")` and `ModelMatchTests.AMatchOfHumansOnlyMakesNoRequestEvenWithAKey`, the matrix `python -m tools.play_matrix humans` and `ManySeatRunTests`.

**Latest result:** `python -m tools.play_matrix humans` on December 19, 2026, on the code after the reviews: 10 runs, 10 passed, 0 failed. Every run played 10 turns with scripted human players on the global map and on Southern Europe with two to six seats, with no key and no model call. `ManySeatRunTests` plays the same with a server that must receive no request.

| Map | Seats | Seconds |
|---|---|---|
| global | 2 to 6 | 10 to 13 |
| southern_europe | 2 to 6 | 6 to 10 |

### 6. Hidden State Over Sockets

**Read as:** with the real game state, a three-seat match runs over the socket transport and no client receives another seat's hidden state.

**Proven by:** `HiddenStatePlayTests`, `HiddenStateDifferenceTests` and `HiddenStateBattleDifferenceTests`, described below. `NoClientReceivesAnotherSeatsUnitsOverSockets` and, in process, `NoClientReceivesAWordItMayNotRead` check less than the criterion asks.

#### Checks With Real Play

`HiddenStatePlayTests` plays three human seats on Western Europe for eight turns, with fog on and off, in process and over sockets (through `ITestTopology`). The seats give real orders, with a battle between two of them, build queues, hires, a standing order and a direct message from each seat to another.

`HiddenStateCheck` reads every message that each client received as encoded text, without cutting sections out. It takes the allowed unit IDs from the host's own stored states (the seat's intel and the losses of its reports), and finds:

- The ID of another seat's unit that the seat may not know.
- The credits of another human. Each seat starts with an amount that no other has, and every later value is followed through the states.
- A direct message between two other seats.

`HiddenStateCheck.PublicFields` lists the fields of `SeatSummary` and `SeatCityCount` that go to every client, and a reflection test fails with the exact edit when a field is added.

#### More Rules on the Same Match

`HiddenStateRules` reads the same match for four more rules:

- **Facts about a unit.** Cargo, a carrier, units aboard, the mercenary mark, a standing order or a next move of another seat's unit must not stand in any object that names that unit. The exception is the birth record, which a seat that sees a unit receives by design.
- **Playbacks.** Each turn playback is compared with the seat's sight before and after the turn (`PlaybackLeaks`, the host tests' own version of `PlaybackKnowledge` in `AgentWars.Core.Tests`).
- **Battles.** A seat that is not in the battle and never sees its hex receives only notices, at most a start and an end for each battle. With fog on, the test asserts that seat 3 is such a seat.
- **Statistics.** During the match no client receives the statistics rows or the taken hexes of another human.

The host sends the whole history again at the end of a match, and what it reveals then is by design. `HiddenStateCheck.BeforeTheEnd` cuts the messages and the statistics there, so every message before that point counts.

`NoHumanReceivesWhatAModelWasToldOrWrote` plays two humans and an AI seat that a fake model leads. No human may receive the model's memory, a heading that only its prompt holds, or the word that the other human wrote to it.

Each rule has a made-up message that breaks it, so a test shows that it can fail (`TheNewRulesFindWhatAMadeUpMessageLeaks` for the rules of this section).

#### Two Runs That Differ Only in Hidden Things

`HiddenStateDifferenceTests` plays the same match twice from the same opening and seed, with three human seats and one seat acting at a time, seat 3 first. In the second run these hidden things of seat 3 differ:

- Its credits, a message draft to seat 1, a doctrine and a memory entry.
- With fog on, also one more unit on its own hex with a standing order, and stored points on its home hex. With fog off the unit is public, so all three are left out.

Seats 1 and 2 must receive the same text until the playback of the first turn, with fog on and off, in process and over sockets. Seat 3's own text must differ, which proves that the change took effect.

`HiddenStateBattleDifferenceTests` does the same for two battles with fog on: one between seats 1 and 2 with seat 3 outside, and one between seats 1 and 3 where seat 3 commits a move in the second run and nothing in the first. The clients are read up to a refused stale request, which arrives after everything the host sent before it, and before the beat resolves.

#### How the Two Runs Are Paired

A client's queue keeps one unsent view and lets a newer view take its place. So how many views a client receives, and whether a view stands before or after the turn's playback, depends on how fast the host's writer runs. Two equal runs can differ in both, with no difference in any text.

`HiddenStateRecord` therefore compares in two ways:

- **Every message that is not a view** is compared exactly and in order.
- **Views** are sorted by the moment that they show: the turn, the phase and every seat's phase. The moments that both clients received must come in the same order and may not each hold a view that the other lacks. At least three must be shared.

A view that has no partner in the other run is read alone (`HiddenStateRecord.UnpairedViews`). `HiddenStateCheck.MarkLeaks` looks in it for the marks of the facts that the second run changed: seat 3's credits, its draft, its memory entry and the entry's name. Seats 1 and 2 may receive none of them.

One test puts a mark into an unpaired view of each kind and expects it to be found. Another puts one extra field into a copy of a message and expects the comparison to name it.

#### Limits of Criterion 6

- **Other seats' queues, hires and standing orders** are followed only through the facts about units and through the two runs, and not by marker numbers of their own.
- **A hire order and a build queue of seat 3** are not changed in the second run. They would put a new unit on the map at resolution and shift what the other seats see for a legitimate reason.
- **An unpaired view** is searched for the marks only. That it equals what the other run would have sent at that moment is not proven. A hidden fact that is not one of the marks is judged by the rules above. Every view is built by the same code.
- **The draft is left out of the battle runs,** because the host delivers it when the turn starts to resolve, which is before the battle.
- **The strategy of an AI seat** is not a marker, because every human client receives the AI sides' strategy notes by design.

#### Latest Result of Criterion 6

`HiddenStatePlayTests`, `HiddenStateDifferenceTests`, `HiddenStateBattleDifferenceTests` and `HiddenStateRecordTests` passed on December 19, 2026. The last three, with the check of unpaired views, are 13 tests and took 5 seconds. 18 runs of the classes side by side on one machine passed too. All four passed again in the full run after the reviews.

## Corrected Rules

Milestone G8.2 fixed the 16 bugs that the port had copied from the reference ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port). Entry 17 is a rule that the owner changed on purpose on December 24, 2026, so that an AI commander talks to the human it fights in a battle, as it does on the world map ([commander-messages.md](commander-messages.md), the bullet Who may be written to). Entries 18 and 19 are prompt changes that the owner made on purpose on December 28, 2026, after a match in which a model-led side never queued production: the production table no longer says a hex with an empty queue is building, and every orders reply must carry `productionOrders`. Entry 20 is a change that the owner made on purpose on December 29, 2026: every orders reply must also carry the other lists whose empty value changes nothing, whenever the reply offers them. A corrected rule no longer gives the reference's results, so each parity test that meets one compares in one of two ways, and neither lowers the number of cases compared:

- **By input.** The test gives the port the reference's old input, such as the Electron origin table or the raw number of the old anti-air shot, and the result is compared in full.
- **By a list.** The test lists each difference in advance, from the plan, before it runs the comparison, and checks the list both ways, as a multiset: a listed case that stops differing fails, and so does a case that differs and is not listed (`NamedDifferences`). A case is never added to a list because it fails.

| Entry | How it is compared | Test | Count |
|---|---|---|---|
| 1 Origin bonus on a regional map | By input | The parity tests with `ElectronOriginMaps` | The 13 cases that failed without it are equal with it |
| 2 Acclimation tags of a destroyed defender's shot | By a list | `ReplayedTurnTests`, `RecordedTurnTests` | 5 anti-air dice, one of which now hits |
| 3 Anti-air fire at an air drop | By input | The exported and recorded turns with `CertainDropFire` | 74 certain hits |
| 4 A refused move leaves a unit aboard | By a list | `ExportedSealiftTurnTests`, the exported consultations | 106 units kept aboard, 2 cargo rows |
| 5 A Neutral ship's landing distance | By a list | The sealift turns | 3 differences, on turn 9 and two ships |
| 6 The Fortifications rule in a fogged prompt | By a list | `CorrectedPrompt` in the exported strategic prompts | 4 prompts lose the section |
| 7 Operations planned with the units in sight | By a list | `CorrectedPrompt`, `OptionRowDifferences`, `StoredOperationDifferences` | 44 consultations differ in their option rows, and the stored operations that differ are listed |
| 8 Empty ranged stages of the playback | By a list | `ReplayFramesTests.StagesAgreeWithElectron` | 6 turns, 3 in each recording, 1.5 seconds shorter |
| 9 Seaports with no sea access in the tooltip | By unit test | `HexTooltipTests` | No reference result reads it |
| 10 The turn named in a finished match | By unit test | `LastTurnPlayedTests`, `MatchResultsTests` | The host's number is unchanged. The result and the top bar name the turn before it |
| 11 A refused battle beat | By a list | `ExportedBeatTests`, `RefusedBeatChangesNothingTests` | 4 of the 13 refusals in `reference/battle-rules/` are played |
| 12 A ship unloading in a battle | By a list | `ExportedSlotEditTests` | 7 edits, 4 unload at a port and 3 name slot 0 |
| 13 An AI party's air drops in a battle | By input | `ExportedBeatOrders.AsElectronUsed` in the exported beat tests | 1 draft with a drop |
| 14 An AI air unit ordered to ferry | By input | The same | 3 ferries in 2 drafts |
| 15 The route tool and an airport out of sight | By unit test | `RouteToolAirportTests` | Every exported tool answer stayed equal |
| 16 Seaports in the planning of a landing | By a list | `KnownTransportStateTests` and the exported consultations | 26 hexes of the exports differ in their known seaports, and no exported turn changes |
| 17 An AI party writes to the human it fights | By a list | `ExportedBattleTalkPromptTests`, `ExportedBattleTalkReplyTests`, `BattleMatchPromptTests.EveryTalkPromptIsTheReferences`, and `HumanBattleTalkTests` in the host | 7 battle talk prompts name the human as the side to write to, 7 talks call the model where the reference was silent, and 7 talk prompts of the battle match differ the same way |
| 18 The Building cell of a hex that builds nothing | By a list | `CorrectedPrompt.BuildingColumn` in the exported strategic and talk prompts and in `ProductionBriefingTests`, and `CorrectedPromptTests.TheBuildingCellFollowsThePort` | Every row of the table of controlled hexes whose queue is empty, or blocked at a cap, and whose cell read `yes`: `idle` when the hex can build something, `no` when it can build nothing |
| 19 `productionOrders` is required | By a list | `AnswerFormatTests.EveryExportedResponseFormatIsTheReferences` adds the name to the required list of each exported schema that offers the field, and `CorrectedPrompt` adds the sentence "Always send \"productionOrders\", as [] only when no queue should change." to the production rule | Every exported response format with the field, and the one production rule of each export |
| 20 The answer lists are required | By a list | `AnswerFormatTests.EveryExportedResponseFormatIsTheReferences` adds each offered list to the reference's required names, and `CorrectedPrompt` turns the reference's optional wording of the air actions, the missile launches and the agreement decisions into the "Always send" sentences. The exported battle prompt tests translate too | Every exported response format with one of the lists, and each prompt that teaches one |

The prompts, the Operation Options table and the posture lines changed with entries 6, 7 and 16, the production table and rule with entries 18 and 19, and the "Always send" sentences of the air, missile and agreement paragraphs with entry 20, in strategic, talk and battle prompts, so the exported prompts are compared through `CorrectedPrompt`, which translates Electron's text with fixed phrases and leaves everything else in full.

A match saved before the fixes loads and plays on from the state it holds, also in the middle of a battle, and nothing is repaired (`EarlierMatchLoadTests`). A file that the earlier build wrote (commit `d08ecc0`, seed 27, seven turns, `western_europe`, AI-only battles balanced with a limit of 20) was loaded by hand with the new build: it stopped on turn 8 inside battle `tb-831f92fffffffff-8-1`, the battle ended after 3 beats, and the match went on to turn 10.

## Known Mismatches

| What differs | Where | Cause in the reference | Test that skips it | Why it stays |
|---|---|---|---|---|
| The moves of `opponent2` on turn 4 of `islands` | The strategic turn | A bug the port doesn't copy: **A Reference Bug the Port Does Not Copy** in [combat-rules-v4.md](combat-rules-v4.md) | The comparison of that turn | The port does not copy this bug, as the linked section explains |
| The route that three naval marches cache after a strategic turn: turns 3, 4 and 10 of the strategic turn export, units `a2-n1` and `a1-n1`, and the two armored marches of `islands` turn 4. The reference cuts it into turns of one hex, the port into turns of two. The moves and positions are equal | The strategic turn export | Traced in the running reference: a hook on `executePlanRouteWithSession` showed that the first route of each of these units in its planning turn runs in a session whose units carry no `weatherTags`, a session of 35, 43 and 95 units that the turn's operations tick built, while every later route of the same units, and every other turn of them, runs in a session whose unit has its tags. The `world` match has a High weather bonus, which slows ships in rain, and the ship has the tag `rain`, so without its tags it gets a range of 1 instead of 2. The `islands` cases were traced the same way. That is the bug in **A Reference Bug the Port Does Not Copy** | `AiComparison` (`KnownRouteCaches`), by label and unit | The port does not copy the bug |
| In a watched battle between two AI sides, the parties' callbacks are put away before the host decides who is consulted. In the reference that decision runs just before such a battle opens, so a callback of a party can still fire. With a human in the battle the reference has the port's order | A battle that an observer watches | `readyHandler.ts:328-340, 369-373` waits for the playback when nobody plays, and the end of the playback starts the consultations | None yet | The two steps are only moments apart in the reference, so the port keeps one order for both kinds of battle |
| The city cell count of a hex that the seat has not explored, in the campaign target row of the Operation Options table: turns 3, 4 and 8 of `campaign`, seat `opponent`. The port prints the map's count, the reference the true count, and on turns 3 and 4 that also changes which city the campaign turns to | The strategic prompt | `campaignObjectiveFlow.ts` reads `state.strategicInfrastructure`, which `fogState.ts` never hides | `BattleMatchPromptTests.EveryStrategicPromptIsTheReferences` skips the three table rows by match, turn, seat and line, and asserts that exactly three were skipped. `BattleMatchConsultationTests` leaves out the first request message of those three consultations, by the same three names, and compares the rest | The damage-under-fog rule is the user's decision of December 12, 2026 (**Damage under fog** in [combat-rules-v4.md](combat-rules-v4.md)). Removing the three skips and the rule's effect made all three differences disappear |

## Limits of the Comparisons

Each row is something a test leaves out on purpose. A reason marked Checked was read in the code, in its comments or in the reference.

| Where | What is left out | Reason |
|---|---|---|
| `GoldenCheck` | Differences under 1e-9 degrees in coordinates | Checked: its comment says that pocketken.H3 and h3-js differ in the last digits of a coordinate. The march costs of `ExportedMarchTests` had the same tolerance with no reason, so it was removed and the costs now match exactly. |
| `DrawDifferences`, `ExportedOfferTests` | Random streams that made no draw | Checked: both comments say that the reference opens the stream of a mercenary order even when nobody is hired, and the port opens it only when needed. |
| `AiComparison` | Credit rows of 0. The order of hire orders and the unit counters are taken from the reference. Entry and order IDs are blanked | Credit rows of 0: checked. The reference stores a treasury row only when a balance is set, and reads a missing row as 0 (`getTreasuryCredits` in `mercenaryState.ts` returns `row?.credits ?? 0`), so a 0 row and no row mean the same. Removing the exclusion makes 48 of 48 offers and 44 turns differ on that alone. `AiComparison` itself fills a missing row with 0 and keeps the row. The order of hire orders and the unit counters: the exported turns don't hold the counters, and the port sorts hire orders by seat and number (**Limits of the Whole-Turn Comparison** in [architecture-v1.md](architecture-v1.md)). Why the entry and order IDs are blanked was not checked. |
| `ConsultationReplayTests`, after a failed call | The seat's attack mix, which the port writes to the commander config as `attack_mixes` and the reference keeps in the memory of its process | The tables cannot show it. `ConsultEventsTests` compares the mix itself. |
| `RecordedMoveTests` | Units that are carried | Checked: a carried unit moves with its carrier, so its recorded move is the carrier's and can be longer than its own range (2 of 820 moves of `fog-off`). Air units and missiles were left out as well, until the run found that the recorded moves hold none, so the exclusion changed nothing and was removed. The test plans without weather, so a slowed unit may be recorded as going less far than the port allows, which is legal. |
| `ExportedSlotEditTests` | The first edit of each battle with edits (21 of the 22 beats that have them) | Checked: the exporter edits the cargo before it records the beat, and the beats played before it were not recorded, so the cargo before that edit was never exported. Each later edit starts from the snapshot after the edit before it. |
| `RecordedBeatTests` | The sub-units of each beat start from the recording's own rows, not from the port's result of the beat before | Checked: its comment says that each beat starts from the recorded state with the origin that the placement gave each sub-unit, so one wrong beat does not carry into the next. |
| `RecordedProductionTests` | Hexes, units and credits of knocked-out sides, and fortifications that didn't survive | Checked in the code: the knockout comes later in the turn than production, so the recorded rows of a knocked-out side are not the rows production saw. |
| `RecordedRouteTests` | The number of turns of each march | Checked: its comment says weather slowed some armor in the recordings and the test plans without weather. The hexes of 745 and 692 marches are compared. |
| `RecordedBattleTurnTests` | Battles that have no turn or no end in the recording | Checked: its comment says the test pairs a battle with the turn whose melee left its hex out, so a battle with neither is not a case. 18 pairs are compared, and the count is exact in the test. |
| `RecordedOperationTick` | Takes launched operations from the recording | Checked: its comment says the engine's own choice of what to launch cannot be repeated, because the campaigns, postures and agreements of the recorded matches are not in the extract. |
| `FactDifferences` | A seat with no removed unit | Checked: the reference lists every seat in `removedBySeat` with an empty list, the port lists only seats that lost a unit. The comparison now also fails on a seat that only one side lists, in `removedBySeat` and in `marched`. |

A search of `AgentWars.Core.Tests` for other places where a comparison leaves cases out (`RemoveAll`, `.Where(line => !`, `Except`, `continue;` after a check, and the words "known difference") found these. The `>=` counts and `RemoveAll` calls were settled with the exact counts and the removals above. Two "known difference" comments (`ConsultationReplayTests`, `ReplyOrdersReplayTests`) are the islands march that the Known Mismatches table lists. Every other `continue;` either follows a recorded difference or sits in a test that handles one kind of case, such as `ExportedHumanMarchTests` for battles with one party, and the matching counts are exact. The one silent skip, in `ExportedBattleConsultTests` (no played beat or no consultation for a result), skips nothing: the test asserts 11 compared decisions, and the export holds 11 after-beat results.

## Checks Run by Hand

| Command | What it proves | Last result |
|---|---|---|
| `python -m tools.play_matrix ai` | Criterion 3: the host plays 50 AI-only matches of 20 turns over the maps and seat counts listed there | December 19, 2026, after the reviews: 50 of 50 passed |
| `python -m tools.play_matrix humans` | Criterion 5: ten matches of scripted human players, two to six seats | December 19, 2026, after the reviews: 10 of 10 passed |
| `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~WholeRecordingTests"` with the two variables set | Criterion 1: every turn of both private recordings reads | December 19, 2026, after the reviews: 2 passed |

### How Long the New Tests Take

The new long test classes run in the ordinary suite. Each was run alone on December 19, 2026, before the last tests were added to some of them:

| Class | Tests then | Seconds |
|---|---|---|
| `ResumedModelMatchTests` | 7 | 68 |
| `ResumedBattleTests` | 4 | 58 |
| `ManySeatRunTests` | 10 | 51 |
| `ResumedMatchTests` | 3 | 34 |
| `HiddenStatePlayTests` | 8 | 25 |
| `HiddenStateDifferenceTests` | 5 | 10 |
| `HiddenStateBattleDifferenceTests` | 4 | 7 |

Added up that is about 253 seconds, and the test runner runs classes side by side. The whole Host suite, the `TwoProcess` tests included, took 4 minutes 21 seconds alone on a machine with 12 processor threads. The full run of the solution took 9 minutes 27 seconds there, and the pull request checks allow 60 minutes for a job.

### Whole Recordings

`WholeRecordingTests` reads every turn of two private recordings that the owner keeps. Copy them into a scratch folder, name the copies in `AGENT_WARS_RECORDING_FOG_OFF` and `AGENT_WARS_RECORDING_FOG_ON`, and run `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~WholeRecordingTests"`. A variable that is not set skips its recording.

## Limits of the Proof

See **Limits of the Whole-Turn Comparison** in [architecture-v1.md](architecture-v1.md).

## What to Run Again

The network play work merged second, and ran these again on December 21, 2026, on Windows, after the merge and its fixes. The bug fixes merged after it and add the last row. The final review of the bug fixes ran every row again on the merged code on December 21, 2026, on Windows, and the last sentence of each result gives that run:

| Run again | Why | Result |
|---|---|---|
| The `HiddenState` tests, `HostSessionSocketTests` and the `TwoProcess` tests | The listener, the connections and the sign-in are new | Passed. The `HiddenState` tests run on the network play transport too. In the run of every Host test outside `TwoProcess`, 1,372 passed, 1 skipped and 1 failed: `DedicatedHostTests.AStopLeavesAFileThatAnotherRunLoadsAndPlaysOn` lost its connection once while the core tests ran beside it, and passed three runs out of three alone. The `TwoProcess` tests: 15 passed, and 1 skipped, which sends a stop signal only on Linux. After the bug fixes: the whole Host suite, the `TwoProcess` tests included, passed three runs out of three limited to two cores, 1,403 passed and 2 skipped each time. In the full run of the solution one over-socket `HiddenState` case lost its last view once: a heartbeat's ping during the flush at the end of the match cut the writer off. The review fixed that in `ClientConnection.Send`, and a lobby's close that wrote no goodbye to a connection whose attach the loop never read, which had failed `HostedGameTests.ACloseSaysGoodbyeInEveryState` on both check machines |
| The `Resumed` tests and the other tests in `Saving` | The match file format goes from 8 to 9 | Passed, in the same run. After the bug fixes: passed in the same runs |
| `python -m tools.play_matrix humans` and `ai` | Code that reads a seat's kind has changed | Humans: 10 of 10 passed. AI: 50 of 50 passed, with 80 battles. After the bug fixes: humans 10 of 10, AI 50 of 50 with 73 battles. The corrected rules change where AI sides send lifts, raids, drops and ferries, so the battles differ |
| The `BattleMatch` tests, `ExportedAiTurnTests` and `ConsultationReplayTests` | The same, in the rules and prompts | Passed, 240 of 240 together with the core's load and storage tests. After the bug fixes: passed in the full run of the solution |
| The tests of the corrected rules in Corrected Rules, and the exported prompts | The bug fixes merged after the network play work. Three rule texts (Fortifications, the Operation Options table and the lines of the postures) and the seaport lines of the Naval Transport Status changed | Passed in the full run of the solution on the merged code: 2,861 core tests passed and 3 skipped (the sample files and the two whole recordings, which ran apart), 1,788 presentation tests and 58 guardrail tests. `WholeRecordingTests` read both private recordings: 2 passed |

The gate was declared before that merge, by the user's decision. The run with a real model isn't repeated unless the merge changes a prompt or the consultation loop. The merge adds the stand-in commander and the pause to the consultation loop, and a stand-in's battle prompt leaves out the exit flag, so the run is due. It costs money and needs the owner's key, so it waits for the owner. The corrected rules changed prompt texts too, so at the user's request the first three matches of that run were played again on them on December 21, 2026, before the network play work was merged in (**Run Again on the Corrected Rules**). That run doesn't cover the stand-in commander or the pause. The final review of the network play work ran the full test suites of the solution on December 21, 2026, on Windows. Under the load of the whole run, some socket and lobby tests failed now and then: each waited on a result that another thread could deliver late, or on a ten-second handshake that a starved test process could not finish, and the tests now wait for the event itself. `DedicatedHostTests.AStopLeavesAFileThatAnotherRunLoadsAndPlaysOn` was one of them: a saved match on a dedicated host may start with an empty human seat, so the test's start could come before the second player's seat. The last full run passed: 1,388 Host tests with 2 skipped, 2,801 core tests with 3 skipped, 1,775 presentation tests and 58 guardrail tests. The whole recordings need copies of the owner's recordings, which this run did not have. The final review of the bug fixes had copies, and both passed. The run with a real model still waits for the owner.
