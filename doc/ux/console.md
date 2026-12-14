# Console

The docked right panel that holds the tabs, and the footer with Ready.

## Purpose

Give the player one place for the lists that go with the map, and the controls that end the turn.

## Availability

Shown in a match, docked on the right, with 320 px of content and a 56 px tab rail. A match starts with it folded. It is absent in the lobby and while loading.

## Information Displayed

- **Tab rail** on the outer edge. Each tab is 56 by 58 px, an icon above a 9 px label. The tabs are Orders, Reports, Command, Build, Players and Forces. After G4.1 only Orders works. The others are shown disabled, and a disabled tab says nothing more.
- **Header** with the selected tab's name and a subtitle. On Orders the subtitle reads "N queued for turn T", where N counts every row of the four order groups.
- **A count** on the Orders tab in the rail: the same N, hidden at zero.
- **Tab content.** The Orders tab is in [orders-tab.md](orders-tab.md).
- **Footer** under the content. It holds the commander status line, then, while observing, the checkbox "Start the next turn when every commander is ready", then the Ready button (see [console-command-bar.md](console-command-bar.md)). The status line shows a dot, a label, the model's name and the cost of the match. In G4.1 the label reads "Commanders ready" or "Commanders planning · {ready} of {active} ready", and while observing "Planning · {ready} of {active} ready".
- **Folded.** Only the tab rail and a smaller Ready remain, and the status line is hidden. Ready then shows only its check mark while it reads "Ready", and wraps the "AI:" label onto two lines.
- While observing, the Orders tab stays enabled and shows "Nothing to order while observing.", because the observer's checkbox and Ready sit in the footer and the console starts folded. The reference disables its Orders tab and moves to its Commanders tab, which is not built yet.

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

The Players tab and the host-only controls come with the multiplayer milestone. In G4.1 every tab shows only this seat's information.

## Related Documents

- [orders-tab.md](orders-tab.md)
- [console-command-bar.md](console-command-bar.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- The tab icons are the port's own line drawings, because the reference's icon files are not copied. The commander status line has no dot or model name until the commanders play.
- While observing, the console shows an empty list with the sentence "Nothing to order while observing." until the Commanders tab exists.
- The model's name and the cost show once AI commanders play. Only the host's seat sees the cost.
- The Players tab is new, for several humans. Build and Forces work in the port, and are only placeholders in the reference.
- Reports, Command, Build, Players and Forces are disabled until their milestones: Reports and Command with the console and panels work, Build and Forces in G4.4, and Players in G6.
- Control tips for the tabs come with the tooltips.

## Open Questions

None.

## Code Entry Points

`ConsoleState` in `AgentWars.Presentation/Panels`, `ConsoleFrame` in `AgentWars.Godot/Chrome`.
