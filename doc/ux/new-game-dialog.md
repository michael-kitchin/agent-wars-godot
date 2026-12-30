# New Game Dialog

The screen where this client sets up and starts its own match. Its layout is the reference's setup panel. A match with several humans is set up in the [multiplayer lobby](network-lobby.md), which uses parts of this screen.

## Purpose

Let the player choose a map, the sides and their homes, and start a match that the client hosts in its own process.

## Availability

The client opens on it when started without launch options for the map proof, a match or a recording. It returns after Leave, New game and a cancelled or failed load, and when a recording is left.

The game menu's New game… opens the same panel over a running match, which goes on underneath ([game-menu.md](game-menu.md)).

When a match ends, the panel opens over the finished match in a **result** state, in place of a dialog. A match that ends while the panel is open over it switches that panel to the result state without opening it again, and the player's choices on it are kept.

The window opens centered at three quarters of the desktop's work area, and is never smaller than 800 by 600, as in the reference.

## Information Displayed

The setup panel floats over a preview of the chosen map, 12 px in from the map's top-left corner and 432 px wide, and is as high as its content up to the map's height minus 24 px. The preview shows the terrain of the whole map as raised terrain, with the same light, ground materials, water, haze and terrain hints as a match at the same camera distance, and no urban blocks ([map-surface.md](map-surface.md), Terrain and Exploration). Each chosen home is outlined in its side's color and filled quietly with it (22 percent of the way from the terrain's color), and it shows no units, hex codes or labels. A choice of map waits 400 ms to settle, then loads on a worker; choosing another map cancels the load, so ten quick changes load once. A dark ground and the map's name show until the map is there. Changing a home or a side changes only the looks, never the terrain, and two sides can't share a home, so the reference's gray rings are not needed. Dragging and the wheel move the camera over the preview. Over a running match there is no preview. The bar above it is the new-game bar ([top-bar.md](top-bar.md)), with the button "Watch a recording…" at its right end. From top to bottom the panel holds:

- **Header,** 50 px high: a chevron that hides and shows the choices, and the message "Start the global game when ready." or "Start the regional game when ready." Over a running match the message reads "Start a new global game when ready." and a close button ends the header. While the choices are hidden, the start button takes the message's place. The choices hide and show with a 150 ms slide of the panel's height, from its top edge, with the reference's ease-out curve.
- **Grip,** 14 px, on the panel's top right corner, drawn as two diagonal lines. Dragging it moves the panel, which stays 12 px inside the map under the bar. The panel is back at its corner each time the screen opens.
- **Map.** Two tabs, Global and Regional. Regional has one row, Region, with a dropdown and a square randomize button. Only maps whose map packs and elevation packs are installed are offered. An exported client carries two maps by default. With no map installed, one sentence says so.
- **Sides.** A caption, "{n} of {max} sides in play", or "{n} of {max} sides, all AI" while observing. Then the checkbox "Observe only: an AI commander plays every side", with which the match waits for the observer. Then one row for each side, from two up to the map's maximum: six on the global map, three to six on a regional map. A map with fewer sides drops the last rows.
- **A side's row** has its numbered seat flag, its name, its home and a randomize button. Every row except the human's also has a remove button, and an AI row has a commander button under the row that opens the [commander popover](opponent-tab-commander.md). The names are "You", "Opponent 1", "Opponent 2" and so on, or "Side 1", "Side 2" and so on while observing. Remove is disabled while two sides are left. It is as large as Randomize beside it, by the button floor of [../ui-style-guide.md](../ui-style-guide.md) (Controls).
- **Home.** A dropdown for each row. Two rows can't share a home, so a home that another row holds is disabled in the list and names that row. Randomize, a 30 px square button, picks a free home. The first homes, a new row and Randomize skip Antarctica, Micronesia and Polynesia, whose hexes hold no urban cell: a side that starts there is knocked out at the end of the first turn. The dropdown still lists them, and a player may choose one.
- **"Add another opponent",** or "Add another side" while observing, across the panel's width under the rows. It is disabled at the map's maximum.
- **Forces.** The title, with the Advanced line "Advanced tech: ⚒N+ hexes" at its right, which gives the chosen map's threshold of urban hexes. Then Game size (Small, Default or Large) and Starting month with a randomize button, and the row of the five unit types, each as a gray coin with its glyph, its cap at the chosen size in bold, a dot and its price. Default doubles the caps of Small and Large triples them, and nothing else changes: the map and the opening units stay the same. The prices and the threshold are the chosen map's own, read from its rules, so a regional map shows its own, and with Step losses on, as it is by default, the prices are the higher ones of [combat-rules-v4.md](../combat-rules-v4.md). Under them, the outlined button "Game Options" opens the popover below.
- **Game Options,** a popover of at least 400 px below its button (above it when there is no room). It holds the Nickname (16 characters, "Human" when empty, kept in the settings file under `[player]`), Victory (Rule, Deathmatch or Most city hexes at turn limit; Turn limit 20, 30, 40, 50 or 100, which reads Unlimited and is disabled under Deathmatch, where the limit chosen last comes back with the second rule; AI-only battles, Default, Unbalanced, Random or None, which starts at Default, as the reference's `DEFAULT_AI_ONLY_BATTLES` does, by the owner's request of December 25, 2026; and Beat limit 20, 30, 40, 50, 100 beats or Unlimited, which reads Unlimited and is disabled under None, where the limit chosen last comes back with a mode), Rules (Origin, Tech, Terrain and Weather bonus, each Off, Default or High), Agreements (the five lists, Non-aggression, Ceasefire in place, No-entry zone, Joint action and Information sharing, each Off, Exclusive, Default or Unlimited, disabled with the reference's sentence while AI-to-AI messages are unticked) and Other (Fog of war, Sight cues, Step losses, AI-to-AI messages, which is ticked at first, and Auto-start AI, which is ticked at first and turns planning on when the match starts, if a side has a model and a key). Step losses is ticked at first and makes units take more than one hit to destroy, cost more and be repairable in their side's cities, with the tip "Leave this checked to make units take more than one hit to destroy. Units then cost more, and a damaged unit can be repaired in a city its side controls." Sight cues is ticked at first and needs Fog of war. With fog off it is unticked and disabled, with the tip "Sight cues need Fog of war. Check Fog of war to use them.", and the player's choice comes back with fog (`SightCuesFogRule`). AI-only battles and Beat limit take effect only when every side is AI, so that the player observes, because only an observer answers a battle between AI sides. A match with a human side has no AI-only battle whatever they say, and offers the human its battles against AI sides: `LobbyOptions.ToMatchSettings` turns AI-only battles on only when it is told that the player observes, and otherwise gives `LobbyOptions.WithHumans`, which is human against AI unless the `battles=off` launch option says otherwise. Its sections and rows are laid out as the Settings dialog's Match tab's: a line, the section's title and its rows, 6 px apart (`OptionFormLook` and `FormSections`). A press outside, Escape or the close button closes it. During a match the same options are on the Match tab of Settings ([../ux-specification.md](../ux-specification.md), Settings).
- **Footer,** with "Start game" across its width. It is enabled when every row has a home.
- **Result state,** over a finished match. The header's message is the heading of the result: "You placed {ordinal} of {n}." when this client played a seat, "{Winner} wins." when it only watched, or "No side won.", as plain text, and the close button is gone. The footer and the folded button read "New game". The chime plays once when the result first shows. While Playback… shows an earlier turn of the finished match, the panel is hidden without being closed, and it shows again on the last turn and when replay is left ([replay-panel.md](replay-panel.md)).
  - **The RESULT section** comes first, above MAP, with a muted line "Turn {N} · {date}" (just "Turn {N}" when there is no date), then one result line, then the standings, and a rule under it. Each {N} of the date line and the turn-limit sentence is the last turn played (`LastTurnPlayed`): the number the host stores, less one, because the last resolution moved it on, except for a match that the player ended, which was not resolved. The reference names the turn after ([combat-rules-v4.md](../combat-rules-v4.md), Reference Bugs Fixed in the Port, item 10).
  - **The result line** is the first of these that applies, in the reference's order of checks. Each name in it has its numbered flag.
    1. "{A} and {B} share first place with {n} city hexes each." under the turn limit or a mutual wipe. Three or more names read "{A}, {B}, and {C}", and one hex reads "1 city hex".
    2. "You ended the match on turn {N}."
    3. Nothing, when first place is not one side.
    4. "{Winner} holds the most city hexes." after a mutual wipe.
    5. "{Winner} holds the most city hexes at the end of turn {N}." at the turn limit.
    6. "{Winner} is the last side standing. It knocked out {Side} on turn {N}.", naming the side the winner knocked out last (the latest turn, then the lower seat), and leaving the second sentence out when it knocked out none.
  - **The standings** follow the result line, with 8 px above it and 12 px below, as the reference's `buildStandings` and `gameOverStandings` paint them. There is one row for each side, best place first, with ties in seat order and a side with no place last, and rows are 10 px apart. A row has three columns 8 px apart: the place (20 px wide, "–" when the side has none), the side's numbered flag, and a body.
    - **The title line** holds the side's name in semibold, with " (you)" on the viewer's own row, and the status at the right end in muted text: "Winner" (the sole survivor of a last-side-standing match), "Out, turn {N}", or "{N} city hexes" ("1 city hex").
    - **The commander line,** for AI sides only, is muted 12 px text that joins its parts with single spaces: the commander summary of [opponent-tab-commander.md](opponent-tab-commander.md) with what Random drew ("Random, drew Cautious"), "{N} consultations", "{m:ss} thinking" ("h:mm:ss" from an hour) and the cost "$0.00". A side that the built-in commander played reads "Built-in commander" with the same counts, which are always 0.
    - **The knockout line** is muted 12 px text, "Knocked out by {flag} {Side}", "Knocked out by you" when the credited side is the viewer, and "Knocked out by A side" when the credited side is not in the list. It shows only for a side with a credited knockout.
    - **The total line,** 12 px below the rows, reads "Model cost this match" at the left and the sum of every side's cost at the right.

## Inputs and Responses

- **On the result state,** Escape does nothing, and New game starts a match with the screen's choices. A finished match is replaced without the question that a running one asks. The game menu is under the screen, so there is no Leave: New game is the way on.
- Choosing a map reloads the rows. Choices that still fit are kept.
- **Over a match,** the screen has no bar of its own, because the match's top bar stays, and its ground is clear, so the map shows around the panel. The close button and Escape return to the match, and the choices stay for the next time. Without a match there is no close button, and Escape does nothing. The match goes on underneath: turns resolve and its views arrive. Clicks, wheel and keys on the panel do not reach the match, and neither does anything else on the screen.
- Start asks "No models set" first when an AI side has no model or no key, and the built-in commander plays those sides ([opponent-tab-commander.md](opponent-tab-commander.md)). Start over a running match asks nothing, as in the reference, because the match is saved and Load game opens it again. Start then stops the old match and frees its map before the new one loads, so two matches' maps are never held together. A match that has ended, or whose result shows, is replaced without the question. When the new start fails or is cancelled, the old match is already gone, and the loading screen's Back returns to this screen.
- During a match its options are on the Match tab of Settings, where the host seat, and the observer of a match with no human seat, changes them while it plans a turn, and everyone else sees them locked ([settings.md](settings.md)). During a match each commander card's summary button on the Commanders tab opens the same commander popover.
- Randomize uses a cryptographic random number, because no match and so no match seed exists yet.
- Start asks `LocalMatch` to start the match with the chosen seats and a fresh seed, and shows the loading screen, except on the preloaded global map below. See [modes-and-transitions.md](modes-and-transitions.md).
- **Start on the preloaded global map skips the loading screen.** When the global map's preview is already drawn, the new-game screen goes and the drawn map stays on the screen as a still picture, with no part of the interface or a tip in it, until the match's first picture is ready. It then fades out over 0.3 seconds, or goes at once under reduced motion. A 16 px spinner shows at the bottom left after 2 seconds. It takes no key, pad or mouse input and has no Cancel. A failure shows the loading screen with its sentence and Back. A start that stops on an error with no sentence shows the loading screen with Cancel. If a match is on screen and has drawn nothing after 30 seconds, or leaves before it draws, the picture goes. Every other start shows the loading screen as before: another map, a global map whose preview is still loading, the multiplayer lobby's start, Continue and Load game.
- Enter and Escape do nothing on the screen itself. A focused control still answers its own keys.
- **Start reuses the loaded map,** or the load that still runs, so a map is read once. The preview owns the loaded map and its elevation pack until Start takes them, and the start owns them after that. The preview's scene is freed first, and the terrain's images, which a scene spends, are made again from the kept surface. The preview is also freed whenever the screen hides, so two terrains are never held.
- **Back** at the left of the bar returns to the [title screen](title-screen.md), and the choices stay. **Settings** at the right opens the same dialog as the title's. **Load game…** opens the [Load panel](save-and-load.md), and its tip follows the rules of the game menu's entry. The bar is hidden while the screen lies over a match, so the question over a live match comes from the game menu.
- The map list is read on a worker thread, because it can hold 24 zips.
- "Watch a recording…" opens the system's file dialog, and then the chosen recording of the Electron game ([replay-panel.md](replay-panel.md)). A refused file gives one sentence on the loading screen, with Back. The screen's choices are kept either way.

## States

Empty (no map), ready, and not ready (a row lacks a home). The result state is a mode of any of these over a finished match. Each time the screen opens, every choice of Forces and Game Options is back at the reference's default, with Step losses on, except the game size, which lasts while the client is open, and the starting month, which is random. The nickname is the saved one. Cancelling a load and coming back from it keep the choices.

## Invariants

- This screen starts a match of this computer with one human seat and never offers a second human. Several people meet in the multiplayer lobby ([network-lobby.md](network-lobby.md)), which Host multiplayer opens.
- No two sides share a home.
- The screen never starts a match for a map whose packs are missing.

## Strategic and Tactical Differences

None.

## Several Humans

The rows here are the one human, then AI commanders. The [multiplayer lobby](network-lobby.md) has the invitation, the port, the seats for other players and the options for several humans, and it reuses this screen's forces row, Game Options panel and commander popover.

## Related Documents

- [modes-and-transitions.md](modes-and-transitions.md)
- [replay-panel.md](replay-panel.md)
- [../ux-specification.md](../ux-specification.md), Front Screen and Lobby
- [../region-vs-region.md](../region-vs-region.md)

## Known Deviations

**Step losses** is not in the reference. It is a match option that the user asked for, on by default, and with it the Forces row shows the higher prices.

### The User's Decisions

- **A finished match names the last turn played.** The reference names the turn after it, "Turn 21" for a match with a 20-turn limit. In a finished match, the result and the top bar name the last turn played, while the weather icons, the hex tooltips and the selection panel still use the date of the turn after it. This is the user's decision.
- **The preview has no T key and no sight of the panel.** In the reference T adds the grid and the tech icons, and here T shows nothing on the preview yet. The preview draws one weather icon on each strategic hex for the starting month and the weather option, from the rule that a match uses on its first turn, and redraws it when either changes. It shows them while a hex is wide enough on the screen, as the match does, and does not hide them at battle-detail zoom as the reference does. The camera does not shift to keep the map clear of the panel, as it does in a match.
- **The map behind the panel takes no pan or zoom over a match,** because the screen covers the whole window to keep its clicks off the match. The reference lets the map pan and zoom under an open panel.
- **"Built-in commander".** The reference has no built-in commander, so a side without a model reads "No model · standing orders only" there. Here a side that the scripted commander played reads "Built-in commander", by the user's choice, with its consultations, thinking time and cost at 0.
- **Game Options lines its columns up across its sections, and its lists are half width.** The popover is one form with two label and control pairs on a row, from the Nickname down. The labels start at the same two x positions, and every list shares half the width of its column's longest item, at the owner's request (December 24, 2026), so a closed list cuts "Most city hexes at turn limit" with an ellipsis and the open list shows it whole. A label's first line is level with the text of its list. The popover is 400 px at least and grows past that, up to the window's width less 64 px and fitting itself again when the window is resized, where the reference's is fixed at 400 px and its column widths differ from section to section. The four Other checks carry their own labels and stand two to a row in the form's two columns, where the reference puts four in a row (`.new-game-checks`). A long check label wraps inside its column and does not widen the popover, at the owner's request of December 25, 2026. The multiplayer lobby reuses the popover. These are the user's rules for label and control columns and for paired check boxes, [../ui-style-guide.md](../ui-style-guide.md).

- The numbered seat flags, and up to six sides.
- Enter does not start a match, as in the reference.
- **No loading screen on the preloaded global map,** by the user's decision. The reference has no map to load.
- "Watch a recording…" is new, because the reference replays only the match that is loaded. The title screen has the same button ([title-screen.md](title-screen.md)).

### Differences in the Choices

- **Homes with no city.** The first homes, a new row and Randomize never pick Antarctica, Micronesia or Polynesia. The reference draws its first homes at random and may hand one out.
- **Remove shows only on the last opponent,** because the model removes the last side.
- **The Game size and Starting month row is tighter.** Each list is as wide as its longest choice, so "September" shows in full, and the row's gaps are 3 px where the reference's are 6 px, because Godot's lists take more room beside their arrow than the reference's do.
- **A bar while the preview's map loads.** The reference has no map to load. Here the map's name on the dark ground has a 300 by 10 px bar under it after 2 seconds, because the global map can take 10 seconds ([notifications-and-feedback.md](notifications-and-feedback.md), Machine Work).
- **No options for several humans.** Knocked-out players can message and Reveal direct messages are match options that the reference does not have ([../commander-messages.md](../commander-messages.md)). The dialog does not offer them, because they concern several humans: the multiplayer lobby sets them, the console does with `--knocked-out-messages` and `--reveal-direct`, and the Match tab of Settings shows them read-only.

### Differences in the Result

- **The heading of a watched finished match has the winner's numbered flag.** The reference's heading is plain text. The port puts a numbered flag beside every seat name.
- **A flag in place of the dot.** The reference marks each standings row with an 8 px dot in the seat's color. Here the row has the seat's numbered flag, as the style guide puts one beside every seat name ([../ui-style-guide.md](../ui-style-guide.md)), and the knockout line names its side with a flag too.
- **Failed consultations count once.** The commanders' status board counts a consultation when its seat turns Ready, so a failure that cost nothing still counts. The reference counts a failure only when it cost money ([../hybrid-ai.md](../hybrid-ai.md), Known Deviations).

### After a Match Between Computers

- **A strip below the result.** The host player gets a New match button ("Everyone is still connected. New match opens the lobby again with the same seats and options."). A guest reads "Waiting for the host to open the lobby of the next match" until the host opens it or the connection ends.
- **The panel holds only the result while the strip shows,** where the reference's always has its setup below. There is no Map, Sides or Forces section and no New game button, because New game would leave the match and end it for every other player. When a guest loses the connection for good, the strip says why and what to do ([match-banners.md](match-banners.md), Connection Ends), and the whole panel comes back, so New game starts a solo match.
- **No results page of its own.** Board 06 draws one, with Watch the replay, Save recording, Rematch in the lobby and Main menu, a chart of city hexes, a note that fog is lifted, and the turn from which an AI played a person's seat. The port keeps the reference's result panel and adds the strip. The charts dialog has the chart. Playback… and the P key replay the finished match with its turns, which is the reference's way of watching the replay, and Save game… writes the match to a file that Load game… opens again ([replay-panel.md](replay-panel.md), [save-and-load.md](save-and-load.md)). A rematch and the turn from which an AI played a seat are not built.
- **A joined client's result lines** come from the host's `commanderStatus`, which gives the model, state, planning time and cost of each AI seat. No trial with a model-led side on a joined client was run yet.

## Open Questions

None.

## Code Entry Points

`LobbyModel`, `LobbyCommanders`, `CommanderPopover`, `LobbyOptions`, `LobbyOptionTexts` and `ForcesSection` in `AgentWars.Presentation/Lobby`, `LobbyForces`, `GameOptionsPopover` and `PopoverChrome` in `AgentWars.Godot/Chrome`, `MatchOpening` in `AgentWars.Host/Runner`, `LobbyScreen`, `LobbyResult` and `LobbyMapTabs` in `AgentWars.Godot/Chrome`, `MatchResults`, `StandingRows`, `StandingTexts`, `StandingCommander`, `PopoverPlacement` and `PopoverClosing` in `AgentWars.Presentation/Panels`, `StandingsList` in `AgentWars.Godot/Chrome`, `NewGameOverMatch` in `AgentWars.Godot/Play`, `RecordingPicker` in `AgentWars.Godot/Replay`, `LocalMatch` in `AgentWars.Host/Runner`, `SoloStart` and `StartCurtain` in `AgentWars.Godot/Play`, and `StartCurtainRule` in `AgentWars.Presentation/Splash`.
