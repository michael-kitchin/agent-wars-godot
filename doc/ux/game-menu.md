# Game Menu

The menu under the top bar's menu button: New game, Save game, Load game, Playback, Charts, Offer tactical battles, How to play, Leave match and Quit.

## Purpose

Keep match-level actions that the player uses rarely in one place, out of the way of turn play.

## Availability

The button is the first cell of the [top bar](top-bar.md) in a match. The menu opens in Strategic planning, Waiting and Playback, and while observing. It is not on the new-game screen yet ([top-bar.md](top-bar.md), Known Deviations).

## Information Displayed

A popup under the button, 250 px wide, in the panel colors with a 1 px border, in this order:

- **New game…**
- **Save game…**
- **Load game…**
- A line.
- **Playback…**, a checkbox with its key, P, on the right.
- **Charts…**, a checkbox with its key, C, on the right.
- A line.
- **Offer tactical battles**, a checkbox.
- **How to play**
- A line.
- **Leave match**
- **Quit**

Each entry has its tip ([control-tooltips.md](control-tooltips.md)). New game…, Leave match and Quit work. The other entries are shown in their place and are disabled, and their tip reads "{name} is not available in this version."

## Inputs and Responses

### Mouse

- A click on the button opens the menu, and a second click closes it. A press anywhere else closes it.
- New game… and Leave match end the match and open the new-game screen, with its choices kept. While a match runs, each first asks "Leave this match?" with the sentence "The match ends and cannot be opened again in this version." and the buttons "Leave match" and "Cancel". A match that is over leaves without a question.
- Quit closes the program. While a match runs it asks "Quit Agent Wars?" with the same sentence and the buttons "Quit" and "Cancel".
- New game… is disabled while a turn resolves or plays back, and its tip then reads "New game is available again once this turn or beat finishes resolving."
- A disabled entry shows its tip and does nothing.

### Keyboard

- Up and Down move between the entries that can be used, and wrap. The first of them has focus when the menu opens. Enter or Space chooses the focused entry.
- Escape closes the menu and gives focus back to its button. While the menu is open, Escape does not also close a popup under it. On the question, Escape is Cancel.

## States

Closed, the start state, and open. Choosing an entry closes the menu.

## Invariants

- A disabled entry never runs an action.
- The menu closes before an entry runs.
- No match ends without the question while it runs.

## Strategic and Tactical Differences

Strategic only. Tactical battles are not ported.

## Several Humans

Leave match leaves for this client only. The question's sentence will change with the multiplayer milestone, where leaving keeps the seat for a rejoin ([../ux-specification.md](../ux-specification.md), Console Panels).

## Related Documents

- [top-bar.md](top-bar.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [control-tooltips.md](control-tooltips.md)
- [input-map.md](input-map.md)

## Known Deviations

- **Leave match is new.** The reference has no such entry, because its matches can be loaded again.
- **New game… ends the match.** The reference opens the new-game screen over the match and keeps it going underneath. A match here cannot wait under the screen, so New game… does what Leave match does, and its tip says so.
- **The questions are new.** The reference asks nothing at New game or Quit, because its matches can be loaded again. A match in this version cannot be opened again until the core's work on saving (G3.8) and the screens for loading (G4.3) exist.
- **Not built yet.** Save game, Load game, Playback, Charts, Offer tactical battles and How to play are disabled. Offer tactical battles shows unchecked, because no battle is offered.
- **No menu on the new-game screen.** The reference's menu opens there too, with New game… disabled.

## Open Questions

None.

## Code Entry Points

`GameMenuModel`, `GameMenuItem`, `GameMenuAction` and `GameMenuState` in `AgentWars.Presentation/Panels`. `GameMenu` and `ConfirmDialog` in `AgentWars.Godot/Chrome`, and `GameMenuHost` in `AgentWars.Godot/Play`.
