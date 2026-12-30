# Execution Plan: Step Losses and Weather Attrition

This plan adds two rules to the Godot port, behind one match option:

1. **Step losses.** A unit takes more than one hit to destroy. Infantry and air take two, armor and naval take three, a missile still takes one. Units cost more, a damaged unit can be repaired in a city, and a battle reads and writes the damage.
2. **Weather attrition.** Infantry and armor that end a turn in weather they have no bonus for can lose a step. Weather never destroys a unit.

Both rules are new. The Electron reference has neither, so there is nothing to port and nothing to compare with. The core passed its parity gate on December 19, 2026, which is what allows a rule change now (`AGENTS.md`, The Reference Build).

**The one promise that every phase keeps:** with the option off, the game behaves exactly as it does today. No expected value in an existing test changes, no random number is drawn in a different order, and a match file saved before this work loads and plays on unchanged. If a phase cannot keep that promise, stop and ask.

An existing test may change in only these ways, and each phase's report lists every test it edited:

- **A changed signature.** When a phase gives a method a new required parameter (the prices phase does this on purpose), a test that calls the method passes the new argument with the option off, such as the settings of the test's own state. Nothing else in the test changes.
- **The format version.** The first phase raises the match file version from 9 to 10. A test that asserts the current version expects the new one, a test that uses 10 as a version this build does not know uses 11, and a test whose name states the old version may be renamed to state the new one. A test that builds an older file by dropping the columns added since then also drops `units.steps_lost`. The first phase lists these tests by name.
- **The default.** The phase that turns the option on by default may set the option off in the setup of a test that starts a match through one of those defaults, with a comment that the test covers play without step losses.

The option stays off by default until every rule is built. One late phase turns the default on for new matches.

## How To Work Through This Plan

Work one phase at a time, in order.

- Each phase ends at a state that builds with no warnings, passes its tests, and has its documents updated.
- **At the end of every phase, commit it to the feature branch and go on to the next phase without stopping.** One phase is one commit (or a few, when a phase is large), with a message that describes the work. A commit message never names a phase, a step or any other label from this plan (rule 12). Do not push. A later stage pushes the branch and opens the pull request.
- **Every commit stages the decisions log**, `.spec/2026-12-29-feature-step-losses-and-weather-attrition-decisions.md`, with the phase's work. The message ends with a `Decisions:` section that lists the rows added to the log since the last commit, or says `Decisions: none new.`, and then the trailer line `Co-Authored-By: Claude <model> <noreply@anthropic.com>`, naming the model that commits.
- Leave this plan and its media folder untracked. The pull request stage commits and archives them with the decisions log.
- **Log each judgment call.** When you make a call that clarifies this plan or changes its direction, append one row to the decisions log before you commit: the stage as your run names it, `Agent (<model>)`, the decision in one sentence and the reason in one sentence, with any `|` inside a cell written as `\|`. Append only, never edit an earlier row, and never add a `User` row. The log is committed, so a row never names a phase, a step or any other label from this plan.
- Each phase's report says what you changed, what you tested, every existing test you edited and why, and anything you decided.
- When something in the repository disagrees with this plan, the repository is right about what exists today and this plan is right about what the rule should be. If you cannot reconcile the two, stop and ask before you commit that phase.
- **To stop and ask**, leave the phase uncommitted and reply with a `QUESTIONS` heading and a numbered list, each with a short title, the context the owner needs, two to four options and your recommended option first. The phases already committed stay committed.
- Do not widen a phase. A problem you notice outside the phase goes in your report.
- Run only the targeted checks in **Checks In Every Phase**. The whole solution, the `TwoProcess` tests, the Godot load check, starting the client, played matches and measurements belong to the later stages listed in **Left For The Later Stages**.

| Phase | What It Delivers | Needs |
|---|---|---|
| 1 | The option and the stored step count, with no change in play | None |
| 2 | The option reaches a match from the console, a settings file and the lobby, and views carry each unit's damage | 1 |
| 3 | Prices: build costs, mercenary upkeep and raise capacity | 2 |
| 4 | Hits in ranged fire, return fire, melee and air strikes on units remove steps | 3 |
| 5 | Aircraft take steps from anti-air and counter-fire, and air drops follow | 4 |
| 6 | Repair in a city | 4 |
| 7 | Weather attrition | 6 |
| 8 | Battles start from, and write back, each unit's steps | 4 |
| 9 | Turn reports carry damage, repairs and weather losses | 5, 6, 7 |
| 10 | AI commanders: rules text, unit strength, odds and estimates | 9 |
| 11 | The client: the option, unit strength, the forecast and the reports | 9 |
| 12 | The client: cracked disks on the map pieces | 11 |
| 13 | The option is on by default for a new match | 12 |
| 14 | A document sweep | 13 |

## Decisions Already Made

Do not reopen these. A row marked **Owner** is the owner's decision. A row marked **Planner** is a call the planner made where the owner had not spoken; the owner has been told and may change it.

| Source | Decision |
|---|---|
| Owner | Build both features in this repository only. |
| Owner | Step losses are a match option. Attrition runs only when the option is on and the weather bonus is not off. |
| Owner | Hits to destroy: infantry 2, armor 3, naval 3, air 2, missile 1. |
| Owner | Repair is automatic, in a city, paid from that city's production before its build queue spends. |
| Owner | Attrition applies to infantry and armor in rain, snow and heat alike, at Default and High. The two levels differ only in the odds. |
| Owner | AI commanders are in scope. A per-unit service record is not. |
| Owner | Damaged units show cracks on their map pieces, in two levels, turned by a hash of the unit ID, and heavily cracked disks sit askew. |
| Owner | The option is fixed when a match is created. It is not in the rule changes a host can make during a match. |
| Owner | The option is on by default for a new match: on the new-game screen, in the lobby, from the console and for a dedicated host. A match file from before this work, which has no value for it, reads as off. |
| Planner | With the option on, every defender rolls anti-air and each hit costs the aircraft one step. Today the roll stops at the first hit. Without this, an undamaged aircraft could never be shot down. |
| Planner | Heavy cracks mean the next hit destroys the unit. Light cracks mean it can absorb one more. So infantry and air show only heavy cracks. |
| Planner | A unit that fought a battle this turn is treated like any other unit by repair and attrition. Nothing happens inside a battle's beats. |
| Planner | With the option on, a battle's survivors set each parent's steps, and that replaces the rule that removes a weakened parent after a voluntary exit. |
| Planner | Losses that are not hits stay total: an air unit whose airport is destroyed, cargo of a lost carrier, a failed ferry, an air unit on an invalid base, and a spent missile. |
| Planner | The match file format goes from 9 to 10. |

## The Rules To Build

This section is the specification. Every number here lives in one place in the code, named in the phase that adds it.

### Hits And Steps

- Each unit has a number of **hits** it can take. With the option off it is 1 for every type. With the option on it is infantry 2, armor 3, naval 3, air 2, missile 1.
- A unit stores **steps lost**, 0 for a whole unit. Hits left is hits minus steps lost. A hit raises steps lost by one. A unit with no hits left is destroyed exactly as today.
- A damaged unit moves, sees, carries and fights exactly as a whole unit. Attack and defense values do not change. A damaged ship or aircraft keeps all its cargo slots, and its cargo is unharmed until the carrier is destroyed.
- New units, opening units, raised mercenaries and Neutral's units start whole. A unit keeps its steps lost when it changes owner.

### Who Takes A Hit

Today a hit goes to the first unit in casualty order: lowest printed defense first, then infantry, armor, naval, air, with missiles last. That order still picks the **type**. Among the units of that type in the stack, the hit goes to the unit with the **most hits left**. Ties keep the order the stack is already in.

A fortification still absorbs a hit before any unit, as today.

### Aircraft

- An air strike on units that hits removes one step from its victim.
- With the option on, every defender that can fire rolls anti-air, in today's order, and each success removes one step from the aircraft. Rolling stops when the aircraft is destroyed. With the option off the roll stops at the first success, as today.
- Counter-fire from a city, airport or seaport removes one step.
- In an air drop, an aircraft that survives the anti-air lands its infantry whole. An aircraft that is destroyed loses its infantry, as today.

### Prices

With the option on, a unit's build cost on any map is its cost in that map's rules times a percent, rounded half up with integer math, `(cost * percent + 50) / 100`:

| Type | Percent | Global Map |
|---|---|---|
| Infantry | 150 | 20 to 30 |
| Armor | 200 | 40 to 80 |
| Naval | 150 | 100 to 150 |
| Air | 150 | 60 to 90 |
| Missile | 100 | 200 |

- Mercenary upkeep keeps its formula: the global build cost, doubled for an advanced birth hex, divided by four and rounded up. It now reads the adjusted global cost: infantry 8, armor 20, naval 38, air 23, and 15, 40, 75, 45 for an advanced birth hex. The raise fee and rehire fee keep their multiples of upkeep.
- Raise capacity is 3 times the hex's city cells with the option on, and 2 times with it off.
- A fortification item and a credits item keep costing the map's unadjusted infantry cost. Credits per item do not change.
- Build minimums, the advanced threshold and unit caps do not change.

### Repair

At the end of a turn, after control changes and before production, each damaged unit may regain **one** step when all of these hold:

- It is not carried by another unit.
- Its hex is controlled by its owner, is not a neutral border hex, has at least one intact city cell, and holds no unit of another owner.
- A naval unit's hex has a seaport. An air unit's hex has an airport.
- The hex can pay.

The price of one step is the unit's adjusted build cost on this map divided by its hits, rounded half up: `(2 * cost + hits) / (2 * hits)`. On the global map that is infantry 15, armor 27, naval 50, air 45.

A hex pays from this turn's production points, which are its stored points plus its intact city cells. Within a hex, units are repaired in order of most steps lost, then by unit ID as ordinal text, until the next price does not fit. What the hex spends on repairs is taken off the points its build queue can spend this turn. Neutral never repairs.

### Weather Attrition

Attrition runs at the end of a turn, after control changes and before repair, when the option is on and the weather bonus is Default or High. It uses the weather of the turn being resolved.

A unit rolls when all of these hold:

- It is infantry or armor, and its owner is a seat. Neutral never rolls.
- It is not carried by another unit.
- It has more than one hit left.
- The weather in its hex is rain, snow or heat, and the unit has no birth tag for that weather.
- It is not sheltered. A unit is sheltered when its owner controls the hex and the hex has at least as many intact city cells as the map's naval build minimum (`MapRules.NavalMinUrbanCells`, 10 on the global map).

The roll is one d20. The unit loses one step when the face is at or below the threshold:

| Weather Bonus | Global Map (A Turn Is A Month) | Regional Map (A Turn Is A Week) |
|---|---|---|
| Default | 10 | 2 |
| High | 20 | 5 |

Units roll in order of unit ID as ordinal text. Attrition draws from its own random sequence, so it never moves a combat die.

A host can change the weather bonus during a match. Attrition reads the level in force when the turn resolves.

### Battles

With the option on, a parent unit enters a battle with sub-units for the hits it has left:

| Type | 3 Hits Left | 2 Hits Left | 1 Hit Left |
|---|---|---|---|
| Infantry | n/a | 8 | 4 |
| Armor | 4 | 3 | 2 |
| Naval | 4 | 3 | 2 |
| Air | n/a | 3 | 2 |
| Missile | n/a | n/a | 1 |

When the battle ends, a parent with no survivors is destroyed as today. A parent whose survivors equal the sub-units it placed keeps its steps. Any other parent gets the largest hits left, no more than it entered with, whose row in the table above it still exceeds one level down: hits left `r` is kept when the sub-units not lost are more than the count for `r - 1`, where the count for zero is zero, and a parent with any survivor keeps at least one hit. The sub-units not lost are the count for the hits it entered with, less those it placed and lost. A sub-unit that found no room on the battle map was never lost, so it counts as not lost. A parent that placed its whole count compares its survivors.

With the option off, battles are exactly as today.

## Before You Start

### Read These First

1. `AGENTS.md` and every rule in `.cursor/rules/`. The ones that bite here:
   - **01, 04:** every new type and member gets the Purpose, When to use, Expected outcome and Exceptions comment that the code around it has.
   - **03:** test happy paths and essential failures. Never change a recorded or golden value.
   - **06:** one copy of each rule. Hits per type, price percents, thresholds and sub-unit counts each live in one place, and prompts, tooltips and documents read them from there.
   - **09:** a file should stay at or under 600 lines and must not pass 1000. `AgentWars.Core/Production/ProductionPass.cs` is at 541, `AgentWars.Host/Runner/RunnerOptions.cs` at 526, `AgentWars.Godot/Chrome/GameOptionsPopover.cs` at 485 and `AgentWars.Godot/Terrain/UnitLayer.cs` at 478. Count before you edit, and move code out before a file passes 600.
   - **10:** at most 6 parameters. `LobbyGameSetup` already has 9 positional parameters, so a new value there is an `init` property.
   - **11:** no commits or pushes unless the user asks. In this build sequence the user has asked for one commit per phase on the feature branch, as **How To Work Through This Plan** says, and for no push until the last stage. **12:** no phase numbers or other labels from this plan in code, comments, documents, tests or commit messages.
   - **13, 14** and `doc/naming-conventions.md`, **16** for Markdown, **17** for Godot C#. The naming check in `AgentWars.Guardrails.Tests` fails any name with a number after `Step` or `Phase`. "Step" is this feature's own word, so names such as `StepLosses` and `StepsLost` are fine, and a name such as `Step2` is not.
2. `doc/architecture-v1.md`. Core, Host and Presentation never reference Godot. Only the host changes state and rolls dice. The Godot project holds no rules.
3. `doc/combat-rules-v4.md` sections 2, 2.1, 4.1, 4.2, 4.6, 4.9, 8, 9.4, 10 and 12, and `doc/save-files.md`.
4. `doc/ux-specification.md`, The Interface Matches the Reference. These features are not in the reference, so each element document you touch states the new behavior as a requirement and lists it under Known Deviations with the reason "a rule the reference does not have".

### Checks In Every Phase

Run from the repository root, in PowerShell, starting with the first line:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Guardrails.Tests
```

Then run the test project of each project the phase changes, which is what `AGENTS.md` calls the targeted checks:

- `dotnet test AgentWars.Core.Tests` when the phase touches `AgentWars.Core`.
- `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"` when it touches `AgentWars.Host`.
- `dotnet test AgentWars.Presentation.Tests` when it touches `AgentWars.Presentation`.
- When it touches `AgentWars.Godot`, run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` after the build, so that every new `.cs` file gets its `.cs.uid`. Do not run `python tools/check_scene.py` or start the client in a phase.

Do not run the whole solution, the `TwoProcess` tests or a played match in a phase. Compare any failure with `.spec/known-test-failures.md` before you treat it as yours.

Each phase's report then ends with the same three statements:

1. Every test that existed before the phase passes, unchanged or edited only as the promise above allows, with each edited test named.
2. The documents you updated, or that you checked and none needed a change.
3. The commit that holds the phase.

### What The Planner Found

These are the places the work touches, read on December 29, 2026. Line counts and names can drift, so confirm each before you rely on it.

#### State, Settings And Storage

- `AgentWars.Core/State/MatchUnit.cs`: an immutable record. `FormedTurn`, `IsMercenary` and `Carrier` are `init` properties with defaults. Code that moves or re-owns a unit uses `with`, which keeps any new property.
- `AgentWars.Core/State/MatchSettings.cs`: the options of a match. `SightCues` is the model for a Boolean option with a default.
- `AgentWars.Core/Storage/Tables/UnitsTable.cs`: the `units` table, its `CREATE TABLE`, its insert of 15 columns and its read.
- `AgentWars.Core/Storage/Tables/MatchSettingsConfig.cs` and `SightCueConfig.cs`: how an option is written to and read from `game_config`. `AgentWars.Core/Storage/ConfigGroups.cs` lists the groups.
- `AgentWars.Core/Storage/MatchFileSettings.cs`: `FormatVersion` is 9 and `OldestUpgradable` is 8. `MatchFileUpgrade.Apply` upgrades only a file whose version equals `OldestUpgradable`, in one transaction.
- `AgentWars.Core/Storage/Records/StateFrames.cs`: the history of a match keeps a frame of every state table at each step, as JSON that names its columns. `Fill` refuses a frame that lacks a column unless `AddedColumns` lists it for that table, as it lists `stand_in` for `seats`. Every frame written before this work lacks `steps_lost`, so playback of an older match needs that entry. `AgentWars.Core.Tests/Storage/StateFrameColumnsTests.cs` tests it for `stand_in`.
- `AgentWars.Core/Storage/BattleJson.cs` stores an open battle. Its parents stay in `state.Units`, so their steps are stored in the `units` table. Only a parent destroyed in the battle is copied into the battle's JSON (`StoredDestroyedParent`), and a destroyed parent needs no steps.
- `AgentWars.Core/Views/MatchView.cs`: `OwnUnit` and `SeenUnit` are what a client knows of a unit. `MatchViewProjection.cs` builds them. `ViewJson.cs` writes them.
- `AgentWars.Presentation/Orders/PlanningState.cs`: `From(map, view)` rebuilds a `MatchState` from the seat's view with `new MatchUnit(...)` for its own and its seen units, so the client can run Core rules on what it sees. It copies `FormedTurn`, `IsMercenary` and `Carrier` by hand, so a new unit property has to be copied there too.

#### How An Option Reaches A Match

Follow `FogOfWar` and `SightCues`:

- `AgentWars.Host/Runner/RunnerOptions.cs` (`--sight-cues`, parsed with `SwitchOption.Parse`), `LoadOptions.cs` (options a load refuses), `DedicatedSettings.cs`, `MatchOpening.cs`.
- The console's options reach the match in `MatchRunner.CreateSession`, which adopts `Settings with { ..., SightCues = options.SightCues }` after `HostedMatch` makes the opening state from `MatchOpening.DefaultSettings`.
- A dedicated host's file is read by `DedicatedSettings`, whose `ConsoleNames` list (with `--sight-cues` in it) also makes a load refuse each name. `DedicatedOptions.cs` copies the settings into the run's options, and `DedicatedLobby.cs` builds the lobby's match settings as `MatchOpening.DefaultSettings with { ..., SightCues = settings.SightCues, ... }`.
- `MatchOpening.DefaultSettings` is the baseline that `HostedMatch`, `OpeningStates`, `LocalMatch` (for a request without settings) and about 25 tests start from. The client's solo start (`AgentWars.Godot/Play/SoloStart.cs`) passes `LobbyOptions.ToMatchSettings`, so it never reaches that baseline.
- `AgentWars.Host/Protocol/LobbyGameSetup.cs`: `Of`, `IsOffered` and `Apply`.
- `AgentWars.Presentation/Lobby/LobbyOptions.cs`, `HostLobbySetup.cs`, and `AgentWars.Presentation/Settings/MatchTabModel.cs`.
- `AgentWars.Godot/Chrome/GameOptionsPopover.cs` and `AgentWars.Godot/Net/LobbySetupMap.cs`.
- A host changes rules during a match through `AgentWars.Core/Outcomes/RuleOptionChange.cs` and `AgentWars.Host/Sessions/RuleRequests.cs`. The new option stays out of that path.

#### Prices

- `AgentWars.Core/Production/BuildRules.cs`: `UnitCost(MapRules, UnitType)` and `ItemCost(MapRules, QueueItem)`. A fortification and a credits item cost `rules.InfantryCost`, read directly, which is already the unadjusted price.
- `AgentWars.Core/Mercenaries/MercenaryPrices.cs`: `ReferenceCost`, `Upkeep(type, advanced)` and `RaiseCapacity`, with the private constants `UpkeepDivisor`, `RehireMultiplier` and `CapacityMultiplier`.
- About 40 callers across Core and Presentation, among them `ProductionPass`, `HireRules`, `HireFees`, `Payroll`, `HireOrders`, `HireFilling`, `Briefings/Mercenaries`, `Briefings/Production/ProductionPriorities.cs`, `CommanderTools/MercenaryTools.cs`, `Prompts/GameRuleText.cs`, `Prompts/MercenaryRuleText.cs`, and in Presentation `Build/`, `Board/ProductionLabels.cs`, `Lobby/ForcesSection.cs`, `Panels/SideTotals.cs`, `Panels/SideUnitCounts.cs` and `Tooltips/UnitBonusTips.cs`.

#### Combat

- `AgentWars.Core/Combat/CombatLosses.cs`: the one place that removes a unit and records a `UnitLoss`.
- `AgentWars.Core/Combat/FortificationCombat.cs`: `TakeHits` walks an ordered victim list and returns the units to remove, and removes none itself. `AbsorbHit` lets a fortification take the hit, and draws a number only when the hex has a fortified cell. `FortificationCombatTests.OneAbsorbedHitStillRemovesBothVictims` calls `TakeHits` with units that are not in the ledger's state.
- `AgentWars.Core/Combat/RangedFire.cs`: `Fight` calls `TakeHits` for the defenders, then gives each return-fire hit to `NextReturnVictim`. `CasualtyComparer` is the type order.
- `AgentWars.Core/Combat/Melee.cs`: `Duel` calls `TakeHits` for each side. `Free` (three or more sides) picks `remaining[chosen][0]` for each hit and removes the units afterward.
- `AgentWars.Core/Combat/AirStrikes.cs`: `AgainstUnits` removes one victim on a hit, then the striker when `AntiAirFire.Roll` returns a shooter. `AgainstInfrastructure` rolls counter-fire and removes the striker.
- `AgentWars.Core/Combat/AntiAirFire.cs`: `Roll` returns the first defender whose roll succeeds and stops there.
- `AgentWars.Core/Combat/AirDrops.cs`: `Drop` removes the carrier and its infantry when `AntiAirFire.Roll` returns a shooter, and otherwise lands the infantry. It lands them with `ledger.State = state with { ... }`, where `state` is the snapshot taken **before** the anti-air roll, so any change the roll made to `ledger.State` would be thrown away there.
- These lists hold **snapshots** of `MatchUnit` taken before the fight. Once a hit can change a unit without removing it, a snapshot's steps lost can be out of date. Always read the unit's current steps from `ledger.State`, and find a unit there by its ID. `MatchUnit` is a record, so a snapshot no longer equals the damaged unit, and a lookup by record equality would miss it. The code read on December 29, 2026 already finds units by ID everywhere; keep it that way.
- `AgentWars.Core/Combat/CombatLedger.cs` holds the turn's lists (`Losses`, `Flights`, `Drops` and so on) that reports and playback read.

#### The End Of A Turn

`AgentWars.Core/Turns/StrategicTurn.cs`, `Complete`: control resolution, `InvalidAirBase.Remove`, `ProductionPass.Run`, `Payroll.Run`, `HireFilling.Fill`, `TurnLifecycle.FinishTurn`, then the reports. `resolving.TurnNumber` is the turn being resolved.

`AgentWars.Core/Production/ProductionPass.cs`, `ProcessHex`: a hex with no queue and no keep-building choice returns early and earns nothing. Otherwise `points = StoredPoints + UrbanCells`, or just `StoredPoints` on a neutral border hex. `UrbanCells` comes from `state.Infrastructure`, which counts the intact city cells after rubble, and that is what "intact city cells" means throughout this plan. `ProductionPass.Run(map, state, random)` has three callers in `AgentWars.Core.Tests` (`ControlAndProductionTests`, `ProductionPassParityTests`, `RecordedProductionTests`).

#### Weather

`AgentWars.Core/Bonuses/WeatherRules.cs`: `StateAt(map, cell, turn, startMonth)` and `TagsFor(map, birthCell)`. `BonusLevel` is `Off`, `Low` (shown as Default) and `High`. `GameCalendar.DateFor` tells the global map from a regional one with `MapCatalog.GlobalId`.

Random numbers come from `IRandomSources.Open(new RandomSequence(purpose, seed))`. `AgentWars.Core/Production/FortificationPlacement.cs` shows a sequence with its own purpose and a seed from `StableHash.Of`, made from `state.Seed`, the turn and the hex. A combat die face is `(int)Math.Floor(value * CombatValues.DieSides) + 1` (`CombatDice.cs`). In tests, `AgentWars.Core.Tests/Support/ScriptedRandomSource.cs` hands out fixed values and counts its draws, and `RememberingRandomSources.cs` records every sequence opened, by purpose.

#### Battles

- `AgentWars.Core/Battles/BattleRanges.cs`: `SubUnitCount(type)` and `SubUnitCountForOwner(units, owner)`. The only caller of the second outside the tests is `Battles/Offers/BattleOffers.cs`, which sizes the sides of an AI-only battle offer. `BattleRangesTests` calls it three times.
- `AgentWars.Core/Battles/Start/BattleStart.cs`: places `SubUnitCount(parent.Id.Type)` sub-units for each parent and stores how many it placed in `Battle.InitialPlaced`.
- `AgentWars.Core/Battles/BattleEnd.cs`: `Close` ends a battle, and its one caller is `BattleSession.cs`. `EliminateWeakened` removes a parent whose survivors times two are fewer than it placed, in two of the three end modes. It falls back to `SubUnitCount(type)` when `InitialPlaced` has no count for a parent, which is the case for a battle stored before `InitialPlaced` existed.

#### AI Commanders

- `AgentWars.Core/Prompts/RuleTextGates.cs` carries `MapRules` and `MatchBonuses` to the rule texts. `GameRuleText.cs` writes costs (`ProductionCostLine`) and the casualty rule (`CasualtySort`). `EnvironmentRuleText.Weather` writes the weather rule. `MercenaryRuleText.cs` writes upkeep.
- `AgentWars.Core/Briefings/Units/UnitStatusTable.cs` builds the Unit Status table, with optional Bonus and Weather columns.
- `AgentWars.Core/CommanderTools/BestOptionsOdds.cs`: `RangedTargetOdds` has `KillPercent` (every defender falls), `LossPercent` (an attacker is lost) and `HurtPercent` (at least one hit). `EngagementOdds.cs`, `EstimateSides.cs`, `EstimateField.cs`, `EstimateCombatTool.cs`, `AssessUnitTool.cs` and `AssessHexTool.cs` are the estimates. All of them assume one hit removes a unit.
- `doc/ai-commander-prompts/` documents the prompts.

#### The Client

- `AgentWars.Presentation/Board/BoardUnit.cs`, `UnitPile.cs`, `PieceLook.cs` and `PieceLooks.cs` describe a map piece. `PieceLook` is a `record struct`, and `UnitPiece.Set` skips work when the new look equals the old one, so everything in a look must compare by value.
- `AgentWars.Presentation/Surface/PieceGeometry.cs` and `PieceMesh.cs` hold every piece dimension and mesh. `AgentWars.Godot/Terrain/UnitPiece.cs`, `UnitPieceKit.cs` and `UnitLayer.cs` draw them. A stack is one mesh from `kit.Layers(count)`, with one layer per unit up to `PieceGeometry.MaxLayers`.
- `AgentWars.Presentation/Panels/StackCalloutModel.cs` builds the stack callout's rows. `AgentWars.Presentation/Tooltips/UnitBonusTips.cs` builds the unit tip. `AgentWars.Presentation/Tooltips/HexTooltipTerrain.cs`, `Weather`, builds the hex tooltip's weather line. `OrderEffectsTip.cs` shows the Kill, Hurt and Loss odds of a ranged target.

## Phase 1: The Option And The Stored Step Count

**Goal:** the state can hold the option and each unit's steps lost, and a match file keeps both. Nothing reads them yet.

### Phase 1 Steps

1. Add `public bool StepLosses { get; init; }` to `MatchSettings`, default `false`, with the orienting comment.
2. Add `public int StepsLost { get; init; }` to `MatchUnit`, default `0`.
3. Add a folder `AgentWars.Core/Strength/` with a public static class `UnitStrength`:
   - `MaxHits(MatchSettings settings, UnitType type)`: 1 for every type when `StepLosses` is false, otherwise 2, 3, 3, 2, 1 for infantry, armor, naval, air, missile.
   - `HitsLeft(MatchSettings settings, MatchUnit unit)`: `MaxHits` minus `StepsLost`, never below 1 for a unit that exists.
   - `IsDamaged(MatchUnit unit)`: `StepsLost > 0`.

   This class is the only place the hit counts appear.
4. Store the option. Add the key `step_losses_enabled` beside `fog_of_war_enabled` in `MatchSettingsConfig`. A file without the key reads as off, the way `SightCueConfig` treats a missing `sight_cues`.
5. Store the steps. Add `steps_lost INTEGER NOT NULL DEFAULT 0 CHECK (steps_lost >= 0)` to the `units` table, to its insert and to its read. Declare it as the **last** column, after `is_mercenary` and before the table constraints, with the check on the column itself. The upgrade appends the column, `MatchFileUpgradeTests.AnUpgradedFileAndANewFileHaveTheSameColumns` compares column order, and a test cannot drop a column that a table constraint names.
6. Raise `MatchFileSettings.FormatVersion` to 10 and keep `OldestUpgradable` at 8. Change `MatchFileUpgrade.Apply` so a file of version 8 or 9 is upgraded in one transaction: the existing version 9 statements when the file is at 8, then `ALTER TABLE units ADD COLUMN steps_lost INTEGER NOT NULL DEFAULT 0 CHECK (steps_lost >= 0)`, then the version. A file of version 10 is left alone, and every other version is refused as today.
7. Add `["units"] = ["steps_lost"]` to `StateFrames.AddedColumns`, so a frame written before this work restores with every unit at 0 steps lost. Update the comment's Expected outcome line to name both columns.
8. Search the tests and `MatchFileChecks.cs` for a hard-coded `9` or `10`, a list of the `units` columns, or a list of the columns added since version 8, and bring each in line as the promise at the top allows. Write a version as `MatchFileSettings.FormatVersion` only if the test file already reads constants that way. On December 29, 2026 these were:
   - `FormatEightPlanKeysTests`: `BothKeysOfAnOpenBattleSurviveTheUpgrade` asserts `9L` and now expects `10L`. Its helper makes a version 8 file by dropping the columns in `NewColumns` from a fresh file, so add `units.steps_lost` to that list, or the upgrade's new `ALTER TABLE` meets a column that is already there and fails.
   - `MatchFileUpgradeTests`: `OpeningForWritingMakesTheFileVersionNine` (and its name), `AFileInTheMatchesFolderIsUpgradedInPlaceWithNoCopy` and `TheCopyOfASampleFromOutsideIsUpgraded` assert `9L` and now expect `10L`. `VersionTenIsRefusedForWriting` and `VersionTenIsRefusedByTheInspector` use 10 as an unknown version, so they now use 11, and their names say eleven.
   - `DiplomacyConfigTests` asserts `version 9` in a refusal and `MatchFileSettings.FormatVersion` equal to 9, and now expects 10 in both.
   - `FormatEightSample` is a fixed version 8 script and needs no change.
9. `StoredStateCoverageTests` fails until both new members vary across its sample states. Add a sample with the option on and a damaged unit. Do not add either member to its list of members that cannot vary.
10. `MatchFileUpgrade.Apply` logs `OldestUpgradable` as the version it upgrades. Log the file's own version, 8 or 9.

### Phase 1 Tests

- `UnitStrength`: hits per type with the option on and off, and hits left for a damaged unit.
- A state with the option on and a unit with `StepsLost = 2` survives a save and a load (extend `StoredStateRoundTripTests` and `StoredStateCoverageTests` the way they cover `IsMercenary`).
- A file of version 9 upgrades to 10 with every unit at 0 steps lost and the option off. A file of version 8 still upgrades, with the version 9 columns and `steps_lost`. A failure in the new statement leaves a version 9 file at version 9 with no `steps_lost` column. Extend `MatchFileUpgradeTests`. Make the version 9 sample from a fresh file by dropping `units.steps_lost` and setting `user_version` to 9, the way `FormatEightPlanKeysTests` makes its version 8 file.
- A frame without the `steps_lost` column restores with every unit at 0, and a frame with it restores the value. Extend `StateFrameColumnsTests` the way it covers `stand_in`.

### Phase 1 Documents

`doc/save-files.md`: the format version, what the upgrade from 9 adds, and that an upgraded file no longer opens in an earlier build.

**Commit the phase.**

## Phase 2: The Option Reaches A Match

**Goal:** a match can be created with the option on, and every view shows each unit's steps lost. Play is still unchanged, because no rule reads them.

### Phase 2 Steps

1. Console: add `--step-losses on|off`, default `off` for now, for `local` and `host`, parsed like `--sight-cues`. Add it to the usage text, to the options a load refuses in `LoadOptions.cs`, and refuse it with `join`. Carry it into the match where `MatchRunner.CreateSession` adopts the console's settings, beside `SightCues`.
2. Dedicated host: add `step-losses` to `DedicatedSettings` beside `sight-cues`, default off for now, with `--step-losses` in its `ConsoleNames` so a load refuses it, copy it in `DedicatedOptions`, and set it in the settings that `DedicatedLobby` builds. Add it to `doc/samples/dedicated-host.json` only if that sample lists every option.
3. Lobby: add `public bool StepLosses { get; init; }` to `LobbyGameSetup`, set it in `Of` and apply it in `Apply`. A saved match's lobby shows the match's own options, which cannot change, so confirm the option follows that rule too.
4. Leave `RuleOptionChange` and `RuleRequests` alone. Add a test that a rule change during a match keeps the option as it was.
5. Views: add `public int StepsLost { get; init; }` to `OwnUnit` and to `SeenUnit`, and fill both in `MatchViewProjection`. A unit a seat only remembers (`UnitIntel`) carries no damage. Confirm `ViewJson` writes and reads the new properties, and that a view from before this change still reads, with 0.
6. `PlanningState.From`: copy `StepsLost` from `OwnUnit` and from `SeenUnit` into the `MatchUnit` it builds, so the client's rules see the same damage as the view. The client's forecasts in the later phases rely on this.
7. Check whether a joiner and a host compare program versions when a client signs in. A joiner on a build from before this work would not know the new view members. If nothing compares versions, change nothing, and say so in your report and in `doc/multiplayer-v1.md`: everyone in a match needs the same build.
8. Check the facts that `AgentWars.Host/Recording/` writes into a match file's history for any unit shape of their own. The state frames are copies of the tables, which the first phase already covers in `StateFrames.AddedColumns`. If a fact has its own unit shape, add steps lost there with a default of 0, without changing `record_version` unless an old recording would stop loading.

### Phase 2 Tests

- `--step-losses on` creates a match whose settings have the option on. A bad value exits with 2 and the usage line. `--load` with the option is refused.
- A dedicated settings file with `"step-losses": "on"` gives a lobby whose match settings have the option on, and the same file with `--load` is refused.
- `LobbyGameSetup` round trip with the option on.
- A view of a state with a damaged own unit and a damaged visible enemy unit carries both numbers, and `PlanningState.From` of that view gives both units their steps lost.

### Phase 2 Documents

`AGENTS.md`, Playing a Match, the options list. `doc/multiplayer-v1.md` where it lists lobby and dedicated options. `doc/dedicated-host.md` if it lists the settings keys.

**Commit the phase.**

## Phase 3: Prices

**Goal:** with the option on, units cost more, mercenaries cost more to keep, and a hex can raise as much as before.

### Phase 3 Steps

1. In `AgentWars.Core/Strength/`, add a public static class `StrengthPrices`:
   - `CostPercent(UnitType type)`: 150, 200, 150, 150, 100.
   - `Adjusted(MatchSettings settings, UnitType type, int cost)`: `cost` when the option is off, otherwise `(cost * CostPercent(type) + 50) / 100`.
   - `RaiseCapacityMultiplier(MatchSettings settings)`: 3 when on, 2 when off.
2. Change `BuildRules.UnitCost` to `UnitCost(MapRules rules, MatchSettings settings, UnitType type)` and `BuildRules.ItemCost` to `ItemCost(MapRules rules, MatchSettings settings, QueueItem item)`. **Give the new parameter no default and keep no old overload.** The compiler then lists every caller, and each one must pass the settings of its match. A fortification or credits item still returns `rules.InfantryCost`.
3. Do the same for `MercenaryPrices`: `ReferenceCost(MatchSettings, UnitType)`, `Upkeep(MatchSettings, UnitType, bool advanced)` and `RaiseCapacity(MatchSettings, int urbanCells, bool neutralBorder)`, again with no defaults. Remove the private `CapacityMultiplier` constant in favor of `StrengthPrices.RaiseCapacityMultiplier`.
4. Fix every caller the compiler reports, tests included. A test call site passes the settings of the test's own state, or a settings value with the option off, and nothing else in the test changes (there are about 24 such calls in 10 test files, in `AgentWars.Core.Tests/Mercenaries/`, `AgentWars.Core.Tests/Production/` and `AgentWars.Presentation.Tests`). Each production caller has a match's settings within reach: `state.Settings` in Core, `view.Settings` in Presentation, and `RuleTextGates` in the prompts, which needs a new `public MatchSettings Settings { get; init; }` or the narrower `public bool StepLosses { get; init; }` set where the gates are built. `Lobby/ForcesSection.cs` shows costs before a match exists, so pass it the lobby's draft settings.
5. Do not touch the places that read `rules.InfantryCost` directly for a fortification or credits item (`FortificationRuleText`, `MercenaryRuleText.CreditsItemCost`, `TreasuryForecast`). They are correct as they are. Add a short comment at each saying that the item keeps the unadjusted infantry price on purpose.

### Phase 3 Tests

- `StrengthPrices.Adjusted` for every type on the global map, and for an odd regional cost such as 17 (26) and 11 (17).
- With the option on, a hex builds one infantry for 30 points on the global map, and a fortification and a credits item still cost 20.
- Mercenary upkeep with the option on: 8, 20, 38, 23, and for an advanced birth hex 15, 40, 75, 45, because the cost is doubled before the quarter is rounded up, as `MercenaryPrices.Upkeep` does today.
- Raise capacity with the option on: a hex of 10 city cells can raise one infantry and not one armor.
- Every existing price test passes unchanged with the option off.

### Phase 3 Documents

`doc/combat-rules-v4.md` sections 2 and 2.1: the price table, the rounding, upkeep, raise capacity, and the two items that keep the old price. Name `StrengthPrices` as the source.

**Commit the phase.**

## Phase 4: Hits Remove Steps

**Goal:** in ranged fire, return fire, melee and an air strike's hit on units, a hit removes a step, and the unit is destroyed only when it has no hits left.

### Phase 4 Steps

1. Add `AgentWars.Core/Combat/UnitDamage.cs`: a public record `UnitDamage(UnitId Unit, Owner Owner, HexCell Cell, LossCause Cause, Owner? By)` for a hit that did not destroy its unit. Add `public List<UnitDamage> Damage { get; } = [];` to `CombatLedger`.
2. Add an internal static class `AgentWars.Core/Combat/CombatHits.cs` with two members. It is the only code that applies a combat hit to a unit.
   - `NextVictim(CombatLedger ledger, IReadOnlyList<MatchUnit> candidates)`: return the candidate that is first in `CombatValues.CompareCasualtyOrder` by type, and among those of that type the one with the most hits left, keeping the order of `candidates` for a tie. Read each candidate's hits left with `UnitStrength.HitsLeft(ledger.State.Settings, ...)` from its current record in `ledger.State.Units`, or from the candidate itself when the state does not hold it. Return null for an empty list. The callers pass only units that this fight has not destroyed yet, as each of them tracks today (`removed` in `RangedFire`, `remaining` in `Melee.Free`, the shrinking list in `TakeHits`), so `NextVictim` does not filter on presence in the state.
   - `Apply(CombatLedger ledger, MatchUnit victim, HitSource source)`: read the unit's current record from `ledger.State`, by its ID, or use `victim` itself when the state does not hold it, the same fallback as `NextVictim`. If it has more than one hit left, replace it in `ledger.State.Units` with a copy whose `StepsLost` is one higher, keeping its place in the list, add a `UnitDamage`, and return false. Otherwise call `CombatLosses.RemoveKeepingCargo` with the arguments the caller passes today and return true.
   - `HitSource` is a small record holding the cell to record, the `LossCause`, the responsible owner and the killers, so `Apply` stays within the parameter limit.
3. Change `FortificationCombat.TakeHits` to `TakeHits(CombatLedger ledger, IReadOnlyList<MatchUnit> victims, int hits, HitSource source)`. Keep a working list of the victims not yet destroyed and, for each hit: pick `CombatHits.NextVictim` from it, stop when it is null, let `AbsorbHit` take the hit if it can, otherwise call `CombatHits.Apply` and drop the unit from the working list when it was destroyed. It returns the units that were destroyed, in order. Then remove the callers' own removal loops in `Melee.Duel` and `RangedFire.Fight`, because `Apply` has already removed and recorded those units. Keep `RangedFire`'s `removed` set up to date from the returned list. With the option off this draws and records exactly what the old loop plus the callers' loops did: the only draws are `AbsorbHit`'s, and the losses are recorded in the same order.
   - `FortificationCombatTests.OneAbsorbedHitStillRemovesBothVictims` calls `TakeHits` with units that are not in the ledger's state. It gets a `HitSource` argument and nothing else changes, and it must still pass, which the fallback in `NextVictim` and the working list make sure of.
4. `RangedFire.Fight`, return fire: for each return hit, pick the stack as `NextReturnVictim` does today, then the unit with `CombatHits.NextVictim` among that stack's units that are not in `removed` (in place of today's `.OrderBy(unit => unit, CasualtyComparer).First()`), then `AbsorbHit`, then `CombatHits.Apply`, and add the unit to `removed` only when it was destroyed.
5. `Melee.Free`: for each hit, pick the side as today, pick the unit with `CombatHits.NextVictim` among that side's units, let `AbsorbHit` take it if it can, otherwise call `CombatHits.Apply` at once, and drop the unit from `remaining[chosen]` only when it was destroyed. The weights that choose a side stay the count of units left.
6. `AirStrikes.AgainstUnits`: on a hit, pick with `CombatHits.NextVictim` among `victims`, then `AbsorbHit`, then `CombatHits.Apply`. Leave the anti-air half for the next phase.
7. Leave every other loss as it is: `LossCause.AirBaseLost`, `Missile`, `CarrierLost`, `DropLost`, `FerryFailed`, and `InvalidAirBase`.

### Why The Order Of Work Is Safe

With the option off, every unit has one hit left, so `NextVictim` returns the first candidate in today's order and `Apply` always removes. The dice, the fortification draws and the order of `ledger.Losses` must come out identical. The existing combat tests, the replayed-turn tests and the recorded combat extracts in `reference/recordings/combat/` prove it. If one of them fails, the change is wrong: fix the change, never the expected value.

### Phase 4 Tests

Add to `AgentWars.Core.Tests/Combat/`, with the option on:

- Two infantry take two hits: both are damaged and neither is destroyed. A third hit destroys one.
- A stack of infantry and armor takes hits on the infantry first, until none is left.
- One armor takes three hits across a ranged attack: damaged, damaged, destroyed, with two `UnitDamage` rows and one `UnitLoss`.
- A fortification absorbs a hit before a damaged unit takes one.
- A damaged ship keeps its cargo. A ship destroyed on its last hit loses its cargo as today.
- A three-sided melee damages and destroys by the same rule.
- An air strike that hits a whole armor unit damages it.

### Phase 4 Documents

`doc/combat-rules-v4.md`: section 4.9 (who takes a hit, what a hit does), 4.1, 4.2 and 4.6 where they say a hit removes a unit, 4.10 Elimination, 9.4, and section 10, where "Unit hit points" is listed as a later extension. Add the option to Differences From the Reference.

**Commit the phase.**

## Phase 5: Aircraft

**Goal:** aircraft take steps from anti-air and counter-fire, and an air drop succeeds when its aircraft survives.

### Phase 5 Steps

1. Change `AntiAirFire.Roll` to `Roll(CombatLedger ledger, HexCell target, IEnumerable<MatchUnit> defenders, MatchUnit aircraft)`. It still returns the shooter whose hit destroys the aircraft, or null, and **it never removes the aircraft itself**, because each caller removes a shot-down aircraft in its own way. Every defender with a weapon range of 1 or more rolls in today's order. On a success, read the aircraft's current record from `ledger.State`: when it has more than one hit left, call `CombatHits.Apply` with `LossCause.AntiAir` and that shooter's owner (which only damages it) and go on to the next defender; otherwise return that shooter. With the option off the aircraft always has one hit left, so the first success returns as today, with the same dice.
2. `AirStrikes.AgainstUnits`: pass the striker. A returned shooter removes the striker as today. The strike's own hit is still resolved first, as today.
3. `AirStrikes.AgainstInfrastructure`: a successful counter-fire roll on a striker that still exists calls `CombatHits.Apply` on the striker with `LossCause.AntiAir` and no responsible owner, in place of `CombatLosses.RemoveKeepingCargo`.
4. `AirDrops.Drop`: pass the carrier. When a shooter is returned, do exactly what the method does today for a shot-down drop. When none is returned, the carrier survives, damaged or not, and the infantry lands as today, **but build the new state from `ledger.State`, not from the `state` snapshot taken before the roll**, or the carrier's new damage is lost. With the option off the two are the same state, so nothing changes.
5. `FlightRecord.Returns` already reads whether the unit still exists. Confirm it is true for a damaged aircraft.

### Phase 5 Tests

With the option on:

- A whole aircraft strikes a hex with two armor units that both roll a success: the aircraft is destroyed. With one success it is damaged and returns.
- A damaged aircraft hit once by anti-air is destroyed.
- City counter-fire damages a whole aircraft and destroys a damaged one.
- A drop onto one armor unit that hits: the aircraft is damaged, still damaged after the drop, and every infantry unit lands. A drop whose aircraft is destroyed loses its infantry, with `LossCause.DropLost`.

With the option off, the existing `AirStrikesTests` and `AirDropsTests` pass unchanged.

### Phase 5 Documents

`doc/combat-rules-v4.md` sections 4.1, 8.1, 8.3 and 8.5, and the air drop paragraph.

**Commit the phase.**

## Phase 6: Repair

**Goal:** a damaged unit in a city its side controls regains one step a turn, paid from that city's production.

### Phase 6 Steps

1. Add to `StrengthPrices`: `RepairPrice(MapRules rules, MatchSettings settings, UnitType type)`, which is `(2 * cost + hits) / (2 * hits)` from the adjusted cost and `UnitStrength.MaxHits`.
2. Add `AgentWars.Core/Strength/UnitRepair.cs`, a public static class with `Run(GameMap map, MatchState state)` that returns the new state, the points each hex spent, and one `RepairedUnit(UnitId Unit, Owner Owner, HexCell Cell, int Price)` per repair. It returns the state untouched, with nothing spent, when the option is off. Follow the conditions and the order in **Repair** above exactly. Walk the hexes in the order of `state.Control`, as `ProductionPass.Run` does.
3. Give `ProductionPass.Run` one more required parameter, `IReadOnlyDictionary<HexCell, int> repairSpent`, the points each hex spent on repairs (a hex that is not in it spent nothing). Its three test callers pass an empty dictionary and change nothing else. In `ProcessHex`, take that amount off `points`. In the early return for a hex with nothing queued, lower the hex's stored points to `Math.Min(StoredPoints, StoredPoints + income - spent)` when it spent anything, so a hex never keeps points it has already used. Stored points are never negative. A hex with no entry in `state.Production` has nothing stored, so add no entry for it.
4. In `StrategicTurn.Complete`, call `UnitRepair.Run` after `InvalidAirBase.Remove` and before `ProductionPass.Run`, and pass what it spent. Keep the repairs for the reports phase.
5. `ProductionPass.cs` is at 541 lines. Keep the repair logic out of it.

### Phase 6 Tests

- On the global map, a damaged infantry unit in its own city of 20 cells with nothing stored is repaired for 15, and the queue in that hex has 5 points to spend that turn instead of 20.
- The same hex with nothing queued repairs the unit and keeps its stored points at what they were, because the turn's income covered the price.
- A hex that cannot pay repairs nothing and its queue is untouched.
- Two damaged units in one hex: the one with more steps lost is repaired first, and only what the hex can pay for.
- No repair for a carried unit, for a unit in a hex another side controls, for a unit sharing a hex with another owner's unit, for a naval unit with no seaport, for an air unit with no airport, on a neutral border hex, or for a Neutral unit.
- A unit regains only one step a turn.
- With the option off, `ProductionPass` results are unchanged.

### Phase 6 Documents

`doc/combat-rules-v4.md`: a new subsection under section 2 for repair, and the end-of-turn order in sections 4.7 and 5.

**Commit the phase.**

## Phase 7: Weather Attrition

**Goal:** infantry and armor without the right bonus can lose a step to the weather at the end of a turn.

### Phase 7 Steps

1. Add `WeatherAttrition` at the **end** of the `RandomPurpose` enum, so no existing value moves. It is a seeded purpose, so `SeededRandomSources` needs no change. `RandomDrawLog` reads a full-detail draw log by the camelCase name of each purpose, so a log that holds `weatherAttrition` reads back with no change, but its comment counts the known purposes: correct the count.
2. Add `AgentWars.Core/Strength/AttritionRules.cs`, a public static class. It is the only place these rules appear, so the tooltip and the prompt can ask the same questions:
   - `Threshold(string mapId, BonusLevel weather)`: 0 when the level is off, otherwise 10 or 20 on the global map and 2 or 5 on any other.
   - `IsSheltered(GameMap map, MatchState state, MatchUnit unit)`.
   - `IsExposed(GameMap map, MatchState state, MatchUnit unit, int turn)`: every condition in **Weather Attrition** above except the roll.
3. Add `AgentWars.Core/Strength/WeatherAttrition.cs` with `Run(GameMap map, MatchState state, int turn, IRandomSources random)`. It returns the new state and one `WeatherStepLoss(UnitId Unit, Owner Owner, HexCell Cell, WeatherState Weather, int Face, int Threshold)` for each unit that lost a step. When the option is off or the weather bonus is off, it returns the state untouched and **opens no random sequence**.
   - Seed: `StableHash.Of` of the match seed, the turn and a fixed word, in the invariant culture, as `FortificationPlacement.Pick` does.
   - Open the sequence only when at least one unit is exposed, so a turn with no exposed unit opens none.
   - Roll for every exposed unit in order of unit ID as ordinal text. A d20 face is `(int)Math.Floor(source.NextDouble() * CombatValues.DieSides) + 1`, the way `CombatDice` makes a face.
4. In `StrategicTurn.Complete`, call it after `InvalidAirBase.Remove` and before `UnitRepair.Run`, with `resolving.TurnNumber`, on `ledger.State` as `InvalidAirBase.Remove` leaves it. Keep the losses for the reports phase.

### Phase 7 Tests

- An untagged infantry unit with two hits left, in snow, outside a city, on a regional map at High: a face of 5 loses a step and a face of 6 does not. Drive the face with an `IRandomSources` that hands out a `ScriptedRandomSource` (a value of 0.2 gives a face of 5, and 0.25 a face of 6), and count opened sequences with `RememberingRandomSources`.
- The global map at High always removes a step, and at Default removes one on a face of 10 and not on 11.
- No roll, and no draw, for: a unit with one hit left, a tagged unit, mild weather, a naval or air unit, a carried unit, a Neutral unit, a unit in its own city at or above the naval build minimum.
- A unit in its own city below that size does roll.
- With the option off, or the weather bonus off, the state is unchanged and no sequence is opened.
- A turn with attrition on resolves its combat with the same dice as the same turn with attrition off.

### Phase 7 Documents

`doc/combat-rules-v4.md`: a new subsection beside the weather rules in 4.9, and the end-of-turn order. `doc/how-to-play.md`, Bonuses and Weather, in the document's own voice.

**Commit the phase.**

## Phase 8: Battles

**Goal:** a battle starts each parent with sub-units for its hits left, and writes the result back as steps.

### Phase 8 Steps

1. Add `AgentWars.Core/Strength/BattleStrength.cs`, a public static class:
   - `SubUnits(MatchSettings settings, MatchUnit parent)`: `BattleRanges.SubUnitCount(parent.Type)` when the option is off, otherwise the count from the table in **Battles** above for the parent's hits left.
   - `HitsLeftAfter(MatchSettings settings, UnitType type, int enteredHitsLeft, int placed, int survivors)`: the rule in **Battles** above, for a parent with at least one survivor. `placed` equal to `survivors` returns `enteredHitsLeft`.
2. `BattleStart`: place `BattleStrength.SubUnits` for each parent in place of `BattleRanges.SubUnitCount(parent.Id.Type)`.
3. Change `BattleRanges.SubUnitCountForOwner` to `SubUnitCountForOwner(MatchSettings settings, IEnumerable<MatchUnit> units, Owner owner)`, summing `BattleStrength.SubUnits`, so an offer is sized the way the battle will be placed. `BattleOffers` passes `state.Settings`, and the three calls in `BattleRangesTests` pass settings with the option off.
4. `BattleEnd.Close`: with the option on, skip `EliminateWeakened` in every mode and instead set `StepsLost` on each surviving parent from `HitsLeftAfter`. What a parent placed is `Battle.InitialPlaced`, or `BattleStrength.SubUnits` of the parent when `InitialPlaced` has no count for it. What it entered with is its hits left in the state when the battle closes, because nothing changes a parent's steps during a battle. Confirm first that every way a battle ends goes through `Close`. If one does not, stop and ask. `BattleSession.RestoreIfConsistent` is not an end: it drops a saved battle that no longer fits its state when a match loads, and it keeps writing no result.
5. Do not change any rule inside a battle's beats.

### Phase 8 Tests

- Sub-unit counts for each type at each strength, on and off.
- `HitsLeftAfter` for: armor entering whole with 4, 3, 2 and 1 survivors (3, 2, 1, 1), infantry entering whole with 8, 5, 4 and 1 survivors (2, 2, 1, 1), air entering whole with 3 and 2 survivors (2, 1), a parent that placed fewer than its count and lost none (unchanged), and infantry entering whole that placed 5 and has 4 survivors (2).
- A battle that ends by voluntary exit with the option on removes no parent that still has a survivor.
- With the option off, the existing battle tests pass unchanged.

### Phase 8 Documents

`doc/combat-rules-v4.md` sections 12.2, 12.8 and 12.9, and Tactical Battles in the Port.

**Commit the phase.**

## Phase 9: Reports

**Goal:** each seat's turn report says which of its units were damaged, repaired or worn by weather, and which enemy units it saw damaged.

### Phase 9 Steps

1. `CombatReport`: add `OwnDamage` and `EnemyDamage`, both `ImmutableArray<UnitDamage>` with an empty default. Fill them in `CombatReports.For` with the same rule that `OwnLosses` and `EnemyLosses` use, including the `Knows` test for an enemy unit.
2. `TurnReport`: add `Repaired` (`ImmutableArray<RepairedUnit>`) and `Weathered` (`ImmutableArray<WeatherStepLoss>`), each holding only that seat's own units, with empty defaults. Thread the two lists from `StrategicTurn.Complete` through `TurnParts`.
3. Confirm the stored turn report (`TurnReportConfig`) and the view JSON carry the new lists, and that a report stored before this change still reads.
4. Do not add damage to the turn playback. A piece shows its new damage when the turn's view arrives.

### Phase 9 Tests

- A turn in which a seat's unit is damaged, another is repaired and another loses a step to weather produces all three in that seat's report and none of them in another seat's own lists.
- An enemy unit damaged in a hex the seat cannot see is not in its `EnemyDamage`.
- A stored report from before the change reads with empty lists.

### Phase 9 Documents

`doc/save-files.md` if it describes the stored turn report. `doc/match-statistics.md` only if a statistic changes, which this plan does not ask for.

**Commit the phase.**

## Phase 10: AI Commanders

**Goal:** a model that leads a seat is told the rules, sees its units' strength, and gets odds that count hits left. With the option off, every prompt is byte for byte what it is today.

### Phase 10 Steps

1. Rules text. Add `AgentWars.Core/Prompts/StrengthRuleText.cs` with two methods that return null when they do not apply, and add them to the rules section beside the casualty and weather rules:
   - Step losses, when the option is on. Say, with every number read from `UnitStrength`, `StrengthPrices` and `BattleStrength`: how many hits each type takes, that a damaged unit fights at full strength, that a hit goes to the unit of the chosen type with the most hits left, that every defender rolls anti-air and each success costs an aircraft one hit, that a damaged unit regains one hit a turn in a controlled city that can pay the price (with the seaport and airport conditions and the price per type on this map), and that a battle places fewer sub-units for a damaged unit.
   - Attrition, when the option is on and the weather bonus is not off. Say which types roll, in which weather, the threshold for this map and level from `AttritionRules.Threshold`, that the last hit is never taken, and the shelter size from this map's rules.
   - Write plain sentences in the style of the rules beside them. Keep prices out of these texts where `ProductionCostLine` and the mercenary text already state them, since those now print the adjusted numbers.
2. Unit Status. Add a `Strength` column, shown only when the option is on, with hits left and hits, such as `2/3`. Add the field to the unit JSON that feeds the table, only when the option is on.
3. Enemy units. Where a briefing or a tool lists an enemy unit the seat currently sees, add its hits left when the option is on. Start from `AssessHexTool`, `AssessUnitTool` and the hex and unit sections under `AgentWars.Core/Briefings/`. A remembered unit shows none.
4. Odds and estimates. `EstimateCombatTool`, `EstimateSides`, `EstimateField` and `EngagementOdds` work out the world map's odds, and `BestOptionsOdds` reads them. They assume one hit removes a unit. With the option on:
   - Each `EstimateUnit` carries its hits left, 1 by default. A real unit gets `UnitStrength.HitsLeft` of its record in the seat's view, so a unit the seat cannot see is never read from the host's state. An assumed unit gets `UnitStrength.MaxHits` for its type.
   - Which units a number of hits destroys follows **Who Takes A Hit**: by type in casualty order, and within a type the unit with the most hits left. So the first unit of a type falls only after every other unit of that type is down to one hit. Add this as one pure function in `UnitStrength`, with a test that it agrees with `CombatHits`.
   - "Every defender falls" needs as many hits as the defenders have left in total, plus the fortifications as today.
   - "An attacker is lost" needs as many hits as it takes to destroy the first attacker by that rule, not the hits left of one attacker: three whole infantry lose nobody before the fourth hit. In a ranged attack from several hexes, return fire goes to the hex with the most attackers alive, a tie to the lowest hex, as `RangedFire.NextReturnVictim` picks it.
   - Expected losses count the units destroyed by that rule. Expected hits are capped at the total hits left, where today they are capped at the number of units.
   - "At least one hit" is unchanged. With the option off, every number is exactly what it is today.
   - Leave the battle estimate alone (`BattleEstimateTool`, `BattleEstimateField`, `Battles/Briefing/BattleOdds.cs` and the client's battle order tips). It counts sub-units, and a sub-unit still falls to one hit. A damaged parent already has fewer of them.

   Read each estimate before you change it and keep its method. If one cannot be made to count hits left without a rewrite, stop and report how it works and what it would take.
5. The production advice in `Briefings/Production/ProductionPriorities.cs` reads costs, which are already adjusted. Check that nothing there assumes the old ratios between unit costs.
6. Battle prompts. Read `BattleRuleText.cs`, `BattleCoachingText.cs` and `BriefingGuideText.cs` for any sentence that states or implies how many sub-units a unit brings, or that a parent is removed after an exit when it is weakened. Correct each for a match with the option on, and leave it as it is with the option off.
7. Scripted commanders need no change. Confirm that by reading where they pick targets.
8. Check what makes the host consult a model between turns. A unit that is damaged and not lost should not be a new reason to consult. If the existing reasons already fire on a loss report, leave them as they are.

### Phase 10 Tests

- With the option off, every existing prompt, briefing and tool test passes unchanged. This includes any test that compares a whole prompt with a stored text.
- With the option on: the two rule texts carry the numbers for the global map and for one regional map, the Unit Status table has the Strength column, and an estimate against one whole armor unit gives a lower chance that every defender falls than the same estimate with the option off, three whole infantry attackers lose nobody to three return hits, and a battle estimate gives the same numbers with the option on and off for the same sub-units.

### Phase 10 Documents

`doc/ai-commander-prompts/strategic-prompt.md`, `tactical-prompt.md`, `assembly-contract.md` and `variants.md` where they list the rules a prompt can hold and what gates each. `doc/ai-tools.md` for the changed tool outputs. `doc/hybrid-ai.md` only if a briefing section it describes changed.

**Commit the phase.**

## Phase 11: The Client Shows The Rules

**Goal:** a player can turn the option on, see each unit's strength, see what the weather will cost before pressing Ready, and read what happened.

Put every text, number and decision in `AgentWars.Presentation`, with tests. `AgentWars.Godot` only draws.

### Phase 11 Steps

1. **The option.** Add `StepLosses` to `LobbyOptions`, off by default for now, and carry it through `LobbyOptions.ToMatchSettings`, `LobbySettingsInput`, `HostLobbySetup` and `LobbySetupMap`, following `SightCues` through each. Add a checkbox "Step losses" to `GameOptionsPopover` beside "Fog of war", with a tip in the style of the others: units take more than one hit, cost more, and can be repaired in cities. In the Settings dialog's Match tab (`MatchTabModel`), show the option as a row that cannot be changed during a match.
2. **Strength on a unit.** Add `StepsLost` to `BoardUnit` and fill it from `OwnUnit` and `SeenUnit` in `MapBoard`.
   - Stack callout (`StackCalloutModel`): when the option is on and a unit is damaged, its row says its hits left and hits, such as "2/3".
   - Unit tip (`UnitBonusTips`): a line "Strength" with the same numbers when the option is on, and for the viewer's own damaged unit the repair price on this map.
   - Forces tab: a damaged unit's row shows the same numbers.
3. **The forecast.** When the option is on and the weather bonus is not off:
   - Hex tooltip, after the weather line (`HexTooltipTerrain.Weather`): for rain, snow or heat, a line such as "Attrition: 50% for infantry and armor without a snow bonus", with the percent from `AttritionRules.Threshold`. When the viewer controls the hex and it shelters, the line says "Attrition: none here (city shelter)".
   - Stack callout: the viewer's own unit that `AttritionRules.IsExposed` reports for the current turn gets a weather mark and a tip that says it may lose a step if it ends the turn here.
   - The presentation code works from the view, not the host's state. Call `AttritionRules` with the state that `PlanningState.From(map, view)` builds, which carries the view's control, intact city cells, settings and each unit's steps lost. Do not write a second copy of any condition. A seen enemy unit's birth tags are not known there, so the exposed mark is only for the viewer's own units.
4. **Prices.** The build popup, the build tab, the hire panel, the forces section of the lobby and the production labels read costs through the methods changed in the prices phase. Confirm each with a Presentation test that builds its model with the option on and checks one adjusted number.
5. **Odds.** With the option on, the ranged target tip's "Kill" keeps its meaning, every defender falls, and "Loss" keeps its meaning, an attacker is lost. Both now come from the estimate that counts hits left, through `RangedOddsPreview`. Confirm it with a test, and change nothing else there.
6. **Reports.** The turn's toast and the Reports tab add, for the viewer's seat, counts and rows for units damaged, repaired and worn by weather, in the wording of the rows around them. The existing rows are built under `AgentWars.Presentation/Reports/` (`TurnSummary.cs`, `LossEntries.cs`, `LossLines.cs`, `UpdateLines.cs`). Extend those models. A count of damaged units counts each unit once, however many hits it took, and leaves out a unit that was also lost that turn, which the losses already show.
7. **Build times.** The build tab and the production labels estimate when a queue item completes. They do not foresee what repairs will spend, and this plan does not ask them to. Say so under Known Deviations in `doc/ux/build-tab.md`.

### Phase 11 Tests

Presentation tests for: the option's default and its round trip through the lobby setup, the callout row text, the unit tip line, each form of the hex tooltip's attrition line, the exposed mark, and the new report rows. Each also has a case with the option off that shows nothing new.

### Phase 11 Documents

`doc/ux/new-game-dialog.md`, `network-lobby.md`, `settings.md`, `stack-callout.md`, `hex-tooltips.md`, `forces-tab.md`, `reports-tab.md`, `notifications-and-feedback.md` and `control-tooltips.md`: requirement text, Known Deviations and Code Entry Points. `doc/how-to-play.md`: Setting Up a Match, Attacking, Building and Paying, Units at a Glance, and Things That May Surprise You.

Do not start the client in this phase. Checking each item by eye is in **Left For The Later Stages**.

**Commit the phase.**

## Phase 12: Cracked Disks

**Goal:** a damaged unit's disk in a map piece shows cracks, so a worn stack looks worn.

The pictures in `2026-12-29-feature-step-losses-and-weather-attrition-media/` show the look the owner chose, from a browser mockup: `cracks-heavy-disks-askew.png` and `cracks-closeup.png`. `damage.js` there is the mockup's source. Use it for proportions and for the way a pattern is made, not as code to port line by line.

### What To Draw

- A stack has one disk per unit, as today. The disk of a damaged unit shows cracks. A whole unit's disk shows none.
- **Light cracks** on a unit that can absorb one more hit: two or three short cracks that start at the rim, reach 30 to 60 percent of the way to the center, and run partway down the side wall.
- **Heavy cracks** on a unit whose next hit destroys it: five or six cracks that reach 55 to 100 percent of the way in and run the full height of the side wall, most with a short branch, and a chipped notch in the rim at every other crack.
- Each level has four fixed patterns. A unit's pattern is chosen, and turned about the disk's axis, by a stable hash of its unit ID as text, so two disks in a stack do not crack in the same place and a unit always looks the same.
- Every damaged disk shows its cracks on its side wall. The top disk also shows them across its face, under the symbol's ring and never over the symbol itself.
- **Disks askew. This is required, not optional.** A heavily cracked disk below the top sits askew: moved sideways by 0.09 of the disk's radius, in a direction from the same hash. The top disk stays centered under its symbol, and so do whole and lightly cracked disks. A stack with several heavily damaged units should look as if it is coming apart, which is what `cracks-heavy-disks-askew.png` shows.
- Cracks are a dark line, close to black, with a thin pale edge on one side so they read on a dark side color. They fade with the piece, at the same alpha.
- A remembered, faded piece shows no cracks.
- In a battle, sub-unit pieces show no cracks.

### Phase 12 Steps

1. Presentation, with tests:
   - A `CrackLevel` for a unit from its type, its steps lost and the match's settings: none, light or heavy.
   - The crack patterns as geometry: for each level and pattern, the polylines on the face (in disk coordinates) and on the side wall (as angle and height), built from a fixed seed so they never change between runs. Use `StableHash` for the unit's pattern, turn and slip. Never use a random source that the game's outcomes use.
   - The damage of a pile as one value that compares by value: for each drawn layer, its crack level, pattern, turn and slip. `PieceLook` is compared with `==` to skip work, so an `ImmutableArray` field would break that. Give the value its own equality.
   - Which unit is which layer: the pile's top unit is the top disk, and the rest follow the pile's order downward. A pile taller than `PieceGeometry.MaxLayers` shows the first `MaxLayers` units.
2. Godot: draw the cracks as thin meshes laid just outside the side wall and just above the top face, the way `UnitPiece` already lays a band over a layer in `SetLit`. Draw an askew disk by building that pile's body from separate layers when it has any askew layer. Keep `kit.Layers(count)` for every pile that has none, so most piles cost what they cost today.
3. Keep `UnitPiece.cs` (382 lines) and `UnitLayer.cs` (478 lines) under 600 by putting the crack drawing in its own class.
4. Add the damaged pieces to the token pictures in `AgentWars.Godot/DocShots/TokenDocShots.cs` if the documents show pieces from there. Taking the pictures again is left for a later stage.

### Phase 12 Tests

- The crack level for each type and each strength, on and off.
- A unit's pattern, turn and slip are the same on every call and differ between two unit IDs.
- Two piles with the same units and damage give equal looks. Changing one unit's damage gives a different look.
- A heavily cracked unit below the top of its pile has a slip of 0.09 of the radius, in the same direction on every call. The top unit, a whole unit and a lightly cracked unit have none.

### Phase 12 Documents

`doc/ux/map-surface.md`: Information Displayed, Known Deviations and Code Entry Points. `doc/ui-style-guide.md` for the crack colors.

Do not start the client, measure the map or take pictures in this phase. The comparison with the owner's pictures, the measurement and the retaken pictures are in **Left For The Later Stages**.

**Commit the phase.**

## Phase 13: On By Default

**Goal:** a new match has step losses on unless its creator turns them off. Nothing about an existing match changes.

### Phase 13 Steps

1. Leave the default of `MatchSettings.StepLosses` at `false`. That default is what a match file without the key reads as, and what every state built directly in a test gets, so both stay as they are.
2. Turn the default on in each place that creates a new match from a choice the player did not make:
   - `--step-losses` in `RunnerOptions`, and the usage text. `MatchRunner.CreateSession` carries it into the match.
   - `step-losses` in `DedicatedSettings`. `DedicatedLobby` carries it into the lobby.
   - `LobbyOptions.StepLosses`, which the new-game screen, the client's `match=` start and the lobby start from.
3. Leave `MatchOpening.DefaultSettings` off. It is the baseline of every hosted match before the chosen options are applied, and `HostedMatch`, `OpeningStates` and about 25 tests start from it, while every path above sets the option on its own. Find any other place that builds the settings of a new match, such as the map proof's `MapBusyLoad`, and decide each the same way: a match a person starts is on by default, and a fixture is not.
4. Run the test projects of the projects this phase changed, as **Checks In Every Phase** says (`AgentWars.Host.Tests` without the `TwoProcess` category, `AgentWars.Presentation.Tests`, and `AgentWars.Core.Tests` if Core changed). Also search every test project, the `TwoProcess` tests included, for tests that start a match through one of the defaults you changed (`RunnerOptions` parsing, `DedicatedSettings`, a default `LobbyOptions`), and set the option off in those that check an outcome. A test that fails because it starts a match through one of those defaults and checks an outcome is fixed in one way only: set the option off in that test's setup, with a comment that the test covers play without step losses. Never change an expected value, a recorded value or a golden file. List every test you edited in your report. The whole-solution run in a later stage catches any you missed, and fixes them the same way.
5. A test that checks the default itself is updated to expect on.

### Phase 13 Tests

- A match from the console with no `--step-losses` has the option on, and `--step-losses off` turns it off.
- A lobby setup made from default `LobbyOptions` has the option on.
- A match file saved before this work still loads with the option off.

### Phase 13 Documents

Every document where an earlier phase wrote the default: `AGENTS.md`, `doc/multiplayer-v1.md`, `doc/dedicated-host.md`, `doc/ux/new-game-dialog.md`, `doc/ux/network-lobby.md`, `doc/ux/settings.md` and `doc/how-to-play.md`. State the default as it now is.

**Commit the phase.**

## Phase 14: The Document Sweep

**Goal:** leave the documents true. This phase changes documents only, so its checks are `dotnet build` and `dotnet test AgentWars.Guardrails.Tests`, which reads the documents.

### Phase 14 Steps

1. Search `doc/` for every number and name this work changed and fix what is still wrong: unit costs, upkeep, "one hit", "removes", "destroyed" in the hit rules, the format version, the anti-air rule. Leave the historical documents alone.
2. Update `doc/README.md`: the index entries whose scope changed, and Differences From the Reference if it is kept there.
3. `doc/devleopment-plan-godot-v2.md`: add the feature where the plan records work done after the parity gate, in the plan's own form. If it is not clear where, add nothing there and say so in your report.
4. Search `AGENTS.md` and `README.md` for a status line that this work made wrong, such as the list of what is ported, and fix it.

### What To Report

- The list of numbers the owner will want to tune, and the one file each lives in: hits per type in `UnitStrength`, price percents and the repair price in `StrengthPrices`, thresholds and shelter in `AttritionRules`, sub-unit counts in `BattleStrength`.
- That these numbers came from a simplified simulation and have not been played.

**Commit the phase.**

## Left For The Later Stages

The phases run targeted checks only. These checks belong to the stages after the last phase, the try-the-feature stage and the final review with its full tests, which may start the program. They are listed here so that those stages know what this feature needs. A phase does not run them.

### Trying The Feature

Use a scratch `APPDATA` and `LOCALAPPDATA`, and `--matches` and `--logs` (or `matches=`) on a temporary folder, with scripted commanders only. The same holds for every start of the client in the final review, including the ones that `tools/check_scene.py` and `tools.measure_busy_map` make: the latter passes its environment on and sets no profile of its own, so set both variables before you run it.

- Start the client, create a match with the option on, and check by eye each item of the client phase: the option on the new-game screen and in the lobby, the Match tab row, the strength in the callout, the unit tip and the Forces tab, the attrition line and the exposed mark, the adjusted prices, and the new report rows.
- Compare a damaged stack with `cracks-heavy-disks-askew.png` and `cracks-closeup.png`, at the closest zoom and at the whole map, and say plainly what differs. Confirm that the heavily cracked disks of a tall stack sit askew and that the stack's count tab, marker tabs, selection bands and hover outline still sit where they should on it.
- Save a match with the option on in the client, load it, and confirm a damaged unit is still damaged. Load a match file saved before this work and confirm it plays. Make that file with a console match on the commit before this work, `git merge-base origin/main HEAD`, built in a separate worktree outside the repository, with `--matches` on a temporary folder.

### Final Review And Full Tests

1. Run every test in the solution: `dotnet test` on `AgentWars.slnx`, the `TwoProcess` tests included, and `python tools/check_scene.py` after a build and an import. A test that fails because it starts a match through a default that now turns the option on is fixed as the promise at the top allows, and no other way.
2. Play these to the end of the run with scripted commanders, each with `--matches` and `--logs` on a temporary folder, and read each log for a fault:
   - `local --seats ai,ai,ai --map western_europe --turns 60 --seed 7 --step-losses off`
   - The same with `--step-losses on`, and once more with no `--step-losses` at all, which must match the `on` run.
   - `local --seats ai,ai --map global --turns 40 --seed 7 --step-losses on`
   - One match with `--step-losses on` and `--ai-only-battles balanced`.
   - One two-process match, a host and a joiner, with the option on.
3. Confirm the off run above is identical to the same command run on the commit before this work, `git merge-base origin/main HEAD`, built in a separate worktree outside the repository: same final turn, same units, same control. That build has no `--step-losses` option and refuses it, so run it without the option. If the match files can be compared by their state tables, do that, leaving out the new `steps_lost` column and `step_losses_enabled` key. If not, compare the logged turn summaries.
4. Measure a busy map with `python -m tools.measure_busy_map`, on this branch and on the commit before this work, and report both figures.
5. Take again, with `python -m tools.doc_shots`, any document picture that shows a damaged piece, the new option, or a price or report row that the option, now on by default, changes.
6. Report the result of each run, with the number of turns played and how the match ended, and any place where the option being off changed anything, however small. The scripted commanders prove that the rules run, not that the game is balanced.

## What This Plan Leaves Out

- A per-unit service record.
- Any change to a damaged unit's attack, defense, movement, sight or cargo.
- Changing the option during a match.
- Turning the option on in a match file that was saved without it.
- Damage in the turn playback, in the charts and in the match statistics.
- Veterancy, or any bonus for a unit that has survived.
- Any change to the Electron game or to a recording of it.
