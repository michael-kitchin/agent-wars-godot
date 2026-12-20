# Multiplayer Lobby

The room where players who joined a host choose seats and homes, talk and wait for the match to start.

## Purpose

Show the seats of a match that several people play, let each player take a seat, pick a home region and chat, and give the person in control the Start button. The reference is a single-player game and has no lobby, so the new-game screen's look decides: the dark ground, the top bar and a bordered panel, over the preview of the host's map.

## Availability

A player sees it after signing in to a host that is still in its lobby, until the match starts or the player leaves. A guest's view is built. The host's own view, with the map, the options and the seats to edit, comes with Host multiplayer and is not shown yet.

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

- **No host view yet.** The map, the options, the seat kinds, the open door and the load of a saved match are the host's, and arrive with Host multiplayer.
- **Homes are picked from a drop-down in the seat row,** as on the new-game screen, with the map behind painting each home. A click on the map does not pick one.
- **The map behind the lobby is loaded a second time for the match.** The match reads its pack again where a solo start reuses the preview.
- **The options show no "New" mark** that the mockup draws beside the new rows.

## Open Questions

None.

## Code Entry Points

`HostLobbyModel`, `LobbyHomeChoices`, `LobbyPreviewRows` and `LobbyInput` in `AgentWars.Presentation/Lobby`, `LobbyAdapter` in `AgentWars.Godot/Net`, `NetworkLobbyScreen` and `NetworkLobbyRows` in `AgentWars.Godot/Chrome`, and `JoinFlow` and `JoinedLobby` in `AgentWars.Godot/Play`.
