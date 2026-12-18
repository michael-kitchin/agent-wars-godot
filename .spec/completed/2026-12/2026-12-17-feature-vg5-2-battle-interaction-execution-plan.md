# Execution Plan: Fighting a Battle in the Match

This plan implements **Milestone G5.2, Battle interaction**, in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md). A human player chooses a battle from a list or from a marker on the map, gives every kind of order inside it, plays it beat by beat, sees its result, and goes back to the world map, where the game presses Ready.

The binding choices are in [the decisions log](2026-12-17-feature-vg5-2-battle-interaction-decisions.md). Read it first. When this plan and a User row disagree, the User row wins.

## How to Work With This Plan

- Do the phases in order. Each one builds, passes its own tests and can be reviewed as one commit.
- Before each phase, read every file it names, and the reference files it names at the tag. This plan gives names and contracts, and the code gives the details. When a name here does not match the code, use the code's name and log the difference.
- Until phase 14, every match with a human still starts with battles off. Before that phase, the only changes a player can notice are in watched matches: phase 12 makes a turn play before its battle opens, and phases 2 and 8 mark a battle's messages in the chat and file them under a beat's tag in Reports.
- Stop and report when a phase needs a host or protocol change that phase 1 does not list.

### Rules That Are Easy to Break

- **No plan labels** (phase numbers, "G5.2") in code, comments, test names, `doc/`, commit messages or the decisions log. Only the milestone plan in `doc/` names milestones.
- **600 lines per file and six arguments per method.** Files close to the limit: `MatchMap` 600, `BuildHost` 600, `CameraRig` 600, `BattleHost` 597, `PlayedMatch` 593, `InspectionLayer` 593, `MatchChrome` 592, `BattleRunner` 586 (636 on the other session's branch, which splits it in two before its pull request; phase 1 adds about 25 lines and accepts passing 600 on this branch alone), `MapInput` 571, `GameClient` 565, `UnitLayer` 541, `SelectionPanel` 526. `CommanderPopover` (661) and `ControlTipKind` (614) are over it already: put new tips in a new file. Put new code in new classes, and never split a class into partial files to get under the limit. Phases 10 and 12 begin by moving a part out of `PlayedMatch` and `BattleHost`, because each new field needs about nine lines with its comment. `MatchChrome` may grow by eight lines at most, and `MatchMap` does not change.
- **Orienting XML comments** on every type and member, private ones included: a summary, then Purpose, When to use, Expected outcome and Exceptions. Copy a neighboring file.
- **The Godot project holds no rules.** It has no test project, so every text, count, check and decision goes in `AgentWars.Presentation`, with tests. Godot nodes draw results and forward input.
- **The client never decides a rule.** It runs the checks in `AgentWars.Core` to warn early. The host's answer always wins.
- **The interface matches the reference.** Read it at the tag, for example `git -C ../agent-wars-public show v3.10.3:src/renderer/gameplay/meleeInterceptModal.ts`. Never edit that clone. Copy texts exactly, and list each remaining difference with its reason in the element document.
- **No stand-in ID in a text.** A battle shows sub-units through made-up `UnitId`s. Every name goes through `BattleNames` (phase 3).
- Read the battle's kind, parties, lead and quiet streak from the newest `BattleView` each time. A side can change hands, and after a load the first view can be at a beat above 1 with no offer and no playback.
- Invariant culture, ordinal comparison and `\n` for text. Keep each file's existing line endings.
- Commit the `.cs.uid` file of each new Godot script. Undo import rewrites with `git checkout -- AgentWars.Godot/Assets`.

### Working Beside the Session That Builds Saved Matches

Another session builds saving and loading (Milestone G3.8) at the same time. Its plan and branch change nothing in `AgentWars.Core/Views`. Keep the edits below as small as the table says, and do not move, reorder or reformat code in these files.

| Phase | File | What this plan does there |
|---|---|---|
| 1 | `BattleRunner.cs` | `LastEnd` and one statement in `End`, both beside `LastBeat` and `End`, which stay in `BattleRunner` when the other session splits the class in two files. Also `RowsFor`, a one-line accessor beside `CandidatesFor` (it reads `_offers`, so it goes in the file that holds that field). With their orienting comments the three add about 25 lines |
| 1 | `BattleRequests.cs` | One expression in `Announce` and one in `Offered`. The constructor (which gets a fourth parameter there), `AsObserver` and `Offering`, which the other session changes, stay |
| 1 | `SessionBroadcast.cs` | `SendEnd(Battle)` only |
| 1 | `TurnCycle.cs` | One line above `int beat = ...` in `PlayBattle` (on the other branch, put it after its `var plans = battles.Plans;` line and read the human parties from `plans`), and one line after its `SendViews()`. Nothing between them, because the other session records and saves the beat there |
| 1 | `MessageLine.cs`, `MessageFeed.cs` | One new property, and its value where `Send` makes a line. The other session changes neither |
| 1 | `MessageCodecTests.cs` | `MessagesUpdateRoundTrips` only. The other session adds a test above it and changes one below it |
| 2 | `ClientUpdate.cs`, `UpdatePairing.cs` | One property on `BattleOffered`, and the one `switch` arm that makes it |
| 2 | `SeatClient.cs` | One changed signature and three new methods, placed together. `ChangeOptionsAsync` stays |
| 2 | `MatchSession.cs` | One field, two changed methods and three new ones, placed beside `ReadyBeat`. `ChangeOptions` and `Send` stay |
| 2 | `MatchChat.cs` | The one line (`Take`, where it makes a `ChatMessage`) that turns a `MessageLine` into the client's own record. Nothing else |
| 8, 10 | `MatchMessages.cs` | The line in `Take` that makes a `SpokenMessage` (it gets the values for the battle), one constructor parameter that reads the battle on screen, and the line in `PlayedMatch` that makes the class. Its line with `SideCodeText.Names`, which the other session changes, stays |
| 6, 12 | `BattleReady.cs` | One new property, `IsParty`, in the record's body beside the other session's `Watching`, and one row. `BattleExit.cs` is not changed |
| 10, 12, 13, 14 | `PlayedMatch.cs` | The chart state moves out, and one new field attaches the parts each phase names. The two `Queue(...)` lines in `ReadUpdates`, which the other session changes, stay word for word |
| 10, 12 | `BattleHost.cs`, `BattleWiring.cs` | The opening steps move out of `BattleHost`. Its calls of `ShowHeader` and `BattleReady`, and the signature of `BattleWiring.ShowHeader`, which the other session changes, stay where they are. `BattleWiring` gets new methods only |
| 14 | `LobbyOptions.cs`, `LobbyOptionsTests.cs` | One new property beside the others, and its use in `ToMatchSettings`. In the tests only the assertions that expect `BattleSettings.Off` from `ToMatchSettings()` or `ToMatchSettings(false)` change, because the other session adds tests elsewhere in the file |
| 14 | `BattleLaunchOptions.cs` | One new option in `Take`, `Applied` and `CheckClashes`. The other session adds a `load` branch to `CheckClashes` for `ai-only-battles`, and the new option gets the same branch |
| 15 | Documents | See the list below |

`SessionRequests`, `HostedMatch`, `MapLaunchOptions`, `MatchTabModel`, `GameOptionsPopover`, `GameClient` and the match file are not changed.

**Documents that both branches edit:** `README.md`, `AGENTS.md`, `doc/README.md`, `doc/devleopment-plan-godot-v2.md`, `doc/architecture-v1.md`, `doc/multiplayer-v1.md`, `doc/combat-rules-v4.md`, `doc/commander-messages.md`, `doc/match-statistics.md`, `doc/ai-commander-prompts/tactical-prompt.md`, `doc/ux-specification.md`, `doc/ux/game-menu.md`, `doc/ux/map-overlays.md`, `doc/ux/new-game-dialog.md` and `doc/ux/settings.md`. In each, change only the sentences that this milestone makes wrong, never reflow a paragraph, and re-read the file after the merge: the other session already rewrote the lines about saving, the match file and sight cues (`doc/commander-messages.md` near its line 182 says the file is now written at once).

**When the branches meet.** Either may merge first. The session that merges second does these:

- **`PlayBattle`:** keep both changes. If the other branch came first, read the human parties with a plan from its `plans` value, and do not collect them twice.
- **`BattleRunner`** is 636 lines on the other branch, which will split it into two files before its pull request. `ResolveBeat`, `LastBeat` and `End(BattleEndMode)` stay in `BattleRunner`, so `LastEnd` and its statement go there too. On this branch alone the file is 586 lines, and phase 1 adds about 25, which is over the 600 that rule 09 wants and under its hard limit of 1,000. Accept that here and let the other session's split bring it down. If this branch is the one that merges second, put `RowsFor` in whichever of the two files holds `_offers` and `OfferedTo`, and check that neither file passes 600 lines.
- **Ready and Exit in a battle** then have three kinds of viewer: a party, an observer, and a human who watches a battle of other sides (`BattleViewer.Watches`), as can happen after a loaded match hands a seat over. `Watching` wins: its buttons are disabled. `IsParty` counts only when `Watching` is false.
- **A loaded match** keeps its own battle setting and may claim another seat than the first. Phase 14 therefore sends the player's offer setting when the first view arrives, which covers a new and a loaded match. `battles=` is a problem together with `load=`, with the same kind of text as `ai-only-battles` has there ("It cannot be used with load=, because a saved match keeps its own battle settings. It is ignored."). `CheckClashes` tests the argument names in `others`, so phase 14 adds the `load` case by name whether or not the other branch has merged, and tests it with an argument list that holds `load=` as text. After the merge, `MapLaunchOptions` reads `load=` itself, and the test must still pass.
- **Saving:** the other branch already marks `OfferBattles` and `StartBattle` as changes to save, so this plan's requests need no new call.
- **Messages written in a battle:** the other branch saves and loads `SideMessage.Battle` and `Beat` (`SideMessagesTable`), so a loaded match keeps the mark with no more work. Do not change that table here. Until both are merged, a match file forgets the battle of a message, which nobody notices because nothing loads a file yet.

### Checks for Each Phase

Run only these. A later stage runs every suite and tries the program. `dotnet build` takes up to four minutes. Confirm that it succeeded before you trust a test run.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~<class>"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<class>"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~<class>"
```

A phase that touches `AgentWars.Godot` also runs the load check after the build, which must report no problem:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
```

**Tests must last.** Wait for a condition, as `SessionTestHarness.WaitUntilAsync` does, and never for a fixed time. Use hang limits of minutes, free ports, temporary folders, and no dependence on test order. Tests in `AgentWars.Presentation.Tests/Battles` build on `BattleSamples`, and host tests on `BattleScenes`.

## Scope

**In:** the battles list, the markers, the menu setting, selection and every order in a battle, cargo edits, the Orders tab and panels, tooltips with odds, Ready for a beat, beat reports, the result dialog, the end summary, and the automatic Ready.

**Out, by a User row:** watching another player's battle, the beat timer, the paused-battle screen, replaying beats with P, marching by scripted commanders, changing battle options during a match, new recorded numbers or charts, any match file change, and the host's ending of human against human battles.

**Not in the reference's battles, so not added:** missile launches, building, hiring, dismissing, fog, and automatic fire for the human.

## Facts to Rely On

### What the Host Does

- A human's battle against an AI side or Neutral has `BattleShape.WithHuman`, and the human is always `Lead`. `TwoParty` covers AI against AI and human against human.
- After Ready the host may pause the turn. It sends a `BattleOfferUpdate`. The seat's view still has the positions from before the turn. The client must answer, with `null` for Ignore, or the match waits.
- **The battle arrives before the turn that led to it.** After a Fight the client reads `BattleArrived` (beat 1) first, and only then the `ViewArrived` that carries that turn's playback. The host sends its views right after the answer, `UpdatePairing` keeps back the view of the new turn because its playback is still missing, and the battle passes at once. The playback follows and frees the view. `BattleView.StrategicTurn` is the number of the new turn, which is that view's `TurnNumber`. For a battle from a marker, or after a load, the newest view already has that number. Observers get the same order. Phase 2 proves it with a test. `BattleHost.Queue` holds every view while a battle is active, so without a change the turn would play after the battle.
- `BeatReadyRequest` is checked as a whole and refused with `InvalidOrders` and a Core text. A bad **air drop** is never refused, only skipped, and an `Embarks` row refused after fire leaves side effects. So the client checks drops itself and never sends `Embarks`: boarding goes through `BattleCargoSlotRequest`.
- A slot edit sends the battle again for the same beat with no playback. So clear drafts only on a new beat.
- A `WithHuman` battle that ends by a wipe-out gives a notice with no `EndReason` or `Winner`, and no last view. The client works out the result with `BattleOutcome.After` and `TacticalAnnihilation.OfHumanBattle`.
- `ExitBattleRequest` ends the battle at once when no human has committed the beat. Otherwise it ends after the beat. `BeatOrders.ExitBattle` does nothing in a `WithHuman` battle, so never set it.
- **Several battles in one turn.** One player chooses at most one hex for each turn. With several humans, each may choose one, and the battles run one after the other in the same turn. The host refuses edits and Ready until the last one has ended.
- A match that ends, or a battle that the host abandons, can tell of a battle and then give no end notice, only `MatchFinished`.
- **Who writes in a battle.** Only model-led commanders write during a battle, and only to the other party when it is an AI side (`BattleTalk.OpponentSeat`), as in the reference. An AI side writes nothing to a human that it fights. The player's own lines go out when the turn resolves. So the messages to mark come from battles between AI sides, which a new match offers only when it is observed or when the console turns them on. Nobody writes to Public in a battle.
- AI sides plan their next strategic orders only after the battle has ended. Until they are ready, `ReadyState.Of` gives `AiThinking` with the button disabled.
- `startBattle` is refused with `SeatReady` while the seat is Ready, and with the texts of `PlanningEntry` otherwise. It does not look at the seat's offer setting, so a marker works with the setting off, as in the reference.

### Core Checks That the Client Can Call

`BattleContext.Of`, `HumanMarches.Plan` and `MessageOf`, `MovementOutcomes`, `LegalDestinations`, `RangedTargetValidation`, `RangedTargets`, `StrikeChecks`, `BattleAirDrops`, `FerryAirportRules`, `SlotEdits`, `FireTerrain.MaxRange`, `BattleHitNumbers`, `BattleOdds`, `BattleCover` and `BattleLabels` are in public classes of Core. `BattleOptionRows` in `AgentWars.Core/Battles/Briefing` shows how they are used together. Use them, and copy no rule.

### What the Client Can Reuse

`MapGesture`, `UnitSelection`, `AimMode`, `PlanRequest`, `PlanKind`, `OrderLayer`, `OrderLineSpec`, `InvalidCross`, `RangePerimeter`, `HoverRoute`, `OrderRow`, `UnitLayer`, `OrdersTab`, `SelectionPanel`, `StackCallout`, `TurnLossSections`, `LossLines`, `ReportLog`, and the way `BuildMarkerLayer` follows hexes. The patterns to copy are `PlanningState.From`, `OrderPlanner`, `OrderLines`, `OrderRows`, `HoverRoutes` and `TurnSummary`.

## Design Overview

| Part | New code | Job |
|---|---|---|
| Battle planning | `AgentWars.Presentation/Battles/Planning/` | The battle as the rules see it, names, drafts, planner, lines, rows, hover, tips |
| Battle texts | `AgentWars.Presentation/Battles/Reports/` | Beat report, tally, end summary, result sentence |
| Battle entry | `AgentWars.Presentation/Battles/Entry/` | List rows, markers, opening order, automatic Ready |
| Order input | `AgentWars.Godot/Battles/BattleOrderInput.cs`, `BattleTips.cs` | Forward clicks and draw results |
| Theater | `AgentWars.Godot/Play/PlayTheater.cs` | Which map the panels, callout, Orders tab and tips belong to |
| Human flow | `AgentWars.Godot/Battles/HumanBattle.cs` | Orders, Ready, refusals, reports and result of a human battle, called by `BattleHost` |

`BattleHost` keeps its queue and its order of events. It calls `HumanBattle` at a few points. An observer's battle keeps its present behavior, except for the opening order in phase 12.

## Phase 1: Five Small Host Changes

**Goal:** the host tells a client five facts it needs. These are the only host and protocol changes.

### Exact Members

| File | Member | Change |
|---|---|---|
| `AgentWars.Core/Views/DestroyedBattleUnit.cs` | `DestroyedBattleUnit(UnitId Id, Owner Owner, UnitType Type, string Name)` | New record |
| `AgentWars.Core/Views/BattleView.cs` | `BattleNotice.Destroyed` | New `ImmutableArray<DestroyedBattleUnit> { get; init; } = []` |
| `AgentWars.Core/Battles/DestroyedInBattleLine.cs` | `ByOwner(IEnumerable<DestroyedBattleUnit>)` | New overload. Both overloads share one private formatter |
| `AgentWars.Host/Sessions/Battles/BattleRunner.cs` | `LastEnd` | New `internal (BattleId Battle, ImmutableArray<DestroyedBattleParent> Destroyed)? { get; private set; }` |
| same | `End(BattleEndMode)` | One statement that sets `LastEnd`, before `StartNext()`. `finishing` is scoped to the `if` at the top of `End`, so read the battle's ID from `match.State.Battle` before `BattleSession.End` is called, and set `LastEnd` to it with `ended.Destroyed` after |
| `AgentWars.Host/Sessions/SessionBroadcast.cs` | `SendEnd(Battle)` | Fills `Destroyed` for each viewer |
| `AgentWars.Host/Sessions/TurnCycle.cs` | `PlayBattle` | Remembers the human parties with a plan in a line above `int beat = ...`, and calls `BeatRefusals.Send` after its `SendViews()` |
| `AgentWars.Host/Sessions/Battles/BeatRefusals.cs` | `Send(SeatClaims, BattleRunner, IEnumerable<SeatId>, BeatStep)` | New internal static class |
| `AgentWars.Core/Views/MatchView.cs` | `OwnView.FoughtThisTurn` | New `bool { get; init; }` |
| `AgentWars.Core/Views/MatchViewProjection.cs` | `OwnData` | Sets it from `state.FoughtThisTurn.Contains(own.Id)` |
| `AgentWars.Host/Protocol/BattleOfferUpdate.cs` | `OfferedHex.Yours` | New `string? { get; init; }` |
| same | `BattleOfferUpdate.WorldMapOnly` | New `ImmutableArray<OfferedHex> { get; init; } = []` |
| `AgentWars.Host/Sessions/Battles/BattleRunner.cs` | `RowsFor(SeatId)` | New one-line accessor that returns the seat's `ImmutableArray<OfferRow>`, empty when no offer is open |
| `AgentWars.Host/Sessions/Battles/BattleRequests.cs` | `Offered(MeleeCandidate, SeatId?)` | Fills `Yours` |
| same | `Announce()` | Fills `WorldMapOnly` with the rows that are not `Eligible` |
| `AgentWars.Host/Protocol/MessageLine.cs` | `MessageLine.InBattle` | New `bool { get; init; }`, false by default, in the record's body, so no constructor call changes |
| `AgentWars.Host/Sessions/MessageFeed.cs` | `Send` | Sets it from `message.Battle is not null` |

### Steps

1. Add the destroyed list. `SendEnd` uses `LastEnd` only when its battle is the one that `passed` names. A viewer for whom `BattleViews.Sees` is true gets the whole list, which always includes a party. Any other viewer gets only its own units. The list must also go out when `last` is null, because a battle that was left at once can destroy units too.
2. Add the refused beat. In `PlayBattle`, before `int beat = ...`, keep `battles.Parties.Where(seat => !IsAi(seat) && battles.HasPlan(seat))` as an array (on the other branch, the seats in `plans`). `ResolveBeat` removes only the refused party's plan (`BeatChecks.RefusedParty`) and `BeatStep.Refusal` holds the text. When `step.Refusal` is set, send `RequestRejected(RejectionReason.InvalidOrders, step.Refusal)` to the holder of each human seat that had a plan before the call and has none after it. The views still go out as today.
3. Add `FoughtThisTurn`. It tells a seat about itself only.
4. Complete the offer. `Yours` is the `Summary` of the chooser's own `MeleeParty`, and null when the chooser has no unit there or an observer is asked. `WorldMapOnly` holds the candidates of the seat's own `SeatOffer` rows that are not `Eligible`. `BattleOffers` builds those rows from the hexes the seat sees after movement, which is the same set that the reference shows, so nothing hidden goes out. They are hexes with three or more sides, hexes between two other sides, and hexes between the player and one other side whose battle could not be placed. A hex that another human already chose is eligible, so it is not in the list. An observer's offer has an empty list. `WorldMapOnly` does not decide whether an offer is sent: with no offered hex there is still no message.
5. Mark the messages of a battle. `MessageLine.InBattle` is the only new fact, and it goes only to a client that gets the message itself. `MessageVisibility`, which decides who reads a message, does not change:
   - A player reads their own lines, Public, and every line between AI sides, so also what two AI sides write in their battle.
   - A watcher reads every line with an AI side in it. A direct line between two humans stays hidden until the match ends with the reveal option on.
   - The mark gives nothing away. Everybody already learns that the two sides fight, from the seat status `InBattle` and from `BattleNotice`, which names both sides to a client that cannot see the hex.
   - **Do not send the battle's ID or the beat.** `BattleNotice` keeps the hex and the beat from a client without sight, and the line must not tell them either.

**Tests:** extend `DestroyedInBattleLineTests`, `MatchViewProjectionTests` (true for the seat that fought, false in another seat's view) and `BattleEndNoticeTests` (a wipe-out, a battle left at once, a viewer without sight, and a second battle that does not repeat the first one's list). Extend `BattleOfferProtocolTests`: `Yours` for the chooser, a hex with three sides, a hex between two other sides and a hex of the player that could not be placed in `WorldMapOnly`, no contested hex that the seat cannot see, and an observer's offer with neither. Extend `MessageFeedTests`: a line of a battle has the mark for a player who is no party and for a watcher, in a whole history and in new lines, a line of a turn has none, a direct line between two other humans still reaches nobody, and the encoded line holds neither the battle's ID nor the beat. Extend `MessageCodecTests.MessagesUpdateRoundTrips` with a marked line, and read a line without the field as not marked. Extend `BattleConsultationTests.TheTwoPartiesTalkBeforeEitherIsAskedForOrders`: the watcher gets the marked line after the `BattleUpdate` of the same beat. For refusals, follow `BattleRefusalTests`, and check that only the refused party hears of it. `BattleRunnerTests.ATurnWithTheBattlesOffPlaysAsTheCoreTurnDoes` must pass unchanged. Add the new members to any protocol round-trip test that lists members.

**Documents:** the protocol rows in `doc/architecture-v1.md`, and who sees the destroyed units, the offer's hexes and the mark of a battle's message in `doc/multiplayer-v1.md`.

This phase adds no host request, so nothing in it needs the other branch's `Keeper.Changed(...)`. `BeatRefusals.Send` and `RowsFor` only read state.

**Done when:** the tests pass and the diff of the host holds nothing outside the table.

## Phase 2: The Client's Battle Requests

**Goal:** the client can send every battle request, in order, and reads the whole offer.

1. `BattleOffered` gets `ImmutableArray<OfferedHex> WorldMapOnly { get; init; } = []`, and its arm in `UpdatePairing` fills it. `Yours` arrives inside `OfferedHex`.
2. In `SeatClient`, change `ReadyBeatAsync(int beat)` to `ReadyBeatAsync(int beat, BeatOrders? orders = null)`. Add `StartBattleAsync(HexCell)`, `OfferBattlesAsync(bool)` and `EditBattleCargoAsync(HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit)`.
3. Add `AgentWars.Presentation/Battles/RequestLine.cs`: a small queue that starts each send only after the one before it finished. `MatchSession.Send` starts a task for each request and keeps no order, and a cargo edit must reach the host before the Ready that follows it. A failed send must not block the next one.
4. In `MatchSession`, give `ReadyBeat` the orders, and add `StartBattle`, `OfferBattles` and `EditBattleCargo`. These four and `ExitBattle` go through one `RequestLine`. All other requests stay on `Send`.
5. **Mark battle messages in the chat,** as `appendHistoryRow` in the reference's `chatPanel.ts` does. `ChatMessage` and `ChatRow` get `bool InBattle { get; init; }`, `MatchChat.Take` fills it from the line, `ChatPanelState.RowOf` passes it on, and `ChatTexts.BattleMark` is " (battle)". `ChatHistoryView.RowOf` draws it right after the recipient's name and before the colon: "{flag} {sender} → {flag} {recipient} (battle): {text}". It has the row's weight and color. A staged line never has it. The reference puts this text in the chat history and nowhere else. Phase 8 does the part in Reports.

**Tests:** `ChatPanelStateTests` (a marked row, an unmarked one, and both in one turn), `RequestLineTests` (order kept, a failure does not block). New `AgentWars.Host.Tests/Clients/SeatClientHumanBattleTests`, with a claimed human seat and a contested scene:

- Offer, Fight, beat 1. The offer holds `Yours` and `WorldMapOnly`. The test records the order of updates and proves the fact above: `BattleArrived` comes before the `ViewArrived` with the turn's playback. It also proves that `BattleView.StrategicTurn` equals that view's `TurnNumber`.
- Ready with a move and a shot gives beat 2 with a playback that holds them.
- A bad order is refused, and the same beat can be sent again.
- A cargo edit sends the same beat again without a playback.
- `StartBattleAsync` from planning, then Exit, and `FoughtThisTurn` in the view after it.

**Done when:** the tests pass. If the order of updates differs from the fact above, correct phase 12 and log it.

## Phase 3: The Battle as the Rules See It

**Goal:** one immutable object that every later phase asks. All files are in `AgentWars.Presentation/Battles/Planning/`.

1. `BattlePlanning.From(GameMap map, MatchView world, BattleView view, ImmutableArray<UnitBirth> births, SeatId viewer)` builds a `Battle` and its `BattleContext`:
   - The `MatchState` comes from `PlanningState.From(map, world)`.
   - Terrain, roads, rubble and fortifications come from the view's cells. The sub-units, their cells and carriers come from its rows.
   - The weather is `WeatherRules.StateAt(map, view.Hex, view.StrategicTurn, startMonth)` unless weather is off. The weather, terrain and tech levels come from `world.Settings.Bonuses`.
   - A sub-unit's origin comes from `births` by its strategic unit. Use the state's unit only when there is no birth.
   - It exposes the view, the context, one `MarchPlanCache` for the beat and the player's `Owner`. It finds units by stand-in `UnitId` and by `SubUnitId`.
2. `BattleNames.Of(UnitId standIn)` decodes with `TacticalLossIds.Decode` and names with `BattleLabels.Of`. Use it in `BoardUnit.Name` for a stand-in, and in `TransportTab` where a unit is named. A strategic unit's name does not change.
3. `BattleDrafts` is an immutable record: marches, shots, strikes, drops and ferries, by `SubUnitId`, in the order given. It keeps one order of each kind for a unit. A strike, a drop and a ferry replace each other. Check in `OrderDrafts` and in the reference (`tacticalPendingMarches` and the pending lists) which other pairs replace each other, and copy that.
   - `ToBeatOrders()` fills every list except `Embarks` and leaves `ExitBattle` false.
   - `Pruned(BattleView)` drops orders of units that are gone.
   - `AfterBeat(continuations)` keeps only the rest of longer marches.
   - `WithoutMarches(units)` serves cargo edits.
4. `BattleParty.Of(BattleView view, SeatId? viewer, bool observing)` returns true when the client plays one of the two parties: not observing, and `viewer` is the seat of `view.Lead` or `view.Opposing`. Every later phase that says "a party" asks this function with the newest view, never a value kept from the opening. The other branch's `BattleViewer.Watches` answers a different question (a human who watches other sides) and `BattleParty` must not call it, so that this branch builds alone.

**Tests:** `BattleParty` gets `BattlePartyTests` (lead, opposing, a third seat, an observer, a view whose lead changes between two calls). `BattlePlanningTests` compare with the real battle, because a wrong rebuild gives wrong warnings. Build battles as the Core tests do (`AgentWars.Core.Tests/Battles/Beats/BattleWorld.cs` is the pattern), project them with `BattleViews.For`, rebuild them, and require equal legal destinations, legal ranged targets, ranges and hit numbers for each of the player's sub-units. Cover weather on and off, a fortified cell, a seaport, loaded cargo and a mercenary. Add `BattleNamesTests` and `BattleDraftsTests`.

**Done when:** the rebuilt battle and the real one give equal answers in every case. Log any field that cannot be rebuilt, such as `InitialPlaced`, with its effect.

## Phase 4: Planning Orders

**Goal:** a double-click becomes drafts or a refusal with the reference's words.

1. `BattleOrderPlanner.Plan(BattlePlanning, BattleDrafts, PlanRequest)` returns a `BattlePlanResult` (`PlanKind`, refusal text, new drafts, `ClearsSelection`, `EndsAim`). The order of decisions, from the reference's tactical double-click handler:
   - Outside the footprint: ignored while aiming, and otherwise refused with "That hex is outside the active tactical battle."
   - Aiming: a shot, strike or drop for the selected units.
   - Every selected unit is already there: deselect.
   - Missiles in the selection: "Missiles cannot move. Deselect them to plan a march."
   - Air mixed with others: "Cannot issue grouped movement for mixed air and non-air units."
   - All air: a ferry. Otherwise a march through `HumanMarches.Plan`.
2. Take every other text from Core (`HumanMarches.MessageOf` and the validators) when it has the text. Otherwise add it to `BattleOrderTexts`, word for word from the reference. Missiles give "Missiles cannot fire or launch during a battle.", and a mixed strike gives "Strike needs a selection of air units only."
3. Check a drop fully here, with `BattleAirDrops.ValidateGroup`, because the host skips a bad one without a word.
4. A march longer than one beat stays as an order with the rest of its way. Before each Ready, plan all marches together again, because other marches and enemy moves change the way.
5. `BattleCargo` checks a slot edit with `SlotEdits.Apply` and gives the refusal text, or the request and the units whose marches end.

**Tests:** `BattleOrderPlannerTests` with one case for each branch and text, a group where one unit fails (nothing changes), and a march of three beats through `AfterBeat`. A comparison test sends accepted draft sets to `BattleBeat.Resolve` and requires no refusal. `BattleCargoTests`.

**Done when:** no draft set that the planner accepts is refused by the rules on an unchanged battle.

## Phase 5: Lines, Rows and Hover Routes

**Goal:** what the map and the Orders tab show for drafts.

1. `BattleOrderLines.Of(...)` gives `OrderLineSpec`s: one march route for each origin stack in the seat's color, solid for this beat and dashed for later beats, the crossed mark for a blocked way, and shots, strikes, drops and ferries as on the world map. Widths and colors come from the reference's tactical drawing code.
2. `BattleReach.Perimeter(...)` gives the dashed ring: the union of the selected units' ranges, clipped to the footprint. A strike or a drop reaches the whole footprint. Reuse `RangePerimeter.Loops`.
3. `BattleHoverRoutes.Of(...)` gives the route to the pointer's cell.
4. `BattleOrderRows.Of(...)` gives the groups of `OrderRow`s, with "→ E8.K3 · 2h" for marches and the header "{n} queued for beat {b}".

**Tests:** `BattleOrderLinesTests`, `BattleReachTests`, `BattleHoverRoutesTests` and `BattleOrderRowsTests`. Check that no text holds a stand-in ID.

## Phase 6: Panels, Callout, Cargo and Ready

**Goal:** the models behind the controls.

1. Give `SelectionPanelModel` a second factory for a battle: "(E8.K3) · N selected of M", the same hints and chips, rows with their order or "No orders", and no dismiss.
2. `AimButton` gets battle versions: infantry may fire, missiles may not, and there is no launch button. Copy the drop tips and the strike target list from the reference.
3. `StackCalloutModel` takes a function for side names in place of the map and the view, so a battle can use it. `TransportTabModel` gets a factory from `BattlePlanning`. A ship cannot unload in a battle, so offer no landing.
4. `BattleReady` gets a human state. Add `bool IsParty { get; init; }` to the body of `BattleReadyInput`, filled by `BattleParty.Of` (phase 3). A party with no orders may press Ready. While its opponent's commander plans, the button is disabled and reads `ReadyState.AiWait`, as in the reference, and orders stay editable. After a press it is disabled until the next beat or a refusal. If the other branch is merged, `Watching` is checked first. The battle has no Un-ready, as in the reference.
5. `BattleAutoAdvance.ShouldPress` gets the same fact and never presses for a party.
6. `BattleHeaderModel` for a human battle: "yours" on the left, no beats left, no "Holding fire", and the reference's tips for the force bar and Exit.
   **Exit while Ready waits.** The reference disables Exit Battle while an advance waits on its commit (`tacticalPhasePlanning` false in `tacticalExitButtonDom.ts`), as well as during playback, and hides it while the result dialog is open. `BattleExit` already hides it in the result stage and disables it outside planning, and does not change. Phase 12 adds the waiting case in `BattleWiring` (a new `DisableExit` method), so that `ShowHeader` and its signature stay as the other session has them.
7. Put the new tips in a new file. `ControlTips` looks them up there.

**Tests:** extend `PanelModelTests`, `TransportTabModelTests`, `BattleTextsTests` and `BattleHeaderModelTests`, and add `BattleAimButtonTests`. Every present test for the world map passes unchanged.

## Phase 7: Tooltips With Odds

**Goal:** hovering in a battle tells what the reference tells.

1. `BattleHexTooltip.Build(...)`: the name with its code, Features, Terrain, Weather and Effects. A cell with one token adds Unit, DOB, Mercenary and Bonuses. It has no Control, Production or Tech.
2. `BattleOrderTips.Build(...)` replaces it while units are selected, and Shift brings the hex tip back:
   - "Blocked:" with the reference's word for each case, from `controlTooltipText.ts` and the tactical order tips.
   - A legal march: "Slower:" and "Using:".
   - A shot: the enemy roster, Effects, Cover, and "Kill: x%, Hurt: y%, Loss: z%" from `BattleHitNumbers` and `BattleOdds`.
   - A strike: Effects and Cover, with no odds. A ferry: nothing. Every refused drop: "Blocked: Cannot strike here", as the reference does.

**Tests:** `BattleHexTooltipTests` and `BattleOrderTipsTests`. One test compares the percentages with the numbers that `BattleOptionRows` gives an AI for the same shot.

## Phase 8: Reports, Summary and Result

**Goal:** truthful texts about what happened. New files are in `AgentWars.Presentation/Battles/Reports/`.

1. `BeatReport.Build(...)` gives a `ReportText`, or null when the beat had nothing to show. It has "Your Losses", "{name} Losses", "Neutral Losses" and "Updates", with the cause lines of `TurnLossSections` and "Fortifications in AA.B0 and AA.B9 absorbed 2 hits." The source is `readyTacticalCommit.ts`, `readyResolutionAnnouncements.ts` and `turnLossSections.ts`. `ReportLog` gets `BeatTag(int beat)`, "B{n}".
   **Messages of a battle in Reports.** The reference writes no " (battle)" there. It files what a commander said under the tag of the open beat, "B{n}", where a turn's message has "T{n}" (`currentConsoleReportTag`), as an entry of its own for each consultation. Do the same:
   - `SpokenMessage` and `CommanderDispatch` get `bool InBattle { get; init; }`, `string? BattleId { get; init; }` and `int? Beat { get; init; }` in the body of each record, so no call of their constructors changes. `CommanderSpeech` keeps the lines of a battle apart from those of the turn, by battle and beat, so one commander can have an entry "T4" and an entry "B2" in the same turn. Its `Lines` table is keyed by seat and turn today: add the battle part to the key, and keep `Words` (broadcast and strategy) keyed as it is. `Dispatch(seat, turn)` and `All()` return the turn's dispatch and one dispatch for each battle part.
   - The battle and the beat come from the client's own newest `BattleView`, because the host sends neither. The host sends a beat's view before the messages written in it, so that view is the right one. Two battles of one turn can both reach beat 2, so the battle's ID is part of the key.
   - A client that has no such view (it cannot see the hex, or it reads an old message in a whole history) gets `InBattle` true with no battle and no beat, uses the turn's tag, and still has an entry of its own.
   - `ReportEntry` gets `string? BattlePart` (null for a turn's entry), and `ReportLog.FileSpeech` takes it as a last parameter and replaces an entry only when the sender, the turn and the battle part are equal. `MatchReports.NoteSpeech` passes the tag from `ReportLog.BeatTag(dispatch.Beat)` when the beat is known, and `ReportLog.Tag(dispatch.Turn)` otherwise.
2. Add `DestroyedInBattle` to `TurnSummaryContext`, a list that defaults to empty. `TurnSummary` adds each owner's line from `DestroyedInBattleLine.ByOwner` to that owner's section. A report whose only content is such a line must still show.
3. `BattleTally` collects a battle's numbers as beats arrive: the first beat seen, the beats fought, and for each side the sub-units lost and destroyed.
   - Losses are the distinct units in `AirRemoved`, `RangedRemoved` and `MeleeRemoved`.
   - Destroyed are the distinct victims in the four `KillsBy…` lists, counted for the owner of their killers. Cargo that sank with its ship counts as lost. Count it as destroyed only when a kill row names it.
   - A slot edit repeats a beat with no playback and changes nothing. A first view above beat 1 or a jump of more than one beat marks the tally as incomplete.
4. `BattleSummary.Build(...)` gives the end summary:
   - Title "Battle summary". Lines: "Beats fought: 6", "You: 5 sub-units lost, 8 destroyed" and "{name}: 8 sub-units lost, 5 destroyed".
   - **What the client can know.** A battle has no fog for a party, so its numbers are exact when the client saw every beat. When it did not, "Beats fought" still comes from the beat number, the losses get the title "Losses since beat {n}", and nothing claims the whole battle. When the client saw no playback at all in such a battle, the losses are left out.
   - A battle that was left before any beat says "No beats fought." and nothing else.
   - The summary names no strategic units. They are in "{units} destroyed in battle.", which comes from the host's list.
   - Only a party gets a summary. An observer with one side's sight may miss losses, so a watched battle shows what it shows today.
5. `HumanBattleResult.Of(...)` gives "You win!", "You lose." or "All units destroyed." from `TacticalAnnihilation.OfHumanBattle`, or null when the battle was left.

**Tests:** `BeatReportTests`, `BattleTallyTests` (the three lists, cargo, a repeated beat, a late join, a missed beat), `BattleSummaryTests` (each wording, one and many), `HumanBattleResultTests`, and additions to the turn summary tests. For messages, extend `CommanderSpeechTests` and `SpeechReportTests`: a turn and two beats of one commander give three entries with their tags, a second line of the same beat replaces its entry, a message without a known beat gets the turn's tag and does not join the turn's entry, two battles of one turn with a line each at beat 2 give two entries, and a match without battles files exactly what it files today. Add the same cases to a `ReportLogTests` row for `FileSpeech` with a battle part.

## Phase 9: When the Game Presses Ready

**Goal:** the rule for the automatic Ready, as pure and tested code in `AgentWars.Presentation/Battles/Entry/AutomaticReady.cs`.

### What the Reference Does

`tacticalPerformBattleExit` in `tacticalExitFlow.ts` runs when the player presses Exit in the header or Exit Battle in the result dialog. It ends the session, clears the battle, loads the new state, restores the world map's drafts without dead units, frames the units when the match is observed with auto-advance on, and then runs the same code as a click on Ready. That click does nothing when the match is over, when another Ready is running or when a result is open. While AI orders are still being planned it only shows "AI planning is still running. Ready will unlock when it finishes." A failed exit or a newer match returns before it. The Ready can commit the turn after a Fight battle, open the next battles list, or start a playback.

### The Rule Here

The host lets AI sides plan only after the battle, so right after it Ready is nearly always disabled. Dropping the press there would break the player's choice that Ready is always pressed. So the press is **armed** when the battle closes and **made** when the button unlocks.

1. **Arm** when the battle screen has closed for a battle in which this client was a party: after Exit Battle in the dialog, or after a header Exit that the host accepted. Do not arm when an observer's battle closes, when the scene could not be shown, or when the match ended.
2. **Decide** in each frame while armed. `AutomaticReady.Decide(AutomaticReadyInput)` returns `Wait`, `Press`, `TellAndWait` or `Drop`. The first row that fits counts:

| Case | Result |
|---|---|
| The match ended, the connection closed, or the seat is knocked out, no longer this client's, or the client observes | `Drop` |
| A battle is active or waits to open, a view is held, the world map plays something, or the first view after the battle is not shown yet | `Wait`. Another human's battle of the same turn may follow, and the host refuses Ready until it has ended |
| The turn number is not the one that the first view after the battle showed | `Drop`, because the turn has moved on |
| The seat is already Ready, or an offer is open | `Drop` |
| The player has taken over (see below) | `Drop` |
| The button is enabled and would send this seat's Ready | `Press`, once, with the restored drafts |
| The commanders wait for Start (`CommandersWait`) | `Drop`, because the wait could last for ever |
| Anything else, such as AI sides that still plan | `TellAndWait` the first time, with the reference's toast, then `Wait` |

   **The player has taken over** when, after the battle closed, they gave or cancelled an order, changed a build queue or cargo, staged or cancelled a message, or pressed Ready or Un-ready. Count these where the player's own act is handled: the request that is sent, and a method of `OrderInput` that only a gesture or a cancel button calls. Do not count `OrderInput.DraftsChanged`: `SetView` raises it on every view, so each commander that gets ready would drop the press.
3. A press goes through the same method as a click, for the turn of the newest view. `MatchChrome.ReadyChosen` cannot be raised from outside, so `PlayedMatch` hands over its `OnReadyChosen` as an `Action<ReadyPress, int>`, and the button's state comes from `MatchChrome.ReadyDriver.State`. The host may refuse it. The refusal shows as a toast, as for a click, and the press is not repeated.
4. **"Start the next turn when every commander is ready"** acts only for an observer, and this press only for a player, so the two never press for the same turn. A player with the box ticked gets one press after a battle and no others, as today.

**Tests:** `AutomaticReadyTests`, with one test for each row, one for the order of the rows, one that a press happens only once, one for a second battle in the same turn (the press waits and is then made), and one where new views arrive while it waits and nothing is dropped.

## Phase 10: Orders in the Battle Scene

**Goal:** clicks in a battle select units and draw drafts. Nothing starts a human battle yet.

1. **Make room first,** with no change in behavior. Move the chart state of `PlayedMatch` (relations, statistics, chart seats, viewer, shown turn and `ChartsNow`) into `AgentWars.Godot/Play/MatchCharts.cs`. Then add one field for `AgentWars.Godot/Play/MatchBattles.cs`, the owner of the theater, and from phases 12 to 14 of the automatic Ready, the list, the markers and the offer setting. `PlayedMatch` only creates it, passes it each shown view and update, calls its `Process` and disposes it. `BattleHost` stays in `_battles`. `PlayedMatch` must end each phase at 595 lines or fewer. `MatchBattles` also remembers the ID and beat of the newest `BattleView` that arrived (when it arrives in `ReadUpdates`, not when the battle screen shows it), null with no battle or only a notice, and `MatchMessages` reads it through a `Func<(string Battle, int Beat)?>` for the tag and the key of a battle's message (phase 8).
2. `MapInput.SetBoard` takes an `IUnitBoard`. `BattleMap` owns its own `MapInput(CameraRig, MapScene, UnitLayer)` and `OrderLayer`, which `BattleOrderInput` makes the first time a shown view makes the client a party (`BattleParty.Of`) and switches off, with its drafts, selection, lines and hover, when a later view no longer does. An observer's scene stays without input, as it is today, and nothing is decided once at the opening.
3. Add `PlayTheater`: the one object that says which `MapInput`, board, drafts and models the panel, the callout and the Orders tab use now. `PanelHost` and `CalloutHost` subscribe to a `MapInput` once and cannot detach, so they attach to the theater once, and the theater forwards the events of the active map. Never attach them twice.
4. `BattleOrderInput` mirrors `OrderInput`: gestures go to `BattleOrderPlanner`, the result to `BattleDrafts`, and lines, rows, ring and hover routes to the layers. A refusal is a toast and keeps the aim. A success clears the selection and the aim.
5. `BattleWiring.Enter` switches the theater to the battle and `Leave` switches it back. Entering closes the build popup and the callout and ends an aim on the world map, as the reference does. The world map's drafts stay in `OrderInput` and are hidden during the battle. `OrderInput.SetView` drops the orders of dead units after it.
6. During a playback, a result or a sent Ready, the battle takes no new order. Panning, zooming and hovering still work.

**Checks:** the build, `SelectionTests`, `PanelModelTests` and the load check. Read every `Attach` call once more, and list in the run's report how each event is released when the battle closes.

## Phase 11: Tips and the T Key in the Scene

**Goal:** the tooltips of phase 7 show in the battle.

1. `BattleTips` implements `IHexTipSource` like `HexTips`, with the battle's `MapInput`. The theater puts it in `TooltipLayer.Hex` and puts the world's back.
2. Holding T hides the terrain fill and the fortification ticks, and shows no codes. Other map layer keys do nothing in a battle.

**Checks:** the build, `BattleHexTooltipTests`, `BattleOrderTipsTests` and the load check.

## Phase 12: The Human Battle From Start to End

**Goal:** `BattleHost` plays a human's battle. New logic goes in `HumanBattle.cs`, and `BattleHost` stays under 600 lines.

1. **Make room first,** with no change in behavior. Move the opening of a battle (`OpenStep`, `FinishOpen` and `AbandonLoad`) out of `BattleHost` into `AgentWars.Godot/Battles/BattleOpener.cs`. Do not move the lines that the other session changes. `BattleHost` must end this phase at 595 lines or fewer.
2. **The turn plays first.** Put the rule in `AgentWars.Presentation/Battles/Entry/BattleOpening.cs` as a pure function of the battle's `StrategicTurn`, the turn of the newest released view, whether earlier views are still held, `WorldBusy`, and whether the match ended:
   - The battle **waits for its turn** while the newest released view has a lower turn than `StrategicTurn`. During that time, and only then, a view whose turn is not later than `StrategicTurn` goes to `Release`.
   - Views that are already held go first, in their order. A view never overtakes another one.
   - Loading starts when the awaited view was released and `WorldBusy` is false. From then on every view is held, as today, so nothing plays while the camera moves.
   - A battle from a marker and a first view after a load already have their turn, so they open at once, as today.
   - A battle that has not opened is dropped when the match ends, the connection closes or its end notice arrives first. Its turn still plays. Without this it would open over a finished match, or hold the views for ever.
   - A battle that the client only gets a notice of never waits and holds nothing.
   - **An ordinary turn does not touch this code.** With no battle active or waiting, `Queue` releases a view at once, through the same first lines as today.

   The same rule serves observers, as in the reference. The report of that turn stays held until the battle ends, as `HoldReport` does now.
3. **A new beat:** prune the drafts, keep the rest of longer marches, show the board, and clear `_pressed`. File the report of the beat that was just resolved under its own number when its playback starts. The same beat again refreshes the board and keeps the drafts. `BattleHost.Present` frames the units whenever the "Start the next turn when every commander is ready" box is ticked, for any viewer. For a party it must not: a slot edit shows the same beat again, and the camera would jump while the player plans. A party's view only frames the whole battle area when it opens (step 8).
4. **Ready** plans the marches again and sends `ReadyBeat(beat, drafts.ToBeatOrders())`. It remembers the planned rest of the marches for `AfterBeat`. It never goes through `ReadyPress.SendReady`, because `PlayedMatch.OnReadyChosen` would send the world map's orders.
5. **A refusal**, at once or as the beat resolves: the toast shows the host's text, the drafts stay, and Ready unlocks.
5a. **Exit while Ready waits.** After a press, and until the next beat or a refusal, the header's Exit is disabled, as in the reference. `HumanBattle` calls `BattleWiring.DisableExit()` right after each `ShowHeader` while that holds. It keeps the button's visibility and disables it, and is a new method, so `ShowHeader` stays as it is.
6. **The end.** When the battle ended with a wipe-out, the last beat plays first. Then the dialog shows the sentence, the summary and one Exit Battle button. Escape does not close it, the header's Exit hides and Ready is disabled. After a header Exit there is no dialog, as in the reference. In both cases the summary is filed in Reports as a notice, with the tag of the last beat. A header Exit also shows it as a toast.
   - **`BattleEndRules` does not apply to a party.** It makes an observer's ending timed, or skips it, when the "Start the next turn…" box is ticked, and shows a dialog for a battle that this client left. The reference's human dialog (`tacticalAnnihilationDialog.ts`) looks at neither: it stays until the player presses Exit Battle. So for a party, `BattleEnding.Begin` takes the sentence from `HumanBattleResult`, never starts the timer, and shows no dialog after the player's own Exit. The observer's rules stay as they are.
   - `BattleResultDialog.Ask` gets a second form for a party: the sentence, the summary lines and a button whose text is "Exit Battle" with the reference's tip (`annihilationExitTooltipText`, put in the new tips file of phase 6). The observer's form, "Ok", stays.
7. **Units destroyed in the battle.** After a Fight battle, the notice's list joins the held report of that turn. After a battle from a marker, it waits for the next turn's report. Keep the list in a small class in Presentation, and use it once.
8. **The camera and the way back.** A human's battle opens with the whole battle area in view, as an observer's does now. On the way back, release the views, restore the camera that the loading saved, the map and its selection, and arm the automatic Ready of phase 9. Do not frame the units: the reference does that only in an observed match with auto-advance on, which `MapFraming.ShouldAutoFrame` already covers. A new `AutomaticReadyHost` in `AgentWars.Godot/Play`, owned by `MatchBattles`, gathers the input and makes the press.
9. **Failures.** A scene that cannot be shown exits the battle as today and presses nothing. A match that ends, a closed connection and Leave match during a battle drop the drafts and the armed press. An Exit that the host refuses shows "Could not exit tactical battle." and enables the button again: `BattleHost.Exit` ignores a second call while `_exitSent` is true, and `Refused` must clear it when the refusal is not one that crossed the battle's end (today `Refused` treats every `NotInBattle` while `_exitSent` is true as a crossing and keeps the toast away). A refusal with no end notice queued and a battle still on screen is a real refusal: clear `_exitSent` and show the toast.

**Tests:** `BattleOpeningTests`, with one test for each point of step 2, among them a series of ordinary turns in which every view is released at once and in order. `HeldViewsTests` unchanged. Decisions in `HumanBattle` that can be wrong, such as which drafts survive which update, go in `HumanBattleSteps` in Presentation, with `HumanBattleStepsTests`.

**Checks:** the build, these tests and the load check.

## Phase 13: The Battles List and the Markers

**Goal:** the two ways into a battle.

1. `BattleListModel` (Presentation) is built from plain rows, which the Godot side copies from `BattleOffered`, because `AgentWars.Presentation` does not reference the host. It gives the title "Tactical Battles (N)", where N counts the offered hexes, the intro, and one row for each offered hex. A row has the hex's tooltip text, `Yours` or "—", and the enemy's name and summary (", defends in place" for Neutral). Fight is disabled until a row is picked. Below the rows, when `WorldMapOnly` is not empty, comes "Resolve on the world map this turn" with one of these, by what the offer says: the player and two or more others, "Three sides: you, {A}, {B}"; the player and one other, whose battle could not be placed, "{own name} vs {B}"; only other sides, "{A} vs {B}", joined with " vs " for more than two. `Yours` tells whether the player has a unit there. The sides stand in the order of the offer: seats first, and Neutral last. An empty summary shows "—". Copy the texts, the order and the tips from `meleeInterceptModal.ts` and `controlTooltipText.ts`.
2. Take both sides' units from the offer only. The view at that moment shows positions from before the turn. The offer names a side by its home's display name and holds no owner, so find the owner for the colored dot by matching that name with the homes of the view's seats, or "Neutral". Show the names as the rest of the client does. Test a seat with a nickname.
3. `BattleListDialog` (Godot): the reference's size, dimming and columns (`static/overlayChrome.css`). Escape or a click on the dimmed area is Ignore, and Escape then does nothing else. The charts and the Settings dialog close when it opens, and "New game" and "Charts" in the game menu are disabled while it or the battle's result is open. It answers once. A refused answer shows a toast.
4. `BattleMarkers.Of(...)` (Presentation) gives the hexes with a marker. Every condition must hold: planning phase, battles with humans on in the match, `FoughtThisTurn` false, the hex known, exactly two owners with the player among them, and the other one not human unless the match allows every battle. There are none while observing, in a replay, during playback or in a battle. It uses `BuildMarkers.ZoomShown`. It does not look at "Offer tactical battles": markers show with the setting off too, as in the reference.
5. `BattleMarkerLayer` (Godot) draws the magnifier button in the lower band of the hex, with the reference's size and tip, like `BuildMarkerLayer`. A click selects no unit and closes the build popup. It does nothing while an order is previewed, as in the reference: units are selected, the pointer shows a route or a target, and Shift is not held. Aiming is one case of that. When the seat is Ready the host refuses with a text, which shows as a toast.
6. While a start request is open, further clicks do nothing. A refusal or the battle's arrival clears that state.

**Tests:** `BattleListModelTests` (both columns, the dash, Neutral, three sides, two other sides, the player and one other side, and no second part when the list is empty), and `BattleMarkersTests` with one test for each condition. `AgentWars.Host.Tests` does not reference `AgentWars.Presentation`, so add no comparison across them: give `BattleMarkersTests` the same cases that `PlanningBattleTests` has for `PlanningEntry`, and name those in a comment.

**Checks:** the build, these tests and the load check.

## Phase 14: Switch It On

**Goal:** a new match with a human offers battles, and a player can switch the list off.

1. `ClientPreferences` gets `bool OfferBattles { get; init; } = true`, kept in the settings file. An old file without it reads as true.
2. `GameMenuModel` enables "Offer tactical battles" with its tick and the reference's tip, through a new field of `GameMenuState`. `GameMenuHost` toggles it.
3. `MatchBattles` sends `OfferBattles` when the first view of a played seat is shown and at each change, so a new and a loaded match are both covered. The host builds the finished turn from the state it had when it paused for an offer, so a change made in that moment is lost: when the tick changed between a Ready and the next turn's view, send it once more after that view. As a second guard it answers any new offer with Ignore at once while the tick is off. A change while the list is open does not close the list.
4. `LobbyOptions.ToMatchSettings(observing: false)` gives `new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, WithHumans)`. `WithHumans` is a new property of `LobbyOptions`, `HumanBattles { get; init; } = HumanBattles.HumanAgainstAi`, because the launch option below needs a way in. AI-only battles stay off in a match with a human, because nobody would answer them. Observed matches keep their settings. Change the tests and comments that expected `Off` for a human, in `LobbyOptionsTests` and `BattleLaunchOptionsTests`. **Only the client changes.** The defaults of `BattleSettings`, `MatchSettings` and the console's `--battles off` stay, because a console run has no player to answer an offer.
5. **Unattended runs.** `measure=` with `match=` presses Ready by itself and would stop at a list. Add the launch option `battles=on|off` to `BattleLaunchOptions`. It needs `match=`, and `off` gives `HumanBattles.Off`. With `measure=` battles are always off: `BattleLaunchOptions.Take` reads `measure` and sets it, and `battles=on` with `measure=` is a problem and is ignored. `battles=` is also a problem, with any value, together with `recording=`, together with `load=` (by name, so it works before and after the other branch merges; the text is "Bad option 'battles'. It cannot be used with load=, because a saved match keeps its own battle settings. It is ignored.", as `ai-only-battles` has there), without `match=`, and together with `observe=on` (nobody plays a seat then, and `ToMatchSettings(true)` keeps battles off). `CheckClashes` today names `ai-only-battles` in its texts and needs `observe=on`: give it the option's name and what the option needs, and check the clashes in this order: `recording`, `load`, no `match`, then the option's own rules. An unknown value gives "Bad option 'battles=x'. Use on or off. It is ignored." The option does not change the remembered setting.
6. **What the tick does.** Unticking only stops the list, and Ready then resolves every melee as Ignore does. Markers still show, and a battle can still be started from one. A match with `battles=off` has neither.

**Tests:** `LobbyOptionsTests`, `BattleLaunchOptionsTests` (one case for each clash above, `on`, `off`, `measure=` with `off` which is allowed and with `on` which is a problem, `measure=` with no `battles=` which gives `HumanBattles.Off` through `Applied`, an unknown value, and the same `ai-only-battles` cases that exist today, which must still pass with `load=` added to their clash list), the game menu tests and the preference tests. A new host test plays the same seed and orders for several turns with contested hexes, once answering each offer with Ignore and once with the seat's offers off. It requires that no offer comes in the second run, and equal units, control, credits and playbacks on each turn. Another case starts a battle with `StartBattleAsync` while the seat's offers are off.

**Checks:** the build, these tests and the load check.

## Phase 15: Documents

Remove every statement that the client has no battles for humans, and describe what was built.

| Document | What changes |
|---|---|
| `doc/devleopment-plan-godot-v2.md` | The G5.2 row and the lines that name its documents. Human against human endings, watching, the timer and the paused screen go to the multiplayer milestone, and replaying beats with P to the one that records matches |
| `doc/architecture-v1.md`, `doc/multiplayer-v1.md` | The default battle setting, the five host facts, and the automatic Ready |
| `doc/combat-rules-v4.md`, `doc/match-statistics.md`, `doc/ai-commander-prompts/tactical-prompt.md` | How a human enters and leaves a battle, and that the summary is counted on the client and not recorded |
| `doc/ux-specification.md`, `doc/README.md`, `README.md`, `AGENTS.md` | Status lines, routing rows and the new launch option |
| New: `doc/ux/tactical-battles-list.md`, `doc/ux/tactical-entry-markers.md` | The list and the markers, with the standard headings |
| `doc/ux/tactical-battle-controls.md` | Orders, Ready, the result, the summary and Exit for a human |
| `modes-and-transitions`, `order-lifecycle`, `input-map`, `resolution-playback` in `doc/ux/` | The order of events, the automatic Ready with its cases, and the keys |
| `selection-model`, `selection-panel`, `stack-callout`, `orders-tab`, `hex-tooltips`, `control-tooltips`, `chat-panel`, `charts-dialog`, `opponent-tab-commander`, `opponent-tab-tool-groups` | Their battle parts, and what is still missing |
| `game-menu`, `new-game-dialog`, `settings`, `notifications-and-feedback`, `reports-tab`, `console-command-bar`, `top-bar`, `map-surface`, `map-overlays` | The setting, reports, Ready and header |

Say where ` (battle)` and the beat's tag show: in `chat-panel.md` (Known Deviations loses its line about the marker), `reports-tab.md`, `doc/commander-messages.md` (its lines about battle messages) and the line of the milestone plan that promises the marker.

Search `doc/` for "battles off", "no battle screen", "human-seat battle" and "Observer only", and read each hit. List these differences with their reasons:

- The end summary, which the reference does not have.
- The Ready that waits for AI sides, and what cancels it.
- The turn plays on the world map before a player's battle opens, where the reference opens the battle at once.
- The result waits until the last beat has played.
- Markers are hidden while a turn plays, because the map then still shows the old board. The reference hides only those under dice chips.
- A message that the player writes during a battle goes out when the turn resolves and has no mark. The reference sends it with the beat.
- Replaying beats with P, which waits for the recorder.

**Checks:** `dotnet test AgentWars.Guardrails.Tests`.

## Risks

| Risk | What limits it |
|---|---|
| A player's match stops because nobody answers an offer | Every path answers: Fight, Ignore, Escape, the tick off, and launch options for unattended runs |
| The client's rebuilt battle differs from the host's, so it warns wrongly | The comparison tests of phases 3 and 4, and the host's refusal text shows as a toast |
| Panels listen to both maps, or keep a closed battle alive | One theater, attached once, and the list of released events in phase 10 |
| The automatic Ready commits a turn that the player did not want | The cases of phase 9, each with a test |
| Saved matches merge first or second and shared files conflict | Small edits, and the list of what to do when the branches meet |
| Moving code out of `PlayedMatch` or `BattleHost` changes ordinary play | The moves come first, change no behavior, and pass the load check before new code is added |
| The opening rule delays or loses a view in an ordinary turn | It runs only while a battle waits to open, and the tests of phase 12 cover ordinary turns |
| Contested hexes are rare in a short trial | The final stage can use the debug patches in the session's scratch folder, which are never committed |

## Notes for the Final Stage

- Try with the mouse, with a copy of the settings file put back afterwards: a Fight battle, a marker battle, each kind of order, a cargo edit, a refusal, a win, a loss, a header Exit, and with the tick off a Ready without a list and a battle from a marker. Pass `matches=` with a scratch folder.
- Check that Ready is pressed once after each battle, with scripted commanders and with a slow model server on this machine, and that a series of turns without a battle plays as before.
- Observe an AI-only battle between two sides that a model server on this machine leads, and check " (battle)" in the chat and the "B{n}" tag in Reports.
- Compare the list, the markers, the panel and the result dialog with the reference.
