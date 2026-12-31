# Execution Plan: Unit Upgrades

This plan builds three pieces of work on the branch `feature/unit-upgrades-1`, in this order:

1. **Three fixes from the owner's list** (`.spec/completed/2026-12/2026-12-30-feature-unit-upgrades-1-build-feature-changes.md`):
   - A click on a hex that holds the player's unit and any other unit opens the stack callout.
   - The stack callout shows a damage mark after each unit's name.
   - The unit tip's Strength line ends with the same damage mark.
2. **City blocks** (`.spec/completed/2026-12/2026-12-30-city-blocks-visual-spec.md` and its media folder):
   - One shared turn for the city blocks of each hex.
   - Rectangular blocks in warm concrete, with stepped tops on high blocks.
   - A street grid with a paved tint, which stays under rubble.
   - Pulsing clearance lights on the tallest blocks, on the world map and in battles.
3. **The unit service record** (`.spec/completed/2026-12/2026-12-30-unit-service-record-visual-spec.md` and its media folder):
   - Each unit remembers its fights, kills, hits taken, distance from home, drops, sealift, sorties, hire history and honors.
   - A Service section at the bottom of the unit tip shows the record.
   - Rank gives two benefits with step losses on: no weather losses for Veteran and Old Guard infantry and armor, and half-price repair for Old Guard units.
   - **The farewell lines in the turn report are dropped by the owner.** The turn report's loss lines stay exactly as they are. Ignore the spec's section The Turn Report, its acceptance check 21, its picture `service-loss-report.png`, and its document items for `doc/ux/reports-tab.md` and `doc/ux/notifications-and-feedback.md`.

Read all three source documents and look at every picture in their media folders before you start. The source documents are the requirements. This plan says how to build them in this repository. Where the plan and a source document disagree, the plan wins, because it carries the owner's later answers. Say so in your report.

**The promise that every phase keeps:** with step losses off, a match resolves to the same state as before this work, apart from the new service records themselves. No random number is drawn in a different order, and a match file saved before this work loads and plays on. With step losses on, only the two rank benefits change play.

## How To Work Through This Plan

Work one phase at a time, in order.

- Each phase ends at a state that builds with no warnings, passes its tests, and has its documents updated.
- **At the end of every phase, commit it to the feature branch and go on to the next phase without stopping.**
  - One phase is one commit, or a few when a phase is large.
  - The message describes the work. It never names a phase, a step or any other label from this plan (rule 12).
  - Do not push. A later stage pushes the branch and opens the pull request.
- **Every commit stages the decisions log**, `.spec/completed/2026-12/2026-12-30-feature-unit-upgrades-1-decisions.md`, with the phase's work.
  - The message ends with a `Decisions:` section. It lists the rows added to the log since the last commit, one bullet each, as `- [<Source>] <Decision> (<Reason>)`. If nothing is new, it says `Decisions: none new.`
  - The trailer line `Co-Authored-By: Claude <model> <noreply@anthropic.com>` comes last and names the model that commits.
- **Never stage these until the pull request stage**: this plan, `.spec/2026-12-30-build-feature-changes.md`, both visual specs and both media folders. The pull request stage moves them, with this plan and the decisions log, into `.spec/completed/2026-12/` and commits them there. The owner's list is archived as `2026-12-30-feature-unit-upgrades-1-build-feature-changes.md`.
- **Log each judgment call.** When you make a call that clarifies this plan or changes its direction, append one row to the decisions log before you commit.
  - A row holds the stage as your run names it, `Agent (<model>)`, the decision in one sentence and the reason in one sentence.
  - Write any `|` inside a cell as `\|`.
  - Append only. Never edit an earlier row, and never add a `User` row.
  - The log is committed, so a row never names a phase, a step or any other label from this plan.
- Each phase's report says what you changed, what you tested, every existing test you edited and why, and anything you decided.
- When something in the repository disagrees with this plan, the repository is right about what exists today and this plan is right about what the result should be. If you cannot reconcile the two, stop and ask before you commit that phase.
- **To stop and ask**, leave the phase uncommitted and reply with a `QUESTIONS` heading and a numbered list. Give each question a short title, the context the owner needs, and two to four options with your recommended option first. The phases already committed stay committed.
- Do not widen a phase. A problem you notice outside the phase goes in your report.
- Run only the targeted checks in **Checks In Every Phase**. Everything in **Left For The Later Stages** belongs to later stages: the whole solution, the `TwoProcess` tests, the Godot load check, starting the client, played matches, measurements and document pictures.

| Phase | What It Delivers | Needs |
|---|---|---|
| 1 | A click on a mixed hex opens the stack callout | None |
| 2 | The damage mark rule, its two new icons, and the mark in the callout rows | 1 |
| 3 | The damage mark in the unit tip's Strength line | 2 |
| 4 | City turn, rectangular footprints, warm concrete, heaps keep their own turn | 3 |
| 5 | Stepped tops on high blocks | 4 |
| 6 | Street grid geometry, as data | 5 |
| 7 | Street grid and paved tint drawn on the world map and in battles | 6 |
| 8 | Clearance light choice, timing and colour, as data | 7 |
| 9 | Clearance lights drawn on the world map and in battles | 8 |
| 10 | The service record type, held in the match state and kept in a match file | 9 |
| 11 | Combat notes of who fought, under fire or not, and what each air strike did | 10 |
| 12 | The record follows each strategic turn | 11 |
| 13 | The record follows owner changes and tactical battles | 12 |
| 14 | Rank and its two benefits | 13 |
| 15 | Records reach only the seats that may read them | 14 |
| 16 | The Service section of the unit tip, and the rank's effect on the client's marks and prices | 15 |
| 17 | AI commanders learn the benefits and the rank of their own units | 16 |
| 18 | A document sweep | 17 |

## Decisions Already Made

Do not reopen these. A row marked **Owner** is the owner's decision. A row marked **Planner** is a call the planner made, which the owner has accepted.

| Source | Decision |
|---|---|
| Owner | All three fixes, both visual specs, one branch, built in the order of the table above. |
| Owner | The callout drops the strength text (" 2/3") from a row once the damage mark shows. The unit tip and the Forces tab keep the numbers. |
| Owner | The tip reads "Strength: 2/3", then the mark, then "(repair N points)". |
| Owner | The check mark is the port's own icon, drawn in the style of `arrow_up.svg`, and is listed under Known Deviations. |
| Owner | Each city hex has its own turn, and the street lines are dark charcoal `#3A3C40` at 85%. |
| Owner | The street grid and paved tint are flat overlay meshes, like roads, clipped to each urban cell. Two shading differences go under Known Deviations: piece shadows darken them less than the ground, and the pale tint lies over snow and wet ground instead of under it. |
| Owner | Battles get clearance lights too: up to three per battle map, on the tallest blocks of the densest cells, coloured for the controller of the hex being fought over. |
| Owner | No farewell lines. The turn report does not change. |
| Planner | A lone unit of the player among other units opens the callout and is not selected. Shift-click on it still toggles it. This is the reference's behaviour (`mainMapInteractions.ts` at `v3.10.3`). |
| Planner | The port has no hover-planning gate on the callout today. This plan does not add one. |
| Planner | The Farthest and Hired rows name the birth hex by its city name, using one Core rule, and say "home" or just "Raised" when the hex has no named city. The Origin line, which names an area or country, is not used. |
| Planner | Rank and its benefits reach AI prompts only with step losses on. The benefits exist only then, and this keeps every exported prompt identical. |
| Planner | An observer always gets every unit's record, also while viewing as one seat. |
| Planner | The Night palette keeps its own block colour. The other palettes take `#CFC8BA`. |
| Planner | `doc/README.md` has no table of engine constants. The rank thresholds and the repair discount are written in `doc/combat-rules-v4.md`. |

## What To Build

This section is the specification, as settled with the owner. Each number lives in one place in the code, named in the phase that adds it.

### The Three Fixes

- **Click.** A plain click on a piece selects its unit only when the hex holds exactly one unit, of any owner, and that unit is selectable by this seat. A plain click on a hex that holds one selectable unit and any other unit, whether enemy, Neutral, allied or embarked, opens the callout, with the same delay as today, and selects nothing. Shift-click on a hex with one selectable unit toggles it, as today, whatever else stands there. The double-click path, Escape, right-click and the 250 ms delay do not change. The battle map uses the same `MapInput`, so it follows the same rule.
- **Damage mark.** With step losses on:

  | Steps Lost | Mark | Asset |
  |---|---|---|
  | 0 | Green check | `check_mark.svg` (new, the port's own) |
  | 1 | One red cross | `x_mark.svg` (already there) |
  | 2 or more | Two red crosses | `x_mark_double.svg` (copied from the reference) |

  With step losses off there is no mark. One rule decides the mark, and the callout and the tip both read it.
- **Callout row.** Origin flag, seat badge, the unit's name, the damage mark, then the attrition mark, the bonus icons and the toggle, as today. The row text is the name alone. A row gets a mark exactly where today it gets strength text, which is every row of a world map callout. A battle callout gets neither, as today.
- **Unit tip.** `Strength: 2/3`, the mark, then ` (repair N points)` for a damaged own unit.

### City Blocks

The visual spec is the requirement. These are the settled readings:

- **City turn.** One of −24°, −11°, +9° and +21° from north, where a positive angle is east of north. It is picked by a stable hash of the strategic hex ID alone. North is measured locally for each hex, through the map's frame, so the angle holds on every projection. A battle uses the city turn of the hex being fought over, with north measured on the battle frame.
- **Blocks.** Every block of a hex takes the city turn. The slot rules and the overlap test do not change, but each slot is tried at the city turn only, and the fallback is the cell middle at the city turn. The footprint is a rectangle that fits inside today's square: the long side is today's side, and the short side is 0.6 to 1.0 of it, from a hash of the cell. The long side runs along the turn or across it, also from a hash of the cell. High blocks have a stepped top: the full footprint up to 72% of the height, then 62% of the footprint, centred, to the top. Top colour `#CFC8BA`, except on Night, with today's ±8% shade per block.
- **Heaps** keep a turn of their own: today's per-cell hash turn, not the city turn. Their shapes, tilts and colour do not change.
- **Street grid and paved tint.** A flat overlay mesh over every urban cell of an explored hex, standing or lost, including cells with a city name, airport or seaport, and never on water.
  - It is clipped to each cell's real outline.
  - The grid is anchored at the middle of the strategic hex and turned to the city turn.
  - Line spacing is 0.5 of the hex's cell spacing, and line width 0.045 of it, never under 1 px while visible.
  - Lines are `#3A3C40` at 85% opacity, at full strength when the spacing is 6 px or more and gone at 3 px. The tint is `#D9D3C6` at 32% at every distance.
  - The mesh follows the terrain at every relief setting and sits a little above it.
  - It is drawn under hex edges, borders, walls, order lines, blocks, heaps, disks and pieces.
  - The colours are the same in every palette.
  - In a battle, the grid covers every cell that was urban at the start, rubble included, anchored at the battle hex's middle, with spacing 0.2 of the battle cell spacing.
- **Clearance lights.**
  - **Which blocks:** up to three per strategic hex, on the tallest standing high blocks, with ties broken by a hash of the cell. When a block is lost, the pick is made again.
  - **Colour:** the hue and saturation of the controlling side's map colour at 50% lightness. Neutral is the Neutral map colour treated the same way, which gives gray. A hex that no side controls, which has no entry in the view's controllers, takes the Neutral colour too (spec assumption 2). Lights show on explored hexes only, and a seat knows the controller of every hex it has explored.
  - **Look:** a bead 0.08 across, 0.045 above the roof. Around it a camera-facing halo 0.20 to 0.46 across, which follows the brightness. Lights are depth tested, unlit, cast no shadow and take no click.
  - **Pulse:** a period of 4 to 6 seconds and a phase, each from a hash of the cell. Brightness is `0.12 + 0.88 * w * w`, where `w = 0.5 - 0.5 * cos(2 * pi * (t / period + phase))`. With Reduce motion on, lights are steady at 0.70.
  - **Range:** full strength at 7 hexes across or fewer, falling in a straight line to nothing at 8 hexes across.
  - **Battles:** up to three per battle map, on the tallest standing cluster blocks of high-level cells, coloured for the controller of the battle hex. Sizes scale by the battle block scale. The range rule is the same function, fed with the battle camera: a battle cell is as wide as a strategic hex (`MapScale.CellSpanUnits`), so `WeatherZoom.HexesAcross` counts battle cells across, as the weather effects of a battle already do.
- **The "Urban blocks and rubble" switch** hides blocks, heaps, grid, tint and lights. Unexplored hexes show none of them.

### The Service Record

The visual spec is the requirement, without The Turn Report. These are the settled readings:

- **Where it lives.** A record is kept for each unit that is not a missile, in `MatchState.ServiceRecords`, keyed by unit ID. A unit with no entry has an empty record. Records follow the unit ID, which never changes, through owner changes, carriage and battles. A destroyed unit's record is removed at the end of the resolution or battle that destroyed it.
- **What counts.**
  - **A fight** is counted once per strategic turn, for a unit that did at least one of these:
    - fired or was fired on in ranged fire, return fire included;
    - took part in a melee;
    - flew an air strike or an air drop;
    - stood in the victims of an air strike on units;
    - had sub-units in a tactical battle.
  - **A fight under fire** is a fight in which the unit did at least one of these:
    - was fired on, return fire included;
    - took part in a melee;
    - flew a strike or drop against a hex that held a unit able to fire anti-air at it;
    - stood in the victims of a strike on units;
    - had sub-units in a battle.

    A unit gets at most one fight under fire per strategic turn.
  - **A battle's turn:** a battle that replaces a resolution's melee (chosen from the Ready list) belongs to that resolution's turn. A battle started from a marker during planning belongs to the turn being planned.
  - **Not fights:** sieges, missile strikes, and counter-fire from a city, airport or seaport with no anti-air unit present.
  - **Kills:**
    - For each enemy unit destroyed by ranged fire, return fire or melee, every surviving unit of the hitting side, as `CombatLedger.KillersOf` names them, gains one.
    - The air unit whose strike destroyed it gains one. An enemy air unit destroyed because the strike took its airport counts.
    - Cargo lost with its carrier adds none.
    - An enemy parent destroyed in a battle gives one to every surviving parent of the other party.
  - **Hits taken:** each combat hit that removed a step and left the unit alive, plus the steps a battle's write-back took from a surviving parent. Weather is not a hit.
  - **Farthest:** the greatest straight-line distance, in strategic hexes, between the unit's hex at the end of a turn and its birth hex.
  - **Drops:** each air drop in which this infantry landed.
  - **Sealift:** each land unit that left this naval unit on a hex other than the one it boarded at. A unit boards and lands in planning too (a cargo slot edit takes effect at once, an AI move takes a unit off its carrier, and Neutral's transports unload before the resolution begins), so the record's own boarding note is compared with the unit's carriage at the start of each resolution and again at its end. Air carriers are not counted: their drops have the Drops row.
  - **Sorties:** each strike and each drop an air unit flew.
  - **City cells destroyed:** the city cells its strikes destroyed.
  - **Honors:**
    - Infantry and armor earn a named city hex when they stand on it, not aboard, at the end of a turn in which their side took control from another owner, Neutral included.
    - Air earns a named city hex when its strike destroyed at least one city cell there.
    - Each hex is earned once. The newest is first.
  - **Hire:**
    - `Raised` for a mercenary raised in a hex.
    - `HiredFromNeutral` for a unit hired back from Neutral, unless it was raised first.
    - The seats that owned the unit before its present owner are kept in order. "Served N sides" counts the distinct seats among them and the present owner when that is a seat, so a unit that deserts and is hired back by the same seat has served one side. Neutral never counts.
- **Rank** comes from fights under fire: Green for 0 or 1, Seasoned for 2 to 4, Veteran for 5 to 9, Old Guard for 10 or more. A missile has no rank.
- **Benefits**, only with step losses on:
  - **No weather losses** for a Veteran or Old Guard infantry or armor unit. Such a unit never rolls for attrition, so it draws no number and shows no attrition mark.
  - **Half-price repair** for an Old Guard unit of any type with a rank: `(full + 1) / 2`.
  - The Benefit row leaves out "No weather losses" when the weather cannot take a step, which is when step losses are off or the weather bonus is Off.
- **Who reads a record.**
  - A seat reads its own units' records during a match.
  - An observer reads every record.
  - After the match ends, everyone reads every record.
  - AI commanders read only the rank of their own units, and only with step losses on.
- **Time served** is the view's turn number minus the unit's `FormedTurn`, in months on the global map and weeks on a regional map. A unit from a match saved before this work has its true time served and an empty record.

## Before You Start

### Read These First

1. `AGENTS.md` and every rule in `.cursor/rules/`. The ones that bite here:
   - **01, 04:** every new type and member gets the Purpose, When to use, Expected outcome and Exceptions comment that the code around it has.
   - **03:** test happy paths and essential failures. Never change a recorded or golden value.
   - **06:** one copy of each rule. The damage mark rule, the city turn, the rank thresholds, the benefits, the repair discount, the light timing and the street sizes each live in one place.
   - **09:** a file should stay at or under 600 lines and must not pass 1000. `AgentWars.Godot/Play/MatchMap.cs` is at exactly 600, `AgentWars.Godot/Terrain/InfraLayer.cs` at 595, `TerrainView.cs` at 565 and `AgentWars.Godot/Battles/BattleMap.cs` at 560. Add nothing to those four but a line that calls new code, and move code out first if even that would pass 600. `AgentWars.Host/Sessions/HostedMatch.cs` (593) and `AgentWars.Godot/Play/MapInput.cs` (585) are close too. Count before you edit any file.
   - **10:** at most 6 parameters. Group values in a small record when a method would pass that.
   - **11, 12:** see How To Work Through This Plan.
   - **13, 14** and `doc/naming-conventions.md`, **16** for Markdown, **17** for Godot C#.
2. `doc/architecture-v1.md`. Core, Host and Presentation never reference Godot. Only the host changes state. The Godot project holds no rules: every rule and number goes in Core or Presentation, and Godot only draws.
3. `doc/ux-specification.md`, The Interface Matches the Reference. Every visible difference from the Electron game goes under Known Deviations in the element's document, with its reason. The city look, the damage marks and the service record are not in the reference, so their reason is "a feature the reference does not have" or the owner's decision.
4. The completed plan `.spec/completed/2026-12/2026-12-29-feature-step-losses-and-weather-attrition-execution-plan.md`, sections What The Planner Found and its first two phases. It shows how a stored value, a format upgrade, a view member and the client's rebuilt state were added last time. This plan follows the same patterns.

### Checks In Every Phase

Run from the repository root, in PowerShell, starting with the first line:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Guardrails.Tests
```

Then run the test project of each project the phase changes:

- `dotnet test AgentWars.Core.Tests` when the phase touches `AgentWars.Core`.
- `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"` when it touches `AgentWars.Host`.
- `dotnet test AgentWars.Presentation.Tests` when it touches `AgentWars.Presentation`.
- When it touches `AgentWars.Godot`:
  - Run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` after the build. This gives every new `.cs`, `.gdshader` and `.svg` its `.uid` or `.import` file.
  - Then run `git status AgentWars.Godot`. Keep the generated files that belong to the files you added. Restore everything else Godot touched with `git checkout -- <path>`, and `AgentWars.Godot/Assets` in particular, except the new icons and their `.import` files.
  - Do not run `python tools/check_scene.py` and do not start the client.

Do not run the whole solution, the `TwoProcess` tests or a played match in a phase. Compare any failure with `.spec/known-test-failures.md` before you treat it as yours. Confirm that the build succeeded before you trust a test run.

Tests must last on a slow machine. No test may depend on a short time limit, a fixed wait, test order, a fixed port or another test's leftovers.

### Which Existing Tests May Change

An existing test may change only in these ways, and each phase's report names every test it edited:

- **A new required argument.** When a phase gives a constructor or method a new parameter, a test that calls it passes the value that keeps today's behaviour, and nothing else changes. One example is the count of every unit in the hex for `ClickInput`, equal to the selectable count in today's cases.
- **An owner-decided display change.** Tests that pin the following may expect the new value, and nothing else:
  - the callout row text (no strength suffix);
  - the Strength line (now with a mark);
  - the block colour of a daylight palette;
  - a block's yaw (now the city turn);
  - a heap's yaw (now its own turn).
- **The format and protocol numbers.**
  - A test that asserts the format version expects 11.
  - A test that uses 11 as an unknown version uses 12, and its name may say twelve.
  - A test that asserts the sign-in protocol number expects 5.
- **A pinned member list.** A test that lists the members of `OwnUnit` or `UnitBirth` may add `Service`. The test that pins `SeenUnit`'s members must **not** change: no record may reach `SeenUnit`.

Any other change to an existing test's expected value means the change is wrong. Fix the change, never the expectation.

### What The Planner Found

Read on December 30, 2026. Names and line numbers can drift, so confirm each before you rely on it.

#### Clicks And The Stack Callout

- `AgentWars.Presentation/Selection/MapGesture.cs`, `Click` (about lines 63-77), decides with `bool sole = click.SelectableInHex == 1`. `ClickInput` (`ClickInput.cs`) is `record struct ClickInput(bool SelectionEnabled, bool AimOn, bool HitCoin, bool Shift, int SelectableInHex)`. `ClickAction` is `Nothing, PickHex, SelectSoleUnit, ToggleSoleUnit, OpenCallout`.
- `AgentWars.Godot/Play/MapInput.cs`, `OnClicked` (about lines 446-495), builds the input from `pile?.Units.Count(IsSelectable)`. The battle map builds the same `MapInput` (`BattleMap.EnableInput`).
- Tests: `AgentWars.Presentation.Tests/Selection/SelectionTests.cs`, `ClicksFollowTheSelectionModel`.
- Reference at `v3.10.3`, `src/renderer/map/mainMapInteractions.ts` (about lines 817-891): a plain click sole-selects only when `unitsAtHit.length === 1`. With other units in the hex, the callout is scheduled and nothing is selected. A Shift-click with one selectable unit toggles it and opens no callout.
- `AgentWars.Presentation/Panels/StackCalloutModel.cs`: `Create` ends with `view.Settings.StepLosses ? model.WithStrength(map, view, viewer) : model`. `WithStrength` (about line 133) sets the row text through `StrengthText.After` and sets `WeatherMark` from `Exposed`, which runs `AttritionRules.IsExposed` on `PlanningState.From(map, view)` for the viewer's own units.
- `CalloutRow` (`Panels/CalloutRow.cs`): `record CalloutRow(BoardUnit Unit, string Text, SeatId? SeatFlag, bool HasToggle, bool IsSelected) { TipIcon? WeatherMark { get; init; } }`.
- `AgentWars.Presentation/Board/StrengthText.cs`: `Of` is used by `UnitBonusTips` twice. `After` is used by `StackCalloutModel` and `Forces/ForcesTabModel.cs`, which keeps it.
- `AgentWars.Godot/Chrome/StackCallout.cs`, `BuildRow` (about line 285): flag, seat badge, name `Label`, `AttritionMark` (a `TextureRect` of `TipPictures.IconSize` = 12), then the bonus icons and the toggle.
- Tips:
  - `TipIcon` (`Tooltips/TipIcon.cs`) has `Blocked` for `x_mark.svg` and no double cross or check.
  - `TipIcons.AssetOf` maps each icon to its file.
  - A tip line is a list of `TipRun(Text, Style, FlagCode, Icon, Seat)`. `HexTooltipLine.Labeled(label, value)` makes a bold label and the value runs.
  - `AgentWars.Godot/Chrome/TipTextWriter.cs` draws an icon run with `AddImage`.
- `UnitBonusTips.StrengthOf` (about line 107) builds the Strength text, and `UnitIdentity` (`record UnitIdentity(string Name, string? Formed, string? Mercenary) { string? Strength { get; init; } }`) carries it. `BonusesTip.IdentityLines` writes it as `Labeled("Strength", ...)`.
- Tests: `Panels/StepLossClientTests.cs` (`TheCalloutShowsStrengthAndTheExposedMark`, `TheUnitTipNamesStrengthAndRepair`), `Tooltips/TipIconsTests.cs`, `Panels/UnitBonusTipsTests.cs`, `Panels/PanelModelTests.cs`.
- Icons are in `AgentWars.Godot/Assets/Icons/`, each `.svg` with a committed `.import`.
- The reference's `static/status/x_mark_double.svg` at `v3.10.3` has a 24 by 24 view box with two cross paths, filled `#E53935` and stroked `#8E1C1A` at 1.2. Copy it byte for byte with `git -C ../agent-wars-public show v3.10.3:static/status/x_mark_double.svg`.
- Docs:
  - `doc/ux/selection-model.md`, lines 27-31: the click rules.
  - `doc/ux/stack-callout.md`, line 13 (when the callout opens), line 18 (the strength suffix), line 30 (the Strength line), and Known Deviations at line 68.
  - DocShots `stack-select-one`, `stack-select-several`, `unit-bonuses-armored` and `unit-origin` show these. They are retaken in a later stage.

#### City Blocks

- `AgentWars.Presentation/Board/UrbanSlots.cs` (248 lines):
  - `SlotSite(HexCell Cell, HexCell Hex, WorldPoint Center)` has `Width`, `Inradius`, `Border` and `LatticeTurn`. `SlotSquare(WorldPoint Center, double Yaw, double Side)` is the output.
  - `Candidates` (about lines 204-217) gives six turns per slot, from `HintPlacement.Unit($"{Cell}:{HintKind.Block}", 0, 2) * 2π` in steps of π/12.
  - `Choose` reserves a fallback `new SlotSquare(site.Center, site.LatticeTurn, site.Width)` for each site.
  - `Overlap` is a separating-axis test for squares.
  - `SiteOf` measures the nearest-neighbour distance between cell centres.
- `AgentWars.Presentation/Board/UrbanSpots.cs` (206 lines): `Prepare`, `Stands`, `Block` (height from `UrbanHeights.Block`, shade `(2u - 1) * 0.08`), and `Heap`, which today copies the block's yaw. The private record `UrbanCell(Cell, Level, Spot?)` keeps each cell. `Standing(hex, lost)` and `Fallen` give the spots to draw.
- `HintSpot` (`Surface/HintSpot.cs`): `(Point, Yaw, Scale, Shade)` with `Height`, `Width`, `Variant`, `StretchX`, `StretchZ`.
- `Surface/UrbanHeights.cs`: bands low 0.20–0.34, medium 0.40–0.70, high 0.80–1.20 of `WorldTop` 1.20. `Surface/HintLevels.cs` assigns levels.
- `AgentWars.Godot/Terrain/HintLayer.cs` (446 lines):
  - It draws one `MultiMeshInstance3D` per (column, row chunk, kind, variant).
  - `Place` scales a unit box by `blockWidth * Width * StretchX`, `Scale * Height`, `blockWidth * Width * StretchZ` after `Rotated(Up, Yaw)`, standing on `ground.HeightAt`.
  - `ShowBlocks` replaces the Block and Rubble spots of changed hexes.
  - `Hide(UnexploredIn(looks))` keeps unexplored hexes empty.
  - Meshes come from `HintMeshes.Of(kind, variant)` (`HintMeshes.cs`) and `HintMeshData.cs`, whose block is a unit box from y 0 to 1 with edge data for `hint_lined.gdshader`.
- Block colour today: the seventh entry of `Hints(...)` in `AgentWars.Presentation/Map/MapPalettes.cs` is `9A948A` on six palettes and `6A7380` on Night. The heap colour is `MapColors.Rubble` `907466`.
- The switch: `LookEffect.Blocks`. `LookSwitches.IsOn` and `LaunchedOff` live in `AgentWars.Godot/Terrain/LookSwitches.cs`. `MapScene.ApplySwitches` reaches each `ILookSwitchLayer`, registered with `AddLayer`. `MapLoader.cs` skips `UrbanSpots.Prepare` when the switch is off at launch. Reduce motion is `MotionSetting.Reduced` (`AgentWars.Godot/Chrome/MotionSetting.cs`).
- `AgentWars.Godot/Terrain/ground_line.gdshader` draws roads and borders as unshaded ribbons with `depth_draw_never`. It lifts each vertex with `height_at`, so lines follow the relief through the shared `height_scale`. `ALPHA *= 1.0 - hex_mark_cover(marks)` keeps them under hex marks. `TerrainView.RegisterLineMaterial` gives such a material the shared uniforms. This is the model for the street overlay.
- The terrain's water test is `smoothstep(0.45, 0.55, cover.r)` on the `cover` texture. `cover` is already among `GroundLineMaterials.SharedNames`. `RegisterLineMaterial` only registers a material for later updates, so a new material gets the current textures from `GroundLineMaterials.CopySurface`.
- The unexplored dots in `terrain.gdshader` (about line 57) already use the "full at 6 px, gone at 3 px" fade: `smoothstep(3.0, 6.0, spacing / fwidth(...))`.
- Draw order constants are in `AgentWars.Presentation/Map/MapDrawOrder.cs`, with Roads at −19, and `MapDrawOrderTests` guards them.
- Cell outlines are `HexGrid.Boundary(cell)` through the frame, and include pentagons. Tactical children are `map.Profile.Resolutions.TacticalChildrenOf(hex)`. "Urban at start" is `map.TacticalCells[cell].IsUrban`, which never changes.
- There is **no control colour wash** on the ground (`doc/ux/map-surface.md`, line 77). The spec's line about drawing over it has nothing to apply to.
- Battles:
  - `AgentWars.Presentation/Battles/BattleCityCluster.cs` places six blocks per urban cell, each with `Yaw = spot.Yaw + place * 0.9`.
  - `BattleGround.UrbanSpots` and `RubbleSpots` filter battle cells by `Urban`, `Rubble`, ports and water.
  - `AgentWars.Godot/Battles/BattleBlocks.cs` draws them at `HintKinds.BattleBlockScale`.
  - Battle cells carry levels: `BattleLoader` sets `UrbanLevels = TerrainLevels.OfUrban(map)`.
  - In a battle the surface cells are the tactical cells, and `BattleView.Hex` is the strategic hex fought over.
- Controller colours:
  - `MapBoard.MarksFor` gives `HexMarks.WallColor`, which is the seat's map colour, or `UnknownBorder` when the controller is unknown.
  - Seat map colours are in `AgentWars.Presentation/Style/SeatPalettes.cs`, with Neutral `141414`.
  - `view.Controllers` holds only the controllers this seat knows.
- Range: `AgentWars.Presentation/Map/WeatherZoom.cs` has `HexesAcross(distance, aspect)`. `MapWeather.Follow` shows how the client gets the camera distance and aspect each frame.
- Camera-facing glows: `CombatMarks.cs` uses a radial `GradientTexture2D` on an additive billboard quad, but with `NoDepthTest`, which lights must not copy.
- Tests: `Board/UrbanSlotsTests.cs`, `Board/UrbanSlotsMapTests.cs`, `Board/UrbanSpotsTests.cs`, `Battles/BattleCityClusterTests.cs`, `Surface/UrbanHeightsTests.cs`, `Surface/HintLevelsTests.cs`, `MapDrawOrderTests.cs`.
- Docs: `doc/ux/map-surface.md`:
  - lines 27-51: the hints, blocks, slots and battle clusters;
  - lines 272-276: Known Deviations;
  - lines 331-333: the edge lines and the switches.

  `doc/ux/settings.md`, lines 19-20 and 105: the MAP EFFECTS row tip, Reduce motion, and Known Deviations.

#### The Engine, For The Service Record

- `AgentWars.Core/State/MatchUnit.cs`: an immutable record. `FormedTurn` is the DOB. `IsMercenary` is wiped by `UnitTransfer.ToNeutral`. The ID never changes.
- `AgentWars.Core/State/MatchState.cs`: a record with `ImmutableSortedDictionary` members, for example `StandingOrders` keyed by `UnitId`. A new member follows that pattern.
- Creation:
  - opening units: `Scenarios/MatchSetup.cs`;
  - builds: `Production/ProductionPass.cs`;
  - raised mercenaries: `Mercenaries/HireFilling.cs`, about line 186, where the birth hex is the raise hex.
- Owner changes are in `AgentWars.Core/State/UnitTransfer.cs`:
  - `ToNeutral` is called by desertion (`Payroll`), dismissal and knockouts.
  - `ToSeat` is the hire back from Neutral, called only from `HireFilling`.
- `AgentWars.Core/Turns/StrategicTurn.cs`, `Complete` (about line 232): `ControlResolution.Resolve` gives `ControlChange(Cell, Owner? From, Owner To)`, then `ledger.State = controlled`, `InvalidAirBase.Remove`, `WeatherAttrition.Run`, `UnitRepair.Run`, `ProductionPass.Run`, `Payroll.Run`, `HireFilling.Fill` and `TurnLifecycle.FinishTurn`. `resolving` is the state at the start of the resolution. Do not hang new work on `TurnAftermath.Gather`, which runs only when led seats exist.
- `AgentWars.Core/Combat/CombatLedger.cs` holds the turn's facts:
  - `Losses` (`UnitLoss(Unit, Owner, Cell, LossCause, By)`), `Damage` (`UnitDamage`), `KillersOf`, `CarrierOfCargo`, `InfrastructureLosses`, `MissileDamage`, `Flights`, `Drops` (`AirDropRecord(Unit, Owner, From, Target, ReturnsToBase, Infantry)`), `UnitMoves` and `UnitsAfterMovement`.
  - `KillersOf` already names every unit of the hitting side for ranged fire, return fire and melee.
  - An air strike's kill has no striker in `KillersOf`, and an `InfrastructureLoss` has no striker. `KillersOf` feeds the AI's loss notes, so do not add strikers to it: that would change what a commander is told.
  - Shots are recorded per hex, not per unit.
- `AgentWars.Core/Combat/RangedFire.cs` (`Fight`), `Melee.cs` (`Duel`, `Free`), `AirStrikes.cs` (`AgainstUnits`, `AgainstInfrastructure`), `AntiAirFire.cs` (`Roll`, whose shooters are defenders with weapon range 1 or more) and `AirDrops.cs` (`Drop`).
- `AgentWars.Core/Strength/AttritionRules.cs`:
  - `IsExposed(map, state, unit, turn)` decides who rolls.
  - The client's callout mark calls it too, through `PlanningState`.
  - `WeatherAttrition.Run` draws one number per exposed unit, in unit ID order, from its own sequence.
- `AgentWars.Core/Strength/UnitRepair.cs` prices each step with `StrengthPrices.RepairPrice(rules, settings, type)`. `UnitBonusTips` and `Prompts/StrengthRuleText.cs` call that too.
- `AgentWars.Core/Battles/BattleEnd.cs`, `Close`: `WriteBackSteps` sets each surviving parent's steps. `Battle.DestroyedParents` lists the parents lost, and `Battle.Parties` gives the sides. `Close` has two callers in Host (`BattleRunner`, `SessionKeeper`).
- Battle timing. `Battle.StrategicTurn` is `state.TurnNumber` when the battle starts (`BattleStart.Place`). A battle chosen from the Ready list starts after `StrategicTurn.Finish` has run `TurnLifecycle.FinishTurn`, which adds one to the turn number, and a battle started from a marker starts during planning. Either way, its `StrategicTurn` is the number that the **next** resolution's `resolving.TurnNumber` will have. So a battle always closes before the resolution that shares its number, and both sides of the once-per-turn rule must check `LastFoughtTurn`. A Ready list battle is fought in place of the melee that the resolution **before** it left out (`battleHexes` in `StrategicTurn.Finish`), so its `StrategicTurn` is one more than the turn it belongs to.
- Carriage changes outside the resolution: `CargoEdits` applies a cargo slot edit at once during planning, `AshoreRules` takes an AI unit off its carrier when the plan is applied, and `NeutralTransports.Prepare` unloads Neutral's ships in `MergeOrders`, before `TurnLifecycle.BeginResolution` makes `resolving`.
- Distance: `AgentWars.Core/Geometry/HexLines.Distance(origin, destination)` returns `int?`. `HexRange.Distance` is null past 64 steps, so use `HexLines.Distance` and keep the old value when it is null.
- Map kind: `MapProfile.IsGlobal`. `GameCalendar.DateFor` counts months on the global map and weeks elsewhere.
- City names: `GameMap.CityNames` is keyed by **tactical** cell. No helper names a strategic hex's city. `Presentation/Names/CityNameTable.cs` and `Board/InfraMarks.cs` reach a hex's names through `HexGrid.Parent(cell, map.Profile.Resolutions.Strategic)`.

#### Storage, Views, Tips And Prompts

- `AgentWars.Core/Storage/MatchFileSettings.cs`: `FormatVersion = 10`, `OldestUpgradable = 8`. "Any later change to a table or a stored value raises it by one."
- `AgentWars.Core/Storage/MatchFileUpgrade.cs`: `FromVersion8` and `FromVersion9` arrays. `Apply` runs the arrays from the file's version and sets `user_version`, in one transaction.
- Side data lives in config groups (`IConfigGroup` in `AgentWars.Core/Storage/`, for example `Tables/SightCueConfig.cs`). Each writes keys into `game_config` and reads a missing key as the default. `Storage/ConfigGroups.cs` lists them.
- `StateFrames` (`Storage/Records/StateFrames.cs`) copies every table but five histories into each history frame, `game_config` included, so a frame written earlier simply lacks the new key.
- `AgentWars.Core.Tests/Storage/StoredStateCoverageTests.cs` fails until a new `MatchState` member varies across the samples in `Support/StoredStates.cs` and survives a write and a read.
- Version tests: `Diplomacy/DiplomacyConfigTests.cs` (around lines 118-119), `Storage/MatchFileUpgradeTests.cs` (`10L` at several lines, the version 9 sample helper, `VersionEleven...` tests), `Storage/FormatEightPlanKeysTests.cs` (around line 48), and the tests that read `MatchFileSettings.FormatVersion`, which need no change.
- Views:
  - `AgentWars.Core/Views/MatchView.cs`: `OwnUnit` (around line 163) with init members up to `StepsLost`, and `SeenUnit` (around line 233). `MatchViewProjection.cs` builds them. `AllSidesView.cs` builds the observer's view of every side, with no own units.
  - `AgentWars.Core/Views/UnitBirth.cs` and `UnitBirths.Of(map, state, view, gone, viewer)` are facts that travel beside the view, never inside it, for every unit the viewer sees and its last report's casualties. A seat gets its own and others' births. An observer of every side gets all of them. `SessionBroadcast` sends them with every view and at the match's end.
  - `AgentWars.Host/Sessions/BirthLedger.cs` calls `UnitBirths.Of`. An observer viewing as a seat gets that seat's view and births.
  - `AgentWars.Host/Replay/ReplaySteps.cs` (about line 76) calls `UnitBirths.Of` directly, for playback. `ReplayRequests.cs` picks `ReplayViewer.EverySide` for an observer and `ReplayViewer.Of(seat)` for a seated player. A playback frame's state has no `Result`, even after the match ended.
  - The births include units the last report destroyed, which are no longer in the state.
  - One socket line is at most 1 MiB (`SocketLimits.MaxLineBytes`), and views and births travel in it.
  - AI seats never get births.
  - Tests: `Core.Tests/Views/UnitBirthsTests.cs`, which pins `SeenUnit`'s members at about line 224; `MatchViewProjectionTests.WhatASeatCannotSeeNeverReachesItsView`; `Host.Tests/Sessions/UnitBirthMessageTests.cs`; `HostSessionHiddenStateTests`.
- `AgentWars.Host/Protocol/SignInProtocol.cs`: `Number = 4`, with its history in the doc comment. `doc/multiplayer-v1.md`, line 196, says the same.
- `AgentWars.Presentation/Orders/PlanningState.cs` rebuilds a `MatchState` from the view for the client's rules, copying each member by hand.
- Tips:
  - `UnitBonusTips` (constructor `(GameMap, MatchView, ImmutableArray<UnitBirth>)`) builds the unit tip. `FactsFor` prefers the birth.
  - `BonusesTip.Describe` writes the identity rows, a `SectionGap`, the bold "Bonuses:" heading and its rows.
  - `AgentWars.Godot/Chrome/TooltipLayer.cs` lays a tip out in a `RichTextLabel` with `AutowrapMode = WordSmart`, at most `ControlWidth = 320` wide, less padding.
  - A battle sub-unit's tip uses `bonuses.FactsFor(unit.Parent)` (`AgentWars.Godot/Battles/BattleWiring.cs`) and `BattleHexTooltip.UnitTip` in Presentation.
- AI:
  - `AgentWars.Core/Prompts/StrengthRuleText.cs` writes the step-loss and attrition rules, and returns null when step losses are off.
  - `AgentWars.Core/Briefings/Units/UnitStatusTable.cs` builds the commander's own unit table, with an optional Strength column.
  - `AgentWars.Core/CommanderTools/AssessUnitTool.cs`, `Describe`, builds the `self` row. The tool accepts **any** unit in the commander's view, an enemy unit included, so `self` can be an enemy. `Briefings/Units/UnitAssessments.cs` calls the tool for the commander's own units to fill `UnitStatusTable`, which reads its cells from that JSON.
  - `UnitBonusFields.AddStrength` is used for enemy units too, so a rank must never go through it.
  - Prompt parity tests (`SystemPromptTests`, `ExportedAiTurnTests`, the battle prompt tests) run with step losses off.

## Phase 1: A Click On A Mixed Hex Opens The Callout

**Goal:** the port's click follows the reference. A plain click selects a unit only when it stands alone in its hex.

### Phase 1 Steps

1. Add `int UnitsInHex` to `ClickInput`, after `SelectableInHex`: the number of units the clicked piece stands for, of any owner, carried units included. Update its comment.
2. In `MapGesture.Click`: a plain click returns `SelectSoleUnit` when `SelectableInHex == 1 && UnitsInHex == 1`, and `OpenCallout` otherwise. A Shift-click keeps today's rule, `ToggleSoleUnit` when `SelectableInHex == 1` and `OpenCallout` otherwise. Update the method's comment to say why, naming the reference's rule.
3. In `MapInput.OnClicked`, pass `pile?.Units.Count ?? 0` as `UnitsInHex`. First confirm that `pile.Units` holds every unit the piece stands for, its carried units included. If it leaves carried units out, count them too, so that a lone ship with cargo opens the callout as the reference does.
4. Leave the double-click path, Escape, right-click, the delays and the hover preview alone. One effect follows by itself and is right: `FinishDoubleClick` selects only for a pending `SelectSoleUnit`, so a double-click on a mixed hex no longer selects the lone own unit. The reference's first click on such a hex selects nothing either.

### Phase 1 Tests

Extend `SelectionTests.ClicksFollowTheSelectionModel`, or add a test beside it:

- One own unit alone: `SelectSoleUnit`.
- One own unit with one enemy unit: `OpenCallout`.
- One own unit with a Neutral unit, and one with another seat's unit: `OpenCallout`.
- One own unit and its cargo, or one own unit with an embarked unit: `OpenCallout`.
- Shift with one own unit and an enemy: `ToggleSoleUnit`.
- The existing cases pass `UnitsInHex` equal to their selectable count, and keep their results.

### Phase 1 Documents

- `doc/ux/selection-model.md`, lines 27-31: a plain click selects only a unit that stands alone in its hex. With any other unit there, the click opens the callout, on the world map and in a battle.
- `doc/ux/stack-callout.md`, line 13, the same.

**Commit the phase.**

## Phase 2: The Damage Mark In The Callout

**Goal:** with step losses on, each callout row shows a check, one cross or two crosses after the name, and no strength text.

### Phase 2 Steps

1. Icons:
   - Copy `static/status/x_mark_double.svg` from the reference at `v3.10.3` into `AgentWars.Godot/Assets/Icons/x_mark_double.svg`, byte for byte.
   - Add `AgentWars.Godot/Assets/Icons/check_mark.svg`, written as one line with no trailing newline, like the copied icons:

     ```xml
     <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="24" height="24"><path d="M3 12.5L5.25 10.25L10 15L18.75 6.25L21 8.5L10 19.5Z" fill="#2EAD4B" stroke="#1B6E2E" stroke-width="1.2" stroke-linejoin="round"/></svg>
     ```

     Its band is about 3.2 units thick, the weight of `arrow_up.svg`.
   - Run the Godot import and keep the two new `.import` files.
2. Add `TipIcon.BlockedDouble` and `TipIcon.Check` at the end of the enum, with comments. Map them in `TipIcons.AssetOf` to `x_mark_double.svg` and `check_mark.svg`.
3. Add `AgentWars.Presentation/Board/DamageMarks.cs`, a public static class with `public static TipIcon Of(MatchSettings settings, int stepsLost)`. It takes no unit type, because the rule does not read one (a type's steps already bound how many it can lose), and an unused parameter would draw an analyzer message under `EnforceCodeStyleInBuild`. Drop the type from the calls below too.
   - It returns `TipIcon.None` when step losses are off.
   - It returns `Check` for 0 steps lost, `Blocked` for 1, and `BlockedDouble` for 2 or more.

   This is the only place the rule lives.
4. Add `public TipIcon DamageMark { get; init; }` to `CalloutRow`, default `TipIcon.None`. In `StackCalloutModel.WithStrength`, set `DamageMark = DamageMarks.Of(view.Settings, row.Unit.StepsLost)` and stop changing `Text`. The row text stays the name.
5. Keep `StrengthText.After`, which the Forces tab still uses. Update its comment so it no longer names the callout.
6. In `StackCallout.BuildRow`, after the name label and before the attrition mark, add a `TextureRect` of `TipPictures.IconSize` for a row whose `DamageMark` is not `None`. Load it the way the attrition mark loads its picture. It takes no tip and no click. Keep the row's height.

### Phase 2 Tests

- `DamageMarks.Of`:
  - With step losses off, every count gives `None`.
  - With step losses on, 0, 1, 2 and 3 steps lost give the four results.
  - A missile with 0 steps lost gives `Check`.
- `TipIconsTests`: both new icons have an asset, and each asset file exists in `AgentWars.Godot/Assets/Icons/`, if the test class already checks files that way.
- `StepLossClientTests`: a damaged own unit's row has the name alone as its text and its mark. A whole unit has `Check`. A damaged enemy row has its mark. With step losses off, rows have `None`. Edit `TheCalloutShowsStrengthAndTheExposedMark` only as **Which Existing Tests May Change** allows.

### Phase 2 Documents

- `doc/ux/stack-callout.md`:
  - The row layout: the mark after the name, before the attrition and bonus icons. Rows no longer show " 2/3".
  - Known Deviations: the marks are not in the reference, and the check is the port's own icon, drawn in the style of the reference's `arrow_up.svg`.
- `doc/ux/forces-tab.md` needs no change. It keeps the numbers.

**Commit the phase.**

## Phase 3: The Damage Mark In The Unit Tip

**Goal:** the Strength line reads `Strength: 2/3`, the mark, then ` (repair N points)` for a damaged own unit.

### Phase 3 Steps

1. Add `AgentWars.Presentation/Tooltips/StrengthLine.cs`: `public sealed record StrengthLine(string Numbers, TipIcon Mark, int? RepairPrice)`, with comments.
2. Change `UnitIdentity.Strength` from `string?` to `StrengthLine?`.
3. `UnitBonusTips.StrengthOf` returns a `StrengthLine`:
   - the numbers from `StrengthText.Of`;
   - the mark from `DamageMarks.Of`;
   - the repair price as today, for a damaged own unit only.
4. `BonusesTip.IdentityLines` writes `Labeled("Strength", runs)`. The runs are the numbers, a space, an icon run for the mark, and ` (repair N points)` when there is a price. Make the icon run the same way other tip lines make one.
5. Fix every other user of `UnitIdentity.Strength` that the compiler reports.

### Phase 3 Tests

- `UnitBonusTipsTests` or `StepLossClientTests`:
  - A damaged own unit's Strength line has the runs in order: numbers, mark, repair text.
  - A whole unit has the check and no repair text.
  - A damaged enemy unit has its numbers and mark and no repair text.
  - With step losses off there is no Strength line.
- Edit `TheUnitTipNamesStrengthAndRepair` only as allowed.

### Phase 3 Documents

`doc/ux/stack-callout.md`, line 30, and any other `doc/ux/` page that quotes the Strength line (search for "repair 15 points" and "Strength:"). Add the mark to Known Deviations if it is not already covered there.

**Commit the phase.**

## Phase 4: City Turn, Footprints And Colour

**Goal:** every block of a hex shares the city turn, blocks are rectangles in warm concrete, and heaps keep their own turn. The same applies to battle clusters.

### Phase 4 Steps

1. Add `AgentWars.Presentation/Board/CityTurn.cs`, a public static class:
   - `Choices`: the four angles in degrees, −24, −11, 9 and 21, where east of north is positive. This is the only copy.
   - `DegreesOf(HexCell hex)`: picks a choice with `HintPlacement.Unit($"{hex}:cityTurn", 0, 0)` or the class's own stable hash, which reads nothing but the text. Clamp the index to 0 to 3.
   - `YawOf(HexCell hex, ...)`: the yaw, in the convention of `SlotSquare.Yaw` and `HintSpot.Yaw`, that turns a block's edge to that angle.
     - Work out north locally. Project the hex's middle, and a point a small distance north of it, through the map's frame. The world direction between them is north.
     - First read how `HintLayer.Place` applies `Yaw` (`Rotated(Up, Yaw)`) and how `UrbanSlots.SiteOf` gets world points from the frame. Then write the conversion once here, with a comment that shows the sign convention.
     - Pass the frame, or whatever `UrbanSlots` already uses to project points, so that the battle frame works too.
2. `UrbanSlots`:
   - Give `SlotSite` a required `CityTurn` (the yaw from `CityTurn.YawOf` for the site's hex), set where sites are made.
   - `Candidates` yields one square per slot, at the city turn, in place of six.
   - `Choose`'s fallback is `new SlotSquare(site.Center, site.CityTurn, site.Width)`.
   - Remove `LatticeTurn` and its computation if nothing else reads it. Otherwise leave it, with a comment that blocks no longer use it.
   - Leave the slot order, border rule, gap, `NearShare`, water and piece-circle clearances alone.
3. `UrbanSpots.Block`:
   - Set the footprint. The long share is 1.0. The short share is `0.6 + 0.4 * HintPlacement.Unit($"{cell}:footprint", 0, 5)`.
   - When `HintPlacement.Unit($"{cell}:footprint", 0, 6) < 0.5`, set `StretchX = 1.0, StretchZ = short`. Otherwise do the reverse.
   - First confirm in `HintLayer.Place` that `StretchX` runs along the yaw. If it runs across, the hash still splits the blocks in two halves, so no change is needed, but write in the comment which way is which.
   - Put the shares in named constants.
4. `UrbanSpots.Heap`: stop copying the block's yaw. Use the heap's own turn, `HintPlacement.Unit($"{cell}:{HintKind.Block}", 0, 2) * 2π`, which is today's per-cell base turn. Keep the point and the heap shape. `UrbanSpots.Stands` tests `IsDry(Rubble)` at the block's yaw, so make it test the rubble footprint at this heap turn instead (build the turn in one helper that both call, from `site.Cell`), or a heap could reach into water.
5. `MapPalettes.cs`: change the block entry from `9A948A` to `CFC8BA` on every palette but Night, which keeps `6A7380`.
6. Battles: `BattleCityCluster.Blocks` sets every block's yaw to the city turn of the battle hex on the battle frame, in place of the `spot.Yaw + place * 0.9` that `Ring` gives it, and gives each block the same footprint rule as step 3. `Blocks` knows only the battle cell today, so pass it the city turn's yaw, worked out once per battle by the caller (`BattleGround.UrbanSpots`) from `BattleView.Hex` and the battle frame. `Ring` also turns the heaps that `Heaps` builds: leave that yaw alone, so battle heaps keep their own turns as world heaps do. Put the footprint rule in one helper that both call, for example `UrbanFootprint.Apply(HintSpot spot, HexCell cell)` in `AgentWars.Presentation/Board/`. Leave the cluster's positions as they are.

### Phase 4 Tests

- `CityTurn`:
  - The turn is always one of the four.
  - The same hex gives the same turn twice.
  - Many hexes use all four choices.
  - On the global map, where north is known, a hex's yaw turns an edge to the chosen angle within a small tolerance.
- `UrbanSlotsTests` and `UrbanSlotsMapTests`:
  - Every square of one hex has the same yaw.
  - The map tests still find no overlap, no square on water and none inside the piece circle.
  - Edit the tests that pin a yaw only as allowed.
- `UrbanSpotsTests`:
  - Each block's stretch shares are 1.0 and a value in [0.6, 1.0].
  - About half the blocks run each way.
  - A heap's yaw differs from the city turn and stays the same when the block falls.
  - On the map tests, every heap footprint is dry at the heap's own yaw.
- `BattleCityClusterTests`: all six blocks of every cluster share the battle hex's turn.
- A palette test, if one pins the block colour: edit it only as allowed.

### Phase 4 Documents

`doc/ux/map-surface.md`:

- the block rows and Where a Block Stands: one city turn per hex from four angles, rectangles, the colour;
- heaps keep their own turn;
- the battle cluster shares the city turn;
- Known Deviations, if a line there describes the old turns.

**Commit the phase.**

## Phase 5: Stepped Tops On High Blocks

**Goal:** a high block is a box to 72% of its height with a box 62% as wide on top, and its total height is unchanged.

### Phase 5 Steps

1. In `HintMeshData`, add a stepped block, built in the unit box's frame:
   - a box from y 0 to 0.72 with the full 1 by 1 footprint;
   - a box from y 0.72 to 1.0 with a 0.62 by 0.62 footprint, centred.

   Give it the edge data the plain block has, so `hint_lined.gdshader` draws its edges and darkens its sides the same way. Name the two shares as constants.
2. `HintMeshes.Of(HintKind.Block, variant)` returns the plain box for variant 0 and the stepped box for variant 1. Check how variants already work for rubble and follow that.
3. `UrbanSpots.Block` and `BattleCityCluster` set `Variant = 1` for a block at the high level and 0 for the others.
4. `HintLayer` already groups by variant. Confirm that it builds a group for Block variant 1, and change nothing else there.

### Phase 5 Tests

- The stepped mesh's vertices reach exactly y 1.0. Its upper part spans ±0.31 and its lower part ±0.5. Its step is at 0.72.
- High blocks have variant 1, low and medium blocks variant 0. A high block's height is still inside the high band of `UrbanHeights`.

### Phase 5 Documents

`doc/ux/map-surface.md`: high blocks have a stepped top.

**Commit the phase.**

## Phase 6: Street Grid Geometry

**Goal:** Presentation builds, for each strategic hex with urban cells and for a battle map, a mesh of the urban cells with grid coordinates. Nothing draws it yet.

### Phase 6 Steps

1. Add `AgentWars.Presentation/Board/StreetSizes.cs` with the constants from the spec:
   - `WorldSpacingShare = 0.5` and `BattleSpacingShare = 0.2`, the line spacing as a share of the cell spacing;
   - `LineShare = 0.09`, the line width as a share of the line spacing, which is 0.045 of the cell spacing;
   - `LiftShare = 0.0726`, the lift as a share of the cell spacing (0.045 / 0.62, from the mockup);
   - `FullPixels = 6.0` and `GonePixels = 3.0`;
   - the colours `#3A3C40` at 0.85 and `#D9D3C6` at 0.32.
2. Add `AgentWars.Presentation/Board/StreetPatch.cs`:
   - `public sealed record StreetPatch(HexCell Hex, ImmutableArray<StreetVertex> Vertices, ImmutableArray<int> Indices)`.
   - `public readonly record struct StreetVertex(double X, double Z, double U, double V, double Lift)`.
   - X and Z are world coordinates. U and V are grid coordinates, where 1.0 is one line spacing and a whole number lies on a line. Lift is the height above the ground.
3. Add `AgentWars.Presentation/Board/StreetGrid.cs`, a public static class:
   - `ForHex(GameMap map, <frame>, HexCell hex)` returns a `StreetPatch`, or null when the hex has no urban cell.
     - The cells are the hex's tactical children with `map.TacticalCells[cell].IsUrban`, whose terrain is not water. Airports, seaports, named cells and rubble are all included.
     - For each cell, take its outline from `HexGrid.Boundary(cell)` through the frame. Unwrap X around the hex's middle on a wrapping map, as `UrbanSlots.SlotPoint` does. Fan it into triangles from the cell's middle, and split each triangle once into four, so that the overlay can bend with the ground.
     - The anchor is the hex's middle. The axes are the city turn's direction and the direction at right angles to it, from `CityTurn`.
     - The spacing is `WorldSpacingShare` times the hex's cell spacing. Measure the cell spacing as `UrbanSlots.SiteOf` measures the nearest-neighbour distance, and move that measure into a shared helper if both need it.
     - U and V are each vertex's offset from the anchor along the two axes, divided by the spacing. Shared corners of neighbouring cells therefore get equal U and V, and lines run straight from cell to cell.
     - Lift is `LiftShare` times the cell spacing.
   - `ForBattle(...)` returns one patch for a battle map:
     - The cells are the battle cells with `map.TacticalCells[cell].IsUrban` (urban at the start, so cells now rubble are included) that are not water. A destroyed airport or seaport that was never urban gets no grid.
     - The anchor is the battle hex's middle on the battle frame, and the turn is the battle hex's city turn.
     - The spacing is `BattleSpacingShare` times the battle cell spacing.

     Read `BattleGround.UrbanSpots` and `RubbleSpots` for how battle cells are listed, but take the urban test from the map, not from their filters.

   Keep the file under 600 lines. Split the triangulation into its own helper if it grows.

### Phase 6 Tests

On real map data, as `UrbanSlotsMapTests` loads it:

- For a hex with urban cells, every triangle's centroid lies inside one urban, non-water child cell. No non-urban cell is covered.
- Two neighbouring urban cells give equal U and V at a shared corner.
- The direction of increasing U at the anchor matches the city turn: it is parallel to the edges of that hex's blocks from Phase 4.
- Building twice gives equal patches.
- A hex with no urban cell gives null.
- A battle patch covers rubble cells as well as standing ones.

The phase report gives, for the global map and Western Europe, the number of patches, vertices and triangles that `StreetGrid.ForHex` makes for every hex, read once in a test or a scratch run, so the later measurement knows the new load. Share each corner between the triangles of a cell through `Indices`.

### Phase 6 Documents

None yet. Phase 7 documents the grid.

**Commit the phase.**

## Phase 7: Street Grid And Paved Tint Drawn

**Goal:** the client draws the patches on the world map and in battles, as the spec describes.

### Phase 7 Steps

1. Add `MapDrawOrder.StreetGrid = -24`, the step below `StateBorders` (-23). −20 is already `DisputedNationalBorders`, and every border ribbon must draw over the streets, so the street overlay sorts under `StateBorders`, `NationalBorders`, roads, railways, walls and everything else that the spec lists as drawn over it, and above `HeatShimmer` (-30). Add it to whatever `MapDrawOrderTests` checks.
2. Add `AgentWars.Godot/Terrain/street_grid.gdshader`. Base it on `ground_line.gdshader`:
   - `render_mode unshaded, depth_draw_never, cull_disabled` and the blend mode `ground_line` uses.
   - Include `hex_marks.gdshaderinc` and `haze.gdshaderinc`, as `ground_line` does. The include already declares `heights`, `cover`, `world_size`, `height_scale` and `on_map`.
   - Vertex: place the vertex on the ground with `height_at` as `ground_line` does (`VERTEX.xz / world_size + 0.5`), then add the vertex's lift, carried in `UV2.x`. Also move its depth toward the camera with `ground_line`'s `depth_lift` method, so that the terrain between two overlay vertices, which is sampled more finely, never cuts through the overlay. Start with `ground_line`'s default of 0.4 and leave the tuning to the stage that looks at the map.
   - Fragment:
     - `vec2 g = UV;` (grid coordinates).
     - `vec2 px = fwidth(g);`
     - The distance to the nearest line on each axis is `abs(fract(g + 0.5) - 0.5)`.
     - The half-width is `max(line_share * 0.5, px * 0.5)`, never under one pixel's half.
     - The line cover is the larger of the two axes' antialiased covers.
     - The fade is `smoothstep(gone_px, full_px, 1.0 / max(px.x, px.y))`.
     - The line alpha is `line_color.a * cover * fade`.
     - Composite the line over the tint (`tint.a`): `a = la + ta * (1 - la)`, `rgb = (line.rgb * la + tint.rgb * ta * (1 - la)) / a`.
     - Multiply the alpha by `1.0 - water`, where `water = smoothstep(0.45, 0.55, cover.r)` from the shared cover texture, and by `1.0 - hex_mark_cover(...)`, exactly as `ground_line` does. `hex_mark_cover` holds the hex grid, the territory border, the home dashes and the selection ring. Read `terrain.gdshader` for any other mark it paints under a hex, such as a reach or move highlight; if one is not in `hex_mark_cover`, take it out of the overlay the same way, because the spec draws every highlight over the streets.
     - Mix the colour with the haze (`haze_amount`), as `ground_line` does, and `discard` a pixel whose alpha is under 0.004 before the marks are looked up. The tint covers whole cells, so the marks lookup runs over a city's whole area: note it as a cost for the busy-map measurement.
   - Uniforms for the colours (`source_color`), `line_share`, `full_px` and `gone_px`. The C# side sets them once from `StreetSizes`.
3. Add `AgentWars.Godot/Terrain/StreetLayer.cs`, which implements `ILookSwitchLayer`:
   - It holds one `MeshInstance3D` per chunk, grouped the way `HintLayer` groups its chunks, and each is a child of its terrain column (`TerrainColumns.IndexOf`), as the hint groups are, so the overlay follows the columns across the date line on a wrapping map. The mesh is an `ArrayMesh` built from the patches of the **explored** hexes in that chunk: vertex `(X, 0, Z)`, `UV` `(U, V)` and `UV2` `(Lift, 0)`.
   - Create the material once as `GroundLineMaterials.Create` does: `GroundLineMaterials.CopySurface(terrain, material)`, which gives it the heights, cover and marks uniforms, `cover` included, then `terrain.RegisterLineMaterial(material)`. Set `TerrainUniforms.ApplyHexGrid` too, and give it `MapDrawOrder.StreetGrid` as its render priority. Registering alone would leave the textures unset.
   - Cast no shadow.
   - Exploration: rebuild a chunk when a hex in it becomes explored. Follow how `HintLayer` learns of exploration (`Hide(UnexploredIn(looks))`), and hook the same call.
   - The switch: visible only when `LookSwitches.IsOn(LookEffect.Blocks)`. When the switch is off at launch, build nothing, as `MapLoader` skips urban spots.
   - Relief changes need nothing, because the shader reads the shared height scale. Confirm that by reading `ground_line`'s path.
4. Wire the layer in `MapScene`, where the hint layer is made and registered with `AddLayer`, with the patches from `StreetGrid.ForHex` for each hex that has urban cells. Make the patches once, in `MapLoader` beside `UrbanSpots.Prepare` if that keeps loading in one place. Add no code to `MatchMap.cs` beyond one call.
5. Battles: build `StreetGrid.ForBattle` and the same layer where `BattleBlocks.cs` shows the battle's blocks. Add nothing to `BattleMap.cs` beyond one call.

### Phase 7 Tests

A Presentation test that `StreetSizes` gives the line share, fade pixels and colours the spec names. The drawing is checked by eye in a later stage.

### Phase 7 Documents

- `doc/ux/map-surface.md`:
  - the street grid and paved tint: where, layout, colours, fade, rubble keeps it, battles, the switch;
  - Code Entry Points;
  - Known Deviations: the two shading differences the owner accepted. Piece shadows darken the overlay less than the ground. The tint lies faintly over snow and wet ground, while the lines show over them at full strength.
- `doc/ux/settings.md`: the "Urban blocks and rubble" row also hides the street grid and tint.

**Commit the phase.**

## Phase 8: Clearance Lights As Data

**Goal:** Presentation decides which blocks carry a light, where each light sits, how it pulses, its colour and its strength by distance. Nothing draws them yet.

### Phase 8 Steps

1. Add `AgentWars.Presentation/Board/CityLightLook.cs` with the constants and pure functions:
   - `MostPerHex = 3`, `BeadSize = 0.08`, `BeadLift = 0.045`, `HaloDim = 0.20`, `HaloBright = 0.46`, `PeriodMin = 4.0`, `PeriodMax = 6.0`, `Floor = 0.12`, `SteadyBrightness = 0.70`, `FullHexes = 7.0`, `GoneHexes = 8.0`.
   - `Brightness(double seconds, double period, double phase)` is `Floor + (1 - Floor) * w * w`, with `w` as the spec gives it.
   - `HaloSize(double brightness)` goes in a straight line from `HaloDim` at `Floor` to `HaloBright` at 1.0.
   - `Strength(double hexesAcross)` is 1 at `FullHexes` or fewer and 0 at `GoneHexes` or more, linear between.
   - `ColorOf(RgbColor side)` keeps the side colour's hue and saturation and sets its HSL lightness to 0.5.

   The shader in Phase 9 repeats `Brightness` and `HaloSize`. Write in this class's comment that the shader copies them, and name the shader.
2. Add `public sealed record CityLight(HexCell Cell, double X, double Top, double Z, double Period, double Phase)`. `Top` is the roof height above the ground, in world units, exactly as `HintLayer.Place` draws the block (`Scale * Height`, which the block width does not multiply).
3. Add `UrbanSpots.Lights(HexCell hex, int lost)`, which returns the lights of a hex:
   - Take the standing blocks at the high level only, after the lost cells are removed the same way `Standing(hex, lost)` removes them.
   - Order them by height, tallest first, then by `HintPlacement.Unit($"{cell}:light", 0, 0)`, and take `MostPerHex`.
   - Period is `PeriodMin + (PeriodMax - PeriodMin) * Unit($"{cell}:light", 0, 1)`. Phase is `Unit($"{cell}:light", 0, 2)`.
   - Use the `UrbanCell` records that `UrbanSpots` already keeps. A town with no high block gets none.
4. Battles: add a matching `Lights` for a battle map beside `BattleCityCluster`. Take the cluster blocks of high-level cells that are standing, not rubble. Order them the same way, using the block's own place in the hash text, and take three for the whole map.
5. Colour: the caller passes the side's colour. On the world map that is the seat map colour of the hex's controller in `view.Controllers`. It is `SeatPalettes`' Neutral map colour when the controller is Neutral or the hex has no entry: no side controls it, as at most city hexes early in a match. Lights are built for explored hexes only, and the view holds the controller of each such hex that has one. In a battle it is the same rule for the battle hex.

### Phase 8 Tests

- `Brightness` is 0.12 at `w = 0` and 1.0 at `w = 1`, and never under 0.12 across a whole period.
- `HaloSize(0.12)` is 0.20 and `HaloSize(1.0)` is 0.46.
- `Strength(7)` is 1, `Strength(7.5)` is 0.5 and `Strength(8)` is 0.
- `ColorOf("115E59")` has the same hue as the input, within rounding, and lightness 0.5. Neutral gives a gray.
- `Lights`:
  - A city with five high blocks gets three lights, on its three tallest.
  - Losing a lit block moves the light to the next tallest.
  - A hex with no high block gets none.
  - Periods fall in [4, 6].
  - Two calls give the same lights.
- Battle lights: at most three, only on standing blocks of high cells.

### Phase 8 Documents

None yet. Phase 9 documents the lights.

**Commit the phase.**

## Phase 9: Clearance Lights Drawn

**Goal:** the client draws pulsing lights on the world map and in battles.

### Phase 9 Steps

1. Add `AgentWars.Godot/Terrain/city_light.gdshader`:
   - Unshaded, depth tested and depth writes off. Never `NoDepthTest`.
   - One mode draws the bead and one the halo. Use two materials, or one shader with a `bool halo` uniform.
   - The halo turns its quad to face the camera in the vertex shader, uses additive blend, and draws a soft round falloff in the fragment.
   - Each instance carries its colour in `COLOR` and period and phase in `INSTANCE_CUSTOM`.
   - Uniforms: `strength` (from distance), `steady` (Reduce motion), and the constants from `CityLightLook`, set by C#.
   - Brightness is computed from `TIME` as `CityLightLook.Brightness` does, or is `SteadyBrightness` when `steady`. The halo's size follows `HaloSize`. Alpha is multiplied by `strength`.
2. Add `AgentWars.Godot/Terrain/CityLightLayer.cs`, which implements `ILookSwitchLayer`:
   - It holds one `MultiMeshInstance3D` for beads and one for halos. Each instance stands at the block's position, at height `ground.HeightAt` plus `Top` plus `BeadLift * scale`, where `scale` is the map's block scale (the battle block scale in a battle). The scale applies to the bead, halo and lift only. `Top` already holds the drawn height, so do not multiply it.
   - Shadows are off.
   - `_Process` sets `strength` from `CityLightLook.Strength(WeatherZoom.HexesAcross(distance, aspect))`, reading the camera the way `MapWeather.Follow` does, and `steady` from `MotionSetting.Reduced`. It hides both instances when `strength` is 0. In a battle the same call reads the battle's camera, where it counts battle cells across. The world map's layer stops while a battle covers the map, as `MapWeather` stops following it.
   - It rebuilds when blocks change, from the same `ShowBlocks` path, when controllers change on a new view, and when exploration changes. It shows lights only on explored hexes.
   - The switch: hidden when `LookEffect.Blocks` is off, and built not at all when it is off at launch.
3. Wire it beside the street layer on the world map and in `BattleBlocks.cs` for battles. Respect the 600-line limits named in Read These First.

### Phase 9 Tests

The data is tested in Phase 8. If any C# helper here can be pure, such as the instance transform from a `CityLight` and a scale, put it in Presentation and test it.

### Phase 9 Documents

- `doc/ux/map-surface.md`: the lights, which blocks, look, pulse, Reduce motion, range, battles, the switch, and Code Entry Points.
- `doc/ux/settings.md`: the switch hides the lights, and Reduce motion holds them steady at 70%.
- Known Deviations: lights are a feature the reference does not have.

**Commit the phase.**

## Phase 10: The Service Record In The State And The Match File

**Goal:** the state can hold a record for each unit, and a match file keeps it. Nothing writes records yet.

### Phase 10 Steps

1. Add a folder `AgentWars.Core/Service/` with:
   - `HireOrigin.cs`: `public enum HireOrigin { None, Raised, HiredFromNeutral }`.
   - `Boarding.cs`: `public readonly record struct Boarding(UnitId Carrier, HexCell Cell)`. It records where a land unit boarded its present carrier, for the Sealift count. It is bookkeeping and is never shown.
   - `ServiceRecord.cs`: `public sealed record ServiceRecord` with these `init` members:
     - `int`s, default 0: `LastUnderFireTurn`, `Fights`, `FightsUnderFire`, `Kills`, `HitsTaken`, `Farthest`, `Drops`, `UnitsLanded`, `Sorties`, `CityCellsDestroyed`, and `LastFoughtTurn`, the strategic turn of the last fight counted, which keeps it to one per turn (`LastUnderFireTurn` does the same for fights under fire);
     - `ImmutableArray<HexCell> Honors`, newest first, default empty;
     - `HireOrigin Hire`;
     - `ImmutableArray<SeatId> FormerSeats`, in order, default empty;
     - `Boarding? Aboard`;
     - `int? BattleTurn`, the turn a pending Ready list battle belongs to, bookkeeping that is never shown.

     Mark each `int`, `enum` and nullable member `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]`, so that a view or birth with many short records stays well inside the 1 MiB message line.

     Give it `public static ServiceRecord Empty { get; }`.

     **Override `Equals(ServiceRecord?)` and `GetHashCode`** so the two arrays compare by sequence. `ImmutableArray` compares by reference, and records, views and tests compare records by value.
2. Add `public ImmutableSortedDictionary<UnitId, ServiceRecord> ServiceRecords { get; init; }` to `MatchState`, default empty, with the orienting comment. Add a small helper `ServiceRecords.Of(MatchState state, UnitId unit)` that returns the entry or `ServiceRecord.Empty`. Put it in its own static class, named so it does not clash with the property, for example `ServiceLookup.Of`.
3. Store it as a config group, `AgentWars.Core/Storage/Tables/ServiceRecordConfig.cs`, modelled on `SightCueConfig`:
   - One key, `unit_service_records`, holds JSON: an object keyed by unit ID text in ordinal order, whose values hold only the members that differ from empty.
   - Write cells and seats with `StoredText`, as the other groups do.
   - A missing key reads as no records. A damaged value refuses the file the way the other groups refuse a bad value.
   - Register it in `ConfigGroups.cs`.
4. Raise `MatchFileSettings.FormatVersion` to 11 and extend its comment: 11 keeps each unit's service record. Keep `OldestUpgradable` at 8.
   - In `MatchFileUpgrade`, add `FromVersion10`, an empty array, since a missing key already reads as no records.
   - Make `Apply` run the arrays from the file's version to the current one: from 8 it runs 8, 9 and 10; from 9 it runs 9 and 10; from 10 it runs 10. Then it sets the version, in one transaction as today.
   - Log the file's own version.
5. Bring the version tests in line, as **Which Existing Tests May Change** allows:
   - `DiplomacyConfigTests` expects 11.
   - In `MatchFileUpgradeTests`, every `10L` that means "the current version" becomes `11L`. `VersionEleven...` becomes `VersionTwelve...` with `user_version=12`.
   - `FormatEightPlanKeysTests` expects `11L`.
   - Search the test projects for any other literal 10 that means the format version.
6. `StateFrames` needs no entry, because frames hold `game_config` rows and a missing key reads as empty. Confirm that by reading `Fill`. If it refuses a frame that lacks a key, add the key to whatever list allows that, as `AddedColumns` does for columns.
7. `StoredStateCoverageTests`: add a sample to `Support/StoredStates.cs` with two records that set every member, including `Aboard`, `BattleTurn`, two honors and two former seats.

### Phase 10 Tests

- `ServiceRecord` equality: two records built separately with equal arrays are equal and have equal hash codes.
- `ServiceRecord.Empty` serialized with `System.Text.Json` holds no scalar, enum or nullable member, and reads back equal to `Empty`.
- A state with records survives a save and a load, both in `StoredStateRoundTripTests` and in the coverage test.
- A version 10 file upgrades to 11 with no records. Make it from a fresh file by deleting the `unit_service_records` row and setting `user_version` to 10, as the version 9 sample is made today. Version 9 and version 8 files still upgrade.
- A history frame without the key restores with no records.

### Phase 10 Documents

`doc/save-files.md`: the format version, the new key, what the upgrade from 10 does, and that an upgraded file no longer opens in an earlier build.

**Commit the phase.**

## Phase 11: Combat Notes For The Record

**Goal:** the combat ledger records, per unit, who fought and whether under fire, which air unit's strike destroyed which unit, and which striker destroyed how many city cells. Nothing reads these yet, and no die changes.

### Phase 11 Steps

1. In `CombatLedger`, add four members, each with the comment that says it is bookkeeping for the service record, is filled at the rule sites, draws nothing, and is not part of a stored report:
   - `Dictionary<UnitId, bool> Fought`, with a method `NoteFight(UnitId unit, bool underFire)`. The method adds the unit, and turns its value to true when `underFire` is true. It never turns a true value back to false.
   - `Dictionary<UnitId, UnitId> StrikeKills`, from each destroyed victim to the striker.
   - `List<(UnitId Striker, HexCell Cell, int Cells)> StrikeCityCells`.
   - `HashSet<HexCell> LeftToBattle`, the hexes whose melee this resolution leaves to a tactical battle. `StrategicTurn.Finish` fills it from the battle hexes it passes to `TurnCombat.ResumeMelee`. `Continue` leaves it empty.
2. Add to `AntiAirFire` a pure `HasShooter(...)` that answers whether a defender list holds a unit that `Roll` would let fire at the aircraft. It applies the same filter `Roll` applies and draws nothing. Make `Roll` use the same filter method, so the two cannot drift apart. `Roll`'s callers choose the list (units of another owner, land units that do not sit out), so give `HasShooter` the list built the same way: for a strike on units, the list captured before the strike's hit is applied, and for a strike on infrastructure, the list the same rule gives for the target hex.
3. Call the notes at the rule sites. **None of these calls may draw a number or change the order of anything.**
   - `RangedFire.Fight`:
     - Each unit of the defending side that the fight treats as a defender: `NoteFight(id, true)`.
     - Each attacking unit: `NoteFight(id, underFire)`. Return fire is rolled per defender, not against a stack, so `underFire` is true when a defender that rolled return fire could reach the attacker's cell (the range test `CanReturnFire` uses), or when a return hit lands on that attacker or its stack. The assignment in `NextReturnVictim` does not test range, so keep both conditions.
     - A fight with no defenders is a siege and notes nothing.
   - `Melee.Duel` and `Melee.Free`: every unit of every side in the melee: `NoteFight(id, true)`.
   - `AirStrikes.AgainstUnits`:
     - The striker: `NoteFight(striker, HasShooter(...))`, decided before any roll.
     - Each unit in the strike's victim list: `NoteFight(id, true)`.
     - When a hit destroys a unit, `StrikeKills[victim] = striker`.
   - `AirStrikes.AgainstInfrastructure`:
     - The striker: `NoteFight(striker, HasShooter(...))`.
     - When the strike destroys city cells, which is the city target with `Cells > 0`, add `(striker, cell, cells)` to `StrikeCityCells`. Airport and seaport targets add nothing to it.
     - When an airport strike removes an enemy air unit based there (`LossCause.AirBaseLost`), `StrikeKills[victim] = striker`. Cargo adds no entry.
   - `AirDrops.Drop`: the carrier: `NoteFight(carrier, HasShooter(...))`.
   - Sieges and missiles note nothing.

### Phase 11 Tests

- Ranged fire:
  - The defenders are noted under fire.
  - An attacker that met return fire is under fire.
  - An attacker that met none is noted but not under fire.
- Melee: every unit is under fire.
- Air strikes:
  - A strike on units in a hex with an anti-air unit notes the striker under fire, and one without notes it not under fire.
  - A kill by a strike is in `StrikeKills`.
- A city strike that destroys cells adds its row to `StrikeCityCells`.
- **The dice stay the same:** the existing combat tests, replayed-turn tests and recorded combat extracts pass unchanged. If one fails, the change is wrong.

### Phase 11 Documents

None. This is internal bookkeeping.

**Commit the phase.**

## Phase 12: The Record Follows Each Strategic Turn

**Goal:** after each resolved turn, every surviving unit's record holds this turn's fights, kills, hits, sorties, drops, sealift, distance and honors.

### Phase 12 Steps

1. Add `AgentWars.Core/Maps/CityHexes.cs`, a public static class:
   - `NameOf(GameMap map, HexCell hex)` returns the city name of a strategic hex, or null.
   - It looks through `map.CityNames` for named tactical cells whose strategic parent is `hex`. Build a cached lookup, from strategic hex to name, once per map, keyed in a way that does not hold the map alive longer than it should. Follow any existing per-map cache in Core.
   - When a hex holds more than one named cell, take the one with the lowest cell value, unless `CityNameTable` already ranks names, in which case use the same ranking and move it here so both read one rule.

   This is the only rule that names a hex's city.
2. Add `AgentWars.Core/Service/ServiceTracker.cs`, an internal static class with `Apply(GameMap map, MatchState start, CombatLedger ledger, ImmutableArray<ControlChange> changes)`. It returns the ledger's state with new records. `start` is the state when the resolution began. Use `start.TurnNumber` as the turn. For each unit in `ledger.State.Units` that is not a missile:
   - **Fight:** if `ledger.Fought` has it: when its `LastFoughtTurn` is not the turn, `Fights` +1 and `LastFoughtTurn` = the turn. When its value is true and `LastUnderFireTurn` is not the turn, `FightsUnderFire` +1 and `LastUnderFireTurn` = the turn. A marker battle closes before the resolution that shares its turn number (see Battle timing in What The Planner Found), so a parent that fought in it already has both equal to the turn and gets no second count.
   - **Kills:**
     - For each `UnitLoss` with cause `RangedAttack`, `ReturnFire` or `Melee`: every unit in `ledger.KillersOf[loss.Unit]` that is alive, not a missile, and not owned by the victim's owner gains one.
     - For each `UnitLoss` with cause `AirStrike` or `AirBaseLost`: the striker in `ledger.StrikeKills`, when there is one, gains one. `InvalidAirBase` removals that no strike caused have no entry.
     - No other cause gives a kill.
   - **Hits taken:** +1 for each `ledger.Damage` row of the unit.
   - **Sorties:** +1 for each `ledger.Flights` row of the unit. `AirStrikes` writes one per strike, and `AirDrops` writes one per drop beside its `Drops` row, so never count `Drops` too.
   - **City cells:** + the `Cells` of its rows in `StrikeCityCells`.
   - **Drops:** +1 for each infantry unit in a drop's `Infantry` that is alive and stands on the drop's target.
   - **Farthest:** `max(Farthest, HexLines.Distance(unit.Cell, unit.Origin.StrategicCell))`, keeping the old value when the distance is null. Compute it for every type with a rank, and let the tip show it only for infantry and armor.
   - **Honors:**
     - For each `ControlChange` whose `From` is not null and differs from `To`: each infantry or armor unit of the owner `To` on that cell, not aboard, gains the cell when `CityHexes.NameOf` names it and the cell is not already in `Honors`. The new honor goes first.
     - For each `StrikeCityCells` row with `Cells >= 1`, the striker gains the cell the same way.
   - **Sealift**, for each land unit. Units board and land in planning too, so the record's `Aboard` is compared with the unit's carriage twice: first with the unit in `start`, which catches what planning did, then with the unit in `ledger.State`, which catches what the resolution did. At each of the two points, with `carrier` the unit's carrier there and `cell` its cell there:
     - When `Aboard` names carrier X and `carrier` is not X: if `cell` differs from `Aboard.Cell`, X's `UnitsLanded` +1, when X is alive at that point and is a naval unit. Then clear `Aboard`.
     - Then, when `carrier` is a naval unit Y and `Aboard` is null, set `Aboard = (Y, cell)`. At the end point, use the unit's cell in `start` when it was not aboard Y there, because it boarded during this resolution where it stood.
     - An air carrier is never noted: air drops have their own row.
     - A unit that leaves its ship and lands on the hex it boarded at adds nothing (spec check 9).
   - **Pending battle:** set `BattleTurn` to null on every record, then, for each unit on a hex in `ledger.LeftToBattle`, set `BattleTurn` to the turn. A battle left pending or abandoned is thereby forgotten at the next resolution.
   - **Pruning:** the new `ServiceRecords` holds entries only for units in `ledger.State.Units`. Leave out entries equal to `ServiceRecord.Empty`, so the dictionary stays small.

   Keep the file under 600 lines. Split each group of rules into its own internal static class in the same folder if it grows, such as `ServiceKills` and `ServiceSealift`.
3. Call it in `StrategicTurn.Complete` right after `InvalidAirBase.Remove(ledger);`, which follows `ledger.State = controlled;`: `ledger.State = ServiceTracker.Apply(map, resolving, ledger, changes);`. This comes after the air units without a base are removed, so their records are pruned in the same turn, and before attrition and repair, so this turn's fights count toward the rank they read. Both `Finish` and `Continue` reach `Complete`, so a turn held for battle offers is tracked too.

### Phase 12 Tests

Build small states and ledgers, as the combat tests do. Core tests can reach internal members.

- Two fights in one turn raise `Fights` by one (spec check 4).
- Ten turns of firing at range without return fire give 10 fights and no fight under fire (spec check 3, second half).
- Three units that destroy one enemy in a melee gain one kill each. A unit that damages an enemy without destroying it gains none. Cargo lost with a carrier gives no kill (spec check 5).
- A hit that leaves a unit alive is one hit taken. A step lost to weather is none (spec check 6). With step losses off, there is never a hit taken (spec check 7).
- Out 4 hexes and back gives `Farthest` 4 (spec check 8).
- A ship that carries two infantry to another hex and lands them gains 2. Boarding and landing in the same hex adds nothing (spec check 9). Cover a landing made in planning, which shows only as a unit that is ashore in `start` while its record says it is aboard, and a unit that boards in planning and sails in the resolution.
- A unit whose record already has `LastFoughtTurn` equal to the turn, as a battle leaves it, gains no fight from the turn's combat.
- An air unit gains a sortie for each strike and each drop, and the city cells its strikes destroyed (spec check 10).
- Infantry on a named city hex that its side takes gains the honor once. Taking it again adds nothing. Five honors keep their order, newest first (spec checks 11, 12).
- A destroyed unit's record is gone after the turn.
- A turn that leaves a hex to a battle sets `BattleTurn` on the units there, and the next turn clears it.
- **No draw changes:** a whole turn resolved with a counting random source draws the same numbers with and without the tracker. Use `ScriptedRandomSource` or `RememberingRandomSources`, as other tests do. The replayed-turn and parity tests pass unchanged.

### Phase 12 Documents

`doc/combat-rules-v4.md`: a new section, The Service Record, that defines a fight, a fight under fire, a kill, a hit taken, farthest, drops, sealift, sorties, city cells, honors and hire. Write it from **What To Build**. Name `ServiceTracker` as the source.

**Commit the phase.**

## Phase 13: Owner Changes And Battles

**Goal:** the record knows how a unit was hired and which sides it served, and a tactical battle adds its fight, kills and hits when it ends.

### Phase 13 Steps

1. `HireFilling`: a raised mercenary starts with a record whose `Hire` is `Raised`.
2. `UnitTransfer.ToNeutral`: for each unit whose owner was a seat, add that seat to the end of `FormerSeats`, unless it is already there.
3. `UnitTransfer.ToSeat`: set `Hire` to `HiredFromNeutral` unless it is already `Raised`. The record is otherwise kept whole, so a unit that deserts and is hired again keeps everything (spec check 13).
4. `BattleEnd.Close`, when it writes the result back, before it removes destroyed parents' records:
   - Each parent that had sub-units in the battle and survives:
     - for the battle's turn, `record.BattleTurn ?? battle.StrategicTurn`: fight +1 unless its `LastFoughtTurn` already equals that turn, and fight under fire +1 unless `LastUnderFireTurn` equals it, because a unit may have fired at range that turn without being under fire. Then set both to that turn and `BattleTurn` to null;
     - hits taken + the steps lost that the write-back added, when that is more than 0.
   - Each parent destroyed in the battle gives one kill to every surviving parent of the other party. Read `Battle.Parties` for which party is which. `DestroyedParents` also lists cargo removed with its carrier: an entry whose `Unit.Carrier` is itself in the list gives no kill. Count every parent of the other party that survives, with or without sub-units left.
   - Remove the record of every unit that `Close` removed from the state.

   Read the parents' records from the state as it was when `Close` began. Keep this in a helper, `ServiceBattleCredit`, called from `Close`, so `BattleEnd.cs` stays short. The turn tracker checks `LastFoughtTurn` too, so a parent counts one fight for a turn whichever comes first.
5. Records do not change during a battle's beats. Nothing in the beats touches them, and nothing in this phase adds anything there.

### Phase 13 Tests

- A raised mercenary has `Hire = Raised`. After it deserts and another seat hires it, its `FormerSeats` holds the first seat and its other members are unchanged.
- A Neutral unit hired by a seat has `HiredFromNeutral`.
- A battle in which one party loses a parent gives each surviving parent of the other party one kill and one fight under fire. A surviving parent that lost a step gains a hit taken. A parent that already fought that strategic turn gains no second fight.
- A battle from the Ready list, through `Finish` and then `Close`: a unit that fired at range in that resolution gains one fight for the turn and not two, and the next resolution's fight still counts.
- A destroyed carrier with cargo gives one kill, not two.
- A knockout that turns units Neutral adds the seat to their former seats.

### Phase 13 Documents

`doc/combat-rules-v4.md`, The Service Record: hire, sides served, and battles.

**Commit the phase.**

## Phase 14: Rank And Its Two Benefits

**Goal:** with step losses on, Veteran and Old Guard infantry and armor never lose a step to weather, and Old Guard units are repaired at half price.

### Phase 14 Steps

1. Add `AgentWars.Core/Service/ServiceRank.cs`:
   - `public enum Rank { Green, Seasoned, Veteran, OldGuard }`.
   - A static class `ServiceRanks` with the thresholds `SeasonedAt = 2`, `VeteranAt = 5`, `OldGuardAt = 10`, `Of(int fightsUnderFire)`, and `Word(Rank)`, which gives "Green", "Seasoned", "Veteran" and "Old Guard".

   These are the only copies.
2. Add `AgentWars.Core/Service/RankBenefits.cs`, with signatures that take plain values so that the client can call them too:
   - `IgnoresWeather(MatchSettings settings, UnitType type, ServiceRecord record)`: true when step losses are on, the type is infantry or armor, and the rank is Veteran or higher.
   - `HalvesRepair(MatchSettings settings, UnitType type, ServiceRecord record)`: true when step losses are on, the type is not missile, and the rank is Old Guard.
   - `WeatherCanTakeSteps(MatchSettings settings)`: step losses on and the weather bonus not Off.
   - `RepairPrice(MapRules rules, MatchSettings settings, UnitType type, ServiceRecord record)`: `StrengthPrices.RepairPrice(rules, settings, type)`, or `(price + 1) / 2` when `HalvesRepair`.
3. `AttritionRules.IsExposed` returns false when `RankBenefits.IgnoresWeather(state.Settings, unit.Type, ServiceLookup.Of(state, unit.Id))`. Such a unit then draws no number in `WeatherAttrition.Run`, and every later unit in the order draws one place earlier. That is allowed because it happens only with step losses on. With step losses off nothing changes, because `IsExposed` already returns false there.
4. `UnitRepair.Run` prices each unit with `RankBenefits.RepairPrice`.
5. Leave `StrengthPrices.RepairPrice` as the full price. `Prompts/StrengthRuleText.cs` keeps quoting the full price, and Phase 17 adds the discount sentence.

### Phase 14 Tests

- `ServiceRanks.Of`: 0 and 1 give Green, 2 and 4 Seasoned, 5 and 9 Veteran, 10 and above Old Guard.
- Spec check 24: two units of the same birth, one Veteran infantry and one Green, end a turn in the same unsheltered hex in weather neither has a tag for, at High, on the global map. The Green unit loses a step and the Veteran does not. Script the attrition draw so the Green unit's face is under the threshold.
- Spec checks 25 and 27: a Veteran air or naval unit, and a Seasoned unit, still roll for weather where their type rolls, and pay the full repair price.
- Spec check 26: a damaged Old Guard air unit on the global map is repaired for 23 points (45 halved, rounded up), and the hex's production pays 23.
- Spec check 30: a unit that changes owner keeps its rank and benefits.
- Spec check 31: with step losses off, a whole turn with Veteran records resolves to the same state, apart from the records, and draws the same numbers as a turn with no records.

### Phase 14 Documents

`doc/combat-rules-v4.md`:

- Weather attrition (about line 574): Veteran and Old Guard infantry and armor never roll.
- 2.2 Repair in a City (about line 351): Old Guard units pay half, rounded up.
- The Service Record section: rank and its thresholds.
- Add both benefits to Differences From the Reference.

**Commit the phase.**

## Phase 15: Who Receives A Record

**Goal:** a seat's own units carry their records in its view. The facts beside a view carry the records the viewer may read. Nothing else carries a record.

### Phase 15 Steps

1. Add `public ServiceRecord? Service { get; init; }` to `OwnUnit`. `MatchViewProjection` fills it for each own unit that is not a missile, from `ServiceLookup.Of`. `AllSidesView` has no own units and needs nothing. Do not add it to `SeenUnit`.
2. Add `public ServiceRecord? Service { get; init; }` to `UnitBirth`. Add a parameter to `UnitBirths.Of` (and `BirthLedger.For`) that says the viewer may read every record. `UnitBirths.Of` fills `Service` for a unit that is still in the state and is not a missile (a destroyed unit's record is gone, and an empty one would claim it was Green) when any of these holds:
   - the viewer is null, which is an observer of every side;
   - the new parameter is true;
   - the unit's owner is the viewer's seat;
   - the match has ended (`state.Result` is not null, or `state.Phase` is the ended phase; read which one marks the end).
3. `SessionBroadcast` passes the new parameter as true for every observer, including one who views as a seat. It passes false for a seat. Seats' births at the match's end are covered by the ended rule. Count the parameters: `UnitBirths.Of` then has six, which is the limit.
   - `ReplaySteps` calls `UnitBirths.Of` directly. `ReplayRequests` passes true for an observer, and true for a seated player when the hosted match has ended (`State.Result` is not null), because the frames themselves carry no result. Otherwise false.
4. `PlanningState.From` copies each own unit's `Service`, when it is not null, into the `ServiceRecords` of the state it builds. This lets the client's attrition mark and the repair price read the rank through the same Core rules.
5. Confirm that `ViewJson` and `MessageCodec` write and read `ServiceRecord`, including its arrays and its nullable `Aboard`. Add a converter only if a round trip fails. A view or birth from before this change reads with `Service` null.
6. Raise `SignInProtocol.Number` to 5, and add to its comment that views and births began to carry service records. Fix any test that asserts 4.

### Phase 15 Tests

- `MatchViewProjectionTests`: an own unit carries its record. `WhatASeatCannotSeeNeverReachesItsView` gets a case: changing an enemy unit's record leaves seat 1's view JSON identical.
- `UnitBirthsTests`:
  - A seat's own unit has `Service` and an enemy unit has none during a match.
  - Every unit has `Service` after the match ends.
  - An observer of every side gets all.
  - The every-record parameter gives all.
  - A missile has none.
  - The `SeenUnit` member pin stays unchanged.
- `UnitBirthMessageTests`: an observer viewing as a seat gets every unit's record, and a joined seat's messages never hold another seat's record during a match (spec check 17).
- `PlanningState.From` of a view with an own Veteran infantry gives a state whose `ServiceRecords` holds that record.
- A round trip of a view and of births with records through `MessageCodec`.
- A destroyed unit's birth has no `Service`.
- Playback: a seated player gets no enemy record while the match runs and gets all of them once it has ended.

### Phase 15 Documents

- `doc/multiplayer-v1.md`:
  - What a View Holds: own units carry their records, and births carry the records the viewer may read.
  - Observers read all, and everyone reads all after the end.
  - The protocol number is 5.
- `doc/save-files.md`, if it describes what playback shows a seat.

**Commit the phase.**

## Phase 16: The Service Section Of The Unit Tip

**Goal:** the unit tip ends with the Service section exactly as the spec words it. The client's attrition mark and repair price follow rank.

### Phase 16 Steps

1. Add `AgentWars.Presentation/Tooltips/ServiceSection.cs`, a public static class with `Lines(ServiceFacts facts)`. It returns the section's lines, heading included, or empty when there is nothing to show.
   - `ServiceFacts` is a small record holding the map, the settings, the unit's type, the record, the time served in turns, the birth hex and whether the unit is a mercenary now.
   - The heading line is a bold `Service:`, made as `BonusesTip` makes `Bonuses:`.
   - The rows, in order, each made with `HexTooltipLine.Labeled`, follow the spec's tables exactly:
     - **Rank:** the word from `ServiceRanks.Word`, then ` · `, then the time served. Time served is `1 month`, `N months`, `1 week` or `N weeks`, by `map.Profile.IsGlobal`. It is left out at 0 turns, so the row reads `Green`.
     - **Benefit:**
       - `No weather losses` when `RankBenefits.IgnoresWeather` and `RankBenefits.WeatherCanTakeSteps`.
       - `half-price repair`, capitalized when it comes first, when `HalvesRepair`.
       - Join the two with `, `. Leave the row out when it has neither.
     - **Record:** `N fights`, `N kills`, `N hits taken`, each in the singular at 1 and left out at 0, joined with `, `. `hits taken` appears only with step losses on.
     - **Farthest** (infantry and armor): `N hexes from <place>` or `1 hex from <place>`, where the place is `CityHexes.NameOf(map, birth hex)` or `home`. It is left out at 0.
     - **Drops** (infantry): the number, left out at 0.
     - **Sealift** (naval): `N units landed` or `1 unit landed`, left out at 0.
     - **Sorties** (air): the number, then `, N city cells destroyed` or `1 city cell destroyed` when that is above 0. The row is left out at 0 sorties.
     - **Hired** (shown when the unit is a mercenary now, or `Hire` is not `None`):
       - `Raised at <place>`, or `Raised` with no named place, for `Raised`.
       - `Hired from Neutral` for `HiredFromNeutral`.
       - For a mercenary with `None`, which is a unit from an older file: `Hired`.
       - Then `, served N sides` when the count of distinct seats among the former seats and the present owner, when that is a seat, is above 1. Put that count in one Core helper beside `ServiceRecord`, so the tip and any later reader agree.
     - **Honors** (infantry, armor and air): the names of the newest three honors, by `CityHexes.NameOf`, joined with `, `. Then ` +N` when there are more.
   - **Wrapping** (spec, Width): within one comma-separated part, join the words with a no-break space, U+00A0. Examples are `34 city cells destroyed`, a city name of several words, `Raised at Tunis` and `served 2 sides`. Join ` +N` to the last name with U+00A0. The label then wraps only after a comma, or at a space between parts. Write a named constant for U+00A0 and a one-line comment that says why it is there.
   - A missile has no section.
2. Give `UnitIdentity` an `init` member for the service lines, empty by default, beside `Strength`. `BonusesTip.Describe` adds a `SectionGap` and the lines after the Bonuses section when there are any. No signature changes. Check that a record with a list member still compares as the callers and tests expect.
3. `UnitBonusTips.For`:
   - Set the identity's service lines from `ServiceSection.Lines`, built from the unit's birth when `birth.Service` is not null (and from the own unit's `Service` where no birth is found), and leave them empty otherwise. Do it where `FactsFor` builds the identity too, so that every path has them. That covers an enemy unit during a match, which has no section.
   - Time served is `view.TurnNumber - FormedTurn`, never below 0. Use the view's turn member as `UnitBonusTips` already reads the turn.
4. `UnitBonusTips.StrengthOf`: the repair price is `RankBenefits.RepairPrice` with the own unit's `Service`, or `ServiceRecord.Empty` when it is null.
5. The callout's attrition mark needs no change. `PlanningState` now carries own records, so `AttritionRules.IsExposed` leaves out an own Veteran infantry. An enemy unit has no record in that state, so its mark does not depend on rank (spec check 28).
6. Battles: `BattleWiring` passes `FactsFor(unit.Parent)`'s identity to `BattleHexTooltip.UnitTip`, so the lines arrive with it. Confirm that with a test. Records do not change during beats, so the section stays as it stood when the battle began (spec check 18).
7. The Godot tooltip needs no change. It wraps with `WordSmart` within the 320 px tip, and it keeps a word joined by U+00A0 together. Do not widen the tip.

### Phase 16 Tests

Each spec check that the tip can show:

- A new unit shows `Service:` and `Rank: Green` only (check 1).
- After one turn the row reads `Green · 1 month` on the global map and `Green · 1 week` on a regional map (check 2).
- Seasoned, Veteran and Old Guard at 2, 5 and 10 fights under fire (check 3).
- No row ever shows a zero (check 22). Build one record with everything 0 except one count, for each count.
- Honors with five entries show three and ` +2` (check 12).
- A raised mercenary that served two sides shows `Hired: Raised at <place>, served 2 sides`, with U+00A0 inside each part and a plain space after each comma (checks 13, 23). A unit that deserted and was hired back by its first seat shows no `served` part.
- A missile has no section (check 14). An enemy unit's tip has none during a match and has one after the end (check 15). An observer's tip has one for every unit (check 16).
- With step losses off there is no Benefit row and no `hits taken` (checks 7, 31). A Veteran air or naval unit has no Benefit row (check 25).
- A damaged Old Guard own unit's Strength line shows half the price, rounded up (check 26).
- The callout shows no attrition mark for an own Veteran infantry that would otherwise be exposed, and still shows it for a Green one (check 24).
- A battle sub-unit's tip shows its parent's section (check 18).

### Phase 16 Documents

- `doc/ux/stack-callout.md`, which specifies the Bonuses tip:
  - the Service section, its rows and wording, who sees it, and the wrapping rule;
  - the owner's Veteran and Old Guard infantry and armor get no attrition mark;
  - Known Deviations: the section is a feature the reference does not have, and an unbreakable word wider than the tip wraps inside the word instead of ending in an ellipsis, which no shipped city name needs.
- `doc/ux/selection-panel.md` and `doc/ux/hex-tooltips.md` where they describe the same tip.
- `doc/ux/control-tooltips.md`: the attrition mark is not shown for the owner's Veteran and Old Guard units.

**Commit the phase.**

## Phase 17: AI Commanders Learn Rank

**Goal:** with step losses on, a commander reads the two benefits and the rank of its own units, and nothing of any enemy's record. With step losses off, every prompt is byte for byte as before.

### Phase 17 Steps

1. In `AgentWars.Core/Prompts/StrengthRuleText.cs`, add `Rank(RuleTextGates gates)`, which returns null when step losses are off. Otherwise it returns one short paragraph built from `ServiceRanks` and `RankBenefits`, with no copied numbers:
   - Units earn rank from fights in which they were under fire: Seasoned at 2, Veteran at 5, Old Guard at 10.
   - Veteran and Old Guard infantry and armor never lose a step to the weather.
   - Old Guard units are repaired for half price, rounded up.
   - Rank changes no roll.

   Add it in `GameRuleText.BuildRulesSections` beside the attrition text, and in the `rules` tool where the attrition rule is offered.
2. `AssessUnitTool.Describe`: with step losses on, add `rank` to the `self` object, read through `ServiceLookup.Of`, **only when the unit's owner is the commander's seat** and the unit has a rank. The tool also describes enemy units. Never add it through `UnitBonusFields.AddStrength`, and never to an enemy or friendly row.
3. `UnitStatusTable`: add a `Rank` column when any assessment's `unit` object holds `rank`, as the Strength column follows `hitsLeft`. `Build` needs no new parameter. Battle briefings build their own assessments and get no rank, which changes nothing in a battle.
4. Nothing else from the record goes into a prompt, a briefing or a tool answer.

### Phase 17 Tests

- With step losses on:
  - The rules text holds the rank paragraph.
  - The Unit Status table has a Rank column with the own units' ranks.
  - `assess_unit` on an own unit has `rank`, and `assess_unit` asked about a visible enemy unit has none anywhere in its answer.
  - An enemy unit's Old Guard record changes nothing in the commander's briefing (spec check 29).
- With step losses off, the prompt parity tests pass unchanged, which proves the prompts did not change.

### Phase 17 Documents

- `doc/ai-commander-prompts/strategic-prompt.md`: the rank paragraph and the Rank column.
- `doc/ai-commander-prompts/variants.md`: the step losses variant.
- `doc/ai-tools.md`: the `rank` field of `assess_unit`.

**Commit the phase.**

## Phase 18: The Document Sweep

**Goal:** leave the documents true. This phase changes documents only, so its checks are `dotnet build` and `dotnet test AgentWars.Guardrails.Tests`, which reads the documents.

### Phase 18 Steps

1. `doc/how-to-play.md`:
   - A short passage on reading a unit's record: kills are shared by the hitting side, rank comes from fights under fire, and rank gives the two benefits.
   - The damage marks.
   - The new city look.
2. `doc/combat-rules-v4.md`: read the Service Record section and the two benefit passages against the code, and fix any difference.
3. `doc/README.md`: the index entries whose scope changed.
4. `AGENTS.md` and `README.md`:
   - the status line that lists what the map draws: the street grid, the stepped blocks and the lights;
   - what a unit tip shows: the service record;
   - the protocol and format numbers, wherever they are stated.
5. Search `doc/` for each old value this work changed and fix what is still wrong:
   - "six turns", "15°" and "lattice turn" for blocks;
   - `9A948A`;
   - "2/3" in the callout;
   - "format version 10";
   - "protocol" 4.

   Leave the historical documents alone.
6. Confirm the documents never mention farewells, which the owner dropped.

### What To Report

- The numbers the owner may want to tune, and the one file each lives in:
  - rank thresholds in `ServiceRanks`;
  - the benefits in `RankBenefits`;
  - street sizes and colours in `StreetSizes`;
  - light timing, sizes and range in `CityLightLook`;
  - the city turns in `CityTurn`.
- That the rank thresholds are untested in play.

**Commit the phase.**

## Left For The Later Stages

The phases run targeted checks only. These checks belong to the try-the-feature stage and the final review with its full tests, which may start the program. A phase does not run them.

### Trying The Feature

Use a scratch `APPDATA`, `LOCALAPPDATA` and `matches=` folder, scripted commanders only, and no model or key.

- **The fixes:**
  - Click a hex with one own unit and an enemy unit, on the world map and in a battle: the callout opens and nothing is selected.
  - Compare the callout rows and the unit tip with the owner's list: a check on a whole unit, one cross, two crosses on an armor unit with two steps lost.
- **City blocks:** compare with every picture in `.spec/completed/2026-12/2026-12-30-city-blocks-media/` at the same distances, and say plainly what differs. Check:
  - one turn per hex, and the grid parallel to the blocks;
  - lines straight across cell borders, and rubble on the grid;
  - lines gone at the whole map while the tint stays;
  - no grid on water, under hex borders and walls;
  - lights pulsing out of step, absent at nine hexes across, steady with Reduce motion;
  - everything gone with the switch off;
  - lights in a battle on an urban hex;
  - a snowy city;
  - changing relief.
- **The service record:**
  - Compare the tip with `service-air-veteran.png`, `service-by-type.png`, `service-new-unit.png` and `service-enemy-unit.png`.
  - Play a short match with step losses on, and confirm records grow and survive a save and a load.
  - Load a match file saved before this work and confirm it plays, with `Rank: Green` and true time served (spec checks 19, 20). Make that file on the commit `git merge-base origin/main HEAD`, built in a worktree outside the repository.

### Final Review And Full Tests

1. Run every test in the solution, the `TwoProcess` tests included, and `python tools/check_scene.py` after a build and an import.
2. Play matches with scripted commanders to the end of the run, with `--matches` and `--logs` on temporary folders, and read each log for a fault:
   - western Europe and the global map, with step losses on and off;
   - one match with AI-only battles on;
   - one two-process match.
3. Confirm that a match with step losses off resolves to the same final state as on the commit before this work, apart from the new records. Compare the state tables, leaving out the `unit_service_records` key.
4. Measure a busy map with `python -m tools.measure_busy_map`, on this branch and on the commit before this work, and report both. The street meshes and lights are new load.
5. Retake with `python -m tools.doc_shots` the pictures that show the callout or the unit tip (`stack-select-one`, `stack-select-several`, `unit-bonuses-armored`, `unit-origin`), and any that show a city close up.

## What This Plan Leaves Out

- The farewell lines in the turn report, which the owner dropped.
- A hover-planning gate on the callout, which the port does not have.
- Leaving moving units out of the click's unit count, as the reference does.
- Records in the charts, the statistics, the playback and the Forces tab.
- Any record or rank of an enemy unit in an AI prompt.
- Any change to a unit's attack, defense, movement, sight, cost or upkeep from rank.
- Any change to the Electron game or to a recording of it.

## Phases Added After Trying The Feature

The owner asked for these changes to the city look while testing the branch (the last rows of the decisions log). Each phase commits, as above. Targeted tests only.

**Readings taken** (each is in the decisions log): a "hex" in the density sentences is one urban tactical cell, because levels are per cell; a block's grid square is one whose middle lies in its own cell; the added low-level block keeps its cell's footprint width; the cap of 24 per strategic hex counts cells, so it holds up to 48 blocks.

## Phase 19: Streets Beneath The Blocks

**Cause:** `street_grid.gdshader` moves its depth 0.4 world units toward the camera (`depth_lift`, to clear terrain between its corners), which is more than a block is wide, so the lines draw over the lower part of every block.

### Phase 19 Steps

1. `hint_lined.gdshader` writes a stencil value (`stencil_mode write, 1`).
2. `street_grid.gdshader` draws only where that value is absent (`stencil_mode read, compare_not_equal, 1`). The depth lift stays.

### Phase 19 Tests

`dotnet build`; the shader is proven by a client run with a picture, and no shader error in the log.

### Phase 19 Documents

`doc/ux/map-surface.md`, Streets.

## Phase 20: Blocks Stand In Grid Squares

### Phase 20 Steps

1. Add `AgentWars.Presentation/Board/StreetLattice.cs`: the grid of a hex (anchor, city yaw, spacing), shared by `StreetGrid` and the block placement, and the squares whose middles lie in a cell, in an order from a hash of the cell's H3 id.
2. `UrbanSpots.Prepare` places each cell's block at the middle of the first square that is on land (the whole square, and the heap at its own turn), clear of the piece circle, and not reaching into a cell of another strategic hex that is urban. The side is the level's, capped at `StreetSizes.BlockFit` of the line spacing. A cell with no valid square has no block.
3. Remove the thirteen slots, `SlotSite`, `UrbanSlots.Choose` and the narrowing (`UrbanSlots` goes, keeping the spacing and overlap helpers that others read).

### Phase 20 Tests

`StreetLattice`, `UrbanSpots` and the map tests: squares are on the grid lines, one block per square, no overlap across a whole map, dry, clear of the coin, same result twice.

### Phase 20 Documents

`doc/ux/map-surface.md`, Where a block stands and Known Deviations.

## Phase 21: More Blocks And Heaps By Density

### Phase 21 Steps

1. In each strategic hex, the low cells are ordered by a hash and every other one gets a second block, the first chosen by a hash of the hex, so low cells get half as many again. Every medium and high cell gets two.
2. An added block takes a low-level height (`UrbanHeights.Block(Low)`) and no stepped top; its footprint width stays the cell's.
3. `Standing`, `Fallen` and `FallenCells` cap cells, not blocks. A heap lies where each block stood, with its own hash by index.
4. Lights pick only a high cell's first block.

### Phase 21 Tests

Counts by level, added heights in the low band, heaps match blocks, lights never on an added block.

### Phase 21 Documents

`doc/ux/map-surface.md`, the hint table, levels and lights.

## Phase 22: Battle Maps

### Phase 22 Steps

1. `BattleCityCluster` places its blocks and heaps in squares of the battle's grid whose middles lie in the cell, at least the old inner ring from the cell's middle, seeded by the cell's id: six base ones, half again for low cells (9) and twice for medium and high (12), the added ones at low heights.
2. The ring and its turns go. A block whose square is on water is not placed.

### Phase 22 Tests

`BattleCityClusterTests`, `BattleGroundTests`.

### Phase 22 Documents

`doc/ux/map-surface.md`, battle clusters.

## Phase 23: Roads And Railways Beneath The Blocks

**Cause:** `ground_line.gdshader` moves its depth 0.4 world units toward the camera, as the street grid does, so roads and railways draw over the foot of a block.

### Phase 23 Steps

1. Move the body of `ground_line.gdshader` to `ground_line.gdshaderinc`. `ground_line.gdshader` stays for the borders, and a new `ground_line_under_blocks.gdshader` adds the stencil test of the streets, for roads and railways only (`MapDrawOrder.LiesUnderBlocks`).
2. Only blocks and heaps mark the stencil buffer: move the body of `hint_lined.gdshader` to `hint_lined.gdshaderinc` and add `hint_city.gdshader`, which writes the mark. Rocks, dunes and ice floes stop marking, so a road never breaks at one.

### Phase 23 Tests

`MapDrawOrderTests`, `ShaderSourceTests`, `dotnet build`, and a client run with a picture and no shader error.

### Phase 23 Documents

`doc/ux/map-surface.md`, lines and streets.

## Phase 24: Blocks Fill More Of Their Squares

### Phase 24 Steps

1. `StreetSizes.BlockFit` goes from 0.8 to 0.9. A test keeps it under 1 minus the line share, so a block never reaches a street line.

### Phase 24 Tests

`StreetSizesTests`, the block placement and battle cluster tests.

### Phase 24 Documents

`doc/ux/map-surface.md`, where a block stands and Known Deviations.

## Phase 25: Commit The Review Work

**Goal:** commit the review stage's fixes and the 90% fill rule that it built, after their targeted tests, in two commits.

## Phase 26: Measure And Settle The City Fill

### Phase 26 Steps

1. Count blocks, heaps (every city lost) and street patches for the global map and western Europe, against the commit before the fill.
2. Measure with `python -m tools.measure_busy_map` (worst frame of each view), process working set and Godot memory, and the urban spots load log line, against the commit before the fill. Use a scratch profile and `matches=` folder.
3. If a view is over 100 ms or memory grows more than about 25%, enlarge the street spacing shares (world and battle) by the smallest step that fixes it, up to triple, with blocks and heaps widening to fill their squares, and adjust the fill share within 70 to 100% if needed. Re-measure after each change. Otherwise leave both.
4. Take after screenshots at the places of earlier rounds.

### Phase 26 Documents

`doc/ux/map-surface.md`, `doc/architecture-v1.md`, `doc/how-to-play.md`, where they state counts, fill or square size.

**Commit the phase.**

## Phase 27: More Clearance Lights

**Goal:** the owner's answer after seeing the filled cities: the lights grow with the blocks, up to 6 in a hex on the world map and up to 6 on a battle map, still on the tallest blocks.

### Phase 27 Steps

1. `CityLightLook.MostPerHex` goes from 3 to 6.
2. World map: the rule of one light at most in a high cell stays, so the count is the hex's standing high cells, up to 6.
3. Battle maps: one light for every three standing high blocks, rounded up, up to 6, on the tallest.

### Phase 27 Tests

`CityLightTests`.

### Phase 27 Documents

`doc/ux/map-surface.md`, Clearance lights and Known Deviations.

**Commit the phase.**

## Phase 28: State And City Names Read Over City Blocks

**Cause:** names already draw with no depth test after the blocks, but a 1 px halo and a light weight let dark text blend into the gray blocks.

### Phase 28 Steps

1. `PlaceNameStyle.Heavy`: state names and city names get a 2 px opaque halo and more emboldening (`NameFonts`, 0.9 against 0.5). Other names keep their look.

### Phase 28 Tests

`PlaceNameRulesTests`, `CityNamePlacementTests`, and a picture of Paris.

### Phase 28 Documents

`doc/ux/map-surface.md`, Names and Known Deviations.

**Commit the phase.**

## Phase 29: Lower Tall And Medium Blocks

### Phase 29 Steps

1. `UrbanHeights`: the world top goes from 1.20 to 0.96, the medium band to 0.36 to 0.63 and the high band to 0.64 to 0.96. The low band stays, so the three bands never overlap. The battle top scales by the same 0.8.

### Phase 29 Tests

`UrbanHeightsTests`, the block placement, battle cluster and clearance light tests, and pictures.

### Phase 29 Documents

`doc/ux/map-surface.md`, block heights.

**Commit the phase.**

## Phase 30: Wider Buildings That Cover About Nine In Ten Of The Drawn Squares

**Measured:** 19,222 blocks on 32,713 drawn squares (58.8%) on Western Europe and 6,576 on 16,697 (39.4%) on the global map. The empty squares are under the pieces' circles, on named, airport and seaport cells, wet, or too near another hex. Coarsening the grid alone keeps the ratio, so the streets are limited to the squares that can hold blocks, and the spacing is coarsened as far as the block count allows.

### Phase 30 Steps

1. The street overlay is a quad for each square where a block may stand (`StreetGrid.Patch`), prepared with the blocks (`UrbanSpots.Streets`, `BattleGround.Streets`).
2. `StreetSizes.Coarsening` 1.08: street spacing 0.54 (battle 0.216) and battle blocks 8% wider. Western Europe: 16,219 blocks, 89.9%. Global: 5,581 blocks, 90.6%.

### Phase 30 Tests

`StreetGridTests` (coverage on both maps), `StreetSizesTests`, the battle tests, pictures and frame times.

### Phase 30 Documents

`doc/ux/map-surface.md`, `doc/architecture-v1.md`, `doc/how-to-play.md`.

**Commit the phase.**

## Phase 31: Falling Weather From Wider Views And Clearer Rain Clouds

**Goal:** rain and snow particles start at a slightly wider zoom, and rain clouds have more defined shapes and contrast. Snow clouds stay as they are.

## Phase 32: The Smoke Effect And Cinder Sides

**Goal:** a Smoke row in MAP EFFECTS and a `smoke` name for `effects-off=`; the sides of rubble heaps mix the building gray with a glowing cinder orange, seeded by the hex and heap. Reduce motion holds the glow steady.

## Phase 33: Smoke Over Rubble

**Goal:** a plume rises from rubble hexes and battle rubble cells, drifts downwind, grows and fades, at the zooms of rain and snow, in every weather, capped per hex and in total and seeded by the hex. Reduce motion slows it.

## Phase 34: Smoke Documents, Pictures And Measurements

**Goal:** documents updated, frame times and memory compared, screenshots taken, documentation pictures that changed retaken.
