# Selection Model

How this seat selects its units, and what clears or keeps that selection.

## Purpose

One selection drives the selection panel, the gold ring under selected stacks on the map, the highlight of the Orders tab's rows and the Forces tab's rows, the aim buttons, and double-click orders. A click on a hex also records the hex under the pointer, which is separate from the unit selection. A Forces row or Next idle unit changes the selection the same way as an Orders row ([forces-tab.md](forces-tab.md)).

## Availability

Selection works in Strategic planning only, with no popup that needs a choice open. It is off while this seat is Ready, during Resolving and Playback (except right-click, which still clears), in Observe, when knocked out, and when the match is over. In Observe a click selects only the hex, and the selection panel shows that hex without its units.

## Information Displayed

- A gold ring (`#f2c14e`) lies on the ground under every stack that holds a selected unit. It is a ring, not only a color, so it stays readable on seat 6's gold.
- The piece's top ring and tab rings turn gold too, and the layer of each selected unit has a gold band, in the order of the stack callout's rows ([map-surface.md](map-surface.md)).
- The selection panel names the first selected unit's hex and lists the selected units. It is hidden when nothing is selected.
- The aim buttons of the panel show which kind of order the selection can aim.

## Inputs and Responses

The gesture rules are decided by `MapGesture` in `AgentWars.Presentation`, with a limit of 500 ms for a double-click and 6 pixels of travel.

### What Can Be Selected

- Only this seat's units. A click on a piece picks the piece's hex, because pieces hover above the ground.
- A plain click on a hex that holds one unit only, a stationary selectable unit of this seat, replaces the selection with that unit after the double-click delay, so a double-click can still apply to the units selected when the gesture began. A second click before the delay ends selects the unit at once. The stack callout stays closed.
- A plain click on any other piece, an enemy-only or embarked-only piece, or a stack opens the stack callout after the same delay. A hex with one selectable unit and any other unit, whether an enemy, Neutral, another seat's unit or a unit aboard it, opens the callout and selects nothing, on the world map and in a battle. So a double-click on such a hex selects no unit either.
- Shift-click on a piece whose hex holds exactly one selectable unit toggles that unit at once and cancels the delayed single-select. Shift-click on a piece with two or more selectable units, or none, opens the callout when a plain click would, and toggles no unit.
- Enemy units never join the selection. A land unit aboard a carrier is not selectable.
- While an aim button is on, a click does not change the selection, open the callout or record a hex. The double-click places the order.
- Shift is the only modifier. Control and Alt never toggle a unit.

### Clearing and Keeping

- Right-click on the map, or the selection panel's close control, clears the selection, the gesture's snapshot, the selected hex, the hover preview and every aim. Queued orders stay.
- A ranged attack, strike, air drop, ferry or launch accepted by the planner clears the selection and turns the aim off. A grouped march clears the selection too.
- Confirming Dismiss removes the mercenary from the selection and turns every aim off. When other units stay selected, the selected hex becomes the first remaining unit's hex.
- Clicking another hex never clears a selection, and neither does a click on the selected hex that misses its piece. Right-click is the map gesture that clears.
- A new view drops from the selection every unit that no longer exists.
- Knockout, the end of the match and Observe clear it.

### Aim Buttons

- When every selected unit is air, the button aims an air strike. When every selected unit is a missile, it aims a launch. When every selected unit can make a direct ranged attack and none is air or a missile, it aims a ranged attack. Infantry on the world map cannot, and the button is off with its reason.
- Air mixed with another type, or missiles mixed with another type, turns the button off with its reason.
- The air-drop button is on only when every selected unit is an air unit with infantry aboard.
- Turning an aim on does not change the selection. Clicking the pressed button turns it off and keeps the selection.
- An empty selection hides the buttons and turns every aim off.

## States

| State | Selection |
|---|---|
| Strategic planning | Works as above |
| Ready | Frozen. The ring stays, and nothing can be added or removed |
| Resolving, Playback | Map clicks do nothing. Right-click and the panel's close control still clear it |
| Observe, Knocked out, Match over | Empty and off |

## Invariants

- A double-click never plans an order for a unit that was only hovered on the second press. It uses the selection from the start of the gesture.
- Right-click never cancels a queued order.
- Enemy units never become selected units.
- A left click on another hex never clears a unit selection.
- Air mixed with any other type, or missiles mixed with any other type, never starts an aim.

## Strategic and Tactical Differences

The strategic map and the battle map of a battle that the player fights use these rules, with one change: a double-click outside the battle area, with units selected and no aim, shows the toast "That hex is outside the active tactical battle." The battle's orders are described in [tactical-battle-controls.md](tactical-battle-controls.md).

## Several Humans

"This seat's units" replaces "human units". Another human's units are enemy units to this seat. A seat never selects a unit that it cannot see.

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [input-map.md](input-map.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- **The selection ring** lies on the ground under the stack, for the reason in [map-surface.md](map-surface.md).
- **The ring pulses.** Electron's ring is static. Here the gold ring's opacity runs from 0.55 to 1.0 and its size from 1.00 to 1.08 on one slow clock of 1.6 seconds. It is the user's decision (December 15, 2026). The pulse is the only motion of the ring and writes nothing while no ring shows.
- **A selected stack lifts.** Electron's selected marker does not move. Here a stack that holds a selected unit rises 0.6 world units over 0.15 seconds with an ease-out and falls back when it is deselected, carrying its stalk with it, while its ground ring and shadow stay on the ground and the rings on the piece are gold. A change in the middle starts from the current height. A piece in flight during a playback keeps its arc and is not lifted, even while the hex it is nearest to is selected. The user's decision (December 15, 2026).
- **Selected layers are banded.** Electron's marker has no layers. Here each selected unit's layer has a gold band (the owner's decision of December 26, 2026).
- **Reduce motion** ([settings.md](settings.md)) stills both: the ring does not pulse and a selected stack lifts at once.
- **The player's own piece under the pointer has an outline.** Electron has no hover cue on a marker. Here the top face of the piece gets a gold band at its rim (`#FFC83D`) with a thin dark hairline just inside it (`#1A1F28` at 70 percent), so the piece keeps its size, at the owner's request (December 24, 2026) over earlier rings outside the marker. It shows on a pile that holds at least one unit of the seat that plays. Enemy piles, last-seen markers and an observer's view get none, and it is hidden during a playback and while the pointer is over the interface. The user's decision (December 15, 2026).
- **Build selection** follows the reference's click rules in `BuildSelection`: a plain click selects one build hex and opens its popup, and a second click closes it. Shift toggles hexes only while every selected hex and the clicked one are build hexes. Two or more selected hexes use [multi-hex-build-popup.md](multi-hex-build-popup.md), and one hex left or a lost hex returns to the single popup ([build-popup.md](build-popup.md)).
- **Hire markers** select their hex like a plain click and never join a Shift selection. A hex that the seat can neither build on nor hire from leaves the selection when a view arrives.

## Open Questions

None.

## Code Entry Points

`UnitSelection` and `MapGesture` in `AgentWars.Presentation/Selection`, `MapInput` in `AgentWars.Godot/Play`.
