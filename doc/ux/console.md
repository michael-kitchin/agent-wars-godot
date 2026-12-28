# Console

The docked right panel that holds the tabs, and the footer with Ready.

## Purpose

Give the player one place for the lists that go with the map, and the controls that end the turn.

## Availability

Shown in a match, docked on the right, with 340 px of content and a 56 px tab rail. A match starts with it folded, except a saved match that is played on, which opens on Command so that Start is in view. A finished saved match stays folded, and a guest who rejoins a running match does too. It is absent in the lobby and while loading.

## Information Displayed

- **Tab rail** on the outer edge. Each tab is 56 by 58 px, an icon above a 9 px label. The tabs are Orders, Reports, Command, Build, Players and Forces. A tab whose content is not built is shown disabled. Orders, Reports, Command, Build and Forces are built, and Players is built for a match between computers ([players-tab.md](players-tab.md)) and shown disabled in solo play. While observing, Orders, Build and Forces are disabled too, and a console on any of them moves to Command.
- **Header** with the selected tab's name and a subtitle. On Orders the subtitle reads "N queued for turn T", or "N queued for beat B" inside a battle, where N counts every row of the four order groups. On Reports it reads "this match", on Command "{n} opponents", or "{n} sides, observing" when no human plays, on Build "{n} build hexes", and on Forces "{n} units" or "{n} + {m} mercenaries".
- **A count** on the Orders tab in the rail: the same N, hidden at zero. The Reports tab has one too, for the reports filed while it was not shown.
- **Tab content.** The Orders tab is in [orders-tab.md](orders-tab.md), the Reports tab in [reports-tab.md](reports-tab.md), the Commanders tab, with Start or Stop and one card for each AI commander, in [opponent-tab-commander.md](opponent-tab-commander.md), the Build tab in [build-tab.md](build-tab.md), and the Forces tab in [forces-tab.md](forces-tab.md).
- **Footer** under the content. It holds the commander status line, then, while observing, the checkbox "Start the next turn when every commander is ready", then the Ready button (see [console-command-bar.md](console-command-bar.md)).

  The status line is read-only and has no tip. It holds a dot, a label, the model's name and the cost of the match. The dot is grey while planning is off, teal while it is on, and rose while a commander plans. The label reads "Commanders off" while planning is off and a model could plan, "Commanders planning · {ready} of {active} ready" while a model plans, and "Commanders ready" otherwise, and while observing the planning label is "Planning · {ready} of {active} ready". The model's name is the one model that leads a seat that still plays, "{n} models" when several do, and "No model" when only the built-in commander plays. The cost is the sum of the seats' cost, as "$0.00". Every player sees the cost, as the user decided.
- **Folded.** Only the tab rail and a smaller Ready remain, and the status line is hidden. Ready then shows only its check mark while it reads "Ready", and wraps the "AI:" label onto two lines. When several people play, the check mark carries a short count under it ("1/3" for one of three ready), Un-ready shows an undo arrow over the number of seats it waits on, and the full words are in its tip (`FoldedReady`). The reference has no second line to fold, so this is a port addition.
- Pressing Start on the Commanders tab folds the console and keeps the tab selected, so the next click on Command opens it again. Pressing Stop leaves the console as it is.

## Inputs and Responses

- A click on a tab other than the selected one shows that tab.
- A click on the selected tab folds the console to its rail. A click on any tab while folded unfolds the console on that tab.
- The map takes the width that the console gives up, and gives it back when the console unfolds. The camera keeps its place.
- A click on the console never reaches the map.

## States

Folded and open. The state lasts until the client closes and is not saved. A match starts folded, except a reopened live match, which opens on Command.

## Invariants

- A disabled tab never changes the content.
- The console never covers the minimap or the selection panel: they sit on the map's own area.
- Clicks on the map pick the hex under the pointer with the console open and folded.

## Strategic and Tactical Differences

While a battle is on screen, the Ready button presses the battle's beat, and shows what the commanders of the two parties do. The other tabs keep the world match. In a battle that the player fights, the Orders tab lists the orders of the beat ([orders-tab.md](orders-tab.md)).

## Several Humans

The Players tab ([players-tab.md](players-tab.md)) and the host's controls are built for a match between computers. In solo play every tab shows only this seat's information.

## Related Documents

- [orders-tab.md](orders-tab.md)
- [console-command-bar.md](console-command-bar.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [modes-and-transitions.md](modes-and-transitions.md)

## Known Deviations

- **The Players tab is new,** for several humans. Build and Forces work in the port, and both are only placeholders in the reference.
- **The content is 340 px wide, not the reference's 320 px.** Godot's scroll bar takes room beside the content, and at 320 px it covered the right edge of the Command tab's controls. The owner asked for the wider panel on December 28, 2026.
- **The Players icon** is drawn in the style of the others, which are the reference's own.
- **The status line names the models of the seats.** The reference has one selected model and names it. A seat has its own model here, so the line names the one model that leads the seats that play, or counts several. A match with only built-in commanders reads "Commanders ready" and not "Commanders off", because the built-in commander always plays.
- **Disabled tabs.** Players is disabled in solo play. Each tab shows its tip ([control-tooltips.md](control-tooltips.md)): Orders, Reports and Command give Electron's sentences, Build gives "Show every build queue you own, with production, credits and fielded units against their caps. Click the selected tab to hide the console and widen the map.", Forces gives "Show your order of battle, grouped by unit type, with each unit's hex and status. Click the selected tab to hide the console and widen the map.", and Players gives "Players is not available in this version." while disabled.

## Open Questions

None.

## Code Entry Points

`ConsoleState` in `AgentWars.Presentation/Panels`, `CommandersModel` and `CommanderCard` in `AgentWars.Presentation/Commanders`, `ConsoleFrame`, `CommandersTab`, `CommanderCardRow` and `ConsoleStatusLine` in `AgentWars.Godot/Chrome`, and `MatchCommanders` in `AgentWars.Godot/Play`.
