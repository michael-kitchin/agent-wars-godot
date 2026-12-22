# Replay Panel

The panel that plays an Electron recording turn by turn on the 3D map.

## Purpose

Let the player watch a match that the Electron game recorded, in the port's look, so the two games can be compared on the same turns.

The replay computes nothing. It shows the boards and turn results that the file holds, with the same resolution playback as a live match, and adds the sight lines that the Electron replay draws.

## Availability

Shown while a recording is open. The title screen's Watch a recording button ([title-screen.md](title-screen.md)), the new-game screen's "Watch a recording…" button ([new-game-dialog.md](new-game-dialog.md)) and the `recording=` launch option ([AGENTS.md](../../AGENTS.md), Running the Map) open one. A recording opens on its last turn, or on the turn that `recording-turn=` names.

The panel is not part of a live match. The replay of the port's own matches uses the same controls later.

## Information Displayed

- **The panel** sits at the map's bottom left, 12 px in from the left edge and the bottom, and is 440 px wide. From the left it has an expand button, a Follow units toggle, the label, Rewind, Step back, Step forward, Play (Pause while playing) and Fast forward. The label reads "Replay · Turn N of M", with the recorded turn on screen and the last recorded turn.
- **Close recording** is a button above the panel.
- **The expanded row** has a field for a turn number and a slider with one stop for each recorded turn. The expand button slides it open over 150 ms.
- **A grip,** a block of dots in the panel's top right corner, moves the panel and Close recording together.
- **The sight lines** are the first stage of an animation into a turn. One line goes from each seat's unit to a unit of another seat that it could see, in the seat's color with a white casing under it. It is drawn in from the spotter in 0.3 s, holds for 0.9 s and fades in 0.3 s. A new contact also has a ring that grows around the spotted hex. The lines follow the relief. The Match tab of Settings shows the recording's own Sight cues option, and On when the recording has none.
- **The result** shows on the last turn of a match that ended. It is a panel under the top bar, 12 px from the left edge and 408 px wide, with "Match over", the winner's numbered flag and the heading of the live match's result screen: "N. America wins.", "No side won.", or "You placed 2nd of 4." when a person played the match. The panel has no button and no backdrop, so the map still pans and zooms. The minimap is hidden while it shows.
  - **Below the heading** come the muted date line, the result line and the standings of the live match's result screen ([new-game-dialog.md](new-game-dialog.md), Result state): one row for each side and "Model cost this match".
  - **Each AI side's commander line** is read from the recording's own seats: the model's ID as recorded, the effort, the consultations, the thinking time and the cost, and what a Random doctrine drew, with no doctrine part when the recording holds none. A side with no model reads "No model · standing orders only", as in the reference, because the Electron game ran standing orders for it; a side with no commander record has no commander line.
  - **A field that is missing,** negative, of the wrong kind or out of range counts as 0 or as missing, and never refuses the recording.
- **A toast** over the map, "That turn could not be loaded.", shows when a turn cannot be read. The replay stays on the turn that it showed.

A side's nickname, cleaned by the game's own rule, is the only text of a recording that reaches the screen.

### Files That Are Refused

A file that cannot be watched shows one sentence on the loading screen, with Open log folder and Back. The sentences are in `RecordingMessages`, and none of them names the file:

| Sentence | When |
|---|---|
| "The file could not be opened." | It is missing, or may not be read |
| "This file is not an Agent Wars recording." | Any other kind of file |
| "This file is a match of the new Agent Wars. Only recordings of the Electron version can be watched." | A match file of the port |
| "This recording comes from a newer version of Agent Wars and cannot be read." | Its format version is above 26, the one that Electron 3.10.3 writes |
| "This match has no recorded turns to replay yet." | It holds no turn |
| "This recording is open in another program. Close it there and try again." | Another program has locked it |
| "This recording was not saved completely. Open it once in the Electron game, then try again." | It needs a repair or has a write-ahead log, and opening it would change files |
| "This recording is too large to watch." | More than 5,000 turns, more than 512 MiB of packed turns, or a last turn that unpacks to more than 64 MiB |
| "This recording needs the map {name}, which is not installed." | The map's packs are missing. An unknown map gives "This recording needs a map that is not installed." |
| "This recording does not fit the installed map {name}." | It names hexes or homes that the installed map lacks |
| "This recording is damaged and cannot be watched." | Anything else that cannot be read |

A damaged turn in the middle does not stop the rest. The replay shows the toast for it, and the slider, the field and Fast forward go past it.

## Inputs and Responses

### Mouse

- **Step back, Step forward, Rewind and Fast forward** show a turn at once, with no animation. They are disabled while playing and while a turn loads. Rewind and Step back are also disabled on the first turn, and Step forward and Fast forward on the last.
- **Play** plays the turns forward. Each turn is held for 500 ms, and then the animation into the next one plays, as in the Electron replay. Pause stops after the turn that runs. Playing ends by itself on the last turn, where Play is disabled.
- **The slider** previews the turn under its thumb while it is dragged, with at most one start every 250 ms, and shows the turn that it is let go on. It is disabled while playing.
- **Follow units** fits the camera to the visible units when it is turned on and after each turn that shows, gliding there over 0.45 seconds as an observer's fit does ([map-surface.md](map-surface.md), Camera). The replay does not move the camera otherwise. The toggle stays on across recordings until the program closes.
- **The grip** moves the panel inside the area between the top bar, the console and the window's edges. The place is also kept until the program closes, and is not saved.
- **Close recording** leaves the recording and shows the new-game screen with its choices kept.

A click on the map does nothing. Dragging and the wheel pan and zoom as in a match.

### Keyboard

- **P and Escape** leave the recording at once, like Close recording. An open popup or the Settings dialog takes Escape first.
- **In the turn field,** Enter or leaving the field goes to the turn. It takes digits only, up to nine, and a number that no recorded turn has is marked in red and goes nowhere. Escape gives back the turn on screen and does not leave. P types nothing, and the map's pan and turn keys do nothing. The field is disabled while playing.
- **With the slider focused,** Right and Up move it one turn later, and Left and Down one turn earlier. Page Up and Page Down move it a tenth of the recording, but at least one turn. Home goes to the first turn and End to the last. A held key goes on from the thumb while the turns behind it load. The arrow keys do not pan the map then.

## States

Showing a turn, loading a turn, playing (holding or animating) and stopping after this turn. The expanded row is open or closed, and starts closed. Follow units is on or off.

## Invariants

- The label, the top bar and the board name the same turn. While playing, the label and the top bar change when the animation into the turn starts, and so does the result. While the slider is dragged, the field already shows the turn under the thumb.
- A worker reads each turn and builds its board, its animation and the geometry of its sight lines. The main thread only draws them, and a turn that is not ready is waited for.
- The replay never calls the host and never rolls dice.
- A recording is opened read-only, read into memory and closed before the first picture, so it is never changed or kept locked.
- The prompts, the replies and the messages in a recording are never read, shown or logged, and neither is the file's path.

## Strategic and Tactical Differences

Strategic only. A battle shows as its result on the world map.

## Several Humans

None. Nobody plays in a replay, so it has no seat of its own. It shows the view of every side with no fog, also for a recording in which a person played. That person's seat only changes the sentence of the result.

## Related Documents

- [resolution-playback.md](resolution-playback.md), the animation that each turn plays
- [new-game-dialog.md](new-game-dialog.md), where a recording is chosen
- [top-bar.md](top-bar.md), which shows the turn and the sides
- [minimap.md](minimap.md)
- [../combat-rules-v4.md](../combat-rules-v4.md), the sight cues
- [../architecture-v1.md](../architecture-v1.md), What Each Project Holds So Far and Measured Frame Times
- [../devleopment-plan-godot-v2.md](../devleopment-plan-godot-v2.md), Milestone G4.5, which says how to film a match in both games

## Known Deviations

### The User's Decisions

- **The last position of a finished recording names the last turn played in the result and the top bar, and the panel keeps counting positions.** Electron stores the turn number the same way as the host: moved on after the last resolution, and not when the player ended the match. So a recording of a 20-turn match reads "Turn 20 · {date}" in its result and top bar on its last step, and the replay panel reads "Replay · Turn 21 of 21", because it counts the positions in the file. The reference names the turn after in the result and the top bar. In a finished match, the result and the top bar name the last turn played, while the weather icons, the hex tooltips and the selection panel still use the date of the turn after it. This is the user's decision.
- **A screen of its own.** The reference's replay lies over a loaded match, is turned on with P or in the game menu, and goes back to that match. The port does not load Electron matches, so a recording opens from the new-game screen, and P, Escape and the Close recording button leave to it at once, also while a turn loads.
- **Every side, always.** The reference shows an unfinished match with a human seat only as that person saw it. The port shows every side, and View as is locked to "All sides, no fog".
- **No battles beat by beat, no turn reports and no messages.** Recorded battles need a later milestone, and the others come with their own screens. The charts do work: C opens them over the replay ([charts-dialog.md](charts-dialog.md)), cut at the turn on screen, and they follow the slider. Only the facts of the recording's statistics, stances, postures, agreements, decisions and attacks are read. The terms and reasons of agreements are not read and never kept. The slider's tip is shorter for the same reason: "Drag to a turn. The map follows the thumb."

### Adapted for the Port

- **Open log folder.** The loading screen's failure also offers it, because a refusal is logged too. The reference has no log button.
- **A smaller result.** The reference shows its whole results screen. The port shows one panel over the map with the same standings, because the live match's result screen is the whole new-game panel. A tall result of six sides may reach below a small window, and the panel does not scroll.
- **A shorter wait between turns.** The reference reads the next turn only after the 500 ms hold and then prepares its map, which adds 0.3 to 0.5 s to each turn on the development machine. The port reads the next turn during the hold.
- **The digits-only field.** It drops any other character as it is typed, so the letter keys never reach the map or the recording. The reference accepts any text and marks it invalid.
- **No drag cancel.** Godot has no pointer cancel, so a drag of the slider's thumb cannot be given up.
- **No "Start the next turn" checkbox.** The reference keeps the checkbox of a watched match in view, waiting. No match waits behind a recording. Ready stays and is disabled, as in the reference.
- **No reduced-motion form.** The reference skips the panel's slide and the drawing-in of the sight lines when the system asks for reduced motion. The port has no setting for it yet.

### Readability on the Tilted, Lit Map

- **Ribbons and flat rings.** The sight lines are ribbons on the relief, and the rings lie on the ground, because the reference's flat overlay cannot lie on raised terrain.
- **Stronger line cores.** The colored core of a line fades along its length, in the reference from 0.45 to 0.05 opacity, or from 0.85 to 0.15 for a new contact. On the lit, colorful relief that left every seat's line gray-pink. The port uses 0.55 plus 0.45 of the reference's value. The casing, the widths and the rings keep the reference's numbers.
- **No zoom hides the sight lines.** The reference hides them with the units at far zoom. The port has no zoom that hides units.

## Open Questions

None.

## Code Entry Points

- **Godot:** `RecordingHost`, `RecordingLoader`, `RecordingPicker`, `ReplayScreen`, `ReplayPlayer`, `ReplayPanel`, `ReplaySeekRow`, `ReplayGrip` and `ReplayResultPanel` in `AgentWars.Godot/Replay`, and `SightLayer` in `AgentWars.Godot/Terrain`.
- **Rules:** `ReplaySequence`, `ReplayPanelModel`, `TurnEntry`, `SliderPreview`, `SliderKeys`, `ReplayFrames` and `SightMesh` in `AgentWars.Presentation/Replay`, and `SightLines` and `SightFrame` in `AgentWars.Presentation/Playback`.
- **The reader:** `MatchRecording`, `RecordingRows` and `RecordingMessages` in `AgentWars.Core/Recordings`.
