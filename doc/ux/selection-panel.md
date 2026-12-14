# Selection Panel

The panel at the map's bottom left that describes the selected units, their hex and their orders.

## Purpose

Show what the player has selected, where it stands and what it was told to do, and hold the buttons that aim a ranged attack, an air strike, an air drop or a launch.

## Availability

Shown in Strategic planning, Waiting and Playback while at least one of this seat's units is selected. Hidden when nothing is selected, in the lobby, and while a knocked-out or match-over dialog is open. In Observe a clicked hex shows without units.

## Information Displayed

- **Two states.** Compact shows the summary bar alone. Expanded shows the bar with the details under it. The client opens compact.
- **Summary bar,** 50 px, from left to right: an expand control, 32 px wide and as high as the bar (a chevron up while compact, down while expanded); two lines of text; the air-strike target list while a strike is aimed; the aim buttons; and a close control of the same size as the expand control, with a divider on its left.
- **First line:** the hex code of the first selected unit's hex in parentheses, or "?" when it cannot be found, then " · " and "N selected of M". With exactly one unit selected, its origin flag and name replace the count. When selected units also stand in other hexes, the line ends with " · +K elsewhere".
- **Second line:** a hint for the next gesture, the first that applies: "Playback is running · right-click to deselect"; "Double-click a target in range" while an aim is on; "Missiles can't move · right-click to deselect" when every selected unit is a missile; "Missiles can't move with other units"; "Air units can't move with other units" for air mixed with other types; "Double-click a hex to ferry · right-click to deselect" for an all-air selection; otherwise "Double-click a hex to move · right-click to deselect".
- **Aim buttons.** One button aims a ranged attack, a strike or a launch, as [selection-model.md](selection-model.md) says, and reads pressed while aiming, in attack crimson. The air-drop button sits left of it and shows when every selected unit is air and at least one carries infantry. It is on only when every selected air unit does. A greyed-out button shows its reason in the details, under the unit rows.
- **Details,** while expanded: the hex's code in place of a naming line (the line that names the place comes with hex tooltips), then the hex's chips: terrain (not on an unexplored hex, as the reference tells no terrain there); "Home" or "{side} home" or "Neutral"; each only when it applies. Then one row per selected unit, in selection order: the type's symbol in white on a round 22 px mark in the seat's color, the origin flag and name, the hex code in parentheses for a unit in another hex, and its queued order in the words of the Orders tab, with a cancel control, or "No orders". A mercenary has Dismiss, which switches that row to Cancel and Confirm.
- **Size.** 440 px wide, 12 px in from the map's left and bottom edges, never wider than the map minus 24 px. Compact it is the bar's height. Expanded it fits its content up to half the map's height, and the rows scroll past that. A resize grip on the top right, only while expanded, sets a width from 400 to 640 px and a height from 140 px to the map's height minus 24 px.
- While an aim is on, the panel's border and the pressed button take the attack crimson.

## Inputs and Responses

- The expand control slides the panel over 150 ms with its bottom left corner fixed. A click during the slide sends it back.
- The close control clears the selection as a right-click does. Queued orders stay.
- An order's cancel control cancels that order as the Orders tab does.
- Confirm on a Dismiss row sends a dismiss edit for that unit. Cancel and Confirm stay disabled until the host answers. The unit and everything converted with it leave the selection.
- The grip resizes the panel. The state and size last until the client closes, and are not saved.
- Enter or Space on the focused expand control switches it.

## States

Hidden, compact, expanded, one hex, several hexes, resized, and Dismiss pending for a row.

## Invariants

- The panel never shows while nothing is selected.
- An order shown in the panel reads the same as its Orders tab row.
- The close control never cancels a queued order.
- Dismiss never shows during playback, on a regular unit, or on another side's unit.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Only this seat's units are listed. An enemy hex shows its code and chips and no rows.

## Related Documents

- [selection-model.md](selection-model.md)
- [order-lifecycle.md](order-lifecycle.md)
- [stack-callout.md](stack-callout.md)
- [orders-tab.md](orders-tab.md)

## Known Deviations

- The aim buttons show icons only, as the reference's do, and end controls are 32 px wide and full height. The reason shows under the unit rows, as in the reference. The type's symbol has no round mark, and the grip has its own strip.
- In Observe a clicked hex shows its code and chips. The reference shows the panel only for selected units. The user has not decided on this yet. It goes on the list of differences that the G4.1 comparison gives the user.
- The caption that names the place, the weather and tech chips, and the production chip come with the hex tooltips and the panels work.
- Control tips for the panel's buttons come with the tooltips.

## Open Questions

None.

## Code Entry Points

`SelectionPanelModel` and `AimButton` in `AgentWars.Presentation`, `SelectionPanel` in `AgentWars.Godot/Chrome`.
