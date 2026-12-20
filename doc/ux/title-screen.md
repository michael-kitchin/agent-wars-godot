# Title Screen

The screen the client opens on, before any match exists.

## Purpose

Let the player choose what to do: start a game, watch a recording, change Settings, or leave.

## Availability

Shown when the client starts without `match=`, `load=`, `recording=` or `join=`, and when the new-game screen, the join screen or the lobby goes Back or Leave. It is a screen of its own, outside the match modes ([modes-and-transitions.md](modes-and-transitions.md)).

## Information Displayed

Board 1 of the mockups decides the look. On the dark ground, at the left:

- The tagline "GRAND STRATEGY WITH LLM COMMANDERS" in the accent color.
- The name "Agent Wars" in large bold type.
- A column of five buttons, each a wide panel row with its caption dimmer at the right: **New game** ("Solo, against AI commanders"), **Join multiplayer** ("A game on another computer"), **Watch a recording** ("Electron recordings"), **Settings** and **Quit**. Host multiplayer ("Let others join your game") sits after New game and Join multiplayer after it, so the column has six buttons.
- A footer, "Version {version} · Godot .NET". The version is the build's informational version without the part after a plus sign. A build with no version reads "Development build · Godot .NET".

## Inputs and Responses

- New game opens the [new-game screen](new-game-dialog.md), with its choices kept between visits.
- Host multiplayer opens the [multiplayer lobby](network-lobby.md) in its host role, with the door shut. It does nothing while the maps are still being read. The launch option `host=on` does the same without the title screen.
- Join multiplayer opens the [join screen](join-screen.md). Its Back returns here.
- Watch a recording opens the system's file dialog, as the new-game screen's button does ([replay-panel.md](replay-panel.md)).
- Settings opens the [Settings dialog](settings.md). Its Match tab reads "No match is in play.", since no match runs here.
- Quit closes the program, with no question, because no match runs.
- Up, Down and Enter work on the buttons. The first button has focus whenever the screen shows, also after Back on the new-game screen.

## States

One state. The launch options `match=`, `load=` and `recording=` skip the screen. `screenshot=` with `sides=` or `observe=` and no map option saves the new-game screen, as tools used it before the title existed.

## Invariants

- No button leads to something that does not exist.
- The footer never shows a made-up version.

## Strategic and Tactical Differences

None. The screen exists before any match.

## Several Humans

Host multiplayer and Join multiplayer are built.

## Related Documents

- [new-game-dialog.md](new-game-dialog.md)
- [replay-panel.md](replay-panel.md)
- [../ux-specification.md](../ux-specification.md), Title Screen

## Known Deviations

- **Not built yet.** Continue, Load game and the faint map behind the screen. The list of recent games is on the [join screen](join-screen.md) and not here. Load game and Continue wait for the screens for loading (G4.3). The host loads a match already, and `load=` opens one.
- **The reference has no title screen,** only a startup setup panel. The mockup decides this screen.
- **The buttons are always shown the same,** with the first one not highlighted until it has focus or the pointer.
- **The footer says "Development build"** until the build tools give a version.

## Open Questions

None.

## Code Entry Points

`TitleModel`, `TitleEntry` and `TitleAction` in `AgentWars.Presentation/Panels`, `TitleScreen` in `AgentWars.Godot/Chrome`, and `GameClient` and `TitleRouter` in `AgentWars.Godot/Play`.
