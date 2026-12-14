# Console

The docked right panel that holds the tabs, and the footer with Ready.

## Purpose

Give the player one place for the lists that go with the map, and the controls that end the turn.

## Availability

Shown in a match, docked on the right, with 320 px of content and a 56 px tab rail. A match starts with it folded. It is absent in the lobby and while loading.

## Information Displayed

- **Tab rail** on the outer edge. Each tab is 56 by 58 px, an icon above a 9 px label. The tabs are Orders, Reports, Command, Build, Players and Forces. A tab whose content is not built is shown disabled. Orders and Reports are built.
- **Header** with the selected tab's name and a subtitle. On Orders the subtitle reads "N queued for turn T", where N counts every row of the four order groups. On Reports it reads "this match".
- **A count** on the Orders tab in the rail: the same N, hidden at zero. The Reports tab has one too, for the reports filed while it was not shown.
- **Tab content.** The Orders tab is in [orders-tab.md](orders-tab.md), and the Reports tab in [reports-tab.md](reports-tab.md).
- **Footer** under the content. It holds the commander status line, then, while observing, the checkbox "Start the next turn when every commander is ready", then the Ready button (see [console-command-bar.md](console-command-bar.md)).

  The status line reads "Commanders ready" or "Commanders planning · {ready} of {active} ready", and while observing "Planning · {ready} of {active} ready". Once model commanders play, it also shows a model name and the cost of the match. Only the host's seat sees the cost.
- **Folded.** Only the tab rail and a smaller Ready remain, and the status line is hidden. Ready then shows only its check mark while it reads "Ready", and wraps the "AI:" label onto two lines.
- While observing, the Orders tab shows "Nothing to order while observing."

## Inputs and Responses

- A click on a tab other than the selected one shows that tab.
- A click on the selected tab folds the console to its rail. A click on any tab while folded unfolds the console on that tab.
- The map takes the width that the console gives up, and gives it back when the console unfolds. The camera keeps its place.
- A click on the console never reaches the map.

## States

Folded and open. The state lasts until the client closes and is not saved. A match starts folded.

## Invariants

- A disabled tab never changes the content.
- The console never covers the minimap or the selection panel: they sit on the map's own area.
- Clicks on the map pick the hex under the pointer with the console open and folded.

## Strategic and Tactical Differences

Strategic only. The Orders tab follows the battle's theater with the battle milestone.

## Several Humans

The Players tab and the host-only controls come with the multiplayer milestone. Until then every tab shows only this seat's information.

## Related Documents

- [orders-tab.md](orders-tab.md)
- [console-command-bar.md](console-command-bar.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- **The Players tab is new,** for several humans. Build and Forces will work in the port, and are only placeholders in the reference.
- **The Players icon** is drawn in the style of the others, which are the reference's own.
- **The Orders tab stays enabled while observing.** The reference disables it and moves to its Commanders tab, which is not built yet.
- **The status line** has no dot, model name or cost until model commanders play.
- **Disabled tabs.** Command comes with the console and panels work (G4.2), Build and Forces with G4.4, and Players with the multiplayer milestone (G6). Each tab shows its tip ([control-tooltips.md](control-tooltips.md)): the three that exist give Electron's sentences, and Build, Players and Forces give "{name} is not available in this version." while disabled.

## Open Questions

None.

## Code Entry Points

`ConsoleState` in `AgentWars.Presentation/Panels`, `ConsoleFrame` in `AgentWars.Godot/Chrome`.
