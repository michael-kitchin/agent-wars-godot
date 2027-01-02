# Replay Panel

The panel that plays the past of a running match or of an Electron recording, turns and battle beats in one timeline, on the 3D map.

## Purpose

Let the player watch a match that the Electron game recorded, in the port's look, so the two games can be compared on the same turns.

The replay computes nothing. It shows the boards and turn results that the file holds, with the same resolution playback as a live match, and adds the sight lines that the Electron replay draws.

Over a match, it lets the player look back at the turns and the battles already played, and leave to the present without having changed anything. Each stop on that timeline is a step: a turn of the world map, or a beat of a battle.

## Availability

Shown while a recording is open. The title screen's Watch a recording button ([title-screen.md](title-screen.md)), the new-game screen's "Watch a recording…" button ([new-game-dialog.md](new-game-dialog.md)) and the `recording=` launch option ([AGENTS.md](../../AGENTS.md), Running the Map) open one. A recording opens on its last step, or on the step of the turn that `recording-turn=` names.

### Over a Running Match

The P key and the game menu's Playback… turn replay on over a match that this client plays or watches ([game-menu.md](game-menu.md)). Both give the same answer, from `ReplayAvailability`, and a refusal shows as a toast:

| Sentence | When |
|---|---|
| "Replay is available once this turn finishes resolving." | A turn or beat is resolving, its playback runs, or this seat has pressed Ready for the open turn. While a battle opens, plays a beat or shows its result, and for a client that does not show the battle, the same sentence or the battle sentence applies |
| "Playback is available again once this battle ends." | A tactical battle is open and this client does not show it |
| "This match has no recorded steps to replay yet." | The host has recorded no step yet |
| "That step could not be loaded." | The list or a step could not be read |
| "This match's history is too long to replay." | The history passes 100,000 steps or 10,000 runs of them. It is refused whole and never cut short |
| "Claim a seat first." | This client has neither a seat nor the right to see every side |

P does nothing while the new-game screen lies over a running match, while an end dialog, the Settings dialog or a question is open, or while a text field has the keys. Over a finished match P works on the result screen. The panel is the same as for a recording, without the Close recording button: P, Escape and unchecking Playback… leave.

From the world map, replay opens on the newest turn, and inside a battle on the beat on screen (`OpeningStep`). The newest turn is not always the last step. After a battle from a map marker has ended in the turn that is still open, P opens on that turn's own step, and the battle's beats come after it.

The panel sits where the selection panel does. The steps come from the host: a seat sees each step as it saw it, with its own fog, and an observer sees every side, with the sight lines. A step never reaches another client. The list of steps is read once, when replay opens, so steps that the match adds meanwhile show the next time. [The Timeline](#the-timeline) says which steps there are.

While replay is on, the live match waits and nothing in it changes the picture:

- A turn that resolves meanwhile, through the turn timer or an AI-only battle, is queued and plays after the leave. So does the end of the match.
- The automatic "Start the next turn" waits, Ready is disabled, and the map gives no order and selects nothing. The selection is cleared when replay starts and put back when it ends, without the units that no longer exist, as the reference does. The commander cards ignore presses and the Orders tab is off while replay is on, and a console that showed Orders moves to Command and goes back to Orders when replay ends, folded or unfolded as it is. Order lines and drafts are hidden, and so are the build entries and the battle markers.
- A battle offer or a battle that begins is kept and handed on after the leave, in its order.
- The chat panel stays closed, and what the commanders say meanwhile is filed in Reports as usual. [Updates and Messages](#updates-and-messages) says what the steps themselves show.
- The top bar, the console and the minimap show the turn on screen. The top bar's readouts are the seat's own, as on the live bar, and only a viewer of every side sees Production and Forces summed over the sides still in. The charts are cut at that turn, which for a beat is the turn of its battle, and follow the slider. Hex tips belong to the map on screen: the world map's on a turn step and the battle's on a beat.

Leaving draws the newest live view again, with the drafts of the live turn as they were, and everything that waited goes on.

### Updates and Messages

While replay is on over a match, the map toast shows each step's update, and the commanders' message window opens on the lines of that turn, or of that battle and beat, which this seat already received. Neither files an entry or marks a line read. A recording of the Electron game shows neither.

- **A player's turn step** shows the player's own update.
- **A turn step of every side,** an observer's or one of a finished match, shows one update with every side's losses and damage under the side names, whatever View as says, because Playback draws every side.
- **A beat's update** is the losses of the beat that led to it, so the first beat of a battle has none of its own.
- **The step after a battle's last beat** also shows how the battle ended, before the step's own update: the result sentence ("You win!", "You lose." or "All units destroyed." for a party, and the watcher's sentence for anyone else) and the last beat's losses, under titles that start with "Battle".
- **A last beat that is also the last step,** because the battle ended in the open turn or ended the match, shows how the battle ended after its own update.
- **A battle that was left** has no resolved last beat, so it adds nothing.
- **Not repeated:** the live client's Battle summary, knockout notices and lines about units destroyed in a battle.
- **The first step** of the timeline has no turn before it, so it shows no update, and its window opens only when commanders had spoken on that turn. A turn that recorded no reports shows no update either.

Each step replaces the toast and the window of the step before, and leaving closes both. A toast or a window that was on screen when P was pressed closes with the first step and does not come back after leaving. The text of an update or of a commander's message stays in the Reports tab. An update or a message that arrives while replay is on waits, and shows after the leave.

### The Timeline

The timeline holds every turn of the world map and every recorded beat of every battle, in the order in which they showed on screen.

- **Order.** A battle picked after Ready comes before the new turn's map, and a battle started from a map marker comes after that turn's map. A battle's opening position is its first beat. The map after a battle from a marker is not a step of its own: it shows as the start of the next turn.
- **Count.** Thirty turns with battles of 10 and 20 beats give 60 steps. A battle that ended on beat N adds N steps, and an open one adds one more for the beat on its board.
- **Who sees which battle.** A seat's timeline holds every beat of a battle that its side fought in, and for any other battle the beats during which its side could see the battle's hex, whether or not its player watched. A battle out of sight is neither shown nor counted, and a request for one of its beats gets the same refusal as a request for a step that does not exist. A viewer of every side, and the replay of a finished match, hold every battle.
- **Person and seat.** The history follows the seat, so a person who takes over a seat sees the history of that seat.
- **Skipped beats.** A beat that has no frame of its own is not a step. Older match files have such beats, from battles played while AI sides still planned.

A recording of the Electron game has the same timeline, ordered by the rows of its file, with every battle and every side:

- **Boards and beats.** The boards, the moves, the shots and the dice come from the recording's all-sides snapshots and beat results. The Electron game had no step losses, so no unit of a recorded battle has any.
- **A fought-out battle.** The extra frame that the recording holds after the last beat of a finished battle is the board after that beat and not a step. A beat with no recorded result shows without an animation.
- **A turn before a battle.** The step of a turn that a battle follows shows the map as it was when that battle began.
- **A battle that cannot be read,** because it is damaged, starts past its first beat, misses a beat, does not fit the map or is larger than what is left of the recording's size limit, is left out whole. Its turn shows as it would with no battle, one line goes to the log, and the recording is not refused.

### Moving Between the Maps

A step of a battle shows on a battle scene of its own, drawn over the world map: the battle's header with its beat number, the force bar and the phase (Tactical resolution while the beat plays, Tactical planning otherwise), its weather and its hex tips. The header has no Exit Battle button. The dice and movement that lead into a step play only with Play; the buttons, the keys and a typed number show the step at once.

- **Glide.** Between the world map and a battle, and from one battle to another, the camera makes the live battle's glide, in both directions, for Play, the buttons, the keys and a typed step.
- **No glide.** A drag of the slider switches maps at once, and so does Reduce motion. Letting go of the slider on a step of another map runs the glide.
- **Order with Play.** A battle's last beat plays before the world map returns, and the header keeps that beat's number after it has played. A turn that leads into a battle plays its sight lines, dice and movement first.
- **A newer step** asked for while a glide, a scene load or a beat runs takes over from what is on screen.
- **A scene that cannot be made** ends playing and stays on the last step that showed, with "That step could not be loaded.".

### Inside a Battle

P and Playback… inside a battle open the same timeline, on the beat that is on screen.

- **Who.** Any client that shows the battle: a party, and a watcher or observer whose seat sees the hex, each through its own fog. A client that does not show the battle (its scene is not on screen, for example because it is held behind the Watch banner) keeps the sentence "Playback is available again once this battle ends.".
- **When.** Not while the battle opens, plays a beat or shows its result, while updates wait, or after this client pressed Ready for the beat on screen: the sentence is the busy one above.
- **The live battle** is hidden and stopped while replay is on, and comes back with its camera, its selection and its drafted orders. Replay draws past beats on a scene of its own. It goes off screen only when the past scene is ready, so a scene that cannot be made leaves the battle as it was. While that scene loads, Exit Battle and the order input take no presses.
- **The world map** shows from where the camera stood before the battle, because the battle's own camera is close on its hex.
- **Beat time.** The client still sends a player's drafted orders when the beat's time runs out during replay.
- **Held updates.** A beat, a battle offer or a result that arrives meanwhile waits and plays after the leave, in its order. A battle that ends under replay does not close it.
- **Escape** leaves replay only. The same press does not leave a watched battle.

### Over a Finished Match

When the match is over, the host serves no more requests. The computer that hosted it, or that played it alone, still holds the match file, and replay then reads it there: P and Playback… work as before, and the steps show every side with no fog and every battle of the match, as the reference shows a finished match to everyone. Replay opens on the last step, which may be a battle's beat. A match that was loaded from a saved file that was finished replays the same way, so a finished match that was saved and loaded again can be watched. A replay of the running match that is on when the match ends closes with "The match is over, so the replay was closed. Press P to replay the finished match.", because the host answers no more steps; the host or solo player presses P to read the file, and a guest is told the sentence above.

- **The result screen** (the new-game panel in its result state) shows on the last step only, and replay opens on that step with the screen as the player left it. The result shows by the step's place, not its turn. An earlier step hides the screen without closing it, so that the map shows, and the last step shows it again. In a match between computers, the strip with New match under the result hides with it. Leaving shows it as it was. The panel of the replay takes the pointer on every step.
- **Save game…** stays enabled on every step. Save game…, Load game… and New game… leave replay first and then run, as in the reference.
- **A guest** of a match between computers has no file, so Playback… is disabled with "The replay of a finished match is available on the computer that hosted it."
- **The last step** is the frame that the end of the match wrote, so its top bar and result name the last turn played while the panel counts positions, as for a recording (The User's Decisions).

## Information Displayed

- **The panel** sits at the map's bottom left, 12 px in from the left edge and the bottom, and is 440 px wide. From the left it has an expand button, a Follow units toggle, the label, Rewind, Step back, Step forward, Play (Pause while playing) and Fast forward. The label reads "Replay · Step N of M", with the place of the step on screen, counted from 1, and the number of steps. A step is a turn or a battle beat. The names and tips of the panel say step: "Rewind to the first step" ("Go to the first step."), "Step back" ("Go back one step."), "Step forward" ("Go forward one step."), "Fast forward to the last step" ("Go to the last step."), "Play the steps forward with their animations." and, while playing, "Stop after this step.". The top bar and the battle header keep saying turn and beat.
- **Close recording** is a button above the panel.
- **The expanded row** has a field for a step number ("Type a step number and press Enter to go to that step.") and a slider with one stop for each step ("Drag to a step. The map follows the thumb."). The expand button slides it open over 150 ms.
- **A grip,** a block of dots in the panel's top right corner, moves the panel and Close recording together.
- **The sight lines** are the first stage of an animation into a turn. One line goes from each seat's unit to a unit of another seat that it could see, in the seat's color with a white casing under it. It is drawn in from the spotter in 0.3 s, holds for 0.9 s and fades in 0.3 s. A new contact also has a ring that grows around the spotted hex. The lines follow the relief. The Match tab of Settings shows the recording's own Sight cues option, and On when the recording has none.
- **The result** shows on the last step of a match that ended, also when that step is a beat of a battle. It is a panel under the top bar, 12 px from the left edge and 408 px wide, with "Match over", the winner's numbered flag and the heading of the live match's result screen: "N. America wins.", "No side won.", or "You placed 2nd of 4." when a person played the match. The panel has no button and no backdrop, so the map still pans and zooms. The minimap is hidden while it shows.
  - **Below the heading** come the muted date line, the result line and the standings of the live match's result screen ([new-game-dialog.md](new-game-dialog.md), Result state): one row for each side and "Model cost this match".
  - **Each AI side's commander line** is read from the recording's own seats: the model's ID as recorded, the effort, the consultations, the thinking time and the cost, and what a Random doctrine drew, with no doctrine part when the recording holds none. A side with no model reads "No model · standing orders only", as in the reference, because the Electron game ran standing orders for it; a side with no commander record has no commander line.
  - **A field that is missing,** negative, of the wrong kind or out of range counts as 0 or as missing, and never refuses the recording.
- **A toast** over the map, "That step could not be loaded.", shows when a step cannot be read. The replay stays on the step that it showed.

A side's nickname, cleaned by the game's own rule, is the only text of a recording that reaches the screen.

### Files That Are Refused

A file that cannot be watched shows one sentence on the loading screen, with Open log folder and Back. The sentences are in `RecordingMessages`, and none of them names the file:

| Sentence | When |
|---|---|
| "The file could not be opened." | It is missing, or may not be read |
| "This file is not an Agent Wars recording." | Any other kind of file |
| "This file is a saved match of this version of Agent Wars. Open it with Load game." | A match file of the port |
| "This recording comes from a newer version of Agent Wars and cannot be read." | Its format version is above 26, the one that Electron 3.10.3 writes |
| "This match has no recorded turns to replay yet." | It holds no turn |
| "This recording is open in another program. Close it there and try again." | Another program has locked it |
| "This recording was not saved completely. Open it once in the Electron game, then try again." | It needs a repair or has a write-ahead log, and opening it would change files |
| "This recording is too large to watch." | More than 5,000 turns, more than 512 MiB of packed turns, or a last turn that unpacks to more than 64 MiB |
| "This recording needs the map {name}, which is not installed." | The map's packs are missing. An unknown map gives "This recording needs a map that is not installed." |
| "This recording does not fit the installed map {name}." | It names hexes or homes that the installed map lacks |
| "This recording is damaged and cannot be watched." | Anything else that cannot be read |

A damaged turn in the middle does not stop the rest. The replay shows the toast for it, and the slider, the field and Fast forward go past it. A damaged battle is left out ([The Timeline](#the-timeline)).

## Inputs and Responses

### Mouse

- **Step back, Step forward, Rewind and Fast forward** show a step at once, with no animation. They are disabled while playing and while a step loads. Rewind and Step back are also disabled on the first step, and Step forward and Fast forward on the last.
- **Play** plays the steps forward. Each step is held for 500 ms, and then the way into the next one runs: its animation, and any glide between the maps. A step that puts up an update or messages stays at least 3 seconds before the next one, its own way in included, so that they can be read. Pause stops after the step that runs. Playing ends by itself on the last step, where Play is disabled. The animation into a turn of a recording is the Electron replay's. When the last step is the last beat of a battle that ended, Play then shows how that beat was fought, and stops on the board after it. Going to the step without Play shows the board before it.
- **The slider** previews the step under its thumb while it is dragged, with at most one start every 250 ms, and shows the step that it is let go on. It is disabled while playing.
- **Follow units** fits the camera to the visible units, or on a beat to the battle's units, when it is turned on and after each step that shows, gliding there over 0.45 seconds as an observer's fit does ([map-surface.md](map-surface.md), Camera). The replay does not move the camera otherwise, except to glide between the maps. The toggle is one setting for recordings and matches, and stays as it is until the program closes.
- **The grip** moves the panel inside the area between the top bar, the console and the window's edges. The place is also kept until the program closes, and is not saved.
- **Close recording** leaves the recording and shows the new-game screen with its choices kept.

A click on the map does nothing. Dragging and the wheel pan and zoom as in a match.

### Keyboard

- **P and Escape** leave the recording at once, like Close recording. An open popup or the Settings dialog takes Escape first. Over a match, P also turns replay on, and leaves it again.
- **In the step field,** Enter or leaving the field goes to the step. It takes digits only, up to nine, and a number below 1 or past the last step is marked in red and goes nowhere. Escape gives back the step on screen and does not leave. P types nothing, and the map's pan and turn keys do nothing. The field is disabled while playing.
- **With the slider focused,** Right and Up move it one step later, and Left and Down one step earlier. Page Up and Page Down move it a tenth of the timeline, but at least one step. Home goes to the first step and End to the last. A held key goes on from the thumb while the steps behind it load. The arrow keys do not pan the map then.

## States

Showing a step, loading a step, playing (holding or animating) and stopping after this step. The expanded row is open or closed, and starts closed. Follow units is on or off.

## Invariants

- The label, the top bar and the board name the same step and its turn. While playing, the label and the top bar change when the animation into the turn starts, and so does the result. While the slider is dragged, the field already shows the step under the thumb.
- A worker reads each step and builds its board, its animation and the geometry of its sight lines. The main thread only draws them, and a step that is not ready is waited for.
- The replay of a recording never calls the host and never rolls dice. The replay over a match asks the host only for the list of steps and for recorded steps, one request at a time, and never changes the match.
- The replay never moves or changes a live battle's camera, selection or drafts.
- A recording is opened read-only, read into memory and closed before the first picture, so it is never changed or kept locked.
- The prompts, the replies and the messages in a recording are never read, shown or logged, and neither is the file's path.

## Strategic and Tactical Differences

One timeline holds both levels, over a match and for a recording, and a step's level follows from the step: a turn shows on the world map and a beat on a battle scene. The reference replays one level at a time.

## Several Humans

A recording has none. Nobody plays in a replay of a recording, so it has no seat of its own. It shows the view of every side with no fog, also for a recording in which a person played. That person's seat only changes the sentence of the result.

Over a running match, every seat replays as it saw the match, with its own fog and the battles that it could see, and an observer, or a player who may see every side, sees every side. The host cuts each step for the asking client and answers no other client. A client with a request in flight that asks again is told "Wait for the step that is loading.", which the player never meets because the client sends one request at a time.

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

- **One timeline for turns and battles.** The reference replays the world map's turns outside a battle and the battle's beats inside one. Here one timeline holds both, the panel counts and names steps where the reference says turn, and the camera glides between the maps. This is the user's decision, as are the rules under [The Timeline](#the-timeline) for the order of the steps and for who sees which battle.
- **The last position of a finished recording names the last turn played in the result and the top bar, and the panel keeps counting positions.** Electron stores the turn number the same way as the host: moved on after the last resolution, and not when the player ended the match. So a recording of a 20-turn match reads "Turn 20 · {date}" in its result and top bar on its last step, and the replay panel reads "Replay · Step 21 of 21" when it has no battles, because it counts the steps in the file. The reference names the turn after in the result and the top bar. In a finished match, the result and the top bar name the last turn played, while the weather icons, the hex tooltips and the selection panel still use the date of the turn after it. This is the user's decision.
- **A screen of its own.** The reference's replay lies over a loaded match, is turned on with P or in the game menu, and goes back to that match. The port does not load Electron matches, so a recording opens from the new-game screen, and P, Escape and the Close recording button leave to it at once, also while a turn loads.
- **Every side, always.** The reference shows an unfinished match with a human seat only as that person saw it. The port shows every side, and View as is locked to "All sides, no fog".
- **No turn reports and no messages in the replay of an Electron recording.** The user chose to keep the update toast and the message window to the replay of a match played in this game (below). A recording holds facts only. The charts do work: C opens them over the replay ([charts-dialog.md](charts-dialog.md)), cut at the turn on screen, and they follow the slider. Only the facts of the recording's statistics, stances, postures, agreements, decisions and attacks are read. The terms and reasons of agreements are not read and never kept. The slider's tip is shorter for the same reason: "Drag to a step. The map follows the thumb."

### Over a Running Match

- **Beats that have no frame of their own are skipped.** In older match files, a beat played while AI sides still planned was written under the step of the planning base. The replay lists only the beats that have a frame, and the slider may jump over a beat number.
- **A guest cannot replay after the end.** The reference's one computer holds the match. Here the match file stays on the computer that hosted the match, and the host serves no replay after the end, by the user's decision.
- **No Close button.** The reference has none either. The panel stands over the map at the selection panel's place, 12 px from the left edge and the bottom, and the player can move it by its grip.

### Adapted for the Port

- **Open log folder.** The loading screen's failure also offers it, because a refusal is logged too. The reference has no log button.
- **A smaller result.** The reference shows its whole results screen. The port shows one panel over the map with the same standings, because the live match's result screen is the whole new-game panel. A tall result of six sides scrolls in the height that the window leaves below the top bar.
- **A shorter wait between turns.** The reference reads the next turn only after the 500 ms hold and then prepares its map, which adds 0.3 to 0.5 s to each turn on the development machine. The port reads the next turn during the hold.
- **The digits-only field.** It drops any other character as it is typed, so the letter keys never reach the map or the recording. The reference accepts any text and marks it invalid.
- **No drag cancel.** Godot has no pointer cancel, so a drag of the slider's thumb cannot be given up.
- **No "Start the next turn" checkbox.** The reference keeps the checkbox of a watched match in view, waiting. No match waits behind a recording. Ready stays and is disabled, as in the reference.

### Readability on the Tilted, Lit Map

- **Ribbons and flat rings.** The sight lines are ribbons on the relief, and the rings lie on the ground, because the reference's flat overlay cannot lie on raised terrain.
- **Stronger line cores.** The colored core of a line fades along its length, in the reference from 0.45 to 0.05 opacity, or from 0.85 to 0.15 for a new contact. On the lit, colorful relief that left every seat's line gray-pink. The port uses 0.55 plus 0.45 of the reference's value. The casing, the widths and the rings keep the reference's numbers.
- **No zoom hides the sight lines.** The reference hides them with the units at far zoom. The port has no zoom that hides units.

## Open Questions

None.

## Code Entry Points

- **Godot:** `RecordingHost`, `RecordingLoader`, `RecordingPicker`, `ReplayScreen`, `ReplayPlayer`, `ReplayPanel`, `ReplayPanelLinks`, `ReplaySeekRow`, `ReplayGrip` and `ReplayResultPanel` in `AgentWars.Godot/Replay`; `StepDirector`, `PastBattleStage` and `PastBattleDressing` there for the moves between the maps and the past battle scenes; `LiveReplay`, `ReplayOverBattle`, `LiveView`, `HostReplaySource`, `FileReplaySource`, `ReplayStepFrames` and `ReplayDialogs` in `AgentWars.Godot/Play` for the replay over a match; `BattlePause` in `AgentWars.Godot/Battles` for a live battle under it; and `SightLayer` and `MapViewpoint` in `AgentWars.Godot/Terrain`.
- **Rules:** `ReplaySequence`, `ReplayPanelModel`, `ReplayAvailability`, `ReplayRequestCounter`, `StepEntry`, `StepPlans`, `OpeningStep`, `SliderPreview`, `SliderKeys`, `ReplayFrames`, `ReplayFrameBuilder`, `BattleFrame`, `BattleEndFrame`, `ReplayEnding` and `SightMesh` in `AgentWars.Presentation/Replay`, `SightLines` and `SightFrame` in `AgentWars.Presentation/Playback`, and `TimelineStep`, `TimelineOrder` and `TimelineRuns` in `AgentWars.Core/Timelines`.
- **The host:** `ReplayTimeline`, `ReplaySteps`, `BattleSightIndex`, `MatchFileAccess` and `ReplayRequests` in `AgentWars.Host`, which list and cut the steps for the asking seat.
- **The reader:** `MatchRecording`, `RecordingRows`, `RecordedBattleRows`, `RecordedBattles`, `RecordedBattleViews`, `RecordedBeatPlaybacks` and `RecordingMessages` in `AgentWars.Core/Recordings`.
