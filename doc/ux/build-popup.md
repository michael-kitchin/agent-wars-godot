# Build Popup

The queue of one hex, and the markers that open it.

## Purpose

Let a player queue unit production on a hex that they control. Hiring on the same hex comes later, as the Hire tab of the reference's popup.

## Availability

Build markers show in planning on each hex that the seat controls, has explored and that has production. They appear once the camera is at least one zoom level closer than the opening view, which is half the opening distance (about five wheel steps), and they hide again when it moves away. They hide while a fight's dice chips show. During playback they stay, and clicks on them and edits in an open popup are ignored. An observer and a knocked-out seat have none. A marker replaces the production text of its hex.

The popup closes on its close control, on Escape, on a press outside it and outside a marker, when the stack callout opens, when the hex is lost and when the seat can no longer play. A second press on the open hex's marker closes it too.

## Information Displayed

- A marker is a small teal button of 10 px bold text with the hex's production text, such as `⚒14 / 5t`. It sits at the hex's center, or lower on a hex with a unit or a port glyph or while T is held. The open popup's marker is brighter with a white edge. Its tip is "Build Units".
- The popup is 200 px wide: a close control, the hex's code and name, the tech tier with its icon when the match awards one, `Production (Build):` with the hex's points and "/ turn" (or "(none)"), and `Queue:` with the cost of the whole queue and the turns to finish it ("(none)" when empty, "?" when it can never finish).
- A paused queue says why in one muted line: `Queue paused: occupying units or fortifications required, every city cell fortified, and unit cap reached.`, with only the reasons that apply.
- Under the title Build Queue, an add control, one row for each entry (a type list, a count of 1 to 99, a remove control) and Keep building. A row whose type the hex can no longer build keeps that type first in its list. A hex that cannot build shows its reason, and a hex that the seat does not control shows the summary only.
- Every control has the reference's tip, and a type list adds the sentence of the chosen item.

## Inputs and Responses

- A click on a marker opens the popup and selects that hex. Shift-click toggles hexes in the selection and uses [multi-hex-build-popup.md](multi-hex-build-popup.md) for two or more.
- Add appends a row of the first item the hex can build, with a count of 1. A type or count change replaces that row, and remove drops it. The count is sent when Enter is pressed or the field loses focus, and it is corrected to 1 to 99 first.
- Each change is a whole new queue sent to the host at once, outside the drafts. The host's answer draws the popup again in place, and a refusal shows as the toast of any other edit.
- Keep building sends its own edit. It cannot be ticked while the queue is empty.

## States

Markers hidden or shown. Popup closed or open for one hex.

## Invariants

- A hex that the seat does not control never accepts a queue edit.
- A refused change never clears the rest of the queue.
- Costs, caps and what a hex may build come from the host's rules, never from the popup.

## Strategic and Tactical Differences

Strategic only.

## Related Documents

- [multi-hex-build-popup.md](multi-hex-build-popup.md)
- [selection-model.md](selection-model.md)
- [map-surface.md](map-surface.md)
- [order-lifecycle.md](order-lifecycle.md)
- [stack-callout.md](stack-callout.md)

## Known Deviations

- **The count is sent on Enter or on losing focus.** The reference sends a request for each key, which redraws the popup and drops the focus. The popup does not show a draft, because the host's answer comes back at once.
- **The country flags** of the hex name show as text without flags.
- **The marker is a Godot control** that follows its hex on the screen, so it reads at every camera angle. The reference's is a page button.
- **No move up or move down.** The reference's popup has none either.
- **Hiring** is not in the popup yet.

## Open Questions

None.
