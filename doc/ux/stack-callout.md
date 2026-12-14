# Stack Callout

The list of units in one hex.

## Purpose

Let the player see the units in a hex, with where each was born, and change which of this seat's units in that hex are selected.

## Availability

Opens in Strategic planning, after a plain click on a coin once the double-click delay passes. A click on an enemy-only coin, an embarked-only coin or a pile of two or more units opens it.

It stays closed for a click on a hex with exactly one stationary selectable unit of this seat, which selects that unit, and for a Shift-click on a coin whose hex has one selectable unit. While this seat is Ready, during playback and while observing, no click opens it.

## Information Displayed

- One row per unit in the hex, sorted by side, then type, then name. Each row shows the unit's origin flag, then its name.
- In a match of three or more seats, another seat's unit reads "{side} · {unit}" with the numbered seat flag before the side name. A two-seat match keeps the plain name. A Neutral unit uses its plain name.
- Rows of this seat's units end with a toggle at the right edge: "+" when the unit is not selected, "-" when it is. Enemy rows have none.
- A "+ All" control selects this seat's selectable units in the hex. While Shift is held, "- All" and "+ All" show side by side. "+ All" adds the units and "- All" removes them.
- A close control (×) at the left of the same line.
- The callout is 200 px wide. With the Transport tab it may grow to 280 px. It opens 12 px below and to the right of the click and shifts to stay inside the window.

The origin flag of an enemy unit comes from the code that the host sent with the sighting. The birth hex and area name are never sent.

The Bonuses tip shows after the usual dwell when the pointer rests on a unit's origin flag, here and in the selection panel, and on the coin of a hex that holds one unit. It names the unit ("Unit:" with its flag), its date of birth ("DOB:") and, for the owner's hired unit, "Mercenary:" with its upkeep, then "Bonuses:" with an Origin, Terrain, Weather and Tech row for each bonus option that is on and that the birth has a fact for, or "None". A unit whose birthplace the viewer does not know has no tip. The tip on a coin takes the place of the hex tip, and is off during playback. A marker of a unit that was last seen earlier has no Bonuses tip, and the hex tip shows there.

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

- **Select controls without a tab.** "+ All", "- All" and the row toggles are the reference's Select tab. The port shows them without a tab row, because the Transport tab beside it is not built.
- **The order of sides.** Rows sort by seat number with Neutral last, then type and unit name. The reference sorts the text of its side id.
- **The numbered seat flag** before a side's name is the user's decision.
- **Not built yet.** The Transport tab, with boarding and landing, comes with G4.2. The rules and the cargo slot edit behind it are in the host. The build popup that closes the callout comes with the console and panels work too. The Bonuses tooltip shows for the viewer's own units only: the view does not tell where another side's unit was born, and a later change makes the host send it.

## Open Questions

None.

## Code Entry Points

`StackCalloutModel` in `AgentWars.Presentation/Panels`, `BonusesTip` and `UnitBonusTips` in `AgentWars.Presentation/Tooltips`, `StackCallout`, `UnitFlags` and `OriginFlag` in `AgentWars.Godot/Chrome`.
