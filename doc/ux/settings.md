# Settings

The dialog with three tabs: Match, with the options of the match in play, Settings, with the player's own display, camera and sound choices, kept on this computer, and About, with the version and the folder of the log.

## Purpose

Let each player set how the client looks, turns the camera and sounds. Nothing on the Settings tab changes a match or what a seat can see. Let the host seat change the options of the match while it plans a turn ([The Match Tab](#the-match-tab)).

## Availability

The Settings button of the top bar opens the dialog, in a match and in a replay. The Match tab shows only while a match or a replay supplies values and the tab has at least one row. Without one the dialog has two tabs, Settings and About, and opens on Settings. Otherwise it opens on the Match tab. A match that ends with the Match tab on screen switches the dialog to the Settings tab ([The Match Tab](#the-match-tab)).

## Information Displayed

The Settings tab has four groups, the first three in the rows of board 13, each row with its label at the left, its control in one column and a rule under it:

- **CAMERA:** Rotation speed, Slow, Default or Fast; Rotation (Q / E), a box that carries its own label.
- **SOUND:** Volume, a slider from 0 to 100 with its number; Chime when Ready is available and Double chime when the match ends, each a box that carries its own label.
- **MAP EFFECTS:** a box, labeled with the effect's name, for each visual effect of the map, every one on by default: Terrain hints, Urban blocks and rubble, Border glow, Shallow water, Sea glint, Waves, Shadows, Seasonal light, Ambient occlusion, Ground materials, Out of sight dimming, Haze, Mark motion, Lost pieces, Front lines, Route flow, Clouds, Falling rain and snow, Heat shimmer, Miniature look and Smoke (the smoke over rubble and the glowing cinders on its heaps). The weather's ground treatment has no box ([map-surface.md](map-surface.md), Weather).

  Each row has a tip that says what the effect draws (Urban blocks and rubble draws the blocks of the cities that stand, the heaps of the ones that fell, both merged at a distance, the streets and paved tint under both and the clearance lights on the tall blocks), and each applies at once to every map on screen, without a reload.

  The choice is saved at once under `[display] effects_off` as the words of the `effects-off=` launch option, comma-separated, in the order of the effects. An unknown word is ignored and logged once. The launch warm-up is a loading aid and not a look, so it has no row. An effect that the `effects-off=` launch option switched off shows its box unticked and locked, with the tip "Switched off for this run by the effects-off launch option.", because the launch option wins for the run.

  Mark motion, Route flow, Falling rain and snow and Heat shimmer also stop under Reduce motion, and their tips say so, and Reduce motion holds the clouds still, the clearance lights steady at 70% brightness and the cinders at 75%, and runs the smoke at a quarter of its speed. Reduce motion does not change, lock or grey any row, because the two settings are separate.

  The rows sit in a scroll area, so the page scrolls when the dialog would be taller than the window; the area is wider than the form by its scroll bar and a gap, so the bar never covers a control. The boxes of each group stand two to a row in two columns, the second column at the control column or farther right, and no box carries an On word after it.
- **DISPLAY:** Window, Windowed, Borderless or Full screen; Relief exaggeration, Off, Default or High; Map palette, Default (the palette with fewer color families, `fewer` for `palette=`), Classic, Calm, Standard, Topographic, Nautical or Night. The palette is saved at once under `[display] palette` and applies at once to every map on screen: a match, a battle, a replay and the new-game preview with the title backdrop, with the dialog left open. A pick that lands while a map, a battle or a preview loads waits until that load ends, so no load is drawn half in each palette. A `palette=` launch option wins for that run, and only a later change of the Map palette row itself replaces it, never a change of another preference. Reduce motion, As the system asks, On or Off, saved at once under `[display] motion` as `system`, `reduced` or `full`, and applied at once. It is a three-way list because one tick could not turn the reduction off where the system asks for it. See Known Deviations.

There is no row for tilt, which follows the zoom (55 degrees up close, straight down at the widest views), and none for hex codes, which the T key shows.

**Columns.** The labels start at one x and the controls at another. The lists share one width, enough for the longest item of any of them. A label's first line is level with the text of its control, and a label that is too long for its column wraps. The dialog grows from its 440 px minimum to the width its visible tab needs, up to the window's width less 64 px, and fits itself again when the window is resized ([../ui-style-guide.md](../ui-style-guide.md), Label and Control Columns).

The file also keeps the player's nickname under `[player]`, which the new-game screen's Game Options sets ([new-game-dialog.md](new-game-dialog.md)). This tab has no row for it, and nothing logs it. Under `[commanders]` it keeps the commanders of the last game (models, efforts, providers, doctrines and nicknames, never a key), which the new-game screen's copy button reads ([opponent-tab-commander.md](opponent-tab-commander.md)).

## The Match Tab

The first tab shows the options of the match in play, in the words and with the tips of the new-game screen's Forces and Game Options ([new-game-dialog.md](new-game-dialog.md)). The host seat changes them here while it plans a turn, as the reference's Game Options dialog does. Five groups, each a rule, a muted title and controls:

- **FORCES:** Game size and Starting month, always locked.
- **VICTORY:** Rule and Turn limit (Unlimited and locked under Deathmatch), AI-only battles (Default, Unbalanced, Random or None) and Beat limit (20, 30, 40, 50 or 100 beats, or Unlimited), with the reference's tips. Beat limit is locked and reads Unlimited under None, and changing the mode to None and back is no edit.
- **RULES:** Origin, Tech, Terrain and Weather bonus, each Off, Default or High.
- **AGREEMENTS:** the five lists, Non-aggression, Ceasefire in place, No-entry zone, Joint action and Information sharing, each Off, Exclusive, Default or Unlimited, with the reference's tips. Default is the allowance that the code calls limited.
- **PLAYERS:** only in a match that this computer hosts or has joined. Turn timer (Off, 2, 3, 5, 10 or 15 minutes), Battles offered (Off, Human against AI or Every battle with a human), Beat limit between players (shown only under Every battle with a human), Player drops (Standing orders or Pause and ask the host) and Pause on disconnect (Any match or All-human matches only), in the lobby's order and with its words, which the host seat can change during a match and everyone else sees locked with the new value. Knocked-out players see (Own view or Every side) is always locked, because the match's start sets it. On a dedicated host every row is locked, because no seat is the host's. A change takes effect at the next planning phase, as the host's own options do.
- **OTHER:** Fog of war, always locked, and Sight cues, which is on by default, can change during a match and needs Fog of war: with fog off its box is unticked and locked, with the tip "Sight cues need Fog of war. Check Fog of war to use them." AI-to-AI messages, which can change. Knocked-out players can message and Reveal direct messages after the match, which the match's start sets and which are read-only for everyone, with the sentences of [../multiplayer-v1.md](../multiplayer-v1.md). Step losses, locked, a row that shows only when the match has the option, which a new match has by default. Auto-start AI, locked, showing whether planning is on, with the tip "Use the Commanders Start/Stop button to turn planning on or off during a match."

**Columns.** The tab is one form with two label and control pairs on a row, so that the labels start at the same two x positions and the lists share the same two widths in every group. Each list is half as wide as the longest item of its column, at the owner's request (December 24, 2026), so a closed list cuts a long item, such as "Most city hexes at turn limit", with an ellipsis and the open list shows it whole. The dialog grows from its 440 px minimum to fit ([FormLayoutRules](../../AgentWars.Presentation/Forms/FormLayoutRules.cs) `NarrowLists`). The check rows of a group follow its lists, two to a row in the form's two columns, each box left-aligned and carrying its own label. A label's first line is level with the text of its list, and a long label wraps. A long check label wraps inside its column too, with its box level with the first line, so the dialog is as wide as its lists need and its left and right margins are equal.

**Who can change what.** The rows that can change are open for the host seat, and for the observer of a match with no human seat, while a turn is planned. There is no note, and the buttons are Cancel and Apply. During a playback, while a turn resolves and after the match, everything is locked, with the reference's note "These are the settings in force. They can be changed while you plan a turn on the world map." Every other player sees everything locked, with the note "These are the settings in force. Only the host seat can change them." and Close. The size, the month, the fog, the nickname and Auto-start AI are locked for everyone, and a replay is locked and shows no row of AI-to-AI messages, the agreements or the options of knocked-out and revealed messages, because a recording does not carry them.

**Choices.** The turn limits that are before the current turn are listed and cannot be chosen, as the reference offers only 20, 30, 40, 50 and 100 that are not earlier than the turn. Choosing the second rule when the chosen limit has passed picks the first one that has not. With no limit left, that rule cannot be chosen. While AI-to-AI messages are unticked the five lists are disabled, and their tip is "Agreements need AI-to-AI messages. Check AI-to-AI messages to use them."

**Apply.** It sends only what changed: the rules (rule, limit and the four bonuses) in one request, the options for messages, agreements, Sight cues, the options for several humans and the four battle options in another, both, or nothing, in which case it just closes. The buttons lock until the host answers. The dialog closes when a view holds the new values, and the new values count from the resolution of the turn in progress. When the host refuses, the reason shows in the note line in place of a toast, or "The settings could not be saved." when it gave none, and every field goes back to the value in force. Cancel, the cross, Escape and a press on the backdrop close the dialog and drop the edits, and the next opening starts from the values in force at the top of the list.

**A view that arrives while the player edits** leaves what the player picked and takes the new value for every field they have not touched. A field they picked whose value in force changed meanwhile gets its label in amber and says in its tip that the value in force changed to the new one. Picking the field again, or the value coming to equal the pick, takes the mark away.

The values come from the match's settings in the latest view, so an observer sees the same as a player. In a replay they are the recording's own: the recording holds the size, the rule, the turn limit, the fog, the bonuses and the starting month. The page is made again only when something shown changes, so an open list is not closed by a view. Its rows scroll when the dialog would be taller than the window. With no match, the tab is hidden. While the dialog is open the hex tips stay hidden.

## The About Tab

The last tab holds two groups, ABOUT and MAP DATA, in the style of the groups of the Settings tab, with the values left-aligned in the control column:

- **Version** shows the build's version, such as "0.1.0-preview.1", or "Development build" for a build with none. It is the rule of the title screen's footer.
- **Godot** shows the engine's version, such as "4.8-stable (official)".
- **Map data** lists each dataset behind the shipped map packs, with its credit line from the notices file: GMTED2010, Natural Earth, EarthEnv Consensus Land Cover, EarthEnv Topography, CHELSA, and the country and subdivision flags. A credit wraps at half the width of the longest one, at the owner's request (December 24, 2026), so the tab needs half the width that one-line credits took ([TextLines](../../AgentWars.Presentation/Forms/TextLines.cs)). A guardrail test checks that every dataset section of the notices file has a line.
- **Log files** has the button "Open log folder", which shows the folder of the engine's log in the system's file manager. The folder is made first if it is missing. When the folder cannot be made or shown, the log holds one line with the error code and nothing else happens.
- A muted sentence under the rows says what to send: "When you report a problem, attach godot.log from the log folder to an issue or an email. Keys and messages are never written to it."

The tab shows no path, because the folder's path holds the player's user name, and nothing on it changes a match.

## Inputs and Responses

- Each control saves when it changes. The volume slider saves when it is let go.
- Rotation off makes Q and E do nothing. Home still resets the camera. Default is 60 degrees a second, Slow half and Fast double.
- Borderless is the engine's full screen mode and Full screen its exclusive full screen. When the system does not take the mode, the log holds one line. The window changes only when the Window value itself is picked, never when another setting changes, and Windowed leaves a maximized or minimized window as it is.
- A launch with `screenshot=` or `measure=` ignores the saved window mode, because both set their own size.
- The settings file keeps the keys of other sections and of later versions when it saves.

## States

Closed and open. The values last in `user://settings.cfg`: `[display] relief, window, palette, effects_off`, `[camera] rotation, rotation_speed`, `[sound] ready_chime, end_chime, volume`. The same file holds the game menu's Offer tactical battles as `[battles] offer` ([game-menu.md](game-menu.md)).

## Invariants

- The settings of the Settings tab never reach a host, a match file or another player.
- An unknown word in the file gives that choice's default and one log line.
- A missing file, as on a first start, gives the defaults and one plain log line, not an error. A file that cannot be read gives the defaults and one line with the error, and a file that cannot be saved logs one line. The client goes on in each case.

## Strategic and Tactical Differences

The same dialog serves both. Relief applies to battles, replays and the new-game preview with the title backdrop as well, at once, unless a `relief=` launch option names it for the run.

## Several Humans

Every player has their own file. Nothing is shared.

## Related Documents

[ux-specification.md](../ux-specification.md) (Settings), [input-map.md](input-map.md), [notifications-and-feedback.md](notifications-and-feedback.md).

## Known Deviations

- **A Step losses row.** The reference has no step losses. The row shows, locked, only when the match plays with them, because the option is fixed when a match is created, as the user decided.
- **The Match tab's columns line up across its groups, and its checks stand two to a row.** The reference's Game Options grid has columns that differ by section, and puts four checks in a row (`.new-game-checks`). Here one form holds every group, each opening with a line and its title as in the new-game screen's Game Options, and the checks of a group follow its lists in the form's two columns, each carrying its own label (the user's rules for label and control columns and for paired check boxes, [../ui-style-guide.md](../ui-style-guide.md)). A long check label wraps inside its column and does not widen the dialog, so that both margins are equal, at the owner's request of December 25, 2026.
- **The controls start in one column.** The reference puts a control at the right edge of its row. Here the controls of the Settings and About tabs start at one x, and controls of one kind share one width, so that consecutive rows line up (the user's rule for label and control columns, [../ui-style-guide.md](../ui-style-guide.md)).
- **The Electron game has no About tab.** Board 13 shows one, and its rows are the user's choice.
- **The Electron game has no tabbed Settings dialog,** so the second tab's name, Settings, follows the owner's request of December 25, 2026. Board 13 decides what the tab holds, without tilt (the user's decision) and without hex codes.
- **Only the host seat changes options.** The reference has one human, who does. With several humans the options hold for everyone, so every other player sees them locked, with a note that names the host seat ([../multiplayer-v1.md](../multiplayer-v1.md)). The observer of a match with no human counts as the host.
- **Knocked-out players can message and Reveal direct messages are read-only.** The reference has neither. Nothing changes them during a match, and the new-game screen does not offer them, because they concern several humans. The multiplayer lobby does ([network-lobby.md](network-lobby.md)).
- **No nickname row.** The nickname is the seat's own, kept by the new-game screen and shown in the seat's name. Auto-start AI is a locked row, as in the reference.
- **A value in force that changed while the player edited is marked.** The reference has no second player who can change an option, so it does not mark one. The mark is the label's colour and a sentence in the tip, quiet on the lit map.
- **The dialog is Settings and not Game Options.** The reference's Game Options popover serves the new-game screen and, with Apply and Cancel, the match. Here the new-game screen keeps the popover and a match has this tab, with the same rows.
- **A Reduce motion row.** The reference follows the system's reduced-motion request only, with no setting of its own. The port adds a list of three, as the user chose (December 23, 2026). Reduced motion makes panel slides instant, shows the sight lines only during their hold, as the reference does ([resolution-playback.md](resolution-playback.md)), and also stops the port's own decorative motion: the marks' pop and pulse, the flow of the order lines, the gold ring's pulse, a selected stack's lift and the camera's glides. Piece flights, the lost pieces, and the waves and ripples stay, because they carry the playback's information or are quiet ambient motion. The flow of order lines is read when the lines are drawn, so it changes with the next drawing.
- **A Map palette row.** The reference keeps map themes, and the port keeps palettes as a setting with a list of its own: the user chose Fewer as the default and the others stay as choices (December 22, 2026). The reference applies a theme at once. Here a palette applies at once too: the terrain, sea, lines, hints, names, haze, lighting, minimap and cell colors are colored again from the data the map already holds.

## Open Questions

None.

## Code Entry Points

`ClientPreferences`, `PreferenceTexts` and `RotationSteps`, and `MatchOptionsEdit`, `MatchOptionsDraft`, `MatchField`, `MatchChoice`, `MatchTabInput`, `MatchTabModel`, `MatchTabSection` and `MatchTabRow` for the Match tab, in `AgentWars.Presentation/Settings`, and `AgreementTexts` in `AgentWars.Presentation/Lobby`; `MapPalettes` and `MapPaletteChoice` for the Map palette row in `AgentWars.Presentation/Map`; `ClientSettings`, `WindowModes` and `PreferenceEffects` in `AgentWars.Godot/Play`, `WindowModeRule` and `WindowState` in `AgentWars.Presentation/Settings`; `MatchOptionsEditor` in `AgentWars.Godot/Play`; `AboutTexts` in `AgentWars.Presentation/Settings`; `ThisComputerPage`, `AboutPage`, `SettingsRows`, `MatchOptionsPage` and `SettingsDialog` in `AgentWars.Godot/Chrome`; `FormColumns` and `FormScroll` in `AgentWars.Godot/Chrome/Forms` and `FormCheckColumns` in `AgentWars.Presentation/Forms` for the paired boxes and the scroll area.
