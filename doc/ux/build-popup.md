# Build Popup

The queue of one hex, the hiring of mercenaries on it, and the build panels that open them.

## Purpose

Let a player queue unit production on a hex that they control, and raise or rehire mercenaries on any hex where hiring is open. A hex that can do both has one popup with the tabs Build and Hire.

## Availability

Every hex that shows a production figure has a build panel standing on it (see [map-surface.md](map-surface.md), Build Panels). A panel offers the popup, and is filled with the seat's side color, on each hex that the seat controls, has explored and that has production, and with a paler side color on each hex where the seat can only hire. Every other panel is black and takes no press: a click on it acts on the map as if it were not there. A panel that offers the popup shows and takes presses at every zoom, where no piece, no nearer panel and no ground in front covers it, and a black panel shows where its hex is at least 30 px across, as the label it replaces did. While a fight's dice chips show, a press is not taken and the panels keep their color. During playback clicks on them and edits in an open popup are ignored. An observer and a knocked-out seat have only black panels. The popup opens at the panel's face, also from a card of the Build tab, and the hire popup from a hire-only card there, after the camera glides to the hex ([build-tab.md](build-tab.md)).

A hire-only panel stands on each explored hex that the seat cannot build on but where hiring is open: nothing blocks it, and the hex can raise a unit or holds a Neutral unit in sight, or the seat already has an order there. A hex that the seat can build on and hire from keeps its build panel, whose tip says so.

The popup closes on its close control, on Escape, on a press outside it and outside a panel, when the stack callout opens, when the hex is lost and when the seat can no longer play. A second press on the open hex's panel closes it too.

## Information Displayed

- The popup's first line, and the hire panel's, is the hex's code in bold and its place name, with the flag of each country before its heading, as the hex tooltip names it.
- A panel shows the hammer sign as its icon and the production text beside it in bold cream, such as `14 / 5t`, shrunk when it is long. The face of a selected hex is lighter and has a cream border. Its tip is "Build Units", or "Build/Hire Units" on a hex that can also hire.
- A hire-only panel's face is the side color mixed halfway toward white, its icon and text are near-black (`#141414`) and its text is the production points of the hex. Its border is as on other panels. Its tip is "Hire Units". A press selects no hex, so it has no selected look.
- The popup is 200 px wide: a close control in its upper-right corner, level with the Build and Hire tabs when it has them, the hex's code and name, the tech tier with its icon when the match awards one, `Production (Build):` with the hex's points and "/ turn" (or "(none)"), and `Queue:` with the cost of the whole queue and the turns to finish it ("(none)" when empty, "?" when it can never finish).
- A paused queue says why in one muted line: `Queue paused: occupying units or fortifications required, every city cell fortified, and unit cap reached.`, with only the reasons that apply.
- Under the title Build Queue, an add control, one row for each entry (a type list, a count of 1 to 99, a remove control as small and square as the add and close controls, in the middle of its row) and Keep building. A row whose type the hex can no longer build keeps that type first in its list. A hex that cannot build shows its reason, and a hex that the seat does not control shows the summary only.
- Every control has the reference's tip, and a type list adds the sentence of the chosen item.
- A popup with the Hire tab, and the hire popup, are 280 px wide. The tabs are Build and Hire, and a hex starts on Build again when another hex was opened in between.
- The hire panel shows the hex's code and name, the tech tier, `Production (Hire):` with the production not yet ordered (only while something can be raised), a muted red sentence when credits or capacity ran out (`All credits allocated.`, `All production capacity allocated.` or both), and the reason when hiring is shut here (another side's home, not explored). It lists the types that fit, each as `Infantry (⚒60 + ¤5/turn)`, with a count and a Hire button. A section Neutral Units lists the Neutral units in sight that can be rehired, each with its price and a Hire button. A section Hire Queue lists the seat's orders on this hex, such as `2 Infantry (⚒60 + ¤5/turn)`, each with a remove button. The credits are those left after the orders already placed.

## Inputs and Responses

- A click on a panel's face opens the popup and selects that hex. A piece or a nearer panel in front of the face takes the point instead, and a drag that starts on a panel pans the map. Shift-click toggles hexes in the selection and uses [multi-hex-build-popup.md](multi-hex-build-popup.md) for two or more.
- Add appends a row of the first item the hex can build, with a count of 1. A type or count change replaces that row, and remove drops it. The count is sent when Enter is pressed or the field loses focus, and it is corrected to 1 to 99 first. A field also loses focus when its popup is drawn again, after another change or a new view, and its count then goes to the newest queue. It is dropped when that row may be another one now: when it holds another item or count, or a row was removed (`StaleCount`).
- Each change is a whole new queue sent to the host at once, outside the drafts. The host's answer draws the popup again in place, and a refusal shows as the toast of any other edit.
- Keep building sends its own edit. It cannot be ticked while the queue is empty.
- A press on a Hire button sends one order, a raise or a rehire, and a raise that does not fit the credits or the capacity shows its shortage under the type list without a request (`Not enough credits.`, `Not enough production capacity.` or both). A remove button on an order sends its removal, and the host gives the credits back. Shift on a hire-only panel acts as a plain click, since several hexes do not hire together.
- The hire orders are read through the seat's own view, so a unit or a fortification the seat cannot see changes nothing in the panel.

## States

Panels offering or black, selected or not. Popup closed or open for one hex.

## Invariants

- A hex that the seat does not control never accepts a queue edit.
- A refused change never clears the rest of the queue.
- Costs, caps and what a hex may build come from the host's rules, never from the popup.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Each seat sees the panels and popups of its own view only: Build on the hexes it controls, Hire where hiring is open to it, and its own queues, hire orders and credits. It edits only its own queues and orders, and the host checks every edit.

## Related Documents

- [multi-hex-build-popup.md](multi-hex-build-popup.md)
- [selection-model.md](selection-model.md)
- [map-surface.md](map-surface.md)
- [order-lifecycle.md](order-lifecycle.md)
- [stack-callout.md](stack-callout.md)

## Known Deviations

- **Prices with step losses.** The reference has no step losses. With the option on, which is the default for a new match, the popup and the hire panel show the higher prices and raise capacity of [combat-rules-v4.md](../combat-rules-v4.md), and a damaged unit's repair in the same city can make a queue take a turn longer than the popup says, as the user asked.
- **The count is sent on Enter or on losing focus.** The reference sends a request for each key, which redraws the popup and drops the focus. The popup does not show a draft, because the host's answer comes back at once.
- **Build panels in the world.** The reference writes the production on the hex and opens the popup from a page button that shows from a zoom. Here each hex with a figure has a 3D panel at every zoom, filled with the side color where it offers the popup and black where it does not (the owner's decision of December 26, 2026). A button with no face covers each offering panel, so tips and presses work as a button's.

## Open Questions

None.

## Code Entry Points

`BuildPanels`, `BuildPanel`, `PanelGeometry`, `PanelPick`, `BuildMarkers`, `BuildMarker`, `BuildPopupModel`, `BuildPopupTabMemory`, `BuildPopupTexts`, `BuildQueueChange`, `StaleCount`, `QueueMath`, `HirePanelModel`, `HireEntries`, `HireChange` and `HireTexts` in `AgentWars.Presentation/Build`, `BuildStage`, `BuildMarkerLayer`, `BuildMarkerButton`, `BuildPopup`, `BuildPopupParts`, `HirePanel` and `HirePopup` in `AgentWars.Godot/Chrome`, and `BuildHost`, `BuildMarkerFeed` and `BuildPopupWiring` in `AgentWars.Godot/Play`, and `BuildPanelLayer`, `BuildPanel3D` and `BuildPanelKit` in `AgentWars.Godot/Terrain`.
