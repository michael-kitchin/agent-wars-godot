# Tactical Battles List

The dialog that asks a player which battle to fight when a turn has contested hexes.

## Purpose

Let a player choose one battle to fight, or resolve every melee on the world map, as the reference's Fight or Ignore list does. It follows `meleeInterceptModal.ts` and `controlTooltipText.ts` of the reference.

## Availability

It opens when the host offers the player's seat battles after the turn's movement, and the game menu's "Offer tactical battles" is ticked ([game-menu.md](game-menu.md)). With the tick off the client answers Ignore at once and the list never shows. An observer never sees it, because the client answers for an observer at once ([modes-and-transitions.md](modes-and-transitions.md)). It is not shown in a replay.

## Information Displayed

- The title "Tactical Battles (N)", where N counts the offered hexes, and the sentence "Choose one battle to fight. The others resolve on the world map."
- The panel is as the reference draws it: up to 655 px wide (`BattleListLayout`), which leaves 12 px on each side of a narrower map. The title is left-aligned, 13 px and semibold, the intro under it is muted and 12 px, and the rows stand in a raised table with a 1 px border and 6 px of padding in each cell, with each row's radio and text at the top of the row and a 1 px line between rows. The columns are the radio (44 px), the hex (the rest), Yours (20%) and Enemy (20%), under muted semibold headers with 4 px above and below and a line below them. Fight and Ignore stand at the right.
- The panel stands in the middle of the visible map, between the window's left edge and the console and under the top bar, and follows it when the window or the console changes size.
- One row for each offered hex: a radio button, the hex's tooltip as the map shows it for that strategic hex (a plain code in parentheses when there is no tip), the player's units there under "Yours" (a dash when there are none), and the enemy under "Enemy": a color dot, the enemy's name, and a summary of its units. A Neutral garrison reads "{summary}, defends in place". An empty summary shows a dash. The sides stand in the order of the offer, seats first and Neutral last.
- When the offer has hexes that cannot be fought, a second part under the rows: the heading "Resolve on the world map this turn" and one line for each hex: "Three sides: you, {A}, {B}" for the player and two or more others, "{own name} vs {B}" for the player and one other side whose battle could not be placed, and "{A} vs {B}" for only other sides, joined with " vs " for more than two. Each named side has its color dot before its name, and "you" has none.
- Fight and Ignore, each with the reference's tip ([control-tooltips.md](control-tooltips.md)). Fight is disabled until a row is picked.
- A list that is too long for the window scrolls between the title and the buttons, which stay in place. The focused radio has an outline, and the list scrolls to keep it in sight.
- Both sides' units come from the offer only, because the view at that moment shows positions from before the turn. The offer names a side by its home's display name, so the client finds the owner for the dot by matching that name with the homes of the view's seats, and shows the name as the rest of the client does, a nickname included.

## Inputs and Responses

### Mouse

- A click on a radio picks the row and enables Fight. Fight answers with that hex.
- Ignore, and a click on the dimmed area around the list, answer Ignore.

### Keyboard

- Escape answers Ignore, and does nothing else.
- The first radio has the focus when the list opens, so Space picks it. Tab reaches the buttons.

### Other

- The list answers once. A refused answer shows the host's text as a toast.
- When the connection closes while it is open, it closes without an answer under the message that the match stopped.
- The charts and the Settings dialog close when it opens, and the charts cannot open while it or a battle's result is open. The dimmed area covers the top bar, so the game menu cannot be opened either.
- A change of the "Offer tactical battles" tick while it is open does not close it.

## States

- Closed.
- Open, nothing picked: Fight disabled.
- Open, a row picked: Fight enabled.

## Invariants

- Every offer is answered while the connection is open: Fight, Ignore, Escape, a click on the dimmed area, or the tick being off.
- The rows come from the offer and never from the view.

## Strategic and Tactical Differences

The list belongs to the strategic turn. It is answered before any battle exists. The battle opens after the turn has played on the world map. After the player leaves a battle that a marker started, the list can offer the same hex again when that turn resolves, as in the reference.

## Several Humans

The host offers one human at a time in seat order. A seat that has no offer open waits, and a hex that an earlier choice claimed drops out of later offers. One human plays on each client. In a network match the dialog shows the offer clock of the host (a quarter of the turn time, 30 seconds at least and 2 minutes at most) and the pill outranks the beat and turn clocks while the dialog is open. When the host's clock ends, the offer counts as Ignore, and the dialog closes on its own and sends nothing.

## Related Documents

- [tactical-entry-markers.md](tactical-entry-markers.md)
- [tactical-battle-controls.md](tactical-battle-controls.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [game-menu.md](game-menu.md)
- [../multiplayer-v1.md](../multiplayer-v1.md), Tactical Battles

## Known Deviations

- **No sentence about who waits.** Board 07's dialog says that the other players wait while this one fights and can watch. Here they read it in their own banner.
- **No line under the last row.** The port draws the line between rows above each row after the first, so the last row meets the table's border with no line of its own. The reference draws a line under every row, the last included, just inside the table's border. The table's border already closes the last row, so a second line there would only thicken it.
- **The world-map lines scroll with the rows.** In a long list they scroll together with the rows, where the reference scrolls only the table.
- **The panel's padding is 12 px on all sides.** The reference pads 10 px above and below and 12 px at the sides. One frame padding is used everywhere here, at the user's request for consistent, minimal borders ([../ui-style-guide.md](../ui-style-guide.md)).
- **An observer never sees the list.** The reference opens it for an observer whose checkbox is off, with the one chosen hex picked. Here the observer's client answers with that hex at once, because the host offers only that one and the choice of a mode already asked for it.
- **The turn plays on the world map before the battle opens,** where the reference opens it at once ([modes-and-transitions.md](modes-and-transitions.md)).

## Open Questions

None.

## Code Entry Points

`BattleListModel` in `AgentWars.Presentation/Battles/Entry`, and `BattleListDialog`, `BattleEntry` and `BattleHost` in `AgentWars.Godot/Battles`.
