# Orders Tab

The console tab that lists this seat's queued orders.

## Purpose

Show which orders are queued, and let the player select a queued order's unit or cancel the order from the list.

## Availability

Shown on the console's Orders tab while the console is open, in Strategic planning, Waiting and Playback. While observing it holds only "Nothing to order while observing." ([console.md](console.md)), and it is absent in the lobby. While this seat is Ready the rows can be selected, but cancelling is off.

## Information Displayed

- **Four groups,** each with a heading and its count: "Movement", "Ranged attacks", "Air strikes" and "Missile launches". An air drop is a row in Air strikes, and its detail ends with "Air drop". An empty group shows "None".
- **Rows.** The first line is the origin flag and the unit's name. The second line is an arrow, the target hex's two-character code, a dot and the distance in hexes, for example "→ E5 · 1h". A ferry adds "· Ferry". An air strike adds its target type, for example "→ GK · 2h · Airports". A code or a distance that cannot be found shows "?".
- A row whose unit is selected is highlighted and marked with a gold dot.
- Each row ends with a cancel control.
- Movement rows list the standing marches and the ferry drafts. Sealift assignments are not orders and are never listed.

## Inputs and Responses

- A plain click on a row replaces the selection with that row's unit. Shift toggles it.
- A row's cancel control removes that order only. Cancelling a march sends a cancel edit to the host. Cancelling a draft removes it in the client.
- The lists refresh when a draft is added, cancelled or submitted, and when a new view arrives. The highlight follows every selection change.

## States

Empty group, group with rows, and row selected.

## Invariants

- Every queued order that Ready will submit is in one of the four groups.
- A row's words equal the words that the selection panel shows for the same order.
- Cancelling never changes another unit's order or the selection.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Only this seat's orders are listed.

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [selection-model.md](selection-model.md)
- [console.md](console.md)
- [selection-panel.md](selection-panel.md)

## Known Deviations

Rows have two lines, the four groups always show with their count and "None", the selected row is marked, and the cancel control is a bordered 24 px cross, as in the reference. A group heading sits 7 px above its first row and groups are 15 px apart, which gives the reference's pitch. The cross is drawn as a text glyph at 14 px, as the reference does, and the selected-row dot is drawn by the row's tint alone. Only a unit with no code or distance that can be found loses that part of its line.

## Open Questions

None.

## Code Entry Points

`OrderRows` in `AgentWars.Presentation/Orders`, `OrdersTab` in `AgentWars.Godot/Chrome`.
