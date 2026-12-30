# Forces Tab

The console tab that lists this seat's order of battle.

## Purpose

Show every unit the seat owns, grouped by type, with its hex and what it is doing, and let the player select a unit, fly the camera to it, or jump to the next idle unit. The reference has only a disabled placeholder, so this design follows [ux-specification.md](../ux-specification.md) and board 9.

## Availability

Enabled in the console while a seat plays a match, knocked out or not. It is disabled while observing and in a replay of an Electron recording, because it lists only this seat's own units. A console on Forces moves to Command when observing starts. A knocked-out seat sees "You have no units."

## Information Displayed

- **Header.** The title "Forces" and the subtitle "{n} units" ("1 unit"), or "{n} + {m} mercenaries" ("1 mercenary") when the seat has hired units. {n} leaves mercenaries out, as the top bar's Forces readout does. A muted sentence follows: "Your order of battle. Click a unit to select it and fly the camera to it."
- **Filters.** All, Idle, Moving, Embarked and Mercenary, each in a small raised box with its count, wrapping onto a second line. One is chosen at a time, outlined with bright text, and All at first. Idle, Moving and Embarked keep the rows whose status has that kind (see Status below), and Mercenary the hired units.
- **Search and sort.** A field "Find a unit or hex" keeps rows whose name or hex code holds the trimmed text, ignoring case. The sort button reads "Sort: Type", "Sort: Hex" or "Sort: Status" and orders the rows inside each group by unit ID, by hex code, or by status kind (Idle, Moving, Embarked, Holding, Acting).
- **Groups.** Infantry, Armor, Naval, Air and Missile, each with a chevron and "{fielded} of {cap}" (mercenaries left out). Every group starts open, a click on its header folds it, and a group with no row after the filter and search is hidden. Every row shows, with no cut-off.
- **Rows.** The origin flag, the unit's name (with its hits left, such as "2/3", after it when step losses are on and it is damaged, and with a "¤ merc" tag under it for a mercenary), the hex code, and the status at the right. A row is highlighted while its unit is selected on the map.
- **Empty list.** When the filter and the search leave no row, the muted line "No units match." stands in for the groups, and the search field and the footer stay where they are.
- **Footer.** "Next idle unit" and the note "{n} idle · key N". The button is disabled when no unit is idle.

### Status

The first rule that matches wins.

| Rule | Kind | Text |
|---|---|---|
| Carried by another unit | Embarked | "Embarked, {carrier}" |
| Ferry drafted this turn | Moving | "Ferry → {code}" |
| Ranged attack drafted | Acting | "Fire → {code}" |
| Air strike drafted | Acting | "Strike → {code}" |
| Air drop drafted | Acting | "Air drop → {code}" |
| Missile launch drafted | Acting | "Launch → {code}" |
| Defend order holding on the unit's own hex | Holding | "Defend" |
| Hold fire order holding on its own hex | Holding | "Hold fire" |
| Any other order holding on its own hex | Idle | "Idle" |
| Defend order holding on another hex | Holding | "Defend → {code}" |
| Any other March or Defend order | Moving | "Moving → {code}", or "Moving" |
| Pursue | Acting | "Pursuing" |
| Patrol | Acting | "Patrolling" |
| Hold fire not holding on its own hex | Holding | "Hold fire" |
| No order and no draft | Idle | "Idle" |

A unit is idle when it is not embarked, has no order drafted this turn, and has either no standing order or one holding on its own hex that is not Defend or Hold fire. Idle shows in the warning color.

## Inputs and Responses

- **Click a row.** Selects the unit as an Orders row does (Shift toggles it into the selection), and the camera glides to the unit's hex, keeping its zoom. A press on an **embarked** unit's row only glides the camera, because the map never selects a carried unit.
- **Click a group header.** Folds or unfolds the group for as long as the client runs.
- **Next idle unit, and the N key.** The idle units, by type and then ID, ignoring the filter and the search, form a ring. When exactly one unit is selected and it is in the ring, the next one is chosen, wrapping around. Otherwise the first one is. The unit becomes the whole selection and the camera glides to it. N works whichever tab is open, when map input is on, no text field has focus, there are no modifiers, the key is not a repeat, and the charts, the game menu, Settings and the end dialogs are closed.
- Typing in the search field never loses focus when the list refreshes.

## States

Empty, filtered list, empty filter ("No units match."), group folded, row selected, and no idle unit (the button disabled).

## Invariants

- The Godot control holds no rules: every count, status and choice comes from `ForcesTabModel`, `UnitStatuses` and `NextIdleUnit`.
- Statuses and the idle count follow this turn's drafts as well as the view.
- A row's selection change is the same as an Orders row's ([selection-model.md](selection-model.md)).

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Only this seat's units are listed.

## Related Documents

- [console.md](console.md)
- [build-tab.md](build-tab.md)
- [orders-tab.md](orders-tab.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [control-tooltips.md](control-tooltips.md)

## Known Deviations

- **Strength after a damaged unit's name** is not in the reference. It shows step losses, which the user asked for.

- **Not in the reference.** The reference has a placeholder only. The design is the user's, from board 9, without its "NEW" badges.
- **Idle follows the user's rule,** which counts a unit with a standing order holding on its own hex as idle, and names Defend and Hold fire instead.

## Open Questions

None.

## Code Entry Points

`ForcesTabModel`, `ForcesTabState`, `UnitStatuses`, `NextIdleUnit` and `ForcesTabRow` in `AgentWars.Presentation/Forces`, `ForcesTab` and `ForcesUnitRow` in `AgentWars.Godot/Chrome`, and `ForcesTabHost` and `MatchMap.FocusOn` in `AgentWars.Godot/Play`.
