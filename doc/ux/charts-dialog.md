# Charts Dialog

The dialog that shows the match's statistics and the AI commanders' relations turn by turn.

## Purpose

Let a player see how every side has done: its units, hexes, production, credits, losses and model cost as line charts, and how the AI commanders see each other, as stacks and strips. The dialog only shows what the host recorded ([match-statistics.md](../match-statistics.md)), and computes nothing.

## Availability

Opens with the C key or the Charts… entry of the game menu ([game-menu.md](game-menu.md)) while a match is loaded, and over the new-game screen of a running or finished match. It does not open while a dialog that needs a choice is open: the knocked-out dialog, the match-stopped dialog, a confirm question or the Settings dialog. C does not open it while the game menu is open, though the menu's Charts… entry does. When the knocked-out or match-stopped dialog appears, the charts close first. C, the Charts… entry, the Close button, a click outside the panel and Escape close it.

While it is open, the dialog stays in front, also when the new-game screen opens at the end of the match, and no key reaches anything behind it: Q, E, the pan keys and Home do nothing, and Escape closes the dialog before it closes anything else. Typing in a text field takes C first, and holding C does not open and close it again.

## Information Displayed

The legend shows, for each side, the line's swatch, the side's numbered flag and its name. The dialog is a panel inset from the window's edges, with its title, a Close button, and a scrolling column of blocks, in this order: Relationships, Stance, Agreements, Posture, the legend and the nine line charts. Each block has a title row, with the title at the left and its own dropdowns at the right edge where it has any, as the reference spaces its title row, and a plot. A block is a quarter of the panel's height at most, and its plot is what the title row leaves ([ChartsLayout](../../AgentWars.Presentation/Charts/ChartsLayout.cs)). A strip (Stance, Agreements, Posture) is only as tall as its rows and its turn axis: each row gets a share of the plot of 10 to 22 px, so the strip grows with the number of commanders and leaves no empty band below a few.

- **Relationships** has a stack for each side that at least one AI commander reports on, headed "How they see you" for the viewer's own side and "How they see {name}" for any other. The stacks stand in equal columns across the block's width, as many as fit the widest stack, each centered in its column with its heading, graph and card centered in it, and a narrow dialog wraps them into more rows ([ChartsLayout](../../AgentWars.Presentation/Charts/ChartsLayout.cs) `StackColumns`). The reference spreads its content-width stacks evenly over the row. A stack has a spoke graph, with the side at the hub and each reporting commander on a ring, starting straight up and going clockwise. A line's color is the stance, its width grows with trust, and a dash marks a report that is old (more than three turns behind) or missing. Hovering a node says "{name}: {stance}, trust {n}, threat {n}, reported turn {n}", or "{name}: no report yet". Under the graph a card has a row for each commander with Side, Stance, Trust, Threat, Taken and As of: the stance in a colored pill, trust and threat as a bar and a number, the hexes the commander took from this side in the last five turns, and the turn of the report, with "(old)" for an old one. A dash stands for what is not known.
- **Stance** is a strip of how each commander sees the side chosen in its "How they see" dropdown, one cell for each turn: solid for a report made that turn, 45% opacity for a stance carried over, an outline for no report, with the stance's first letter in a wide enough cell. The tooltip names each commander's stance for the turn.
- **Agreements** counts each AI commander's agreements, one cell for each turn, with Kind and With dropdowns. A cell is filled by the number of active agreements, has a dashed edge for a proposal, red hatching and "!" for a breach, and an amber corner when the other side does not record it. A line under it explains these. The tooltip lists each agreement of the cell with its kind, side, turns, standing and intent, its terms, zone, latest decision, breach and the other side's record.
- **Posture** shows each AI commander's posture, one cell for each turn: solid in the posture's color when its lead activity ran, light when it did not, a colored outline when the commander never declared one, and a gray outline for a turn that was not recorded. A key under it names the colors.
- **A legend** names each side that has a line, with a swatch of its line color. It comes before the line charts.
- **Nine line charts,** in this order: Built units, Mercenary units, Hexes held, Production per turn, Stored production points, Credits, Upkeep per turn, Units lost per turn and Model cost so far (USD). The first two have a dropdown of Total and each unit type, and Built units also has Missile. Model cost lists AI sides only and shows two decimals. A turn with no value leaves a gap in a line, and the tooltip says "no data" for it.
- **The window** opens on the newest twelve turns, with blank space on the right while fewer have been played. The wheel zooms around the pointer, a drag pans, and a double click goes back to the opening window. A refresh keeps a narrower zoom and follows the newest window otherwise.
- **The tooltip** names the turn, then each side's value with a swatch of its color, and a total.
- **"No turns have been recorded yet."** replaces the blocks until the first statistics arrive.

The rows of the stacks and strips are the AI commanders, and only those that the host sent. A side's line shows only when the host sent its statistics. During a match that is every AI side and the player's own, so another human's numbers appear when the match ends, as [multiplayer-v1.md](../multiplayer-v1.md) says.

### Over a Recording

While a recording of the Electron game is open, C opens the same dialog over the replay, with every side shown. It shows the turns up to the turn on screen and follows the slider, keeping its zoom, dropdowns and scroll. Escape closes the charts before it leaves the recording. A recording with no recorded statistics shows "No turns have been recorded yet.", and one whose charts cannot be built shows "The charts could not be loaded." Recordings before 3.4.0 hold no postures, so their posture cells read "not recorded".

### Over the Replay of a Match

While replay is on over a match ([replay-panel.md](replay-panel.md)), the dialog shows what this client was sent, cut at the turn on screen, which on a battle's beat is that battle's turn: every turn, agreement, decision and attack after it is left out, and the charts follow the slider. Leaving replay shows every turn again.

## Inputs and Responses

### Mouse

- **Wheel** over a chart zooms it. **Drag** pans it. **Double click** resets it. Hover shows the tooltip for the nearest turn.
- A press on the backdrop closes the dialog.

### Keyboard

- **C** toggles the dialog, unless text is being typed. It does not open the dialog while the game menu is open or with a modifier key held, and a held C does not repeat. Shift+C closes the open dialog, as in the reference, while Ctrl, Alt or Meta with C does not.
- **Escape** closes it.
- **Every other key but Tab** is taken while the dialog is open, so nothing behind it acts.

## States

Closed, open with the blocks, open with the empty sentence. The dialog redraws at most once a frame, when statistics, stances, agreements or postures arrive or a view shows, and keeps its scroll position and zoom.

## Invariants

- The numbers, rules and sentences come from `AgentWars.Presentation/Charts`. The Godot classes only lay out and draw.
- A chart never shows a value the seat may not see.

## Strategic and Tactical Differences

The charts show the strategic match, also when they are opened during a battle. A battle's losses and captures show in the record of the turn after it ([match-statistics.md](../match-statistics.md), Differences From the Reference).

## Several Humans

Every human has the dialog, and each sees what its seat may see.

## Related Documents

- [match-statistics.md](../match-statistics.md), what is recorded and who may see it.
- [game-menu.md](game-menu.md) and [input-map.md](input-map.md).
- The reference's `charts-dialog` behavior at tag `v3.10.3`.

## Known Deviations

- **The panel is inset by a fixed margin,** not 90% of the window, so that the margin keeps the same size on small windows.
- **The Taken column and the strips use one color per stance, posture and agreement level** from [ui-style-guide.md](../ui-style-guide.md), and a seat's flag does not appear in the rows. Rows show the side's color and name instead.
- **No Tab trap.** The reference keeps Tab inside the dialog. Here Tab is left alone, and every other key is taken, so the dialog's buttons and dropdowns work with the mouse only. Taking every key is the one sure way in Godot to keep the map's keys and any focused control behind the dialog from acting.
- **P does not reach a replay under the charts.** The reference lets P play or pause a recording under the open dialog. Here P is taken with every other key.
- **No focus return.** The reference gives focus back to the element that had it. The bar's buttons take no focus here, so there is nothing to give back.
- **Terms and reasons are not read over a recording.** The reference's recording keeps them for the tooltip. A recording is a person's own data, so the port reads only facts, and the tooltip of a recorded agreement shows "Terms:" with nothing after it and no reason on a decision.
- **A recorded agreement row whose terms or reason is not a string is kept.** The reference skips it. The port does not read those fields, so it cannot tell.
- **Attacks belong to each agreement of the pair.** The reference counts the attacks of a keeper on a counterpart for every agreement between them. The port keeps them for each agreement, and a recording gives each agreement of the pair its own copy.

## Open Questions

None.

## Code Entry Points

`ChartsSnapshot`, `ChartsSnapshotBuilder`, `LineCharts`, `ChartTurnWindow`, `RelationshipRules`, `AgreementStripRules`, `PostureStrips`, `ChartsLayout`, `ChartsOpening`, `ChartsText` and, over a recording, `ReplayCharts` in `AgentWars.Presentation/Charts`, which reads `RecordingCharts` in `AgentWars.Core/Recordings`. `ChartsDialog`, `ChartTimelines`, `LineChartView`, `RelationshipStackView`, `StripView` with its stance, agreement and posture views, `ChartLegend` and `ChartTooltip` in `AgentWars.Godot/Charts`, and `ChartsHost` in `AgentWars.Godot/Play`.
