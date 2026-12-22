# Save and Load

Writing a match to a file the player names, and opening one again.

## Purpose

Let a player keep a match, send it to someone, and play it on later, as the reference's Save game and Load game do. The match file is already written by the host after every step. Saving copies it to a place the player chooses.

This document describes Save game… in the game menu. Load game…, the Load panel and Continue are added to it as they are built.

## Availability

The game menu's Save game… entry, while a match is loaded ([game-menu.md](game-menu.md)). It is decided by `SaveLoadAvailability` in this order, and the first rule that applies gives the tip:

- No match is loaded: "There is no match to save."
- The new-game screen is open over a live match: "Close the new-game screen to save the match under it."
- This player is a guest of a match between computers: "Only the player who hosts this match can save it."
- A turn or beat is resolving: "Save game is available again once this turn or beat finishes resolving."
- The match has ended: enabled, with the tip "Save this finished match to a file, to load and replay it later."
- Otherwise enabled, with the tip "Save this match to a file."

A match is resolving while a playback or a battle runs, while the host is working, and while the viewer's own seat has pressed Ready for the open turn or beat. One function decides it for every entry that depends on it.

## Load Game…

Load game… is on the game menu and on the new-game bar. It is decided by `SaveLoadAvailability` too:

- In a match between computers: disabled, "Leave the match first. Loading here would end this match for the other players."
- While a turn or beat is resolving: disabled, "Load game is available again once this turn or beat finishes resolving."
- Over a live match: enabled, "Open a saved game from a file. The match in progress is replaced."
- Otherwise enabled, "Open a saved game from a file."

Over a live match it first asks "Load a saved game?" with "The match in progress will be replaced. Save it first if you want to keep it." and the buttons "Load…" and "Cancel". Over no match or a finished match it does not ask.

The Load panel lists the eight newest saved matches in the matches folder, each as "{Map} · turn {N}" with "{when} · {solo, N humans, N AI or observed}" and a Load button, and "Finished" for a finished match. With none it says "No saved matches yet." Browse… opens the system's Open dialog, at the last folder of a save or open. A file that cannot be opened shows its sentence in the panel, and the match that runs is left as it was.

A file with several active human seats asks which seat the player takes, with Me or Play as AI for each. The AI plays the others. A file with one human seat or none loads at once. A load always makes a copy of the file first, and the map shows "Loaded {file name}." once the match is drawn.

Continue and Load game on the title screen ([title-screen.md](title-screen.md)) use the same flow. Continue opens the newest unfinished file without the panel.

## Information Displayed

The system's Save dialog, titled "Save game", with one filter, "Agent Wars save" (`*.agentwars`). It starts in the folder of the last game that was saved or opened by hand, and in the documents folder when there is none or the folder is gone. The suggested name is "{Map} turn {N}.agentwars".

After a save the map shows "Saved {file name}." If the copy fails it shows "The game could not be saved." and the log names the type of the failure, never the path.

## Inputs and Responses

### Mouse

- Save game… opens the dialog. Cancelling it shows nothing.
- A chosen name gets the extension `.agentwars` when it has none, and any character that Windows or Linux refuses becomes a hyphen. The system's dialog asks before it replaces a file.

### Keyboard

None of its own.

## States

- **Writing.** The copy is made on a worker, from the match's writer, so the match goes on and the turn does not wait. A second save waits until the first ends.
- **Finished match.** The file is complete, so the copy can be loaded and replayed later: load it, and P or Playback… steps through every turn with no fog ([replay-panel.md](replay-panel.md)).

## Invariants

- The copy is made by the host's file writer from a consistent state. It never copies a file that is being written.
- The copy has the same match ID as the original. Loading it later always makes another copy first, so a save is never written over by play ([../save-files.md](../save-files.md)).
- No message to a client carries a path, and no log line or sentence holds one.
- Only the computer that runs the match can save it.

## Strategic and Tactical Differences

While a tactical battle is open the entry is disabled with the resolving sentence, as in the reference, and it is enabled again when the battle ends. A match file that was written inside a battle still loads.

## Several Humans

Only the host player saves. A guest's entry is disabled with the sentence above, and no request to save reaches the host from a guest.

## Related Documents

- [game-menu.md](game-menu.md), where the entry is
- [control-tooltips.md](control-tooltips.md)
- [../save-files.md](../save-files.md), the file and its rules
- [network-lobby.md](network-lobby.md), where a saved match is opened for several people

## Known Deviations

### The User's Decisions

- **A copy is always loaded, never the saved file itself.** The reference plays on from the file the player opened. Here a load makes a copy first, so a save in the matches folder is never written over by play.

### Adapted for the Port

- **Resolving is the client's own state.** The reference disables Save while its Ready request is in flight. The port's host resolves a turn on its own, so the entry waits for a playback or battle, the host's work, or the player's own Ready.
- **A guest's sentence is new.** The reference has no network play.
- **The suggested name** has the map's name and the turn, with spaces, where the reference suggests a name of its own.
- **The save folder is remembered by this computer.** It is a setting of the client and never part of a match file.

## Open Questions

None.

## Code Entry Points

- `AgentWars.Presentation/Panels/SaveLoadAvailability.cs`, the decisions and tips
- `AgentWars.Presentation/Lobby/SaveFileName.cs` and `SaveLoadMessages.cs`, the names and the toasts
- `AgentWars.Godot/Play/SaveGameFlow.cs`, the dialog and the worker
- `AgentWars.Godot/Play/LoadGameFlow.cs`, `SoloLoadFlow.cs` and `AgentWars.Godot/Chrome/LoadGamePanel.cs`, the load
- `AgentWars.Core/Storage/SavedMatchFiles.cs`, the list
- `AgentWars.Godot/Play/TitleContinue.cs`, Continue
- `AgentWars.Godot/Play/MatchFileMenu.cs`, the signals of the match
- `AgentWars.Host/Replay/MatchFileAccess.cs`, the copy
