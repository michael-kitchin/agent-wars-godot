# Multi-Hex Build Popup

One template queue written to several build hexes.

## Purpose

Let a player give two or more of their production hexes the same queue in one step.

## Availability

Shift-click a build marker ([build-popup.md](build-popup.md)) while the selected hexes and the clicked one are all build hexes. A second hex opens this popup, and a third or later joins it. Shift on a selected hex drops it: one hex left returns to the single popup, and none closes. A hex that the seat loses leaves the selection in the same way. The Build tab's Edit Selected button opens it too, for two or more cards selected there by Shift-click or Select All ([build-tab.md](build-tab.md)). Everything that closes the single popup closes this one, and each way of closing empties the selection and the template.

## Information Displayed

- The popup is 200 px wide and shares its frame, lines, rows and controls with the single popup, through one set of parts.
- The selected hexes' codes in bold, joined with "and" for two and a serial comma for more, then the count: `(EG) and (DY) (2 hexes)`.
- `Tech:` with each tier the hexes make, Basic and Advanced, each with its icon, when the match awards tech.
- `Production:` the total of the hexes' points with "/ turn".
- `Queue:` the template's cost, and the turns to finish it: one number when every hex takes as long, a range such as `1–5` when they differ, and `?` when one cannot finish. `(none)` while the template is empty.
- Under the title Build Queue, an add control, one row for each template entry (a type list, a count and a remove control) and Keep building.
- A type is labeled `(all hexes)` when every selected hex can build it, `(1 hex)` or `(n hexes)` otherwise. A row lists every type that at least one hex can build, and its own type even when none can.
- Keep building is ticked only while every selected hex keeps building, and it can change only while every hex has a row or already keeps building.

## Inputs and Responses

- The template starts as the queue of the hex whose popup was open when the second hex joined, and it is written to both hexes. A hex that joins later gets the template.
- Every change to the template (add, type, count, remove) is written to every selected hex, as one edit for each, and the edits go to the host as one request (`editBatch`), which it answers with one view. Each hex gets only the entries that it can build, as the reference filters them, and a hex that can build none of them gets an empty queue. At a port without sea access whose queue holds ships, the naval rows stay, so those ships stay queued. The host still checks every entry.
- A change from this popup never raises a "can't build" toast for a type that a selected hex cannot build, because the popup already implies that not every hex builds every type. The one case that the host still refuses, the naval rows that keep the queued ships, is not reported. The single-hex popup still shows the host's refusal.
- When the host refuses one hex's edit, the others stay, and one toast shows the first refusal, as for any other edit.
- Ticking Keep building sets the flag on every selected hex except one whose queue the template leaves empty and that does not already keep building, so the popup never raises "Keep building requires at least one queued unit." The single-hex popup still shows that refusal, and the host still checks every edit. Clearing the box clears every selected hex.
- Playback ignores every change, as for the single popup.

## States

Closed, or open for two or more hexes.

## Invariants

- A refused edit on one hex never undoes the others.
- What a hex may build comes from the host's rules.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

None. A seat selects and edits only the build hexes of its own view, and the host checks the edit on each hex.

## Related Documents

- [build-popup.md](build-popup.md)
- [selection-model.md](selection-model.md)

## Known Deviations

- **The count is sent on Enter or on losing focus,** as in the single popup.
- **A long type label is clipped** at the popup's width, as the reference's list is.
- **Keep building passes over a hex that the template leaves empty,** the owner's decision of December 25, 2026. The reference sends the flag to every selected hex and fails such a hex with "Keep building requires at least one queued unit."

## Open Questions

None.

## Code Entry Points

`MultiBuildModel`, `MultiBuildChange`, `MultiBuildRow` and `MultiBuildOption` in `AgentWars.Presentation/Build`, `MultiBuildPopup` in `AgentWars.Godot/Chrome`, `BuildHost` in `AgentWars.Godot/Play`, and `EditRequests` and `EditBatchRequest` in `AgentWars.Host/Protocol`, which group the edits into batches.
