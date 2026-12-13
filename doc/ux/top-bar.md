# Top Bar

The fixed bar across the top of the window.

## Purpose

Tell the player who is in the match and what each side is doing, whose view the map shows, and which turn it is.

## Availability

Shown in a match, in the usual face on the deeper bar color of [../ui-style-guide.md](../ui-style-guide.md). In the lobby and while loading the bar shows the title only.

## Information Displayed

From left to right:

- **This seat's chip,** first, with the numbered seat flag, the seat's name, a status and the mark "You". While observing there is no such chip.
- **One chip per other seat,** in seat order, each with its numbered seat flag, its name and a status: Planning, Ready, Thinking (an AI that is still planning, with the time), or Knocked out. Knocked out comes from the view, not from the seat's phase. A knocked-out chip is muted.
- **View as,** only while observing. A dropdown of "All sides" and then each seat still in the match. A knocked-out seat is disabled.
- **The date block,** on two lines: the match date ("March, Year 1" on the global map, "March 8th, Year 1" on a regional map) and "Turn N · Planning". The date comes from the game calendar.
- **Settings,** which opens the Settings dialog.

Below a 1,360 px window, the chips shorten their names sooner.

The readouts of the reference (Production, Credits, Forces, home counts and Cities), the game menu button and Help come with the console and panels work.

## Inputs and Responses

- Choosing a side in View as asks the host to change the observer's view. The board changes when the host's view arrives.
- Settings opens the dialog. A second click closes it.
- A chip takes no click.

## States

- Match: as above.
- Observing: no "You" chip, with View as.
- Lobby and loading: the title only.

## Invariants

- Every seat has a chip, human or AI, with the numbered seat flag.
- The bar never shows a status that this seat cannot know. A seat's phase is public, and its orders are not.
- Duplicate names are allowed, and the flag tells seats apart.

## Strategic and Tactical Differences

The battle header is not built.

## Several Humans

Every human seat has a chip with its own status. The first chip is always this seat's.

## Related Documents

- [../ui-style-guide.md](../ui-style-guide.md)
- [../multiplayer-v1.md](../multiplayer-v1.md)
- [console-command-bar.md](console-command-bar.md)

## Known Deviations

- The "Start the next turn when every commander is ready" checkbox sits in the top bar and not in the console footer, because the console starts folded. The interface is being compared with the reference, which may move it.
- The game menu, Help, the readouts, the turn limit and the turn-timer pill come with later milestones.
- Resting on a chip does not show the seat's unit counts until the tooltips exist.

## Open Questions

None.

## Code Entry Points

`TopBarModel` in `AgentWars.Presentation/Panels`, `TopBar`, `ViewAsPicker` and `SeatBadge` in `AgentWars.Godot/Chrome`.
