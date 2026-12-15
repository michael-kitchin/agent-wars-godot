# Settings: This Computer

The player's own display, camera and sound choices, kept on this computer.

## Purpose

Let each player set how the client looks, turns the camera and sounds. Nothing here changes a match or what a seat can see.

## Availability

The Settings button of the top bar opens the dialog, in a match and in a replay. The tab is the second of two. The dialog opens on the Match tab in a match and on this tab without one ([The Match Tab](#the-match-tab)).

## Information Displayed

Three groups, in the rows of board 13, each row with its label at the left, its control at the right and a rule under it:

- **CAMERA:** Rotation (Q / E), an On box; Rotation speed, Slow, Normal or Fast.
- **SOUND:** Chime when Ready is available and Double chime when the match ends, each an On box; Volume, a slider from 0 to 100 with its number.
- **DISPLAY:** Window, Windowed, Borderless or Full screen; Relief exaggeration, Off, Default or High.

There is no row for tilt, which is fixed at 55 degrees, and none for hex codes, which the T key shows.

The file also keeps the player's nickname under `[player]`, which the new-game screen's Game Options sets ([new-game-dialog.md](new-game-dialog.md)). This tab has no row for it, and nothing logs it. Under `[commanders]` it keeps the commanders of the last game (models, efforts, providers, doctrines and nicknames, never a key), which the new-game screen's copy button reads ([opponent-tab-commander.md](opponent-tab-commander.md)).

## The Match Tab

The first tab shows the options of the match in play, locked, in the words and with the tips of the new-game screen's Forces and Game Options ([new-game-dialog.md](new-game-dialog.md)). Under the tabs it reads "These are the settings in force." Then four groups, each a rule, a muted title and disabled controls:

- **FORCES:** Game size and Starting month.
- **VICTORY:** Rule and Turn limit (Unlimited under Deathmatch), and AI-only battles and Beat limit, which carry the tip that they are not available in this version.
- **RULES:** Origin, Tech, Terrain and Weather bonus, each Off, Default or High.
- **OTHER:** Fog of war, and Sight cues, which is unavailable.

Close at the bottom right closes the dialog, as the cross and Escape do. The values come from the match's settings in the latest view, so an observer sees the same as a player. In a replay they are the recording's own: the recording holds the size, the rule, the turn limit, the fog, the bonuses and the starting month, and nothing else is shown. The page is made again only when a value changes. With no match it says that no match is in play.

## Inputs and Responses

- Each control saves when it changes. The volume slider saves when it is let go.
- Rotation off makes Q and E do nothing. Home still resets the camera. Normal is 60 degrees a second, Slow half and Fast double.
- Borderless is the engine's full screen mode and Full screen its exclusive full screen. When the system does not take the mode, the log holds one line.
- A launch with `screenshot=` or `measure=` ignores the saved window mode, because both set their own size.
- The settings file keeps the keys of other sections and of later versions when it saves.

## States

Closed and open. The values last in `user://settings.cfg`: `[display] relief, window`, `[camera] rotation, rotation_speed`, `[sound] ready_chime, end_chime, volume`.

## Invariants

- Settings never reach a host, a match file or another player.
- An unknown word in the file gives that choice's default and one log line.

## Strategic and Tactical Differences

The same dialog serves both. Relief applies to battles as well.

## Several Humans

Every player has their own file. Nothing is shared.

## Related Documents

[ux-specification.md](../ux-specification.md) (Settings), [input-map.md](input-map.md), [notifications-and-feedback.md](notifications-and-feedback.md).

## Known Deviations

- **The Electron game has no such tab.** Board 13 decides what it holds, without tilt (the user's decision) and without hex codes.
- **The Match tab cannot change an option yet.** The reference's options are chosen before a match, and here a change during one comes later, so the controls are disabled.
- **No nickname and no Auto-start AI rows.** The nickname is the seat's own and Auto-start AI is the Commanders tab's Start, so neither is an option of the match.
- **No message or agreement options yet.** They join the tab with the options of AI-to-AI messages and agreements.

## Open Questions

None.

## Code Entry Points

`ClientPreferences`, `PreferenceTexts` and `RotationSteps`, and `MatchTabModel`, `MatchTabSection` and `MatchTabRow` for the Match tab, in `AgentWars.Presentation/Settings`; `ClientSettings`, `WindowModes` and `PreferenceEffects` in `AgentWars.Godot/Play`; `ThisComputerPage`, `MatchOptionsPage` and `SettingsDialog` in `AgentWars.Godot/Chrome`.
