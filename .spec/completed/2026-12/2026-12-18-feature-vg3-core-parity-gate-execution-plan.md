# Execution Plan: Core Parity Gate (G3)

This plan proves that the C# port plays by the reference's rules, and then makes the C# engine the first authority on them. It implements **Core Parity Gate (G3)** in `doc/devleopment-plan-godot-v2.md`, on the branch `feature/vG3-core-parity-gate`.

The gate is a proof, not a feature. Much of the proof exists. The work is to find what is missing or can't fail, add it, fix what it uncovers, and record the evidence in one document.

Decisions are in `.spec/completed/2026-12/2026-12-18-feature-vg3-core-parity-gate-decisions.md`. Its **User** rows win over this plan.

## Before You Start

### Rules for Every Phase

- Check `git branch --show-current` first. Stop and report when it isn't `feature/vG3-core-parity-gate`.
- Follow `AGENTS.md` and every file in `.cursor/rules/`. The ones most often missed:
  - Every type and member gets an orienting comment: Purpose, When to use, Expected outcome, Exceptions (rule 04). This includes tests and `.cjs` functions.
  - At most 6 parameters (rule 10). Aim for 600 lines in a file, and never pass 1,000 (rule 09).
  - No type named Utils, Manager, Helper or Service (rule 14).
  - No phase number, run number or decision label in code, tests, `doc/` or commit messages (rule 12). Milestone names such as G3 are allowed in `doc/` only.
  - Commit and push only when the stage that runs you allows it (rule 11). Never stage this plan. Never run `git stash`.
- Each phase is one commit, plus one commit for each fix to a rule. Finish a phase before you start the next one.
- Run only the targeted tests that the phase names. A later stage runs every suite.
- Build first, read the result, and only then trust `--no-build`. When `AgentWars.Host.Tests.exe` can't be copied (MSB3021), add `-p:OutDir=<repository>/AgentWars.Host.Tests/bin/alt/` to both commands.
- A test waits for a condition, never for a fixed time. It uses port 0, its own `TemporaryFolder`, and `Path.Combine`, and it passes on Windows and Linux. A limit that only catches a hang is at least five minutes.

### A Check Must Be Able to Fail

A gate that rests on a check that can't fail is worse than a gap. So every comparison that this plan adds or strengthens also does this:

- **It asserts the exact number of cases it compared.** The golden files are fixed, so use `Assert.Equal`, never `>=`.
- **It names every case that it leaves out,** and asserts how many there are. A bare `continue` isn't allowed.
- **One test proves that it finds a difference.** The test changes one value in a copy of the expected or actual data, and asserts that the comparison reports it. One such test for each comparison function is enough.

### When a Comparison Fails

1. Assume that the port is wrong. Read the reference at `v3.10.3` with `git -C ../agent-wars-public show v3.10.3:<path>` and find the cause.
2. If the port is wrong, write a small test that shows the cause, then fix the port.
3. If the test is wrong, for example because it rebuilds a state badly, fix the test and say how in a comment.
4. If neither can be fixed, add a row to **Known Mismatches** in `doc/parity-gate.md`: what differs, where, the cause with the reference file and symbol, and why it stays. The test then skips that one exact case, by match, turn, seat and field.

**Never loosen a comparison to make it pass.** Don't add a tolerance, compare fewer columns, drop a class of rows, or change a golden file. Copy a reference bug, and list it under **Reference Bugs Kept Until the End of the Port** in `doc/combat-rules-v4.md`.

When a fix needs more than one sitting, or changes a rule in a way that the reference doesn't clearly show, stop and report it.

### Privacy and Safety

- No test calls a real model. Model-led play in tests uses `FakeModelCalls`, the replaying calls of Phase 16, or `ScriptedModelServer`, with a made-up key. Remove `AGENT_WARS_OPENROUTER_KEY` from the environment of every process you start, except in Phase 20.
- **A load can spend money without a model option.** `--load` lets the models named in the file play as soon as the key is in the environment. Never load a file from a real-model match outside Phase 20.
- Recordings and match files are private. Use copies only, and never read, print or quote a prompt, reply or message from a real one.
- Never write the path of a recording, of the compiled reference copy, or of the folder that keeps the real-model matches in any file of the repository, this plan included. The stage's prompt gives you those paths.
- `../agent-wars-public`, `../agent-wars-godot` and `F:\Data` are read-only.
- Every host run passes `--matches` with a new temporary folder. Stop only processes that you started, by process ID.

### Working Beside the Network Session

Another session builds play between computers on `feature/vG6.1-network-play`. It changes the listener, the connections, how seats are claimed, and about 49 Core files that read a seat's kind. It also raises the match file format from 8 to 9, with a one-time upgrade of version 8 files.

- This branch doesn't change the listener, the connections or the protocol. It leaves the match file's version and tables alone, and adds only the key `turn_plans` (Phase 3), by the user's decision.
- **No test may pin version 8.** Use `MatchFileSettings.FormatVersion`. `DiplomacyConfigTests` pins it today. Leave that line to the other session.
- **`SocketTopology` keeps its public members.** Use only those.
- Keep edits to files in `AgentWars.Core` and `AgentWars.Host` small, and list every change to a rule in your report.
- Don't rename or move a shared test support file. Add members to it.

Both branches edit the members below. Its commits so far (`e43dfde`, `32df7dc`, `b95064a`, `ee492df`) don't touch `TurnCycle`, `AiConsultations` or `HostSession`. Its plan does so later:

| Member | This branch | The network session |
|---|---|---|
| `TurnCycle.Resume`, `BeginConsultations` | The new order (Phase 2) | Its pause goes at the top of `Resume`, and stand-in seats change hands just before the consultations begin |
| `TurnCycle.PlanningOpened`, `TurnOpening.WaitsForTurnPlans` | New | Starts the human turn clock at `PlanningOpened`, and not when the AI sides start. A beat clock starts only when `WaitsForTurnPlans` is false, because no beat is asked or resolved before that |
| `TurnCycle.PlayBattle` | The gate | Beat clocks and the pause |
| `TurnCycle.SeatHandedToAi`, `AiConsultations.StartSeat`, `AiConsultations.Pending` | The first starts a seat during a battle by the pending rule, and the others support it | Stand-in seats and a player who drops out. Both use the rule as it is, with no test for a kind of seat |
| `TurnCycle.RecordTurn`, `RecordBeat` | Untouched | Moves them out |
| `HostSession.HandleAsync`, `DropAsync`, `ServeFinishedAsync` | One case of the first | New events, and moves the other two out |
| `AiConsultations.Resume` | Seats that wait for the end of the battle | About 20 lines in the file |
| `SessionKeeper`, `SessionRestore`, `ConfigGroups.All`, `MatchState`, `LoadedStates.Prepare` | The kept plans (Phase 3) | Its options, the stand-in mark and the upgrade |
| `SeatSummary` | Only read | Gets `IsStandIn` |

Its changes to battles so far are small. `AiOnlyBeat.Finish` has another ending for battles between two humans only. `BattleParties`, `BattleSession`, `BattleEnd` and `BattleOffers` ask `CountsAsHuman` in place of `IsHuman`, because a stand-in seat has the kind AI and a mark.

## What Already Proves Each Criterion

Read this before you write a test. Don't rebuild anything in the second column.

| Criterion | Already proven | Weak or partly proven | Missing |
|---|---|---|---|
| 1. Every recorded turn and exported result | The golden tests over `reference/`: scenarios, strategic rules, 87 turns of combat draws, 27 recorded turns whole, 60 combat and 30 sealift turns whole, 50 turns of `ai-rules`, every strategic and talk prompt, battles and battle prompts, recorded replay, fog, routes, orders and agreements. `TurnParityTests.AnExportedMatchPlaysTheSameTurns` plays three matches on from their own states, with moves and edits only. Only the tests for whole private recordings are opt-in | The consultation, trigger, battle beat and battle exit tests leave out more than they say. Phases 5 and 6 list each case | **A match that has battles in it.** `ai-rules` and `talk-rules` were exported with battles off, and `battle-ai` holds only consultations inside a battle. So no test compares a strategic prompt, a talk prompt or a trigger after a battle. There is also no single list of the known mismatches |
| 2. H3 | `GoldenCoverageTests`, the tests beside it, and `HexRangeTests`: 18 of 18 functions pass. Four library differences are fixed and one h3-js bug is copied (`doc/architecture-v1.md`, Hex Geometry as Built). Coordinates are compared to 1e-9 degrees, and cells exactly | Nothing | Only the record of the evidence |
| 3. AI-only matches | `MatchRunnerTests.LocalModePlaysTenTurns`, `HostSessionSeatListTests`, `ModelMatchTests`, and `ManySidesSessionTests` (one global turn with five fake models) | Trial runs on 2026-12-18 finished on several maps with two to six sides, but nothing repeats or records them | The whole matrix of maps and sides, a match that ends by a victory rule, and the run with a real model |
| 4. Save, load and finish | `SavedMatchTests`, `HumanBattleLoadTests`, `LoadedModelMatchTests`, `SessionKeeperTests`, `PlanningBaseTests`, `BattlePlanningTests`, `LoadRunTests`, `HandoverLoadTests`, and `FullDetailTests.RecordedDrawsPlayBackToTheSameState` | Trial runs with scripted commanders, loaded between turns, ended equal except for the differences listed in Phase 14 | A comparison of final states from every saved point, mid-planning and mid-battle included, and with replies replayed from the consultation log |
| 5. All-human matches | `LocalModePlaysTenTurns("hh")`, and `ModelMatchTests.AMatchOfHumansOnlyMakesNoRequestEvenWithAKey` on one map with two seats | A trial with six human seats on the global map finished | Two to six seats on the global map and on one region that takes six, with a check that no model was called |
| 6. Hidden state over sockets | `NoClientReceivesAnotherSeatsUnitsOverSockets` | It plays three turns with empty orders and looks for unit IDs only. It cuts out the `otherUnits`, `unitSightings` and `births` sections before it looks, and takes the allowed units from the message itself. `NoClientReceivesAWordItMayNotRead` covers messages, but only in process | A match with real orders, fights and losses over sockets, and a check of every hidden field |

### How Criterion 4 Is Read

This is the user's decision: **from the open turn or beat of any saved state, the same player orders and the same recorded AI replies give exactly the same final state.** Loading itself doesn't change.

A load changes three things on purpose (`doc/save-files.md`):

- **Orders that were not resolved are lost.** The file holds the base of the open turn or beat. A player gives the orders again.
- **AI seats plan the open turn or beat afresh.** The run asks again, from the same base. The plans for the turn that were made before an open battle's first beat come from the file (Phase 3).
- **In the client, planning is off until Start is pressed.** The console starts it at once.

The test therefore feeds the second run from the log of the uninterrupted run: the commands of the human seats, the model replies, and the draws that have no seed. It also requires that the loaded run asks each question with exactly the same text and makes the same draws, which shows that the load brought everything back.

**A seat that changes hands at a load is left out on purpose.** Handing a seat over changes the match by design, so there is no uninterrupted match to compare with. `HandoverLoadTests` covers what it must and mustn't change.

## Phases

| Phase | Result | Criteria |
|---|---|---|
| 1 | A world-map plan can wait through a battle | 1 |
| 2 | The AI sides plan the turn while an offered battle is open | 1 |
| 3 | The match file keeps those plans | 4 |
| 4 | The evidence document | 1, 2 |
| 5 | Consultation and trigger comparisons without hidden gaps | 1 |
| 6 | Turn and battle comparisons without hidden gaps | 1 |
| 7 | Golden data of whole matches with battles | 1 |
| 8 | Test support that rebuilds and compares a match with battles | 1 |
| 9 | The turns and battles of those matches compared | 1 |
| 10 | Their prompts, consultations and triggers compared | 1 |
| 11 | One of those matches played through, and the documents corrected | 1 |
| 12 | The match matrix tool | 3, 5 |
| 13 | Small matrix tests in the ordinary suite | 3, 5 |
| 14 | Loading at every saved turn, with scripted commanders | 4 |
| 15 | Loading at every saved beat, and twice | 4 |
| 16 | Loading with model replies replayed from the log | 4 |
| 17 | Hidden state in a match with real play, over sockets | 6 |
| 18 | Two runs that differ only in hidden things | 6 |
| 19 | Every long check run and recorded | All but the real model |
| 20 | The run with a real model. **Waits for the user's go-ahead** | 3 |
| 21 | The gate is declared, and the documents change status. **Only when every criterion has evidence** | All |

Phases 7 to 11 go in order. Phases 14 to 16 go in order, and so do 17 and 18. Phases 1 to 3 come first, in order, and nothing else goes into their commits. After them the groups 5 and 6, 7 to 11, 12 and 13, 14 to 16, and 17 and 18 don't depend on each other.

---

## Phase 1: Let a World-Map Plan Wait Through a Battle

The user decided that the AI sides plan a new turn **while an offered battle is open**, as the reference does. Phases 1 to 3 build that. They come first because the network session wants the change early and every comparison after them runs on the new order. Keep them in adjoining commits that hold nothing else (Phase 2 may be two). **Phases 2 and 3 must merge together:** with Phase 2 alone, a match loaded in a battle would give its AI sides their hires and builds twice.

This phase changes only `AgentWars.Core`. The host still fights the battle first, so nothing that a player sees changes.

### What the Reference Does

Read at `v3.10.3`. Write these facts into the comments and documents that the three phases touch:

| Question | Answer | Where |
|---|---|---|
| When are the AI sides asked? | Once for the turn, after the offer is answered and the turn has resolved. For a player, the battle opens first and ends the playback, and that sends the notice that starts the consultations | `src/main/ipc/meleeInterceptResolveIpc.ts:116-132`, `src/renderer/gameplay/readyHandler.ts:278-291, 369-373`, `src/renderer/tactical/tacticalIpcHandlers.ts:24-35` |
| What do they read? | The board after the turn and before the first beat. Their strategic talk round runs first | `src/main/ipc/readyIpcResolutionMapping.ts:255-298, 445-464` |
| Does the battle wait? | Yes. A beat is refused while they are asked, and the battle's own talk and consultations start only after the last strategic answer | `src/main/ipc/tacticalCommitIpcHandler.ts:65-67`, `src/renderer/openRouter/openRouterControls.ts:155-158, 192-200` |
| Is a seat in the battle asked twice? | Yes: first for the turn and then for the beat, never both at once | `src/main/openRouter/commanderPool.ts:337-356, 526-531` |
| What happens to the plans? | They are stored, kept through the battle, and played at the next Ready. The seats aren't asked again. Standing orders and orders of units that the seat has lost are dropped then | `commanderPoolSettle.ts:209-219`, `commanderReadyGather.ts:129-177` |
| Can a battle change a stored plan? | In one way. When a battle's answer changes the list of spared sides, the attacks that the engine chose against them are aimed again | `holdAutomaticFireAgainstStoredPlan.ts:63-108` |
| When a battle ends or a player leaves it? | Only the battle's calls stop. A strategic consultation runs on | `commanderPool.ts:395-404` |
| Deadlines? | Each consultation has its own from its start, and none pauses. No beat resolves meanwhile, so none runs across a beat | `commanderPool.ts:466-478, 665-666` |
| Callbacks? | The battle's start puts away the callbacks of its AI parties and its end brings them back. So callbacks that a party sets in the strategic answer during the battle are lost, a kept reference bug | `src/main/openRouter/tacticalCallbackSubscriptionLifecycle.ts:79-106, 247-286` |

### What to Change

1. **A strategic consultation during a battle.** `ConsultWorkspace` takes a battle view whenever the state has a battle that the seat fights in, so today a party would get the battle's prompt and tools. Say it explicitly: `ConsultOpening.Begin` opens a strategic workspace, with no battle view, whatever the state holds. `ModelCommander`'s battle path opens one with it. The workspace's state keeps the battle either way. Keep the present constructor for the tests, or change its callers, whichever edits fewer lines.
2. **Callbacks of a consultation that gave no answer.** `SeatPlanning.PutInto` writes the whole memory. When a battle ends while a seat is still being asked, the seat's callbacks come back, and a failed consultation would then overwrite them with the empty list that it started from. Keep the live callbacks when no answer was applied. An applied answer replaces them, as in the reference.
3. **A new aim for a kept plan.** Port `repickStoredPlanAttacks` with `holdsOnlyListedEnemies` as a pure function in `AgentWars.Core/Orders`. `ReplyOrders` gets the engine's attacks from `TempoRuleAttacks.Merge`, so return them beside the orders and carry them in `ModelPlan`. Add the new member to `ModelPlan` as an optional last parameter with an empty default, so that no caller in `AgentWars.Host` or the tests changes.

### Tests

| Test | Proves |
|---|---|
| `AStrategicWorkspaceHasNoBattleViewWhileItsSeatFights` | A party's strategic system prompt, user prompt, talk prompt and tool list are the same text with the battle open as with `Battle = null` |
| `AFailedConsultationKeepsTheCallbacksOfAnEndedBattle` | Point 2, and an applied answer replaces them |
| `APlanIsAimedAgainWhenASideIsSpared` | Only an attack that the engine chose and whose hex holds no other enemy moves to a new target or goes away. A model's own attack stays |

**Check:**

```powershell
dotnet build AgentWars.slnx
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~AgentWars.Core.Tests.Consultations|FullyQualifiedName~AgentWars.Core.Tests.Replies|FullyQualifiedName~AgentWars.Core.Tests.Battles.Briefing|FullyQualifiedName~CommanderTools|FullyQualifiedName~AStrategicWorkspaceHasNoBattleViewWhileItsSeatFights|FullyQualifiedName~AFailedConsultationKeepsTheCallbacksOfAnEndedBattle|FullyQualifiedName~APlanIsAimedAgainWhenASideIsSpared"
dotnet test AgentWars.Host.Tests --no-build --filter "FullyQualifiedName~AgentWars.Host.Tests.Commanders|FullyQualifiedName~AiConsultationsTests"
```

---

## Phase 2: Plan the Turn While the Battle Is Open

### The Order

1. The turn resolves, and the first chosen battle opens, as today.
2. **The turn's opening consultations start at once**, talk round first.
3. **The battle waits for them.** It starts no talk, asks for no beat orders and resolves no beat until every active AI seat has its plan for the turn. A human party may look, edit cargo and press Ready for the beat meanwhile. The beat resolves when the AI sides are done.
4. The beats are played. The plans stay.
5. The next chosen battle follows, with no new consultation.
6. **Planning opens for the human seats** when the last battle has ended. The AI sides already have their plans.

A battle that a human starts **during planning** keeps the order that the user approved: the AI commitments are withdrawn, the consultations stop, and the AI sides plan again after the last battle. This holds also when it follows an offered battle. It resets `TurnOpening`: the gate is open, nothing is pending, the consultations are due after the battle, and `PlanningOpened` runs again when that battle has ended (it runs once for each opening of planning, not once for each turn).

### The Gate and Its Pending Seats

"Every active AI seat has its plan" is **not** the rule, because a seat can become an AI seat in the middle of a battle (a handover now, a player who drops out later) and has no plan for the turn. The rule is about the seats that were asked:

- `AiConsultations` keeps a set of **pending** seats: seats whose answer for the turn is awaited. A seat enters it in each place that starts a consultation, a stand-in plan or a talk wait (`Start`, `StartSeat`, `Restart`, and the deferred starts) and leaves it when `Take` returns that seat's accepted answer. A dropped late answer doesn't remove it. Stop and cancel keep a seat pending until their standing-orders answer is taken, so the turn can't resolve before it.
- **The gate is closed** while a battle is open and some active seat is pending. A seat that is knocked out, or that is no longer an AI seat, doesn't count, so nothing waits for it. Nothing else closes it: it is read when asked, not remembered.
- `TurnOpening.WaitsForTurnPlans` (public, read-only) is that fact. `PlayBattle` and the network session's beat clock read it. It is true only while the gate is closed.
- **`PlanningOpened` asks every active AI seat that has no commitment and isn't pending.** That one rule covers a seat handed over after the gate opened, a seat that the player started again or gave a new model after the first beat, and a seat that a load found without a plan. A turn can never wait for an AI seat that nobody asks, because `CanResolve` needs every seat's commitment and this is the one place that asks the rest.
- **A seat that becomes an AI seat, or is asked again, is asked at once** when the gate is closed (it joins the pending set, so the gate stays closed until it commits) or when no battle is open. While a battle is open and the gate is open, also before the first beat, it waits for `PlanningOpened` (the first beat is never held for a late seat). A seat is never asked for its turn while its beat is being asked, and never asked twice.
- A seat that is a **party** of the battle is asked like any other. While the gate is closed `PlayBattle` neither starts its battle consultation nor commits its empty beat, so the turn call comes first. After the gate opened a handed-over party is played per beat by the scripted commander, and its turn waits for `PlanningOpened`.

### Why the Old Race Can't Return

Today `StartConsultations` waits for the battles because an opening consultation once raced a battle's talk, and a side was then sometimes asked for beat orders without the other side's message. `TheTwoPartiesTalkBeforeEitherIsAskedForOrders` guards that. The new order removes the overlap in another way: opening talk, opening orders, battle talk and battle orders follow each other, behind one gate. So one commander also never has two calls at the same time, each call keeps its own deadline, and memory and cost are added one after the other.

Keep that test, and make it stricter: record the opening calls too, and require all of them before the first battle call.

### Where the Code Goes

Put the new state and rules in a new class, `AgentWars.Host/Sessions/TurnOpening.cs`. It holds whether the opening consultations are due, whether they run with the battle or after it, whether every active AI seat has committed, and which seats must be asked again after the battle. `TurnCycle` has 559 lines and `AiConsultations` 552, so add as little as possible to them. **Leave `RecordTurn` and `RecordBeat` where they are.** The network session moves them.

| Member | Change |
|---|---|
| `TurnCycle.StartConsultations` | Only notes that the consultations are due, and whether they run with an open battle or after it. `Complete` and `HostSession.RunAsync` still call it. A turn that opens with a battle, and a new session that starts with one, run them with it. A loaded match runs them after it until Phase 3 tells the two apart, so `TurnOpening` is told whether the match was loaded |
| `TurnCycle.Resume` | The order is: announce offers, complete a held turn, **begin the due consultations**, play the battle, open planning. The begin step stands in one `if` with nothing else in it, so that a pause or a change of a seat's commander can go just before it. It skips consultations that are due after a battle while one is open |
| `TurnCycle.BeginConsultations` | Stays the only method that starts them, and `Resume` its only caller |
| `TurnCycle.PlayBattle` | After the answer to an AI-only offer and before the loop over the AI parties, returns false while `WaitsForTurnPlans` is true. Below the gate nothing changes: the pause of a battle whose human has dropped, vacant parties, `ObserverReady` and the console |
| `TurnCycle.PlanningOpened` (new, private) | Runs once for each opening of planning: when the last battle has ended, or at once when the turn has none, and again after a battle from planning. It asks the seats named in **The Gate and Its Pending Seats**. The comment says that this is the moment when the human seats may plan, and the place for a human turn clock |
| `TurnCycle.StartBattle` | As today, with the consultations due after the battle |
| `TurnCycle.SeatHandedToAi` | Withdraws the seat's commitment, then starts the seat at once when the rule in **The Gate and Its Pending Seats** says so, and otherwise leaves it to `PlanningOpened`. Today it does nothing during a battle, and with the new order nothing would start the seat later, and the match would hang. Do not test for stand-in seats or any other kind of seat: the rule needs only the seat's kind, its commitment and the pending set |
| `HostSession.HandleAsync`, the case of `ConsultationSettled` | Accepts an answer during a battle. Drops it only while consultations are due or the turn is held, which covers a battle from planning |
| `SessionKeeper.BeginPlanning` | Keeps the base also when a battle is open (Phase 3 says what is written) |
| `BattleConsultations.Take` | After it takes over the plan of a beat, aims the seat's kept plan again when the list of spared sides changed (Phase 1) |
| `AiConsultations` | Keeps the pending set. `Start` takes an optional list of seats to leave out, for a load that brought plans back and for seats asked again, and its talk round then holds only the seats asked. `Resume` and `Restart` ask at once only when the rule says so, and otherwise leave the seat uncommitted and not pending, for `PlanningOpened`. It exposes `IsPending(seat)` and `Pending` for the gate. It also gets `Restore` for Phase 3, which marks restored seats as having their own plan or standing orders, as `Accept` does |
| `TurnOpening` | Holds the due flag and its mode, the loaded flag and `WaitsForTurnPlans`, which it reads from `AiConsultations.Pending`, `Commitments` and `HostedMatch.IsActive`. It gets those three as delegates, so it needs no reference to `TurnCycle` |
| `CommanderEvents.Handle` and `Change`, `AiConsultations.Resume` | See below |

### Stop, Start and a New Model During a Battle

- **Stop** settles the open consultations with standing orders, so the battle goes on.
- **Start, and a new model for a seat that has only standing orders.** The rule in **The Gate and Its Pending Seats** decides for each seat: asked at once, joining the pending set, or left to `PlanningOpened`, because the board has moved and a second call could overlap with a beat's call. `AiConsultations.Resume` must not withdraw and restart a seat that is left to `PlanningOpened` at once, and `Restart` must not either. `BattleConsultations.ResumePlanning` works as today in the second case, and after the gate opens in the first.
- A seat that has its own plan keeps it, and a new model counts from the next turn, as today.
- A single commander that the player cancelled isn't asked again by itself.

### Tests

In `AgentWars.Host.Tests/Sessions/Battles/TurnOpeningTests.cs`, with waits for conditions only:

- The order of calls: opening talk, opening orders, battle talk, battle orders, for two led parties and one led seat outside the battle. Each seat never has two open calls.
- The opening prompts show the board before the first beat.
- A human's beat, given early, resolves only after the last opening answer.
- The plans survive the battle and a second waiting battle. No seat is asked twice. The next turn plays their orders, and the orders of a unit that the battle destroyed are dropped, for a led and for a scripted seat.
- The opening consultations time out or fail, and the battle goes on. The clock is a `ManualTimeProvider`.
- A player leaves the battle while the AI sides plan, and their plans still count.
- A battle from planning after an offered battle: the sides plan again, once.
- Stop and Start before the first beat and between two beats, a new model, a seat handed over during a battle, a paused battle, an observer that is ready early, a console match with no observer, and a knocked-out side.
- `PlanningOpened` runs once for each opening of planning, after the last battle, and again after a battle from planning. Read it through a test hook or the statuses, not through a log line.
- **A seat becomes an AI seat in the middle of a battle** (a loaded match, host seat hands a human seat over; the battle's human party is the case with the most state). One test for each moment, each ending with the turn played to the next one, no seat asked twice and no hang:
  1. While the gate is closed, the seat is not a party: it is asked at once, the gate stays closed until it commits, and its plan is played.
  2. While the gate is closed, the seat is a party of the battle: its turn call comes first, then its beat is played by the scripted commander (the beat starts only after the gate opens), and `Reshaped` has cleared its old beat plan and its Ready.
  3. After the gate opened and before the first beat, party or not: it is asked at `PlanningOpened`, and the first beat is not held for it.
  4. After the first beat: the same.
  5. After the last battle, when planning is open: the existing rule (asked at once).
  6. The seat is knocked out or handed back before it answers: the gate opens, and a late answer is dropped.
- **The gate follows the pending set.** A test that has a seat hand over, then stop, then start planning again, while the gate is closed, and checks `WaitsForTurnPlans` and the status of each seat after each step. Another one: the only pending seat is knocked out by the end of its own battle (a player leaves, a destroyed home), and the gate opens.
- **No AI seat is left unasked.** A test that plays each route above and asserts that, at the first moment when every battle has ended and planning is open, every active AI seat is committed, pending or about to be asked, with nothing else able to resolve the turn.
- Orders of a unit that the battle destroyed are dropped for **a built-in seat too**: today `OrderMerge` filters only some order kinds by owned units, and a led seat's orders go through `OrderGathering`. Check each kind of order in `OrderMerge` and `OrderGathering` against `commanderReadyGather.ts:129-177`, and fix a gap in Core with a small test of its own.

These tests assume the old order and must change, without losing what they check: `EachBattleConsultationCountsOnTheStatusBoard` (its opening call never returns, so the battle would never start), `AConsultationThatRunsOutOfTimeGivesAnEmptyPlan`, `HumanAgainstModelBattleTests`, `LoadedModelMatchTests` and perhaps `HandoverLoadTests`. `AModelLedSeatPlansAgainAfterTheBattle` and the two scripted ones beside it must pass unchanged.

### Documents

- `doc/combat-rules-v4.md`, **AI seats plan again after a planning battle**: only a battle from planning.
- `doc/hybrid-ai.md`: the order of the calls, and remove **No new aim for a stored plan**.
- `doc/architecture-v1.md`, Battles, and `doc/multiplayer-v1.md`, As Built: the new order and the gate.
- `doc/ux/modes-and-transitions.md`, The Ready After a Battle and its deviation: after an offered battle the AI sides have planned already, so Ready is pressed at once, as in the reference. After a battle from planning it still waits.

`AgentWars.Godot` needs no change, because it reads the statuses. Run the client once with a player's battle against an AI side, and check that the battle opens, the cards show Planning first, the early Ready waits, and Ready is pressed after the battle.

**Check:**

```powershell
dotnet build AgentWars.slnx
dotnet test AgentWars.Host.Tests --no-build --filter "FullyQualifiedName~AgentWars.Host.Tests.Sessions&Category!=TwoProcess"
dotnet test AgentWars.Host.Tests --no-build --filter "FullyQualifiedName~AgentWars.Host.Tests.Saving"
```

Run `TurnOpeningTests` and `BattleConsultationTests` 20 times in a row. The old race failed about one run in ten.

**Size.** `TurnCycle`, `AiConsultations`, `HostSession` and `HostedMatch` are at 552 to 572 lines, and this phase and the next add to them. Each file that would pass 600 lines gives a cohesive piece to a new file first (for example the pending set and its rules to `TurnOpening`), and the move is part of the same commit. Never leave one above 600 for a later cleanup.

**Two commits are allowed here.** First the order, the gate, `PlanningOpened` and their tests, with the cases of Stop, Start, a new model and a handover left as they behave today but without a hang (they start the seat at once when no beat has resolved, and at `PlanningOpened` otherwise). Then the rules of those four and their tests. Phase 3 follows both.

---

## Phase 3: Keep the Turn's Plans in the Match File

The user decided this: the version 8 file gets one more key, which is written only in a turn that opens with a battle, and a file without the key loads as today. Don't merge Phase 2 without this phase.

### Why

The plans live only in memory. The file holds the live state during a battle, and after the opening that state has the plans' hires, builds, memory and spent credits in it, but not their moves and attacks. A load would ask again and apply all of that twice. The reference stores the plans in its database (`ai_pending_orders`), so a save in a battle has them. The user's criterion asks for the same result from every saved beat. An older program would ignore the key, ask again, and apply the plans twice. Version 9 of the network session shuts older programs out soon.

### What Is Written

The table `game_config` gets the key **`turn_plans`**. Its value is JSON, written with `StoredJson`, so the names are in camel case and IDs and cells are text:

```json
{
  "turn": 7,
  "seats": [
    {
      "seat": "<seat id>",
      "model": true,
      "standing": false,
      "orders": { "boardings": [], "moves": [], "rangedAttacks": [], "airStrikes": [], "ferries": [], "airDrops": [], "missileLaunches": [] },
      "engineAttacks": { "ranged": [], "strikes": [] }
    }
  ]
}
```

| Field | Meaning |
|---|---|
| `turn` | The open turn. A key for any other turn is ignored |
| `seats` | In seat order. Empty while the sides still plan. The key itself says that the turn opened with a battle |
| `model` | True when a model planned it, false for the built-in commander |
| `standing` | True when the seat has only standing orders because planning was off or stopped, so Start may ask it again |
| `orders` | The seat's `OrderSet`, or null when a model gave none. The turn then plays standing orders, as without a load |
| `engineAttacks` | The attacks in `orders` that the engine chose (a `TempoSweep`), for the new aim of Phase 1. Empty for the built-in commander |

Add it as a config group, `TurnPlansConfig`, beside `ChosenBattlesConfig`, and as the property `MatchState.TurnPlans`, which only the file uses, like `ChosenBattles`. It's null in a match that is being played and is filled in by `SessionKeeper.Build`. No view may show it. The history frames copy `game_config` whole, so they hold the key without more work. A value that can't be read is refused as `Damaged`, like every other stored value.

**One rule decides what is in the list: a seat is listed exactly when the written state already holds that seat's plan.**

| Moment | State that is written | List |
|---|---|---|
| A turn with no battle, as today | The base from before the consultations | No key |
| A turn that opens with a battle, until every AI seat has its plan | The base from before the consultations, with the battle in it | Empty |
| From then to the end of the turn, the planning after the battle included | The live state | Every seat with a plan |
| Seats asked again (Phase 2) | A new base, taken just before | The other seats |
| During and after a battle from planning | As today | No key |

`Complete` writes the new turn before its consultations start, so `TurnOpening` must know by then that the turn opens with a battle.

While the base is written, every accepted change goes into it as well. Two changes are new: a cargo edit in the battle, and a player who leaves the battle. For the second, end the battle on the base too, and take a battle that starts next from the live state, because its placement drew random numbers.

### What a Load Does

- **A key for the open turn:** listed seats get their commitment and their kept plan back and aren't asked. The other active AI seats are asked in one of three ways, by the rule of Phase 2:
  - **Battle open and no beat played** (the battle's beat number is still the first): at once, behind the gate, with the battle open. They are pending.
  - **Battle open and a beat played:** not at once. `PlanningOpened` asks them, because a call for the turn could meet a call for a beat.
  - **No battle open and none waiting** (the file was written after the battles, while a plan was still out): at once, as at the start of a turn.
- **The battle can't be restored** (`BattleSession.RestoreIfConsistent` dropped it): the key is ignored and the match loads as a turn with no battle.
- **No key, and a battle is open or waiting:** the sides plan after the battles, as today. That is a battle from planning, or a file from before this change.
- **A key for another turn, or a seat that changes hands at the load, in either direction:** that plan is dropped, and the seat counts as unlisted.
- With planning off, as the client loads a match, an empty list gives standing orders. Start asks at once when the rule of Phase 2 says so.
- **The loaded session takes the key out of its state** once it has put the plans back (`TurnPlans` is null again), so that nothing but the file holds it, and a comparison of final states (Phases 14 to 16) never sees it.

### How the Parts Reach the Plans

The keeper is built before the turn cycle, and the plans live in three places: `TurnCycle.Commitments` (a built-in seat's `OrderSet`), `HostedMatch` (`_modelPlans`, a led seat's orders) and `AiConsultations` (which seats are standing or have their own plan). So:

- `SessionKeeper` takes a `Func<TurnPlansConfig?>` that `HostSession` sets once its parts exist. `TurnOpening` builds the value: it knows whether the turn opened with a battle, whether the gate is closed, and reads the three places. It gives null whenever the table of moments says "No key".
- `HostedMatch` gets a read-only view of the plans and a way to put one back, both for led seats only. `TurnCommitments.Commit` and `AiConsultations.Restore` do the rest of the putting back. Keep these members small, because `HostedMatch` has 572 lines.
- `engineAttacks` come from `ModelPlan`, as Phase 1 says. A restored plan carries them, so that a later battle answer aims the plan again.

### Tests

Put the first two in `AgentWars.Core.Tests/Storage/TurnPlansConfigTests.cs` and the others in `AgentWars.Host.Tests/Saving/TurnPlansTests.cs`. The second group goes through a real file:

| Test | Proves |
|---|---|
| `ThePlansComeBackAsTheyWereWritten` | Every field, null orders included |
| `TheKeyIsWrittenOnlyWhenThereAreTurnPlans` | No key for a state without them, so such a file is the same as before |
| `AFileWithoutTheKeyLoadsAsBefore` | A file with no battle, and one with an open battle whose key was deleted with SQL. In the second, the sides plan after the battle |
| `ALoadInABattleAppliesHiresAndBuildsOnce` | A model-led and a built-in commander each hire and build. The match is loaded at the second beat and played to the next turn. Each hire, build and spent credit is there once, no side was asked for the turn again, and the moves are played. The end equals the one of a match that wasn't loaded |
| `EachMomentOfTheTurnIsWrittenByTheRule` | One case for each row of the table of moments above |
| `APlanOfAnotherTurnOrAHandedSeatIsDropped` | The two dropped cases |
| `ThePlansReachNoClientAndNoLog` | No message to a client and no log line holds the key's content |
| `ALoadFindsEveryMomentOfTheOpening` | One case for each way a load asks the unlisted seats (battle open with no beat played, a beat played, no battle, battle not restorable), and for a seat that goes between a human and the AI at the load. In each, nothing hangs, no seat is asked twice, none goes without a plan, and the turn is played to the next one |
| `TheLoadedStateHoldsNoPlans` | After the plans are back, the session's state has `TurnPlans` null, and a second write holds the key again only while the rule says so |

### Documents

- `doc/save-files.md`, **What a Load Brings Back**: the plans of a turn that opens with a battle come back. They are no longer lost.
- `doc/save-files.md`, the version rule (**Its own format**): add the exception. `turn_plans` was added without a new version, by the user's decision. A file without it is complete and loads as before. An older program of version 8 ignores the key and would apply the plans twice. The rule stands for every other change.
- `doc/architecture-v1.md`, Battles: the plans are stored with the battle.

### What Version 9 Must Carry

For the network session, which owns version 9:

- **The upgrade needs no step for the key.** It adds columns and leaves `game_config` alone, so the key stays as it is. It must not remove the key, and must not add one to a file that has none, because a missing key has a meaning.
- The upgrade tests get one version 8 file with the key and an open battle, which comes through with the same value.
- `TurnPlansConfig` stays in `ConfigGroups.All` when both branches add their group there.
- The reader of version 9 keeps the rule for a missing key.
- A seat that the stand-in played and that goes back to its player at the load loses its entry, like any seat that changes hands. `LoadedStates.Prepare` is the place for both.

**Check:**

```powershell
dotnet build AgentWars.slnx
dotnet test AgentWars.Host.Tests --no-build --filter "FullyQualifiedName~AgentWars.Host.Tests.Saving|FullyQualifiedName~TurnOpeningTests|FullyQualifiedName~HiddenState"
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~AgentWars.Core.Tests.Storage"
```

---

## Phase 4: The Evidence Document

Create `doc/parity-gate.md` and register it in the index of `doc/README.md`, as **Open**. Its sections:

1. **Status.** "Open", with the criteria that still lack evidence.
2. **Criteria.** One subsection for each of the six: how it is read, the tests or runs that prove it by name, and the latest result with date and commit.
3. **Known Mismatches.** One table: what differs, where, cause in the reference, the test that skips it, and why it stays.
4. **Limits of the Comparisons.** One table of what a test leaves out on purpose, and the reason.
5. **Checks Run by Hand.** Each long check with its exact command, what it proves, and its last result. No machine path and no path of a private file.
6. **Limits of the Proof.** Link to **Limits of the Whole-Turn Comparison** in `doc/architecture-v1.md`. Don't copy it.
7. **What to Run Again.** The list from **After the Network Work Merges** below.

Fill criterion 2 completely now.

### The First Known Mismatches

| What | Cause |
|---|---|
| `islands` turn 4, `opponent2`: the moves differ | **A Reference Bug the Port Does Not Copy** in `doc/architecture-v1.md`. Link to it |
| In a watched battle between two AI sides, the parties' callbacks are put away before the host decides who is consulted. In the reference, that decision runs just before such a battle opens, so a callback of a party can still fire. With a human in the battle the reference has the port's order | `readyHandler.ts:328-340, 369-373` waits for the playback when nobody plays, and the playback's end starts the consultations |

The second row was found while this plan was reviewed. The two steps are only moments apart in the reference, so the port keeps one order for both kinds of battle.

### The First Limits

These exclusions have a good reason. Check that each reason is in a comment beside the code, and add a row for it:

| Where | What is left out |
|---|---|
| `GoldenCheck`, `ExportedMarchTests` | Differences under 1e-9 in coordinates and in march costs |
| `DrawDifferences`, `ExportedOfferTests` | Random streams that made no draw |
| `AiComparison` | Credit rows of 0. The order of hire orders and the unit counters are taken from the reference. Entry and order IDs are blanked |
| `RecordedMoveTests` | Units that fly, are missiles, or are carried |
| `RecordedProductionTests` | Hexes, units and credits of knocked-out sides, and fortifications that didn't survive |
| `RecordedRouteTests`, `RecordedBattleTurnTests` | Read each one and write down what it leaves out |
| `ExportedSealiftTurnTests` | Standing orders of every side but Neutral |
| `RecordedOperationTick` | Takes launched operations from the recording |
| `FactDifferences` | Checks `removedBySeat` and `marched` only for the keys that the reference lists |

When a reason is missing, find it, or remove the exclusion.

### One Stale Comment

`AgreementEnforcementCause` says that the cause `match_opened` waits until the host can load a match. Loading exists, and `LoadedStates.Prepare` enforces the limits with `OptionsChanged`, after it has returned a finished match unchanged. That matches the reference. Correct the comment only.

**Check:**

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Geometry"
```

**Done when:** the document exists with both tables, and criterion 2 has its evidence.

---

## Phase 5: Consultation and Trigger Comparisons Without Hidden Gaps

Files to read first: `ConsultationReplayTests`, `ReplyOrdersReplayTests`, `ExportedTalkReplayTests`, `BattleConsultationReplayTests`, `ConsultEventsTests`, and `AiComparison` in `Support`.

`AiComparison.Differences` gives **one line for each table**. So a filter that drops a line because it mentions one key also drops every other difference in that table.

### What to Change

The last column says what a trial on 2026-12-18 found.

| # | Where | Today | Do this | Expect |
|---|---|---|---|---|
| 1 | `ConsultationReplayTests.ReplayAsync`, `ReplyOrdersReplayTests` | Drop each line that mentions `ai_combat` | Remove the filter | No difference |
| 2 | The same two | Drop each line that mentions `fog_new_contacts`, and so all of `commander_config` | Before the run, clear `Memory.NewContacts` of **the consulted seat only**, then remove the filter. The reference clears them when it evaluates the triggers (`consumeFogNewContactsForPlayer` in `afterResolution.ts`), and the port does it in `ConsultEvents.Evaluate`, which these tests don't run. Say so in a comment | No difference |
| 3 | The replay tests of `ai-rules` and `talk-rules` | Compare no table after a consultation that failed. There are 7 in each folder | Compare them too. Run `ConsultEvents.Evaluate` first for those cases, because a failed call doesn't clear the combat marks that the evaluation adds | Without the evaluation, `ai_combat` differs in `europe` turn 10 `opponent3` and turn 11 `opponent2`. With it, no difference |
| 4 | The same tests | `standing_orders` isn't in `AllTables` or `TalkTables` | Add it to the tables that these tests compare | No difference in `talk-rules`. Not seen separately in `ai-rules` |
| 5 | The loop over `toolInvocationCounts` | Skips a tool group that the port doesn't have | Fail on a missing group. See **The Events Count** | `events` is missing in every consultation that applied an answer |
| 6 | `ConsultEventsTests` | Doesn't compare whether the seat is consulted | Compare `decision.Consult` with the exported `consulted`. A failed call is exported as not consulted, so count a consultation with an exported request as asked. In `talk-rules`, use `ConsultOpening`, because an unread message also causes a consultation | 7 failed calls in `ai-rules`. `fall` turn 6 `opponent3` differs when only `ConsultEvents` is used. Find out whether the unread message explains it |
| 7 | `ConsultEventsTests` | Never reads the `evaluations` in the 36 `talk` steps of `talk-rules` (106 evaluations) | Compare them as well: overrides, subscriptions, combat marks and contacts | No other difference |
| 8 | `AnEvaluationConsumesNewContactsAndAdds…` | Starts from a state that may have no new contact, so it can't fail | Start with at least one contact, and assert that it was there | None |
| 9 | `BattleConsultationReplayTests` | Compares only `ai_callbacks` after each of the 21 battle consultations | Compare `TalkTables` and `standing_orders` | 21 differences, all in `propaganda`, because the comparison leaves the port's battle broadcasts out. Phase 8 adds them. Until then compare every table but `propaganda`, with a comment |

### The Events Count

The reference counts the callback subscriptions that an answer sets as uses of the group `events` (`toolInvocationCounts['events']` in `src/main/openRouter/requestOrdersApplyParsed.ts`). Its Commanders tab shows that number. The port has no such count, and `doc/ux/opponent-tab-tool-groups.md` says that Events always shows 0, which is wrong.

1. Return the number of applied subscriptions from the code that applies them, and add it to `ConsultResult.ToolCounts` under `events`, for strategic and battle consultations that applied an answer. Don't add a tool group to `ToolGroups.Registry`.
2. Carry it to `CommanderStatus.ToolCounts` when the consultation settles, so that the cell shows it. Other counts arrive call by call, so set this one once.
3. Correct the sentence in `doc/ux/opponent-tab-tool-groups.md`.

**Check:**

```powershell
dotnet build AgentWars.slnx
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~AgentWars.Core.Tests.Consultations|FullyQualifiedName~ExportedTalk"
dotnet test AgentWars.Host.Tests --no-build --filter "FullyQualifiedName~CommanderStatus"
dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~ToolGroups"
```

**Done when:** no row of the table is left, each comparison asserts its exact number of cases, and a changed value is reported.

---

## Phase 6: Turn and Battle Comparisons Without Hidden Gaps

None of this was tried before the plan was written, so expect findings. Files to read first: the `Exported*` and `Recorded*` tests in `AgentWars.Core.Tests/Battles`, `AiComparison`, `AiMemoryStates` and `ExportedAiTurnTests`.

| # | Where | Today | Do this |
|---|---|---|---|
| 1 | `ExportedBeatTests`, `ExportedBeatAfterTests`, `ExportedBeatPhaseTests`, `ExportedHumanMarchTests`, `ExportedOpponentDraftTests` | Skip the 22 exported beats that have cargo slot `edits` before them | Apply the edits with the port's slot edit rules (`SlotEditsTests` shows them), then compare the beat like the others |
| 2 | `ExportedBeatAfterTests` | Skips the 27 beats between two AI parties. `ExportedAiOnlyBeatTests` compares their battle, but not the match after it | Compare the strategic state, losses and reports of those beats too |
| 3 | `ExportedBeatAfterTests` | Leaves out a case in which the port gives no result | Fail, except for the 13 exported failures, which must fail in the port too |
| 4 | `ExportedBeatAfterTests` | Looks only for the wanted infrastructure rows | Also fail on a row that only the port has |
| 5 | `ExportedExitTests` (24 exits) | Compares units and callbacks. An expected note that is absent can pass | Compare rubble, control, fortifications, damage, standing orders and notes as well, in both directions |
| 6 | `RecordedBeatTests` | Accepts any end reason where the recording says `unknown` | Assert how many there are, and list them under Limits of the Comparisons. The reset of the sub-units before each beat stays, also listed |
| 7 | `OrderRow` in `AiComparison` | Leaves out the waypoint index, turn ends, turns remaining and next move | Add each one that the exported table holds |
| 8 | `AiMemoryStates.Config` | Lists the keys it compares, and leaves out `unit_id_sequence_*`, `unit_display_sequence_*`, `queue_paused_hexes` and `sight_cue_seen_units` | Compare all four after a turn. Then fail on a key that is neither compared nor in a named list of exclusions with a reason |
| 9 | The `seats` and `turn_state` comparison | Leaves out the knockout reasons, doctrine, nickname and phase | Add them |
| 10 | Every golden test that asserts a number of cases with `>=` or `>` | Passes when cases go missing | Assert the exact number. Print it once, check it against the file's own totals, and write it down |

Search `AgentWars.Core.Tests` for other exclusions: `RemoveAll(`, `.Where(line => !`, `Except(`, `continue;` after a check, and "known difference". Treat each one the same way, or add it to a table of `doc/parity-gate.md`.

Make two commits if the work is large: rows 1 to 6, then rows 7 to 10.

**Check:**

```powershell
dotnet build AgentWars.Core.Tests
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~Exported|FullyQualifiedName~Recorded"
```

**Done when:** every exclusion that is left names one exact case or a documented reason, and has a row in the document.

---

## Phase 7: Golden Data of Matches With Battles

### What to Export

Write `reference/battle-match/export-battle-match.cjs`. It plays whole matches in the running reference, with strategic consultations, talks, turns and the battles between them. It writes `<match>.jsonl.gz`, `lines.jsonl.gz` and `manifest.json`, in the same line format as `reference/talk-rules/`.

Start from a copy of `reference/talk-rules/export-talk.cjs`, and take the battle part from `playMatch` in `reference/battle-ai/export-battle-ai.cjs`. Each exporter is a script that stands alone, so copying is the house pattern here. Put the stand-in models in a second file beside it when the script grows past 600 lines.

| Match | Map and seats | Battles |
|---|---|---|
| `campaign` | `western_europe`, the four homes of `concert`, four AI seats, fog on, 8 turns | `aiOnlyBattles: 'random'`. Both parties led by the scripted model |
| `quiet-front` | `caribbean`, three AI seats, fog off, all bonuses off, 8 turns | `'balanced'` |
| `player` | `northern_america`, one human and one AI seat, fog on, 6 turns | The human fights the first hex offered, in at least one turn |

In a trial, the `concert` match with `'random'` offered a battle in 9 of 11 turns, and all four matches of that script took under two minutes. Fights between the human and the AI seat may be rare. If `player` has no contest, place units beside each other at the start, as `crowd` in `export-battle-ai.cjs` does.

### The Order of a Turn With a Battle

Play each turn in this order. It was read from the files named below at `v3.10.3`. Check it there, and write it in the script's header comment:

1. `ready` returns `awaitingMeleeDecision`, with `aiOnlyBattleH3Index` in an observed match, or with the candidates for a human (`src/main/gameActions/readyStrategicResolutionPipeline.ts`).
2. `resolveMeleeIntercept({ decision: 'fight', selectedH3Index, meleeDecisionToken })` finishes the turn without that hex's melee, and returns `tacticalAutoStartH3Index` (`meleeInterceptStrategicResolve.ts`).
3. The battle starts (`src/renderer/gameplay/readyHandler.ts`, `src/main/tacticalBattle/tacticalBattleSession.ts`).
4. The strategic talk and consultations of the new turn run, **while the battle is open and before its first beat** (`src/main/ipc/deferredResolutionPlaybackConsult.ts`).
5. The battle's own talk and consultations, then its beats, until it ends (`startTacticalOpponentPlanAfterStrategicConsult` in `src/renderer/openRouter/openRouterControls.ts`).

In the game, steps 3 and 4 start at almost the same time. The order above is the one of a player's battle, and the one that the port's host uses. Run `campaign` once more in the scratch folder with the two swapped. Only the callbacks of the battle's parties may then differ: their Active Callbacks table, the subscription events, and whether such an event causes a consultation. Report any other difference.

### Steps in the File

Use the existing step names where they fit: `talk`, `consult`, `gather`, `turn`, `start`, `beat`, `afterBeat`, `end`. A `turn` step with a fought hex also holds that hex as `fought`. A `consult` or `talk` inside a battle holds `battle` and `beat`. Each step holds the changes of every table, and every draw. A strategic `talk` step holds its `evaluations` in the same form as in `talk-rules`.

The tables are the union of `TABLES` in the two source scripts. Keep the exclusions for the key, times, match IDs and the recorder's rows.

### Coverage That the Script Itself Checks

The script fails, as `verifyCoverage` does in `export-battle-ai.cjs`, when the files lack any of these:

- 8 battles, and at least two different end reasons.
- 2 battles in which a party lost a unit, each followed by a strategic consultation of that party.
- 10 strategic prompts and 3 talk prompts whose text has a battle note or a battle loss.
- 1 strategic consultation with a trigger that a battle caused.
- 1 battle of a human.
- 1 battle answer that changes the list of spared sides of a seat with a stored plan, so that the plan is aimed again.

Change seeds and opening units until it passes. Never edit the output. If the reference can't produce one of these at all, write down why in `reference/README.md`, with the function that shows it, and lower that one number.

### Run It

Run it in the compiled copy of the reference, with Node 24 and `TEMP` and `TMP` set to a new folder. Write the result to a scratch folder and copy it in. Run it twice: both manifests must be equal, otherwise something reads a clock or an unseeded draw.

Then:

- Add the folder to `AgentWars.Core.Tests.csproj` beside the `ExportedTalk` line, with `LinkBase="ExportedBattleMatch"`.
- Add `ExportedBattleMatch` in `AgentWars.Core.Tests/Support`, built on `ExportedStepReader`, as `ExportedTalk` is.
- Add `ExportedBattleMatchFileTests`: the exact totals, each step starting where the one before ended, and no secret or machine path. Follow `ExportedAiFileTests`.
- Describe the folder in `reference/README.md`, and add its command to **Reference Data** in `AGENTS.md`.

Keep the folder under 4 MB. The two source folders take less than 1 MB each. Shorten a match before you drop a table.

**Check:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedBattleMatchFileTests"`, and the two equal manifests.

---

## Phase 8: Rebuild and Compare a Match With Battles

`AiStates.Build` and `AiMemoryStates` were written for matches without battles. Today they would load some battle rows as ordinary ones and drop others without a word. Extend them, and the comparison, in **both directions**:

| Data | Today |
|---|---|
| `turn_notes_history` with the scope `tactical`: the notes and strategies of a beat | Dropped |
| `turn_notes_history` with the scope `strategic` and a `battle_id`: the units that a battle destroyed | Loaded as an ordinary turn note, not as `BattleLosses` |
| Broadcasts made in a battle, in `propaganda` | Left out on the port's side only |
| The open battle, its stashed orders and its baseline, in `game_config` | Not compared. `ReferenceBattleSnapshots` reads the snapshot |

Read `src/main/tacticalBattle/battleParentLossNotes.ts` and `src/main/gameDb/turnNotesHistory.ts` at the tag for what each row means. Some battle notes live only in memory in the port. Compare those through the state, and say so in a comment.

Then do what Phase 5, row 9 left: compare `propaganda` in `BattleConsultationReplayTests`.

Add `BattleMatchStateTests` in `AgentWars.Core.Tests/BattleMatch/`:

- Every step's tables are rebuilt into a state and compared with the same tables, with no difference. This proves the reader and the comparison against each other.
- One changed battle note, one changed battle loss, one changed battle broadcast and one changed sub-unit are each reported.

The tests of `ai-rules` and `talk-rules` must still pass unchanged.

**Check:**

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~BattleMatchStateTests|FullyQualifiedName~BattleConsultationReplayTests|FullyQualifiedName~ConsultationReplayTests|FullyQualifiedName~ExportedTalkReplayTests|FullyQualifiedName~ExportedAiTurnTests|FullyQualifiedName~AiStates"
```

---

## Phase 9: Compare the Turns and Battles

Add these tests in `AgentWars.Core.Tests/BattleMatch/`. Each rebuilds the state from the step's tables and collects all differences before it fails.

| Test | Compares | Build it from |
|---|---|---|
| `BattleMatchTurnTests` | Each `turn` step: tables, facts and draws. A fought turn goes through the pause before melee and `StrategicTurn.Finish` with the fought hex | `ExportedAiTurnTests.Play`, and the pause in `RecordedTurnTests` |
| `BattleMatchBattleTests` | Each `start`, `beat` and `end` step: the battle, its draws, and the match tables after it | `ExportedStartTests`, `ExportedBeatTests`, `ExportedExitTests`, with `ReferenceBattleSnapshots` |

Call the shared functions. Where one is private, make it `internal` instead of copying it. `AiComparison.Differences` is the only place that compares tables.

Follow **When a Comparison Fails** for every difference. Keep each fix to a rule in its own commit, with its test.

**Check:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~BattleMatch"`, then the existing tests of every type that you changed.

---

## Phase 10: Compare the Prompts, Consultations and Triggers

Add these to the same folder, by the same rules:

| Test | Compares | Build it from |
|---|---|---|
| `BattleMatchPromptTests` | Each strategic, talk and battle prompt, character by character | `ConsultPromptTests`, `ExportedTalkPromptTests`, `ExportedBattlePromptTests` |
| `BattleMatchConsultationTests` | Each consultation replayed: requests, answer, tool counts and tables, failed ones included | `ConsultationReplayTests.ReplayAsync`, `BattleConsultationReplayTests` |
| `BattleMatchEventTests` | Which triggers fired for each seat after each turn, and whether the seat was consulted | The evaluations in the `talk` steps, and `ConsultEventsTests` |

**Check:** as in Phase 9. The `BattleMatch` tests together should take under 90 seconds.

**Done when:** every step of the three matches is compared, and each mismatch is fixed or has its row.

---

## Phase 11: One Match Played Through

Add `TheCampaignPlaysOnFromItsOwnStates` to the same folder. It plays `campaign` from its opening with the exported orders, replies and beats, in the order of the file, **and never resets the state from the file**. After each step it compares the tables.

`TurnParityTests.AnExportedMatchPlaysTheSameTurns` already plays three matches this way, with moves and edits only. It keeps each strategic plan through the battles of its turn, as the host does. This is the first one that does it with consultations, talks and battles, so it shows a small error that grows from turn to turn in those parts. Where the reference gives an input that the port can't derive, such as the order of hire orders, use the existing handling and name it in a comment.

Then correct **Limits of the Whole-Turn Comparison** in `doc/architecture-v1.md`: what the new data proves, and what it still doesn't. Fill criterion 1 in `doc/parity-gate.md`.

**Check:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~BattleMatch|FullyQualifiedName~TurnParityTests"`.

---

## Phase 12: The Match Matrix Tool

### What "Completes" Means

A run completes when the program exits with 0, logs `Match finished after N turns` with the number asked for, logs no error, and leaves a file that reads as the open next turn.

Scripted commanders don't defeat each other: trials of 250 turns with two sides on five maps all ended at the turn limit. So the matrix plays a fixed number of turns, and one separate test plays to a victory.

### The Tool

Create `tools/play_matrix.py`, with `tools/tests/test_play_matrix.py`. Use the Python standard library only, and follow the structure of `tools/measure_busy_map.py`.

```powershell
python -m tools.play_matrix ai
python -m tools.play_matrix humans
python -m tools.play_matrix figures <match file> [<match file> ...]
```

| Command | Rows | Options of each run |
|---|---|---|
| `ai` | `global` with 2 to 6 sides. `western_europe`, `caribbean`, `eastern_asia`, `southern_africa` and `western_asia_north` with 2 to 4. `southern_europe` with 2 to 6. Seeds 1 and 2, so 50 runs | 20 turns, `--ai-only-battles random` |
| `humans` | `global` and `southern_europe` with 2 to 6 human seats, seed 1, so 10 runs | 10 turns |
| `figures` | No run. It reads finished or partly played files | None |

How it works:

- It builds the host once, then starts the built program for each row, four at a time (`--jobs`), with a new temporary folder for `--matches`.
- **It can't spend money.** It always removes `AGENT_WARS_OPENROUTER_KEY` from the child's environment, and it has no option that passes a model or a load to the host. A unit test sets a made-up key in the parent, builds each command, and asserts that the child's environment has no key and that its arguments hold neither `--ai-models` nor `--load`.
- After each run it opens the file read-only. It checks the turn number and that there are no `consultation` or `consultation_exchange` records, and counts the battles.
- It prints one Markdown table, writes it to `--output` when given, deletes its folders, and exits with 1 when a row failed. A failed row keeps its log, and the tool prints where.
- `figures` prints numbers only, from the `consultation` records (`ConsultSummary`) and the seat tallies: calls, tokens in and out, cost, time, rounds, the number of each outcome by seat and by scope, the turns that each seat was consulted on, and the open turn of the file. It doesn't open a `consultation_exchange`, and it prints no free text and no path. A unit test proves that with a file that holds a marker word in every text.

In trials a run took 7 to 31 seconds, so `ai` should take about 5 minutes with four jobs.

Add the tool and its unit test to **Commands** in `AGENTS.md`.

**Check:**

```powershell
python -m unittest tools.tests.test_play_matrix
python -m tools.play_matrix humans --jobs 4
```

---

## Phase 13: Small Matrix Tests in the Ordinary Suite

Add these to `AgentWars.Host.Tests/Runner`:

- `ManySeatRunTests.HumansOnlyFinishWithoutAModelCall`: 2 to 6 human seats on `southern_europe`, and 6 on `global`, 3 turns each. The options name a made-up key and the address of a `ScriptedModelServer`, which must receive **no request at all**. With no key the test couldn't fail.
- `ManySeatRunTests.ScriptedSidesFinish`: AI-only with 5 and 6 sides on `southern_europe` and 6 on `global`, 3 turns each.
- `ManySeatRunTests.AMatchEndsByItsVictoryRule`: through `SessionTestHarness` with `prepare`, an AI-only match with most city hexes at a turn limit of 5, and a run limit of 10. It must end on turn 5 by that rule, with every side's place.

Together they should take under 90 seconds. Move a slow case to the tool before you go over.

Also check that no existing test can reach a real model. Search `AgentWars.Host.Tests` for `EnvironmentReader`, `KeyVariable` and `ChildProcess`. Every test that starts a run must give its own environment reader, and every child process must start without the key variable. Fix the ones that don't.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ManySeatRunTests"`, and the tests that you changed.

---

## Phase 14: Load at Every Saved Turn, Without a Model

### The Harness

Create `AgentWars.Host.Tests/Saving/ResumedRun.cs`. It does this:

1. Plays a match to its end with a `RecordingMatchStore` and full detail on. It keeps every stored state and step **in order**, the loose `Store` calls during planning included. `RecordingMatchStore` keeps states and steps in two lists, so add one list that holds both in order.
2. For a chosen point, writes the steps up to it, and then the state if it was a loose store, into a real `MatchDatabase` file. Closes it and opens it with `SavedMatch.OpenAsync`.
3. Plays the rest in a session marked as loaded, as `LoadedRun` does, to the same turn.
4. Compares the final states with `StateWalker.FirstDifference(expected, actual, skip)`, then the tables of both files, then the `random_draws` records from the open turn or beat on.

`ModelSessionHarness` and `SessionTestHarness` make their own random sources and store. Add optional settings for both, an `IsLoaded` setting, and a setting for the deadline of commanders. Keep the defaults, so that no other test changes. Use a deadline of at least five minutes here, because a deadline that passes changes the result.

### Inputs of the Second Run

**Human seats.** A player in the test is a fixed function of what it received and the turn or beat number. Use `ScriptedPlayer`, or a test player that gives moves and edits a build queue. The loaded run starts new players.

A player gives its edits of the planning time in a fixed order, one after another, and presses Ready last. A player that starts from a mid-planning state gives again only what the file doesn't hold:

| The file keeps | The player gives again |
|---|---|
| Standing orders, build queues, hires, dismissals, cargo edits, message drafts and their cancellation, options, rules | Moves, attacks, and Ready |

**Draws.** Two purposes have no seed, `RandomPurpose.AgreementLimits` and `RandomPurpose.GameSeed`. The second is used only when a match is made, so it must not be drawn after a load. Give the loaded run a source that takes the `AgreementLimits` values from the `random_draws` records of the uninterrupted run, from the open step on. It passes every other purpose to `SeededRandomSources`, and throws when the log has no value left or when `GameSeed` is asked for. At the end no logged value may be left over. `ReplayRandomSources` is too strict here, because it expects the draws of the whole match in order.

### Differences That Are Allowed

Keep them in one list in the harness, each with its reason. Nothing else may differ:

| Where | Why |
|---|---|
| `match_id` in `game_config` | Each new match gets its own |
| `UnitsLost` and the hexes taken in the statistics, for the one turn record that is the first after the load | The turn before isn't in memory. The reference does the same (`doc/match-statistics.md`) |
| One more `match_loaded` record | It records the load |
| Measured times, such as a side's thinking time | They are a clock |

Skip these by exact member and turn. Every other member of that turn's statistics is still compared, and so are the same members of every other turn.

The trials on 2026-12-18 found only the first three, for loads between turns with scripted commanders. They included six sides on `southern_europe`, with battles on.

### Cases

Put them in `AgentWars.Host.Tests/Saving/ResumedMatchTests.cs`:

| Test | Points |
|---|---|
| `AScriptedMatchResumesFromEveryTurn` | Three AI seats on `western_europe`, 6 turns. Every turn opening |
| `AHumanMatchResumesFromEveryStoredState` | Human, AI, human, 4 turns, with a build queue edit, a hire and a standing order in the middle of planning. Every stored state |
| `AChangedStateIsReported` | One credit, one standing order, and one statistic outside the allowed turn are changed in the final state. Each must be reported |

Each test asserts that it had points of the kind it names, so that it can't pass on an empty list. Load `western_europe` once through `MapFixture`.

A state that isn't equal shows a bug in saving. Fix the reader, the writer or the restore. Don't change the format: if a fix needs a new column or key, stop and report it, because the other session owns the next format.

**Check:** The new tests should take under 40 seconds.

```powershell
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ResumedMatchTests|FullyQualifiedName~SavedMatchTests|FullyQualifiedName~SessionKeeperTests|FullyQualifiedName~FullDetailTests"
```

---

## Phase 15: Load at Every Saved Beat, and Twice

Put these in `AgentWars.Host.Tests/Saving/ResumedBattleTests.cs`, with the harness of Phase 14. The test player also fights: it gives fixed orders for each beat, and one cargo slot edit in a battle.

| Test | Points |
|---|---|
| `AnAiOnlyBattleResumesFromEveryBeat` | `BattleScenes.Contested` with two AI seats and a third one outside the battle. Every state with an open battle, the ones written while the sides plan the turn included |
| `AHumanBattleResumesFromEveryBeat` | A human against an AI seat, with orders in the battle, a cargo edit while the AI sides still plan, and a second battle waiting. Every state with an open or waiting battle, and those of the planning after the battles |
| `ABattleFromPlanningResumes` | A human starts a battle during planning. The states before it, during it, and after it ended in the same planning |
| `AResumedMatchResumesAgain` | Two loads in one match, the second one inside a battle |

Play each match at least two turns past its last battle, so that a loss of battle notes or queues shows.

The file doesn't hold open offers (`doc/architecture-v1.md`, Battles). Check that no stored state falls between a turn's pause and its end, and say so in a comment. If one does, report it.

**Check:** The new tests should take under 40 seconds.

```powershell
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ResumedBattleTests|FullyQualifiedName~ResumedMatchTests|FullyQualifiedName~HumanBattleLoadTests|FullyQualifiedName~BattlePlanningTests"
```

---

## Phase 16: Load With Replies Replayed From the Log

### The Replaying Calls

Create `AgentWars.Host.Tests/Support/ReplayedModelCalls.cs`, an `IModelCalls` that answers from the `consultation_exchange` records of a match file. Read them with `MatchRecordReader`, after the uninterrupted run has been written to a real file. `ModelSessionHarness` takes a `FakeModelCalls` today, so let it take an `IModelCalls`.

- **Key.** The seat, the place (turn, battle, beat), the label of the request, and its number among equal ones. `IModelCalls` doesn't receive the seat, so give each seat its own model ID in the harness, such as `test/seat2`, and map it back. Add an optional setting for that.
- **Reply.** Deserialize the stored `ChatCompletion` with `ViewJson.Options`. A record without a reply becomes a failure with the stored status.
- **The check that matters.** Serialize the request as `ExchangeBuilder` does, and compare it with the stored request text. Collect a difference as seat, place, label and the first differing line. These texts come from scripted replies, so a test may print them.
- **The end.** Every logged exchange from the open turn or beat on was asked for exactly once, and nothing else was. A request that isn't in the log fails the test. It never falls back to a made-up reply.

### The Uninterrupted Run

Use `FakeModelCalls` with replies that make something happen. Choose each reply by the request and not by a counter, because calls of different seats come in any order.

The replies include a move, a production order, a memory, a callback, a standing order, a tool call before the answer, one unreadable reply that causes a repair, and one failed call. Talk replies offer and accept an agreement, so that the unseeded draw is used. Assert that the log holds each of these.

**A human's edits while the AI seats plan.** The file keeps them, and a load lets the AI seats plan from the state that has them, while the first run asked before they were made. An AI prompt could then differ by design. So the human in these tests edits only its own build queue, hires and standing orders, which no AI prompt shows. One separate case writes a message draft during planning and compares the final state only, with a comment that gives this reason.

### Cases

Put them in `AgentWars.Host.Tests/Saving/ResumedModelMatchTests.cs`:

| Test | Points |
|---|---|
| `AModelLedMatchResumesWithItsLoggedReplies` | A human and two led seats, messages on, 4 turns. Turn openings, and every stored state before, between and after the talk round and the consultations |
| `ADraftWrittenDuringPlanningResumes` | The separate case above |
| `AModelLedBattleResumesWithItsLoggedReplies` | A human against a led seat, and two led seats against each other. The turn's own talk and consultations while the battle is open, and every beat. A load at a later beat must not ask for the turn again |
| `AnEventsOnlyMatchResumesWithItsLoggedReplies` | `ConsultMode.Events`, so that a load must also keep what decides a consultation. At least one seat must not be consulted on some turn |
| `TheConsoleResumesAModelLedMatch` | `MatchRunner` with `--load` and a `ScriptedModelServer`, one load between turns. It checks the real start of the program, and that planning starts by itself |
| `AChangedRequestIsReported` | One letter of a logged request is changed in memory, and the difference must be reported. One logged exchange is removed, and the missing one must be reported |

The client keeps planning off after a load. `LoadedModelMatchTests` already covers that, so don't repeat it. Say in `doc/parity-gate.md` that the criterion holds in the client once Start is pressed, before any order is given. Name the tests of Phases 14 to 16 under criterion 4, and say that a seat that changes hands is left out on purpose.

**Check:** The new tests should take under 60 seconds.

```powershell
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Resumed|FullyQualifiedName~LoadedModelMatchTests|FullyQualifiedName~FullDetailTests"
```

---

## Phase 17: Hidden State in a Match With Real Play

Write the check against `ITestTopology`, never against `SocketListener` or `SocketConnector`. The network session replaces those and adapts `SocketTopology`, and then this check runs over the new transport without a change.

Create `AgentWars.Host.Tests/Sessions/HiddenStateCheck.cs` for the rules, and `HiddenStatePlayTests.cs` for the tests. Run the match in process and over sockets.

Three human seats on `western_europe` with fog on, 8 turns, with the battle option `HumanBattles.Every`. Place units of the seats near each other, so that there are sightings, fights and losses. Each player gives real orders: moves toward the others, fire, a build queue, a hire, a standing order, and a message to one other seat. One turn has a battle between two of the seats. Assert that each of these happened.

The check then reads every message that each client received, as encoded text. `HostSessionHiddenStateTests.CheckNoLeakAsync` shows how to walk them, but **don't cut sections out before you look**, and don't take what is allowed from the message itself.

| Hidden | Rule for each client |
|---|---|
| Units | An ID of another seat's unit appears only if the host's own state at that step lets the seat know it: it is seen, remembered in the seat's intel, or one of the losses that the seat's report names. Take the allowed IDs from the states in `harness.Store` |
| Facts about a known unit | A seen unit shows only the fields that `doc/multiplayer-v1.md` lets another seat see. Its cargo, mercenary mark, standing order and next move never appear |
| Turn playback | `PlaybackKnowledge.Check`, linked from `AgentWars.Core.Tests/Support` |
| Battles | The seat outside the battle that doesn't see the hex receives one notice at the start and one at the end, and nothing for each beat. A seat that sees the hex receives what `BattleWatch` allows. A party never receives the other's orders before the beat resolves |
| Credits, build queues, hire orders, standing orders | Give each seat amounts, queue lengths and counts that no other seat has, such as credits of 7,100,001, 7,200,002 and 7,300,003 at the start. Follow each seat's credits through the stored states, and look for every later value as well. No other client receives them |
| Words | Direct messages, memories, strategies, terms, stances' reasons and drafts hold a marker word for each seat. Reuse the rules of `NoClientReceivesAWordItMayNotRead` |
| Statistics and relations | Only what `StatisticsVisibility` and `doc/multiplayer-v1.md` allow during a match. The numbers of AI seats are public by design, and the numbers of another human aren't |

Run it a second time with fog off. Units are then public, and every other row still holds.

Run it a third time with two humans and an AI seat led by `FakeModelCalls`, and look for marker words in its strategy, memory, prompt and reply.

After a match ends, more is shown by design, such as revealed direct messages. Check the messages before `MatchEnded` with the strict rules, and `MatchEnded` with the rules in `doc/multiplayer-v1.md`.

### A New Public Field

The network session adds public fields, such as `SeatSummary.IsStandIn`. The check must notice a new field, say clearly what to do, and need one edit:

- `HiddenStateCheck` holds one list, `PublicFields`, with each field of `SeatSummary` and of the other public records as type, name and the reason why it is public. It is the only such list. Phase 18 reads the same one.
- A test compares the list with the types by reflection. A field that isn't listed fails with: `SeatSummary.IsStandIn is sent to every client and is not in HiddenStateCheck.PublicFields. Add it there with the reason why every seat may know it, or hide it in the host's view.`
- A listed field that no longer exists fails too.

### The Check Can Fail

For **each row** of the table, a test feeds the check one made-up message that breaks that rule, and expects it to be found.

A leak is a bug in the host's views. Fix it there and list it in the report. Never hide it in the client.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HiddenState|FullyQualifiedName~HostSessionSocketTests"`. The new tests should take under 60 seconds.

---

## Phase 18: Nothing Changes When Only Hidden Things Change

The rules of Phase 17 find only what somebody listed. This phase finds a leak in a field that nobody thought of.

Add `HiddenStateDifferenceTests.cs` beside the others. Play the same match twice from the same opening and seed, with three **human** seats. An AI seat can't be seat 3 here, because its statistics are public. In the second run, only seat 3 differs, in this one table of changes:

- Its credits, a build queue in a hex that nobody else sees, and a hire order.
- A standing order, a message draft, a memory and a doctrine.
- One more unit, far from the others and unseen.

Seats 1 and 2 must receive **exactly the same text** in both runs, until the view of the second turn has arrived. The order of messages must not depend on chance, so one seat acts at a time, seat 3 first, and the test waits for the messages that each action causes.

| Case | Fog | Why |
|---|---|---|
| A quiet first turn | On | Every field of the opening and of the first resolved turn |
| A quiet first turn | Off, without the extra unit, the build queue and the standing order | Finds a field that only fog hides. `doc/multiplayer-v1.md` says which of seat 3's things stay hidden with fog off. Change those |
| A battle between seats 1 and 2 | On | The messages of a battle |
| Seat 3 is a party, and gives other orders for the same beat, compared before the beat resolves | On | The orders of the other party |

No unit of seat 3 may fight on the strategic map in these turns. A fight would shift shared random draws, and the results would differ without any leak.

A difference in a field of `PublicFields` is still a difference, because the list says what may be sent and not that it may depend on hidden facts. If something that isn't game state differs, such as a time or a message ID, leave out that one field by name, with its reason. Run every case in process and over sockets.

**The check can fail:** a test puts one more field, with seat 3's credits, into a copy of one received text, and expects the comparison to name it.

Afterwards fill criterion 6 in `doc/parity-gate.md`.

**Check:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HiddenState"`. The new tests should take under 60 seconds.

---

## Phase 19: Run the Long Checks and Record Them

| Check | Command | Where it belongs |
|---|---|---|
| AI-only matrix | `python -m tools.play_matrix ai` | By hand, about 5 minutes |
| All-human matrix | `python -m tools.play_matrix humans` | By hand, about 1 minute |
| Whole recordings | `WholeRecordingTests` with the two variables from `AGENTS.md`, on copies | By hand, on a machine that has them. The pull request checks never have them. A variable that isn't set skips its recording, so check that both ran |
| Golden data can be made again | The exporter of Phase 7 gives the committed hashes | By hand, when the exporter or the reference tag changes |
| Every other test in this plan | `dotnet test` | The ordinary suites, so it runs on every pull request |

The pull request checks take up to 29 minutes and stop at 60. The new ordinary tests may add 5 minutes at most. Add up the durations of the new test classes, and move a case to the matrix tool when they are over.

Write in `doc/parity-gate.md`, for every check by hand: the date, the commit, the command, the numbers, and pass or fail. Copy the table of the matrix tool. Name a recording only as "fog off" and "fog on".

When a run fails, find the cause, fix it with a test in the ordinary suite, and run the whole matrix again.

**Done when:** criteria 1, 2, 4, 5 and 6 have evidence, criterion 3 has its scripted part, and the status still reads **Open**, waiting for the run with a real model.

---

## Phase 20: The Run With a Real Model

### What the Go-Ahead Must Say

**Don't start without the user's go-ahead in this stage's prompt.** It must hold three things. If one is missing, stop and report:

1. That the run may start, with a key whose spending limit is $5.
2. How the key reaches the program. The user puts it in `AGENT_WARS_OPENROUTER_KEY` and never types it in a prompt. Nobody prints, copies or stores it. Check only whether the variable is set.
3. **The folder that keeps the match files.** It is on the owner's computer, outside every clone and worktree of the repository. Check that `git -C <folder> rev-parse` fails there.

**Full detail is on, by the user's decision.** Every run, and every run that continues a match, gets `--full-detail on`, because the file doesn't store that setting. The files on the owner's computer then hold every prompt and reply, with keys removed. Nobody opens those records after the run: `figures` reads only the numbers.

### What Is Run

The model is `google/gemini-3.5-flash-lite`. Run one match at a time, in this order. The matches that prove the most come early, so that a stop still leaves useful evidence:

| # | Map | Sides | Turns | Options | Seat turns | Expected cost | Stop when one match costs more than |
|---|---|---|---|---|---|---|---|
| 1 | `maghreb` | 2 | 4 | `--consult every-turn` | 8 | $0.08 | $0.20 |
| 2 | `western_europe` | 3 | 6 | `--consult every-turn --ai-only-battles balanced --beat-limit 20` | 18 | $0.48 | $1.20 |
| 3 | `global` | 6 | 6 | None, so the default mode `events` is also played | 36 at most | $0.37 | $0.80 |
| 4 | `global` | 4 | 4 | `--consult every-turn` | 16 | $0.17 | $0.40 |
| 5 | `eastern_asia` | 4 | 4 | `--consult every-turn` | 16 | $0.17 | $0.40 |
| 6 | `caribbean` | 3 | 4 | `--consult every-turn` | 12 | $0.12 | $0.30 |
| 7 | `southern_africa` | 3 | 4 | `--consult every-turn` | 12 | $0.12 | $0.30 |

That is the global map, five regional maps, two to four sides, and one six-sided match: 118 seat turns.

Build once, then start the built program, so that no build runs with the key in its environment. Give each match its own new folder inside the kept folder. Every command has `--full-detail on`:

```powershell
dotnet build AgentWars.Host
dotnet AgentWars.Host/bin/Debug/net10.0/AgentWars.Host.dll local --seats ai,ai,ai --map western_europe --turns 6 --seed 1 --ai-models google/gemini-3.5-flash-lite --ai-sorts price --consult every-turn --ai-only-battles balanced --beat-limit 20 --full-detail on --matches <kept folder>/2-western_europe
```

Check the path of the built program first. Match 1 is also the check that everything works: look at its figures before you start match 2.

### Calls and Cost

The price on 2026-12-18 was $0.30 for a million tokens in and $2.50 for a million out. Read it again before the run, and recompute the table if it changed. The size of strategic orders comes from the port's earlier trial, and the other sizes come from the two recorded matches:

| Call | Tokens in and out | Cost of one | Expected number | At most |
|---|---|---|---|---|
| Strategic orders | 19,800 and 1,150 | $0.0088 | 118 | 118 |
| Strategic talk | 3,500 and 180 | $0.0015 | 118 | 118 |
| Battle orders | 6,700 and 230 | $0.0026 | 72 (six battles of 6 beats, two sides) | 240 (six of 20 beats) |
| Battle talk | 3,500 and 180 | $0.0015 | 72 | 240 |
| **Total** | | | **380 calls, about $1.50** | **716 calls, about $2.20** |

Tool rounds and repairs add calls. With half as much again, the highest estimate is about 1,100 calls and $3.30.

### How Spending Is Capped

1. The key has a **spending limit of $5**, set by the user. This is the only hard cap.
2. Turns and beats are limited as in the table.
3. After each match, run `python -m tools.play_matrix figures <file>` and add up the cost. **Stop and report** when the sum passes $3.50, or when a match passes its own limit.
4. Play a match again from its start at most once, and only when its file can't be continued. Two failures of the same kind are a finding to report.

### Stop Part Way and Go On

Nothing that was paid for is paid for twice:

- **Record each match as soon as it ends,** with its figures, in `doc/parity-gate.md`. A match with a row there is never played again.
- **Continue a match that broke off.** Its file holds the open turn. Read the turn number with `figures`, then run the command below with the turns that are left. The models, battle options and seed come from the file. The consultation mode and full detail don't, so give them again.

  ```powershell
  dotnet AgentWars.Host/bin/Debug/net10.0/AgentWars.Host.dll local --load <match file> --turns <turns left> --consult every-turn --full-detail on --matches <the same folder>
  ```

- Only the open turn or beat is asked again. Calls that were running when the program stopped may be missing from the figures, so add one turn's cost to the sum for each stop.
- When the run ends or stops, remove the variable from the shell. Tell the user that loading one of the kept files while the key is set plays on with the paid model.

### What Is Checked

- Each run exits with 0 and plays its turns.
- In every match but the third, `figures` shows a consultation of every living seat on every turn. In the third it shows the first turn's consultation of all six seats, and later ones.
- At least 95 percent of the consultations end as finished. Each other one is explained by its recorded outcome, such as a timeout.
- At least one battle in match 2 was led by the model. If none was offered, play match 2 once more with seed 2. This counts as its one repeat.
- The console log holds no key, prompt or reply.
- The match file holds no key. Search its unpacked records for the fixed start of every OpenRouter key, `sk-or-`, with a small script that prints only yes or no. The script never reads the key itself.
- Each file has `consultation_exchange` records. Count them, and don't open them.
- **Against the reference.** Compare tokens, cost and time of each call with the recorded matches, which another model led: 13,200 to 14,500 tokens in for strategic orders, 3,400 to 3,500 for talk, and about 6,700 in a battle. Explain a prompt size that is more than half as large again. The port's earlier trial had 19,800 for strategic orders, so look first at tool rounds, which the total of a consultation adds together. Times and costs depend on the model, so record them without judging them.

This proves that a real model can lead every side of a short match on these maps. It doesn't prove that a match with it ends in a victory, or that it plays well. Write that in `doc/parity-gate.md`.

### What Is Kept

**The repository** gets only numbers, in `doc/parity-gate.md`: the date, commit, model, and for each match its map, sides, turns, calls, tokens, cost, time and outcomes. It never gets a prompt, reply, message, strategy, key or path.

**The match files** stay in the kept folder for later AI tuning, by the user's decision. Don't delete, move, copy or open them after the checks. Name the folder only in the report to the coordinator.

Fix a fault found here with a test against a server on this machine, not by playing with the real model again and again.

---

## Phase 21: Declare the Gate

Do this only when `doc/parity-gate.md` has evidence for **all six** criteria, the run with a real model included, and every row of Known Mismatches has a reason. Until then, no document may say that the gate is passed. If this branch merges before that, every status below stays as it is.

| Document | Change |
|---|---|
| `doc/parity-gate.md` | **Passed**, with the date and commit, and the list of what to run again after the network work merges |
| `doc/README.md`, Which Side Wins a Disagreement | The C# engine is first authority on rules and mechanics. Keep one sentence that the reference was, until that date |
| `doc/README.md`, the index and How to Write | `combat-rules-v4.md` is no longer "Reference symbols until parity". Numbers name a C# symbol |
| `AGENTS.md`, The Reference Build and Which Side Wins | The same. Rule and prompt changes no longer wait for the gate. They are allowed on purpose, each in its own change. Copied bugs still wait for G8.2 |
| `doc/combat-rules-v4.md` | The opening note about authority and symbols. Replace a reference symbol with the C# symbol where one exists |
| `doc/architecture-v1.md`, `doc/region-vs-region.md`, `doc/terrain-pipeline.md`, `doc/ai-commander-prompts/README.md`, `tools/basemap_pipeline/README.md` | Each sentence that speaks of the gate as ahead. Search for `parity`, `first authority` and `G3` |
| `doc/devleopment-plan-godot-v2.md` | The status row, the gate section with a link to the evidence, and "before the work goes on to G5", because G5.1 and G5.2 were built before the gate |
| `README.md` | The sentence that the preview goes out before the parity check. It stays true of that download, so name the version |

Leave `ReferenceTieWinner` in `OpeningPlacement` as it is. Its document says that behavior doesn't change before the gate, and removing it changes an opening. Change only the comment and the document, to say that its removal is now allowed and belongs with the bug fixes of G8.2.

Change no rule and no prompt in this phase.

**Check:** `dotnet test AgentWars.Guardrails.Tests`, and a search of `doc/`, `AGENTS.md`, `README.md` and `tools/` for the phrases above.

---

## After the Network Work Merges

Whichever branch merges second runs these again, and records the result in `doc/parity-gate.md`:

| Run again | Why |
|---|---|
| The `HiddenState` tests, `HostSessionSocketTests` and the `TwoProcess` tests | The listener, the connections and the sign-in are new |
| The `Resumed` tests and the other tests in `Saving` | The match file format goes from 8 to 9 |
| `python -m tools.play_matrix humans` and `ai` | Code that reads a seat's kind has changed |
| The `BattleMatch` tests, `ExportedAiTurnTests` and `ConsultationReplayTests` | The same, in the rules and prompts |

The gate may be declared before that merge, by the user's decision. The run with a real model isn't repeated, unless the merge changes a prompt or the consultation loop.

If the hidden state check needs more than a new `SocketTopology` to run over the new transport, it was written against the wrong layer. Fix the check, and keep what it compares.
