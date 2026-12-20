# Core Parity Gate Evidence

This document holds the evidence for the core parity gate (G3 in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)). The gate has six criteria. Each one names the tests or runs that prove it, and its latest result. The gate is **Passed**: see Status.

## Status

**Passed** on December 19, 2026, on top of commit `483d53e`, by the user's decision. Every one of the six criteria has its evidence below, the run with a real model included, and every row of Known Mismatches has a reason. From this date the C# engine is first authority on rules and mechanics, as [README.md](README.md) says. Until this date the reference at tag `v3.10.3` was.

| Criterion | Evidence |
|---|---|
| 1. Recorded turns and exported results | The golden suites over `reference/` and `WholeRecordingTests` over both private recordings, with the mismatches listed under Known Mismatches |
| 2. H3 against h3-js | The golden set, 40 of 40 |
| 3. AI-only matches | The matrix of 50 matches, `ManySeatRunTests`, and the run of seven matches with a real model, which is recorded below |
| 4. Save, load and finish | Every comparison from a saved point, with the model-led and battle runs. A message draft written during planning is not compared, because an AI prompt could differ from it by design |
| 5. All-human matches | The matrix of ten matches, and `ManySeatRunTests` |
| 6. Hidden state over sockets | The checks with real play, the extra rules, and the two runs that differ only in hidden facts, in process and over sockets, with the views that the pair comparison cannot pair read alone |

**What has run, and what has not.** The evidence is the targeted checks that each criterion's latest result names. The reviews of the branch and the full test suites of the solution, the `TwoProcess` tests included, had not run when the gate was declared, and the gate does not say that they passed. A later stage runs them.

**What to run again after the network work merges** is in What to Run Again. The branch that merges second runs those checks and records the result there.
## Criteria

### 1. Recorded Turns and Exported Results

**Read as:** the verification suite passes for every turn of the recorded matches and every exported result, or each remaining mismatch is documented and explained below.

**Proven by:** the golden tests over `reference/`: scenarios, strategic rules, the 87 turns of combat draws, the 27 recorded turns compared whole, the 60 combat and 30 sealift turns compared whole, the 50 turns of `ai-rules`, every strategic and talk prompt, battles and battle prompts, the recorded replay, fog, routes, orders and agreements. `TurnParityTests.AnExportedMatchPlaysTheSameTurns` plays three exported matches on from their own states, and `BattleMatchPlayedThroughTests` plays the three matches with battles (62 strategic and 95 battle consultations, 75 talks, 22 turns, 13 battles of 42 beats) from the opening to the end without taking a state from the file: orders, replies, talk results, draws and beats come in file order, and every table is compared after every step. `BattleMatchEventTests` compares the triggers of every evaluation. The tests for whole private recordings run only when their variables name a copy ([Whole Recordings](#whole-recordings)).

**What the consultation and turn comparisons cover, and what they leave out:** every exported consultation is replayed from the exported tables, and the port's prompt, tool results, parsed answer and tables after it are compared with the reference's; the whole turns of `ai-rules` and `talk-rules` are compared on every table of `AiComparison`, in both directions, with the standing orders (including each route's waypoint index, turns remaining and next move), the commander config (every key is compared or named in a list of exclusions that has a reason) and the seat facts (knockout reason, doctrine, nickname and phase). The sight cue memory is compared on every turn: an earlier gap of one turn was the test's own, because the state it built from the exported tables read the option `sight_cues` as off, so the port's stage did nothing. The battle consultation replay compares every table, the battle broadcasts of `propaganda` and the tables after the one failed call included: two exclusions that it had turned out to hide nothing, and were removed. Every comparison function has a test that changes one value and shows that the difference is reported: `ExportedExitTests`, `ExportedBeatAfterTests`, `ExportedSlotEditTests`, `AiComparisonCanFailTests` and `BattleConsultationReplayTests`.

**Latest result:** `WholeRecordingTests` read every turn of both private recordings (fog off and fog on) on December 19, 2026 at commit `26cfb75`: 2 passed, 0 failed, 25 seconds. The golden suites over `reference/` were not run again in this round, which ran targeted checks only; the full run of the solution is still to be recorded here.

### 2. H3 Against h3-js

**Read as:** pocketken.H3 matches h3-js on the golden set, or every mismatch has a verified workaround.

**Proven by:** `GoldenCoverageTests`, the tests beside it, and `HexRangeTests`. All 18 of the 18 functions of the golden set pass. Coordinates are compared to 1e-9 degrees and cells exactly. Four library differences are fixed in the port, and one h3-js bug is copied (**Hex Geometry as Built** in [architecture-v1.md](architecture-v1.md)).

**Latest result:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Geometry"` passed 40 of 40 on December 18, 2026, at the commit that adds this document.

### 3. AI-Only Matches

**Read as:** the console runner completes AI-only matches on the global map and on at least five regional maps with two to four sides, and with five and six sides on the global map and on one region that allows six. Scripted commanders finish all of them first. The final run uses a real, inexpensive model after the user's go-ahead.

**Proven by:** `MatchRunnerTests.LocalModePlaysTenTurns`, `HostSessionSeatListTests`, `ModelMatchTests` and `ManySidesSessionTests`, the matrix `python -m tools.play_matrix ai`, `ManySeatRunTests`, and the run with a real model below.

**Latest result:** `python -m tools.play_matrix ai` on December 19, 2026 at commit `26cfb75`: 50 runs, 50 passed, 0 failed, 80 tactical battles fought. Every run played 20 turns with scripted commanders, `--ai-only-battles random`, seeds 1 and 2, with no model option and no key in the environment, and ended with a file that holds the next turn's open state and no consultation record. The global map ran with two to six seats, and Western Europe, the Caribbean, Eastern Asia, Southern Africa and Western Asia North with two to four. Southern Europe, which takes six, ran with two to six. A match that ends by a victory rule is played by `ManySeatRunTests.AMatchEndsByItsVictoryRule`. The run with a real model is recorded below.

| Map | Seats | Seed | Turns | Battles | Seconds | Result |
|---|---|---|---|---|---|---|
| global | 2 | 1 | 20 | 0 | 34 | pass |
| global | 3 | 1 | 20 | 0 | 36 | pass |
| global | 4 | 1 | 20 | 0 | 30 | pass |
| global | 5 | 1 | 20 | 11 | 67 | pass |
| global | 6 | 1 | 20 | 11 | 75 | pass |
| western_europe | 2 | 1 | 20 | 1 | 45 | pass |
| western_europe | 3 | 1 | 20 | 0 | 43 | pass |
| western_europe | 4 | 1 | 20 | 0 | 30 | pass |
| caribbean | 2 | 1 | 20 | 0 | 17 | pass |
| caribbean | 3 | 1 | 20 | 0 | 19 | pass |
| caribbean | 4 | 1 | 20 | 0 | 20 | pass |
| eastern_asia | 2 | 1 | 20 | 0 | 22 | pass |
| eastern_asia | 3 | 1 | 20 | 1 | 28 | pass |
| eastern_asia | 4 | 1 | 20 | 0 | 25 | pass |
| southern_africa | 2 | 1 | 20 | 1 | 28 | pass |
| southern_africa | 3 | 1 | 20 | 1 | 27 | pass |
| southern_africa | 4 | 1 | 20 | 1 | 28 | pass |
| western_asia_north | 2 | 1 | 20 | 0 | 25 | pass |
| western_asia_north | 3 | 1 | 20 | 0 | 24 | pass |
| western_asia_north | 4 | 1 | 20 | 0 | 23 | pass |
| southern_europe | 2 | 1 | 20 | 0 | 19 | pass |
| southern_europe | 3 | 1 | 20 | 0 | 23 | pass |
| southern_europe | 4 | 1 | 20 | 2 | 42 | pass |
| southern_europe | 5 | 1 | 20 | 5 | 45 | pass |
| southern_europe | 6 | 1 | 20 | 5 | 44 | pass |
| global | 2 | 2 | 20 | 0 | 41 | pass |
| global | 3 | 2 | 20 | 0 | 37 | pass |
| global | 4 | 2 | 20 | 0 | 36 | pass |
| global | 5 | 2 | 20 | 11 | 62 | pass |
| global | 6 | 2 | 20 | 11 | 63 | pass |
| western_europe | 2 | 2 | 20 | 0 | 34 | pass |
| western_europe | 3 | 2 | 20 | 0 | 35 | pass |
| western_europe | 4 | 2 | 20 | 0 | 37 | pass |
| caribbean | 2 | 2 | 20 | 0 | 22 | pass |
| caribbean | 3 | 2 | 20 | 0 | 27 | pass |
| caribbean | 4 | 2 | 20 | 0 | 27 | pass |
| eastern_asia | 2 | 2 | 20 | 0 | 29 | pass |
| eastern_asia | 3 | 2 | 20 | 1 | 33 | pass |
| eastern_asia | 4 | 2 | 20 | 2 | 40 | pass |
| southern_africa | 2 | 2 | 20 | 1 | 37 | pass |
| southern_africa | 3 | 2 | 20 | 1 | 32 | pass |
| southern_africa | 4 | 2 | 20 | 1 | 33 | pass |
| western_asia_north | 2 | 2 | 20 | 0 | 26 | pass |
| western_asia_north | 3 | 2 | 20 | 0 | 28 | pass |
| western_asia_north | 4 | 2 | 20 | 0 | 19 | pass |
| southern_europe | 2 | 2 | 20 | 1 | 25 | pass |
| southern_europe | 3 | 2 | 20 | 1 | 27 | pass |
| southern_europe | 4 | 2 | 20 | 6 | 52 | pass |
| southern_europe | 5 | 2 | 20 | 3 | 32 | pass |
| southern_europe | 6 | 2 | 20 | 2 | 26 | pass |

#### The Run With a Real Model

Played on December 19, 2026 at commit `05d9071` (the program was copied to a scratch folder first, so nothing built during a match), with the model `google/gemini-3.5-flash-lite` on the cheapest provider sort, `--full-detail on` and every seat an AI seat. Its price was the one the plan used: $0.30 for a million tokens in and $2.50 for a million out. Every match is a new start with seed 1, and none was played twice. Match 3 ran in the default consultation mode, and the others with `--consult every-turn`.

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

- **Spending.** The key's own usage rose by $0.8767 over the seven matches, and the match files add up to $0.8767. The plan's estimate was about $1.50 for 380 calls.
- **Each run** exited with 0 and played all its turns. `figures` shows a consultation of every living seat on every turn, in match 3 as well. Every consultation ended as finished, so the share is 100 percent, and no consultation timed out, failed or used a tool round: each took one round and no tool call.
- **A battle led by a model.** Match 2 played three battles of 11, 12 and 8 beats, and a fourth that was offered as the run ended and was left with no beat. The two led parties of the three were consulted 58 times, each with its talk.
- **Nothing private.** The console logs hold no key, prompt or reply (their longest line is 206 characters), and a search of every match file for the start of an OpenRouter key found none. Each file holds `consultation_exchange` records, one for each consultation: 16, 152, 72, 32, 32, 24 and 24. The match files stay on the owner's computer.
- **Against the recorded matches** (another model led them): strategic orders took 17,000 to 21,000 tokens in on average for each match, against 13,200 to 14,500. The prompt grows by about 700 to 1,000 tokens a turn (18,056 on turn 1 to 21,807 on turn 6 in match 3), and the largest ones (23,000 and more) came on turns 5 and 6, so they are over half as large again as the recorded ones only late in a match. There were no tool rounds to add to them. The port does not send more text than the reference for the same state, which was checked without a model call: for the 140 exported consultations the tests compare every message of the first request letter for letter (`ConsultationReplayTests`), for the 113 that offer tools the tool list as text (`ToolCatalogTests`) and the response format as text (`AnswerFormatTests`), and the exported request holds no other field of size (the model, the token limit, the tool choice, the provider and the plugins are about 50 characters together). The reference's own exports of those states are as large as the port's real run: their messages average 61,000 to 68,000 characters in the four matches, and the tool list and response format 9,200 to 9,600 more, which is about 18,000 to 19,000 tokens at four characters a token, against the 17,000 to 21,000 of the real run. So nothing is added or repeated, and the gap to the recorded matches is the content of their maps and states, together with how another model counts tokens. Talk took 1,500 to 3,900 tokens in (recorded: 3,400 to 3,500), and a battle's orders about 9,800 (recorded: about 6,700, one and a half times as large). The messages of the 21 exported battle consultations average 36,100 characters, with 3,900 for the tools and 1,100 for the response format, about 10,000 tokens at four characters a token, so the same state costs the reference what it costs the port; the tools are compared with the reference's text (`ExportedBattleToolTests`) and the messages one for one (`BattleConsultationReplayTests`), and the battle response format is not compared with an exported text. Costs and times depend on the model, so they are recorded without judgment: a call took 1.4 to 2.6 seconds on average.
- **What this proves.** A real model can lead every side of a short match on these maps, the host and the consultation loop handle its replies without a fault, and a model can lead the parties of a tactical battle. It doesn't prove that a match with it ends in a victory, or that it plays well.

### 4. Save, Load and Finish

**Read as:** from the open turn or beat of any saved state, the same player orders and the same recorded AI replies give exactly the same final state, and loading itself changes nothing. A load drops unresolved orders and plans afresh by design. The match file also keeps the AI sides' plans of a turn that opens with a battle, so a load there asks nobody again and applies no hire or build twice.

**Proven by:** `SavedMatchTests`, `HumanBattleLoadTests`, `LoadedModelMatchTests`, `SessionKeeperTests`, `PlanningBaseTests`, `BattlePlanningTests`, `LoadRunTests`, `HandoverLoadTests`, `FullDetailTests.RecordedDrawsPlayBackToTheSameState`, and for the kept plans `TurnPlansTests`, `TurnPlansLoadTests` and `TurnPlansPrivacyTests`.

**The comparison from every saved point:** `ResumedMatchTests`, `ResumedBattleTests` and `ResumedModelMatchTests` play a match once with every random draw kept, write its file as it stood after each stored write, load that file, play on with the same player and the same draws, and compare the final state, every state table and the random draws that the loaded run took. Scripted commanders, a human match with queue, hire and standing-order edits, an AI-only battle, a human battle (from the offer and from a battle that the player starts from the map), a file that a loaded run wrote and that is loaded again inside a battle, and led seats that a replaying call answers from the consultation log are covered. The replaying calls (`ReplayedModelCalls`) answer a request only when it is word for word in the log, report the seat, label, line and column of the first difference, and report every logged exchange of the open turn or beat that was not asked. `ResumeDifferences.Allowed` lists, with a reason, each difference that loading causes on purpose: the match id, the lost-unit and taken-hex counts of the first statistics record after a load, one more load record, and the surrogate row numbers of four tables.

**Found and fixed by the comparison:** a loaded match kept its waiting battles and the notes of an open battle in its state as well as in the host's queue and notes, so its state differed from a match that was never loaded. `SessionRestore` now hands both to the host only.

**Found and fixed: a load after the talks of a turn.** `ResumedModelMatchTests.ADraftWrittenDuringPlanningResumes` failed about 1 time in 25. The cause was in the test harness and not in the host. While a turn is planned, every write holds the planning copy of the match from before the turn's talks and consultations, and a write that comes after the led seats have planned also holds what they consulted and drew (a human who is slow to plan makes this order). A load from there plays the turn's talks again from that copy, and the draws of agreement limits that the first run took for them are in the file already. The harness handed the loaded run only the draws after the end of the file, so storing the talks took none, the host kept the turn without the results of its talks (the pact between the led seats stayed active), and the led seats asked for a request that was not the logged one. A real match draws these numbers afresh from an unseeded source, so a load can never repeat them, and only full detail keeps them for a test. The harness now counts the draws from the end of the write that opened the turn, for a state of a planning turn. `ADraftWrittenAfterTheLedSeatsPlannedResumes` makes the order happen in every run (the human plans only after every AI seat has its orders in), and failed at 11 of the 15 writes before the change. It passes with the change, and so does the first test.

**Left out on purpose:** the client keeps planning off after a load, so the criterion holds in the client once Start is pressed and before any order is given (`LoadedModelMatchTests` covers the off state). A seat that changes hands at a load is not compared. A human's message draft written during planning is not compared, because an AI prompt could differ from it by design.

**Stored states around battles:** every battle run checks that each stored state is in planning, that no turn number goes back, and that the match played at least two turns past its last battle, so a lost battle note or queue shows. No state falls between the pause of a held turn and its end, because the keeper writes nothing while a turn is held (`SessionKeeperTests.NothingIsStoredWhileOffersAreOpenOrBeforeTheTurnEnds`). The human runs fight only the offers of the first turn, because a contested hex is offered again every turn.

**Model-led loads in detail:** the led seats of `ResumedModelMatchTests` give real orders (moves, standing orders, strikes, queues, hires, memory writes, callbacks), call a tool, answer unreadably once, fail once, talk, and offer and end an agreement, and the test asserts that each of those happened in the first run (`ModelRunFacts`). The consultation mode that waits for events is played with standing orders, so a seat is skipped on a later turn. A human's draft written during planning and two battles with led parties are loaded too. The console's `--load` of a model-led match is covered by `LoadRunTests`, which uses a scripted model server that replies from a queue, so it does not compare the questions with a log. A load never changes hands of a seat.

**Whom a load asks:** the match file keeps what decides whom to consult, in the key `consult_basis`: the facts of the last turn (who marched, fought or was seen) for each led seat, and the led parties that the open battle's next beat leaves alone. A load therefore asks exactly the seats and parties that the uninterrupted match asks, and the comparison loads every stored state, also those of a turn or a beat where a seat or party was skipped (`ResumedModelMatchTests`). `LoadedConsultBasisTests` loads such a state with planning off, presses Start, and counts the models asked, with the key and without it. A seat that changes hands at a load is asked, and a file without the key asks every led seat.

**Latest result:** the tests of the kept plans passed on December 18, 2026. The comparisons above passed on December 19, 2026 (`ResumedModelMatchTests`, `ResumedBattleTests`, `ResumedMatchTests`, `LoadedModelMatchTests`, `FullDetailTests`: 22 tests). On December 19, 2026 at commit `f5f7b92` the 72 tests of the `Saving` namespace passed, and `ADraftWrittenDuringPlanningResumes` and `ADraftWrittenAfterTheLedSeatsPlannedResumes` passed in 10 rounds of five test programs side by side (50 of 50).

### 5. All-Human Matches

**Read as:** matches finish with every number of scripted players from two to six, on the global map and on one region that allows six, with no key and no model call.

**Proven by:** `LocalModePlaysTenTurns("hh")` and `ModelMatchTests.AMatchOfHumansOnlyMakesNoRequestEvenWithAKey`, the matrix `python -m tools.play_matrix humans` and `ManySeatRunTests`.

**Latest result:** `python -m tools.play_matrix humans` on December 19, 2026 at commit `26cfb75`: 10 runs, 10 passed, 0 failed. Every run played 10 turns with scripted human players on the global map and on Southern Europe with two to six seats, with no key and no model call. `ManySeatRunTests` plays the same with a server that must receive no request.

| Map | Seats | Seconds |
|---|---|---|
| global | 2 to 6 | 20 to 24 |
| southern_europe | 2 to 6 | 14 to 16 |

### 6. Hidden State Over Sockets

**Read as:** with the real game state, a three-seat match runs over the socket transport and no client receives another seat's hidden state.

**Proven by:** `NoClientReceivesAnotherSeatsUnitsOverSockets` and, in process, `NoClientReceivesAWordItMayNotRead`, which are weaker than the criterion, and the checks below, which are the criterion's own.

**Checks with real play:** `HiddenStatePlayTests` plays three human seats on Western Europe for eight turns with real orders, a battle between two seats, build queues, hires, a standing order and a direct message from each seat to another, with fog on and off, in process and over sockets (through `ITestTopology`). `HiddenStateCheck` reads every message that each client received as encoded text, without cutting sections out, and takes the allowed unit IDs from the host's own stored states (the seat's intel and the losses of its reports). It finds the ID of another seat's unit that the seat may not know, the credits of another human (each seat starts with an amount that no other has, and every later value is followed through the states), and a direct message that a third seat received. Every message before the whole history of the numbers is sent again at the end counts. `HiddenStateCheck.PublicFields` lists the fields of `SeatSummary` and `SeatCityCount` that go to every client, and a reflection test fails with the exact edit when a field is added. Each of the three rules has a test with a made-up message that breaks it.

**More rules (`HiddenStateRules`):** the same match is also read for four more rows. A fact about another seat's unit (cargo, a carrier, units aboard, the mercenary mark, a standing order or a next move) must not stand in any object that names that unit, except in the birth record that a seat that sees a unit receives by design. Each turn playback is compared with the seat's sight before and after the turn (`PlaybackLeaks`, a version of `PlaybackKnowledge` in `AgentWars.Core.Tests` that reads the stored states and returns the leaks, because the host test project has no `TurnResult`). A seat that is not in the battle and never sees its hex receives only notices, at most a start and an end for each battle, and with fog on the test asserts that seat 3 is such a seat. During the match no client receives the statistics rows or the taken hexes of another human. `HiddenStateCheck.BeforeTheEnd` cuts the messages at the history that the host sends again before the end of the match, for the messages and for the statistics, so that the strict rules do not read what the end reveals by design. A third run, `NoHumanReceivesWhatAModelWasToldOrWrote`, plays two humans and an AI seat that a fake model leads, and checks that no human receives the model's memory, a heading that only its prompt holds, or the word that the other human wrote to it. Each new rule has a made-up message that breaks it (`TheNewRulesFindWhatAMadeUpMessageLeaks`).

**Open in this criterion:** queue lengths, hire counts and standing orders of another seat are followed only through the facts about units and through the comparison of two runs below, not by their own marker numbers. The strategy of an AI seat is not a marker, because every human client receives the AI sides' strategy notes by design.

**Two runs that differ only in hidden things:** `HiddenStateDifferenceTests` plays the same match twice from the same opening and seed with three human seats, one seat acting at a time with seat 3 first. In the second run seat 3's credits, a message draft to seat 1, a doctrine and a memory entry differ, and with fog on also one more unit on its own hex with a standing order and stored points on its home hex. With fog off the unit, the standing order and the stored points are left out, because the unit is public. Seats 1 and 2 must receive the same text until the playback of the first turn, with fog on and off, in process and over sockets, and seat 3's own text must differ, which proves the change took effect. `HiddenStateBattleDifferenceTests` does the same for two battles with fog on: one between seats 1 and 2 with seat 3 outside, and one between seats 1 and 3 where seat 3 commits a move in the second run and nothing in the first. The clients are read up to a refused stale request, which arrives after everything the host sent before it, and before the beat resolves.

**What the comparison skips, and why:** a client's queue keeps one unsent view and lets a newer view take its place, so how many views a client receives, and whether a view stands before or after the turn's playback, depends on how fast the host's writer runs. Runs that failed an exact comparison under load showed it: the same two runs differed only by a repeated identical view, by one intermediate view that one client never received, and by the turn-2 view standing before the playback in one run and after it in the other. No text in those views differed. So `HiddenStateRecord` compares every message that is not a view exactly and in order, and sorts the views by the moment that they show, which is the turn, the phase and every seat's phase. The moments that both clients received must come in the same order and may not each hold a view that the other lacks, and at least three must be shared. The pair cannot judge a moment that only one run's client received, or a view that a client received at a shared moment when the other run's client received a different set. Those views (`HiddenStateRecord.UnpairedViews`) are therefore read alone: `HiddenStateCheck.MarkLeaks` looks in them for the marks of the facts that the second run changed (seat 3's credits, its draft, its memory entry and the entry's name), and seats 1 and 2 may receive none of them, in the first-turn and battle runs, in process and over sockets. A test puts a mark into an unpaired view of each kind and expects it to be found. What this does not prove is that an unpaired view equals what the other run would have sent at that moment: only the marks are looked for, so a hidden fact whose value is not one of the marks is judged by the other rules above. Every view is built by the same code, and 18 runs of the classes side by side on one machine passed. The draft is left out of the battle runs, because the host delivers it when the turn starts to resolve, which is before the battle. A test puts one extra field into a copy of a message and expects the comparison to name it.

**Not covered by the comparison:** a hire order and a build queue with units of seat 3 are not changed, because they would put a new unit on the map at resolution and shift what the other seats see for a legitimate reason. Their facts are covered by the rules above.

**Open in the comparison:** the build queue and the hire order of seat 3 are not changed (see above). The battle cases, the standing order of seat 3 with fog on and its memory are.

**Latest result:** `HiddenStatePlayTests`, `HiddenStateDifferenceTests`, `HiddenStateBattleDifferenceTests` and `HiddenStateRecordTests` passed on December 19, 2026 (the last three, with the check of unpaired views, 13 tests in 5 seconds), and the first two ran together in about 35 seconds earlier that day.

## Known Mismatches

| What differs | Where | Cause in the reference | Test that skips it | Why it stays |
|---|---|---|---|---|
| The moves of `opponent2` on turn 4 of `islands` | The strategic turn | A bug the port doesn't copy: **A Reference Bug the Port Does Not Copy** in [combat-rules-v4.md](combat-rules-v4.md) | The comparison of that turn | The port does not copy this bug, as the linked section explains |
| The route that three naval marches cache after a strategic turn: turns 3, 4 and 10 of the strategic turn export, units `a2-n1` and `a1-n1`, and the two armored marches of `islands` turn 4. The reference cuts it into turns of one hex, the port into turns of two. The moves and positions are equal | The strategic turn export | Traced in the running reference: a hook on `executePlanRouteWithSession` showed that the first route of each of these units in its planning turn runs in a session whose units carry no `weatherTags`, a session of 35, 43 and 95 units that the turn's operations tick built, while every later route of the same units, and every other turn of them, runs in a session whose unit has its tags. The `world` match has a High weather bonus, which slows ships in rain, and the ship has the tag `rain`, so without its tags it gets a range of 1 instead of 2. The `islands` cases were traced the same way. That is the bug in **A Reference Bug the Port Does Not Copy** | `AiComparison` (`KnownRouteCaches`), by label and unit | The port does not copy the bug |
| In a watched battle between two AI sides, the parties' callbacks are put away before the host decides who is consulted. In the reference that decision runs just before such a battle opens, so a callback of a party can still fire. With a human in the battle the reference has the port's order | A battle that an observer watches | `readyHandler.ts:328-340, 369-373` waits for the playback when nobody plays, and the end of the playback starts the consultations | None yet | The two steps are only moments apart in the reference, so the port keeps one order for both kinds of battle |
| The city cell count of a hex that the seat has not explored, in the campaign target row of the Operation Options table: turns 3, 4 and 8 of `campaign`, seat `opponent`. The port prints the map's count, the reference the true count, and on turns 3 and 4 that also changes which city the campaign turns to | The strategic prompt | `campaignObjectiveFlow.ts` reads `state.strategicInfrastructure`, which `fogState.ts` never hides | `BattleMatchPromptTests.EveryStrategicPromptIsTheReferences` skips the three table rows by match, turn, seat and line, and asserts that exactly three were skipped. `BattleMatchConsultationTests` leaves out the first request message of those three consultations, by the same three names, and compares the rest | The damage-under-fog rule is the user's decision of December 12, 2026 (**Damage under fog** in [combat-rules-v4.md](combat-rules-v4.md)). Removing the three skips and the rule's effect made all three differences disappear |

## Limits of the Comparisons

Each row is something a test leaves out on purpose. The reason must stand in a comment beside the code, and the last column says whether that was checked. A reason marked Checked was read in the code or the reference. A reason marked Inferred has no comment beside the code that says it. A row whose reason can't be found will lose its exclusion.

| Where | What is left out | Reason |
|---|---|---|
| `GoldenCheck` | Differences under 1e-9 degrees in coordinates | Checked: its comment says that pocketken.H3 and h3-js differ in the last digits of a coordinate. The march costs of `ExportedMarchTests` had the same tolerance with no reason, so it was removed and the costs now match exactly. |
| `DrawDifferences`, `ExportedOfferTests` | Random streams that made no draw | Checked: both comments say that the reference opens the stream of a mercenary order even when nobody is hired, and the port opens it only when needed. |
| `AiComparison` | Credit rows of 0. The order of hire orders and the unit counters are taken from the reference. Entry and order IDs are blanked | Credit rows of 0: checked. The reference stores a treasury row only when a balance is set, and reads a missing row as 0 (`getTreasuryCredits` in `mercenaryState.ts` returns `row?.credits ?? 0`), so a 0 row and no row mean the same. Removing the exclusion makes 48 of 48 offers and 44 turns differ on that alone. `AiComparison` itself fills a missing row with 0 and keeps the row. The other parts: not yet checked. |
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
| `python -m tools.play_matrix ai` | Criterion 3: the host plays 50 AI-only matches of 20 turns over the maps and seat counts listed there | December 19, 2026, commit `26cfb75`: 50 of 50 passed |
| `python -m tools.play_matrix humans` | Criterion 5: ten matches of scripted human players, two to six seats | December 19, 2026, commit `26cfb75`: 10 of 10 passed |
| `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~WholeRecordingTests"` with the two variables set | Criterion 1: every turn of both private recordings reads | December 19, 2026, commit `26cfb75`: 2 passed |

The new ordinary test classes of this round were each run alone on December 19, 2026 and took this long: `ResumedModelMatchTests` 68 s (7 tests), `ResumedBattleTests` 58 s (4), `ResumedMatchTests` 34 s (3), `ManySeatRunTests` 51 s (10), `HiddenStatePlayTests` 25 s (8), `HiddenStateBattleDifferenceTests` 7 s (4) and `HiddenStateDifferenceTests` 10 s (5). Added up that is about 253 seconds, under the five-minute budget even if they ran one after the other, and the test runner runs classes side by side. The whole ordinary Host suite was not run in this round, so its total is not measured.

### Whole Recordings

`WholeRecordingTests` reads every turn of two private recordings that the owner keeps. Copy them into a scratch folder, name the copies in `AGENT_WARS_RECORDING_FOG_OFF` and `AGENT_WARS_RECORDING_FOG_ON`, and run `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~WholeRecordingTests"`. A variable that is not set skips its recording.

## Limits of the Proof

See **Limits of the Whole-Turn Comparison** in [architecture-v1.md](architecture-v1.md).

## What to Run Again

Whichever branch merges second, this one or the network play work, runs these again and records the result here:

| Run again | Why |
|---|---|
| The `HiddenState` tests, `HostSessionSocketTests` and the `TwoProcess` tests | The listener, the connections and the sign-in are new |
| The `Resumed` tests and the other tests in `Saving` | The match file format goes from 8 to 9 |
| `python -m tools.play_matrix humans` and `ai` | Code that reads a seat's kind has changed |
| The `BattleMatch` tests, `ExportedAiTurnTests` and `ConsultationReplayTests` | The same, in the rules and prompts |

The gate was declared before that merge, by the user's decision. The run with a real model isn't repeated unless the merge changes a prompt or the consultation loop.
