# New Game Dialog

The screen where this client sets up and starts its own match. Its layout is the reference's setup panel. Board 2 of the mockups decides only the parts for several humans, which come with the multiplayer milestone.

## Purpose

Let the player choose a map, the sides and their homes, and start a match that the client hosts in its own process.

## Availability

The client opens on it when started without launch options for the map proof or a match. It returns after Leave, New game and a cancelled or failed load.

## Information Displayed

The setup panel floats over a preview of the chosen map, 12 px in from the map's top-left corner and 432 px wide, and is as high as its content up to the map's height minus 24 px. The bar above it is the new-game bar ([top-bar.md](top-bar.md)). From top to bottom the panel holds:

- **Header,** 50 px high: a chevron that hides and shows the choices, and the message "Start the global game when ready." or "Start the regional game when ready." While the choices are hidden, the start button takes the message's place.
- **Map.** Two tabs, Global and Regional. Regional has one row, Region, with a dropdown and a square randomize button. Only maps whose map packs and elevation packs are installed are offered. An exported client carries two maps by default. With no map installed, one sentence says so.
- **Sides.** A caption, "{n} of {max} sides in play", or "{n} of {max} sides, all AI" while observing. Then the checkbox "Observe only: an AI commander plays every side", with which the match waits for the observer. Then one row for each side, from two up to the map's maximum: six on the global map, three to six on a regional map. A map with fewer sides drops the last rows.
- **A side's row** has its numbered seat flag, its name, its home, a randomize button, and, except on the human's row, a remove button and a commander button. The names are "You", "Opponent 1", "Opponent 2" and so on, or "Side 1", "Side 2" and so on while observing. Remove is disabled while two sides are left.
- **Home.** A dropdown for each row. Two rows can't share a home, so a home that another row holds is disabled and names that row. Randomize, a 30 px square button, picks a free home with a cryptographic random number, because no match exists yet. The first homes, a new row and Randomize skip Antarctica, Micronesia and Polynesia, whose hexes hold no urban cell: a side that starts there is knocked out at the end of the first turn. The dropdown still lists them, as the reference's does, and a player may choose one. The reference draws its first homes at random and so may hand one out. The port never does by default.
- **"Add another opponent",** or "Add another side" while observing, across the panel's width under the rows. It is disabled at the map's maximum.
- **Forces.** Game size, starting month, the caps and prices of the five unit types, and the button "Game Options", which opens the options of the match being set up. During a match the same options are on the Match tab of Settings ([../ux-specification.md](../ux-specification.md), Settings).
- **Footer,** with "Start game" across its width. It is enabled when every row has a home.

## Inputs and Responses

- Choosing a map reloads the rows. Choices that still fit are kept.
- Start asks `LocalMatch` to start the match with the chosen seats and a fresh seed, and shows the loading screen. See [modes-and-transitions.md](modes-and-transitions.md).
- Enter starts when Start is enabled. Escape does nothing.
- The map list is read on a worker thread, because it can hold 24 zips.

## States

Empty (no map), ready, and not ready (a row lacks a home).

## Invariants

- The client plays one human seat until networked multiplayer exists. The screen never offers a second human.
- No two sides share a home.
- The screen never starts a match for a map whose packs are missing.

## Strategic and Tactical Differences

None.

## Several Humans

The lobby for several humans, with invitations, ports, seats for other players and options, comes with the multiplayer milestone. Until then the rows are the human, then AI commanders.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [../ux-specification.md](../ux-specification.md), Front Screen and Lobby
- [../region-vs-region.md](../region-vs-region.md)

## Known Deviations

- The panel has the reference's place, 432 px width, 50 px header, MAP and SIDES sections with the Global and Regional tabs, wording and 42 px Start game. The new-game bar holds only the title: Load game and Settings are not built for this screen, and the game menu button is left out. The empty area behind the panel has no map preview. Randomize is a square button, and the remove control shows only on the last opponent, because the model removes the last side.
- The header has a chevron that folds the panel to its header, with Start game beside it while folded, as in the reference. Section padding, tab height, 30 px rows, the 18 px remove control, the 14 px check box and the 28 px Add another opponent button follow the reference's measures at 1280 by 720.
- The reference's footer reads "Commanders off", the model and the cost. The port's reads "Commanders ready", because scripted commanders play every AI seat and no model is chosen. Select Model per row, the Load game button and the map preview are not built.
- The Forces section, Game Options, the commander button with its settings and keys, the map preview with the T key, and the title screen are not built. They come with the console and panels work (G4.2).
- The numbered seat flags, and more than four sides, are the user's decisions.
- Enter starts the match. The reference has no such key, and the user has not decided on it yet. It goes on the list of differences that the G4.1 comparison gives the user.
- The lobby's invitation and chat parts of board 2 are left out.

## Open Questions

None.

## Code Entry Points

`LobbyModel` in `AgentWars.Presentation/Lobby`, `LobbyScreen` in `AgentWars.Godot/Chrome`, `LocalMatch` in `AgentWars.Host/Runner`.
