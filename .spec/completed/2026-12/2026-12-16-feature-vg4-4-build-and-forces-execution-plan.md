# Execution Plan: Build and Forces Tabs (G4.4)

This plan builds Milestone G4.4 of [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md): the console's side-wide **Build** tab and its **Forces** order of battle. The reference has only disabled placeholders for both, so the design comes from [doc/ux-specification.md](../doc/ux-specification.md) (Build Tab, Forces Tab) and boards 8 and 9 in [.spec/mockups](mockups/), in that order. Everything the reference already has (the build popups, the console, the rail, the colors) keeps its existing look.

Read the decisions log, [2026-12-16-feature-vg4-4-build-and-forces-decisions.md](2026-12-16-feature-vg4-4-build-and-forces-decisions.md), first. The **User** rows bind. The Design section below follows them.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. Rules 04 (orienting comments: every type and member gets Purpose, When to use, Expected outcome and Exceptions, as the existing code does), 09 (600 lines desirable, 1000 hard, no splitting one class over `partial` files to dodge it), 10 (at most 6 parameters), 11 (no commits unless your run allows one), 12 (no plan labels in code, docs or commits), 13, 14 and 17 apply to every phase.
2. `doc/ux-specification.md`: The Interface Matches the Reference, the Chrome table, Build Tab, Forces Tab and Decisions.
3. `doc/ui-style-guide.md`, for colors, type sizes and chrome rules.
4. `doc/ux/console.md`, `doc/ux/build-popup.md`, `doc/ux/multi-hex-build-popup.md`, `doc/ux/orders-tab.md`, `doc/ux/input-map.md` and `doc/ux/control-tooltips.md`.
5. Boards 8 and 9: `.spec/mockups/08-build-tab.png` and `.spec/mockups/09-forces-tab.png`. The "NEW" badges on them are annotations and are not built.
6. The port code this plan builds on:
   - `AgentWars.Presentation/Panels/ConsoleState.cs`, `ConsoleTab.cs`, `TopBarReadouts.cs`, `SelectionPlace.cs`.
   - `AgentWars.Presentation/Build/BuildPopupModel.cs`, `BuildQueueChange.cs`, `MultiBuildChange.cs`, `BuildPopupTexts.cs`, `QueueMath.cs`, `BuildMarkers.cs`, `HireEntries.cs`.
   - `AgentWars.Presentation/Selection/BuildSelection.cs`, `BuildStep.cs`, `UnitSelection.cs`.
   - `AgentWars.Presentation/Orders/OrderRows.cs`, `OrderDrafts.cs`, `PlanningState.cs`.
   - `AgentWars.Presentation/Surface/CameraGlider.cs`.
   - `AgentWars.Core/Views/MatchView.cs` (`OwnView`, `OwnUnit`, `HexBuildPlan`), `AgentWars.Core/Orders/StandingOrder*.cs`, `AgentWars.Core/Units/UnitLabels.cs`, `UnitCaps`.
   - `AgentWars.Godot/Chrome/ConsoleFrame.cs`, `OrdersTab.cs`, `CommandersTab.cs`, `CommanderCardRow.cs`, `ChromeIcons.cs`, `ChromeTheme.cs`, `BuildPopup.cs`, `BuildPopupParts.cs`, `PopupLayer.cs`.
   - `AgentWars.Godot/Play/MatchChrome.cs`, `PanelHost.cs`, `BuildHost.cs`, `HirePopups.cs`, `MatchMap.cs`, `PlayedMatch.cs`, `ChartsHost.cs` (the pattern for a `Node` that takes a key), `MatchMessages.cs` (the pattern for a class that owns one piece of chrome).
   - `AgentWars.Godot/Terrain/CameraRig.cs` (`FitTo`).
   - The tests `AgentWars.Presentation.Tests/Build/BuildPopupModelTests.cs` and `AgentWars.Presentation.Tests/Board/OpeningMatch.cs`. They show how to start a real match on `western_europe` and take a seat's view. Use the same fixture (`[Collection(LoadedMapsGroup.Name)]`, `MapFixture`).

### What Already Exists and Must Not Be Rebuilt

- **The view has everything.** `MatchView.Own` holds the seat's units (`OwnUnit`: `Id`, `Cell`, `IsMercenary`, `Carrier`, `OriginCode`), standing orders, build plans (`HexBuildPlan`: queue, `StoredPoints`, `KeepBuilding`), credits and hire orders. `PlanningState.From(map, view)` turns a view into the `MatchState` that the popup models read. **No host or Core change is needed.** If you think one is, stop and report it as a question.
- **The build popups and every edit they send.** `BuildPopupModel.Create` already works out a hex's production text, queue, pause note, Keep building and whether Keep building can change. `BuildQueueChange.Keep` and `KeepBuildingEdit` are the Keep building edit. `MultiBuildChange.Seed` and `Apply` write a template to several hexes. Reuse them. Don't copy their logic.
- **Map shift-click selection** (`BuildSelection.Click`) and the template seeding in `BuildHost.SeedTemplate`. The Build tab's "Edit selected together" goes through the same seeding.
- **Orders tab row presses.** `MatchChrome` already turns an Orders row press into `input.Select(input.Selection.PressRow(unit, shift))`. Forces rows do the same thing.
- **The observer fit.** `CameraRig.FitTo` glides the camera for 0.45 seconds and takes the shortest way around a map that wraps. The camera move to a hex reuses it.

### Do Not Touch

- `AgentWars.Host` and `AgentWars.Core`. Another branch owns `AgentWars.Host/Sessions`, `StrategicTurn`, `StoredStates` and the match file format.
- The selection panel, the Orders, Reports and Commanders tabs, and the Players tab, which stays disabled with its tip.
- The preview's "coming soon" list and the Known Issues list in `doc/devleopment-plan-godot-v2.md`.
- The reference clone. It is read-only.

### Files Near Their Size Limit

Check each file you edit with `wc -l` after every phase.

| File | Lines now | What to do |
|---|---|---|
| `AgentWars.Godot/Terrain/CameraRig.cs` | 599 | Only the change below to `FitTo`: one `<param>` line and one expression. It must end at 600 lines or fewer |
| `AgentWars.Godot/Play/MatchChrome.cs` | 595 | Add no line. Change only `_builds.Tick();` in `_Process` to `_builds.Tick(delta);` |
| `AgentWars.Godot/Play/BuildHost.cs` | 546 | Moving `SelectionPlaceName` out (first phase) frees about 12 lines before the camera phase adds about 50. If it still passes 600, move `ShowHireOnly` into `HirePopups` as a method that takes the popup layer |
| `AgentWars.Godot/Play/MatchMap.cs` | 559 | Add `FocusOn` only |
| `AgentWars.Godot/Play/PlayedMatch.cs` | 533 | Add only the wiring lines that the console phases name |
| `AgentWars.Godot/Chrome/ConsoleFrame.cs` | 466 | It hosts the two new tabs. Their content lives in their own controls. If it passes 600, move the rail button building into a new `ConsoleRail` control |

### Commands

Run from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
```

`dotnet build` must finish with no warnings, because warnings are errors here. Each phase lists its targeted test filter. Run no full suite, no Godot load check and no smoke test in these phases: the final review stage runs every suite and the Godot load check. Build before you trust a test command that doesn't build.

---

## Design

This section settles what the specification leaves open. The decisions log records each choice.

### Where the Tabs Are Enabled

- Build and Forces are enabled for a seat that plays a match, knocked out or not, and disabled while observing and in a replay (an Electron recording). Observing already disables Orders, and both new tabs show only this seat's hexes and units.
- A replay needs no flag of its own: `ReplayFrames` always builds its boards with `observing: true`, so `MatchChrome` already passes `observing = true` to `ConsoleFrame.Show` in a replay. The observing rule covers both. Don't add an `IsReplay` to `ConsoleState` or `ConsoleFrame`.
- When observing starts, a console that was on Build or Forces moves to Command, as one on Orders already does.
- A knocked-out seat has no hexes or units. Its tabs show an empty state: "You hold no build hexes." and "You have no units."
- Each enabled tab gets a tip (`ControlTipKind.BuildTab`, `ControlTipKind.ForcesTab`) in the form of the other tab tips: "Show every build queue you own, with production, credits and fielded units against their caps. Click the selected tab to hide the console and widen the map." and "Show your order of battle, grouped by unit type, with each unit's hex and status. Click the selected tab to hide the console and widen the map." Players keeps "Players is not available in this version."

### The Header

The console header row already has the title and a muted subtitle.

- **Build:** the title "Build". The subtitle is "{n} build hexes", or "1 build hex".
- **Forces:** the title "Forces". The subtitle is "{fielded} + {m} mercenaries" when the seat has mercenaries ("1 mercenary" for one), otherwise "{fielded} units" ("1 unit" for one). Fielded counts units that are not mercenaries, as the top bar's Forces readout does.

The first line of each tab's content is a muted sentence from the boards:

- Build: "Every queue you own, in one place. Click a row to fly the camera there and open its build popup."
- Forces: "Your order of battle. Click a unit to select it and fly the camera to it."

### The Build Tab

**Which hexes are listed.**

- A **build hex** is one where `BuildMarkers.IsBuildHex` is true for this seat. These are the hexes that get a build marker on the map.
- A **hire hex** is one in `HireEntries.Of(...)`, the set that `BuildHost`'s `HirePopups.Hexes` already holds. A hire hex can also be a build hex.
- A **hire-only hex** is a hire hex that is not a build hex.

**The summary** sits under the intro sentence and comes from one new helper, `SideTotals`, that the top bar uses too, so the two never disagree:

- PRODUCTION: "⚒︎{n} /turn", the same number as the top bar's Production readout.
- CREDITS: "¤{n}", the view's credits.
- UPKEEP: "¤{n} /turn", the mercenary upkeep that the top bar's Credits readout adds.
- RESERVED: "¤{n}", the sum of `HireOrders.ReservedCredits`.
- FIELDED AGAINST CAPS: five meters in order, "Inf", "Arm", "Nav", "Air" and "Msl". Each shows "{fielded}/{cap}" and a thin bar. Fielded counts this seat's units of that type that are not mercenaries, and the cap is `UnitCaps.ForSize(view.Settings.Size).For(type)`. A full meter (fielded at or over the cap) shows its number and bar in the warning color. The others show the accent color.

**The filters** are a row of flat toggle buttons, one chosen at a time, each reading "{name} {count}": All, Building, Paused, Idle and Hire. All is chosen at first. The choice lasts while the client runs.

- **All:** every build hex.
- **Paused:** a build hex whose `BuildPopupModel.PausedNote` is not null.
- **Building:** a build hex that is not paused and has a queue or Keep building on.
- **Idle:** a build hex that is not paused, with an empty queue and Keep building off.
- **Hire:** every hire hex, including the hire-only ones.

A hire-only hex shows only under Hire.

**The rows** are cards, one per hex. A hex's **production** here is its capacity, `context.State.Infrastructure.GetValueOrDefault(cell).UrbanCells`, the number the popup's `ProductionText` and `QueueMath.Turns` use (damaged infrastructure counts). Build hexes are sorted by production, highest first, then by hex code (ordinal). Hire-only hexes come after them, sorted by hex code. Each card has:

- **Line 1:** the place name in semibold, then the hex code in muted text in parentheses, as "Chicago (C4)". The name is `SelectionPlace.Name(context, cell)` (a new helper, below). When there is no name, the card shows the code alone, without parentheses. On the right, the popup's production text, `BuildPopupModel.ProductionText`. A hire-only hex shows nothing on the right, because it may not be this seat's hex (`HireEntries` also lists explored hexes where neutral mercenaries are offered).
- **Line 2:** one chip per queue entry, reading `BuildPopupTexts.ItemLabel(item)`, with " ×{count}" when the count is above 1. When the queue is empty and Keep building is on, there is one chip for the item it keeps building. On the right, the **Keep building pill** (see below). A hire-only hex has no chips and no pill.
- **Line 3:** a progress bar and a status on the right.
  - Progress is `StoredPoints` divided by the cost of the next item (the first queue entry, or the kept item `HexProduction.KeepBuilding` when the queue is empty), clamped to 0 to 1. The cost is `BuildRules.ItemCost(rules, item)`. It is 0 when there is no next item or the cost is 0.
  - The status is one of these:
    - The pause note, exactly as the popup shows it, in the warning color, when the hex is paused.
    - "next in {n} turns", or "next in 1 turn", when it is building. The number is `QueueMath.Turns(rules, [next item × 1], StoredPoints, capacity)`, the popup's own arithmetic with the capacity defined above, and "?" when that is null.
    - "Nothing queued" when it is idle.
    - "Mercenaries for hire" for a hire-only hex, with no progress bar.

**The Keep building pill** is a small toggle button reading `BuildPopupTexts.KeepLabel` ("Keep building"). It is on when the hex keeps building.

- A press sends `KeepBuildingEdit(cell, on)` to the host at once, as the popup's checkbox does.
- It is disabled when `BuildPopupModel.KeepEnabled` is false, and while a turn plays back.
- **A press on the pill never opens the popup and never changes the row selection.** The pill is a `Button` with `MouseFilter.Stop`, so the card's `GuiInput` never sees the press. The press is also routed as its own kind of press through `BuildTabState` (below), so tests prove the rule.
- A popup that is already open still closes on the pill press, because `PopupLayer` closes its popup on any press outside it. That is the existing rule for every popup, and the pill does not work around it.

**Card input.** Every control inside a card except the pill has `MouseFilter.Ignore`, so a press on the progress bar, a chip or a label reaches the card's `GuiInput`. In Godot a child with `MouseFilter.Stop` (the default for most non-`Label` controls, including `ProgressBar` and `PanelContainer`) would take the press. The same applies to the Forces rows and group headers.

**Clicks.**

- **A click on a card** with no Shift clears the tab's selection. The camera glides to the hex, keeping its zoom, and when the glide settles the hex's popup opens there: the build popup with its Hire tab for a build hex, or the hire popup for a hire-only hex. While a turn plays back, the camera still glides but no popup opens, as with the map's markers.
- **Shift-click on a build hex card** adds the hex to the tab's selection, or takes it out when it is already in. The selection keeps the order of the clicks. Shift-click on a hire-only card does nothing. Selected cards have the gold border of board 8.
- **The footer** holds the "Edit selected together" button and a muted note on its right: "Shift-click rows to select" while fewer than two cards are selected, "{n} selected" otherwise. The button is enabled when two or more build hexes are selected and no turn plays back.
- **Edit selected together** follows the user's decision. It glides to the first selected hex and selects the hexes on the map (their markers show as selected). When the glide settles it makes the first selected hex's queue the template, writes it to every selected hex, and opens the multi-hex build popup there. This is exactly what shift-clicking a second marker does on the map. The tab's own selection is then cleared, and the popup owns it.
- A new view drops hexes from the tab's selection that are no longer build hexes.

### The Forces Tab

**Grouping.** One group for each unit type in this order: Infantry, Armor, Naval, Air and Missile. The header reads the type's name on the left and "{fielded} of {cap}" on the right. Fielded leaves mercenaries out, as in the summary. A chevron shows whether the group is open. Every group starts open, and a click on the header folds or unfolds it for as long as the client runs. A group with no units after the filter and search is hidden. Every row shows: there is no "13 more" cut-off.

**The rows.** Each row shows:

- the unit's origin flag, from `OwnUnit.OriginCode` through the same `FlagAtlas` the Orders tab rows use;
- the name, `UnitLabels.Of(id)`, with a small "¤ merc" tag under it for a mercenary;
- the hex code of `OwnUnit.Cell`;
- the status on the right, with "Idle" in the warning color, as on board 9.

A row is highlighted while its unit is in the map's selection.

**Status.** `UnitStatuses.Of` gives each unit a kind and a text. The first rule that matches wins:

| Rule | Kind | Text |
|---|---|---|
| `Carrier` is set | Embarked | "Embarked, {UnitLabels.Of(carrier)}" |
| A ferry draft this turn | Moving | "Ferry → {code}" |
| A ranged attack draft | Acting | "Fire → {code}" |
| An air strike draft | Acting | "Strike → {code}" |
| An air drop draft | Acting | "Air drop → {code}" |
| A missile launch draft | Acting | "Launch → {code}" |
| A standing order holding on its own hex (`Status == Holding` and `Target` null or equal to the unit's cell), of type Defend | Holding | "Defend" |
| The same, of type Hold fire | Holding | "Hold fire" |
| The same, of any other type | Idle | "Idle" |
| A Defend order with `Status == Holding` and a `Target` other than the unit's cell (an air unit defends another hex from where it stands) | Holding | "Defend → {target code}" |
| A March or Defend order that is not holding on its own hex | Moving | "Moving → {target code}", or "Moving" with no target |
| A Pursue order that is not holding | Acting | "Pursuing" |
| A Patrol order that is not holding | Acting | "Patrolling" |
| A Hold fire order that is not holding on its own hex | Holding | "Hold fire" |
| No standing order and no draft | Idle | "Idle" |

This is the user's rule for idle: not embarked, nothing drafted this turn, and either no standing order or one holding on the unit's own hex, with Defend and Hold fire showing their own names. Codes come from `HexCodes.For(map)`, with "?" when a cell has no code.

**Filters.** One chosen at a time, each reading "{name} {count}": All, Idle (kind Idle), Moving (kind Moving), Embarked (kind Embarked) and Mercenary (`IsMercenary`). All is chosen at first.

**Search.** A field with the placeholder "Find a unit or hex". It keeps a row whose name or hex code contains the trimmed text, ignoring case (`StringComparison.OrdinalIgnoreCase`). An empty field keeps every row.

**Sort.** An option button reading "Sort: Type", "Sort: Hex" or "Sort: Status". Groups always stay by type, and the choice orders the rows inside each group:

- **Type** (the default): by `UnitId` order.
- **Hex:** by hex code (ordinal), then by `UnitId`.
- **Status:** by kind in the order Idle, Moving, Embarked, Holding, Acting, then by `UnitId`.

**Clicks.** A click on a row does what an Orders row does: `input.Select(input.Selection.PressRow(unit, shift))`. The camera then glides to the unit's hex, keeping its zoom.

- **An embarked unit's row only glides the camera** and leaves the selection as it is. The map never selects a carried unit (`MapInput.IsSelectable` requires `Carrier is null`), and the stack callout makes cargo rows unselectable, so the Forces tab must not put one in the selection either. The row model carries `IsSelectable` (false when `Carrier` is set) for this.

**Next idle unit.** The footer holds a "Next idle unit" button and a muted note, "{n} idle · key N". The button is disabled when no unit is idle.

- The idle units, in the default order (type, then `UnitId`), ignoring the filter and the search, form a ring.
- When the map's selection is exactly one unit and that unit is in the ring, the next unit after it is chosen, wrapping around. Otherwise the first unit is chosen.
- The chosen unit becomes the whole selection, and the camera glides to its hex.
- **The N key** does the same when the Forces tab is enabled, map input is enabled, no text field has focus, there are no modifiers, the key is not a repeat, and the charts dialog, the game menu, Settings and the end dialogs are all closed. It works whichever tab is open.

### The Camera Glide to a Hex

- `CameraRig.FitTo(UnitFit fit)` becomes `FitTo(UnitFit fit, bool keepZoom = false)`. With `keepZoom` it keeps `Pose.Distance` and moves only the target. The observer's fit keeps calling it without the flag.
- `MatchMap.FocusOn(HexCell cell)` builds the fit for the one hex with `UnitFits.Of(frame, [cell], width, height)`, as `FrameUnits` does, calls `FitTo(fit, keepZoom: true)`, and then sets `_shiftedPixels = 0f`, as `FrameUnits` does. The reset matters: the console is always open when a row is pressed, and `FollowConsole` then shifts the glide (through `CameraGlider.Shift`) by half the console's width, so the hex ends in the middle of the part of the map the console does not cover. Without it the hex would end at the window's middle, close to the console's edge.

### Opening a Popup After the Glide

`BuildHost` gets `OpenListed(ImmutableArray<HexCell> hexes)`:

1. It does nothing without a view or while a turn plays back.
2. It closes any popup of its own (`CloseOwn`).
3. It sets the map's build selection with the new `BuildSelection.Choose(hexes)`, and calls `Refresh(true)` so the markers show as selected at once.
4. It keeps the returned step as a waiting step and resets `_settle`.

`Tick(double delta)` (it takes the frame's delta now, from `MatchChrome._Process`) feeds the anchor hex's screen point (`_markers.ScreenOf`) and the delta to a new `SettledPoint`. **The glide is over** when at least `CameraGlide.FitSeconds` of frame time has passed since the wait began **and** the last two points are within 1 px of each other on both axes.

- Both conditions are needed. The glide eases in with a cubic curve (`CameraEasing`), so over its first frames the point moves well under 1 px a frame and would look still. The frame time is the glide's own clock (the rig steps the glide by the same frame delta), not a wall-clock timer, so a slow machine waits exactly as long as the glide lasts. The stillness check then covers a glide that the player's own pan, zoom or rotation extended.
- When it is over, the host sets `_at` to the point (so a later redraw of the popup, after an edit or a new view, stays there), runs `SeedTemplate(step)` (which writes the template for a multi-hex step), runs `Show(step, _at)`, calls `Refresh(true)`, and clears the wait.

A marker press, `CloseOwn`, `OnClosed`, a view that is no longer in planning, and a view whose `Prune` changes the selection all drop a waiting step.

---

## Phases

Each phase ends in a state that builds with no warnings and passes its targeted tests, and could be committed alone. Earlier phases add only Presentation code and the camera hook, so nothing a player sees changes until the Build tab phase enables its tab.

### Phase 1: Shared Helpers

**Goal:** the small pieces that the later phases share, each tested on its own.

1. **`AgentWars.Presentation/Panels/SideTotals.cs`** (new, static):
   - `int Production(GameMap map, MatchView view, IReadOnlySet<SeatId> sides)`: move the production sum out of `TopBarReadouts.Create` unchanged (controlled hexes, not `NeutralBorder`, damaged infrastructure first).
   - `int Upkeep(GameMap map, MatchView view)`: move the upkeep sum out of `TopBarReadouts.Credits`.
   - `int Reserved(MatchView view)`: the sum of `view.Own.HireOrders` `ReservedCredits`.
   - `int Fielded(MatchView view, UnitType type)`: this seat's own units of that type that are not mercenaries.
   - Change `TopBarReadouts` to call `Production`, `Upkeep` and `Reserved`. Its output must not change.
2. **`SelectionPlace.Name(HexTooltipContext context, HexCell cell)`** in `AgentWars.Presentation/Panels/SelectionPlace.cs`: the joined text of `Caption`, or null when it is empty. Move `BuildHost.SelectionPlaceName` here and have `BuildHost` call it.
3. **`BuildSelection.Choose(ImmutableArray<HexCell> hexes)`** in `AgentWars.Presentation/Selection/BuildSelection.cs`. It takes the distinct hexes, keeping their order.
   - No hexes: `Clear()` and return a `Close` step.
   - One hex: `Hexes = [hex]`, `PopupHex = hex`, and return `OneHex` with that anchor.
   - Two or more: `Hexes = hexes`, `PopupHex = hexes[0]`, and return `ManyHexes` with `Anchor = hexes[0]`, `Seed = hexes[0]` and `Joined = null`.
4. **`AgentWars.Presentation/Panels/SettledPoint.cs`** (new, a small mutable class), built with the least time to wait in seconds (the caller passes `CameraGlide.FitSeconds`): `bool Feed((double X, double Y)? point, double seconds)`. It adds `seconds` to the time waited, and is true when the time waited has reached the least time and the point and the one fed before it are both present and within 1 px on both axes. A null point forgets the last point but keeps the time waited. `Reset()` forgets the last point and the time waited.

**Tests** (happy paths and the essential failures only):

- `AgentWars.Presentation.Tests/Panels/SideTotalsTests.cs`:
  - On an opening `western_europe` match, `Production` for seat 1 equals the number in the top bar's Production readout.
  - `Fielded` counts a seat's infantry and leaves a mercenary out. Build the mercenary case by adding an `OwnUnit` with `IsMercenary: true` to a view with `with`.
  - `Reserved` sums two hire orders.
- `BuildSelectionTests` (it exists in `AgentWars.Presentation.Tests/Build/`): `Choose` with none, one and three hexes gives Close, OneHex and ManyHexes, with seed and anchor on the first hex. Duplicates are dropped.
- `AgentWars.Presentation.Tests/Panels/SettledPointTests.cs`: a moving point is not settled; the same point twice after the least time is; the same point twice before the least time is not (the slow start of an eased glide); a null in between forgets the point; `Reset` starts the time again.
- The existing top bar tests still pass. Find them with `grep -rln "TopBarModel\|TopBarReadouts" AgentWars.Presentation.Tests`.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SideTotals|FullyQualifiedName~BuildSelection|FullyQualifiedName~SettledPoint|FullyQualifiedName~PanelModel|FullyQualifiedName~BuildPopupModel"`. Add the top bar test class you found to the filter.

### Phase 2: The Build Tab's Model

**Goal:** everything the Build tab shows and decides, as plain Presentation code.

New files in `AgentWars.Presentation/Build/`:

- **`BuildTabFilter.cs`:** the enum `All, Building, Paused, Idle, Hire`.
- **`BuildRowKind.cs`:** the enum `Building, Paused, Idle, HireOnly`.
- **`BuildTabRow.cs`:** a record with:
  - `Cell`, `Code`, `Name` (nullable), `ProductionText`, `Chips` (`ImmutableArray<string>`);
  - `KeepBuilding`, `KeepEnabled`, `Progress` (a double from 0 to 1), `StatusText`, `IsWarning`, `Kind`;
  - `CanHire` (a hire hex) and `IsBuildHex`.
- **`CapMeter.cs`:** a record `(string Label, int Fielded, int Cap)` with `IsFull => Fielded >= Cap`.
- **`BuildTabSummary.cs`:** a record with `ProductionText`, `CreditsText`, `UpkeepText`, `ReservedText` and `ImmutableArray<CapMeter> Caps`.
- **`BuildTabModel.cs`:** `static BuildTabModel Create(HexTooltipContext context, MatchView view, IReadOnlySet<HexCell> hireHexes)`, which returns:
  - `Summary`, `Rows` (all of them, in the Design's order) and `Subtitle` ("{n} build hexes");
  - `int Count(BuildTabFilter filter)` and `ImmutableArray<BuildTabRow> Shown(BuildTabFilter filter)`;
  - `IsEmpty` with `EmptyText` ("You hold no build hexes.").

  It builds each build hex's row from `BuildPopupModel.Create(map, state, viewer, cell, code, name)`. It uses the model's `PausedNote`, `ProductionText`, `KeepBuilding` and `KeepEnabled`, and reads `StoredPoints` and the kept item from `state.Production`. A null viewer, or a knocked-out seat, gives an empty model.
- **`BuildTabPress.cs`:** a record `(BuildTabPressKind Kind, HexCell Cell, bool Shift)`, where `BuildTabPressKind` is `Row, Keep`.
- **`BuildTabState.cs`:** an immutable record with `Filter` and `Selected` (`ImmutableArray<HexCell>`, in click order) and these members:
  - `Choose(BuildTabFilter)`.
  - `BuildTabStep Press(BuildTabPress press, BuildTabModel model, bool playing)`. `BuildTabStep` is a record `(BuildTabState State, HexCell? Open, SeatEdit? Edit)`. The rules:
    - **Row, no Shift:** selection cleared, `Open = cell`.
    - **Row, Shift, build hex:** toggle in the selection, no `Open`.
    - **Row, Shift, hire-only:** no change.
    - **Keep:** `Edit = new KeepBuildingEdit(cell, !row.KeepBuilding)` when the row's `KeepEnabled` is true and `playing` is false, otherwise no edit. The state is unchanged and `Open` is null.
  - `CanEditTogether => Selected.Length >= 2`, and `Together()`, which returns the selected hexes and a state with an empty selection.
  - `Keeping(BuildTabModel model)`, which drops selected hexes that are no longer build hexes.
  - `FooterNote`: "Shift-click rows to select" or "{n} selected".

**Tests** in `AgentWars.Presentation.Tests/Build/BuildTabModelTests.cs` and `BuildTabStateTests.cs`, on an opening `western_europe` match for seat 1, as `BuildPopupModelTests` sets one up:

- The rows hold exactly the build hexes, sorted by production and then code, and their count is the subtitle's number.
- A hex given a queue (set `state.Production` or the view's `Own.Queues` with `with`) counts as Building, shows one chip per entry with " ×2" for a count of 2, and has a "next in" status. A hex with nothing queued counts as Idle with "Nothing queued".
- A paused hex (a queue whose next unit type is at its cap) counts as Paused, with the popup's exact pause note and `IsWarning`.
- A hire-only hex appears under Hire and not under All.
- The summary's production equals `SideTotals.Production`, and the infantry meter is full when the seat is at its infantry cap.
- **The Keep pill, as the user asked:**
  - A Keep press on a row with Keep building off gives `KeepBuildingEdit(cell, true)`, and on a row with it on gives `KeepBuildingEdit(cell, false)`.
  - A Keep press never sets `Open` and never changes `Selected`, even when the row was selected.
  - A Keep press gives no edit when `KeepEnabled` is false, or while `playing` is true.
- A row press without Shift opens the hex and clears the selection. Shift toggles a build hex in and out and ignores a hire-only hex. `Together()` returns the hexes in click order and clears the selection.
- A knocked-out viewer gives an empty model with the empty text.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~BuildTab"`.

### Phase 3: The Forces Tab's Model

**Goal:** the order of battle, unit statuses and Next idle unit, as plain Presentation code.

New folder `AgentWars.Presentation/Forces/`, with tests in `AgentWars.Presentation.Tests/Forces/`:

- **`UnitStatusKind.cs`:** the enum `Idle, Moving, Embarked, Holding, Acting`, in the Status sort order.
- **`UnitStatus.cs`:** a record `(UnitStatusKind Kind, string Text)`.
- **`UnitStatuses.cs`:** `static ImmutableDictionary<UnitId, UnitStatus> Of(GameMap map, MatchView view, OrderDrafts drafts)`, following the table in the Design exactly. Read `view.Own.StandingOrders` and each draft list of `OrderDrafts`.
- **`ForcesFilter.cs`:** `All, Idle, Moving, Embarked, Mercenary`. **`ForcesSort.cs`:** `Type, Hex, Status`.
- **`ForcesTabRow.cs`:** a record with `Unit` (`UnitId`), `Name`, `OriginCode`, `IsMercenary`, `Cell`, `Code`, `Status` and `IsSelectable` (false for an embarked unit). Don't name it `ForcesRow`: `AgentWars.Presentation.Lobby.ForcesRow` already exists.
- **`ForcesGroup.cs`:** a record with `Type`, `Title` ("Infantry", "Armor", "Naval", "Air", "Missile"), `CountText` ("{fielded} of {cap}") and `Rows`.
- **`ForcesTabState.cs`:** an immutable record with `Filter`, `Search`, `Sort` and `Folded` (`ImmutableHashSet<UnitType>`), and the `with`-style changers `Choose`, `Searching`, `Sorting` and `Toggle(UnitType)`.
- **`ForcesTabModel.cs`:** `static ForcesTabModel Create(GameMap map, MatchView view, OrderDrafts drafts)`, which returns:
  - `Subtitle` (see the Design), `IsEmpty` with `EmptyText` ("You have no units.");
  - `int Count(ForcesFilter filter)` and `ImmutableArray<ForcesGroup> Groups(ForcesTabState state)`, filtered, searched and sorted, leaving out groups with no rows;
  - `ImmutableArray<UnitId> Idle`, in default order, and `IdleNote` ("{n} idle · key N").
- **`NextIdleUnit.cs`:** `static UnitId? After(ImmutableArray<UnitId> idle, UnitSelection selection)`, with the ring rule of the Design.

**Tests** (an opening `western_europe` match, seat 1, with units and orders changed through `with` on the view):

- `UnitStatusesTests`:
  - A unit with no order is Idle.
  - A March that is holding on its own hex is Idle.
  - A March en route shows "Moving → {code}".
  - Defend holding on its own hex shows "Defend" and is not Idle, and a Defend holding with another hex as its target shows "Defend → {code}".
  - A missile's automatic Hold fire shows "Hold fire".
  - A unit with a `Carrier` shows "Embarked, {carrier name}", and its row is not selectable.
  - A ranged attack draft shows "Fire → {code}" and makes an otherwise idle unit not Idle.
- `ForcesTabModelTests`:
  - The groups come in type order with "{n} of {cap}", and a mercenary is listed but not counted.
  - The filter counts are right.
  - A search on a hex code or part of a name ignores case.
  - Sort by Hex orders rows by code.
  - The subtitle reads "{n} units" without mercenaries and "{n} + 1 mercenary" with one.
- `NextIdleUnitTests`: with no selection it takes the first, after the last it wraps to the first, a selection of a non-idle unit gives the first, and an empty ring gives null.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Forces|FullyQualifiedName~UnitStatuses|FullyQualifiedName~NextIdleUnit"`.

### Phase 4: The Camera Glide and Listed Popups

**Goal:** the map can glide to a hex and open a build or hire popup there, or the multi-hex popup for several hexes. No tab calls it yet.

1. **`CameraRig.FitTo(UnitFit fit, bool keepZoom = false)`:** the distance is `keepZoom ? Pose.Distance : CameraFit.Distance(...)`. Add a `<param>` line and update the summary's Purpose line in place. The file must end at 600 lines or fewer.
2. **`MatchMap.FocusOn(HexCell cell)`**, with full orienting comments, as described in the Design.
3. **`BuildHost`:**
   - `public IReadOnlySet<HexCell> HireHexes => _hires.Hexes;`
   - `public void OpenListed(ImmutableArray<HexCell> hexes)`, and a private `BuildStep? _waiting` with a `SettledPoint _settle`.
   - `Tick()` becomes `Tick(double delta)`, which runs the wait (as the Design describes) before its existing `Refresh(false)`.
   - `Press`, `CloseOwn`, `OnClosed`, and `Use` when the phase is not planning or when `Prune` returns a step, set `_waiting = null` and `_settle.Reset()`.
   - Don't change the marker click rules.
4. **`MatchChrome._Process`:** change `_builds.Tick();` to `_builds.Tick(delta);`. This is the only change to `MatchChrome` in the whole plan, and it adds no line.
5. **Wiring for the next phases:** none yet.

**Tests:** this phase is Godot glue with no new logic beyond the pieces Phase 1 tested. Run those tests again with the build.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~BuildSelection|FullyQualifiedName~SettledPoint|FullyQualifiedName~CameraGlide"`. Check `wc -l` for `CameraRig.cs`, `MatchMap.cs` and `BuildHost.cs`.

### Phase 5: The Build Tab on Screen

**Goal:** the Build tab works in a match. Forces stays disabled.

1. **`ConsoleState`:** `IsEnabled(ConsoleTab tab, bool observing = false)` keeps its signature. Build is enabled unless observing, and Forces stays disabled until the next phase. `Observing(true)` moves a console on Orders or Build (and later Forces) to Command. Update the orienting comments of `IsEnabled`, `Observing`, `IsObserving` and of the `Build` and `Forces` members of `ConsoleTab` (they still say "Never yet" and "Disabled"), and the summary of `ConsoleTab` itself.
2. **`ControlTipKind.BuildTab`** and its text in `ControlTips`. Add the case to the `SetTip` switch in `ConsoleFrame`.
3. **`AgentWars.Godot/Chrome/BuildTab.cs`** (new `VBoxContainer`): the intro sentence, the summary block (four readouts and five meters), the filter row, a `ScrollContainer` of cards that expands to fill, the empty text, and the footer (button and note).
   - Events: `Pressed(BuildTabPress)`, `FilterChosen(BuildTabFilter)` and `TogetherPressed`.
   - `Show(BuildTabModel model, BuildTabState state, bool playing)` rebuilds the cards. Keep the scroll place across a rebuild.
4. **`AgentWars.Godot/Chrome/BuildQueueCard.cs`** (new `PanelContainer`): one card.
   - The card's `GuiInput` raises a Row press, with Shift from the event.
   - The pill is a toggle `Button` with `MouseFilter = Stop` and `FocusMode = None`. Its `Pressed` raises a Keep press.
   - Use `ChromeTheme` and `ChromeColors` only, and no new colors. Selected cards get a gold border in the color that `BuildMarkerLayer` uses for a selected marker (find it there, and don't add a new color). The warning text uses the color the pause note already uses in `BuildPopupParts`.
5. **`ConsoleFrame`:**
   - Add `public BuildTab Build { get; }` and `public void ShowBuild(BuildTabModel model, BuildTabState state, bool playing)`, which stores the subtitle and forwards the rest.
   - Add the tab's control to `bodyColumn`, visible only while Build is selected and unfolded.
   - Change `Refresh` to a `switch` on `_state.Selected` for the title, subtitle and visible content. The rail loop already asks `ConsoleState.IsEnabled(tab, _observing)` and needs no change.
6. **`AgentWars.Godot/Play/BuildTabHost.cs`** (new class, the `MatchMessages` pattern), built with `(MatchChrome chrome, MatchMap map, Action<SeatEdit, int> send)`:
   - `OnView(GameMap map, MatchView view, SeatId? player)` builds a `HexTooltipContext` from `PlanningState.From(map, view)`, makes the model with `chrome.Builds.HireHexes`, prunes the state with `Keeping`, and calls `ShowBuild`.
   - On `Pressed`, it runs `BuildTabState.Press(press, model, chrome.Playing)`. An `Edit` goes to `send(edit, view.TurnNumber)`. An `Open` runs `map.FocusOn(cell)` and then `chrome.Builds.OpenListed([cell])`.
   - On `TogetherPressed`, when `CanEditTogether` holds, it runs `Together()`, `map.FocusOn(first)` and `chrome.Builds.OpenListed(hexes)`.
   - On `FilterChosen`, it changes the state and shows it again.
   - It refreshes the pill and button states when playback starts or ends. Poll `chrome.Playing` in a `Process()` call from `PlayedMatch._Process`, as `MatchChat` does.
7. **`PlayedMatch`:** create the host after `_chrome.Builds.Attach(...)`, with `send = (edit, turn) => _session?.Edit(turn, edit)`, the same lambda `OrderInput` gets. Call `OnView` in `ShowView` after `_chrome?.Update(...)`, and `Process` each frame. Dispose it with the others.
8. **Docs**, in the same change:
   - A new `doc/ux/build-tab.md` with the fixed heading set plus Several Humans (only this seat's hexes; the host checks every edit). It describes this Design's Build Tab. Its Known Deviations hold no reference parity row, because the reference has only a placeholder, plus the pause note's wording kept from the popup and the Keep pill toggle (the user's decision of December 16, 2026).
   - A row for it in the Chrome table of `doc/ux-specification.md`, and in the index table of `doc/README.md`.
   - In `doc/ux/console.md`: Build is built, along with the enabled rule, the header and the tip. Players alone stays disabled with its tip.
   - In `doc/ux/build-popup.md` and `doc/ux/multi-hex-build-popup.md` (Availability): they also open from the Build tab.
   - The two new tips in `doc/ux/control-tooltips.md`.

**Tests:** `ConsoleState` is tested in `AgentWars.Presentation.Tests/Panels/ReadyStateTests.cs` (`TheConsoleFolds`). That test asserts today that Build and Forces are disabled and uses `Click(ConsoleTab.Build)` as the click on a disabled tab. Change it: Build is enabled, `IsEnabled(ConsoleTab.Build, observing: true)` is false, the disabled-click check uses `ConsoleTab.Players`, and a console on Build moves to Command when observing starts. Forces stays asserted disabled until the next phase. The Godot controls are checked in the Try the Feature stage.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ReadyState|FullyQualifiedName~ControlTips|FullyQualifiedName~BuildTab"`. Check `wc -l` for `ConsoleFrame.cs`, `MatchChrome.cs` and `PlayedMatch.cs`.

### Phase 6: The Forces Tab on Screen, and N

**Goal:** the Forces tab works, and N picks the next idle unit.

1. **`ConsoleState`:** Forces is enabled under the same rule as Build. Extend the phase-5 test to Forces.
2. **`ControlTipKind.ForcesTab`** and its text.
3. **`AgentWars.Godot/Chrome/ForcesTab.cs`** (new `VBoxContainer`): the intro, the filter row (it wraps onto a second line, as on board 9), the search `LineEdit` and the sort `OptionButton` in one row, a `ScrollContainer` of groups, the empty text, and the footer.
   - Events: `RowPressed(UnitId, bool shift)`, `GroupToggled(UnitType)`, `FilterChosen`, `SearchChanged(string)`, `SortChosen` and `NextIdlePressed`.
   - `Show(ForcesTabModel model, ForcesTabState state, FlagAtlas atlas, UnitSelection selection)`.
   - Rebuilding must not take focus away from the search field.
4. **`AgentWars.Godot/Chrome/ForcesUnitRow.cs`** (new): one row, as the Design describes. Its press raises `RowPressed`.
5. **`ConsoleFrame`:** `public ForcesTab Forces { get; }` and `ShowForces(...)`, placed in the content and in `Refresh` like Build.
6. **`AgentWars.Godot/Play/ForcesTabHost.cs`** (new, a `partial class ... : Node`, the `ChartsHost` pattern), built with `(MatchChrome chrome, MatchMap map, Func<bool> blocked)`:
   - `OnView(map, view, player)` stores the view and rebuilds the model with `chrome.Drafts`. It loads the flags once with `_atlas ??= FlagAtlas.Load(map)`, as `MatchReports` does, because `MatchChrome` keeps its own atlas private and must not grow.
   - `_Process` rebuilds when `chrome.Drafts` is no longer the same object (`ReferenceEquals`) it last used.
   - It refreshes the selection highlight on `map.Input.Changed`, and unsubscribes in `_ExitTree`.
   - A row press runs `map.Input.Select(map.Input.Selection.PressRow(unit, shift))` when the row `IsSelectable`, then `map.FocusOn(cell of unit)` in either case.
   - Next idle runs `NextIdleUnit.After(model.Idle, map.Input.Selection)`, then `map.Input.Select(UnitSelection.Of([unit]))` and `map.FocusOn(cell)`.
   - `_UnhandledInput` takes N under the Design's conditions and calls `SetInputAsHandled`. It must ignore N while `GetViewport().GuiGetFocusOwner()` is a `LineEdit` or `TextEdit`.
7. **`PlayedMatch`:** create it after the `GameMenuHost` line (which sets `_charts.MenuOpen` and `_charts.ConfirmOpen`), add it with `_chrome.AddChild`, and pass `blocked = () => _chrome.Ends.IsOpen || _chrome.Options.Dialog.Visible || _charts.IsOpen || _charts.MenuOpen?.Invoke() == true || _charts.ConfirmOpen?.Invoke() == true`. These two functions are how the game menu already reports that it, or its confirm question, is open. Don't change `GameMenuHost`. Call `OnView` in `ShowView`.
8. **Docs**, in the same change:
   - A new `doc/ux/forces-tab.md` (the heading set, the status table, the idle rule, N).
   - Its rows in `doc/ux-specification.md` and `doc/README.md`.
   - The N key in the Keyboard table of `doc/ux/input-map.md`.
   - Forces built in `doc/ux/console.md`.
   - The tip in `doc/ux/control-tooltips.md`.
   - In `doc/ux/selection-model.md`, a Forces row or Next idle unit changes the selection the same way as an Orders row.

**Tests:** the `ConsoleState` case for Forces in `ReadyStateTests`. All logic is already covered by Phase 3.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ReadyState|FullyQualifiedName~ControlTips|FullyQualifiedName~Forces|FullyQualifiedName~NextIdleUnit"`. Check `wc -l` for `ConsoleFrame.cs` and `PlayedMatch.cs`.

### Phase 7: Status Lines

**Goal:** the documents say the tabs are built.

- `doc/devleopment-plan-godot-v2.md`: mark the G4.4 row **Built** with the date. Change "The console's Build and Forces tabs, to G4.4" under What G4.2 leaves over to say done. Leave the preview lists alone.
- `doc/ux-specification.md`: under Build Tab and Forces Tab, a **Built** note that points to the two element documents. Change the Decisions line about "Build and Forces tabs. Designed now".
- `AGENTS.md`, `README.md` and `doc/README.md`: the status sentence "its Build, Players and Forces tabs are shown disabled" becomes "its Build and Forces tabs list every build queue and unit of the seat, and its Players tab is shown disabled". Keep each file's other text. The other branch edits these files too, so change only that sentence.
- `README.md`, Preview: take "the console's Build and Forces tabs, " out of the **Coming soon** sentence, as the charts change did when the charts dialog landed. Leave the preview list in `doc/devleopment-plan-godot-v2.md` alone, as that change did.
- Search `doc/` for "G4.4", "Build and Forces" and "shown disabled", and fix what is now wrong.

**Verify:** `dotnet build` (no code changed, so this only confirms the tree), and `grep -rn "Build, Players and Forces\|Build and Forces tabs, matches" doc README.md AGENTS.md` returns nothing.

---

## Notes for the Implementer

- **Names in code and docs** describe the work. Never write "phase", a step number or a decision ID (rule 12).
- **Text** that a test compares uses `CultureInfo.InvariantCulture` for numbers, `\n` line endings and `StringComparison.Ordinal`. The search alone uses `OrdinalIgnoreCase`.
- **Iteration order:** sort explicitly everywhere a list reaches the screen. Never rely on `Dictionary` or `HashSet` order.
- **The Godot tabs hold no rules.** Every count, status, label and decision comes from the Presentation models. A Godot control only draws a model and raises events.
- **A new `.cs` script under `AgentWars.Godot`** gets its `.cs.uid` file the first time Godot imports the project. That happens in the final review stage. Don't run the import in these phases.
- **When a phase cannot finish,** stop at a building, passing state and report what is left.
