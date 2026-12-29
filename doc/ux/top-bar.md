# Top Bar

The fixed bar across the top of the window.

## Purpose

Tell the player who is in the match and what each side is doing, whose view the map shows, and which turn it is.

## Availability

Shown in a match, 44 px high, on the deeper bar color of [../ui-style-guide.md](../ui-style-guide.md). On the new-game screen it is the new-game bar: Back, the title "New game", "Load game…", Settings and "Watch a recording…" ([new-game-dialog.md](new-game-dialog.md)). The reference's holds the game menu button, the title, "Load game…", Settings and Help.

## Information Displayed

From left to right:

- **The game menu button,** which opens [the game menu](game-menu.md).
- **This seat's chip,** with the numbered seat flag, a person's outline for a human seat or a chip glyph for a seat that an AI commander or a stand-in plays (from board 07, because the reference has neither), its name as "{name} (You)", and then the word "vs". While observing, an eye and the word "Observing" take their place.
- **One chip per other seat,** in seat order, each with its numbered seat flag, the same person or chip icon, its name and a status:
  - Planning is an arc in the seat's text color.
  - Ready is a check in `#86EFAC`.
  - A knocked-out seat has a dimmed flag, its name struck through, and "(T{N})" for the turn it went out. Knocked out comes from the view, not from the seat's phase.
- **View as,** only while observing: the label "View as" and a dropdown of "All sides, no fog" and then each seat. A knocked-out seat is disabled.
- **The readouts:** Production, Credits, Forces, Your home, and Enemy homes. Credits adds " + ¤N/turn" while the seat has mercenaries that cost upkeep. Each shows a tip while the pointer rests on it: what it counts. The Credits tip names the balance, the upkeep, the hire amount already taken and what a credits item is worth. The Forces tip lists each unit type against its cap, with mercenaries left out, and an observer's lists every side still playing against the caps added together. The Cities tip lists every active side's city hexes, highest first. Cities takes the place of Enemy homes in a match with a turn limit. An observer of every side sees only Production and Forces, summed over the sides still in.
- **The date block,** to the right of the free space, on two right-aligned lines: the match date ("March, Year 1" on the global map, "March 8th, Year 1" on a regional map) and "Turn N · Planning", or "Turn N · Observing". The date comes from the game calendar. In a finished match both name the last turn played (Known Deviations).
- **Settings,** which opens the dialog with the tabs Match, Settings and About ([../ux-specification.md](../ux-specification.md), Settings), and **Help,** which opens the same How to play guide as the game menu ([game-menu.md](game-menu.md)), with the tip "Open the How to play guide on GitHub in your web browser." A browser that cannot be opened shows the menu entry's error toast.

The bar holds no Ready button and no checkbox. Both are in the console's footer ([console.md](console.md)).

Below a 1,360 px window the readouts lose their captions. A name is at most 220 px wide, or 120 px below a 1,100 px window. When the bar is still too wide, the names shrink further in proportion, so Settings and Help stay in the window. A shortened name ends in an ellipsis.

## Inputs and Responses

- Choosing a side in View as asks the host to change the observer's view. The board changes when the host's view arrives.
- Settings opens the dialog on the Match tab, which shows the options of the match in force and lets the host seat change them. A second click closes it.
- A chip takes no click. The player's own chip, and each AI chip while observing, shows a tip with that side's units by type, cheapest first, and a bold total. Another side's chip shows a player no counts, not even of the units in sight.

## States

- Match: as above.
- Observing: no "You" chip, with View as.
- Replay of a recording: as while observing every side, with the turn that the replay shows. Every side still in reads as ready, and View as is disabled ([replay-panel.md](replay-panel.md)).
- Replay over a match: the chips, the readouts and the date of the turn on screen, as the seat saw them. The readouts are the seat's own, or those of the side that an observer looks as, and are summed over the sides still in only for a viewer of every side ([replay-panel.md](replay-panel.md)).
- New-game screen: the new-game bar.

## Invariants

- Every seat has a chip, human or AI, with the numbered seat flag.
- The bar never shows a status that this seat cannot know. A seat's phase is public, and its orders are not.
- Duplicate names are allowed, and the flag tells seats apart.

## Strategic and Tactical Differences

While a battle is on screen, the bar shows the battle header in place of the sides, View as, the readouts and the date. It keeps the menu button, Settings and Help, and takes the battle bar colors of [../ui-style-guide.md](../ui-style-guide.md). From left to right it holds:

- **The place block,** at most 430 px wide: the title "Battle at (E8)" with the hex's code, and the hex's place name, and under them the status line "Beat N", the beats left as " (N left)" with a limit (crimson from 5 on), the phase, the quiet-beat count once it has one, the date, a note when a garrison defends, and the weather's icon and word when the weather bonus is on, as in the reference. The beats left and the quiet beats show only in a battle between AI sides that an observer watches, because neither ends a battle between a player and an AI side or Neutral. The place name ends in an ellipsis when it does not fit, as in the reference. The status line does too, but before the weather, which always shows at its end (Known Deviations).
- **The force bar,** centered and 320 px wide, or 160 px without the sides' names and the caption in a window of 1,099 px or less. It shows each side's count of sub-units and the lead's share, in the seats' bar colors, with a light edge where they meet. It keeps the counts from before a beat until the beat has played.
- **Exit Battle,** beside Settings ([tactical-battle-controls.md](tactical-battle-controls.md)). For a player who fights, it has a tip of its own, and it is disabled from the press of Ready until the beat has played or the host refuses it.

Everything but the date, the weather and the names comes from the newest battle view, and the date and the names from the newest world view. The weather is that of the battle's hex for the battle view's own strategic turn, because the engine fixes a battle's weather from the turn on which it starts, and the battle's map draws the same weather ([map-surface.md](map-surface.md), Weather).

## Several Humans

Every human seat has a chip with its own status. The first chip is always this seat's. A person who is away shows a ring with a slash, a seat that the stand-in commander plays shows a diamond, and a seat that nobody holds shows a dotted ring, each with its sentence as a tip. The clock pill sits left of the date while a turn, beat or offer clock runs.

## Related Documents

- [../ui-style-guide.md](../ui-style-guide.md)
- [../multiplayer-v1.md](../multiplayer-v1.md)
- [console-command-bar.md](console-command-bar.md)
- [match-banners.md](match-banners.md)
- [tactical-battle-controls.md](tactical-battle-controls.md)

## Known Deviations

- **A finished match names the last turn played.** The reference names the turn after it. In a finished match, the result and the top bar name the last turn played, while the weather icons, the hex tooltips and the selection panel still use the date of the turn after it. This is the user's decision.
- **Numbered seat flags** take the place of the reference's colored dots, by the user's decision. This seat's chip says "You", because several seats can be human.
- **Settings has a second tab.** The reference's dialog holds only the match's options. The Settings and About tabs are the user's decision.
- **The chip tip's token is the type's picture,** not a token in the side's colors. The reference draws a small token before each count. Here each line has the type's picture, because a tip run carries no seat color and the picture reads on the tip's dark ground. The word Total is in bold.
- **Back takes the place of the game menu button** on the new-game bar and returns to the [title screen](title-screen.md), which the reference does not have. "Watch a recording…" is new there too ([new-game-dialog.md](new-game-dialog.md)).
- **Help opens the guide.** The reference keeps Help disabled, with the tip "Help is not available in this version." The port opens the How to play guide from it, as the game menu's entry does, by the user's decision. The Match tab of Settings already shows the options in force, and the host seat changes them there while it plans a turn ([settings.md](settings.md)).
- **New for several humans:** the statuses of seats that people left and the clock pill, as [match-banners.md](match-banners.md) says. Solo play shows neither.
- **A long battle status line keeps its weather.** The reference trims the end of the line, weather included. The header trims the part before the weather instead, so the weather's icon and word always show.
- **The battle header's flags stand before the name.** The reference draws each country's flag inside the caption. The header draws one flag for each country, then the plain name, so the name can still be trimmed with an ellipsis.

## Open Questions

None.

## Code Entry Points

`TopBarModel`, `TopBarReadouts`, `ReadoutTips` and `SideUnitCounts` in `AgentWars.Presentation/Panels`, `TopBar`, `ViewAsPicker` and `SeatBadge` in `AgentWars.Godot/Chrome`.
