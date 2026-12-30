# Build Tab

The console tab that lists every build queue this seat owns.

## Purpose

Show all of the seat's queues, production, credits and fielded units against their caps in one place, and let the player fly to a hex, open its build popup, flip Keep building, or edit several queues together. The reference has only a disabled placeholder, so this design follows [ux-specification.md](../ux-specification.md) and board 8.

## Availability

Enabled in the console while a seat plays a match, knocked out or not. It is disabled while observing and in a replay of an Electron recording, because it lists only this seat's own hexes. A console on Build moves to Command when observing starts. A knocked-out seat sees "You hold no build hexes."

## Information Displayed

- **Header.** The title "Build" and the subtitle "{n} build hexes", or "1 build hex". A muted sentence follows: "Every queue you own, in one place. Click a row to fly the camera there and open its build popup."
- **Summary.** Production ("⚒︎{n} /turn", the top bar's number), Credits, Upkeep (the mercenaries' cost per turn) and Reserved (credits held for hires). Under "Fielded against caps" are five meters, Inf, Arm, Nav, Air and Msl, each "{fielded}/{cap}" with a thin bar. Mercenaries are not counted. A full meter shows in the warning color.
- **Filters.** All, Building, Paused, Idle and Hire, each in a small raised box with its count. One is chosen at a time, outlined with bright text, and All at first. All shows every build hex. Paused shows the hexes with a pause note, Building the others with a next item (queued or kept), and Idle those with nothing to build. Hire shows every hex where the seat can hire, build hexes and hire-only hexes alike.
- **Cards.** One for each hex, build hexes first by production (highest first) and then hex code, and then hire-only hexes by hex code.
  - Line 1: the place name and the code in parentheses, and the build popup's production text at the right.
  - Line 2: one chip for each queue entry, with " ×{count}" above 1, or the kept item when the queue is empty and Keep building is on. The chips wrap onto more lines, so a long queue never widens the console. At the right is the Keep building pill.
  - Line 3: a progress bar (stored points over the next item's cost) and the status: the build popup's pause note in the warning color, "next in {n} turns" ("1 turn", or "?" when it cannot be worked out), or "Nothing queued".
  - A hire-only hex (a hex where mercenaries can be hired and that is not a build hex) shows its name, code and "Mercenaries for hire", with no chips, pill or bar. It appears only under Hire.
- **Empty list.** When the filter shows no card, the muted line "No hexes match." stands in for the cards, and the footer stays at the bottom.
- **Footer.** Two equal columns across the footer: the Edit Selected button centered in the left one and the Select All button in the right one, both as wide as the wider label.

## Inputs and Responses

- **Click a card.** Makes a build hex's card the tab's whole selection, with the gold border of a shift-click, so a later shift-click adds to it. A hire-only card clears the selection. The camera glides to the hex, keeping its zoom, and when the glide settles the hex's popup opens there: the build popup for a build hex, or the hire popup for a hire-only hex. During playback the camera still glides but no popup opens.
- **Shift-click a build hex card.** Adds the hex to the tab's selection, or takes it out. Shift-click on a hire-only card does nothing. A selected card has a gold border.
- **Keep building pill.** A toggle that sends the change to the host at once, as the popup's checkbox does. It is disabled when Keep building cannot change and during playback. A press on it never opens a popup and never changes the selection.
- **Edit Selected.** Enabled with one or more selected hexes when the filter lists a card, and never during playback. While enabled its label ends with the number of selected hexes, as in "Edit Selected (10)". The camera glides to the first selected hex and the hexes are selected on the map. When the glide settles, two or more hexes open the multi-hex build popup, with the first hex's queue as the template written to every selected hex ([multi-hex-build-popup.md](multi-hex-build-popup.md)). One hex opens its own build popup. The tab's own selection is cleared.
- **Select All.** While enabled its label ends with the number of build hex cards that the filter lists, as in "Select All (30)". It makes every one of them the tab's whole selection, in the list's order. A hire-only card is never selected, as with Shift-click, and a selected hex that the filter hides leaves the selection. It is disabled when the filter lists no build hex card, and works during playback, as a card's click does.
- A new view drops selected hexes that are no longer build hexes. When it drops a hex whose popup is still waiting for the glide, the wait starts again for the hexes left, and the first of them seeds the template.

## States

Empty, filtered list, empty filter ("No hexes match.", both footer buttons disabled), cards selected, pill off, on and disabled, and playback (pills and Edit Selected disabled). An enabled footer button reads its count, "Edit Selected (10)" or "Select All (30)", and a disabled one its plain label.

## Invariants

- Every number and note equals what the build popup and the top bar show for the same hex or seat.
- The Godot control holds no rules: every status, count and choice comes from `BuildTabModel` and `BuildTabState`.
- A press on the pill never opens a popup or changes the selection.

## Strategic and Tactical Differences

Strategic only.

## Several Humans

Only this seat's hexes are listed, and the host checks every edit as it does for the popup.

## Related Documents

- [console.md](console.md)
- [build-popup.md](build-popup.md)
- [multi-hex-build-popup.md](multi-hex-build-popup.md)
- [control-tooltips.md](control-tooltips.md)

## Known Deviations

- **Build times do not foresee repairs.** With step losses on, a damaged unit in a city of its side is repaired out of that hex's production, so an item in that queue can take a turn longer than the panel says.

- **Not in the reference.** The reference has a placeholder only. The design is the user's, from board 8, without its "NEW" badges, which marked what was new on the board.
- **The pause note keeps the popup's wording,** not board 8's shorter "Paused: unit cap reached".
- **The Keep building pill is a toggle,** a decision of December 16, 2026.
- **A plain click selects its build hex,** with the gold border, the owner's decision of December 24, 2026. Board 8 cleared the selection.
- **The footer has Edit Selected and Select All,** the owner's decision of December 24, 2026. Board 8 had "Edit selected together", enabled with two or more selected hexes, and a note, "Shift-click rows to select" or "{n} selected", where Select All now stands. The two equal columns with centered buttons of one width are the owner's request of December 25, 2026, as are the counts in the enabled buttons' labels.

## Open Questions

None.

## Code Entry Points

`BuildTabModel`, `BuildTabState`, `BuildTabRow`, `BuildTabPress`, `CapMeter`, `SideTotals`, `SettledPoint` and `ListedPopupWait` in `AgentWars.Presentation`, `BuildTab` and `BuildQueueCard` in `AgentWars.Godot/Chrome`, and `BuildTabHost` and `BuildHost.OpenListed` in `AgentWars.Godot/Play`.
