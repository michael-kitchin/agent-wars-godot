# Multiplayer Lobby

The room where players who joined a host choose seats and homes, talk and wait for the match to start.

## Purpose

Show the seats of a match that several people play, let each player take a seat, pick a home region and chat, and give the person in control the Start button. The reference is a single-player game and has no lobby, so the new-game screen's look decides: the dark ground, the top bar and a bordered panel, over the preview of the host's map.

## Availability

A player sees it after signing in to a host that is still in its lobby, until the match starts or the player leaves. A guest's view is built. The host's own view shows after Host multiplayer on the [title screen](title-screen.md): the same screen, with the host's controls on top. It has the map, the options and the seat kinds to edit and the door to open. Loading a saved match and the AI commanders' set-up are in it.

**Load saved match.** The button under the seat table opens the system's file dialog. The file's header is read on a worker, and the dialog of board 07 lists each seat that is still in the game with its colored seat number, the nickname that the file holds (with "(AI)" for an AI seat) and a drop-down. A human-held seat offers Me, Open human seat and Play as AI. An AI seat that a person held before offers its commander, Me and Open human seat, and any other AI seat offers only its commander, because the loader gives back only seats that a person held. Only one seat can be Me. A file that cannot be opened, a finished match and a map that is not installed show their sentence in the dialog, with no path and only Cancel. Open lobby closes the lobby that is open, so people who joined read that the host left and join again, and opens a new hosted game for the saved match, with the host player at the seat that was chosen. Saved AI seats that name a model are given the host's first key. The launch options `host=on` with `load=` skip the dialog.

## Information Displayed

Every text and every flag that enables a control comes from `HostLobbyModel` in `AgentWars.Presentation/Lobby`. The adapter in `AgentWars.Godot/Net` only copies the host's fields.

- The bar reads "Multiplayer lobby", with Leave at its left.
- A role line ("Joined" or "Dedicated host"), a status line ("Lobby open · 2 humans · 1 AI · Western Europe") and "{n} of {m} filled".
- One row for each seat: the seat's numbered flag, who sits there ("You", the player's name, "Open seat", "Closed seat" or the AI commander with its model beneath), the seat's kind, its home, its status and its actions. A home that the player may pick is a drop-down that reads "Choose a home region…" until one is picked, wide enough for a long name and with the whole name in its tip, and a home that another seat holds is shown with that seat's player and cannot be picked. An AI seat has no home to choose, so its home reads "Assigned at the start" until the host fixes one.
- Your name, with Rename, while the player holds a seat.
- The options as read-only rows, so that a guest knows the rules before taking a seat: Turn timer, Battles offered, Beat limit between players, Player drops, Pause on disconnect, Knocked-out players see, Knocked-out players can message, and Reveal direct messages after the match (which says whether the direct messages between humans are shown to everyone when the match has ended). Beat limit between players is the one row that is left out when it does not apply: it shows only while Battles offered is Every battle with a human, because with no battle between players there is no limit to read. The tip of each row says what it does.
- Notes: that AI seats run on the host's key and machine and what they cost shows for everyone, and that a player who drops can rejoin the same seat.
- The map of the lobby behind the panel, with each seat's home painted, when the pack is installed on this computer.
- The lobby chat, with a line field and Send, and the last 100 lines.
- A footer that says who the start waits for, or that the match is ready, and Start game for the player in control.

## Inputs and Responses

- Take seat claims an open human seat. Leave seat gives it up, and the seat is open again. Picking a home asks the host for it. The host answers every request, and a refusal shows as a sentence under the footer for a few seconds.
- Release and Remove, shown only to the player in control on a dedicated host, ask first. Release opens the seat of an away player to anyone, and Remove takes a player out.
- Start game asks the host to start. A start with empty seats asks first, in a dialog headed "Start with empty seats?" that names the seats, says that those sides are left out of the match and that the seats after them move up (in a saved match, that they play their standing orders until somebody takes them), and confirms with "Start without them", which differs from the Start game button under it.
- A change of map opens every seat and clears the homes, so the host player is asked only when other people hold seats. The dialog is headed "Change the map?", names those players, and says that every seat opens. The host player's own seat is never named in it, because they asked for the change.
- In the lobby of a saved match, a seat that a person holds reads "<side's saved name>, played by <name>" (for example "Halyard, played by Corsair"), and the person's own row reads "played by you", so a guest can tell which side they get before the start. A seat nobody holds shows the side's saved name alone.
- The host player sits at seat 1 under their own name when the lobby opens, and the lobby starts with three seats (the host player, a second person and a scripted AI commander) on the first installed map. Everything below goes to the host as a request, and the host refuses what the rules do not allow, with a sentence.
- The screen has three columns, as the mockup of the host lobby has: the map, forces and game options on the left, the seat table with the start row in the middle, and the invitation and the chat on the right, under a bar with Leave lobby and over a footer with the lobby's state.
- The map tabs (Global and Regional) at the top of the left column change the map. The forces (game size and starting month, with the unit caps and costs) and the game options (victory, fog of war and agreements) are the new-game screen's own parts, and Edit game options opens the same panel as the solo screen. The options for several humans are drop-downs and check boxes with a NEW tag. A guest sees the same values as text.
- The seats are a table with the headings Player, Seat, Home region, Commander and Status. The Seat drop-down in the row (Human, AI or Closed, and Give to AI in a saved match) changes what a seat is, and a change that would remove a player who sits there asks first with the host's own sentence. Add a seat opens the first closed seat, up to the most the map takes. An AI seat's commander button opens the commander panel of the solo screen. When Player drops is Pause and ask the host, a stand-in commander row appears under it, set up with the same panel. Keys stay on the host player's computer and are never sent: the lobby carries only the model of an AI seat, so its cost shows to everyone.
- **Open to players…** opens a dialog for the port (47800 to start with) and a password. Only its button starts the listener. The dialog repeats the warning of a door with no password, the firewall and router note, and, while the door is open, each address with a Copy button. A busy port is a sentence. The button then reads "Stop letting players in", which says first that nobody can join or come back until the door is opened again, and players who are connected stay. The password field never shows its letters, and the password goes to the listener and nowhere else.
- The game option `network=this-computer` makes the door listen on this computer only, and the dialog says so.
- Leaving the lobby, or closing the window, says goodbye to every guest and closes the hosted game before the program ends.
- Leave says goodbye to the host and returns to the title screen. The seat is not kept in the lobby.
- When the match starts, or when the first view of a running match arrives for a player who came back, the loading screen shows and the map loads on a worker. The connection goes on answering pings meanwhile. Cancel leaves the match.
- A lost connection shows "Reconnecting, attempt {n}" under the footer, and the lobby stays. A goodbye or the last attempt returns to the join screen with the sentence and the fields kept.

## States

Waiting for the first state of the lobby (the join screen shows "Signing in…"), the lobby with or without a seat, the lobby with a start in question, and loading the map.

## Invariants

- A control exists only where the model enabled it for this player's role, and the host checks again.
- Names are never the key of anything: the seat number picks the flag and the row.
- The lobby never shows a key, a token or another player's address.

## Strategic and Tactical Differences

None.

## Several Humans

All of it. On a dedicated host the first connected player who holds a seat is in control, and the rest wait for that player to start.

## Related Documents

- [join-screen.md](join-screen.md)
- [new-game-dialog.md](new-game-dialog.md)
- [../multiplayer-v1.md](../multiplayer-v1.md)
- [../ux-specification.md](../ux-specification.md), Lobby (Host)

## Known Deviations

- **No map thumbnail in the left column.** The map shows full screen behind the columns, because the preview is a 3D scene that cannot sit inside a panel without a second viewport. At 1,280 by 720 the three columns use the whole width and the map shows only at their edges, and in wider windows it shows to the right. This is clearer than stepping through the settings in one panel, and the columns need the width of the new-game screen's own forces row.
- **The seat table folds at 1,280 by 720.** The commander control sits under the player's name there, and the window's width is used in full at 1,920 by 1,080. The mockup is drawn at one width.
- **The load dialog names a seat by its nickname, not its side.** A match file's header holds no home region, so board 07's side names would need the whole match to be read first. The colored number badge is the board's.
- **A new lobby starts with three seats on the first installed map,** the rest closed up to the most any installed map takes.
- **Homes are picked from a drop-down in the seat row,** as on the new-game screen, with the map behind painting each home. A click on the map does not pick one.
- **The map behind the lobby is loaded a second time for the match.** The match reads its pack again where a solo start reuses the preview.

## Open Questions

None.

## Code Entry Points

`HostLobbyModel`, `LobbyHomeChoices`, `LobbyPreviewRows` and `LobbyInput` in `AgentWars.Presentation/Lobby`, `LobbyAdapter` in `AgentWars.Godot/Net`, `HostOptionCycle` and `HostSeatKindChoices` in `AgentWars.Presentation/Lobby`, `NetworkLobbyColumns`, `NetworkShadow` and `HostLobbySetup` in `AgentWars.Presentation/Lobby`, `NetworkLobbyScreen`, `NetworkSetupColumn`, `NetworkSeatTable`, `NetworkInviteColumn`, `NetworkLobbyRows` and `OpenToPlayersDialog` in `AgentWars.Godot/Chrome`, and `JoinFlow`, `JoinedLobby`, `HostedLobbyStage`, `HostedLobbyStart`, `HostSetupSnapshot`, `HostLobbyDriver` and `HostingMatchSession` in `AgentWars.Godot/Play`.
