# UX Specification

*Version 0.4, December 2026, with the G1.2 mockups. Every element with a document in `ux/` is built, and that document says what still differs. What has no document there is design. The screens for saving and loading, and the replay of the port's own matches, are built.*

This document says what the Godot client shows and how it behaves. It starts from the reference build's UX suite at tag `v3.10.3` (`doc/ux-specification.md` and 33 documents in `doc/ux/`), keeps the look and the behavior, drops the DOM, and adds the surfaces a match with several humans needs. The host, seat and view design it rests on is in [architecture-v1.md](architecture-v1.md) and [multiplayer-v1.md](multiplayer-v1.md).

The mockups are on a public design canvas, [Agent Wars Godot UI design](https://claude.ai/artifact/UoLC2EPnS21bir6iv816DB), with PNG copies from December 11, 2026 in [.spec/mockups](../.spec/mockups/). This document cites them as boards 1 to 13:

| Board | Shows |
|---|---|
| [1](../.spec/mockups/01-title-and-join.png) | Title and join |
| [2](../.spec/mockups/02-host-lobby.png) | Host lobby |
| [3](../.spec/mockups/03-strategic-turn.png) | A strategic turn with three humans and one AI |
| [4](../.spec/mockups/04-live-battle.png) | A live human-against-human battle |
| [5](../.spec/mockups/05-players-tab.png) | The Players tab with a dropped player |
| [6](../.spec/mockups/06-match-results.png) | Match results |
| [7](../.spec/mockups/07-turn-states-banners-dialogs.png) | Turn states, banners and dialogs |
| [8](../.spec/mockups/08-build-tab.png) | The Build tab |
| [9](../.spec/mockups/09-forces-tab.png) | The Forces tab |
| [10](../.spec/mockups/10-commanders-tab.png) | The Commanders tab, with a commander message toast and a hex tooltip |
| [11](../.spec/mockups/11-charts.png) | The charts dialog in this seat's view |
| [12](../.spec/mockups/12-replay-reports.png) | Replay, with the Reports tab |
| [13](../.spec/mockups/13-game-menu-settings.png) | The game menu, with Save and Settings |

The boards use the reference's sample values (dates like "October, Year 2", game size Default, victory Deathmatch). A board decides only what the reference does not have, and this document wins over a board. The full order is in The Interface Matches the Reference, below.

---

## Status and Authority

### The Interface Matches the Reference

The port reproduces the look, feel, visual language and features of the reference's interface. Everything that the reference has looks and works the same here: layout, position, icons, colors, type, wording and behavior. It is adapted only for the 3D map and for Godot. The user decided this on December 13, 2026.

When sources disagree about a screen, the first of these that covers the point decides:

1. **The user's own decisions,** such as the tilted 3D map with its relief and terrain hints, the hovering unit pieces, the camera, the terrain colors and dark hex edges, the numbered flag and the colors of six seats, and one human seat for each client. They are under Decisions below and in the element documents.
2. **The reference at tag `v3.10.3`.** Its code wins over its documents, and both win over older pictures of it.
3. **The mockups,** only for what the reference does not have: the title screen, the surfaces for several humans, and the Build and Forces tabs. When a board also shows an element that the reference has, that element's layout comes from the reference. Ready, for example, sits at the foot of the console.

A new element takes its look from the reference's visual language, as [ui-style-guide.md](ui-style-guide.md) describes it.

**Every difference has a reason on record.** An element document lists each difference from the reference under Known Deviations, with its reason: a decision of the user, the 3D map or Godot, several humans, or a part that is not built yet, with its milestone. When none of those fits, ask the user instead of choosing.

**Readability on the 3D map is a reason.** When a detail of the reference does not read or play well on the tilted, lit map, an agent may adapt its contrast, color after lighting, size, thickness, outline, height or placement without asking, staying as close to the reference as it can. The user allowed this on December 13, 2026. It does not cover flat panels, features, wording or rules, nor a choice that the user has already made.

**A difference with no reason is an error.** A document here that differs from the reference without such a reason is wrong, and so is code that follows it. Correct both.

These documents describe the target. Where the client does not match it yet, Known Deviations says so.

### Element Documents

Each element that is built has a document in `ux/`, linked in the Screen Inventory tables below. An element with no document there yet follows the reference's document at tag `v3.10.3`, as changed by those tables. Its port document is written just before its screen is built, in G4 or G5 of the [development plan](devleopment-plan-godot-v2.md).

Each port element document uses the reference's fixed heading set: Purpose, Availability, Information Displayed, Inputs and Responses, States, Invariants, Strategic and Tactical Differences, Related Documents, Known Deviations, Open Questions, Code Entry Points. It adds one heading, **Several Humans**, after Strategic and Tactical Differences.

What changes in every element:

- **Godot, not the DOM.** Leaflet panes, CSS, z-indexes and renderer file paths go. Panels are Control nodes on CanvasLayers, popups are one shared popup layer, and the map is its own viewport. Code Entry Points name scenes and C# types once they exist.
- **"The human" becomes "this seat."** The reference names one human seat in 103 source files and in nearly every UX document. Here every "the player", "you" and "the human seat" means the seat this client plays. Text about "the human seat" as one fixed seat is restated per element below.
- **A numbered flag goes with every name.** Every seat, human or AI, has a flag in its color with its seat number, from 1 up to 6. The flag appears wherever the seat's name does, including the top bar, the battle header, lists and filters, hex tooltips, unit names in stacks, and result sentences. Where only plain text is possible, such as a log line, the number follows the name: "Human (2)". The reference numbers only its AI opponents and leaves the flag out of many of these places.
- **Views come from the host.** The client draws only the view the host sent for its seat. Fog is enforced on the host, not by the screen.

---

## Interaction Model

One interaction mode at a time. A mode owns the keyboard and pointer until it ends, nothing stacks on top of it except the charts and replay overlays, and Escape always gets the player back toward the base map mode. This is the 2.45 lesson from the reference's development plan.

### Modes

| Mode | What the player can do | Enters from | Leaves to |
|---|---|---|---|
| Front screen | Start a match, host, join, load | App start, Leave | Lobby, Join |
| Lobby (host) | Set map, sides, seats, options, connection; start | Front screen, Load, New match | Strategic planning |
| Join | Enter an address, claim a seat, wait for start | Front screen | Strategic planning, Front screen |
| Strategic planning | Select, give orders, build, hire, message, mark Ready | Lobby, Join, Playback, Battle | Waiting, Battle offer, Battle |
| Waiting (Ready marked) | Look around, chat, take Ready back | Strategic planning | Strategic planning, Resolving |
| Resolving | Look around; nothing else | Waiting | Battle offer, Playback |
| Battle offer | Fight or let dice decide (the reference's Fight and Ignore) | Resolving | Playback, and then Battle after Fight |
| Battle (playing) | Tactical planning and beats, Exit Battle | Playback after a battle offer, entry marker | Strategic planning, Annihilation |
| Battle (watching) | Look at another player's battle; no orders | Watch on the battle banner | The mode it came from |
| Annihilation | Read the result, Exit Battle | Battle | Strategic planning |
| Playback | Watch this seat's resolution | Resolving, Battle offer | Strategic planning, Battle, Knocked out, Match over |
| Knocked out | Read who knocked this seat out; watch the rest, or leave | Playback | Observe, Front screen |
| Observe | Watch with no orders. Shows every side or one side's view, except while another human is still playing (see Knocked Out below) | Knocked out, an AI-only match | Match over |
| Match over | Standings; charts and replay for every side | Playback, Observe | Front screen, Lobby (host) |

Charts and replay are overlays over planning, waiting, playback, observe and match over, as in the reference. The game menu, build popup, stack callout and tooltips are transient popups inside a mode, not modes.

A recording of the Electron game is not an overlay. It is a screen of its own ([ux/replay-panel.md](ux/replay-panel.md)).

### Escape

Escape closes one thing per press, in this order: the charts overlay, then a popup (game menu, build popup, stack callout, commander popover), then replay, then a watched battle (back to the player's own map). In the Battle offer it means "let dice decide". It never closes the lobby, the knocked-out dialog, the annihilation result or the match-over screen, which need an explicit choice. The reference's precedence rules (`modes-and-transitions.md`, `input-map.md`) still apply inside a mode.

In a recording of the Electron game, Escape leaves the recording when no popup, dialog or step field takes it first.

### Waiting Is Never Silent

Every wait names what it's waiting on: the seat chips in the top bar, the Ready button's count, and a banner for any wait longer than a turn's normal resolve. The reference waits only on AI consultations, labeled "AI: {mm:ss} (x{n})". With several humans it also waits on people.

### Audio

Two sounds, and no others for now. A single chime plays when this seat's Ready button becomes enabled, so a player who looked away knows it's their move. A double chime plays when the match is over.

Both are built by `tools/chimes/build.py` and play at the Volume of Settings, each with its own switch. `ReadyChime` decides when: the single chime plays only when Ready goes from not usable to usable for this seat, and stays quiet for the first view after connecting, for an observer, while a playback runs (it plays when the playback ends), when the player takes Ready back, and in a replay. The double chime plays once, also for an observer, when the match's result is first shown.

---

## Screen Inventory

Each row is a reference element document. "Godot" says what changes in the port's terms. "Several humans" says what the multiplayer design changes, or "None".

### Map

| Element (reference doc) | Godot | Several humans |
|---|---|---|
| Map surface ([map-surface.md](ux/map-surface.md)) | Own viewport; basemap, hex layers and units drawn from the per-seat view. Tilted 3D camera over exaggerated relief, with terrain hints and hovering unit pieces (see Map Look and Camera below). Territory is drawn as borders | Camera framing and the selected hex use this seat's color and units. Last-known enemy markers come from this seat's view |
| Map overlays ([map-overlays.md](ux/map-overlays.md)) | Drawn in the map viewport; the 180° deviation is fixed rather than carried over | Other humans' queued orders are never drawn. Sight-cue lines only while observing |
| Hex tooltips ([hex-tooltips.md](ux/hex-tooltips.md)) | Shared tooltip layer | Control line names seats by name; "Unknown" for a hex out of sight that is in no home region, as in the reference; an explored hex out of sight shows its last known fortifications |
| Stack callout ([stack-callout.md](ux/stack-callout.md)) | Popup layer | Toggles only on this seat's units. Rows read "{side} · {unit}" with 3+ seats, as in the reference |
| Build popup ([build-popup.md](ux/build-popup.md)) | Popup layer | This seat's production hexes only |
| Multi-hex build popup ([multi-hex-build-popup.md](ux/multi-hex-build-popup.md)) | Popup layer | None |
| Tactical entry markers ([tactical-entry-markers.md](ux/tactical-entry-markers.md)) | Map viewport | Shown only on hexes holding this seat and exactly one other owner. Whether a human-against-human hex gets one follows the battle option. Built |
| Minimap ([minimap.md](ux/minimap.md)) | Top-left of the map, as in the reference. A top-down render of the same relief, while the main map is tilted; it outlines the camera's footprint | None |
| Terrain legend ([terrain-legend.md](ux/terrain-legend.md)) | Popup beside the minimap | None |

### Chrome

| Element (reference doc) | Godot | Several humans |
|---|---|---|
| Top bar ([top-bar.md](ux/top-bar.md)) | Fixed top panel; three forms kept (match, battle header, new-game) | Every seat gets a chip with a status. Planning, Ready and Knocked out look as in the reference. Away on standing orders, Stand-in playing and Vacant are new, each a mark with a tip. This seat's chip is first and marked "You". A turn-timer pill appears when the match has one |
| Game menu ([game-menu.md](ux/game-menu.md)) | The reference's menu, opened from the menu button. Board 13 decides only what is new: Leave match, End match for everyone, and the player's own settings. Settings has three tabs, Match, Settings and About (see Settings below) | Save is host-only, and built. Load is the host player's too, and ends the match for everyone. A guest's Leave match keeps the seat for a rejoin, and the host player's ends the match for everyone. New match is on the result screen. Offer tactical battles becomes a per-seat preference within the host's battle option |
| Console ([console.md](ux/console.md)) | Docked right panel with the 56 px rail | New **Players** tab (below). Build and Forces are built to the design below, not placeholders |
| Console command bar ([console-command-bar.md](ux/console-command-bar.md)) | Ready in the console footer | Ready shows "{ready} of {humans} ready" and becomes Un-ready after it's pressed, until the turn resolves. While the turn resolves and plays back it reads "Ready" and is disabled, as in the reference |
| Orders tab ([orders-tab.md](ux/orders-tab.md)) | Console tab | None (always this seat's orders) |
| Build tab ([build-tab.md](ux/build-tab.md)) | Console tab (board 8) | Only this seat's hexes; the host checks every edit |
| Forces tab ([forces-tab.md](ux/forces-tab.md)) | Console tab (board 9) | Only this seat's units |
| Reports tab ([reports-tab.md](ux/reports-tab.md)) | Console tab (board 12) | Filter lists every seat. Messages between humans are only in the chat panel |
| Commanders tab ([opponent-tab-commander.md](ux/opponent-tab-commander.md), [opponent-tab-tool-groups.md](ux/opponent-tab-tool-groups.md)) | Console tab (board 10, with a commander message toast and a hex tooltip) | In a match between computers a guest sees each AI seat's status, model and cost, read-only, and never a key. The host player sets commanders and the stand-in in the lobby and has the solo controls and the activity log here during the match |
| AI activity log ([ai-activity-log.md](ux/ai-activity-log.md)) | Bottom of the Commanders tab | Solo matches and observed ones only. In a match between computers people see the cards, not the log |
| Selection panel ([selection-panel.md](ux/selection-panel.md)) | Bottom-left panel | None |
| Chat panel ([chat-panel.md](ux/chat-panel.md)) | Bottom-right panel | Tabs replace the recipient list: a Public tab first, then one direct-message tab per other seat, human or AI, each with an unread count. Staged lines read "sent when the turn resolves", because a draft is delivered then and not when its writer marks Ready |
| Notifications ([notifications-and-feedback.md](ux/notifications-and-feedback.md)) | Toast layer | New **banner** channel for connection and waiting events (below). "Your Losses" means this seat's |
| Control tooltips ([control-tooltips.md](ux/control-tooltips.md)) | Shared tooltip layer; one tip, 1 s delay | Host-only controls tip their reason when disabled ("Only the host changes match options") |

### Dialogs and Overlays

| Element (reference doc) | Godot | Several humans |
|---|---|---|
| New game dialog ([new-game-dialog.md](ux/new-game-dialog.md)) | The reference's setup panel over the map preview. The multiplayer lobby reuses its parts | None. It sets up solo and observed matches only |
| Join screen ([join-screen.md](ux/join-screen.md)) | Its own screen after Join multiplayer: name, address, password, the connection warning and the recent games. The new-game screen's panel look decides, because the reference has no such screen | The whole screen. The password comes from the field or the environment, and never from the command line |
| Match banners ([match-banners.md](ux/match-banners.md)) | The strip at the top of the map and the clock pill | The whole element. The battle banner has Watch for a seat that sees the hex |
| Players tab ([players-tab.md](ux/players-tab.md)) | The console tab of a match between computers | The whole tab, with the user's decisions: costs show to everyone and the button is Remove player |
| Multiplayer lobby ([network-lobby.md](ux/network-lobby.md)) | Its own screen over the preview of the host's map: the seat table, the options, the invitation and the chat, and Start for the player in control | The whole screen. A guest reads the options, and the host player edits them |
| Save and load ([ux/save-and-load.md](ux/save-and-load.md)) | Native file dialogs | Save game… is built. Load in the lobby opens each human seat vacant, and the host maps old seats to people or AI ([network-lobby.md](ux/network-lobby.md)). Load game… in solo play is built, with a panel of the newest saved matches and Browse…, and loading a `.agentwars` file always loads a copy |
| Charts dialog ([charts-dialog.md](ux/charts-dialog.md)) | Modal overlay, 90% of the window (board 11) | Shows all the AI sides' numbers and relations during the match, and another human's units, production and credits only once it ends |
| Replay panel ([replay-panel.md](ux/replay-panel.md)) | Takes the selection panel's place (board 12). Built first for Electron recordings, with a Close recording button. The port's own matches use the same controls, with no Close button, from P and the game menu's Playback… | Each seat replays its own view until the match ends, then every view |
| Resolution playback ([resolution-playback.md](ux/resolution-playback.md)) | Map viewport animation | Each client plays its own seat's view; nobody waits for anyone else's animation |
| Tactical battles list ([tactical-battles-list.md](ux/tactical-battles-list.md)) | Becomes the **Battle offer** dialog | One human on each client, asked one at a time, with the offer clock. The humans who wait read it in a banner |
| Tactical battle controls ([tactical-battle-controls.md](ux/tactical-battle-controls.md)) | Battle header's Exit Battle and a result window | Built for observers and for a player who fights. Watchers who are seats get a "Watching" tag and "World map (view only)" instead of Exit Battle |

### Cross-Cutting

Five documents cover rules that every screen shares: [modes-and-transitions.md](ux/modes-and-transitions.md), [selection-model.md](ux/selection-model.md), [input-map.md](ux/input-map.md), [order-lifecycle.md](ux/order-lifecycle.md) and [notifications-and-feedback.md](ux/notifications-and-feedback.md). The colors and the chrome rules are in [ui-style-guide.md](ui-style-guide.md). The Interaction Model above lists every mode, and the modes document says which of them the client has built. The selection model, input map and order lifecycle carry over except that "human units" means this seat's units, and Q, E and Home are added.

### Map Look

The map has three layers, from the ground up. Boards 3 and 4 show them on the strategic map and in a battle. How they're built is in [architecture-v1.md](architecture-v1.md), Map Rendering.

**Relief.** The ground is raised from real elevation and exaggerated, so mountains and valleys read at a glance. The amount differs by scale: strong on the global map, less on regional maps, and slight in battles. Hex borders and territory borders lie on the raised ground.

**Colors and edges.** Terrain colors are bold enough to tell apart at the widest zoom, and water is a deep blue. Hex edges are thin lines with no jagged steps at any zoom: near-black on explored hexes, and a dark gray on unexplored ones (light gray in Night). Each terrain class has a ground material, a pattern around its palette color, and the classes stay easy to tell apart. A seat's map color shows on the screen as it is on its borders, home dashes and pieces, whatever the lighting.

**Explored and unexplored.** An explored hex has its full terrain color, whether or not this seat sees it now. An unexplored hex has a neutral gray land with fine dots, so that it cannot be read as snow, and a dark blue sea, and nothing that tells its terrain. There is no gray fog. Fog decides which units show, and last-seen pieces fade by age. The exact rule is in [ux/map-surface.md](ux/map-surface.md), Terrain and Exploration.

**Territory.** Thick borders in the controlling seat's map color follow the raised ground, with a dashed inner line around home hexes, as in the reference. Hexes are not tinted, so the terrain keeps its own colors. The exact rule is in [ux/map-surface.md](ux/map-surface.md), Territory.

**Names and lines.** Place and city names, coastlines, national and state borders, roads and railways are drawn as in the reference, and [ux/map-surface.md](ux/map-surface.md) lists what still differs.

**Relief exaggeration.** The Settings tab of the Settings dialog offers three values. It's each player's own display setting, not a match option. It applies at once to the strategic map and to battles, and it changes nothing about the rules or what a seat can see. Tokens hover above the ground at every setting.

| Setting | What it shows |
|---|---|
| Off | True heights with no exaggeration, which look almost flat |
| Default | About what boards 3 and 4 show |
| High | Twice the Default |

**Haze.** A faint haze, `#B9C8D6` at 3 to 10 percent (5 to 16 in the Classic palette), grows toward the far edge of the view on the ground, the sea, the lines and the hints, and never on unit pieces, names, marks or seat colors (see [ux/map-surface.md](ux/map-surface.md), Terrain and Exploration). It is not the fog of war, which keeps the reference's look.

**Weather.** The map draws each hex's weather on every hex, explored or not: rain darkens the ground and gives it a pale sheen, snow settles on flat and gentle ground, and heat gives it a warm cast. Pieces, panels and terrain models take the rain and snow too. Clouds hang over rain and snow, and at the closest views rain and snow fall and hot ground shimmers. Symbols, names, seat colors and the selection stay unchanged. The reference shows weather only as icons, so this is the owner's addition (see [ux/map-surface.md](ux/map-surface.md), Weather).

**Terrain hints.** Small 3D details suggest each hex's terrain. They sit on the relief, so a forested mountain is a mountain with trees on it. They're suggestive, never obscuring: sparse, low, muted, and drawn under everything the player acts on. Trees, dunes, rocks, grass tufts, ice floes and reeds are built, and blocks on a match's urban cells with heaps of rubble on its lost ones. Every kind, rubble included, stands in three levels, low at a region's edge and taller and denser toward its middle, and forests draw conical evergreens outside the tropics and round-crowned deciduous trees between them (see [ux/map-surface.md](ux/map-surface.md), Terrain and Exploration).

| Terrain | Hint |
|---|---|
| Forest | Scattered trees, evergreen outside the tropics and deciduous between them |
| Desert | Dunes and rocks |
| Plains | Sparse grass tufts |
| Arctic | Ice |
| Urban | Small blocks |
| Wetlands | Sparse reeds |
| Coast | None |
| Mountain | None: the relief shows it |

**Tokens and stacks.** Each hex with units shows one game piece in its owner's color, with a layer for each unit, the top unit's symbol flat on its top face and the count on a small tab (the owner's decision of December 26, 2026, which replaces the coins of the earlier visual passes). The piece is level, turns with the camera and hovers on a stalk above its hex, with a soft shadow on the ground below, so it can't be taken for one on the hex behind it and it keeps a sense of height. A selected piece has gold rings on it and on the ground under it. The details are in [ux/map-surface.md](ux/map-surface.md), Units.

Nothing on the map relies on relief or hints alone. The terrain legend and the hex tooltip still name the terrain.

### Camera

The strategic map uses a tilted 3D camera. The mouse wheel zooms, drag pans as in the reference, Q and E rotate the camera, and Home returns to the view that the match opened with. The wheel, Home, the box zoom and an observer's fit glide, and a drag does not (the user's decision of December 15, 2026). The minimap stays top-down and outlines the camera's footprint. Tactical battles use the same tilted camera.

The global map scrolls east and west without end. Its zoom stops before the ends of the world come into view, so the whole world is never on screen at once. It does end visibly at the north and south. A regional map can be seen whole.

Turning the camera keeps the zoom, except at the global map's widest views, where it brings the camera in (since December 28, 2026, so that an observer's frame reaches around more of the world). The zoom limits follow the window's shape, and so does the view that Home returns to. The camera's tilt is 55 degrees up close, and no setting changes it (the user's decision of December 14, 2026). At the far views it rises to look straight down (the user's decision of December 28, 2026).

The user accepted this camera on December 12, 2026, in the map proof ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md), Step 2).

### Settings

The top bar's Settings button opens one dialog, centered over a dimmed map, with three tabs:

- **Match** holds the options of the match in play. They are the reference's Game Options, with the same controls, wording and limits on what can change and when (`new-game-dialog.md`, During a Match). In a match with several humans only the host changes them, and the others can read them. The dialog opens on this tab in a match, because the button leads there in the reference.
- **The Settings tab** holds the player's own settings: relief exaggeration, the camera's rotation and its speed, the two chimes and their volume, and the window. They are kept on this computer, never change the match, and apply to every match.
- **About** shows the version, Godot's version and a button that opens the folder of the log, with a sentence on what to send when reporting a problem ([ux/settings.md](ux/settings.md)). The Electron game has no such tab.

With no match or replay in play, the Match tab is hidden, and only the Settings and About tabs show. The options of a match that is being set up are behind the Game Options button of the new-game panel.

The key and model of an AI commander are in that commander's own settings, as in the reference, and not in this dialog. Board 13 shows four tabs: General, Keys, "AI and keys" and About. The rows of General are on the Settings tab, About is kept, and the two key tabs are left out. This section wins over the board.

**Built so far:** the dialog with its three tabs, and on the Settings tab the rows of board 13 except tilt and hex codes: Rotation, Rotation speed, the two chimes and Volume, Window, Relief exaggeration and Map palette, with the port's own Reduce motion row and a MAP EFFECTS box for each visual effect of the map ([ux/settings.md](ux/settings.md)). Each control saves when it changes and applies at once. The Match tab shows the options of the match in play: Game size, Starting month, the victory rule and turn limit, the four bonuses, the five agreement allowances, Fog of war, Sight cues and AI-to-AI messages, and Knocked-out players can message, Reveal direct messages and Auto-start AI read-only. The host seat, and the observer of a match with no human seat, changes the rule, the limit, the bonuses, the allowances, Sight cues, AI-to-AI messages, AI-only battles, Beat limit and, in a match between computers, Battles offered and Beat limit between players while it plans a turn, with Cancel and Apply, and everyone else sees every row locked, with Close and a note that says why. The About tab shows the version, Godot's version, the map data credits and Open log folder. The dialog opens on Match in a match, and on the Settings tab without one.

### Build Tab

**Built:** see [build-tab.md](ux/build-tab.md).

A side-wide list of every build queue (board 8). The reference has only per-hex build popups and a placeholder tab.

- A summary: production, credits, upkeep, reserved credits, and fielded units against their caps.
- Filters: all, building, paused, idle, and hire.
- One row per build hex: its queue, progress, Keep building, and the pause reason when it's paused.
- Clicking a row moves the camera to that hex and opens its build popup.
- Shift-click selects several rows, and the footer's Select All selects every build hex row the filter lists. Edit Selected opens the reference's multi-hex build popup for them, or the build popup for one. Each enabled footer button ends with its count of hexes.

### Forces Tab

**Built:** see [forces-tab.md](ux/forces-tab.md).

The order of battle (board 9). Also a placeholder in the reference.

- Grouped by unit type, with counts against caps.
- Filters: idle, moving, embarked, and mercenary. Search and sort.
- One row per unit, with its hex and status.
- A Next idle unit button, also on the N key.

Both tabs show only this seat's hexes and units.

---

## New Surfaces for Several Humans

### Front Screen

The title screen ([title-screen.md](ux/title-screen.md), board 1) replaces the reference's startup setup panel. It offers New game (solo, against AI commanders), Host multiplayer, Join multiplayer, Watch a recording, Settings and Quit. Continue (the newest unfinished saved match) and Load game open saved matches ([ux/save-and-load.md](ux/save-and-load.md)). The list of recent games, with Rejoin or Join, is on the [join screen](ux/join-screen.md), which also says that the host's machine runs the game and every AI seat, so joining needs no OpenRouter key.

Solo New game and Observe reuse the lobby screen without the invite panel. Observe means every seat is AI.

### Lobby (Host)

The reference's setup panel, grown into a lobby (board 2). [network-lobby.md](ux/network-lobby.md) has every control as built.

- Map and options: Global or Regional, Forces (game size, starting month, unit caps and costs) and Game options, as in the reference. AI-to-AI messages and the five agreement allowances are the reference's. Eight new match options sit with them: Turn timer, Battles offered (with several humans), Beat limit between players, Player drops, Pause on disconnect (Any match or All-human matches only), Knocked-out players see, right next to it Knocked-out players can message, and Reveal direct messages after the match. Board 2 was drawn before most of them.
- Battles offered: starts at every battle when all seats are human, and at human against AI only otherwise, until the host picks a value.
- Seats: up to the chosen map's maximum, which is six on the global map and three to six on a regional map. Changing the map opens every seat, and the lobby asks first if another player is in one. A map that takes fewer sides than the lobby has is refused with a sentence. Each seat is Human (open to join), AI, or closed, with its player, home region, commander and status. On each seat the host can swap Human and AI, release the seat of a player who is away, or remove a player. A dropped player's seat is kept by itself. Two seats can't share a home.
- AI commanders: one note says AI seats run on the host's OpenRouter key and machine, other players never need a key, and the costs show in the Commanders tab (labeled Command on the rail) and the Players tab. Every client that holds a seat or watches is told which model leads each AI seat, its state and what it cost, at most twice a second, and never a key, a prompt or the activity log. A client's Players tab lists each human seat with its name, whether the player is connected, away or the seat is open, whether a stand-in plays it, and the round trip, and tells the client whether it may use the host's controls.
- Stand-in commander: an optional commander that can take over a dropped player's seat, with the same fields as an AI seat's commander. It is empty by default, and only the host sees its set-up. Every client is told that a stand-in plays a seat, but never what it was told to do.
- No AI seats: every seat may be Human. The lobby then asks for no key, hides the AI note, and lets the host start without one.
- Invite: the lobby starts closed. Open to players asks for a port and an optional match password, and then the host's address shows with Copy. A note says what the encryption does and does not do (the host's certificate is made for each run and nobody vouches for it) and that the password shouldn't be one used elsewhere. The first release joins by address only, with no join code. Steam invites come with the free Steam build, after the first release ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)).
- Lobby chat for everyone connected. It doesn't carry over into the match.
- Start game: enabled when every seat is filled or closed and every human has picked a home. On a dedicated host the player in control may also start with empty seats, after a question. The line beside it says what it's waiting for ("Waiting for Halyard to pick a home region").

### Join

From the title screen (board 1): a name, the host's address, and the match password if there is one. The player lands in the lobby, takes an open human seat, and picks a home region there. Only the host changes match options. A player who drops can rejoin the same seat, from Recent games on the join screen.

### Players Tab

A new console tab (board 5, with a dropped player). One row per seat: name, kind, connection and ping for humans, model and consultation progress for AIs, and status.

The host seat also gets Wait for this player (Stop waiting once it is set), Copy join address, Release seat, which lets anyone take a dropped player's seat, Remove player, Give to AI on a seat of a loaded match that is still waiting to be taken, and Save match, which is disabled because the host saves every turn by itself. On a dedicated host, the first connected human seat gets these instead.

A dropped player's seat plays its standing orders with no pause, by default. Under the "Pause and ask the host" match option, the host instead chooses to wait for them, run standing orders, or hand the seat to the stand-in commander until they rejoin (board 5). While the stand-in plays, the row and its messages say so. With no stand-in set up, that last choice is disabled, and its tip says "No stand-in commander is set up".

### Banners

A non-blocking strip at the top of the map, for events that concern the whole match (board 7):

- A player lost connection; their side plays its standing orders.
- Waiting for a player to rejoin, with Stop waiting for the host.
- The match was paused while nobody was connected, shown to the first player who rejoins.
- This client lost the host and is reconnecting, with Leave match.
- The turn timer is almost out.
- Another player is fighting a battle, with Watch.

Banners stay until their condition ends. They don't take focus and don't go to the Reports tab, except the disconnect notice.

As built ([ux/match-banners.md](ux/match-banners.md)): the strip sits beside the minimap, a connection that ends for good has its own words and a Leave match button for each of eight causes, a question that waits for this player's answer has an Answer… button, and the turn clock has a pill in the top bar as well as the banner of its last 15 seconds. The battle banner names the sides and the continent, and has Watch only for a seat that sees the battle's hex.

### Watching a Battle

Battles are offered after resolution, one at a time, as the match's battle option allows. While one is fought, everyone else waits (board 4 shows a live human-against-human battle). Only seated players watch: spectators who aren't seated are out of scope ([multiplayer-v1.md](multiplayer-v1.md)). The watcher's top bar becomes the battle header with a Watching tag. A note says that they see only what their own seat can see, that they can't give orders, and roughly how many beats remain.

### Knocked Out

A dialog tells the player who knocked them out and offers Watch the rest or Leave. The reference's second button is "End game". The user chose Leave. What they can watch depends on who is left:

- **No other human is still playing:** they observe every side, or one side's view, as in the reference.
- **Another human is still playing:** the Knocked-out players see match option decides. "Own view", the default, shows only what their own seat could know, with no view picker. "Every side" lets them observe everything at once.

Whether they can still write is a separate match option, Knocked-out players can message, which also applies only while another human is still playing. Off, the default, makes the chat panel read-only, as it is for an observer in the reference. On keeps the Public and direct-message tabs working as before, and staged lines go out when the turn resolves, because a knocked-out player has no Ready.

### Match Over

The reference's results screen, for every seat: its setup panel with a Result section, its heading, its result line, and the standings of every side with the model cost of the match ([new-game-dialog.md](ux/new-game-dialog.md), Result state). Board 6 decides only what is new for several humans. It shows the winner, how and when, and a table of side, who played it, result, cities, forces and the turn each side went out. Charts and Replay now show every side, with fog lifted. Public messages and every message to or from an AI are revealed; direct messages between humans stay private unless the match option to reveal them is on. The host also gets New match, which reopens the lobby with the same people.

---

## Decisions

Decided on December 11, 2026, unless an entry gives another date, and recorded in [multiplayer-v1.md](multiplayer-v1.md) and the [development plan](devleopment-plan-godot-v2.md):

- **Map palette.** Added December 22, 2026: from side-by-side pictures of whole palettes the user chose Fewer, the palette with fewer color families, as the default, and kept the others (Classic, Calm and Standard) as a Map palette setting on the Settings tab that applies at the next match (see [ux/map-surface.md](ux/map-surface.md), Known Deviations). Added December 23, 2026: the reference's other map themes, Topographic, Nautical and Night, joined the list as palettes, and a pick, like the relief and the other visual settings, applies at once, during a match included.
- **Map presentation.** A tilted 3D camera (see Camera above). The minimap stays top-down. The map proof built in G2.4 uses the Miller projection, which the user chose on December 12, 2026, and met its frame time target.
- **Map look.** Exaggerated relief from the elevation data behind the hillshade, subtle 3D terrain hints on top of it, and unit pieces that hover above both (see Map Look above). Changed December 26, 2026: each hex shows one level game piece with a layer for each unit, in place of the coins that faced the camera.
- **Flat unit symbols.** Changed December 26, 2026: the unit symbols are the owner's own set, printed flat on the pieces. The raised symbols and rounded rim of December 15, 2026 went with the coins.
- **Unit symbols.** Added December 13, 2026: human seats' symbols are unmirrored, and those of AI seats and Neutral are mirrored.
- **Exploration and water.** Added December 13, 2026: only explored hexes have terrain colors, there is no gray fog, and the sea is darker than the reference's.
- **New-game screen.** Added December 13, 2026: no key starts a match.
- **Relief exaggeration setting.** Three values in Settings, on the Settings tab: Off, Default and High. Default is about what the boards show, and High is twice that.
- **Wetland and coastal hints.** Sparse reeds for wetlands, and nothing for coast.
- **Terrain levels and trees.** Added December 26, 2026: terrain models and urban blocks stand in three levels that grow with the neighbors of their kind, and forests between the tropics draw deciduous trees where the rest keep the conical evergreens (see [ux/map-surface.md](ux/map-surface.md), Terrain and Exploration and Known Deviations).
- **Cities at a distance.** Added January 1, 2027: as the view pulls back on the strategic map, neighboring blocks and heaps of rubble are drawn as larger ones, so that a distant city reads as buildings; battles never merge them (see [ux/map-surface.md](ux/map-surface.md), Terrain and Exploration and Known Deviations).
- **Weather on the map.** Added December 27, 2026: the map draws each hex's weather on the ground, the models and in clouds, falling rain and snow and a heat shimmer, with no reflections; the weather icons show on every hex; and unexplored land turned gray with fine dots so that it cannot be read as snow (see [ux/map-surface.md](ux/map-surface.md), Weather and Known Deviations).
- **Charts, the relationship graph and replay.** During the match every human gets all the AI sides' numbers and relations (agreements, stances and postures), and another human's units, production and credits only once the match ends, then everything (changed December 14, 2026). Replay of a live match keeps its first rule.
- **Tactical battles with several humans.** A match option, with human against AI only as the default, or every battle when all seats are human (added December 12, 2026). Battles are offered one at a time and everyone else waits. A seated player who watches a battle sees only what their own seat can see.
- **Turn timer.** When it runs out, unready human seats commit what they have. It never cuts off an AI consultation, which keeps its own deadline.
- **A dropped player.** By default their seat plays its standing orders, with no pause. The "Pause and ask the host" match option pauses instead, and the host chooses: wait, standing orders, or hand the seat to the optional stand-in commander (added December 12, 2026) until the player rejoins and takes it back.
- **Joining.** Added December 12, 2026: an optional match password, and a rejoin token that holds a dropped player's seat for them.
- **Six sides.** Added December 12, 2026: the global map and two regional maps allow six, so seats 5 and 6 need a color each that stays distinct from the other four and from Neutral. The colors are in [ui-style-guide.md](ui-style-guide.md) (seat 5 purple, seat 6 gold), and the top bar, charts and lobby must fit six.
- **Duplicate names.** Added December 12, 2026: allowed, because the numbered flag tells seats apart (see Status and Authority above).
- **Everyone disconnects.** Added December 12, 2026: the Pause on disconnect match option pauses any match by default, or only all-human ones.
- **Messages after the match.** The recording opens fog-lifted to everyone. Public messages and messages to and from AIs are revealed. Direct messages between humans stay private unless the match option to reveal them is on.
- **Beat timer.** Live battles get a beat timer whenever the turn timer is on. When it runs out, unready beat orders commit. There's no separate option.
- **The visual pass.** Decided December 13, 2026: the short visual pass (G7.4) is required before the preview and can't be dropped. It covers a first version of the light, water and unit tokens, and place and city names, coastlines, national and state borders, roads and railways. If the polish after the preview (G7.1 and G7.2) is cut short, it stops at a plainer 3D look, not 2D.
- **Loading screen.** Added December 13, 2026: loading a map shows its name, the current step, a progress indicator and Cancel.
- **Settings.** Added December 13, 2026: one dialog with three tabs, Match for the match's options, Settings for the player's own settings and About for the version and the log folder.
- **The interface.** Added December 13, 2026: it matches the reference's (see The Interface Matches the Reference above).
- **City, airport and seaport marks.** Added December 13, 2026: they match the reference's symbols and behavior.
- **Territory.** Added December 13, 2026: the reference's thick borders, with a dashed inner line for home hexes, and no tint.
- **Reserve size.** The plan's stabilization reserve is a true 20% of the phase total.
- **Build and Forces tabs.** Designed now (boards 8 and 9), built on December 16, 2026 ([ux/build-tab.md](ux/build-tab.md), [ux/forces-tab.md](ux/forces-tab.md)).
- **Camera rotation.** Allowed, with Q and E.
- **Camera tilt.** Added December 14, 2026: fixed at 55 degrees, with no setting. Changed December 28, 2026: from 120 world units out the camera rises to a top view, which it reaches at 200 units.
- **What is not built yet.** Added December 14, 2026: the title screen hid Continue, Load game, Host and Join, and in a match Save, Load, Playback and Help showed disabled (Host and Join are built since G6.1, Continue, Load game, Save, Load and Playback since the save screens and the replay, and Help and How to play open the guide since G8.3), with the tip that they are not available in this version.
- **What a human sees.** Added December 14, 2026: what Electron shows its one human. Where several humans make it unclear, the point goes under Open Questions and to the user instead of a guess ([multiplayer-v1.md](multiplayer-v1.md)).
- **Tactical battles in 3D.** Battles use the same tilted camera, as board 4 shows.
- **Next idle unit key.** N.
- **Messages.** A human can send a public message to every other human at once, or a direct message to any one human or AI. A direct message between two humans is seen only by its sender and recipient, with fog on or off, and is delivered when the turn resolves. Every human also reads the messages that AI sides write to each other while the match runs, as the reference's human does. A message between another human and an AI side stays hidden from them until the match ends. AI commanders never see Public. A human's view of agreements is the state of those that AI commanders recorded with it (the kind, the commander, the turns and the state). Every human also gets every AI side's agreements with their terms, reasons and decisions, and their stances and postures, in a message apart from the view, for the charts. After the match every player may read every message to or from an AI, and the direct messages between humans too when the reveal option is on. In the chat panel, Public is the first tab, then one direct-message tab per other seat, with unread counts.
- **Knocked-out humans.** A match option, Knocked-out players see, applies while another human is still playing. The default is their own view only. The other value is every side. A second option beside it, Knocked-out players can message, is Off by default.
- **Lobby chat.** It doesn't carry over into the match chat history.
- **Audio.** A single chime when the Ready button becomes enabled, and a double chime when the match is over (see Audio above).

---
- **Panel corners.** Added December 26, 2026: every panel, popup and dialog rounds its corners by 6 px, the selection panel's own radius, where the reference uses 2 to 6 px by place ([ui-style-guide.md](ui-style-guide.md), Building the Chrome in Godot).
- **The production sign.** Added December 27, 2026: the hammer sign (⚒︎) is the client's own drawing, two crossed hammers with wood-toned handles and dark gray heads, wherever it shows, in place of the system's emoji with its yellow handles and pale heads (`ProductionSignFont`, the first fallback of every interface font).

## Open Questions

Add one here when the spec is silent or ambiguous.
