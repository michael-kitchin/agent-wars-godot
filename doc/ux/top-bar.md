# Top Bar

The fixed bar across the top of the window.

## Purpose

Tell the player who is in the match and what each side is doing, whose view the map shows, and which turn it is.

## Availability

Shown in a match, 44 px high, on the deeper bar color of [../ui-style-guide.md](../ui-style-guide.md). On the new-game screen it is the new-game bar: the game menu button, the title "New game", "Load game…", Settings and Help.

## Information Displayed

From left to right:

- **The game menu button.**
- **This seat's chip,** with the numbered seat flag, the seat's name and the mark "You", and then the word "vs". While observing, an eye and the word "Observing" take their place.
- **One chip per other seat,** in seat order, each with its numbered seat flag, its name and a status:
  - Planning is an arc in the seat's text color.
  - Ready is a check in `#86EFAC`.
  - A knocked-out seat has a dimmed flag, its name struck through, and "(T{N})" for the turn it went out. Knocked out comes from the view, not from the seat's phase.
- **View as,** only while observing: the label "View as" and a dropdown of "All sides, no fog" and then each seat. A knocked-out seat is disabled.
- **The readouts:** Production, Credits, Forces, Your home, and Enemy homes or Cities.
- **The date block,** to the right of the free space, on two right-aligned lines: the match date ("March, Year 1" on the global map, "March 8th, Year 1" on a regional map) and "Turn N · Planning". The date comes from the game calendar.
- **Settings,** which opens the dialog with the tabs Match and This computer ([../ux-specification.md](../ux-specification.md), Settings), and **Help,** which is disabled.

The bar holds no Ready button and no checkbox. Both are in the console's footer ([console.md](console.md)).

Below a 1,360 px window the readouts lose their captions. Below 1,100 px the names are shortened sooner.

## Inputs and Responses

- Choosing a side in View as asks the host to change the observer's view. The board changes when the host's view arrives.
- Settings opens the dialog. A second click closes it.
- A chip takes no click.

## States

- Match: as above.
- Observing: no "You" chip, with View as.
- New-game screen: the new-game bar.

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

- Every seat has the numbered seat flag where the reference has a colored dot, by the user's decision. This seat's chip says "You", because several seats can be human.
- Settings opens only the match's options in the reference. The This computer tab beside them is the user's decision. The Match tab is not built yet and comes with the console and panels work (G4.2), so today the dialog holds only Relief exaggeration.
- The readouts show the numbers a view holds: Production, Credits, Forces, Your home, Enemy homes, and Cities in a match with a turn limit. The Credits readout has no upkeep suffix, because a view does not say where a unit was raised, and the readouts have no tooltips until the tooltips exist. While watching every side only Production and Forces show, summed over the sides still in. Settings and Help are icon-only cells with the reference's own icon paths. The "Observing" label, with its eye, shows while observing.
- The game menu button, Load game, the match options in Settings and the turn limit come with the console and panels work (G4.2) and later milestones. The statuses of seats that people left, and the turn-timer pill, come with the multiplayer milestone (G6).
- Resting on a chip does not show the seat's unit counts until the tooltips exist.

## Open Questions

None.

## Code Entry Points

`TopBarModel` in `AgentWars.Presentation/Panels`, `TopBar`, `ViewAsPicker` and `SeatBadge` in `AgentWars.Godot/Chrome`.
