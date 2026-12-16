# Charts Dialog

The dialog that shows the match's statistics and the AI commanders' relations turn by turn.

## Purpose

Let a player see how every side has done: its units, hexes, production, credits, losses and model cost as line charts, and how the AI commanders see each other, as stacks and strips. The dialog only shows what the host recorded ([match-statistics.md](../match-statistics.md)), and computes nothing.

## Availability

Opens with the C key or the Charts… entry of the game menu ([game-menu.md](game-menu.md)) while a match is loaded, and over the new-game screen of a running or finished match. It does not open while a dialog that needs a choice is open: the knocked-out dialog, the match-stopped dialog, a confirm question or the Settings dialog. C, the Charts… entry, the Close button, a click outside the panel and Escape close it.

While it is open, no key reaches the map: Q, E, the pan keys and Home do nothing, and Escape closes the dialog before it closes anything else. Typing in a text field takes C first.

## Information Displayed

The dialog is a panel inset from the window's edges, with its title, a Close button, and a scrolling column of blocks. Each block has a title row, with its own dropdown where it has one, and a plot. A block is a quarter of the panel's height at most, and its plot is what the title row leaves ([ChartsLayout](../../AgentWars.Presentation/Charts/ChartsLayout.cs)).

- **A legend** names each side that has a line, with a swatch of its line color. It comes before the line charts.
- **Nine line charts,** in this order: Built units, Mercenary units, Hexes held, Production per turn, Stored production points, Credits, Upkeep per turn, Units lost per turn and Model cost so far (USD). The first two have a dropdown of Total and each unit type, and Built units also has Missile. Model cost lists AI sides only and shows two decimals. A turn with no value leaves a gap in a line, and the tooltip says "no data" for it.
- **The window** opens on the newest twelve turns, with blank space on the right while fewer have been played. The wheel zooms around the pointer, a drag pans, and a double click goes back to the opening window. A refresh keeps a narrower zoom and follows the newest window otherwise.
- **The tooltip** names the turn, then each side's value with a swatch of its color, and a total.
- **"No turns have been recorded yet."** replaces the blocks until the first statistics arrive.

A side's line shows only when the host sent its statistics. During a match that is every AI side and the player's own, so another human's numbers appear when the match ends, as [multiplayer-v1.md](../multiplayer-v1.md) says.

## Inputs and Responses

### Mouse

- **Wheel** over a chart zooms it. **Drag** pans it. **Double click** resets it. Hover shows the tooltip for the nearest turn.
- A press on the backdrop closes the dialog.

### Keyboard

- **C** toggles the dialog, unless text is being typed.
- **Escape** closes it.

## States

Closed, open with the blocks, open with the empty sentence. The dialog redraws at most once a frame, when statistics, stances, agreements or postures arrive or a view shows, and keeps its scroll position and zoom.

## Invariants

- The numbers, rules and sentences come from `AgentWars.Presentation/Charts`. The Godot classes only lay out and draw.
- A chart never shows a value the seat may not see.

## Strategic and Tactical Differences

The charts show the strategic match. Tactical battles are not ported, so they have no chart.

## Several Humans

Every human has the dialog, and each sees what its seat may see.

## Related Documents

- [match-statistics.md](../match-statistics.md), what is recorded and who may see it.
- [game-menu.md](game-menu.md) and [input-map.md](input-map.md).
- The reference's `charts-dialog` behavior at tag `v3.10.3`.

## Known Deviations

- **The legend has swatches, not flags.** The reference draws each side's flag next to its name. The flag picture is a separate piece of the interface, and a swatch of the line color tells the lines apart.
- **The panel is inset by a fixed margin,** not 90% of the window, so that the margin keeps the same size on small windows.
- **No Tab trap.** The reference keeps Tab inside the dialog. Here Tab is left alone, and every other key is taken.
- **No focus return.** The reference gives focus back to the element that had it. The bar's buttons take no focus here, so there is nothing to give back.

## Open Questions

None.

## Code Entry Points

`ChartsSnapshot`, `ChartsSnapshotBuilder`, `LineCharts`, `ChartTurnWindow`, `ChartsLayout`, `ChartsOpening` and `ChartsText` in `AgentWars.Presentation/Charts`. `ChartsDialog`, `LineChartView`, `ChartLegend` and `ChartTooltip` in `AgentWars.Godot/Charts`, and `ChartsHost` in `AgentWars.Godot/Play`.
