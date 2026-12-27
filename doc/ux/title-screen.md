# Title Screen

The screen the client opens on, before any match exists.

## Purpose

Let the player choose what to do: start a game, watch a recording, change Settings, or leave.

## Availability

Shown when the client starts without an option that opens something else (see States), when the new-game screen, the join screen or the lobby goes Back or Leave, and when the player leaves a match between computers. It is a screen of its own, outside the match modes ([modes-and-transitions.md](modes-and-transitions.md)).

## Information Displayed

Board 1 of the mockups decides the look. On the dark ground, at the left:

- The tagline "GRAND STRATEGY WITH LLM COMMANDERS" in the accent color.
- The name "Agent Wars" in large bold type.
- A column of seven buttons, or eight with Continue, each a wide panel row with its caption dimmer at the right, in this order:
  - **Continue**, only while an unfinished saved match exists, with the caption "{Map} · Turn {N} · saved {ago}"
  - **New game** ("Solo, against AI commanders")
  - **Host multiplayer** ("Let others join your game")
  - **Join multiplayer** ("A game on another computer")
  - **Load game**
  - **Watch a recording** ("Electron recordings")
  - **Settings**
  - **Quit**
- A footer, "Version {version} · Godot .NET · Map data credits in Settings › About". The version is the build's informational version without the part after a plus sign. A build with no version reads "Development build · Godot .NET · Map data credits in Settings › About".

The column never meets the footer. In a short window it first moves up from 96 pixels, to no higher than 32, then its buttons get shorter (40 pixels, 6 apart, instead of 48, 10 apart). Only below the smallest window do the buttons scroll above the footer, and the keys and a pad keep the focused one in sight.

**The splash before the screen.** A start that opens this screen shows a splash first. On a solid #14141C ground it has the yellow "AW" of the Electron game's icon inside a hexagon ring, drawn live as side-lit 3D with a narrow 45° bevel on the front edges of the ring and the letters, the subtitle `AGENT WARS (V0.1.0)` under it (the version's numbers, or `AGENT WARS (DEVELOPMENT BUILD)` for a build with no version), and a progress bar under the subtitle. It waits for the read of the installed maps and for the map behind this screen, which is the global map in a full install. The bar moves through reading the maps, reading the map data, building the terrain and drawing the map, by the measured share and time of each. It keeps moving, ever more slowly, even when a part runs long, and never moves back.

The scene behind the screen is built over several frames, so the bar keeps moving until that map is drawn. The splash takes no key, pad or mouse input. It fades out over 0.4 seconds, or goes at once under reduced motion. If the packs are missing, the read fails or no map is installed, it ends at once. It does not show with a match, load, recording, join, host, picture, measuring or panel option, or in the map proof.

The window carries the AW icon of the Electron game in its title bar and on the taskbar, and so does the exported program. Godot's own boot splash is the same plain ground with no image, and so is the window's clear color. The window first shows at its starting size. The project starts it as a 1 by 1 borderless window, which the engine raises to 64 by 64 for a moment just before the client gives it its frame, size and place, or a saved Borderless or Full screen mode, all before anything slow starts, so no window is seen for about the first second and a half. The client draws one frame at the new size first, so the window does not stay black while the screens are built.

**The map behind the screen.** The new-game screen's preview of the first installed map loads behind the splash, so the screen opens with it, and fades in under a dark scrim until about 12 percent of it shows, as on board 1. While it loads past 2 seconds, a 16 px spinner shows at the end of the footer ([notifications-and-feedback.md](notifications-and-feedback.md), Machine Work). A failed or missing load leaves the plain background and logs one line. Pressing New game keeps the loaded preview when the new-game screen opens on the same map, and any other screen that replaces the title frees it. The global map that the splash loaded is what lets Start on it skip the loading screen ([new-game-dialog.md](new-game-dialog.md)), and it is dropped, as before, when another map is previewed. The loaded map takes the saved relief and map palette. A picture of the title screen waits for the map or its failure. The reference has no title screen. The port has no memory of the last game's map, so it is always the first installed one, as the new-game screen opens.

## Inputs and Responses

- Continue opens the newest unfinished saved match among the newest 40 files of the matches folder, and the match goes on in that file. The folder is read on a worker each time the screen shows, after a match that was just left has closed its file, and again once the installed maps have been read at the start. The screen does not wait: Continue appears first when the read ends, and takes focus only if the player has not moved it. A file with several human seats asks which one the player takes. A problem shows its sentence on the loading screen, and Back returns here. A file whose map pack is not installed is passed over, so Continue never leads to a refusal for it, and the Load panel still lists it. A documentation picture of this screen (`docshot=`) shows Continue only when `matches=` names a folder, so it never shows the matches of the person who makes it.
- Load game opens the [Load panel](save-and-load.md) over this screen.
- New game opens the [new-game screen](new-game-dialog.md), with its choices kept between visits.
- Host multiplayer opens the [multiplayer lobby](network-lobby.md) in its host role, with the door shut. It does nothing while the maps are still being read. The launch option `host=on` does the same without a press, after the title screen has shown briefly.
- Join multiplayer opens the [join screen](join-screen.md). Its Back returns here.
- Watch a recording opens the system's file dialog, as the new-game screen's button does ([replay-panel.md](replay-panel.md)).
- Settings opens the [Settings dialog](settings.md). It shows no Match tab, since no match runs here.
- Quit closes the program, with no question, because no match runs.
- Up, Down and Enter work on the buttons. The first button has focus whenever the screen shows, also after Back on the new-game screen.

## States

The splash, then the screen. The splash comes only on a start of the client, not when the screen is returned to. The launch options `match=`, `load=`, `recording=` and `join=` skip the screen, and `host=on` goes on from it to the lobby at once. `screenshot=` with `sides=` or `observe=` and no map option saves the new-game screen, as tools used it before the title existed.

## Invariants

- No button leads to something that does not exist.
- The footer never shows a made-up version.

## Strategic and Tactical Differences

None. The screen exists before any match.

## Several Humans

Host multiplayer and Join multiplayer lead to the two screens for several humans.

## Related Documents

- [new-game-dialog.md](new-game-dialog.md)
- [replay-panel.md](replay-panel.md)
- [../ux-specification.md](../ux-specification.md), Front Screen

## Known Deviations

- **Not built yet.** The list of recent games is on the [join screen](join-screen.md) and not here, and the Load panel lists saved matches.
- **The reference has no title screen,** only a startup setup panel. The mockup decides this screen.
- **The reference opens with no splash.** The port shows one, by the user's decision.
- **The buttons are always shown the same,** with the first one not highlighted until it has focus or the pointer.
- **The caption of Host multiplayer and Join multiplayer is a tip,** not text on the button. Board 1 draws only the NEW tag at the right of each, and the tags are drawn.
- **"Electron recordings"** is the caption of Watch a recording, because the port's own matches are replayed by loading them and pressing P ([replay-panel.md](replay-panel.md)), and that button still opens only Electron recordings.

## Open Questions

None.

## Code Entry Points

`TitleModel`, `TitleEntry`, `TitleAction` and `TitleLayout` (where the column goes) in `AgentWars.Presentation/Panels`, `TitleScreen` in `AgentWars.Godot/Chrome`, and `GameClient` and `TitleRouter` in `AgentWars.Godot/Play`. The scene behind the screen is built by `LobbyPreview` with `PreviewBuild`, one step of `FrameSteps` (`AgentWars.Presentation/Lobby`) a frame. The splash is `StartupSplash` in `AgentWars.Godot/Play`, `SplashScreen`, `SplashLogo` and `LogoGlyphs` (the letters' outlines from the font) in `AgentWars.Godot/Chrome`, and `SplashModel`, `SplashProgress`, `HexRingGeometry`, `GlyphFlattening`, `ChamferedLetters` (with `BevelStrip`) and `LogoMesh` in `AgentWars.Presentation/Splash`.
