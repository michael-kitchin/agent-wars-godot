# New Game Dialog

The screen where this client sets up and starts its own match. Its layout is the reference's setup panel. Board 2 of the mockups decides only the parts for several humans, which come with the multiplayer milestone.

## Purpose

Let the player choose a map, the sides and their homes, and start a match that the client hosts in its own process.

## Availability

The client opens on it when started without launch options for the map proof, a match or a recording. It returns after Leave, New game and a cancelled or failed load, and when a recording is left.

The window opens centered at three quarters of the desktop's work area, and is never smaller than 800 by 600, as in the reference.

## Information Displayed

The setup panel floats over a preview of the chosen map, 12 px in from the map's top-left corner and 432 px wide, and is as high as its content up to the map's height minus 24 px. The bar above it is the new-game bar ([top-bar.md](top-bar.md)), with the button "Watch a recording…" at its right end. From top to bottom the panel holds:

- **Header,** 50 px high: a chevron that hides and shows the choices, and the message "Start the global game when ready." or "Start the regional game when ready." While the choices are hidden, the start button takes the message's place.
- **Map.** Two tabs, Global and Regional. Regional has one row, Region, with a dropdown and a square randomize button. Only maps whose map packs and elevation packs are installed are offered. An exported client carries two maps by default. With no map installed, one sentence says so.
- **Sides.** A caption, "{n} of {max} sides in play", or "{n} of {max} sides, all AI" while observing. Then the checkbox "Observe only: an AI commander plays every side", with which the match waits for the observer. Then one row for each side, from two up to the map's maximum: six on the global map, three to six on a regional map. A map with fewer sides drops the last rows.
- **A side's row** has its numbered seat flag, its name, its home and a randomize button. Every row except the human's also has a remove button and a commander button. The names are "You", "Opponent 1", "Opponent 2" and so on, or "Side 1", "Side 2" and so on while observing. Remove is disabled while two sides are left.
- **Home.** A dropdown for each row. Two rows can't share a home, so a home that another row holds is disabled in the list and names that row. Randomize, a 30 px square button, picks a free home. The first homes, a new row and Randomize skip Antarctica, Micronesia and Polynesia, whose hexes hold no urban cell: a side that starts there is knocked out at the end of the first turn. The dropdown still lists them, and a player may choose one.
- **"Add another opponent",** or "Add another side" while observing, across the panel's width under the rows. It is disabled at the map's maximum.
- **Forces.** Game size, starting month, the caps and prices of the five unit types, and the button "Game Options", which opens the options of the match being set up. During a match the same options are on the Match tab of Settings ([../ux-specification.md](../ux-specification.md), Settings).
- **Footer,** with "Start game" across its width. It is enabled when every row has a home.

## Inputs and Responses

- Choosing a map reloads the rows. Choices that still fit are kept.
- Randomize uses a cryptographic random number, because no match and so no match seed exists yet.
- Start asks `LocalMatch` to start the match with the chosen seats and a fresh seed, and shows the loading screen. See [modes-and-transitions.md](modes-and-transitions.md).
- Enter and Escape do nothing on the screen itself. A focused control still answers its own keys.
- **Back** at the left of the bar returns to the [title screen](title-screen.md), and the choices stay. **Settings** at the right opens the same dialog as the title's. **Load game…** is shown disabled, with the tip "Load game… is not available in this version."
- The map list is read on a worker thread, because it can hold 24 zips.
- "Watch a recording…" opens the system's file dialog, and then the chosen recording of the Electron game ([replay-panel.md](replay-panel.md)). A refused file gives one sentence on the loading screen, with Back. The screen's choices are kept either way.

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
- [replay-panel.md](replay-panel.md)
- [../ux-specification.md](../ux-specification.md), Front Screen and Lobby
- [../region-vs-region.md](../region-vs-region.md)

## Known Deviations

### The User's Decisions

- The numbered seat flags, and up to six sides.
- Enter does not start a match, as in the reference.
- "Watch a recording…" is new, because the reference replays only the match that is loaded. The title screen has the same button ([title-screen.md](title-screen.md)).
- The lobby's invitation and chat parts of board 2 are left out until the multiplayer milestone.

### Differences in the Choices

- **Homes with no city.** The first homes, a new row and Randomize never pick Antarctica, Micronesia or Polynesia. The reference draws its first homes at random and may hand one out.
- **Remove shows only on the last opponent,** because the model removes the last side.

### Not Built Yet

These come with the console and panels work (G4.2): the game menu on this bar, the map preview with the T key, the commander button with its settings and keys, the Forces section and Game Options. The client draws a plain dark ground where the map preview goes, and scripted commanders play every AI seat.

- **The options for messages and agreements.** AI-to-AI messages, the five agreement allowances, Knocked-out players can message and Reveal direct messages are match options ([../commander-messages.md](../commander-messages.md)). The dialog does not show them yet, and the console sets them with `--ai-messages`, `--agreements`, `--knocked-out-messages` and `--reveal-direct`.

## Open Questions

None.

## Code Entry Points

`LobbyModel` in `AgentWars.Presentation/Lobby`, `LobbyScreen` in `AgentWars.Godot/Chrome`, `RecordingPicker` in `AgentWars.Godot/Replay`, `LocalMatch` in `AgentWars.Host/Runner`.
