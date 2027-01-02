# Save and Load

Writing a match to a file the player names, and opening one again.

## Purpose

Let a player keep a match, send it to someone, and play it on later, as the reference's Save game and Load game do. The match file is already written by the host after every step. Saving copies it to a place the player chooses, and loading plays on from a file.

This document describes Save game… in the game menu, Load game… in the game menu, on the new-game bar and on the title screen, the Load panel, and Continue on the title screen.

## Availability

`SaveLoadAvailability` decides both entries for the game menu and the new-game bar. For each entry the first rule that applies gives the tip.

### Save Game…

The game menu's entry, while a match is loaded ([game-menu.md](game-menu.md)):

- No match is loaded: "There is no match to save."
- The new-game screen is open over a live match: "Close the new-game screen to save the match under it."
- This player is a guest of a match between computers: "Only the player who hosts this match can save it."
- A turn or beat is resolving: "Save game is available again once this turn or beat finishes resolving."
- The match has ended: enabled, with the tip "Save this finished match to a file, to load and replay it later."
- Otherwise enabled, with the tip "Save this match to a file."

### Load Game…

The game menu's entry, and Load game… on the new-game bar ([new-game-dialog.md](new-game-dialog.md)):

- For a guest of a match between computers: disabled, "Only the player who hosts this match can load a saved match."
- While a turn or beat is resolving: disabled, "Load game is available again once this turn or beat finishes resolving."
- For the host player of a match between computers, that has not ended: enabled, "Open a saved game from a file. This match ends for everyone and the saved match opens in a new lobby." Once it has ended the tip is the plain one below.
- Over a live match in solo play: enabled, "Open a saved game from a file. The match in progress is replaced."
- Otherwise enabled, "Open a saved game from a file."

The title screen's Load game is always shown, and its Continue only while the matches folder holds an unfinished match that this computer can open ([title-screen.md](title-screen.md)).

### When a Match Is Resolving

A match is resolving while a playback runs, while a battle opens, plays a beat or shows its result, while the host is working, and, until the match has ended, while the viewer's own seat has pressed Ready for the open turn or beat. A battle whose beat is being planned on screen does not count, so Save game… and Load game… work while a player gives a battle's orders, as in the reference. While replay is on, nothing counts as resolving. One function decides it for Save game…, Load game… and the replay ([replay-panel.md](replay-panel.md)), and the replay of the world map's turns also stays off while a battle is open that this client does not show. Inside a battle on screen, the replay steps through its beats.

## Information Displayed

### The Save Dialog

The system's Save dialog, titled "Save game", with one filter, "Agent Wars save" (`*.agentwars`). It starts in the folder of the last game that was saved or opened by hand, and in the documents folder when there is none or the folder is gone. The suggested name is "{Map} turn {N}.agentwars", such as "Western Europe turn 5.agentwars", or "{Map} turn {N} battle turn {T}.agentwars" while a battle's beat {T} is planned, as in the reference.

After a save the map shows "Saved {file name}." If the copy fails it shows "The game could not be saved." and the log names the type of the failure, never the path.

### The Load Panel

A panel headed "Load game" that lists the eight newest saved matches directly in the matches folder, files with the extension `.sqlite` or `.agentwars`. The `autosaves` folder is left out, and so is a file that cannot be read, such as the running match's own file. A game saved in another folder opens with Browse….

- **Each row** reads "{Map} · turn {N}", with a muted line "{when} · {who}" under it and a Load button. When is "Now", the time of day, "Yesterday" or the date. Who is "solo", "{N} humans, {N} AI" or "observed", and a finished match adds " · Finished".
- **With no saved match** the panel says "No saved matches yet.", also when the matches folder has not been made yet, as on a first start. When the folder exists but cannot be read it says "The saved matches could not be listed."
- **Browse… and Cancel** are below the rows.

### The Question Over a Live Match

"Load a saved game?" with "The match in progress will be replaced. Save it first if you want to keep it." and the buttons "Load…" and "Cancel".

### The Seat Dialog

A file with several active human seats shows the dialog of the lobby's load, headed "Load game", with the map and the turn under the heading and one row for each seat that a human holds or once held. Each row offers Me or Play as AI, and the first human seat starts as Me. The note reads "Choose the seat you play. The AI plays the other human seats." The Load game button is enabled only while exactly one seat is Me.

The rows are one form: the seat's badge, then its label, then its drop-down, with the badges, labels and drop-downs each lining up in a column, every drop-down filling the room to the dialog's right edge, and a long label wrapping in its column. The dialog grows past its usual width when the labels and choices need it, up to the window's width less 64 px ([../ui-style-guide.md](../ui-style-guide.md), Label and Control Columns).

## Inputs and Responses

### Mouse

- **Save game…** opens the Save dialog. Cancelling it shows nothing. A chosen name gets the extension `.agentwars` when it has none, and any character that Windows or Linux refuses becomes a hyphen. The system's dialog asks before it replaces a file.
- **Load game…** over a live match asks the question first, and Load… opens the panel. Over no match or a finished match it opens the panel at once.
- **Load** on a row, or a file chosen with Browse…, opens that file. Browse… opens the system's Open dialog, titled "Load game", with the filters "Agent Wars save" (`*.agentwars` and `*.sqlite`) and "Any file". It starts in the folder of the last save or open, or else in the matches folder, or else in the documents folder.
- **A file that cannot be opened** shows its sentence in the panel, and the match that runs is left as it was. A map that is not installed gives the sentence for an unknown map.
- **A file with one human seat or none** loads at once. A file with several asks for the seat in the seat dialog, and the AI plays the other human seats.
- **Continue** on the title screen opens the newest unfinished file without the panel, and asks for the seat in the same way.

A `.agentwars` file, which Save game… writes, is always loaded from a copy, wherever it lies. A match file that the host wrote in the matches folder goes on in that file, as with `load=`, and any other file is copied first ([../save-files.md](../save-files.md), Where a Loaded Match Writes). The map shows "Loaded {file name}." once the match is drawn. Cancel or Back on the loading screen returns to the title screen when the load began there, and to the new-game screen otherwise.

### Keyboard

Escape is Cancel on the panel, the question and the seat dialog. Save has no keys of its own.

## States

- **Writing.** The copy is made on a worker, from the match's writer, so the match goes on and the turn does not wait. A second save waits until the first ends.
- **Listing and inspecting.** The panel lists the folder on a worker, and a chosen file is read on a worker before the seat dialog or the load. Another choice made while a file is read is ignored.
- **Finished match.** The file is complete, so the copy can be loaded and replayed later: load it, and P or Playback… steps through every turn and battle with no fog ([replay-panel.md](replay-panel.md)). A finished match loads like any other.

## Invariants

- The copy is made by the host's file writer from a consistent state. It never copies a file that is being written.
- The copy has the same match ID as the original. Loading it later always makes another copy first, so a save is never written over by play ([../save-files.md](../save-files.md)).
- No message to a client carries a path, and no log line or sentence holds one. A file that the list skips is logged by its problem only.
- Only the computer that runs the match can save it.

## Strategic and Tactical Differences

While a battle's beat is planned on screen, Save game… and Load game… work as on the world map, as in the reference, and the suggested name adds " battle turn {T}". While the battle opens, plays a beat or shows its result, and after this player has pressed Ready for the beat, both are disabled with the resolving sentence. A save made inside a battle holds the battle as the host last wrote it, and a load of it opens the battle again at its stored beat ([../save-files.md](../save-files.md), What a Load Brings Back).

## Several Humans

Only the host player saves. A guest's entry is disabled with the sentence above, and no request to save reaches the host from a guest.

The host player's Load game… works in a match between computers, with or without guests:

- **The panel** opens at once, with no question first. A finished saved match is refused there with "This match is finished, so it cannot be played on.".
- **The seat dialog** is the lobby's (Me, Open human seat, Play as AI), and it opens for the chosen file also when only one human seat is active.
- **The question** follows while the match has not ended: "Load a saved game?", "This match ends for everyone and is saved. The players who joined are sent back and can join the saved match's lobby once you open it to players." with Load and Cancel.
- **Cancel** on the panel, the seat dialog or the question leaves the match running.
- **Load** saves the running match and ends it for everyone, with the host-left goodbye. The loading screen shows until the old match has closed its file, and the saved match's lobby then opens as the [multiplayer lobby](network-lobby.md) opens one. Its door starts shut, so guests join again once the host opens it, on every network unless the launch option `network=this-computer` was given.
- **Cancel or Back on the loading screen** then returns to the title screen and opens no lobby. The old match has already ended.

A guest's entry is disabled with the sentence above.

A failure after the question, such as a pack that cannot be read or a file that went away, shows on the loading screen with the old match already ended. The old match's file keeps its open turn, so Continue can reopen it.

## Related Documents

- [game-menu.md](game-menu.md), where the entries are
- [title-screen.md](title-screen.md), Continue and Load game
- [new-game-dialog.md](new-game-dialog.md), the new-game bar's Load game…
- [control-tooltips.md](control-tooltips.md)
- [replay-panel.md](replay-panel.md), the replay of a loaded match
- [../save-files.md](../save-files.md), the file and its rules
- [network-lobby.md](network-lobby.md), where a saved match is opened for several people

## Known Deviations

### The User's Decisions

- **A saved file is always loaded from a copy.** The reference plays on from the file the player opened. Here a `.agentwars` file is copied first, wherever it lies, so a save is never written over by play. The match files that the host writes in the matches folder go on in place.
- **A Load panel before the Open dialog.** The reference's Load game opens the system's Open dialog at once. The port lists the newest saved matches first, with Browse… for the dialog.
- **Continue** opens the newest unfinished match that solo play can open. The reference has no title screen.
- **A seat question in solo play.** The reference has one human seat. A file with several asks which one this player takes, and the AI plays the rest.

### Adapted for the Port

- **Resolving is the client's own state.** The reference disables Save while its Ready request is in flight. The port's host resolves a turn on its own, so the entry waits for a playback or battle, the host's work, or the player's own Ready.
- **A guest's sentences are new,** and so are the host's tip and question of Load game… in a match between computers. The reference has no network play.
- **The seat dialog says "Open lobby" and warns that it closes a lobby** when it opens from the game menu of a hosted match, where it opens a new one. The wording is the lobby's own.
- **The save folder is remembered by this computer.** It is a setting of the client and never part of a match file.

## Open Questions

None.

## Code Entry Points

- `AgentWars.Presentation/Panels/SaveLoadAvailability.cs`, the decisions and tips
- `AgentWars.Presentation/Lobby/SaveFileName.cs`, `SaveLoadMessages.cs`, `SavedMatchRows.cs` and `LoadHandoverModel.cs`, the names, the toasts, the rows and the seat choices
- `AgentWars.Godot/Play/SaveGameFlow.cs`, the dialog and the worker
- `AgentWars.Godot/Play/LoadGameFlow.cs`, `SoloLoadFlow.cs`, `AgentWars.Godot/Chrome/LoadGamePanel.cs` and `LoadSavedDialog.cs`, the load
- `AgentWars.Godot/Play/HostedLobbyOpener.cs` (`ReplaceMatchWithSaved`), the load of the host player of a match between computers
- `AgentWars.Presentation/Lobby/SoloLoadSeats.cs` and `AgentWars.Presentation/Diagnostics/LoadSeatsException.cs`, the client's check of `ai-seats=` and `human-seats=` before a load
- `AgentWars.Core/Storage/SavedMatchFiles.cs`, the list
- `AgentWars.Godot/Play/TitleContinue.cs`, Continue
- `AgentWars.Godot/Play/MatchFileMenu.cs`, the signals of the match
- `AgentWars.Host/Replay/MatchFileAccess.cs`, the copy
