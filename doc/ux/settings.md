# Settings: This Computer

The player's own display, camera and sound choices, kept on this computer.

## Purpose

Let each player set how the client looks, turns the camera and sounds. Nothing here changes a match or what a seat can see.

## Availability

The Settings button of the top bar opens the dialog, in a match and in a replay. The tab is the second of two; the Match tab holds the options of the match in play ([new-game-dialog.md](new-game-dialog.md)).

## Information Displayed

Three groups, in the rows of board 13, each row with its label at the left, its control at the right and a rule under it:

- **CAMERA:** Rotation (Q / E), an On box; Rotation speed, Slow, Normal or Fast.
- **SOUND:** Chime when Ready is available and Double chime when the match ends, each an On box; Volume, a slider from 0 to 100 with its number.
- **DISPLAY:** Window, Windowed, Borderless or Full screen; Relief exaggeration, Off, Default or High.

There is no row for tilt, which is fixed at 55 degrees, and none for hex codes, which the T key shows.

The file also keeps the player's nickname under `[player]`, which the new-game screen's Game Options sets ([new-game-dialog.md](new-game-dialog.md)). This tab has no row for it, and nothing logs it. Under `[commanders]` it keeps the commanders of the last game (models, efforts, providers, doctrines and nicknames, never a key), which the new-game screen's copy button reads ([opponent-tab-commander.md](opponent-tab-commander.md)).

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

The Electron game has no such tab. Board 13 decides what it holds, without tilt (the user's decision) and without hex codes.

## Open Questions

None.

## Code Entry Points

`ClientPreferences`, `PreferenceTexts` and `RotationSteps` in `AgentWars.Presentation/Settings`; `ClientSettings`, `WindowModes` and `PreferenceEffects` in `AgentWars.Godot/Play`; `ThisComputerPage` and `SettingsDialog` in `AgentWars.Godot/Chrome`.
