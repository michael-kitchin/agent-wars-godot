# Combat Execution and Resolution Rules

*Version 4.0, December 2026. Port edition of the reference build's combat rules (version 3.2, as maintained in the reference repository at tag `v3.10.3`). The rules themselves are unchanged.*

This document describes combat, movement, production, fog, sealift and airlift, missiles, the economy, win conditions, and optional tactical battles. It is carried over from the reference build so the port has one complete statement of the rules from day one.

## Scope

Rules are divided into two layers: **strategic** (the primary game) and **tactical** (optional zoom-in battles). On the global map those layers are H3 resolution 1 and resolution 4. The active map supplies both through `strategicH3Resolution` and `tacticalH3Resolution` in `src/shared/h3Resolutions.ts`. `GLOBAL_STRATEGIC_H3_RESOLUTION` and `GLOBAL_TACTICAL_H3_RESOLUTION` are the global values. Both layers use **WEGO** simultaneous resolution. A tactical battle pauses the rest of the strategic map until it ends.

The stated needs this document addresses, carried over from version 3:

1. **Offensive and defensive strengths:** §3 and §2 (unit roster).
2. **Ranged attack:** §2 and §7 (strategic); §12.5 (tactical baselines, terrain caps, mountain LOS).
3. **Zero player interaction at strategic resolve:** no confirmations; casualty assignment is engine-defined. Tactical entry during resolution is the one exception: a melee-intercept dialog (Fight / Ignore).
4. **Infrastructure destruction:** §8.
5. **Optional tactical battles:** §12.

---

## Port Notes

### Authority

**The C# engine is first authority.** When this document and the engine disagree, the engine is right and this document gets fixed. The port passed its core parity gate (G3 in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)) on December 19, 2026, with the evidence in [parity-gate.md](parity-gate.md). Until then the reference engine at tag `v3.10.3` was first authority.

A rule may change on purpose, in its own change with its tests. The port no longer copies the reference's bugs: the 16 that were known are fixed (see **Reference Bugs Fixed in the Port**), and a bug found later is reported and listed under **Open Reference Bugs**.

**Which symbols this document uses.** These Port Notes name C# symbols, except where they describe the reference. The sections after them still name mostly the reference's: a TypeScript symbol or `src/` path there is in the reference repository ([michael-kitchin/agent-wars at v3.10.3](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3)), and a symbol that stands with an `AgentWars` project or "the port" is C#. The table under Ported So Far gives the C# symbols for each rule. When you touch a rule, replace its reference symbols with the C# symbols that implement it, so the next reader can check the number against this repository.

Links to other reference documents point at the reference repository at the same tag. As this repository grows its own copies of those documents, repoint the links.

### Ported So Far

The core builds these, and the host plays them in a real match. The core resolves a whole turn with combat, and the host's scripted seats fire, strike and launch missiles as well as move. The sections below keep their reference symbols until someone touches the rule (see Authority).

What works differently from the reference, or is still missing from a ported rule, is under Differences From the Reference, after the table.

| Rule | C# |
|---|---|
| Terrain cover values (§4.9, Terrain cover) | `TerrainCoverRules` and `TerrainCategories` in `AgentWars.Core/Terrain` |
| The two map resolutions (Scope, above) | `MapResolutions` in `AgentWars.Core/Geometry` |
| Unit caps by game size (§2) | `UnitCaps` in `AgentWars.Core/Units`, see [region-vs-region.md](region-vs-region.md) |
| Opening units, where each is born and opening control (§2, seeding) | `OpeningPlacement`, `BirthOriginSelection` and `OpeningControl` in `AgentWars.Core/Scenarios` |
| Home loss, the knockout tests, shared places, last side standing, the turn limit and mutual elimination (§14) | `HomeLoss`, `CityHexes`, `EndOfTurnRules` and `MatchOutcomeFacts` in `AgentWars.Core/Outcomes` |
| Knockout consequences (§14.1) | `KnockoutConsequences` in `AgentWars.Core/Outcomes` and `UnitTransfer` in `AgentWars.Core/State` |
| The turn closes with the outcome and the next turn number (§14) | `TurnLifecycle.FinishTurn` in `AgentWars.Core/Turns` |
| Rugged, arctic and city hexes, where armor must end its move, and sea access (§5) | `HexTraits`, `HexTraitRules` and `StrategicHex.HasSeaAccess` in `AgentWars.Core/Maps`, set by `GameMapLoader` |
| Where a unit can go in one turn: land masses, armor stops, ships and land seaports (§3, movement) | `OneTurnMoves`, `MovementGround` and the internal `LandMovement`, `NavalMovement` and `MovementWalk` in `AgentWars.Core/Movement` |
| Routes over several turns, with enemy avoidance, a ship's change of destination toward water, and the split into turns (§3, movement) | `RoutePlanner`, `RouteRequest`, `Route` and `RouteResult` in `AgentWars.Core/Movement` |
| Fog for each seat: vision, the home hexes always shown, remembered hexes and unit sightings, and the hexes that each owner crossed (§12, visibility) | `SeatSight`, `IntelRefresh`, `SeatPerspective` and `SeatIntel` in `AgentWars.Core/Fog`, and `Traversal` and `UnitMove` in `AgentWars.Core/Movement` |
| Standing orders: assigning and cancelling, the refresh that ends done and void orders, and the moves, ranged attacks and air strikes they give each turn (§4.2) | `StandingOrderAssignment`, `StandingOrderRefresh`, `StandingOrderActions` and `AutomaticFire` in `AgentWars.Core/Orders`. The AI's hold on automatic fire comes with the AI |
| What a hex can build, and edits to its build queue (§2, production) | `BuildRules`, `BuildQueueEdits` and `BuildQueueEditResult` in `AgentWars.Core/Production` |
| Control after combat and movement, and production with caps, credits, fortifications, kept items and queue pauses (§2, §14) | `ControlResolution`, `ProductionPass`, `FortificationPlacement` and `ProductionReport` in `AgentWars.Core/Production` |
| Mercenaries: prices, hire orders, hire rules, payroll and desertion, filling the orders, and dismissal with its fire risk check (§13) | `MercenaryPrices`, `HireOrders`, `HireRules`, `HireFilling`, `Payroll`, `Dismissal`, `FireRisk` and `ReferenceSeatText` in `AgentWars.Core/Mercenaries` |
| The check of explicit moves, the duplicate check, and unit labels in refusals (§3) | `MoveRules` in `AgentWars.Core/Orders` and `UnitLabels` in `AgentWars.Core/Units` |
| A whole strategic turn: standing orders, explicit moves, control, production, payroll, hires, the outcome and the intel refresh (§2, §3, §13, §14) | `StrategicTurn`, `TurnResult` and `TurnReport` in `AgentWars.Core/Turns`. How it is compared with the reference is in [architecture-v1.md](architecture-v1.md), Verification Against the Reference |
| A seat's planning edits and what a seat is shown: orders, queues, hires, dismissals, and the view of a match for one seat ([multiplayer-v1.md](multiplayer-v1.md)) | `SeatEdit` and `SeatEdits` in `AgentWars.Core/Edits`, and `MatchView`, `MatchViewProjection` and `ViewJson` in `AgentWars.Core/Views` |
| Cargo that follows its carrier: who sits out a fight, loss with the carrier, desertion and dismissal of a loaded carrier, and no rehire of loaded units (§2.1, §9) | `MatchUnit.Carrier` and `Cargo` in `AgentWars.Core/State`, and the carrier groups of `Payroll`, `Dismissal` and `HireRules` in `AgentWars.Core/Mercenaries` |
| The order set and the check of each ranged attack, air strike, air drop and missile launch, with refusals that tell a seat nothing it cannot see (§4.0a to §4.2, §8) | `OrderSet`, `FireRules`, `AirRules` and `OrderMessages` in `AgentWars.Core/Orders`, `CombatValues` in `AgentWars.Core/Combat`, and `SeatPerspective.KnownInfrastructure` |
| Ferry routes over the owner's airports, and the check of a whole order set for one seat: repeated units, pairs of actions, and which rows stay (§4.1, §4.5) | `FerryRoutes` and `OrderRules` in `AgentWars.Core/Orders`. A unit may not ferry and drop in one turn, a new text, because the reference keeps the drop and says nothing |
| Hit numbers with weather, cover, origin and tech, the casualty order, the combat dice and the fortification rules: absorbed hits, stripped cells and the reports (§4.9) | `CombatValues`, `HitNumbers`, `CombatDice`, `CombatLedger` and `FortificationCombat` in `AgentWars.Core/Combat` |
| The cargo slots of ships and air units, and the hexes where a ship loads and unloads (§9.1) | `CargoSlots` and `TransportHexes` in `AgentWars.Core/State` |
| Boarding orders for every seat: the check of one row, the plan's check, the merge and the boarding at the start of the turn (§4.0, §9.1, §9.2) | `BoardingOrder`, `BoardingRules` and `OrderSet.Boardings` in `AgentWars.Core/Orders`, `OrderMerge` in `AgentWars.Core/Turns` and `TurnCombat` in `AgentWars.Core/Combat` |
| The cargo slot edit with immediate effect for every seat (§9.1) | `CargoEdits` and `SetCargoSlotEdit` in `AgentWars.Core/Edits`, and `BoardingRules` in `AgentWars.Core/Orders` |
| Going ashore by a move, with one rule for each kind of seat: a human's unit stays aboard and must unload first, an AI's legal move takes the unit off its carrier, a refused move leaves it aboard and a move to its own hex is dropped (§9.2) | `AshoreRules`, `MoveRules`, `OrderRules` and `HostedMatch.ApplyAiPlan`, and `TurnMovement` in `AgentWars.Core/Combat` |
| Neutral transports: a loaded ship unloads on a landing hex, sails to the nearest reachable empty one or else an occupied one, or is deleted with its cargo when none has a route, and a loaded air unit unloads in place. All 15 exported preparations end as in the reference (§5, §14.1) | `NeutralTransports` and `NeutralLanding` in `AgentWars.Core/Turns`, run by `StrategicTurn.Resolve` before the merge |
| Missile launches: one die for each feature of the target, fortified cells that lose only their fortification, air units lost with an airport, and the replay of the 87 reference turns against the recorded draws (§4.0a, §8.6) | `MissileStrikes`, `MissileLaunchRecord`, `CombatLosses` and `TurnCombat` in `AgentWars.Core/Combat`, and `ReplayedTurnTests`. `TurnCombat` runs them right after the boardings |
| Air strikes: the strike die, the first victim in casualty order, anti-air fire from every defender listed before the casualty, strikes on cities, airports and seaports with their picks and counter-fire, and the loss of cargo after the phase (§4.1, §8.1 to §8.5) | `AirStrikes`, `AntiAirFire`, `DieRolling` and `RollNumbers` in `AgentWars.Core/Combat` |
| Air drops: the cargo aboard, anti-air fire from the defenders at the target, a shot-down drop that loses the air unit and its infantry, and landing on the target (§4.1) | `AirDrops` and `AirDropRecord` in `AgentWars.Core/Combat` |
| Ranged attacks and return fire: groups by target hex and owner text, all dice before casualties, return hits spread to the hex with most attackers, and rolls against a fortified hex with no defenders (§4.2) | `RangedFire` and `OwnerTexts` in `AgentWars.Core/Combat` |
| Head-on contact with a draw of its own for each pair of hexes, the hexes that moves cross, all moves at once, cargo that follows its ship, and ferries with the cargo of their air unit (§4.3 to §4.5) | `HeadOnContact`, `TurnMovement` and `FerryMove` in `AgentWars.Core/Combat` |
| Melee in any number of sides, shuffled once for the turn, with attack and defense numbers from origin and tech, hits spread by the units left, and sieges of fortified hexes held by one owner (§4.6) | `Melee`, `Sieges` and `RollNumbers` in `AgentWars.Core/Combat`. A hex left to a battle keeps its units, and its owners still count in the shuffle |
| A whole turn: Neutral's loaded transports, orders of every seat merged with standing orders in a fixed order, then boardings, missiles, strikes, drops, ranged fire, head-on contact, moves, ferries, melee, sieges, control, the loss of air units without a base, production, payroll and hires. All 60 exported combat turns and 30 exported sealift turns end as in the reference (§4, §5) | `StrategicTurn` and `OrderMerge` in `AgentWars.Core/Turns`, and `InvalidAirBase` in `AgentWars.Core/Combat` |
| A report of each seat's fights that holds only what the seat may know, and the damage a seat knows in its view ([multiplayer-v1.md](multiplayer-v1.md)) | `CombatReport` and `CombatReports` in `AgentWars.Core/Turns`, and `HexDamage` in `AgentWars.Core/Views` |
| Every kind of order from every seat through one checked path: a human's bad row refuses the whole Ready, and an AI's bad rows are dropped one by one | `HostedMatch.FindOrderProblem` and `ApplyAiPlan` in `AgentWars.Host/Sessions`, over `OrderRules` |
| Scripted seats that fight: armor and ships fire at the nearest visible unit, air units strike from their own airports, and missiles launch at explored enemy cities | `ScriptedFire` in `AgentWars.Core/Commanders` |
| Rubble that keeps the features not hit, the recount of a hex from its cells, and pruning a queue after damage (§8.3, §8.4) | `MatchState.Rubble`, `CellFeatures`, `InfrastructureDamage` in `AgentWars.Core/State`, and `QueuePruning` in `AgentWars.Core/Production`. Air strikes and missiles make rubble |
| The four bonus levels and the start month, the calendar, monthly weather and acclimation tags, slowing and attack penalties from weather, the tech level and bonuses, and the majority area of each hex (§4.9) | `MatchBonuses` in `AgentWars.Core/Bonuses` and `MatchSettings.Bonuses`, `GameCalendar`, `WeatherRules` and `TechRules` in `AgentWars.Core/Bonuses`, and `GameMap.Weather` and `GameMap.MajorityAreas`. `MovementPace` in `AgentWars.Core/Movement` applies the weather to moves and routes, and `HireRules` and `Payroll` apply the tech bonus to prices. Every strategic fight reads them through `RollNumbers` |

### Differences From the Reference

The rules that change because a match may have several humans are in [multiplayer-v1.md](multiplayer-v1.md), Reference Rules That Change. They cover what a seat knows under fog, what a combat report and a refusal may say, a Ready with a bad order, and hires. The other differences in the ported rules are here.

#### What a Player May Notice

- **A service record.** The port keeps what each unit has done (section 15). The reference keeps no such record.
- **Ranks with benefits.** With step losses on, Veteran and Old Guard infantry and armor take no weather losses, and Old Guard units are repaired at half price (section 15). The reference has no ranks.
- **Armor moves.** A human can make some armor moves that the reference refuses. The reference refuses a human's move when the straight line to the hex crosses a hex that armor cannot pass, even when its own screen offers that hex as a one-turn destination. Its AI commanders may go to any hex in that list. Here every seat gets the commanders' rule, so a listed hex is never refused (`MoveRules`), and no armor move that the reference accepts is refused.
- **Who took a lost hex.** A seat's turn report lists only the hexes that the seat itself gained or lost, and it names the taker only when the seat knows who controls the hex after the turn. The reference always names the taker, and also tells the player how many hexes each other side lost.
- **A taker that is knocked out on the same turn.** The report still names that seat, although the hex is already Neutral when the player sees the map. Control is settled before knockouts, and the report keeps the change as it happened. The reference's report names it too.
- **An order to fire at an unseen hex.** It is accepted, and it does nothing when the hex is empty. The seat gets the same answer whether or not a unit stands there, so it cannot find hidden units by trying orders. The reference refuses such an order when the hex is empty. The user accepted this difference (December 12, 2026).
- **The order of explicit rows.** Rows are put in text order of their units before the turn, so the order in which a client lists them changes no die. The reference resolves them in the order they arrive. The exception is boardings, which are applied in the order given, because the last free slot of a carrier goes to the first row.
- **Who may load units, and how.** Every seat may edit cargo slots and give boarding orders. In the reference, only the human edits slots and only the AI commanders give boarding orders.
- **An unknown unit in a slot of an air unit.** A slot edit that names infantry that does not exist is refused as a unit that is not available, like any other unit that is not on the hex. The reference says that an air unit can carry only infantry. Only the text differs.
- **A ferry and a drop for one unit.** A seat that orders both is refused. The reference keeps the drop without saying so.
- **A ferry that fails.** An air unit lost because its ferry failed and its base is gone appears in its owner's losses. The reference removes it without a word.
- **A rehire of a unit that is secretly aboard a ship.** It is accepted and then refunded in full, because a seat cannot see who is aboard and a refusal must not say more than the view. The reference refuses it.
- **Damage under fog.** A seat knows the current city, airport and seaport counts of every hex it has explored or controls, even out of sight, and otherwise the map's printed counts. The user accepted this too (December 12, 2026). Ship routes are planned on the counts the seat knows, while the reference plans on the true ones.
- **What a combat report leaves out.** A report names all of a seat's own losses and the side that caused them, but never a hidden attacker's unit or hex. A seat is also not told of an enemy unit that it destroyed out of its sight, for example with return fire, unless its own missile did it. The full rules are in [multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views.
- **Step losses.** The port has a match option, step losses, under which a unit takes more than one hit to destroy and costs more (§2, §4.9). The reference has no such rule.
- **Default starting settings.** A hosted match has the four bonuses at the reference's Default level and starts in January unless the new-game screen or the lobby names others, while the reference opens its new-game screen on a random month and lets the player choose. The other fixed settings are in [multiplayer-v1.md](multiplayer-v1.md), Plans and Ready.
- **Unit names in refusals.** A refusal names a hired or transferred unit by the number in its ID, while the reference uses the unit's display number when the two differ (`UnitLabels`). Only the text differs.
- **Build queues.** A seat sets the whole queue of a hex in one edit, where the reference has separate add, remove and count edits. Entries that cannot be built there are skipped and reported, and the rest apply.

#### Reference Bugs Fixed in the Port

The port first copied these bugs of the reference so that its results could be compared, and milestone G8.2 fixed them all before the first release ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)). Each entry says what the reference does, what the port does now, and where. The numbers stay, because other documents use them. A turn that uses a corrected rule no longer gives the reference's results, and the parity tests either give the reference's old input back to the port or list each difference and check the list both ways ([parity-gate.md](parity-gate.md), Corrected Rules). The old behavior lives only in those tests.

1. **The origin bonus never applied on a regional map in strategic fights (fixed).** The reference compares the unit's area with the name of the hex's majority country. On a regional map a unit's area is an ID such as `FR:Normandie`, which never equals a country name, so the bonus never applied there. On the global map the area is the country name, and the bonus applied. The port now compares with `GameMap.MajorityAreas` in `HitNumbers.OriginBonus`, so on a region the bonus applies on hexes whose majority is the unit's own area, and the global map is unchanged. `UnitBonusFields.OriginAmount` calls the same method, so the estimates agree with the fight. The parity tests give the Electron table back as an input (`ElectronOriginMaps`).
2. **A defender that an air strike just destroyed fired back without its acclimation tags (fixed).** The destroyed defender still gets its anti-air shot, but the reference looks up its weather tags after it has deleted the unit. So an armored defender in snow or heat took the weather penalty even when it was acclimated. The port now gives that shot its own tags, as every other shot has them: `AntiAirFire` and `RollNumbers.Ranged` take no flag for it. Five anti-air dice of the exported and recorded turns need a number 3 higher than in the reference, and one of them now hits; `ReplayedTurnTests` and `RecordedTurnTests` list them, and the lists fail when one stops differing or another appears.
3. **The first defender that could fire always shot down an air drop (fixed).** The reference gave this anti-air fire the raw random number from 0 to 1 instead of a die from 1 to 20, so the number was always at or below the hit number. The first defender with a weapon range of 1 or more that was not sitting out destroyed the air unit and all its infantry, with exactly one draw, and a drop landed only where no such defender stood. The port now rolls a normal die against each such defender's hit number, in the usual order, until one hits, and the infantry land when all miss (user decision). `AirDrops` calls `AntiAirFire` as an air strike does, and `DieRolling.RollRaw` is gone. The parity tests give the sources of the exported turns a certain hit at each recorded shot (`CertainDropFire`), counted at exactly 74, so the rest of every turn stays compared. Battle drops already rolled a d20.
4. **An AI unit left its carrier before its move was checked (fixed).** The reference takes the unit off when it reads the order. If the move was then refused, the unit stood where the carrier was, also in open water, where no ship can pick it up without a port. The port now leaves the unit aboard when its move is refused. For an engine plan, `AshoreRules.UnloadForMoves` unloads a unit only when `SeatEdits.CheckMove` accepts its first legal move, or when it stays on a hex where unloading is legal. For a model's reply, `OrderRowApplication` still takes the unit off as it reads the row, and `RefusedLandings` puts it back at the end of the move checks when no move for it was accepted or turned into a march and it is not held where unloading is legal. Boarding rows follow the existing rules when the turn resolves. `ExportedSealiftTurnTests` gives the reference's unloading back as an input and counts 106 units that the port keeps aboard; two exported consultations differ in one cargo row each, and their tests list them.
5. **A Neutral ship ignored landings that H3 can't measure (fixed).** The distance between some hexes near a pentagon fails in H3, and the reference then skipped that landing, so a ship could be deleted with its cargo although it could sail to one, which happened in 2 of the 15 exported cases. `NeutralTransports` now measures with `HexRange.Distance`, the fallback that its other rules use. Three differences from the reference follow, two ships that are no longer deleted and one nearer landing on turn 9 of the sealift turns, and their tests list them.
6. **A fogged commander's rules text learned of fortifications it had not seen (fixed).** The reference wrote the Fortifications rule into a commander's prompt when any hex of the match had a fortified cell, also one in a hex the commander had neither explored nor controlled, so the prompt told a fogged side that some hex was fortified. The port copied it. `SystemPrompt.RulesBody` now counts only the fortified hexes for which `SeatPerspective.KnowsFortifications` is true, so the rule appears when production is on or the commander knows of a fortified hex. Four exported prompts lose the section (`europe` turn 2 `opponent2`, `world` turn 4 `opponent3`, `concert` turn 2 `opponent`, `player` turn 2 `opponent2`), and their tests compare the rest in full.
7. **Campaign lifts, raids and air operations read every unit on the map (fixed).** The reference plans a lift from the seat's own view of the hexes, but reads the units from its database instead of the view. A lift, a sea or air raid and an air operation counted the defenders and reinforcers of a city, found the enemy units near a ship or a ground unit, and blocked the sea route round enemy ships, all wherever those units stood, also in a fogged hex the seat had never explored. The port copied it, with a view of the whole match for the engine's own planning. The planning now reads only the units the seat sees: `LiftTerrain` takes its units from the view, so `CampaignSeaFlow`, `CampaignLiftLaunch`, `OperationCandidates`, `OperationFactsBuilder` and `PostureFit` follow, `CommanderView.ForEngine` is gone, and a model that names an air launch against a city is refused only for a defender its side can see. An AI side will sometimes go to a place that turns out to be defended, as a person would. The Operation Options table, the rule texts and the posture lines say "in sight". The parity tests translate Electron's text with fixed phrases (`CorrectedPrompt`), let the rows of 44 listed consultations differ, and list the stored operations that differ, each checked both ways.
8. **The ranged stages of the playback also show other fights (fixed).** The reference marks the ranged lightning with `rangedCombatHexes ?? combatHexes` and the ranged casualties with `rangedCasualtyHexes ?? casualtyHexes`. `combatHexes` holds ranged and melee fights, and `casualtyHexes` the losses of every stage. So a turn with melee but no ranged fire plays the ranged lightning stage, and a turn with an air or melee loss but no ranged loss plays the ranged casualty stage. Each marks the other fight early and adds 1.5 s. The port copied it and no longer does: `PlaybackPhase` gives the ranged combat stage a length only with shots or ranged dice and the ranged casualty stage only with a ranged loss, and `PlaybackScript` has no early marks. The replay of a recording follows the same rule, so six turns of the two recordings (turns 3, 4 and 6 of fog-off, 3, 4 and 5 of fog-on, all in the casualty stage) are 1.5 seconds shorter than Electron's; the combat stage never differs in them, because a turn with melee always has ranged fire too.
9. **The strategic hex tooltip never read "Seaports (no sea access)" (fixed).** The reference's hex tooltip document says the Features line reads "Seaports (no sea access)" for a hex whose seaports no sea touches, and its code only ever wrote "Seaports (N)" there. The port copied the code. `HexTooltipTerrain.Features` now writes "Seaports (no sea access)" when the hex is neither coastal nor water and has no sea access, and the count otherwise. The document was right, so [ux/hex-tooltips.md](ux/hex-tooltips.md) lost its deviation row.
10. **The result of a finished match names the turn after the last one played (fixed in the presentation, the user's decision).** The reference moves the turn number on after the last resolution, also when the match has ended, and its results build the date line and the turn-limit sentence from that number. A match with a 20-turn limit reads "Turn 21 · {date}" and "{Winner} holds the most city hexes at the end of turn 21.", while a knockout in the same match names the turn it was played. The host's number stays, because saving and the clocks read it. `LastTurnPlayed.Of(view)` gives the turn to write: the number for a running match and for one that the player ended (`GameEndReason.EndedByHuman`, which `TurnLifecycle.EndByHost` leaves unresolved), and one less, at least 1, for any other result. `MatchResults.Build` (the date line, the date and both sentences that name a turn) and `TopBarModel` (the turn and the date) use it, and nothing else does: the weather icons, the hex tooltips and the selection panel of a finished match keep the weather of the next turn. A replay of a recording follows the same rule, while its panel counts the positions of the file.
11. **A refused battle beat could leave the strategic database changed (fixed, the user's decision).** In a battle with a human, the reference checks the human's embark orders only after the beat's air strikes, ranged fire and moves have been applied. When an embark order then fails, because its unit or carrier was destroyed or moved away, the reference refuses the beat with that reason. The parents that the fire deleted and the rubble that it made stay in the database, while the battle snapshot keeps its old state. The port copied this with `BeatAttempt.StateWhenRefused`.

    The port now refuses a beat only before anything is played, and only for a reason that no dice decide, so a refused beat changes nothing and draws nothing. A refusal after the fire would also tell the player part of the beat's dice, because the commit check plays the same seeds as the beat.

    - **A boarding that is wrong before the beat is refused.** The lead's boardings are checked first, against the battle after the lead's own marches (`BattleBeat.BoardingRefusal`), and one that is wrong there refuses the beat with the reference's text.
    - **A boarding that the beat makes impossible is dropped.** When the beat's fire, a head-on stop or the opposing march makes a boarding impossible that was right before the beat, the boarding is dropped and the beat is played. The beat between two parties already did this, and both now use `AiOnlyBeat.LegalEmbarks`, which logs each dropped boarding. `BoardingPersistence` writes only the boardings that were kept.
    - **A beat is played once.** `BattleBeat.Resolve` returns only the refusal and opens no random stream before it, so `BattleRunner.ResolveBeat` plays each beat once, with the match's own random sources. `BeatChecks.Commit` plays its dry run without adopting anything.

    The player sees a dropped boarding only in the units' cells. The beat report and the tally have no place that lists what became of the player's orders, and no panel was added for it.

    In `reference/battle-rules/`, 4 of the reference's 13 refusals are of this kind: "Embark units not found on tactical snapshot" after the fire, in battle `tb-81b2fffffffffff-1700000000083` beat 1, `tb-831e86fffffffff-1700000000120` beat 1, `tb-82445ffffffffff-1700000000160` beat 2 and `tb-833969fffffffff-1700000000225` beat 1. The exported beat test lists them and checks the list both ways: the port plays each of these beats, and its combat draws start with the reference's. The other 9 refusals, of an air strike at a hex that is not the contested one, stay refused with the reference's text and no combat draw.
12. **A ship could never unload in a battle (fixed).** The reference's slot edit in a battle asks the strategic hex table whether a ship may unload (`canManualDebarkFromHex`) with the battle's own cell, which is not a strategic hex, so the answer is always no and the slot edit says "Debark is not available at this location." Its stack callout showed the landing button only for air units. The port asked the same and now asks about the hex of the battle, as the boarding check does: `SlotEdits` calls `TransportHexes.CanUnload` with `Battle.Hex`, and `TransportTabModel.ForBattle` shows a ship's landing button by the same rule. When the edit puts the cargo back, a unit that was already aboard the same carrier is not checked for boarding again, because a wetland hex allows only unloading and the other unit must not be turned out (the world map's `CargoEdits` already did this). The unloaded unit stands in the ship's cell, which can be water, and marches to land beside it, or has no legal move when there is none. Air units were never affected. The exported slot edit test lists the seven edits that differ (four unload at a port and are accepted, three name slot 0 and are refused with the carrier's slot count).
13. **An AI party's air drops are lost when its draft is cleaned (fixed).** The reference's `sanitizeOpponentTacticalDraftForReadyCommit` rebuilds the draft from its marches, ranged attacks, air strikes, ferries and boardings, and leaves out `airDropOrders`. So an AI party's drops in a battle never reached the beat, although the beat itself resolves drops. The reference's `withTacticalTempoAttacks` builds the draft it returns from marches, attacks, strikes, ferries and boardings only, so it loses the drops a second time whenever its sweep adds an attack. In the port, `OpponentDrafts.Sanitize` now keeps each drop that passes `BattleAirDrops.ValidateGroup` for its party when its unit is not striking, and counts a dropped one like the other rows. `RangedTargets.WithTempo` keeps the drops already (`own with { ... }`), so only the cleaning lost them. It also adds the units of the draft's drops to those that already have an order, because otherwise the sweep gives the unit a strike and the drop is refused. One draft in the exports holds a drop (battle `tb-81437ffffffffff-1700000000230`, side `opposing`, unit `a2-a2-s1`), which the reference gave a strike. The exported beat tests read an AI side's draft through `ExportedBeatOrders.AsElectronUsed`, which removes the drop, and list what it removed.
14. **An AI air unit that is ordered to ferry in a battle was given a strike instead (fixed, the user's decision).** The reference's sweep, `withTacticalTempoAttacks` in `src/main/tacticalBattle/tacticalRangedTargetResolve.ts`, does not look at ferries, so an AI air unit with a ferry order and an enemy in reach was given an automatic strike, and the cleaning then dropped the ferry of a striking unit. The unit struck and never arrived at the other airport. `RangedTargets.WithTempo` now adds the units of `draft.Ferries` to those that already have an order, so a ferrying unit gets no strike and its ferry stays in the draft. A draft that itself orders both a strike and a ferry still strikes, as before. Two drafts in the exports have such ferries, both of side `opposing` (battle `tb-813e7ffffffffff-1700000000104`, units `a1-a3-s1` and `a1-a3-s3`, and battle `tb-8130bffffffffff-1700000000152`, unit `a1-a3-s1`), and `AsElectronUsed` also removes a ferry when the reference's cleaned draft has a strike by that unit and the draft itself has none.
15. **The route tool judged an airport out of sight by the true state (fixed, the user's decision).** The reference's `plan_route` for an air unit checks the destination of the airport chain against the whole match. So for a hex that the seat never explored, it could answer "Destination airport is not intact" for an airport that was destroyed, although the seat knew it only from the map. `RouteTool.Ferry` now passes the seat's perspective to `FerryRoutes.Find`, as the order check in `AirRules` does: a hex that the seat has not explored and does not hold reads as the map has it, so the answer is "Destination airport must be controlled by unit owner", the same as with the airport intact. An explored hex and the seat's own hex are judged by what they are. `FerryRoutes`, `AirRules` and `TurnMovement` are unchanged, and when the turn resolves the true state decides. Every exported tool answer, consultation, talk and battle match stayed equal.
16. **An AI side's planning of a landing or boarding learned of a seaport it could not see (fixed).** The reference's `debarkLegal` and `embarkLegal` in `src/main/operations/liftTerrain.ts` read `strategicInfrastructure` of the snapshot, which `getGameStateForPlayer` never masks, and its Naval Transport Status briefing reads the same table. So a seaport that was destroyed out of a commander's sight changed which landings and boarding hexes the planning offered, and told the commander the seaport was gone. The port copied it: `LiftTerrain` read the true state. `KnownTransportState.Of` now gives the state with each seaport hex as `CommanderView.KnownInfrastructure` reads it (the map's seaport where the seat has not explored or controlled the hex, the true one where it has), `LiftTerrain` builds its boarding and unloading checks on it, and `SealiftSection` lists the boardable hexes from it. Control stays true, because a water hex needs the seat's own control. No exported consultation, talk or battle match turn changes, and a test counts the 26 hexes of the exports whose known seaports differ from the true ones. `TransportHexes` itself is unchanged, so Neutral's ships, the battle checks and the order checks read the true state.

**The production table said that a hex with an empty queue was building (fixed, the user's decision).** The reference's `briefingSections.ts` writes `yes` in the Building column of every controlled hex that is not paused, also when its queue is empty, while its attention line counts the same hex as able to build but not building. On December 28, 2026, in a match where a model-led side never queued production, the owner had `ProductionBriefing` write `idle` for each hex that the attention line counts and `no` for a hex with nothing queued that can build nothing, and made `productionOrders` a required field of the answer schema. [parity-gate.md](parity-gate.md) lists both as entries 18 and 19 of Corrected Rules.

#### A Reference Bug the Port Does Not Copy

The port is right here and the reference is wrong, so this is not in the list above and nothing needed fixing. It is recorded because it makes a result differ.

**An AI seat's routes can be planned without its units' weather tags.** In the port, every route reads the unit's tags.

The reference keeps one planning-phase pathfinding session for each seat and reuses it while the turn, the phase, the fog flag and the units' cells stay the same. The turn's operations tick builds that session first, from a list of units that has no weather tags, so every route the seat plans afterwards in that turn (its model's march orders, the plan_route tool, the standing orders' first step) is measured as if no armored unit were acclimated. On a hex whose weather slows armor or ships, the unit gets a range of 1 where it should get 2. It should build the session from the units with their tags.

This only shows when the tick assigned an order to a unit of that seat, and the weather slows an armored unit or a ship that turn. Two compared results differ because of it. In the islands match on turn 4 of the second AI, two armored marches end a hex further and `ConsultationReplayTests` and `ReplyOrdersReplayTests` name them. In the strategic turn export, the route that three naval marches cache is cut into turns of one hex in the reference and of two in the port (turns 3, 4 and 10, units `a2-n1` and `a1-n1`), while their moves are equal, and `AiComparison` names them in `KnownRouteCaches`. The naval cases were traced in the running reference as the islands case was: the first route of each ship in its planning turn runs in a session whose units carry no weather tags, so the ship gets a range of 1 instead of 2 (**Known Mismatches** in [parity-gate.md](parity-gate.md)). The exported tables don't say when the tick built the session, so a copy of the bug could not be checked against them.

#### Open Reference Bugs

No bug of the reference is open. When you find one, report it, list it here with what the reference does, what it should do, and where the port has it, and ask the user before you fix it. The one exception is a small, tested fix of a place where an AI side plans with something it cannot see: the user allows it without asking, and it is logged and reported.

#### What Is Not Ported Yet

- **The replay of a battle.** The P key steps through one history of the world map's turns and the battles' beats, on the world map and inside a battle ([ux/replay-panel.md](ux/replay-panel.md)). In older match files, a beat that was played while AI sides still planned has no frame of its own and is skipped.

#### What a Model-Led Seat Adds to a Turn

A seat that a model leads ([hybrid-ai.md](hybrid-ai.md)) follows the same rules, with these additions. A scripted or human seat has none of them.

- **Its orders are complete before the turn resolves.** `TurnOrders.Gather` takes the plan of its reply, or its standing orders and the sweep when it has none, adds the transit orders of its air operations, and keeps only the rows of units it owns. `StrategicTurn.Resolve` takes them as they are and does not follow its standing orders again.
- **Spared sides.** Its automatic fire (defend, en route and the sweep) never picks a unit of a side that it spares.
- **Operations.** After each turn its stored operations move on one step, and the engine launches at most one raid from the offer and one campaign lift (`OperationTurnFlow`). A seat that is out loses its operations. Lifts, raids and air operations are planned with the enemy units the seat sees and the seaports it knows, so an AI side will sometimes send one to a place that turns out to be defended, as a person would (Reference Bugs Fixed in the Port, items 7 and 16).
- **A reply** can launch and cancel operations, and an order for a unit takes it out of its operation (`ReplyApplication`, `OperationRelease`).
- **A knockout clears its memory as the reference does.** Its notes, callbacks, consultation combat and loss rows, new contacts, operations, offer, event turn, operation note, posture and spared sides go, and the seat leaves every other commander's spared sides. Its turn notes, broadcasts, campaign, last consultation turn, plan picks, tool limit mark and attack mix stay as history.

#### How the Code Does It

None of these changes a result:

- The order statuses `arrived`, `target_lost` and `target_destroyed` are never stored. The order is removed instead, which the reference does in the same pass.
- A march avoids enemies by default for an AI seat and for Neutral, and not for a human seat. Routes are planned from the owner's `SeatPerspective`, so a hidden enemy changes neither a route nor a refusal.
- A stored route keeps the hexes of each turn (`StandingOrder.RouteSegments`) only to show them to a commander (`query_orders`). The rules read the hexes where each turn ends (`TurnEnds`).
- A seat crosses hexes with infantry, armor and naval units, and Neutral with infantry and armor. A crossed cell that is not on the map is left out, because a straight path on a regional map can leave it.
- New units are formed after the last hex, in the order they were built, and count against the caps at once, so their IDs and display numbers equal the reference's.
- A queue entry's count is 1 to 99 (`BuildRules.MaxEntryCount`).
- `HexRange` measures distances and paths, and falls back to a search near a pentagon as the reference does. A test checks that every one-turn destination on the global map is accepted as a move.

### Seats

The rules are unchanged, but the reference assumes exactly one human seat. In the port, every seat is human or AI and there may be several human seats ([multiplayer-v1.md](multiplayer-v1.md)). Read "the human," "the human seat," "the player" and "a commander" in the sections below as follows:

- **Orders, production, mercenaries, missiles and fortifications** apply to every seat the same way, except that a move takes a unit off its carrier for an AI seat and not for a human one (§9.2, `AshoreRules.MoveUnloads`). In the reference, a human's orders and a commander's orders reach the engine by different paths (for example, a human missile launch comes from `pending_missile_launches` and a commander's from `OwnerTurnOrders`). The port has one order path for every seat.
- **Match options** that "the player" picks (the win rule, the starting month, bonuses) are picked by the host seat.
- **Tactical battles** are the exception. Which battles are offered, and to whom, follow the multi-human battle rule in [multiplayer-v1.md](multiplayer-v1.md), Tactical Battles: a match option that by default offers only battles between a human and an AI or Neutral, or every battle when all seats are human. Under the first default, human-against-human contacts resolve with strategic dice. §10, §12.1, §12.3, §12.6, §12.8 and §12.9 still describe the reference's one-human behavior, so read them with the table below.

| Section | One-human assumption in the reference | In the port |
|---|---|---|
| §2.1 | Dismissing a mercenary runs "for the human seat and for commanders" | Every seat |
| §4.0a | Human and commander missile launches come from different stores | One order path |
| §4.2 | The tempo sweep runs after "player and model orders are merged" | After every seat's orders are merged |
| §4.9 | The player picks the weather bonus and starting month | The host seat picks |
| §9.1 | The human edits cargo slots, and commanders give boarding orders | Every seat may do both |
| §9.2 | A move for a unit aboard is refused to the human, and takes an AI's unit off its carrier | By kind of seat (`AshoreRules`). The reference's AI unit left its carrier even when the move was refused; the port keeps it aboard |
| §10 | A human battle has no model bail-out; the exit control is the player's | Kept. Any human party may exit, and a model-led party in a battle with a human has no `exitBattle` |
| §12.1 | A battle is offered to the human when their hex holds exactly one other owner; AI-only battles run only while no human is playing | Each human who plays is offered the contested hexes it sees where it meets exactly one other owner that the option allows and a battle can be placed. Humans answer one at a time, in seat order, and a hex that a battle has claimed drops out. AI-only battles run only while no human plays |
| §12.3 | Placement when "the controller is the human or the opposing party" | Any party of the battle. Two human seats are lead and opposing by seat order, as two AI seats are |
| §12.6 | The lead seat acts "in the human seat's place" in an AI-only beat | Unchanged for AI-only beats. Otherwise every human party commits its own orders, a model-led party is consulted, and a vacant seat commits none, so the battle does not wait for it. A battle whose human parties have all dropped waits until one reclaims its seat (port rule for several humans, [multiplayer-v1.md](multiplayer-v1.md)) |
| §12.8, §12.9 | "Human voluntary exit" | Exit by any human party. It ends the battle at once unless some human party has already committed the beat |
| §14 | The player picks the win rule | The host seat picks |

### Tactical Battles in the Port

The rules of §12 are the reference's. These are the places where the port differs on purpose, and none of them changes a result that the recorded battles compare:

- **Damaged units (step losses).** With step losses on, a damaged parent brings all its sub-units, each with the hits it has left (§12.2), its sub-units take more than one hit (§12.2), and a battle's end sets each survivor's steps in place of the less-than-half pass (§12.9).
- **No clock in the battle id.** The id is `tb-{hex}-{turn}-{n}`. The reference adds a time stamp.
- **One battle from planning per human per turn.** A human who has fought a battle cannot start another from planning in the same turn, and a battle from the list counts for the turn that it opens in. The reference lets a human start one again after an exit. The list is not limited by this: a human picks at most one hex each time, and a hex that the human left during planning can be offered again when that turn resolves, as in the reference.
- **A beat refused as it resolves.** The host refuses a beat as it plays it only for a reason that no dice decide, such as a boarding that is wrong before the beat or a bad row of a human party of a two-party battle. A refused beat changes nothing and draws no die. The host takes the refused party's orders back and sends that human the refusal text, which the client shows as a toast. A refusal at commit is answered with its reason.
- **Human against human.** The option `Every` offers battles between two humans. The default offers only a human against an AI or Neutral. Either human may exit. Each human's orders are checked like a lead's and refused with a reason, with no automatic fire added, where an AI party's draft is swept and cleaned.
- **Everyone sees the sides.** The sides of a running battle and who fights are public to every seat, and what happens inside it goes to the parties and to the seats that see its hex. A seat that sees the hex but is not a party sees the battle through its own strategic fog, so §12.7's universal visibility holds for the parties only ([multiplayer-v1.md](multiplayer-v1.md), Tactical Battles). A seat that is not a party is shown as waiting.
- **AI seats plan again after a planning battle.** Only a battle that a human starts during planning withdraws every AI commitment and stops its consultations. They run again once the last battle has ended, where the reference stores the plan and applies it later. A battle that is offered when the turn starts has the AI sides plan while it is open, as in the reference.
- **Watchers.** A local observer of an all-AI match readies each beat and may exit the battle with the two-party mapping.
- **An AI side against Neutral.** An AI side never starts such a battle. One exists only when a human who fights Neutral is handed to an AI commander after a load. No model is asked for orders there, and the sweep fires for the AI side's units ([save-files.md](save-files.md), A Battle After a Handover).
- **Defaults.** A match that the client starts with a human seat offers that human its battles against AI sides and Neutral (`HumanBattles.HumanAgainstAi`), with no AI-only battle. An observed match from the new-game screen starts with AI-only battles on Default, and one started with `match=` keeps them off unless `ai-only-battles=` turns them on. The defaults of `BattleSettings` and the console stay off (`--battles off`), because a console run has no player to answer an offer, and the host seat may change the options during a match ([multiplayer-v1.md](multiplayer-v1.md), Match Options and Commanders).
- **How a human enters a battle.** The Fight or Ignore list is answered while a turn resolves, and a magnifier marker on a contested hex starts a battle in planning, as in the reference. A battle from the list opens after the turn that led to it has played on the world map, where the reference opens it at once. The host sends the battle before that turn's view, so the client holds the battle until the turn has played. A battle from a marker opens at once. A human who unticks Offer tactical battles skips the list, and Ready resolves every melee as Ignore does.
- **How a human leaves one.** A battle against an AI side or Neutral ends when a side is wiped out or with the header's Exit Battle. The result waits until the last beat has played. After a wipe-out a dialog says who won, with an Exit Battle button. After the header's Exit only a toast and the Reports entry show. Ready is then pressed for the player, as in the reference, once the AI sides have finished planning, unless the player has taken over ([ux/modes-and-transitions.md](ux/modes-and-transitions.md)).
- **The end summary is the client's.** The client counts the sub-units lost and destroyed in a battle from the beats it saw, and the summary says since which beat when it missed some. The reference has no such summary. The host records none of it: the strategic units a battle destroyed come from the end notice, and a battle's losses show in the record of the turn after it ([match-statistics.md](match-statistics.md)).

The rules corrected in the port (Reference Bugs Fixed in the Port) also change what happens in a battle:

- **A boarding that the beat makes impossible is dropped.** When the beat's fire, a head-on stop or the opposing march makes a human party's boarding impossible, the boarding is dropped and the beat is played, as in a battle between two parties. The reference refused the whole beat, which told the player part of its dice (item 11).
- **A ship can unload.** A ship in a battle unloads where the battle's hex allows unloading, and its landing button shows there (item 12).
- **An AI side's air units do what they are ordered.** An AI side's air drops reach the beat, and an AI air unit that is ordered to ferry or drop gets no automatic strike in its place (items 13 and 14).
- **A drop is fired on with dice.** Each enemy that can fire at air rolls a d20 against its hit number until one hits, as the reference already did in a battle. The world map now does the same (item 3).

### Determinism

§1's rule that one game seed plus the turn number gives a deterministic replay is now required, not only useful. The host owns the only random generator, and the port's verification compares its combat draws with the reference's recorded ones, in order ([architecture-v1.md](architecture-v1.md), Verification Against the Reference). A rule that draws in a different order than the reference is a bug, even if its odds are right. The one exception is a corrected rule: the anti-air fire at an air drop draws one die for each defender that fires, where the reference drew once, so the later draws of such a turn shift (Reference Bugs Fixed in the Port, item 3).

### Display

§13 describes resolution and battle animation. It is presentation, not rules. It stays here for parity until this repository's UX suite takes it over in the client phase.

---

## 1. Design principles

- **Simultaneous resolution:** The engine resolves all combat and movement in a defined phase sequence. No mid-combat input, except the melee-intercept choice to enter a tactical battle or continue strategic melee.
- **Dice-based hits:** Each unit rolls one d20; a hit is scored when the result is **less than or equal to** that unit's hit number (A&A style). The attack hit number is `min(17, max(2, attack − weather penalty − target cover) + origin bonus + tech attack bonus)`; the defense hit number is `min(17, defense + origin bonus + tech defense bonus)` (§4.9). Penalties and cover never take an attack below 2 before either bonus, and a roll of 18 to 20 always misses.
- **Automatic casualty assignment:** Hits remove units by **lowest defense first**, then type order **infantry → armor → naval → air** (`CASUALTY_PRIORITY_ORDER`). A missile is always last (`compareCasualtyOrder`). A missile never rolls. A hit that would remove the hex controller's unit strips one fortification instead, until none remain (§4.9).
- **Resolution order (strategic):** embark → missile launches → air strikes → air drops → ranged → head-on contact → ground/naval movement → ferry → cargo sync → melee. Head-on contact (§4.3) only removes move orders, from the positions after ranged fire. A siege of an enemy fortified hex is the last part of that melee step (§4.6). Production, control, and fog refresh run after melee. Control does not change a hex while `fortifiedCount` is above 0.
- **Resolution order (tactical beat):** embark → air strikes → air drops → ranged → head-on contact → movement → ferry → cargo sync → melee. No production step.
- **Participant IDs:** At the start of combat resolution, each side with at least one unit in any combat is assigned a unique random integer ID from the game RNG. Melee ordering uses these IDs.
- **RNG:** A single game seed plus turn number produces deterministic replay for a given order set.
- **Infrastructure destruction is permanent.** Destroyed urban cells, airports, and seaports do not rebuild.
- **Tactical battles are optional.** Contested strategic hexes can be fought on the tactical grid, or resolved with strategic dice.

---

## 2. Unit roster (strategic level)

The game has five unit types. A match has two to four sides in the reference, and up to six in the port, depending on the map ([multiplayer-v1.md](multiplayer-v1.md), How Many Sides). Each side is seeded the same way in its own home (`trySeedScenarioRegionVsRegion` in `src/main/gameDb/seeding/regionScenarioSeeding.ts`). Per-side caps scale with match size (`getMaxUnitsPerType`); the middle size is Default, stored as `medium`. Small is the baseline; Default is 2× Small; Large is 3× Small. Caps, costs, and starting armies do **not** otherwise change with size. A mercenary does not count toward those caps (`is_mercenary` is excluded from the unit-count query). See [region-vs-region.md](region-vs-region.md), Game Size and Unit Caps.

| Size | Infantry | Armor | Naval | Air | Missile |
|------|---------|-------|-------|-----|---------|
| Small | 12 | 8 | 8 | 6 | 2 |
| Default (`medium`) | 24 | 16 | 16 | 12 | 4 |
| Large | 36 | 24 | 24 | 18 | 6 |

| Unit type | Move | Attack | Defense | Strategic range | Domain | Cost | Build prerequisites |
|-----------|------|--------|---------|-----------------|--------|------|---------------------|
| **Infantry** | 1 | 3 | 7 | 0 (melee only) | Land | 20 | min 1 urban hex |
| **Armor** | 2 | 10 | 7 | 1 (adjacent hex) | Land | 40 | min 2 urban hexes |
| **Naval** | 2 | 7 | 7 | 2 hexes | Water/coastal | 100 | min 10 urban hexes and 1 seaport, with water or coast in or next to the hex |
| **Air** | 0 (ferry only) | 10 | 3 | 3 (strike radius) | Air | 60 | min 5 urban hexes and an airport |
| **Missile** | 0 | — | — | launch, 12 hexes on the global map | The hex where it was built | 200 | urban cells at least the Advanced count (21 on the global map) |

Attack and defense are hit numbers on a d20: 3 hits 15% of the time, 7 hits 35%, and 10 hits 50%.

- **Range 0:** Unit only participates in same-hex (melee) combat.
- **Range 1:** Unit can attack an enemy in any **adjacent** hex (H3 grid distance 1; includes land–water boundary; see §6 for coastal bombardment).
- **Range 2:** Unit can attack enemies in hexes at distance 1 or 2. Range is H3 grid distance (same metric as movement).
- **Range 3 (air only):** Unit can strike any hex within 3 hexes of its base airport. Air units do not use incremental movement — they strike from their base and return in the same phase.
- **Move 0 (air):** Air units have no incremental movement. They reposition by hopping controlled intact airports. Each hop is at most `AIR_FERRY_RANGE_HEXES` (4), or 2 into snow when the weather bonus is on and the unit lacks the snow tag (`strategicFerryRangeHexes`). There is no hop-count cap. Strikes and drops stay within `AIR_STRIKE_RANGE_HEXES` (3) of the airport the unit occupies when that phase runs. An air unit carries up to 2 infantry units (`AIRLIFT_INFANTRY_CAPACITY` in `src/shared/carrierCargoRules.ts`).
- **Move 0 (missile):** A missile never moves, never rolls, and sees nothing (`VISION_RANGE_BY_UNIT_TYPE`). It is built with a `hold_fire` order that cannot be cancelled, and it takes no other standing order. It launches once, from the hex where it stands, at any explored hex in `gridDisk` of `missileRangeHexes()` (the disk includes its own hex), and is then removed. That removal is not a combat loss. See §8.6.
- **Cost:** Each strategic hex generates production points equal to its tactical urban-cell count per turn (`buildProductionIncomeRule`). On the global map those are res1 hexes and res4 cells. Points accumulate toward the queued unit while that queue is still building; when accumulated points meet or exceed the cost, the unit spawns and excess carries over immediately. A paused queue does not carry its points into the next turn. A hex produces as many units per turn as its rate and caps allow. Air also requires an airport at the hex; naval requires a seaport. A neutral-border hex produces nothing and cannot host an air or naval base. Urban cells on that hex stay on the map.

  Examples: a hex with 5 urban hexes produces one infantry (cost 20) every 4 turns. A hex with 10 urban hexes and a seaport queues a naval unit (cost 100): it spawns on turn 10 when accumulated production first reaches 100. A seaport hex with only land around it (no water or coast in the hex or its neighbors) cannot build naval units or raise naval mercenaries. A naval item already queued there is still built, and Keep building does not refill naval there (`hasSeaAccess` in `src/shared/seaAccess.ts`).

  With the **step losses** option on (`MatchSettings.StepLosses`, a rule of the port that the reference does not have), a unit costs more. Its build cost is the cost in the map's rules times a percent, rounded half up with integer math, `(cost * percent + 50) / 100`. `StrengthPrices` in `AgentWars.Core/Strength/` is the one source of the percents, and `BuildRules.UnitCost` applies them.

  | Unit Type | Percent | Global Map, Off to On |
  |-----------|---------|-----------------------|
  | Infantry | 150 | 20 to 30 |
  | Armor | 200 | 40 to 80 |
  | Naval | 150 | 100 to 150 |
  | Air | 150 | 60 to 90 |
  | Missile | 100 | 200 (unchanged) |

  A fortification item and a credits item keep costing the map's unadjusted infantry cost, and the credits one credits item adds do not change. Urban minimums, the advanced threshold and unit caps do not change either. With the option off, every price is the one in the roster.

  The costs and urban minimums in the roster are the global map. `unitCostFor` and `buildMinimumUrbanCells` in `src/shared/gameRules.ts` read the active map. Infantry's urban minimum stays 1. On a regional map the costs, minimums, and strike size come from that map's manifest, and [region-vs-region.md](region-vs-region.md) (Costs and Limits) lists them.

  A fortification is a queue item, not a unit (`FORTIFICATION_QUEUE_ITEM`, `'fortification'`, in `src/shared/fortificationRules.ts`). It is not in `ALL_BUILD_UNIT_TYPES` and has no deployment cap. One item fortifies one intact city cell (`is_urban = 1` and `is_rubble = 0` and not already fortified). An airport-only or seaport-only cell cannot be fortified.

  The cost is `fortificationCostPerCell()`: the map's infantry cost times `FORTIFICATION_COST_INFANTRY_MULTIPLIER` (1), so 20 on the global map. The cell is chosen from that hex's remaining intact unfortified city cells by a seed of its own (`fortificationPlacementSeed`), not by the combat die.

  When none remain, that next fortification is the pause reason `allCellsFortified`, and keep-building may still be on. A neutral-border hex cannot fortify. Ownership of a fortification is the strategic hex's controller. It is not stored on the cell.

  A credits item is also a queue item, not a unit (`CREDITS_QUEUE_ITEM`, `'credits'`, in `src/shared/creditsRules.ts`). It has no deployment cap. It costs `creditsItemCost()` production points, the active map's infantry price times `CREDITS_ITEM_INFANTRY_MULTIPLIER` (1). Completing one adds `CREDITS_PER_ITEM` (20) credits on every map, including a regional map whose infantry price is not 20.

  A queue spends only in the seat's home region, or on a hex that holds at least one of that seat's units at the end of the turn (a unit aboard a ship counts), or on a hex that seat has fortified. `listQueuePauseReasons` in `src/shared/queuePauseReasons.ts` is the one list of why the next item is not spending. Nothing queued, and Keep building off, is not a pause.

  When an entry or Keep building supplies a next item, the reasons, from `QUEUE_PAUSE_REASON_TEXT`, are `occupation` (`occupying units or fortifications required`) outside the home with no unit or fortification of that seat, `allCellsFortified` (`every city cell fortified`) when the next item is a fortification and no intact unfortified city cell remains, and `unitCap` (`unit cap reached`) when the next item is a unit type that seat has already fielded up to `getMaxUnitsPerType` for the stored game size. A credits item is never capped. A neutral-border hex counts as having no city cell left to fortify.

  More than one reason can apply, in that order. The next item is one type, so a full city and the unit cap do not apply together. Occupation can apply with either.

  `pointsKeptAfterPass` in `src/main/gameActions/queuePauseRecording.ts` returns 0 when any pause reason applies and otherwise returns the unspent points. The pass stores that result. The queue and **Keep building** stay. Points already spent earlier in the same pass stay spent, and nothing further is spent.

  Running out of points is not one of these reasons. A pause is not a prune. `getAvailableBuildQueueItemTypes` does not apply it.

### 2.1 Credits and mercenaries

Each seat has one treasury (`res_s_treasury`), starting at 0. It is never negative. Neutral has none. Only that seat's snapshot includes `mercenaryEconomy`. A knockout deletes the row.

Credits hire mercenaries. A mercenary is a seat-owned unit with `is_mercenary` set. Neutral is never a mercenary, and a missile is never one. Anyone who can see the unit can see the flag. The token draws `CREDITS_SYMBOL` (`MERCENARY_BADGE_TEXT`) at the token center. Birth-hex control does not change because a mercenary was raised there.

Fees and upkeep come from `mercenaryReferenceCost` on `GLOBAL_GAME_MAP`, then `mercenaryUpkeepFor`: `ceil(reference × mercenaryTechMultiplier ÷ MERCENARY_UPKEEP_DIVISOR)`. The divisor is 4. The multiplier is `MERCENARY_ADVANCED_TECH_MULTIPLIER` (2) only when the tech bonus is on and the birth hex is advanced; otherwise it is 1. The same numbers apply on every map: infantry 5 (Advanced 10), armor 10 (20), naval 25 (50), air 15 (30) credits per turn. With step losses on, upkeep keeps the same formula and reads the adjusted global cost (§2), so it is infantry 8 (Advanced 15), armor 20 (40), naval 38 (75) and air 23 (45). The advanced cost is doubled before the quarter is rounded up. A raise fee is one turn of that upkeep. A rehire fee is `MERCENARY_REHIRE_FEE_MULTIPLIER` (2) times upkeep. The fee is that unit's upkeep for the turn it is hired, so it pays no second upkeep the same turn.

A raise or a rehire is placed during planning and reserves its fee from the treasury. Removing the order refunds that fee. An order the end of the turn cannot fill refunds the reserved amount for the count that did not fill. An order stored with no reserved credits is still charged only for what fills. The human cannot place one during a tactical battle.

A raise is allowed on an explored hex that is not another active seat's home, that holds no unit of another owner (Neutral included), and that is not fortified by anyone else. Capacity is production points, twice the hex's city cells (`MERCENARY_RAISE_CAPACITY_MULTIPLIER`), measured against the active map's `unitCostFor`. With step losses on, capacity is three times the city cells, so that a hex can raise as many of the dearer units (`StrengthPrices.RaiseCapacityMultiplier`). A raise whose production cost is above the capacity still left, or whose fee is above the balance, is refused (`hireShortageLabel`) and the treasury is unchanged.

A rehire names a Neutral unit the seat can see that is hireable, not embarked, not loaded, and not standing in a hex another owner has fortified. The seat judges occupancy on what it sees when it places the order, and the engine judges the true board when the turn ends.

`executeDismissMercenary` runs only in strategic planning, for the human seat and for commanders. It rejects an embarked land unit, and it refuses a fire that would by itself knock the side out (`fireWouldKnockOut` in `mercenaryFireRisk.ts`): in a region versus region match, with the seat active, the side is not knocked out now and would be if Neutral took every unfortified hex of the side that a Neutral unit stands in, counting the fired unit's hex. Knockout there means the home-loss rule or no hex with urban cells.

It calls `convertUnitsToNeutral` for the unit and a loaded ship's cargo, leaves transport rows and the treasury balance unchanged, and removes those units from payroll, including this turn's, because `is_mercenary` is cleared before `resolveMercenariesAtEndOfTurn`.

Commanders fire with a `dismiss_mercenary` production row, which runs `executeCommanderDismissMercenary`: it also refuses a ship that still carries units (`DISMISS_REASON_SHIP_CARGO`). That check runs after the ownership, mercenary, and embarked checks, so another side's ship is refused as not yours. A database error during a commander's fire becomes a production drop reason.

At Ready, `gatherCommanderOrdersForReady` deletes a seat's standing orders for units it no longer owns and drops queued orders for them, with ownership read from the `units` table.

`resolveMercenariesAtEndOfTurn` runs after production and before the outcome is recorded. It returns before opening a transaction or drawing a number when the match has no mercenary and no hire order. Otherwise each active seat pays upkeep, then deserts, then every seat's hire orders run in one shuffle.

Desertion (`settleMercenaryPayroll`) draws groups whose upkeep the treasury cannot cover: units on foot, then loaded mercenary ships, each pool shuffled from a seed of the match seed, the turn, and the seat. A second pass keeps a drawn group when the credits still unpaid would cover it. A mercenary aboard a ship that is not itself a mercenary is not drawn; that upkeep is forgiven and the remainder is clamped at 0. A deserting ship turns every unit in its cargo Neutral, including a regular unit of the same seat.

Hires then fill in one shuffle seeded from the match seed and the turn, with no seat in that seed. A raise that meets units the seat could not see is left unfilled. Two seats that order the same Neutral unit leave one order unfilled.

  Air strikes that destroy urban cells permanently reduce the production rate. On the global map one strategic hit destroys 9 tactical urban cells (`strategicUrbanCellsDestroyedPerHit` in `src/shared/gameRules.ts`). On a regional map the same hit destroys the strike size stored in that map's manifest.

  Each new unit records where it was born: its strategic hex, and one tactical cell inside that hex when the hex has land. An intact urban cell is chosen when the hex has one; otherwise any land cell. Rubble is not intact urban. A hex with no land cell records no cell, uses that hex's own terrain, and has no country. The chosen cell also stores its terrain, whether it is intact urban, and its country from the naming data ([terrain pipeline](terrain-pipeline.md)).

  On the global map the unit's area id and area name are that country name. On a regional map the area is the origin unit of the birth cell: the stored id, the display name, and that origin's country code. The origin bonus matches the area id, which is the country name on the global map and the origin id on a regional map. Labels show the country once when the origin is the country, and the brief area name followed by that country when the origin is a subdivision. That country is the English name of the origin's country code from the loaded map's strategic country rows, not the birth cell's naming country. A missing name leaves a subdivision as the brief area name alone.

  The flag is the subdivision SVG when the origin's `iso_3166_2` has a file under `static/flags/subdivisions/`, otherwise the national flag for the country code. The origin drives the flag on unit names and the optional origin bonus and terrain bonus (§4.9). Hovering the flag lists the bonuses the unit was born with and does not repeat the birth place ([stack callout](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/stack-callout.md)).

  Those lines stay the same after the unit moves. With the country and terrain bonuses off, the origin has no effect on dice and AI prompts do not mention an origin bonus.

- **Strategic movement** is a flat hex budget (`getMovementBudget`): infantry 1, armor 2, naval 2, air 0. Entering a hex does not cost extra movement. Armor that enters a rugged, arctic, or city hex ends its move there; armor already on that hex may leave. A longer route continues on the next turn, and the turn count includes that halt. With the weather bonus on, armor and naval can be shorter (§4.9). That shorter budget does not stack with the armor stop. Naval movement is restricted to water and coastal hexes (`NAVAL_MOVEMENT_PROMPT_RULE`).

### 2.2 Repair in a city

This is a rule of the port for the step losses option; the reference has none. At the end of a turn, after control changes and before production, each damaged unit may regain **one** step (`UnitRepair` in `AgentWars.Core/Strength/`) when all of these hold:

- It is not carried by another unit.
- Its hex is controlled by its owner, is not a neutral border hex, has at least one intact city cell, and holds no unit of another owner.
- A naval unit's hex has a seaport, and an air unit's hex has an airport.
- The hex can pay.

The price of a step is the unit's build cost in this match on this map (§2) divided by its hits, halves rounded up (`StrengthPrices.RepairPrice`): infantry 15, armor 27, naval 50 and air 45 on the global map. A hex pays from this turn's production points, its stored points plus its intact city cells, and what it spends is taken off what its build queue can spend that turn. In a hex, the unit with the most steps lost is repaired first, then by unit ID as ordinal text, until the next price does not fit. A hex with nothing queued keeps its stored points when the turn's income covers the price. Neutral never repairs. An Old Guard unit (section 15) pays half that price, rounded up (`RankBenefits.RepairPrice`), and the hex spends only what it paid.

---

## 3. Offensive and defensive strengths and weaknesses

### 3.1 Infantry

- **Strengths:** Cheap, defense 7, as high as any unit. Holds hexes and absorbs hits.
- **Weaknesses:** Attack 3. No strategic ranged attack; must be in the same hex to fight. Cannot return fire against strategic air strikes (strategic range 0).
- **Role:** Defensive anchor, zone control, screening, airport/infrastructure defense.
- **Tactical:** Gains ranged baseline 2 (see §12.5).

### 3.2 Armor

- **Strengths:** Attack 10. Can attack **adjacent** hexes (ranged 1). Move 2.
- **Weaknesses:** Defense 7, same as infantry.
- **Role:** Offensive punch, ranged pressure on adjacent hexes, exploitation.

### 3.3 Naval

- **Strengths:** Move 2, ranged 2. Attack 7, defense 7. Can carry land units (see §9).
- **Weaknesses:** Restricted to water and coastal hexes. No melee in land hexes; contributes from water via ranged attack.
- **Role:** Naval control, coastal bombardment, transport.

### 3.4 Air

- **Strengths:** Attack 10, strike range 3 from base. Can target enemy units **or** infrastructure. Grants a 3-hex visibility radius around its base (see §6). A missile also destroys infrastructure; see §3.6 and §8.6.
- **Weaknesses:** Defense 3. No incremental movement; one air action consumes the unit's turn. Destroyed if an enemy ground unit captures its base airport hex, or if a strike hits that hex's airport. Infantry it is carrying is destroyed with it (§9.4).
- **Role:** Reconnaissance, deep strike, infrastructure destruction, air superiority via airport strikes.

### 3.5 Cross-domain and terrain (summary)

- **Land vs. land:** Infantry and armor fight on land; both can melee in the same hex; armor can also fire into an adjacent hex.
- **Naval vs. naval:** In water hexes, naval units can melee (same hex) or use range 2.
- **Naval vs. land:** Naval can use range 2 to hit land units within 2 hexes. Armor in a land hex may attack naval in an adjacent water hex; infantry may not on the strategic map. See §6 (Coastal bombardment).
- **Air vs. ground/naval:** Air units strike during the air strike phase (before ranged). When targeting units, defending units with **strategic** range ≥ 1 in the target hex (armor, naval, and air based there) may return fire at their attack value — no range-to-base check. Embarked land units on a water hex do not. Infantry cannot return fire against air on the strategic map. In a tactical battle, defending sub-units with a tactical ranged baseline (including infantry) may counter-fire; see §12.5. When targeting infrastructure, only the infrastructure's fixed counter-fire roll applies.
- **Ground vs. air (base attack):** If an enemy ground unit enters a hex containing an airport with a based air unit, they share that hex in melee. The air unit is destroyed after melee when the hex is no longer its own (see §6). Infantry aboard it is destroyed with it (§9.4).
- **Strategic terrain combat modifiers:** Terrain cover (§4.9, "Terrain cover"), plus city cover of 2 against ground and naval fire and 1 against air strikes, and rugged cover of 2 against ground and naval fire. Each column uses the higher of those values. A target hex whose main terrain is forest, mountain, or wetlands lowers ranged and air-strike hit numbers. Strategic ranged and air strikes are not blocked by terrain or intervening units.
- **Tactical terrain combat modifiers:** Implemented. See §12.4 and §12.5 (enter-hex costs, origin MP collapse, forest/urban/rubble range cap, road/rail enter costs, mountain LOS).

### 3.6 Missile

- **Strengths:** A missile does not roll to hit. Each flagged city, airport, and seaport cell in the target hex rolls its own d20 and is destroyed when the face is at or below `getAttack('air')` (10). A higher face leaves that flag. A fortified cell is the exception: it rolls once, a face at or below `getAttack('air')` removes only the fortification, and a higher face leaves it. The cell stays a city, airport, or seaport, and it is not counted among the cells destroyed. Based air at that hex is destroyed when any airport cell is destroyed. Other units in the hex are unharmed. Launch range is `missileRangeHexes()`: 12 hexes on the global map.
- **Weaknesses:** Move 0 and vision 0. It never rolls, and `compareCasualtyOrder` removes it last. It launches once and is then deleted. That deletion is not a combat loss. It cannot launch during a battle, and its only standing order is `hold_fire`.
- **Role:** One long-range strike against infrastructure.

---

## 4. Combat resolution procedure (WEGO, no player input except melee intercept)

Resolution uses **current unit positions** at each step. Strategic `executeReadyStrategicTurn` runs this order:

### 4.0 Embark (pre-combat)

Apply pending embark orders so cargo is aboard before any shooting. Embarked land still occupies the carrier's hex. The port does this at the start of `TurnCombat.Resolve`, with `BoardingRules.Apply`: each seat's rows in the order sent, each checked again on the state after the rows before it, so a row that is no longer legal does nothing.

### 4.0a Missile launches (pre-move positions)

After embark, and before air strikes, `resolveMissileLaunchPhase` fires every pending launch. A human launch comes from `pending_missile_launches`. A commander's launch comes from `OwnerTurnOrders.missileLaunchOrders`. Each missile launches at most once. The target must be on the map, inside `missileReachSet` (the memoized `gridDisk`), and explored for the owner: any `player_hex_intel` row counts, including `seen_state = 'stale'`. With fog off, every hex counts as explored. The missile's own hex is in range. A launch during a battle is not accepted.

The missile is deleted when it launches. It is not added to the removed-unit lists that raise `unit_destroyed`. Infrastructure damage and any based air destroyed by an airport hit are filed as a missile strike, ahead of air-strike removals.

### 4.1 Air strike phase (pre-move positions)

Using the **current** (pre-movement) positions:
- Build air strikes: for each air unit with a strike order, identify the target hex and target type (units, urban hex, airport, or seaport).
- Resolve all air strikes. Apply hits to targets (§4.9). Evaluate counter-fire against each striking air unit. Remove eliminated units and destroyed infrastructure. Process strikes in deterministic order (by striking air unit's base hex H3 index ascending).
- Air units destroyed during this phase do not execute their own strike if they haven't been processed yet.

**One action per turn:** An air unit may strike, drop, or ferry, and only one of those. An explicit strike drops the ferry and the drop. An explicit drop drops the ferry. A generated strike does not replace an explicit ferry or drop.

**Air drop:** `resolveAirDropPhase` runs after air-strike transport losses and before the ranged-fire list is built. The air unit stays on its airport. Every embarked infantry unit lands on a land hex within strike range, including a hex another side occupies. There is no attack roll against the defenders. Units on that hex may shoot the air unit down the way they counter an air strike. The reference gave that shot a raw number, so it always hit; the port rolls a normal die for each defender that can shoot, until one hits (Reference Bugs Fixed in the Port, item 3). If one hits, all of that infantry is lost and never lands. With step losses on (§4.9), each defender rolls and each hit costs the air unit one step; an air unit that survives lands its infantry whole, and only a destroyed one loses it. Anti-air dice join `airStrikeDiceRolls` with `kind: 'antiAir'`. Strategic infantry does not shoot (`getRange` is 0). Armor does. In a battle, a drop covers the footprint, a cell fortified by the other side is illegal, and a drop onto an enemy cell is fought in that beat's melee if both remain. Tactical infantry can shoot a drop down.

An AI seat's air operation supplies the ferry and the drop for that air unit. Ready adds one of those orders and replaces any other strike, ferry, or drop already stored for the same unit. The air unit holds fire for the rest of the operation.

### 4.2 Ranged phase (pre-move positions)

Using the **current** positions, after air strike casualties:
- Build ranged attacks: for each unit with range ≥ 1 (armor, naval — **not** air). Each (attacker hex, defender hex) is a ranged attack.
- Resolve all ranged engagements. Apply hits (§4.9). No melee yet.
- An explored enemy fortified hex that holds no units is also a legal ranged target (`validateRangedAttack`). There is no return fire. DEFEND standing orders and the tempo sweep still look only at enemy units, so they do not fire at that empty hex on their own.

**DEFEND standing orders (strategic):** Each turn, a unit holding a DEFEND order automatically issues one ranged attack (armor/naval) or one air strike against enemy units (air only, `targetType: units`) at the closest enemy within weapon range, measured from the unit's **current** hex — including while still marching toward its defend post. Infantry has no strategic ranged attack and does not auto-fire. Explicit human pending orders override standing-generated attack rows for the same unit id. A DEFEND unit never chooses a unit of a side in its owner's `holdAutomaticFireAgainst` list (`readHoldAutomaticFireAgainstSeatIds`, `appendNearestLegalEngagement` in `src/main/tools/nearestLegalEngagement.ts`), and `engageEnRoute` fire on a march skips those sides too.

**Defend posts.** `refreshDefendPostProgress` sets status `holding` when the unit is on its post and `en_route` with a route back when it is not. When no route back exists, or the route planner returns an empty path because the unit is already as close as it can get, it moves the post to the center of the unit's own hex and sets `holding`, so the unit holds and fires where it stands. Air defenders stay where they are and are not rewritten. The stored next step is the move Best Options treats as this turn's departure. The human map does not draw that walk-back.

`assignOrder` refuses a defend post the unit has no route to (`defendPostRouteProblem`) with `Defend post is out of reach for this unit: <reason>`, as it refuses a march with no route. It uses the same route options as the walk-back. Air units, land units aboard a ship, and a post on the unit's own hex are not checked. A ship given a post on land is accepted when the route planner can bring it to the nearest water, because the walk-back does the same.

For an AI commander, `moveDefendPostsToExplicitMoveDestinations` moves the defend post to the destination of a validated explicit move that leaves the current post, unless that same response assigned or cancelled the unit's standing order. Air defenders are left as they are.

**DEFEND standing orders (tactical):** Tactical beats generate no standing-order attacks. A sub-unit whose strategic parent carries a DEFEND order fires through the tempo sweep, like any other sub-unit with no attack order: ranged (non-air) or an air strike (air, `targetType: units`) at the closest enemy it has a legal shot at (`collectTacticalTempoAttacks`). The commander's own attack rows are kept. A sub-unit never fires on its own at a side in its owner's `holdAutomaticFireAgainst` list (see **Tempo sweep** below).

**Tempo sweep:** After player and model orders are merged, `collectTempoRuleAttacks` (strategic) / `collectTacticalTempoAttacks` (tactical) adds one legal attack for each unit that can fire and was not already ordered. Units with a `hold_fire` standing order are skipped. Model or human orders beat standing orders, which beat the sweep. The port's sweep (`TempoRuleAttacks`) takes the units of the seat in state order, treats a unit that is embarked or already ferrying like any other, and stores the picks of the standing orders (leaving out a pursuit's) and of the sweep with the plan. Neutral's orders are built only while Neutral has a unit, so a standing order of a unit that left Neutral stays in the table, as in the reference. In a battle, the sweep of an AI side's draft (`RangedTargets.WithTempo`) gives no strike to an air sub-unit that the draft orders to ferry or drop, so it ferries or drops as ordered (Reference Bugs Fixed in the Port, items 13 and 14).

The sweep never chooses a unit of a side in the seat's `holdAutomaticFireAgainst` list, on the world map or in a battle. A world-map hex that also holds a unit of an unlisted side can still be picked, by the sweep, DEFEND, or `engageEnRoute`, and the hits can fall on listed units there. An attack the commander ordered against such a side is kept, and return fire and melee are unchanged.

The sweep is engine behavior, and an AI commander is told about it only through the `holdAutomaticFireAgainst` texts, chiefly the paragraph of `buildHoldAutomaticFireAgainstParagraph`. When the list changes, a stored world-map plan drops the attacks the engine chose that now reach only listed sides (`repickStoredPlanAttacks`).

### 4.3 Apply ground and naval movement

Move every ground and naval unit that has a movement order to its destination. Positions are now final for ground and naval units. Friendly stacking is legal. An **enemy**-occupied cell is legal contact (move/melee).

**Head-on contact.** Before any unit moves, the engine compares every side's moves. When units of two different owners would trade hexes, so that one ends where an enemy started and that enemy ends where the first started, neither move happens as ordered. Every unit moving between those two hexes, of any owner, takes part. A 50/50 roll seeded from the match seed, the turn, and the two hexes (`createHeadOnInitiativePicker` in `src/main/headOnInitiative.ts`) picks one of them. Units moving out of that hex stay in it, and units moving into it complete their moves. The hex then holds both sides and fights in the melee phase (§4.6), which can pause for the melee intercept as usual.

Only exact trades count: paths that cross partway, and rings of three or more hexes, still move as ordered. The rule is `resolveHeadOnContacts` in `src/shared/headOnContact.ts`. A unit destroyed before movement does not take part.

### 4.4 Cargo sync (after ferry)

Embarked land units that did not receive an independent move are moved to stay with their carrier. `syncEmbarkedLandToNavalHex` follows a naval unit or an air unit. Both theaters run ferry **before** cargo sync, so infantry aboard an air unit arrives at the ferry destination. A drop clears the assignment before that sync, so landed infantry is not pulled back.

### 4.5 Ferry movement (post ground/naval movement)

For each air unit with a ferry order:
1. Check the destination airport: is it still owned by the air unit's player, and is the airport still intact?
2. **If yes:** The air unit relocates to the destination airport.
3. **If no:** Ferry aborts. If the origin airport is still owned and intact, the air unit stays. If the origin is also lost, the air unit is destroyed, and infantry aboard it is destroyed with it.

A ferry whose destination is the air unit's current hex is rejected (`Air unit is already based at that airport`). Resolution skips that order, so the unit is not moved and is not destroyed. A group ferry to an airport where only some of the selected air units are already based still proceeds for the others; the units already there are left out of the order.

Strategic ferry is a chain of the owner's intact airports (`findAirportFerryRoute`). Each hop is at most 4 hexes, or 2 into snow when the weather bonus is on and the unit lacks the snow tag (§4.9). The path is the origin, the intermediate airports, and the destination. Neighbors are ordered by `<` on the H3 string. Tactical ferry is one hop between intact airport cells in the footprint and does not search that chain.

A destination that is missing, wrecked, or on a neutral border is `Destination airport is not intact`. A destination another side controls is `Destination airport must be controlled by unit owner`. No chain is `No chain of your airports stays within ferry range.`

An unreachable ferry stays when the origin airport is still intact and owned, and deletes the unit when that origin is gone. Infantry aboard follows a completed ferry and is deleted with the air unit when that ferry deletes it.

### 4.6 Melee phase (post-move positions)

Using the **post-movement** positions:
- Build melee combats: each hex that has units from two or more sides is one melee engagement. An air unit on that hex takes part. Infantry embarked on an air unit does not. Ship cargo on open water does not. Ship cargo on a coast does.
- If a contested hex is eligible, the engine may **pause** here for a melee-intercept dialog (Fight tactical battle / Ignore and resolve strategically). See §12.1.
- Resolve remaining same-hex combats in a deterministic order.
- Two sides in one hex: the side with the lower participant id rolls attack values and the other rolls defense values. Three or more sides: every unit rolls once, the first side in the shuffled order rolling attack values and the others rolling defense values. Each side then assigns its hits one at a time. A hit picks an enemy side at random, weighted by how many of that side's units are not yet casualties, and goes to that side's next unit (§4.9), which it removes unless step losses are on and the unit has a hit to spare. Hits left after every enemy unit is gone are lost. One side left holds the hex, unless any fortification remains: `resolveStrategicControlAfterCombatAndMovement` does not change the controller while `fortifiedCount` is above 0, including when movement enters an empty fortified hex. Knockout still sets the hex to Neutral (`NEUTRAL_OWNER_ID`). Otherwise the hex stays contested.
- **Siege.** After that melee, a hex that had no melee this turn, still has a fortification, and holds units of exactly one player who is not the controller is a siege (`runSiegeRolls`). Each unit that rolls in combat rolls its attack once. Each hit strips one fortification, and the rolls stop when none remain. Two or more non-controller players do not siege, even when the melee that just ended leaves only one of them. A siege hex is listed with the melee hexes, so its dice play back with melee.

### 4.7 Resolution ordering and determinism

This order ensures: cargo is aboard before shooting; missile launches resolve first, then air strikes; ranged attacks resolve when targets are still where the player aimed; movement is applied only after ranged resolution; ferry validation uses post-movement ground truth. Casualties are applied immediately after each engagement.

With step losses on, the end of the turn adds weather attrition (§4.9) and then repair after control changes and the check of air bases, and before production (§2.2).

Within each phase, process engagements in a **deterministic order** (attacker/defender hex H3 index ascending). With a single game seed, replay is deterministic. The head-on contact roll (§4.3) has its own seed and draws nothing from the combat RNG, so it never changes a combat die.

### 4.8 One round per phase

- Air strike phase: each striking air unit rolls once. Counter-fire depends on target type (see §8).
- Ranged phase: each eligible attacker rolls once per eligible target hex. **Return fire:** a defending unit returns fire only when it could legally plan the reverse shot at that attacker hex (planning parity). Each eligible defender rolls once (**attack** value).
- Melee phase: one round of rolls, then apply hits. In a two-side melee, the side with the lower participant ID rolls **attack** values and the other side rolls **defense** values. Participant IDs are random, so which side rolls which is random each resolution and does not depend on who moved in; `estimate_combat` averages both cases ([ai-tools.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ai-tools.md)).

No "continue or retreat." If both sides remain in the same hex after melee, they fight again in the **next** turn's resolution.

### 4.9 Hit and casualty rules

- **Roll:** One die per unit (d20, result 1–20). Each roll draws once from the seeded game RNG (`createCombatDieRoller` in `src/main/combatDice.ts`). The roll site also records the face and hit number for the playback dice chips (§13.1) without drawing again, so showing dice never changes a result (`rollCombatDieAgainst` in `src/main/combatDiceRecording.ts`).
- **Hit:** For **attack** (including return fire), hit if `roll ≤ min(17, max(2, attack − weather penalty − target cover) + origin bonus + tech attack bonus)`. For **defense** (melee only), hit if `roll ≤ min(17, defense + origin bonus + tech defense bonus)`. The weather penalty, cover, origin bonus, and tech bonus are each 0 unless the rules below apply (`attackHitThreshold` and `defenseHitThreshold` in `src/main/combatHitThresholds.ts`).
- **Floor and cap:** The floor of 2 applies after penalties and cover and before the origin and tech bonuses, so a shot keeps at least a 10% chance and a qualifying unit gets its full bonuses. The cap of 17 means a roll of 18, 19, or 20 always misses.
- **Return fire (ranged phase):** A defending unit returns fire only if at least one attacker hex is a legal reverse shot under planning rules. **Strategic ground** (infantry/armor/naval): strategic ranged range + H3 grid distance. Infantry strategic range is 0, so infantry never returns fire on the strategic map. **Tactical ground:** tactical ranged baselines with terrain caps and mountain LOS (same as direct-fire validation), including infantry. **Air** in the ranged phase: strike-planning rules — intact airport at base, and on the strategic map within air strike range of the attacker hex; in a tactical battle, airport only (engagement hexes are already in footprint). In a battle the airport is read from the enclosing hex's airport count at the moment of the shot, not from the air unit's own cell, so an air unit on a rubbled cell still returns fire while any airport of the hex stands. Air-strike phase counter-fire (§8) is separate and still has **no** range-to-base check.
- **Fortification soak:** Before a casualty is chosen, a hit that would destroy one of the hex controller's units (with step losses on, any hit on one, §4.9) strips one fortified cell instead (`absorbHit` in `src/main/gameActions/fortificationCombatLedger.ts`). That applies to ranged fire, return fire, melee, and an air strike against units. Units that do not belong to the controller are never soaked, and neither is anti-air or infrastructure counter-fire. The combat RNG draws an extra value only when a fortification is actually stripped. When none remain, the hit goes to a unit as below.
- **Hits and steps (step losses on):** With the option off, one hit destroys a unit. With the step losses option on (`MatchSettings.StepLosses`, a rule of the port that the reference does not have), infantry and air take two hits, armor and naval three, and a missile one (`UnitStrength` in `AgentWars.Core/Strength/`). A unit stores the steps it has lost, and a hit raises them by one. A unit with no hits left is destroyed as below. A damaged unit moves, sees, carries and fights as a whole one: its attack, defense and cargo slots do not change, and its cargo is unharmed until the carrier is destroyed. A new, raised or Neutral unit starts whole, and a unit keeps its damage when it changes owner.
- **Who takes a hit:** The casualty order picks the type: lowest printed defense first, then infantry, armor, naval and air, with missiles last. Among the units of that type, the hit goes to the one with the most hits left, and ties keep the order of the stack (`CombatHits`). This applies to ranged fire, return fire, melee and an air strike's hit on units. A fortification soaks a hit before any unit does, damaged or whole.
- **Casualty assignment:** When a side receives N hits, remove N of its units using **lowest defense first**. Ties: **infantry → armor → naval → air**. In a hex with three or more sides, those hits are spread across the other sides by the weighted draw in §4.6, and the same order chooses the unit inside the side that was drawn. A soaked hit does not advance that casualty.

#### Origin bonus and terrain bonus (optional)

Two new-game dropdowns, **Origin bonus** and **Terrain bonus**, each offer Off, Default, and High, and start at Default. A match saved before levels existed plays at Default. Each dropdown is set independently. When a unit qualifies where it stands at the moment of a roll, it adds that bonus's amount to its attack or defense value for that roll (hit if `roll ≤ value + amount`). The number of dice never changes.

| Level | Added to a qualifying roll |
|---|---|
| Default | +2 |
| High | +4 |

The highest printed attack is 10, so origin alone reaches 14, under the cap of 17. The highest defense hit number from origin alone is 11.

- **Origin bonus (strategic and tactical):** the unit's area id equals the place id where it rolls. On the global map that id is the country name, matched by the canonical name and not by code. On a regional map that id is the origin-unit id. On the strategic map, a hex's place id is the majority value among its tactical cells: the country name on the global map, or the origin id on a regional map. Ties go to the value that sorts first. A hex with no counted cells has no place id. In a battle, a cell's place id is that cell's own value, the same one used for unit births. So on a regional map a unit gets the bonus on the hexes that belong mostly to its own area, and not anywhere in its country (`HitNumbers.OriginBonus` reads `GameMap.MajorityAreas`). The reference compared the unit's area with the hex's majority country, so the bonus never applied in a regional map's strategic fights (Reference Bugs Fixed in the Port, item 1).
- **Terrain bonus (tactical only):** the unit's birth terrain kind equals the cell's effective terrain kind. Urban and rubble are flags, not kinds, and never affect the match. The strategic map ignores this flag.
- **No stacking:** a unit that qualifies on both counts adds only the larger of the two amounts. For example, country High and terrain Default add 4.
- **Who qualifies:** a unit without a recorded origin never qualifies. A missing birth area skips the country test. A missing birth terrain skips the terrain test. Tactical sub-units use their parent unit's origin.
- **Where a unit stands:** air strikes and ranged fire use pre-move positions; melee uses the melee hex or cell. An air unit is judged at its base, whatever it strikes. Cargo shares its carrier's position.
- **Rolls that change:** ranged fire and return fire (including standing-order defend fire), both melee rolls, air strikes on units and on infrastructure, air-strike counter-fire by defending units, and tactical ranged fire at infrastructure.
- **The origin bonus does not change:** infrastructure's fixed counter-fire, every casualty sort and air-strike victim pick (they keep the printed defense values), movement, ranges, enter costs, ferry range, sub-unit counts, and production. The terrain bonus leaves the same things alone, except for the battle movement step below. Weather, below, is a separate option.
- **Terrain-bonus movement (tactical only):** while the terrain bonus is Default or High, a unit may enter one cell of its birth terrain category that the §12.4 table bars it from, unless that category is water. The entry uses the rest of the beat's movement points, and the unit stops on that cell. The next beat it may march on normally or make another such entry. Armor born on mountains, wetlands, or arctic terrain gets this step. A naval unit gets it only when born on wetlands, and only into wetlands. Infantry never needs it, because the table bars infantry only from water. Air does not march. Embarked cargo moves on the carrier's naval row and gets no step of its own.
  - Only the terrain-kind bar is lifted. Every step the existing rules price stays a normal step at its usual cost, so a road or rail through mountains still lets armor cross several cells in one beat. Urban cells, rubble, and the naval rule against stepping from one land seaport cell to another keep their own rules, and a naval unit never makes this entry onto a seaport cell.
  - A march uses these entries only when they arrive in strictly fewer beats than the best route without them. On a tie, the usual route stands. The rule is `terrainBonusMarchCategoryFor` in `src/shared/terrainBonusMarch.ts`; the route choice is `preferFasterTerrainBonusMarch` in `src/shared/tacticalMarchBeatSearch.ts`. Ready movement, hover previews, Best Options, and the battle tools all plan through it.

`estimate_combat` uses the same effective values. `assess_unit`, `assess_hex`, the briefing Unit Status table, and the AI combat rules paragraph report the bonus only while a flag that applies in that mode is on ([ai-tools.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ai-tools.md)).

#### Weather bonus (optional)

**Weather bonus** is a new-game dropdown offering Off, Default, and High, and starts at Default. The starting month is beside Game size. The dialog opens on a random month, and the player can pick another month or draw again. A global turn is one month, shown as `November, Year 3`. A regional turn is one week, shown as `November 22nd, Year 1`, and the match starts on the 1st of the selected month in a leap year. The year advances when that start month comes around again. February has 29 days in Years 1, 5, 9, and so on, and 28 days otherwise. Weather changes when the date enters a new month. Every beat of a battle stays on that date and uses the weather of the enclosing hex. The date is shown whether or not this bonus is on.

Weather is Mild, Rain, Snow, or Heat, from a fixed monthly climate, not a roll. A month is snow when its mean temperature is at or below 0°C; otherwise rain when precipitation is at least 120 mm; otherwise heat when the mean is at least 23°C; otherwise mild. A hot wet month displays as rain and still counts as heat. Every hex, land or water, uses the mean of a 10-arc-minute box around its centroid. A hex the climate raster does not cover copies the nearest sampled hex within the search radius, and is mild all year when none is that close ([terrain pipeline](terrain-pipeline.md)).

A unit is tagged for rain, snow, or heat when its birth hex has that condition in at least 3 of 12 months. Mild is never a tag. At most two tags. When three qualify, the two with more months are kept; equal counts keep snow, then heat, then rain. Tags are shown in the order snow, rain, heat. No birth hex means no tags. Sub-units inherit the parent.

Penalties apply only to units that lack the tag. They never raise a printed stat. A match with no saved weather setting plays with the bonus off. A match saved before levels existed plays at Default. An unreadable start month is January. Turn 1 of a January match is January, Year 1. On a regional map that is January 1st.

| Rule | Default | High |
|---|---|---|
| Weather that slows untagged armor | snow, rain | snow, rain, heat |
| Weather that slows untagged naval | snow | snow, rain |
| Strategic movement when slowed | 1 hex | 1 hex |
| Tactical point budget cap when slowed | 2 | 1 |
| Armor ranged attack in snow or heat | -3 | -5 |
| Air strike when base or target is snow, rain, or heat the unit lacks | -3 | -5 |
| Infantry open-ground enter cost in snow or rain | 2 | 2 |
| Strategic ferry into snow | 2 hexes | 2 hexes |

- **Strategic movement** is always infantry 1, armor 2, naval 2, air 0, with the weather bonus off. At Default or High, armor and naval in weather that slows them move 1 hex. The weather is the hex the unit occupies now, so it can still enter a worse hex at full speed and is slowed on the next turn. Route and distance estimates use that same budget for the whole path.
- **Tactical movement:** in weather that slows it, armor's or naval's budget becomes the level's cap (2 at Default, 1 at High), then the lower of that and the existing forest or urban budget. A slowed unit's budget is never below 1, and a march always makes at least one cell of progress. Infantry's budget stays 2. Snow or rain raises the cost of entering open ground (plains, desert, wetlands, arctic, coastal) to 2. Roads, rubble, and urban costs do not change.
- **Attack:** armor ranged attack, including return fire and air-strike counter-fire, is lower in snow or heat by the level's penalty (3 at Default, 5 at High). An air strike is lower by the same amount once when the base or the target is snow, rain, or heat the unit lacks. The attack is at least 2 after the penalty and any cover, and before the origin and tech bonuses. High origin and High weather do not cancel exactly: home armor firing in snow ends at `max(2, 10 − 5) + 4 = 9`, one below its printed 10. Rain does not cut armor attack. Infantry attack is unchanged.
- **Unchanged:** defense, melee dice, casualty order, and tactical ferry. A strategic ferry into snow is 2 hexes instead of 4 when the unit lacks the snow tag, at either level.

`estimate_combat` uses the same attack thresholds. The turn line names the date whether or not this bonus is on. With the bonus on, the combat paragraph states the penalties for the chosen level.

#### Weather attrition (step losses)

This is a rule of the port; the reference has none. At the end of a turn, after control changes and before repair, when step losses are on and the weather bonus is Default or High, the weather of the turn being resolved can cost a unit a step (`AttritionRules` and `WeatherAttrition` in `AgentWars.Core/Strength/`). A unit rolls one d20 when all of these hold:

- It is infantry or armor, and its owner is a seat. Neutral never rolls.
- It is not carried by another unit.
- It is not a Veteran or Old Guard unit (section 15). Such a unit never rolls, so it draws no number.
- It has more than one hit left, so weather never destroys a unit.
- The weather in its hex is rain, snow or heat, and it has no birth tag for that weather.
- It is not sheltered. A unit is sheltered when its owner controls the hex and the hex has at least as many intact city cells as the map's naval build minimum (`MapRules.NavalMinUrbanCells`, 10 on the global map).

It loses one step when the face is at or below the threshold:

| Weather Bonus | Global Map (a Turn Is a Month) | Regional Map (a Turn Is a Week) |
| --- | --- | --- |
| Default | 10 | 2 |
| High | 20 | 5 |

Units roll in order of unit ID as ordinal text, from a random sequence of their own that is opened only when a unit is exposed, so attrition never moves a combat die. A host can change the weather bonus during a match, and attrition reads the level in force when the turn resolves.

#### Tech bonus (optional)

**Tech bonus** is a new-game dropdown offering Off, Default, and High, and starts at Default. It sits on the first bonus line, to the right of Origin bonus. A match saved with no tech row plays with the bonus off. A saved flag with no level plays at Default.

A unit's tier is fixed from the generated urban-cell count of its birth strategic hex, not from the live count after air strikes destroy urban cells. The Advanced cutoff is `advancedTechMinUrbanCells()`: 21 urban cells on the global map, and that map's manifest threshold when a regional map is loaded. That many or more is Advanced. Fewer, a missing birth hex, or an unloaded count is Basic. The tier does not follow the hex the unit stands on now, and it does not change when the unit moves. Tactical sub-units use the parent unit's birth hex.

| Level | Advanced attack | Advanced defense | Basic |
|---|---|---|---|
| Default | +2 | 0 | 0 |
| High | +2 | +2 | 0 |

The points are added after the floor of 2, in the same place as the origin bonus, and the cap of 17 still applies. Origin and tech are different bonuses and both apply. Real armor with High origin and High tech attacks at 16. Defense at High tech is the printed defense plus 2, so infantry and armor defend at 9 before any origin bonus.

- **Rolls that change:** the same attack rolls as the origin bonus, including unit counter-fire. High also changes melee defense.
- **Unchanged:** casualty order and air-strike victim picks (they keep printed defense), infrastructure counter-fire, movement, range, and production.

The unit-flag tooltip lists Tech for a Basic or Advanced unit, with that tier's icon and word. The world-hex tooltip and the single-hex build popup use that same icon and word for the tier of units the hex produces, from the hex's generated urban count, including after its cities are destroyed. The multi-hex build popup lists each selected tier once, Basic then Advanced, with that same icon and word.

A match with tech off omits the unit line, the world-hex line, and both build-popup lines. A hex that produces no units omits its line, and the multi-hex line is omitted when no selected hex produces units. A zoomed cell and a battle cell omit the world-hex line ([hex tooltips](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/hex-tooltips.md), [build popup](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/build-popup.md), [multi-hex build popup](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/multi-hex-build-popup.md)).

With the option off, the combat paragraph does not mention tech. With it on, `assess_unit` reports `techLevel`, `estimate_combat` reports effective values plus `techBonus`, and the briefing Bonus cell names the clause.

#### Terrain cover

Cover lowers the shooter's attack hit number based on the **target's** terrain. It is always on; there is no setting. Values live in `TERRAIN_COVER_BY_CATEGORY` and `URBAN_OR_RUBBLE_TERRAIN_COVER` (`src/shared/terrainCoverRules.ts`).

| Target terrain | Against ground and naval fire | Against air strikes |
|---|---|---|
| Forest | 2 | 1 |
| Mountain | 2 | 0 |
| Wetlands | 1 | 0 |
| Urban or rubble (battle cells only) | 2 | 1 |
| Everything else | 0 | 0 |

- **Applies to:** ranged fire at units and air strikes on units, on the strategic map and in battles. Cover is subtracted together with any weather penalty, before the floor of 2.
- **Never applies to:** melee, return fire, anti-air counter-fire, air strikes on infrastructure, battle ranged fire at infrastructure, and infrastructure counter-fire.
- **Shared by the target:** cover belongs to the target hex or cell, not to each defender. Every unit there shares it, including fleets and embarked cargo in a coastal hex whose main terrain is forest or mountain. It is applied once per shot, before hits are assigned by casualty order.
- **Strategic source:** the target hex's main terrain, `hexes.terrain_kind`, which is the dominant detail-cell kind stored at seeding and never changes during a match. A water-dominant hex is stored as `coastal` when `storedStrategicTerrainKind` says so: the land-mass record is occupiable by a land unit and `waterPct` is strictly below `STRATEGIC_LAND_MAX_WATER_PCT` (85). A hex on a named naval passage of a regional map (`naval_passages` in the manifest) is stored as `coastal` unless it is already water or coastal (`storedKindWithNavalPassage`), so ships can sail through a strait or canal that is mostly land.

  That label is fixed at seeding; an existing match is not relabeled, except that opening a save raises a saved passage hex to `coastal` when the pack stores it as coastal and the saved row is not already water or coastal (`reconcileSavedHexesWithFootprint`). That relabel never lowers a hex.

  The coastal label applies only to the strategic hex. Each tactical cell keeps its classified kind, so an open-water cell under that hex stays water in a battle (`buildTacticalOverrideRows`). A battle already in progress keeps the terrain captured when it started. The battle map and the battle-cell tooltip use that captured kind. A feature-override row, such as rubble, still updates that cell.

  A city hex also has cover 2 against ground and naval fire and 1 against air strikes. A rugged hex also has cover 2 against ground and naval fire. Each column uses the higher of the terrain cover and those values. The urban and rubble flags do not add cover on the strategic map.
- **Battle source:** the target cell's effective terrain kind (a cell without its own kind takes the battle hex's kind, as movement does), plus its urban and rubble flags. When a cell has both, the larger cover applies in each column.

`estimate_combat` subtracts the same cover from ranged attack values, and the AI combat rules paragraph always states it. Hex tooltips include that cover on the Effects line, with an up icon for 1 and a double up icon for 2, labeled Ground & Naval Cover and Air Cover. The effects tooltip names the cover source while aiming at covered units, and a ranged aim on that tooltip also shows the wipe chance, the chance at least one hit lands, and the chance of losing a unit ([hex tooltips](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/hex-tooltips.md)).

#### Reference odds

Single-roll hit chances, useful for checking tests and play.

| Situation | Hit number | Chance |
|---|---|---|
| Armor ranged, clear | 10 | 50% |
| Armor ranged, High origin | 14 | 70% |
| Armor ranged, untagged Default snow | 7 | 35% |
| Armor ranged, untagged High snow | 5 | 25% |
| Armor ranged, High snow and High origin | 9 | 45% |
| Armor ranged at a forest hex, clear / Default snow / High snow | 8 / 5 / 3 | 40% / 25% / 15% |
| Naval bombarding a forest coast | 5 | 25% |
| Air strike, untagged High weather | 5 | 25% |
| Air strike on units in forest | 9 | 45% |
| Battle infantry firing at an urban cell | 2 (floor) | 10% |
| Infantry melee defense, High origin | 11 | 55% |
| Melee, 1 armor attacking 1 infantry (average over roles): defender lost / attacker lost | — | 42.5% / 25% |

### 4.10 Elimination

When a unit is chosen as a casualty and the hit destroys it (every hit does, unless step losses are on, §4.9), it is removed from the map. No capture, no retreat step. If a naval unit or an air unit carrying cargo is destroyed, the embarked units are destroyed with it (see §9.4). The controller's units are not chosen while a fortification remains to soak the hit (§4.9). Control of the hex waits for the same condition (§4.6).

---

## 5. Detailed resolution flow (single resolution phase)

High-level flow: **embark → missile launches → air strikes → air drops → ranged at pre-move positions → head-on contact → ground/naval movement → ferry → cargo sync → melee at post-move positions** (strategic). Tactical beats omit missile launches, add air drops after air strikes, run head-on contact on each sub-unit's first-leg stop, and omit production.

Before positions are read, `prepareNeutralTransportsForTurn` (the port's `NeutralTransports.Prepare`, which runs in `StrategicTurn.Resolve` before the orders are merged) unloads a loaded Neutral ship that is already on a landing hex, or gives one that is not a march toward a landing. `buildNeutralTurnOrders` then adds Neutral's movement, ranged, and air orders from the omniscient snapshot. A caller cannot submit Neutral orders.

```
1. Set phase to resolution.
2. Get current unit positions (before any movement). Assign participant IDs.
3. Apply embark orders (`BoardingRules.Apply`, §4.0).
4. Missile launches (pre-move positions, strategic only):
   `resolveMissileLaunchPhase` fires every pending launch. See §4.0a and §8.6.
   A tactical beat has no missile-launch step.
5. Air strike phase (pre-move positions):
   Build air strikes from declared orders. Process in deterministic order
   (striking unit's base hex H3 index ascending).
   For each air strike:
   a. If striking air unit was destroyed by an earlier strike this phase,
      skip.
   b. Determine target type (units, urban hex, airport, seaport).
   c. For unit targets: air unit rolls attack (hit on roll ≤ 10 minus the
      target's air cover). If hit, assign casualty to target hex using
      casualty priority. Defending units with range ≥ 1 in the target hex
      return fire (roll ≤ attack value, no cover); no range-to-base check.
      Any hit destroys the air unit, unless step losses are on (§4.9).
   d. For infrastructure targets: see §8.3.
   e. Apply all casualties and infrastructure destruction immediately.
6. Ranged phase (pre-move positions, post-air-strike casualties):
   Build ranged attacks from declared orders, standing-order DEFEND rows,
   and the tempo sweep. Group by defender hex; process in deterministic order.
   For each ranged engagement (one defender hex D, set of attacker hexes):
   - All units in attacker hexes that have D in range each roll once,
     with D's ground-and-naval cover subtracted from their attack.
   - Return fire: defending units in D that pass planning-parity reverse
     reach each roll once (attack value, no cover).
   - Assign attacker hits to D; assign defender return-fire hits to attacker
     hexes (most units remaining, then lowest H3 index).
7. Head-on contact (§4.3): for each pair of hexes that two owners would
   trade, roll for the held hex and cancel the moves out of it. Then apply
   ground and naval movement orders.
8. Cargo sync (strategic): embarked land follows the carrier unless it
   received an independent move. Tactical: this step runs after ferry.
9. Apply ferry movement orders (destination airport owned and intact;
   else abort to origin, or destroy the air unit and infantry aboard it
   if the origin is also lost).
10. Melee phase (post-move positions):
   Optionally pause for melee intercept on contested hexes.
   Build melee combats: hexes that have units from two or more sides.
   An air unit on the hex takes part. Infantry embarked on an air unit
   does not. Process hexes in H3 index order.
   For each melee hex: order sides by participant ID; resolve one round
   (attacker rolls attack, defender rolls defense); assign hits by casualty
   priority. A hit on the controller is soaked by a fortification first (§4.9).
10a. Siege: hexes that had no melee, still have a fortification, and hold
   exactly one non-controller player. Each rolling unit rolls attack once;
   each hit strips one fortification (§4.6).
11. Post-melee air unit check: if an airport hex is no longer owned by the
    air unit's player, the based air unit is destroyed, and infantry
    aboard it is destroyed with it.
11a. Step losses on: control is resolved first, then weather attrition
    (§4.9) and repair in cities (§2.2), before production.
12. Production, then mercenary payroll and hires (§2.1), then the game-over
    check and knockouts, then clear pending orders, advance the turn, refresh
    fog, and set phase back to planning (strategic only). Production spends a
    queued fortification on one intact city cell and a credits item into the
    treasury (§2). Control, which is resolved before production, skips a hex
    whose `fortifiedCount` is still above 0.
```

No player input during steps 2–12 except the melee-intercept dialog at step 10.

---

## 6. Edge cases and clarifications

- **Stacking:** If multiple friendly units are in one hex, they all defend together in melee. When they attack (ranged or melee), each unit rolls. No stacking limit is assumed unless specified elsewhere. Friendly stacking is legal on both the strategic and tactical maps. Enemy-occupied cells are legal move/melee contact destinations.
- **Units that trade hexes:** They do not pass each other. Head-on contact (§4.3) puts both in one of the two hexes, picked by a seeded 50/50 roll, and they melee there. In a battle the comparison uses the cell each sub-unit's first leg stops on this beat.
- **Ranged vs. same hex:** A unit with range 1 or 2 can still participate in melee if it is in the same hex as the enemy. Armor in a hex with enemy infantry both (a) can be resolved in ranged phase as attacker against **other** hexes, and (b) participates in melee in its own hex. Each unit rolls at most once per phase for its declared action.
- **Coastal bombardment:** Naval at range 2 can target land units in hexes within 2. Armor in a land hex may attack naval units in an adjacent water hex (range 1). Infantry (range 0) cannot attack naval on the strategic map.
- **Multiple attackers on one hex:** When several hexes attack the same defender hex, resolve as one combined engagement. Assign defender return-fire hits to attacker hexes one at a time: most units remaining (ties: lowest H3 index); within that hex apply casualty priority.
- **Arbitrary number of players:** Participant IDs are assigned once per side. Melee with three or more sides follows §4.6. The map sets the maximum number of sides (§2 and [multiplayer-v1.md](multiplayer-v1.md)).
- **Line of sight / blocking (strategic):** Ranged and air strikes are not blocked by terrain or intervening units. Any enemy-occupied hex within the attacker's range is a valid target, and so is an explored enemy fortified hex that holds no units (§4.2).
- **Cover never blocks:** terrain cover (§4.9) lowers hit numbers but never makes a shot illegal.
- **Line of sight (tactical):** A mountain cell strictly between the shooter and the target blocks armor and naval shots. The shooter's cell and the target cell do not. Infantry is exempt. Air strikes and ferry are not blocked by mountains. The target cell still applies its cover. See §12.5.
- **Reproducibility:** A single RNG seed for the entire game so that replay is deterministic.
- **Air unit base capture:** If an enemy ground unit enters a hex containing an airport with a based air unit, that air unit is in the melee on that hex. If it is still there after melee and the hex is no longer its own, the post-melee check destroys it, and infantry aboard it is destroyed with it.
- **Air unit destroyed during air strike phase:** If air unit A strikes air unit B's airport and destroys it, and air unit B has not yet resolved its own strike (higher H3 index), air unit B is destroyed before it can act.
- **Multiple air units at same airport:** Multiple air units may be based at the same airport. A strike that hits that hex's airport destroys all of them, even when another airport cell remains.

  In a tactical battle the air units that an airport hit destroys are deleted at once. They are not on the list of parents that the battle destroyed and get no loss note, because that list holds only the parents that the battle phases delete themselves.
- **Ferry to occupied airport:** An air unit may ferry to an airport that already has air units. No stacking limit for air units at airports.
- **Self-strikes (scorched earth):** A player may order an air unit to strike their own infrastructure. Self-striking an airport with your own air units based there destroys those air units. Counter-fire rules apply normally.
- **Multiple strikes on same hex:** Multiple air units may strike the same target hex in the same turn. Each strike resolves independently. Two urban strikes on the global map destroy up to 18 tactical urban cells (9 per hit, capped at remaining). On a regional map each hit destroys that map's manifest count. Two strikes on the same airport hex each turn one airport cell to rubble on a hit. A strike that finds no airport cell left has no effect.
- **Air unit survival and territorial control:** The post-melee air check uses **hex ownership**, not enemy unit presence. If an enemy ground unit enters an airport hex during movement, territorial control changes immediately — even if that enemy unit is subsequently destroyed in melee — unless a fortification remains. While `fortifiedCount` is above 0, `setHexController` is not called for that hex, so the air unit's owner is unchanged. Recapturing an airport hex requires a separate ground action on a subsequent turn, after the fortifications are gone.
- **Two non-controller players in a fortified hex:** They fight as a normal melee. There is no siege that turn, even if the melee leaves only one of them (§4.6).
- **Knockout of a fortified hex:** The hex becomes Neutral and its fortifications stay. Neutral does not strip them by the knockout itself (§14.1).
- **A contested fortified hex:** Units fight, and the controller's losses are soaked (§4.9). The controller does not change while any fortification remains.
- **No interception in transit:** Air units executing a ferry order cannot be attacked during transit. The ferry is an instantaneous relocation.
- **Visibility (fog on):** Vision is a per-type H3 disk (`VISION_RANGE_BY_UNIT_TYPE`): infantry **1**, armor **2**, naval **2**, air **3** (measured from the unit's own hex), missile **0**. A missile does not reveal hexes. Unexplored hexes are never seen, and they do not show fortification walls or the fortified count. An explored hex shows those the same way it shows city and rubble. Explored-but-not-visible hexes show last-known terrain without current enemy units.

  Every seat, human or AI, is also told the current controller and fortifications of each explored hex, even out of sight, which is what the reference tells its AI commanders. Its own screen shows its human the controller only of hexes in sight and of home regions, and the port does not copy that ([multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views).

  Last-known enemy positions persist for `STALE_INTEL_TURNS` (2) turns, then drop. The marker's color is the owner stored on that report (`player_unit_intel.enemy_player`). When the report has no owner, the color follows the side encoded in the unit id.

  Each seat's own home-region hexes and the hexes that two or more homes share are always visible to it, in every scenario. Homes of seats that are out still count for the shared hexes. A hex that is only crossed by a move is explored with the turn as its last turn but is not visible. Fog can be turned off for a match; then every cell is visible.
- **hold_fire:** A standing order that suppresses both DEFEND auto-engagement and the tempo sweep for that unit until replaced. Omitting an attack is not the same as `hold_fire`. A missile is built with `hold_fire`, and that order cannot be cancelled. `hold_fire` silences one unit against every side, and `holdAutomaticFireAgainst` stops the automatic fire of every unit of a commander at the listed sides.
- **A missile alone against another side:** A hex that holds units of two sides is a melee hex, including when one side's only unit there is a missile. The missile does not roll (`unitTypeRollsInCombat`). The other side's units that do roll can still hit it. It is removed last on its side (`compareCasualtyOrder`).
- **Several missiles on one hex:** Each missile with a pending launch fires its own launch. They do not combine into one roll. In melee they still do not roll, and they are removed after every non-missile on that side.
- **Two seats hire the same unit:** Hire orders fill in one seeded shuffle after payroll. The first order that takes a Neutral unit leaves the other unfilled, and a reserved fee on the unfilled order is returned.
- **A loaded mercenary ship deserts:** The ship and every unit in its cargo become Neutral, including a regular unit of the same seat. `is_mercenary` is cleared in that same update.
- **Mercenaries aboard a regular ship:** They are not in a desertion draw. Their upkeep is forgiven. The treasury does not go below 0. A mercenary aboard a mercenary ship is part of that ship's group and deserts with it.
- **A raise meets hidden units:** The order was legal on what the seat could see. At resolution the true board is occupied, so the order is not filled, and any fee reserved for it is returned.
- **A deserter, a dismissed mercenary, or a rehire shares a hex:** A deserter or a dismissed mercenary that remains beside its former side's units, or a unit rehired into a hex that still holds another owner's units, leaves that hex with two owners. It fights in melee at the next resolution. Neutral units count as another owner.

---

## 7. Attack capabilities summary (strategic)

| Unit    | Range (hexes) | Can strike |
|---------|---------------|------------|
| Infantry| 0             | Same hex only (melee). |
| Armor   | 1             | Same hex (melee) or **any adjacent hex** (land or water). |
| Naval   | 2             | Same hex (melee) or **any hex at distance 1 or 2** (land or water). |
| Air     | 3             | **Any hex within 3 hexes of base airport** (air strike phase only). Can target units or infrastructure. Cannot participate in melee. |
| Missile | `missileRangeHexes()` (12 on the global map) | One launch at an explored hex in `missileReachSet`, including its own hex. Infrastructure only. It does not roll against units, and it does not launch in a battle. |

Tactical ranged baselines are larger; see §12.5.

---

## 8. Air operations and infrastructure destruction

### 8.1 Air strike vs. enemy units

An air unit with a strike order targeting an enemy-occupied hex resolves as follows:

1. The air unit rolls d20. Hit if roll ≤ 10 (attack value), less the target's air cover (§4.9): 9 against forest, urban, or rubble.
2. If hit, assign one hit to the target hex by the standard casualty priority (§4.9). A fortification of the controller soaks that hit first (§4.9). The air unit's roll still happens. Anti-air does not soak.
3. **Counter-fire:** Every defending unit in the target hex with **strategic** range ≥ 1 rolls d20; hit if roll ≤ that unit's attack value. Cover never lowers counter-fire. If any counter-fire roll hits, the air unit is destroyed, and the rolls stop at the first hit. With step losses on (§4.9), every defender rolls, each hit costs the air unit one step, and the rolls stop only when a hit destroys it. There is no range-to-base check.
   - Armor (range 1, attack 10): returns fire, hitting on 1–10 (50%).
   - Naval (range 2, attack 7): returns fire, hitting on 1–7 (35%).
   - Infantry (range 0): cannot return fire against air on the strategic map.
   - Air (range 3, attack 10): air units based at the target hex return fire, hitting on 1–10 (50%).
   - Embarked land units on a water hex: cannot return fire.

These §8.1 counter-fire rules use **strategic** range. In a tactical battle, defending sub-units with a tactical ranged baseline (including infantry) may counter-fire; see §12.5.

**Target selection:** Players order air strikes against "units" as a generic target type. Casualty priority assigns the hit automatically.

### 8.2 Air visibility

Each air unit grants its owning player visibility of all hexes within 3 hexes of its base airport. This visibility includes terrain, occupying units, build queues, and infrastructure status. It is continuous and does not require the air unit to take an action.

Air is **not** the only source of extended visibility. Ground and naval units see a disk of radius 1 (infantry) or 2 (armor, naval) around their hex. Air's 3-hex disk is still the largest.

### 8.3 Air strike vs. infrastructure

An air unit may target infrastructure at a hex within its 3-hex strike radius instead of targeting enemy units. The target hex may be enemy-controlled, neutral, or owned by the striking player. Three infrastructure target types exist. **Infrastructure counter-fire is the same whether or not the hex is occupied.** Units in the hex do not participate in counter-fire against infrastructure strikes.

Cover never applies to strikes on infrastructure or to infrastructure counter-fire. The fixed counter-fire numbers are `INFRASTRUCTURE_COUNTER_FIRE_THRESHOLD` in `src/main/combatDice.ts`.

**Target: Urban hex.** The air unit rolls d20, hit if roll ≤ 10. On hit, the strike picks that many tactical urban cells at random (`strategicUrbanCellsDestroyedPerHit()`, **9** on the global map, or that map's manifest value, or fewer when fewer remain). A pick that is fortified loses only `is_fortified`, stays a city cell, and still uses one of those picks. It is not counted in `changedRubbleCount`. An unfortified pick becomes rubble as before. Fortified cells are not preferred over the others (`replaceRandomTacticalFeaturesWithRubble`). Counter-fire: roll d20; the air unit is destroyed if roll ≤ 3 (15% risk). Infrastructure counter-fire is not soaked.

**Target: Airport.** The air unit rolls d20, hit if roll ≤ 10. On hit, one of the hex's airport cells is picked at random. An unfortified pick permanently becomes rubble, and every air unit based at the hex is destroyed immediately. A fortified pick loses only the fortification and stays an airport, so based air is not destroyed by that strip. A hex with more than one airport cell keeps an airport, and can still base and build air units, until every airport cell is gone (`applyInfrastructureDestructionEffects` in `src/main/gameActions/airStrikeResolution.ts`). Counter-fire: roll d20; the air unit is destroyed if roll ≤ 7 (35% risk).

**Target: Seaport.** The air unit rolls d20, hit if roll ≤ 10. On hit, one of the hex's seaport cells is picked at random. An unfortified pick permanently becomes rubble. A fortified pick loses only the fortification and stays a seaport. Once no seaport cell remains, the hex cannot produce naval units, and queued naval builds there are dropped (`pruneBuildQueueForInfrastructureState`). Naval units already at sea are unaffected. Counter-fire: roll d20; the air unit is destroyed if roll ≤ 3 (15% risk).

In a **tactical** battle, air may also strike strikeable infrastructure inside the footprint (urban, airport, seaport, or an active road/rail corridor that is not rubble), without the strategic 3-hex radius. A fortified cell in that footprint loses only its fortification. A margin cell is never struck.

### 8.4 Infrastructure destruction is permanent

Destroyed urban hexes, airports, and seaports do not rebuild. This applies globally.

### 8.5 Counter-fire summary

| Target type | Air attack value | Counter-fire source | Counter-fire threshold |
|-------------|-----------------|---------------------|----------------------|
| Enemy units | 10 (50%), less air cover | Each defending unit with range ≥ 1 in target hex rolls independently | Defender's attack value (no range-to-base check) |
| Urban hex | 10 (50%), destroys 9 tactical cells on the global map, or the regional manifest value | Ground defenses (fixed roll, unaffected by hex occupation) | ≤ 3 (15%) |
| Airport | 10 (50%) | AA defenses (fixed roll, unaffected by hex occupation) | ≤ 7 (35%) |
| Seaport | 10 (50%) | Seaport defenses (fixed roll, unaffected by hex occupation) | ≤ 3 (15%) |

With step losses on, a successful counter-fire roll of either kind costs the air unit one step, and destroys it only when it has no hit left (§4.9). Where §8.3 says the air unit is destroyed on a counter-fire roll, this applies.

The values in §8 are the printed values. With an origin bonus on (§4.9), a qualifying air unit's strike roll and a qualifying defender's counter-fire roll each add the bonus amount (2 at Default, 4 at High). An Advanced unit also adds its tech bonus (§4.9). Infrastructure counter-fire never changes.

### 8.6 Missile strikes

A missile does not roll to hit. Every flagged city, airport, and seaport cell in the target hex rolls its own d20. The cell is destroyed when the face is at or below `getAttack('air')` (10). A higher face leaves that flag. A fortified cell rolls once: a face at or below `getAttack('air')` clears `is_fortified` only, and a higher face leaves it. That cell is not added to the city, airport, or seaport counts in the strike sentence. Other units in the hex are unharmed. If any airport cell is destroyed, every air unit based at that hex is destroyed. Destroyed cells become rubble, and build queues are pruned the same way an air strike prunes them (`pruneBuildQueueForInfrastructureState`). Stripping a fortification does not prune the queue by itself.

The range is the loaded map's `missileRangeHexes()`: 12 on the global map, and `missile_range_hexes` from the regional manifest otherwise. Cost is ten times that map's infantry cost (`missile_cost`).

A missile that is knocked out to Neutral keeps `hold_fire` and does not launch.

---

## 9. Sealift and naval transport

Naval units can transport land units across water. Transport uses an explicit cargo assignment model. In the port every seat loads and unloads the same way, except that a move takes a unit off its carrier for an AI seat and not for a human one (§9.2, `AshoreRules.MoveUnloads`).

### 9.1 Cargo assignment

Each land unit has an `embarkedOn` field (strategic: `embarkedOnCarrierUnitId`; tactical: `embarkedOnSubUnitId`). The SQL column stays `naval_unit_id` and may name a naval unit or an air unit.

A carrier has cargo slots (`src/shared/carrierCargoRules.ts`). A ship has `NAVAL_CARGO_SLOTS` (4) and an air unit `AIR_CARGO_SLOTS` (2). Infantry takes `INFANTRY_CARGO_SLOT_COST` (1) slot and armor `ARMOR_CARGO_SLOT_COST` (2). A ship carries 4 infantry, 2 armor, or 1 armor and 2 infantry. An air unit carries up to 2 infantry and no armor.

A carrier accepts a land unit when it can carry that type and the slots used plus the unit's cost fit its slots. Cargo is packed armor first, then infantry, each in id order (`layoutCargoSlots`). Battle sub-units follow the same rule.

In the port, `CargoSlots` holds the slots, the costs, the layout and the refusal texts. `TransportHexes.CanBoard` and `TransportHexes.CanUnload` hold the embark and debark hexes below. They read the current seaport counts, so a destroyed seaport no longer serves a ship.

Air cargo never fights. Ship cargo still melees on a coast and sits out combat only on water. When the carrier is destroyed, its cargo is destroyed with it (§9.4).

An air unit debarks on the hex it occupies, with no port check. `disembark` then marches the infantry. A destination of the current hex unloads and stays. Neutral air with cargo unloads in place and defends. An air unit boards infantry on the same hex, one `embark` row per unit, and does not require a port.

A ship assignment requires the land unit and the naval unit to be in the same hex, and that hex must be a legal embark hex (`canEmbarkAtHex`): coastal unconditionally; a land seaport unconditionally when it has water or coast in or next to its hex (`hasSeaAccess`); naval-transit terrain with a seaport **only when that hex is controlled** by the embarking player.

Boarding orders are applied in the order given, so the last free slot goes to the first row. `BoardingRules.Check` holds the checks of one row, and `OrderRules` and `OrderMerge` keep the rows in the order sent.

Players can reassign cargo via the stack popup UI, which shows one dropdown per slot: 4 for a ship and 2 for an air unit. Choosing a unit in a slot replaces whatever is in that slot, an armor unit fills its slot and the next (the next slot shows that armor and is disabled), and an edit that would overfill the carrier is refused. The LLM assigns cargo via the order format.

The port has the slot edit without its UI: `SetCargoSlotEdit`, which every seat may send while it plans and `CargoEdits.SetSlot` applies at once. Loading a unit cancels its march and no other standing order, and unloading cancels nothing. The order format is `OrderSet.Boardings`, a list of `BoardingOrder`, and is open to every seat too. A boarding order does not cancel a march.

### 9.2 Embark and disembark

When a strategic turn becomes ready, after fog refresh and before the save, an AI seat's sea operation, a raid or a campaign lift, embarks ground units that have reached its muster port once its muster is ready (every troop and the ships they need are there, or the muster has timed out; see [hybrid-ai.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/hybrid-ai.md)).

At the timeout a raid sails only when the ships at the port can carry at least `SEA_RAID_TIMEOUT_MIN_SHARE` (75%) of its remaining troops and at least `OPERATION_MIN_GROUND_UNITS`; otherwise it is called off. A campaign lift needs only its own minimum and unloads cargo whose ship has reached the landing or the home port (`advanceOperationsAfterTurn`).

That is the start of the next planning window. A reply that launches an operation runs one advance before standing orders for the consult are expanded. A force already at the port embarks then, and those marches are in the plan the next Ready executes.

The tick an operation is launched replaces standing orders those units and ships already have. After that tick, a standing order that is not the one the operation assigned releases that unit. A strategic reply's own orders release those units as soon as the reply is applied. A standing order on a loaded ship releases the ship and the units aboard it, and those units stay embarked.

Auto-debark is unchanged: a movement order that leaves the carrier still unloads a non-human land unit at Ready. The port does this in `AshoreRules.UnloadForMoves`, which `HostedMatch.ApplyAiPlan` calls before it checks the rows. It unloads a unit only for a move that the check accepts, or for a hold on a hex where unloading is legal, so a refused move leaves the unit aboard. The reference took the unit off first and left it where the carrier was, also in open water (Reference Bugs Fixed in the Port, item 4).

Embark requires a legal embark hex as above. A land seaport with only land around it is not one, but ground units can still unload there.

Manual debark (via stack popup or sealift slot `(none)`) is permitted at any coastal or wetland hex, at any land seaport, and at a water seaport that the owner controls. An air unit debarks anywhere (§9.1). In a tactical battle the hex of the battle decides for a ship, as it does for boarding.

Embarked land units cannot receive independent human or tactical movement orders until manually debarked. A standing order does not move embarked infantry or armor and does not advance that order. `explicit_move`, `disembark`, and an air drop still unload.

At Ready, every side other than the human auto-debarks when a movement order leaves the carrier (`autoDebarkNonHumanLandUnitIfMovingIndependently`). The human must debark manually first. A loaded Neutral ship uses the landing rule in §14.1 instead of that auto-debark.

### 9.3 Embarked unit combat

The port decides who sits out a fight with `Cargo.SitsOut`.

Ship cargo can melee on a coastal hex and cannot use ranged fire while embarked. On a water hex it cannot fight at all. Infantry aboard an air unit cannot fight on any terrain.

### 9.4 Transport loss

A destroyed carrier takes the land units assigned to it (`Cargo` and `CombatLosses` in the port). A land unit that has already debarked is not assigned, so it stays.

- **Strategic.** `applyTransportLossForRemovedNavalUnits` deletes every land unit assigned to a naval or air unit removed by an air strike, a shot-down drop, ranged fire, melee, a ferry whose origin airport is gone, or `destroyAirUnitsWithInvalidBase`. A lost base lists that infantry with the removed air unit. The ferry delete removes the infantry from the match and does not add a playback row.
- **Tactical.** An air strike, a shot-down drop, and ranged fire do the same for a ship or an air sub-unit. The loss is recorded with that carrier's killers. Melee removes infantry embarked on an air sub-unit the melee removed, with that air sub-unit's killers. Ship cargo that fought in the melee is removed only when the melee itself removed it. A ferry that destroys an air sub-unit because the origin airport is gone also removes its infantry.

---

## 10. Optional extensions (later)

- **Multi-round melee:** Multiple rounds of melee in the same hex until one side is eliminated or a cap is reached.
- **Strategic terrain modifiers beyond cover:** Armor stop and strategic cover are live on both maps (§3). Tactical terrain modifiers are live (§12).
- **Infrastructure rebuilding:** If permanent destruction proves too punishing.
- **Turn replay.** Save and load are shipped. See [save-files.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/save-files.md).
- **AI-initiated tactical bail-out as a distinct order.** An AI-only battle uses the `exitBattle` flag in §12.8. A human battle has no model bail-out. The header control remains the player's.

---

## 11. Summary (strategic level)

- **A&A-style:** One d20 per unit, hit when roll ≤ attack (when attacking) or ≤ defense (when defending in melee). Attack is floored at 2 before any bonus; every hit number is capped at 17.
- **Terrain cover:** The target's forest, mountain, or wetlands (plus urban and rubble in battles) lowers ranged and air-strike attack (§4.9).
- **Origin bonus and terrain bonus (optional):** +2 (Default) or +4 (High) to that value for a unit rolling in its birth country; in battles, also on its birth terrain kind. The two never stack; the larger amount applies. In battles the terrain bonus also lets armor, and naval units born on wetlands, enter one cell of birth terrain they otherwise cannot enter, ending that beat there (§4.9).
- **Caps:** Small 12/8/8/6 infantry/armor/naval/air, scaled by game size. Global costs are 20 / 40 / 100 / 60. A fortification costs the same as one infantry unit (`fortificationCostPerCell`) and is not capped. A regional map uses the costs in its manifest.
- **Air strikes and drops:** Air units strike or drop from the airport they occupy (range 3). A ferry may hop any number of owned intact airports in the same turn, each hop at most 4 hexes. One of strike, drop, or ferry.
- **Infrastructure destruction:** Urban hexes, airports, and seaports can be permanently destroyed by air strikes and by missile launches. A pick that lands on a fortified cell clears the fortification and keeps the facility. No rebuilding.
- **Fortifications:** The controller's units are soaked one hit per fortification. Control does not change while any remain. One player alone in an enemy fortified hex sieges it. An empty explored enemy fortified hex is a legal ranged target.
- **Ranged:** Naval 2 hexes, armor 1 hex; infantry melee only on the strategic map. Return fire uses planning-parity reverse reach.
- **Fog:** Infantry vision 1, armor 2, naval 2, air 3. Stale intel lasts 2 turns.
- **Sealift:** Explicit cargo assignment. Fatal transport loss when the carrier is destroyed. A standing order does not move embarked infantry or armor. LLM opponent movement orders that do leave the carrier auto-debark.
- **WEGO:** embark → missile launches → air strike → air drop → ranged → movement → ferry → cargo sync → melee → siege; automatic casualty assignment; tempo sweep fires unordered legal shots unless `hold_fire`, never at a side in the owner's `holdAutomaticFireAgainst` list. A missile never rolls and is removed last. Production then fortifies queued cells.

---

## 12. Tactical game (optional battles at res4)

The tactical game is a separate combat layer. The battlefield is the enclosing strategic hex's own tactical cells plus three rings of neighboring tactical cells. Margin cells whose strategic hex is not on a regional map are not part of a new battle. A battle already underway keeps the cell list it was created with, and the terrain kind captured for each cell. The battle map and the battle-cell tooltip use that kind. A feature-override row, such as rubble, still updates that cell.

Units deploy on the original entry edge of the enclosing hex. They may move into the margin and end there. After the battle, strategic units still occupy the enclosing hex.

Infrastructure damage applies only to the enclosing hex's own tactical cells. A shot in the margin does not change any strategic hex's urban, airport, or seaport counts. A fortified margin cell blocks movement for every side but its owner (`tacticalFortificationOwnerByH3`) and is never struck or soaked.

Origin bonus uses each cell's country, or its regional origin area, including a margin cell. Weather is the enclosing hex's weather for the whole battle. While a tactical battle is in progress, the rest of the strategic map does not resolve. Tactical beats use the same WEGO model as the strategic game.

### 12.1 Triggering a tactical battle

Two entry paths:

1. **Planning-time magnifier.** During strategic planning, contested **explored** strategic hexes show a tactical-entry control on the map. Clicking it starts a battle for that hex (`startTacticalBattleForEnclosingHex`). The strategic turn stays in planning until the battle ends.
2. **Melee intercept.** During strategic resolution, if melee is about to resolve in a contested hex, the engine can pause and offer **Fight** (enter tactical) or **Ignore** (continue strategic melee). The enclosing turn remains in `resolution` until the intercept is answered and, if fought, until the battle ends.

The AI opponent does not choose whether to enter. If the human declines, standard strategic resolution applies.

In the C# core, `StrategicTurn.ResolveToMelee` stops the turn after the moves and returns a `PausedTurn`, `BattleOffers.For` works out the offers, and `StrategicTurn.Finish` opens the combat stream again with the same seed and the draws already made skipped, then runs melee and everything after it. Each hex is probed once, in candidate order, by placing its battle, even for a seat that does not offer battles. With battles off nothing is probed. When no hex is offered, `StrategicTurn.Continue` finishes the turn on its first combat stream, with the same result and draw log as `StrategicTurn.Resolve`, so only a turn that paused for an offer opens the stream again. Which seats are offered which hexes follows the battle options of the match (`HumanBattles`, `AiOnlyBattles`).

A battle starts in one of two shapes. The hex holds the human and exactly one other owner. That owner may be another seat or Neutral. `opposingPartyId` on the battle snapshot is that owner, and `leadPartyId` is omitted. Neutral sub-units hold their cells and fire through the tempo sweep. The other shape is a hex that holds exactly two AI seats. `leadPartyId` is the seat with the lower `seatOrder`, and `localeCompare` of the seat ids breaks a tie (`tacticalBattlePartiesForOwners`). `opposingPartyId` is the other seat. A hex with three or more owners is not a battle. An AI seat and Neutral are not a battle.

Both sides must be able to place at least one sub-unit or the battle does not start.

While a human seat is still playing, Ready does not offer an AI-only battle. Offer tactical battles still decides whether that human sees the list. While nobody is playing, Offer tactical battles is ignored. That is the ready pipeline's existing `observing` case: `human == null`, or the human seat is not active. The stored `ai_only_battles` row decides (`readAiOnlyBattles`). Start writes that row from the Game Options choice through `aiOnlyBattlesForRequest`: an omitted or unknown value is `balanced` (`DEFAULT_AI_ONLY_BATTLES`). A missing or unknown row on a match that is already running is `none` (`aiOnlyBattlesFromStored`, `STORED_AI_ONLY_BATTLES_WHEN_MISSING`). Changing the select does not rewrite a running match.

None offers no battle. Otherwise `buildAiOnlyBattleOffer` keeps a hex whose two parties are both active AI seats (`isAiSeatId` and `isSeatActive`) and that can place a sub-unit on each side. `selectAiOnlyBattle` picks one hex. Default (`balanced`) picks the pair whose tactical sub-unit ratio is nearest 1. Unbalanced picks the ratio farthest from 1. The ratio is the smaller count divided by the larger, using `tacticalSubUnitCountForOwner` and the §12.2 table. A tie uses the smaller absolute gap, then the lower hex id (`localeCompare`). Random hashes the stored `game_seed`, the strategic turn, and those hex ids sorted by `localeCompare`. The hash is FNV-1a with the same offset and prime as `tacticalSubUnitLayoutSeed32`. The beat's combat dice stay a separate draw. Every other contested hex resolves on the world map.

### 12.2 Unit multiplication

Strategic units entering the tactical battle are decomposed into sub-units on the res4 grid (`tacticalSubUnitCountForStrategicUnitType`):

| Strategic Unit | Sub-Units | Movement budget (flat terrain) | Ranged baseline (res4 steps) |
|---------------|-----------|----------------------------------|------------------------------|
| Infantry | 8 | 2 | 2 |
| Armor | 4 | 4 | 5 |
| Air | 3 | 0 (does not march) | entire footprint (cap 99) |
| Naval | 4 | 3 | 10 |
| Missile | 1 | 0 (does not march or fire) | — |

**With step losses on (a rule of the port),** a damaged parent brings the full number of sub-units of the table above, each with the hits the parent has left: a parent with one hit left brings sub-units with one hit left. The counts of an AI-only offer use the same table.

**Hits on sub-units (step losses).** With step losses on, a sub-unit takes as many hits as a unit of its type: infantry 2, armor 3, naval 3, air 2, missile 1. A sub-unit with more than one hit left loses a step and stays.

- **Who takes a hit.** The world map's rule of §4.9 holds: the casualty order picks the type, within a type the hit goes to the sub-unit with the most hits left, ties keep the battle's order, and a fortification absorbs a hit before any sub-unit does.
- **What damage changes.** Nothing but the hits left. A damaged sub-unit fights, moves and reaches as a whole one. Nothing is repaired during a battle, and weather wears nothing down.
- **Losses that are not hits** destroy outright: cargo that goes down with its carrier, a failed ferry, and air units on a destroyed airport.
- **Melee.** Every hit is applied before the next is assigned, and a damaged victim stays in the three-side draw.
- **Aircraft.** Each anti-air success costs an aircraft one step and the next defender still fires, until it is destroyed, in a strike and in a drop, where a carrier that survives lands its infantry. A successful counter-fire roll costs the striker one step, unless the strike already destroyed it.
- **What is told.** The beat records each step that left its sub-unit standing, and a watcher gets only those on hexes it sees. A commander whose sub-unit was only damaged counts it as the enemy having acted when the game decides whether to consult it again.

Sub-units inherit their parent's unit type for combat resolution. Each sub-unit fights as one unit in the A&A-style dice system (same attack/defense values as the strategic parent). A missile sub-unit is one unit, placed on its birth cell when that cell is in the battle core and passable (urban or rubble, otherwise a generic passable cell). It does not move or fire, and a consult whose only remaining sub-units are missiles is not called. Standing orders do **not** move sub-units during a beat; they can still generate DEFEND fire. A missile's order stays `hold_fire`.

### 12.3 Entry-side injection

Sub-units are placed on the enclosing hex's own tactical cells, at the edge corresponding to the direction from which the parent strategic unit entered that hex (`getPreviousStrategicH3IndexForUnit`). The three neighboring rings are extra ground, including behind that line, and units are not deployed there. A ring cell whose strategic hex is off a regional map's edge is left out. If a unit was already in the hex, placement uses a default edge. Road/rail corridors can allow infantry/armor to spawn on otherwise blocked cells. Urban and rubble cells are occupiable. Armor is blocked by mountains, wetlands, arctic, and water unless a transport override applies.

When the controller is the human or the opposing party and a core cell is fortified, missiles are still placed first, including on a friendly fortification. The controller's other sub-units then take the remaining fortified core cells, one each (`takeFortifiedCellForDefender`), before anyone else. No side, missiles included, is placed on a cell fortified by another owner (`placementPassableForSide`). A battle with no fortified core cell keeps the usual order. If every core cell the attacker can stand on is fortified by the defender, the attacker cannot be placed and the battle does not start.

### 12.4 Movement

Tactical movement uses a per-beat **movement-point budget** consumed as sub-units enter res4 hexes. Air sub-units do not march.

**Terrain enter-hex costs** (`tacticalEnterHexMovementCost`):

| Terrain | Infantry | Armor | Naval |
|---------|----------|-------|-------|
| Plains | 1 | 1 | — |
| Forests | 2 (slowed) | 2 (slowed) | — |
| Mountains | 2 (slowed) | ∞ (blocked) | — |
| Wetlands | 1 | ∞ (blocked) | — |
| Desert | 1 | 1 | — |
| Arctic | 1 | ∞ (blocked) | — |
| Coastal | 1 | 2 (slowed) | 1 |
| Water | ∞ (blocked) | ∞ (blocked) | 1 |

Water in that table is the cell's own kind. An open-water cell stays water when its strategic hex is stored as coastal, so infantry and armor cannot enter it and naval units can (`buildTacticalOverrideRows`).

**Origin budget modifiers** (`effectiveTacticalMovementPointBudgetForMarchLeg`):

- Infantry or armor whose **current** cell is urban or rubble: budget **1** this beat, not the type baseline.
- Armor whose current cell is forest: budget equals the **infantry** baseline (2).
- A non-air unit always retains at least 1 point.
- With the weather bonus on, the enclosing hex's weather applies after those terrain budgets (§4.9). In weather that slows it, armor's or naval's budget becomes the level's cap (2 at Default, 1 at High), then the lower of that and the urban, rubble, or forest budget, and never below 1. At Default, armor is slowed in snow or rain and naval in snow; at High, armor also in heat and naval also in rain. Infantry's budget stays 2. Snow or rain raises infantry's cost to enter open ground (plains, desert, wetlands, arctic, coastal) to 2. Roads, rubble, and urban costs do not change. The table above stays the printed costs.
- Entering an intact road cell costs half a point and an intact rail cell costs one third, for every terrain, for infantry and armor. The destination cell sets the rate (`1 / TACTICAL_TRANSPORT_ROAD_BUDGET_MULTIPLIER` and `1 / TACTICAL_TRANSPORT_RAIL_BUDGET_MULTIPLIER`). A unit may enter that cell from a neighbor that is not on the line, and may leave only onto terrain it can enter off the line or onto another intact line cell.
- Urban enter override: infantry/armor enter urban at 1 MP when the cell has no road or rail. Rubble with no road or rail still costs 2 MP. Rubble on a road or rail costs 1 MP where the unit could already enter, and does not open water for infantry or mountains, wetlands, arctic, or water for armor. Naval treats rubble as blocking land.
- Terrain-bonus movement: with the terrain bonus on, armor may enter one blocked cell of its birth terrain category, and a wetlands-born naval unit one wetlands cell, by spending the rest of the beat and stopping there (§4.9, "Origin bonus and terrain bonus"). The table above stays the printed costs. Steps those rules price keep that cost, so roads and rails stay fast. Such a route replaces the usual one only when it arrives in strictly fewer beats.

A destination beyond this beat's budget is **clamped** to the first reachable leg rather than rejected. When the planner cannot use the destination at all but a neighbouring footprint cell still closes on it, the engine may take that single step. Friendly stacking on that cell is legal. The human Ready path still clamps. An AI commander order is dropped instead when the shortened step is not the ordered cell, the sub-unit can shoot from its current cell, and the shortened step does not enter an enemy cell (`holdsShooterOnClampedMove`). A sub-unit whose only legal targets belong to sides in its owner's `holdAutomaticFireAgainst` list is not held, so its shortened step is applied.

A cell in `tacticalFortificationOwnerByH3` whose owner is not the mover is blocked (`fortified_cell`, hover text `FORTIFIED_CELL_BLOCKED_HOVER`). The mover may leave its own fortified cell. The record is written when the battle starts and when a beat ends (`withFortificationOwnersFromGameDb`), so a fortification stripped during the beat stays blocked until the next beat. Ferry uses the same block.

### 12.5 Ranged combat

At the tactical level, all unit types have a positive ranged baseline (`RANGED_RANGE_BY_UNIT_TYPE`):

- **Infantry:** 2 res4 hexes.
- **Armor:** 5 res4 hexes.
- **Naval:** 10 res4 hexes.
- **Air:** Strike or drop anywhere in the battle footprint (the strategic 3-hex radius does not apply). One air action per sub-unit per beat: a strike, a drop, or a ferry.

**Terrain caps and LOS** (`tacticalTerrainCombatModifiers.ts`):

- Forest, urban, or rubble on the **attacker's** cell caps **infantry and armor** to effective range **1**.
- A mountain cell strictly between the shooter and the target blocks **armor and naval** shots (`tacticalMountainLosBlockedState`). The shooter's cell and the target cell do not. **Infantry is exempt.** Air strikes and ferry are not blocked by mountains. The target cell still applies its cover. If no path can be derived, the shot is blocked (fail closed), except icosahedron face-crossing pairs which use a BFS fallback.
- Return fire uses the same range + LOS rules (planning parity).
- **Air-strike AA:** tactical infantry may counter-fire when an air strike targets their hex, because infantry has a positive tactical ranged baseline.
- Legal targets include enemy-occupied cells anywhere in the footprint, including a margin cell, **and** strikeable infrastructure (urban, airport, seaport, or active non-rubble road/rail) on the enclosing hex's own tactical cells. A margin city or road still slows movement and still gives cover. It is not a legal infrastructure target, and a shot there does not change a strategic hex. A fortified margin cell is never a target and never soaks.
- A fortified core cell absorbs one hit aimed at the controller's sub-units on that cell, for ranged fire and for an air strike against units (`createTacticalFortificationHooks`). The sub-unit stays, with all its hits, and `is_fortified` is cleared. The next hit is not absorbed. An attacker's sub-unit is never absorbed. Melee does not soak: two players cannot stand on the cell, so `runMeleePhase` is not given those hooks. Fire at the cell as infrastructure removes the fortification and leaves the city, airport, or seaport. Each absorbed hit is listed in that beat's report.

Ranged attacks use the same A&A-style dice as strategic combat. Casualty assignment follows the standard fixed priority. With the origin bonus or the terrain bonus on, a unit on a cell in the area where it was built, or on a cell whose terrain kind matches its birth terrain, adds 2 (Default) or 4 (High) to its rolls there (§4.9, "Origin bonus and terrain bonus"). That area is its birth country on the global map and its origin area on a regional map. An Advanced unit adds its tech bonus on top (§4.9, "Tech bonus").

**Terrain cover in battles:** a shot at units on a forest, mountain, wetlands, urban, or rubble cell takes that cell's cover (§4.9, "Terrain cover"). The attacker-cell range cap above and the target-cell cover are separate rules and can both apply to one shot. Cover never applies to ranged fire at infrastructure. Infantry firing at an urban cell drops from 3 to the floor of 2.

**Tactical ranged target selection:** When standing-order or draft ranged rows are expanded from strategic parent units to tactical sub-units, targets must resolve to **enemy-occupied (or strikeable-infra) res4 cells** that pass tactical range and mountain LOS — not the res1-centroid footprint anchor. Sanitization re-targets invalid opponent draft rows to the closest legal enemy cell before dropping them. Naval may bombard adjacent land sub-units when range and LOS allow.

### 12.6 Tactical turn structure

The tactical game uses **WEGO** simultaneous resolution — the same model as the strategic game. Each beat:

1. **Planning:** Both sides issue movement, ranged, air strike, air drop, ferry, and sealift orders. The LLM is consulted at most once per beat under event-driven policy. An AI-only battle consults each of its two commanders at most once. `tacticalTurnNumber` increments each beat.
2. **Embark.** In the port, a boarding that the beat's fire, a head-on stop or the opposing march makes impossible is dropped, and the beat goes on (Tactical Battles in the Port).
3. **Air strike phase.**
4. **Air drops.** The air sub-unit stays on its cell. Every embarked infantry sub-unit lands on a land cell in the footprint, including an enemy cell. A cell fortified by the other side is illegal. Each enemy sub-unit on the target that can fire at air rolls a d20 against its hit number, until the air sub-unit is destroyed (`BattleAirDrops`). With step losses off one hit destroys it, and with them on each hit takes one step. A shot-down drop destroys all of that infantry, and none of it lands.
5. **Ranged phase.**
6. **Movement phase** (first-leg truncation as in §12.4). Head-on contact (§4.3) runs first, comparing each sub-unit's start cell with the cell its first leg stops on this beat, for both sides. The roll's seed also includes the battle id and the beat.
7. **Ferry** (tactical air ferry is only between intact airport cells of the enclosing hex, not a neighbor airport in the margin, and not the strategic 4-hex airport hop). If the destination is illegal and the origin airport is gone, the air unit and infantry embarked on it are destroyed; if the origin is still intact, it stays. Infantry aboard a completed hop moves with the air unit and stays aboard.
8. **Cargo sync.**
9. **Melee phase.** An air sub-unit on a contested cell takes part. Infantry embarked on an air sub-unit does not. If the melee removes that air sub-unit, the infantry is removed with it (§9.4).
10. Casualties removed. Next beat, or battle end.

There is no production step in a beat.

An AI-only beat uses that same order (`applyAiOnlyTacticalBeat`). The opposing seat embarks before air. The lead seat moves, embarks, and ferries in the human seat's place. Each order is applied as that seat's own id.

### 12.7 Visibility

**Visibility in tactical battles is universal.** All sub-units on both sides are visible at all times regardless of terrain. There is no fog of war at the tactical level. The match's strategic fog setting does not change this. In the port this holds for the parties. A seat that watches without fighting sees through its own fog (Tactical Battles in the Port).

### 12.8 Ending the tactical battle

A tactical battle ends in one of these ways:

1. **Annihilation:** One side has zero remaining sub-units. The UI shows an annihilation result. Remaining strategic parents on the winning side are not run through the less-than-half pass (the bail-out eliminator skips when one side is already gone).
2. **Human voluntary exit:** The player clicks Exit Battle in the battle header. Remaining sub-units on **both** sides are mapped back using the **strict less-than-half** rule in §12.9. There is **no** extra dice-with-modifiers fight on exit. The LLM has no separate bail-out action.
3. **Failed start:** If placement cannot put at least one sub-unit on each side, the battle never begins.
4. **Quiet beats:** In an AI-only battle, a `quietBeatStreak` of `QUIET_BEATS_TO_END` (3) ends the battle. **The port changes this for a battle between two humans (by the user's decision):** it has no quiet ending and no AI-only limit, and ends when a side is wiped out, either player exits (the beat in progress is played first), or the beat limit between humans is reached (50 by default; see [multiplayer-v1.md](multiplayer-v1.md), Tactical Battles). A beat is quiet when no attack shot was rolled (a ranged shot or an air strike, not return fire or counter-fire), no anti-air die was rolled (so a drop that is fired on is not quiet), no melee was rolled, and no sub-unit moved closer to the enemy (`isQuietBeat` and `anySubUnitMovedCloser` in `src/shared/tacticalQuietBeat.ts`). A sub-unit moved closer when it changed cell and its distance to the nearest enemy sub-unit after the beat is smaller than before it. The count is taken after the phases run. A beat that is not quiet resets the streak to 0. A missing streak loads as 0. Both sides map back with the §12.9 rule.
5. **Commander exit:** In an AI-only battle, the battle ends on any beat when both commanders set `exitBattle`. One flag does not end it. Orders on that beat still resolve. Both sides map back with the §12.9 rule. The header Exit Battle control is a separate path: `endTacticalBattleSessionForTwoPartyVoluntaryExit`. It does not set `aiOnlyEndReason`.
6. **Beat limit:** In an AI-only battle, the battle ends after the beat that completes the match's limit (`ai_only_beat_limit`, `aiOnlyBeatLimitReached`). The check uses the beat number before the increment, so a limit of N ends on the beat that stores N+1, after that beat's orders resolve. Unlimited never ends a battle this way. A save with no row reads as Unlimited (`aiOnlyBeatLimitFromStored`). A new match stores the chosen limit, and omitting that field stores 30 (`aiOnlyBeatLimitForRequest`). Both sides map back with the §12.9 rule.

`applyAiOnlyTacticalBeat` checks these in order after the beat resolves: a wiped side, then the quiet streak, then the flags, then the beat limit. One party remaining is elimination. Both gone is mutual. A wipe wins even when both flags are also set. Elimination and mutual do not run the §12.9 pass. The session stays up until the result is left, so the snapshot still carries `aiOnlyEndReason`.

### 12.9 Mapping sub-units back to strategic units

After a **human voluntary exit**, and after an AI-only leave that still has a sub-unit on both the lead seat and the other seat, each strategic parent is destroyed when `survivors * 2 < baseline`, where baseline is the count placed at battle start (or the theoretical multiplication count on legacy snapshots). **Exact half survives.** Fewer than half is destroyed. The two-party pass is `endTacticalBattleSessionForTwoPartyVoluntaryExit`. It covers the header control, the quiet ending, the commander-exit ending, and the beat-limit ending. It skips when either party already has no sub-unit.

With step losses off, strategic units remain binary, alive or dead, as in the reference.

**With step losses on (a rule of the port),** the less-than-half pass does not run. Every way a battle ends, including elimination and mutual loss, instead sets the steps of each parent that has a sub-unit left:

- A parent with no sub-unit left was destroyed during the beats, as before.
- Otherwise add up the hits left of its living sub-units, plus the hits it entered with for each sub-unit that found no room, and read its hits left from this table (`BattleStrength` in `AgentWars.Core/Strength/`). The result is never more than it entered with.

| Unit Type | 3 Hits Left | 2 Hits Left | 1 Hit Left |
| --- | --- | --- | --- |
| Armor and naval | 10 to 12 | 7 to 9 | 1 to 6 |
| Infantry | — | 9 to 16 | 1 to 8 |
| Air | — | 5 or 6 | 1 to 4 |
| Missile | — | — | 1 |

So a unit whose sub-units took no damage leaves as it entered, and damage that destroys no sub-unit can still cost a step. A battle wears a unit down and never removes it while a sub-unit survives.

On annihilation, the empty side's parents are already gone with their last sub-units; the surviving side's parents remain.

### 12.10 LLM play at the tactical level

When the AI plays a tactical battle, the LLM receives a tactical briefing: full visibility, res4 operational map, unit status, Best Options for this beat, and the same WEGO order envelope minus strategic-only tails (no `assign_order`, production, or memory writes).

In an AI-only battle with the talk stage on, the briefing also shows each commander its own agreements with the other side, which it cannot change in battle, and from the second beat the game's count of last beat's attack shots and melee (`buildBattleTruceText`). The count leaves out return fire and anti-air, and the prompt says so. In a match that offers no agreement kind, the briefing keeps the count and shows no agreement (`sideAgreementsShownInBattle`).

Standing orders do not move sub-units. Each commander in an AI-only battle is consulted at most once per beat, the lead seat first, then the other. A reply that sets `exitBattle` and carries no orders stays stored (`tacticalDraftAlreadyDecided`). Once `aiOnlyEndReason` is set, no further consult starts for that battle. See [ai-commander-prompts/tactical-prompt.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ai-commander-prompts/tactical-prompt.md).

---

## 13. Display (animation)

### 13.1 Strategic resolution animation

During the resolution phase, the client animates so that combat and death overlays stay on the correct units. Each stage lasts `RESOLUTION_STAGE_MS` (1.5 s).

While observing, with Sight cues and fog of war both on, a sight-cue stage plays before the air strike flights. It draws a line from each active AI seat's units to the hexes holding another owner's units that those units could see when the seat planned, using the vision radii in §6 (`VISION_RANGE_BY_UNIT_TYPE`). It is display only and changes no outcome (`buildSightCuesForReady` in `src/main/sightCues/sightCueReadyStage.ts`). The port builds it in `SightCueStage`, keeps the units each seat saw the turn before in `MatchState.SightCueMemory`, and sends the lines in `TurnPlayed.Sights` to an observer. An observer who views as one seat gets that seat's lines only, and nobody gets any while a human still plays. The option is in Game Options and on the Match tab of Settings ([ux/new-game-dialog.md](ux/new-game-dialog.md), [ux/settings.md](ux/settings.md)).

The port draws this stage only in the replay of an Electron recording ([ux/replay-panel.md](ux/replay-panel.md)).

A unit whose head-on move was cancelled (§4.3) does not glide. Until the Movement stage, every unit that moves this turn is drawn on the hex it left (`unitsAtPlaybackOrigins`). An air unit flying a strike or drop is drawn by that flight instead. The same placement is used after a melee-intercept choice and in a battle.

1. **Air strike flights** — Strike and drop flights draw those air units flying out. A launched missile draws a continuous line to the target in the same stage and is not drawn flying home. Every other mover is still on the hex it left.
2. **Air strike indicators** — Highlight at hexes where air strikes occurred and at the targets of launches. A launched missile stands on its target through this stage and the next, and is then gone. Infrastructure losses and based air destroyed by the launch are shown with the strike.
3. **Air strike casualties** — Red X at casualty hexes, missile victims included; infrastructure destruction indicators.
4. **Ranged lightning** — Yellow lightning at ranged combat hexes. Movers are still on the hex they left, except an air unit whose strike or drop flight is drawing it. Shot lines may be drawn from attacker to target.
5. **Ranged casualties** — Red X at ranged removal hexes.
6. **Movement** — Every unit that is still alive and whose move was kept glides from the hex it left to its destination, along the path resolution recorded (`buildReadyPlaybackMoves`). That includes a ground or naval march, an air ferry along the airports it flew, infantry carried by that ferry, and infantry or armor carried by a moving ship. A unit removed before movement does not move. A ferry that failed does not glide. The player's queued ferry line keeps its arrowhead until this stage ends (`ferriesHeldUntilMovementEnds`), then it is removed. A battle does not hold that ferry line.
7. **Melee lightning** — Yellow lightning at melee hexes, including a siege hex that holds only one side (§4.6). A unit that reached its destination is drawn there. A unit removed on its origin is still on that hex.
8. **Melee casualties** — Red X at melee removal hexes. Air units destroyed by base capture show destruction at their airport hex.

Air strike overlays complete before ranged overlays begin. Ranged overlays never "chase" moved units; melee overlays appear only after movement is complete.

A unit removed during the air-strike stage, including by anti-air or infrastructure counter-fire, stays through that stage's red X and is not drawn again, including on the flight home. A unit removed by ranged fire, including return fire, stays through the ranged red X and is not drawn from movement onward. A melee victim stays through the melee red X. It is drawn moving only when it dies on the march destination, and a death on the origin does not glide. An unknown casualty hex shows the unknown-battle marker and does not gain the removed unit's icon. A survivor on that hex stays.

Dice chips listing every die rolled in the air strike, ranged, and melee phases sit on top of every other playback layer. Each phase's chips appear with its lightning and stay up for twice the time from that lightning through its casualties, which can run past the other stages. They are not drawn on hexes that were outside the player's vision both before and after the turn. See [resolution-playback.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/resolution-playback.md).

### 13.2 Tactical battle animation

Tactical battle animation follows the same removal rule and the same pre-movement placement as §13.1. A sub-unit that moves stays on its start cell until movement, except an air sub-unit flying a strike or drop. A battle has no unknown casualty hexes. Movement uses interpolation between that battle's tactical hexes. Ranged fire shows directional indicators. Casualties use the same red X overlay. The same dice chips sit on top of every other playback layer, for twice the time from lightning through casualties, on the battle's tactical cells.

The tactical battle UI displays the battlefield from the opening of §12, with each cell's own terrain, road and rail overlays, and sub-unit markers. Airport and seaport marks are the enclosing hex's own cells. Exit Battle, in the battle header, triggers voluntary-exit mapping (§12.8).

---

## 14. Win conditions (live scenario)

The shipped scenario id is `region_vs_region`. Details: [region-vs-region.md](region-vs-region.md), which also covers how a match starts.

After combat, production, and control updates, `decideEndOfTurnOutcome` in `src/main/gameActions/endOfTurnOutcomeRules.ts` knocks out every active seat that meets any of these, and stores every reason that holds:

1. **Home control.** Other seats and Neutral together hold at least 80% on the global map (`GLOBAL_HOME_CONTROL_WIN_MIN_URBAN_SHARE`) or 90% on a regional map (`REGIONAL_HOME_CONTROL_WIN_MIN_URBAN_SHARE`) of this seat's home's original urban cells (`controlWinMinUrbanShare` on the loaded map). A home hex held by another seat or by Neutral is lost, and a hex with no controller counts for no one. Bombing does not lower the target. A home with no original urban cells, or a match whose classification cache is not loaded, uses the every-hex fallback: the seat is out only when every home hex is lost. A fortified hex still counts for its current controller until `fortifiedCount` is 0 (§4.6). The seat holding the most of the home is credited as `outBy`, and a tie goes to the earlier seat; Neutral is never credited.
2. **No city hexes.** The seat controls no strategic hex whose current `urbanHexCount` is greater than zero.
3. **Home cities destroyed.** The current urban sum of the seat's own home is zero.

Seats knocked out on the same turn share one place: one more than the number of seats still active after those knockouts. When one seat remains, that seat wins (`last_side_standing`). When the knockouts would leave no active seat, none of them are recorded. Those seats are ranked by city hexes (`rankSeatsByCityHexes`). Ties share a place, and several seats in first place leave no single winner. The match ends on both the global and the regional map. The reason is `mutual_elimination`, or `turn_limit` when this turn is also the stored turn limit.

The player picks the rule on either map. Deathmatch stores `last_side_standing` and a null limit (`victorySettingsForRequest`). It ends when one side remains, not at a turn count. Most city hexes at turn limit stores `most_city_hexes_at_turn_limit` and 20, 30, 40, 50, or 100 turns (`TURN_LIMIT_OPTIONS`), default 50 (`DEFAULT_TURN_LIMIT`), and ends at that limit even when seats remain. The seats still active are ranked by city hexes. Two-sided matches use these same rules.

A side with no remaining strategic units has not lost by that fact alone. The match continues, and that side can still build, until a knockout or the turn limit. Both home-region outlines stay visible on the map regardless of fog.

### 14.1 Knockout and Neutral

`applyKnockout` in `src/main/gameActions/knockoutConsequences.ts` runs for each seat knocked out on the turn, after the outcome is recorded. That seat's land becomes Neutral and its build queues and progress are cleared. Its treasury and its hire orders are deleted.

Its units become Neutral and keep their ids, and `is_mercenary` is cleared, so a mercenary becomes an ordinary Neutral unit. A missile receives `hold_fire` through `insertMissileHoldOrder` and does not launch. Every other unit receives a `defend` standing order on its current hex, so a garrison holds and fires. A ship that is still loaded keeps that `defend` only until the next turn's landing check.

The seat's standing orders, memory, callbacks, pending orders, consultation combat and loss rows, and fog intel are deleted. Its sea operations, operation offer, and operation event entry are cleared. Neutral does not build, and a Neutral-controlled hex accrues no production.

On later turns, Neutral garrisons hold and fire from those `defend` orders.

A loaded ship that is already on a landing hex unloads there: the cargo assignment is removed, and the ship and the cargo each receive `defend` on that hex. A landing hex is one where `canManualDebarkAtHex` is true for Neutral (native coastal, wetlands, a land seaport, or a water seaport Neutral controls). Otherwise the ship marches toward the nearest reachable empty landing hex, or toward an occupied one when no empty landing has a route, with `engageEnRoute`. A ship with no route is deleted with its cargo, and no report names them.

The port does this in `NeutralTransports`, where `ChooseLanding` picks the landing. A loaded Neutral air unit unloads where it stands.

Neutral infantry and armor take every empty hex they enter, including a hex they only pass through, except a hex that still has a fortification. A Neutral ship does not take a hex by sailing. Fortifications that were on a knocked-out seat's hex stay, and Neutral is then their owner.

## 15. The Service Record

The port keeps a record of what each unit has done. The reference has none. `MatchState.ServiceRecords` holds the records by unit ID, a unit with no entry has an empty one, and a missile has no service. `ServiceTracker` adds each resolved strategic turn to them, after control is resolved and the air units without a base are removed, and before weather attrition and repair. It draws no number. A destroyed unit's record goes with it, at the end of the resolution or battle that removed it, or of the next resolution for a unit removed during planning (`ServiceTracker.Prune` takes any unit removed after the tracker ran).

- **A fight** counts once per strategic turn, for a unit that did at least one of these: fired or was fired on in ranged fire, return fire included; took part in a melee; flew an air strike or an air drop; stood among the victims of an air strike on units.
- **A fight under fire** is a fight in which the unit was fired on (a defender of ranged fire, or an attacker that return fire could reach or did hit), took part in a melee, flew a strike or a drop against a hex that held a unit able to fire anti-air at it, or stood among the victims of a strike on units. A unit gets at most one a turn.
- **Not fights:** sieges, missile strikes, and counter-fire from a city, airport or seaport with no anti-air unit present.
- **Kills.** For each enemy unit that ranged fire, return fire or melee destroys, every surviving unit of the side that hit gains one. The air unit whose strike destroyed a unit gains one, an enemy air unit lost with its airport included. Cargo lost with its carrier gives none.
- **Hits taken** counts each combat hit that removed a step and left the unit alive. A step lost to weather is not a hit.
- **Farthest** is the greatest straight-line distance, in strategic hexes, between the unit's hex at the end of a turn and its birth hex.
- **Drops** counts each air drop in which the infantry landed.
- **Sealift** counts, for a naval unit, each land unit that left it on a hex other than the one it boarded at. Units board and land in planning too, so each land unit's carriage is compared with where it boarded at the start of the resolution and again at its end. Air carriers are not counted, because drops have their own count.
- **Sorties** counts each strike and each drop an air unit flew.
- **City cells destroyed** counts the city cells its strikes destroyed.
- **Rank** comes from fights under fire (`ServiceRanks`): Green for 0 or 1, Seasoned for 2 to 4, Veteran for 5 to 9 and Old Guard for 10 or more. A missile has no rank.
- **Benefits of rank** (`RankBenefits`), only with step losses on: a Veteran or Old Guard infantry or armor unit never takes a weather loss, and an Old Guard unit of any type with a rank is repaired at half price.
- **Honors** are named city hexes (`CityHexNames`), each earned once, newest first. Infantry and armor earn one when they stand on it, not aboard, at the end of a turn in which their side took control of it from another owner, Neutral included. An air unit earns one when its strike destroyed at least one city cell there.
- **Hire.** A mercenary raised in a hex is `Raised` (`HireFilling`). A unit hired back from Neutral is `HiredFromNeutral`, unless it was raised first (`UnitTransfer.ToSeat`). A unit keeps the rest of its record, so one that deserts and is hired again keeps everything.
- **Sides served.** The seats that owned a unit before it turned Neutral are kept in order, each once (`UnitTransfer.ToNeutral`). Neutral never counts.
- **Battles** (`ServiceBattleCredit`). A record changes only when a battle closes. Each surviving parent that had sub-units in it gains one fight and one fight under fire for the battle's turn, unless it already has them for that turn, and the steps that the battle took from it as hits. A battle that replaces a turn's melee belongs to that turn. A battle started during planning belongs to the turn being planned. Each parent destroyed in the battle gives one kill to every surviving parent of the other party. Cargo lost with its carrier gives none.
