# Multiplayer Lobby

The room where players who joined a host choose seats and homes, talk and wait for the match to start.

## Purpose

Show the seats of a match that several people play, let each player take a seat, pick a home region and chat, and give the person in control the Start button. The reference is a single-player game and has no lobby, so the new-game screen's look decides: the dark ground, the top bar and a bordered panel, over the preview of the host's map.

## Availability

A player sees it after signing in to a host that is still in its lobby, until the match starts or the player leaves. A guest's view is built. The host's own view shows after Host multiplayer on the [title screen](title-screen.md): the same screen, with the host's controls on top. It has the map, the options and the seat kinds to edit and the door to open. Saving and loading a match and the AI commanders' set-up are not in it yet.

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
- The host player sits at seat 1 under their own name when the lobby opens, and the lobby starts with three seats (the host player, a second person and a scripted AI commander) on the first installed map. Everything below goes to the host as a request, and the host refuses what the rules do not allow, with a sentence.
- A map drop-down above the seats changes the map. A seat's Make AI, Make human, Close and Open for a player buttons change what it is, and a change that would remove a player who sits there asks first with the host's own sentence. In a saved match a human seat can only be given to the AI.
- Each option row shows its value as a button that steps to the next choice, wrapping around. Only the host player has these buttons.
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

- **The host's view is partly built.** Load saved match shows in the host's bar and does nothing yet, and an AI seat has no commander set-up (its model, its key and the stand-in), so every AI seat is a scripted commander. A new lobby always starts with the three seats above on the first installed map, where the new-game screen's own forces, options and commander parts are not reused yet.
- **Homes are picked from a drop-down in the seat row,** as on the new-game screen, with the map behind painting each home. A click on the map does not pick one.
- **The map behind the lobby is loaded a second time for the match.** The match reads its pack again where a solo start reuses the preview.
- **The options show no "New" mark** that the mockup draws beside the new rows.

## Open Questions

None.

## Code Entry Points

`HostLobbyModel`, `LobbyHomeChoices`, `LobbyPreviewRows` and `LobbyInput` in `AgentWars.Presentation/Lobby`, `LobbyAdapter` in `AgentWars.Godot/Net`, `HostOptionCycle` and `HostSeatKindChoices` in `AgentWars.Presentation/Lobby`, `NetworkLobbyScreen`, `NetworkLobbyRows`, `HostLobbyBar` and `OpenToPlayersDialog` in `AgentWars.Godot/Chrome`, and `JoinFlow`, `JoinedLobby`, `HostedLobbyStage`, `HostedLobbyStart`, `HostLobbyDriver` and `HostingMatchSession` in `AgentWars.Godot/Play`.
