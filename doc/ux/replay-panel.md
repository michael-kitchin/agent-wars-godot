# Replay Panel

The panel that plays an Electron recording turn by turn on the 3D map.

## Purpose

Let the player watch a match that the Electron game recorded, in the port's look, so the two games can be compared on the same turns. The replay computes nothing. It shows the boards and turn results that the file holds, with the same resolution playback as a live match, and adds the sight lines that the Electron replay draws.

## Availability

Shown while a recording is open, which the new-game screen's "Watch a recording..." button or the `recording=` option starts ([new-game-dialog.md](new-game-dialog.md)). It is not part of a live match. The replay of the port's own matches uses the same panel later (G4.3), which is why the file keeps the name the routing table of [../ux-specification.md](../ux-specification.md) gives it.

## Information Displayed

- **The panel**, at the map's bottom left, 12 px in from the left edge and the bottom, with a Close recording button above it. It reads "Replay · Turn N of M", with the recorded turn on screen and the last recorded turn. From the left: an expand button, a Follow units toggle, the label, Rewind, Step back, Step forward, Play (Pause while playing) and Fast forward.
- **The expanded row**, which the expand button slides open over 150 ms: a slider with one stop for each recorded turn, and a field for a turn number.
- **A grip**, a block of dots in the panel's top right corner, to move the panel and its button.
- **The sight lines**, the first stage of an animation into a turn: one line from each seat's unit to a unit of another seat that it could see, in the seat's color with a white casing under it, drawn in from the spotter and then faded. A new contact has a ring that grows around the spotted hex. The lines follow the relief.
- **The result**, once the last turn is on screen and its match ended: a small panel under the top bar, 12 px from the left edge, with "Match over", the winner's numbered flag and the sentence of the live match's dialog ("N. America wins.", "No side won.", or "You placed 2nd of 4." when the recording has a human seat). It has no button and no backdrop, so the map still pans and zooms under it. The minimap is hidden while it shows.
- **A toast** over the map, "That turn could not be loaded.", when a turn cannot be read. The replay stays where it was.

## Inputs and Responses

- Step back, Step forward, Rewind and Fast forward show a turn at once, with no animation. They are disabled while playing or while a turn loads.
- Play plays the turns forward. Each turn is held for 500 ms and then its animation plays, as in the Electron replay. Pause stops after the turn that runs. Play and Fast forward are disabled on the last turn.
- The slider previews the turn under its thumb, at most one start every 250 ms, and shows the turn that it is let go on. The field takes digits only, up to nine. Enter goes to the turn, and a number that no recorded turn has is marked in red and goes nowhere. Escape in the field gives back the turn on screen and does not leave the recording. Both are disabled while playing.
- The arrow keys move the slider when it has focus and do not pan the map. Home goes to the first turn and End to the last. Q and E do not turn the camera while the field has focus.
- Follow units fits the camera to the visible units after each step, and does not move it otherwise. It stays on across recordings until the program closes.
- Dragging the grip moves the panel. It stays inside the area between the top bar, the console and the window's edges, and the move is not saved.
- Close recording, P and Escape leave the recording and show the new-game screen with its choices kept. A popup, the Settings dialog or a text field takes Escape first.

## States

Showing a turn, loading a turn, playing (holding or animating) and stopping after this turn. The expanded row is open or closed. Follow units is on or off.

## Invariants

- The shown turn, the top bar and the field always name the same turn. They change to the new turn when its animation starts.
- Nothing is read or built on the main thread: a worker reads a turn and builds its frame and its sight lines, and a frame that is not ready is waited for.
- The replay never calls the host and never rolls dice. A recording is opened read-only and never changed.
- The prompts, the replies and the messages in a recording are never read, shown or logged.

## Strategic and Tactical Differences

Strategic only. A battle shows as its result on the world map.

## Several Humans

None. A recording holds no human seat that plays. The view of every side is shown, as the Electron game shows a finished match.

## Related Documents

- [resolution-playback.md](resolution-playback.md), the animation that each turn plays
- [new-game-dialog.md](new-game-dialog.md), where a recording is chosen
- [top-bar.md](top-bar.md), which shows the turn and the sides
- [minimap.md](minimap.md)
- [../combat-rules-v4.md](../combat-rules-v4.md), the sight cues
- [../architecture-v1.md](../architecture-v1.md), Recordings

## Known Deviations

- **No battles beat by beat, no messages, no charts and no View as.** Battles wait for G5, and the others come with their own screens. The commanders' messages are never read. The panel shows every side's view.
- **A smaller result.** The Electron replay shows a standings screen. The port shows one small panel without standings, because a replay has no button to press and the live dialog would hold the map still.
- **Close recording.** The button's name says what it does, because the replay is a screen of its own and not an overlay over a match.
- **The slider's tip.** "Drag to a turn. The map follows the thumb." says what the preview does.
- **What Escape and P return to.** They leave to the new-game screen, which the reference does not have.
- **No reduced-motion form.** The Electron game skips the panel's slide and the sight stage's drawing when the system asks for reduced motion. The port plays them as it does for everyone, because it has no setting for it yet.
- **The digits-only field.** The field drops any other character as it is typed, so an invalid entry is a number with no recorded turn.
- **No drag cancel.** Godot has no pointer cancel, so a drag of the slider's thumb cannot be given up. Escape and P leave the recording.
- **Follow units' border.** The toggle has a top accent edge and its own box, because the lit 3D map needs the buttons to show their state against terrain.
- **The grip.** The panel can be moved, which keeps it clear of the units that Follow units frames.
- **Lit-map changes.** The sight lines are ribbons on the relief with a white casing, and the rings are flat discs on the ground, because the reference's flat overlay cannot lie on raised terrain.
- **Stronger line cores.** The reference's colored core runs from 0.45 to 0.05 opacity over a white casing, which is clear on its pale flat map. On the lit, colorful relief that left every seat's line gray-pink, so the core's opacity is lifted to 0.55 plus 0.45 of the reference's value (a floor of 0.55, and a new contact still reads stronger than an ongoing line). The casing, the widths and the rings keep the reference's numbers.
- **No zoom hides the sight lines.** The reference hides them with the units at far zoom. The port has no zoom that hides units, so they are drawn at every zoom.

## Open Questions

None.

## Code Entry Points

`ReplayScreen`, `ReplayPanel`, `ReplayPlayer`, `ReplaySeekRow`, `ReplayResultPanel` and `RecordingHost` in `AgentWars.Godot/Replay`, `SightLayer` in `AgentWars.Godot/Terrain`, and the rules in `AgentWars.Presentation/Replay` (`ReplaySequence`, `ReplayPanelModel`, `SightMesh`). The reader is `MatchRecording` in `AgentWars.Core/Recordings`.
