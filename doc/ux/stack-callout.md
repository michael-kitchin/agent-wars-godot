# Stack Callout

The list of units in one hex.

## Purpose

Let the player see the units in a hex, with where each was born, and change which of this seat's units in that hex are selected.

## Availability

Opens in Strategic planning, and in a battle between beats, after a plain click on a piece once the double-click delay passes. A click on an enemy-only piece, an embarked-only piece or a pile of two or more units opens it.

It stays closed for a click on a hex that holds one unit only, a stationary selectable unit of this seat, which selects that unit, and for a Shift-click on a piece whose hex has one selectable unit. A click on a hex that holds one selectable unit and any other unit, such as an enemy unit or a unit aboard, opens it, on the world map and in a battle. While this seat is Ready, during playback and while observing, no click opens it.

## Information Displayed

- One row per unit in the hex, sorted by side, then type, then name. Each row shows the unit's origin flag, then its name.
- With step losses on, each row has a damage mark right after the name, before the attrition mark and the bonus icons: a green check for a unit that has lost no step, and for a damaged one a cross for one step lost or two crosses for two or more. A cross is yellow while the unit can take another hit, and red when the next hit destroys it, so an armor unit with one step lost has one yellow cross, one with two has two red crosses, and an infantry or air unit with one step lost has one red cross. The mark has no tip of its own and takes no click. The row's text is the name alone, and the numbers are in the Bonuses tip and the Forces tab. With step losses off there is no mark. In a battle's callout each sub-unit has the mark of its own lost steps, a missile has none, and no row has an attrition mark, because weather wears nothing down in a battle. A row of a battle has the bonus icons of its sub-unit's parent.
- With step losses on and the weather bonus on, the viewer's own unit that may lose a step if it ends the turn in this hex has the icon of the weather after its name, with the tip "May lose a step to the weather if it ends the turn here." A unit in a city that shelters it, a unit with a birth bonus against that weather, a unit with one hit left and a unit aboard a carrier have no mark. The viewer's own Veteran and Old Guard infantry and armor never lose a step to the weather ([combat-rules-v4.md](../combat-rules-v4.md), The Service Record), so they have no mark either. An enemy unit's mark does not depend on rank.
- After each name stand the icons of the unit's bonuses, in the order tech, terrain, weather, by the rules of the Bonuses tip: only for a bonus that the match has on and the unit's birth has a fact for, and one weather icon for each weather tag of its birth hex. Rows of every side show them, and a unit with no birth record shows none. The origin flag already shows the home area. The callout widens to hold the longest row.
- Resting anywhere on a row shows the unit's Bonuses tip: on the origin flag, the side's numbered flag, the name, the damage mark, a bonus icon, and the gaps and free space between and after them, so the tip stays as the pointer moves along the row. The attrition mark and the toggle keep their own tips. A carrier's name on the Transport tab shows the carrier's Bonuses tip too.
- The rows are also the layers of the hex's piece, the first row on top, and a selected unit's layer shows a gold band ([map-surface.md](map-surface.md)).
- In a match of three or more seats, another seat's unit reads "{side} · {unit}" with the numbered seat flag before the side name. A two-seat match keeps the plain name. A Neutral unit uses its plain name.
- Rows of this seat's units end with a toggle at the right edge: "+" when the unit is not selected, "-" when it is. Enemy rows have none.
- A "+ All" control selects this seat's selectable units in the hex. While Shift is held, "- All" and "+ All" show side by side. "+ All" adds the units and "- All" removes them.
- A close control (×) in the upper-right corner: at the right end of the "+ All" line, or level with the Select and Transport tabs when the callout has them.
- The callout is at least 200 px wide, or 240 px with the Transport tab, and grows to hold its longest row. It opens 12 px below and to the right of the click and shifts to stay inside the window.

The origin flag of an enemy unit comes from the code that the host sent with the sighting. The host also sends the birth records of the units a human sees ([multiplayer-v1.md](../multiplayer-v1.md), Fog of War and Views), so the Bonuses tip below is the same for every unit, as in Electron.

The Bonuses tip shows after the usual dwell when the pointer rests anywhere on a unit's row here (see above), on its origin flag in the selection panel, and on the piece of a hex that holds one unit. It names the unit ("Unit:" with its flag), its date of birth ("DOB:") and, for a hired unit "Mercenary:" with its upkeep when it is the viewer's own and the owner's name when it is another side's, and for a free Neutral unit "Mercenary: For Hire", then "Bonuses:" with an Origin, Terrain, Weather and Tech row for each bonus option that is on and that the birth has a fact for, or "None". With step losses on, a "Strength:" line stands above "Bonuses:": the hits left out of the hits of the type, then the same damage mark as the callout's rows, and for the viewer's own damaged unit what a repair costs on this map, such as "1/2", the red cross, then "(repair 15 points)", half that, rounded up, for an Old Guard unit.

**In a battle,** a row of this callout (also when it is the only row), a carrier's name on its Transport tab, a flag in the selection panel, the first line of the panel with one unit selected and the piece of a cell with one sub-unit show the tip of their sub-unit, also when several share the cell. Its "Unit:" line gives the sub-unit's name as the battle's rows write it and its "Strength:" line that sub-unit's own hits left, with no repair price, and the other lines are the parent unit's.

A unit that the host sent no birth record for has no tip. The tip on a piece takes the place of the hex tip, and is off during playback. A marker of a unit that was last seen earlier has no Bonuses tip, and the hex tip shows there.

The tip ends with a **Service:** section when the viewer may read the unit's record: the viewer's own units, every unit for an observer, and every unit once the match has ended. A knocked-out player who watches every side while another human still plays reads none ([multiplayer-v1.md](../multiplayer-v1.md), Fog of War and Views). A missile has none, and a battle piece shows its unit's section. A row that would say zero or nothing is left out.

| Row | Text | Units |
| --- | --- | --- |
| Rank | "Green", "Seasoned", "Veteran" or "Old Guard", then " · " and the turns served: "1 month" or "3 months" on the global map, "1 week" or "3 weeks" on a region. A new unit shows the rank only | All |
| Benefit | "No weather losses" (when the weather can take steps in this match) and "half-price repair", capitalized when it comes first | By rank, with step losses on |
| Record | "N fights, N kills, N hits taken", singular at 1. Hits only with step losses on | All |
| Farthest | "N hexes from" the birth hex's city, or "home" | Infantry, armor |
| Drops | The number | Infantry |
| Sealift | "N units landed" | Naval |
| Sorties | The number, then ", N city cells destroyed" | Air |
| Hired | "Raised at" the city, "Raised", "Hired from Neutral", or "Mercenary" for a mercenary from a match file written before records were kept, then ", served N sides" when more than one. Shown for a mercenary or a unit that was hired | All |
| Honors | The newest three city names, then " +N" for the rest | Infantry, armor, air |

The tip wraps a long row only after a comma or between parts: the words inside a part, such as "34 city cells destroyed" or a city's name, stay together.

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
- A plain click on a hex whose only unit is a stationary selectable unit of this seat never schedules the callout.
- An embarked land unit is not selectable from the callout.
- The callout only lists what this seat's view holds.

## Strategic and Tactical Differences

A player who watches a battle opens the same callout there, with the same row tips and nothing to select or load, as they can on the world map. An observer opens none in a battle, as on the world map. While a beat plays back, and after Ready until the next beat, a click in a battle opens no callout.

In a battle that the player fights, the callout lists the sub-units of the battle's cell, with the same toggles. Its Transport tab edits the cargo of the carriers there, and a ship's landing button shows where the battle's hex allows unloading (the reference showed it for air units only, because its check never passed for a ship). An edit is checked in the client, then sent at once and never with the beat's orders, and it cancels the marches of the units that it moves.

## Several Humans

Toggles exist only on this seat's units. Another human's units read like any enemy's.

## Related Documents

- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [selection-panel.md](selection-panel.md)

## Known Deviations

- **The close control is at the upper right.** The reference's × starts the "+ All" line at the left. The owner asked for every popup's close control in its upper-right corner, level with its tabs (December 24, 2026), and the build and hire popups do the same.
- **Tabs only where there is something to load.** A callout shows the Select and Transport tabs when the seat has a ship or an air unit there with something to load, or cargo aboard, as in the reference. Elsewhere it shows the list alone. The callout is 240 px wide with tabs, and a hex remembers its chosen tab until another hex is chosen.
- **Why a list is off.** A ship's lists that the host would refuse (at sea, or in a hex with no port) are off, and a tip on them gives the host's own sentence. The reference only greys them.
- **Landing button.** A slot's landing button is a small "-" that shows only while the slot holds a unit. The reference's "x" glyph reads as close on the lit map. An accepted change reaches the host at once, outside the drafts, and the callout is drawn again when the new view arrives.
- **The order of sides.** Rows sort by seat number with Neutral last, then type and unit name. The reference sorts the text of its side id.
- **The numbered seat flag** before a side's name is the user's decision.
- **Bonus icons in the rows.** The reference shows a unit's bonuses only in its tip. Here each row also shows their icons (the owner's decision of December 26, 2026).
- **The unit's tip on the whole row.** The reference shows it on the unit's origin flag only. Here the whole row shows it, the name, marks, icons and gaps included, and so does a carrier's name on the Transport tab (the owner's decision of December 31, 2026).
- **Strength, the damage marks and the attrition mark** are not in the reference. They show step losses, which the user asked for. The red cross and two red crosses are the reference's own status pictures. The yellow crosses are the same shapes in amber (`#F2B71F` with a `#9A6B00` edge), and the check is the port's own icon, drawn in the style of the reference's `arrow_up.svg`. The user asked for marks colored by what a unit can still take.
- **The Service section** of the Bonuses tip is a feature that the reference does not have. A word wider than the tip would wrap inside the word instead of ending in an ellipsis, which no shipped city name needs.

## Open Questions

None.

## Code Entry Points

`StackCalloutModel` in `AgentWars.Presentation/Panels`, `DamageMarks` in `AgentWars.Presentation/Board`, `BattlePopups` in `AgentWars.Presentation/Battles`, `BonusesTip`, `UnitBonusTips`, `ServiceSection` and `ServiceFacts` in `AgentWars.Presentation/Tooltips`, `StackCallout`, `UnitFlags` and `OriginFlag` in `AgentWars.Godot/Chrome`.
