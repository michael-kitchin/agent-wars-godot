# New Game Dialog

The screen where this client sets up and starts its own match. Board 2 of the mockups shows its final layout.

## Purpose

Let the player choose a map, the sides and their homes, and start a match that the client hosts in its own process.

## Availability

The client opens on it when started without launch options for the map proof or a match. It returns after Leave, New game and a cancelled or failed load.

## Information Displayed

- **Map.** A list of the maps whose map packs and elevation packs are installed. An exported client carries two maps by default. With no map installed, one sentence says so.
- **Sides.** Two rows up to the map's maximum: six on the global map, three to six on a regional map. A map with fewer sides drops the last rows. Each row has its numbered seat flag, a Human or AI choice (the first row is the human, unless Observe only is ticked), and the home region.
- **Home.** A dropdown for each row, with a randomize button. Two rows can't share a home. Randomize picks a free home with a cryptographic random number, because no match exists yet.
- **Add and remove side** controls, within two and the map's maximum.
- **Observe only.** A checkbox. Every seat is AI, and the match waits for the observer.
- **Caption.** One sentence that says what Start will do, such as "Start the regional game when ready."
- **Start.** Enabled when every row has a home.

The Forces, game options, AI settings and keys, invitations, chat, the map preview and the title screen are not built.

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

- Game options, forces, victory, rules, AI settings and keys, the map preview with the T key, and the title screen are not built.
- The lobby's invitation and chat parts of board 2 are left out.

## Open Questions

None.

## Code Entry Points

Filled in when the code is built: `LobbyModel` in `AgentWars.Presentation/Lobby`, `LobbyScreen` in `AgentWars.Godot/Chrome`, `LocalMatch` in `AgentWars.Host/Runner`.
