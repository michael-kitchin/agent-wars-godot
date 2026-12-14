# Stack Callout

The list of units in one hex.

## Purpose

Let the player see the units in a hex, with where each was born, and change which of this seat's units in that hex are selected.

## Availability

Opens in Strategic planning, Waiting and Observe after a plain click on a coin once the double-click delay passes, except a hex with exactly one stationary selectable unit of this seat. A click on an enemy-only coin, an embarked-only coin or a pile of two or more units opens it. A Shift-click on a coin whose hex has one selectable unit does not. While Ready, selection toggles are off and the list is read-only.

## Information Displayed

- One row per unit in the hex, sorted by side, then type, then name. Each row shows the unit's origin flag, then its name.
- In a match of three or more seats, another seat's unit reads "{side} · {unit}" with the numbered seat flag before the side name. A two-seat match keeps the plain name. A Neutral unit uses its plain name.
- Rows of this seat's units end with a toggle at the right edge: "+" when the unit is not selected, "-" when it is. Enemy rows have none.
- A "+ All" control selects this seat's selectable units in the hex. While Shift is held, "- All" and "+ All" show side by side. "+ All" adds the units and "- All" removes them.
- A close control (×) at the left of the same line.
- The callout is 200 px wide. With the Transport tab it may grow to 280 px. It opens 12 px below and to the right of the click and shifts to stay inside the window.

The origin flag of an enemy unit comes from the code that the host sent with the sighting. The birth hex and area name are never sent.

## Inputs and Responses

- A plain click on an unselected row's toggle replaces the selection with that unit and closes the callout. A plain click on a selected row removes it and closes the callout. Shift toggles the unit and leaves the callout open.
- "+ All" without Shift makes the selectable units of the hex the selection and closes the callout. With Shift it adds them, and "- All" removes them.
- The close control closes it. A press outside it closes it. A press on the spot of the opening click is left for the double-click.
- Escape closes it, including one that is scheduled but not open yet. Releasing Shift closes one that Shift opened.
- A double-click that plans an order cancels a scheduled callout.

## States

- Scheduled: a click asked for it and the delay has not passed.
- Open: the list is visible.
- Closed: the start state.

## Invariants

- Enemy units in the callout never become selected.
- "- All" shows only while Shift is held, next to "+ All".
- A plain click on one stationary selectable unit never schedules the callout.
- An embarked land unit is not selectable from the callout.
- The callout only lists what this seat's view holds.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Toggles exist only on this seat's units. Another human's units read like any enemy's.

## Related Documents

- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [selection-panel.md](selection-panel.md)

## Known Deviations

- The rows sort by side number (Neutral last), type name and unit name, where the reference sorts the text of its side id, type and name, so the order of sides can differ.
- The numbered seat flag before a side's name is the user's decision.
- The Transport tab, with boarding and landing, is not built yet. The rules and the cargo slot edit behind it are in the host, and G4.2 adds the tab.
- The Bonuses tooltip on a flag or a single coin, with its birth lines, waits for the tooltips of the console and panels work.
- The build popup does not exist yet, so the callout never closes it.
- The port's callout has a close button, a Select all control (Add all and Remove all with Shift) and a plus toggle on each row of the viewer's own units, where the reference puts those on its Select tab. The port was not compared with the reference's Select tab at the same hex, so its exact widths are still to be checked.

## Open Questions

None.

## Code Entry Points

`StackCalloutModel` in `AgentWars.Presentation/Panels`, `StackCallout` and `OriginFlag` in `AgentWars.Godot/Chrome`.
