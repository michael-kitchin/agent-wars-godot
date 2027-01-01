# Selection Panel

The panel at the map's bottom left that describes the selected units, their hex and their orders.

## Purpose

Show what the player has selected, where it stands and what it was told to do, and hold the buttons that aim a ranged attack, an air strike, an air drop or a launch.

## Availability

Shown in Strategic planning, Waiting and Playback while at least one of this seat's units is selected. Hidden when nothing is selected, in the lobby, and while a knocked-out or result screen is open. In Observe a clicked hex shows without units, as in the reference.

## Information Displayed

- **Two states.** Compact shows the summary bar alone. Expanded shows the bar with the details under it. The client opens compact.
- **Summary bar,** 50 px, from left to right: an expand control, 32 px wide and as high as the bar (a chevron up while compact, down while expanded); two lines of text; the air-strike target list while a strike is aimed; the aim buttons; and a close control of the same size as the expand control, with a divider on its left.
- **While observing,** a click on a hex selects it and clears the unit selection. The panel then shows only "(code)" and the hex's chips, with no unit rows, and is hidden when no hex is selected.
- **First line:** the hex code of the first selected unit's hex in parentheses, or "?" when it cannot be found, then " · " and "N selected of M". With exactly one unit selected, its origin flag and name replace the count, and the flag, the name and the gap between them show the unit's Bonuses tip. The line has no damage mark or bonus icons.

  When selected units also stand in other hexes, the line ends with " · +K elsewhere".
- **Second line:** a hint for the next gesture, the first that applies:

  | When | Hint |
  |---|---|
  | Playback runs | "Playback is running · right-click to deselect" |
  | An aim is on | "Double-click a target in range" |
  | Only missiles are selected | "Missiles can't move · right-click to deselect" |
  | Missiles and other types | "Missiles can't move with other units" |
  | Air and other types | "Air units can't move with other units" |
  | Only air units | "Double-click a hex to ferry · right-click to deselect" |
  | Anything else | "Double-click a hex to move · right-click to deselect" |
- **Aim buttons.** One button aims a ranged attack, a strike or a launch, as [selection-model.md](selection-model.md) says, and reads pressed while aiming, in attack crimson. The air-drop button sits left of it and shows when every selected unit is air and at least one carries infantry. It is on only when every selected air unit does. The buttons show icons only, as in the reference.
- **Details,** while expanded, from top to bottom:
  - A line that names the place, from the naming packs, with its country flags and bold headings. A hex with no caption has no line, and a name is never invented.
  - The hex's chips, each with its picture and only when it applies: terrain, weather (while the weather bonus is on and the hex is explored), tech tier (while the tech bonus is on and the printed map has a city there), production as `⚒N/turn` (above 0, never on the neutral border), and "Home", "{side} home" or "Neutral". An unexplored hex has no terrain chip. Home has a teal edge and another side's home a pink one. They read the same sources as the hex tooltip.
  - One row per selected unit, in selection order: the type's symbol in a 22 px round mark with a 1 px `#7dcec8` edge on the human seat's teal, the origin flag and name, the hex code in parentheses for a unit in another hex, and its queued order in the words of the Orders tab with a cancel control, or "No orders". A mercenary has Dismiss, which switches that row to Cancel and Confirm.
  - The reason for a greyed-out aim button.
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

In a battle that the player fights, the panel describes the selected sub-units, with these differences:

- The code is that of the battle's cell, the only chip is its terrain, and there is no line that names the place.
- The orders are the battle's, and no row has Dismiss.
- Infantry can aim a ranged attack. With a missile selected the aim button is off, with the reason "Missiles cannot fire or launch during a battle."

A battle that an observer watches has no selection.

## Several Humans

Only this seat's units are listed. An enemy hex shows its code and chips and no rows.

## Related Documents

- [selection-model.md](selection-model.md)
- [order-lifecycle.md](order-lifecycle.md)
- [stack-callout.md](stack-callout.md)
- [orders-tab.md](orders-tab.md)

## Known Deviations

- **The resize grip** has a strip of its own above the rows, so it never covers one.
- **Bonuses tip.** The first line with one unit selected, over its flag, name and gap, and the origin flag in a unit row show the Bonuses tip ([stack-callout.md](stack-callout.md)). In a battle it is the sub-unit's tip. It shows for every unit that the host sent a birth record for, own or not, and ends with the Service section where the viewer may read the unit's record.
- The buttons show their control tips ([control-tooltips.md](control-tooltips.md)).

## Open Questions

None.

## Code Entry Points

`SelectionPanelModel`, `SelectionPlace` and `AimButton` in `AgentWars.Presentation`, `SelectionPanel`, `SelectionHeader` and `SelectionDetails` in `AgentWars.Godot/Chrome`.
