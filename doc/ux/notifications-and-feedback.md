# Notifications and Feedback

Every way the client tells the player something.

## Purpose

List the feedback channels, say which exist, and say what each is used for, so a message is not shown in two places or none.

## Availability

The map toast, the Reports tab and the stack callout are built. A turn's summary (with the sentence about fights the seat did not see, and, for an observer of every side, one summary of the whole map) and a knockout notice are informational toasts, and each is also filed in the Reports tab ([reports-tab.md](reports-tab.md)). The replay of a recording uses the map toast for "That step could not be loaded." ([replay-panel.md](replay-panel.md)). The commander message window, the hex, control and Bonuses tooltips, the chimes and the banners of a match between computers are built too.

## Information Displayed

### Channels

| Channel | Used for | Lifetime | Built |
|---|---|---|---|
| Map toast | Refused orders and errors, and the informational toasts: a turn's summary and a knockout notice | Until dismissed, or 24 seconds (the reference's `TOAST_DURATION_MS`). A new toast replaces the old one and restarts the time | Yes |
| Reports tab | A copy of every informational toast and one entry per commander dispatch | The match | Yes, for the toasts. Each commander's words of a turn are filed there as one Message entry |
| Commander message toast | A commander's messages and strategy, one tab per seat | 24 seconds from the newest words, or until dismissed | Yes. See [Commander Message Window](#commander-message-window) |
| Banner | Connection and waiting events of a match with several humans | While the condition lasts | Yes. See [match-banners.md](match-banners.md). Only the one for a player who lost the connection is also filed in Reports, once |
| Hex tooltip | The hex readout | While the pointer rests | Yes. See [hex-tooltips.md](hex-tooltips.md) |
| Control tip | Why a control exists and what it takes | While the pointer rests | Yes. See [control-tooltips.md](control-tooltips.md) |
| Bonuses tooltip | A unit's birth bonuses | While the pointer rests | Yes. See [stack-callout.md](stack-callout.md) |
| Stack callout | The units in a hex | Until closed | Yes. See [stack-callout.md](stack-callout.md) |
| Chimes | One when Ready becomes usable and two at the end of a match | Instant | Yes. Settings turns each on or off ([settings.md](settings.md)) |

### Commander Message Window

An AI commander's words show in a window at the top of the map, left of the console, as Electron's AI strategy toast does (`commanderMessageTabsUi.ts`). It has one tab for each AI side in side order, each with the side's number flag and name. A tab is off until its commander says something or the reason that it said nothing is known. The chosen tab shows Messages, then Strategy. Messages holds the broadcast in italics after the megaphone, then one line for each message the commander wrote, with a bold arrow, the recipient's flag and name, in side order. The arrow, the flag and the first line of text are centred on one another, as are the megaphone and the broadcast's first line. Strategy holds the note. A silent tab shows one line, such as "Knocked out on turn 5.", "No reply in time on turn 4, so its standing orders ran instead." or "No new consult was required, so its standing orders still apply."

- The window opens when words arrive, stays 24 seconds from the newest words, and each new words restart that time and choose their tab. A click on an enabled tab does the same. The close button, or the time, shuts it, and the next words build the tabs again.
- It never opens while a turn is played back, and waits for the end.
- In a replay of the match it opens on the words of each step. Words that arrive meanwhile wait until the replay is left, and a window or toast that was open when the replay started does not come back. A replay of an Electron recording has no window ([replay-panel.md](replay-panel.md), Updates and Messages).
- It is as wide as the reference's message band: a third of the map, or the room beside the minimap when that is wider, and never narrower than its tab row, inside 12 px of each map edge (`ChatPanelSize.MessageBandWidth`). The chat panel takes the same band.
- It has no field to write in. Writing is the chat panel ([chat-panel.md](chat-panel.md)).
- Every text is plain text: BBCode, HTML and placeholders show as typed. A side code such as `h1` or `a2` that stands alone becomes the side's name, and a unit ID or a hex code is left alone (`SideCodeText`).
- A long note scrolls inside the window, which is never more than 40 percent of the map high, and nothing is cut.
- The window opens at the size of its text. Its text is laid out at the final width before the first frame, so it never opens taller and then shrinks.

### The Map Toast

With step losses on, a turn's toast also lists, under each side, the units that were damaged or worn by weather, and in Updates the viewer's repaired units, as the Reports tab does ([reports-tab.md](reports-tab.md)). In the replay of the running match an observer's turn step shows the same toast with every side ([replay-panel.md](replay-panel.md)).

It sits at the lower right of the map beside the console, 12 px in from the right and bottom edges, as in the reference. It is a third of that map wide, at least 62 px high and at most 40% of the window's height, past which it scrolls. It uses the panel color and the normal text color of [../ui-style-guide.md](../ui-style-guide.md), at 12 px. An error has a light-red border (`#f0a8a8`), and any other message the normal one. The body is the message text with a dismiss control (×).

The chat panel ([chat-panel.md](chat-panel.md)), which uses the same corner, hides while the toast shows.

The band at the top of the map is the place of the commander message toast, not of this one.

The text of a refused order is the reason that the core's rules or the host gave, in one sentence. A refusal from the host reads the same as a refusal from the client's own check.

### Dialogs

The knocked-out dialog ([modes-and-transitions.md](modes-and-transitions.md)) has the reference's modal measures, which [../ui-style-guide.md](../ui-style-guide.md) lists under Dialogs.

### The Problem Notice

The first time something unexpected goes wrong in a run, a small panel shows at the top center, below the top bar. It says "Something went wrong. The log has the details." and has two buttons, "Open log folder" and "Close". What counts is an error that the engine or a script raised and that nothing handled, which includes an exception that a callback threw. A background task that failed with nothing looking at it is logged but does not count, because it can surface long after its cause. A failure that the code caught and handled has its own screen where one is needed, and does not count. The notice shows once per run, however many errors follow, and does not block the map or take focus, so keys still reach it. It is left out when a picture or a measurement is made, so those stay comparable. The error is logged either way.

### Machine Work

Machine work that can reasonably take 10 seconds or more shows a progress bar where the work happens. The bar turns into a flowing stripe when progress cannot be measured, or when it has not moved for 5 seconds. Machine work that takes more than 2 seconds and has no bar shows a spinner where the work happens. Quicker work shows nothing. Under reduced motion the stripe and the spinner pulse slowly in place. Waits on AI commanders and on people are not machine work and keep what they show, such as the ready counts. `ProgressLook` holds the rule, and `WorkBar` and `WorkSpinner` draw it.

The loading screen's indicator is a bar with no delay, because the screen is given over to the wait. It moves through the steps of the load with weights taken from the times that the client's log records (`LoadSteps`), and flows when a step takes longer than 5 seconds, because the steps report no amounts inside themselves. A step that the weights do not know leaves the bar flowing.

The [startup splash](title-screen.md)'s bar is also shown from the first frame, without the 2 second rule, because the splash is itself the waiting screen. It is determinate: it moves through the steps of the startup work by the expected time of each (`SplashProgress`), slows but keeps moving toward nine tenths of a step that runs long, and never turns into a stripe.

#### Inventory of Machine Work

The times are estimates from the code, the sizes of what is read, and the times that the client's log records, on the development machine (a global map takes about 11 seconds from request to drawn, and Western Europe about 5). Work that touches the network, or whose size grows with the map or the match, counts as able to pass 2 seconds.

| Work | Can pass | Shows |
|---|---|---|
| A new match's map load (`MatchStarter`, `MapLoader`) | 10 s (global) | A bar on the loading screen, built |
| A saved game, Continue, a recording and a joined match's map (`SavedMatchStarter`, `RecordingLoader`, `JoinedMapLoad`) | 10 s | The same bar, built |
| The model list (`ModelList`, over the network) | 2 s | A spinner beside the refresh button of the commander popover, built, with its "Loading models…" note kept |
| The startup splash (`StartupSplash`): the map read and the title screen's map | 10 s | The splash's bar, built |
| A start on the preloaded global map (`StartCurtain`) | 2 s | A still picture of the map with a 16 px spinner at the bottom left from 2 seconds on, built |
| The title screen's faint map (`TitleBackdrop`), when the screen is returned to | 10 s (global), decorative | A 16 px spinner at the end of the footer, built. It takes no mouse and shows nothing when the load fails |
| The new-game preview's map (`LobbyPreview`) | 10 s (global) | The map's name on the dark ground, kept, with a 300 by 10 px flowing bar under it from 2 seconds on, built. The name and the bar stand together in the middle of the map's whole area under the top bar, which the setup panel floats over (`LobbyPreviewPlace`) |
| Signing in to a host (`JoinFlow`, over the network) | 10 s | The step text, kept, with a 300 by 10 px flowing bar under it from 2 seconds on while it connects, signs in or reconnects, built. The bar is centered under the step text across the form |
| Opening a battle (`BattleLoading`, `BattleLoader`) | 2 s | A 32 px spinner in the middle of the visible map, between the window's left edge and the console and under the top bar, built |
| The map's lines and names (`MapDetails`, a worker after the map shows) | 10 s (global) | A flowing bar, 240 by 10 px, in the middle of the visible map, across and up and down (`WorkPlacement`), built. It shows only while the first read of the packs runs, and not for the quick recomputation after a camera move |
| Recoloring the map after a palette pick, and applying a MAP EFFECTS row (`MapScene.Repaint`, `ApplySwitches`) | Under 2 s | Nothing. Each change logs its milliseconds as `Palette change repainted` or `Map effect change applied`, so a slow machine shows in the log. Add a spinner if a timing passes 2 seconds |
| The minimap's picture (`MinimapPainter`) | Under 2 s | Nothing, and it stays so |
| Save game… (`SaveGameFlow`, a file copy) | Under 2 s | Nothing, and it stays so |
| Load game…'s list of saved matches (`SavedMatchFiles`) | Under 2 s | Nothing, and it stays so |
| Hosting a lobby (`HostedLobbyOpener`, `HostDoor`) | 2 s | The loading screen's bar when a saved match loads, and nothing otherwise |

## Inputs and Responses

### Mouse

- A click on the dismiss control hides the toast and cancels its timer. The dismiss control of the map toast and of the commanders' message window is the 20 px square, filled and outlined close button of the unit and build pop-ups (`MapToast.PopupClose`), at the owner's request (December 24, 2026).
- A report toast lays out its sections as the reference's `appendMapToastMessageBody` does: each title in bold and ending with a colon, and each line as a `•` bullet, indented under its title. Its titles and lines take the message window's type, 13 px and 12 px, and its sections are as far apart as the window's, 4 px (`MessageTypeLook`). The Reports tab keeps its plain layout, as the reference's does.
- A click on the toast stays on the toast. The wheel still zooms the map, unless the toast can scroll in that direction.
- The commanders' message window and the map toast close together, as the reference's `hidePlanningChromeToasts` does, when the selected units change, when aiming with a ranged, air or missile order begins, when the build popup or the hire panel opens, and when a battle opens. A new line still opens the window later.

### Keyboard

None.

### Other

- A new toast replaces the previous one.
- A toast opens at the size of its text. Its text is laid out at the final width before the first frame, so it never opens taller and then shrinks.
- A `RequestRefused` update from the host shows its text as an error toast.
- When the connection to the host ends by an error, one sentence says so.

## States

- Hidden: the start state, and the state after dismiss or after the time ends.
- Visible: a message is showing. A newer message replaces its body and restarts the time.

## Invariants

- Errors show on the map toast only.
- A toast always hides after its time unless a newer one replaced it.
- A toast takes no input except its own control, and never blocks a click elsewhere.
- The client never logs a whole view or a whole message, and no toast shows what the seat cannot know.

## Strategic and Tactical Differences

In a battle, every viewer, a player who fights, an observer or a player who watches another battle, gets a toast with each beat's losses by cause, as the reference does, when the beat had any. With step losses on, the toast also has a "Damaged: …" line under each side for the sub-units that were hit and still stand, so a beat that only damaged has a toast too. An observer reads every side under its name. A player who fights also gets these as toasts:

- the host's reason for refusing a beat, a cargo edit or the start of a battle;
- "Could not exit tactical battle." when the host refuses Exit Battle;
- the battle summary, after the player's own Exit Battle.

The beat losses and the summary are also filed in Reports ([reports-tab.md](reports-tab.md)). After the battle, the toast "AI planning is still running. Ready will unlock when it finishes." shows while the automatic Ready waits ([modes-and-transitions.md](modes-and-transitions.md)).

## Several Humans

A toast only ever tells this seat about this seat's own orders and what it saw. Another seat's refusal is never shown here.

## Related Documents

- [order-lifecycle.md](order-lifecycle.md)
- [modes-and-transitions.md](modes-and-transitions.md)
- [../ui-style-guide.md](../ui-style-guide.md)
- [../ux-specification.md](../ux-specification.md)

## Known Deviations

- **The lines about damaged, worn and repaired units** are not in the reference, which has no step losses. The user asked for them ([reports-tab.md](reports-tab.md)).
- **A report toast is spaced and sized as the message window is.** The reference leaves a blank line before each section and gives the toast sizes of its own, and the port matches the message window, by the owner's request of December 25, 2026.
- **The arrow of a message line is bold.** The reference writes it as plain text before the flag, and the port draws it bold, by the owner's request of December 25, 2026.
- **The problem notice has no counterpart in the reference.** The reference shows no notice of its own for an error, and a player of the port is sent to a log file instead.
- **After an error ends the match,** the client opens a dialog, "The match stopped", with the text "An error ended this match, and it cannot go on. The log has the details." and two buttons. "Open log folder" shows the folder of the log in the system's file manager and leaves the dialog open, and "New game" returns to the new-game screen. A solo player, and the player who hosts a network match, read it also when the error came from the host's own session, because the match runs in the player's process and the log is theirs. A guest of a network match reads the sentence of the goodbye instead ("An error on the host ended the match.", [match-banners.md](match-banners.md), Connection Ends). The reference has no such dialog and no log button.
- **The knocked-out dialog says "Leave"** where the reference says "End game", by the user's decision, because the match may go on for others.
- **How these were checked.** The toast and the knocked-out dialog were compared with the reference's style sheets, and not side by side with the running Electron game.
- **Chimes.** `ReadyChime` in `AgentWars.Presentation` decides, `ChimePlayer` plays at the saved volume. A player who takes Ready back hears nothing when Ready is usable again. An agent cannot hear them, so the sound itself was never judged by ear.
- **Banners and the chimes are new.** Banners are for several humans, and the user chose the chimes.
- **Informational toasts.** A turn's summary shows on the toast after its playback ends, with a steel border, and is filed once for each turn. It is built from the viewing seat's own report, so it has the lines that report holds ([reports-tab.md](reports-tab.md), Known Deviations). A turn that changed nothing shows nothing. A knockout notice and a summary share one toast.
- **Other channels.** The others come later.
- **A built-in commander's tab stays off.** The reference's no-model line, "No commander model is set.", shows only for a seat whose setup names a model that is not running, such as one with no key set, by the user's rule. A seat left to the built-in commander shows nothing new. The line for a failed consult is not produced, because the host has no such state. The sentences for a knocked-out side, a time-out, standing orders, "Not in this battle." and "No units left in this battle." are used.
- **"Not in this battle." follows the open battle's parties.** While a battle is open, the tab of an AI seat that is not one of its two parties reads it. The reference decides it from the host's status rows, which look at the opposing party's latest consultation. The client's rule is the simpler form of it.
- **"No units left in this battle."** shows for a party that has no unit that can act, which the host reports while a battle consultation starts. The reference reports it when the battle's roster has ended, and the port reports it for each party.
- **The battle summary is new,** by the user's decision ([tactical-battle-controls.md](tactical-battle-controls.md)). The reference shows nothing after Exit Battle.
- **The window opens only after a turn has been played back,** so words that arrive during a playback wait for it to end. Words that arrive again with a restart of the feed, as for a client that connects late, never open it.
- **The tabs say what a player may read.** A player sees every commander's broadcast and strategy note, the lines to their own side, and the lines between two AI sides, and the window filters nothing of what the host sent. Hovering a text in which a side code was replaced by a name shows the original. With several humans, the lines between one human and an AI side stay private to that human during the match, every human reads them once it ends, and an observer sees them ([../multiplayer-v1.md](../multiplayer-v1.md)).
- **The flag is the seat's number badge** (`SeatBadge`), as on the top bar, and the megaphone is the system font's glyph.

## Open Questions

None.

## Code Entry Points

`MapToast`, `ReportBody`, `MarkRow`, `MessageWindow` and `ProblemNotice` in `AgentWars.Godot/Chrome`, `FailureTexts` and `UnexpectedErrors` in `AgentWars.Presentation/Diagnostics`, `MatchReports` and `MatchMessages` in `AgentWars.Godot/Play`, and `MessageWindowModel`, `MessageTabs`, `CommanderSpeech`, `MessageSections`, `AbsenceText`, `SideCodeText`, `InlineMarks` and `MessageTypeLook` in `AgentWars.Presentation/Messages`.
