# Multiplayer Lobby

The room where players who joined a host choose seats and homes, talk and wait for the match to start.

## Purpose

Show the seats of a match that several people play, let each player take a seat, pick a home region and chat, and give the person in control the Start button. The reference is a single-player game and has no lobby, so the new-game screen's look decides: the dark ground, the top bar and a bordered panel, over the preview of the host's map.

## Availability

- **A guest** sees it after signing in to a host that is still in its lobby, until the match starts or the player leaves.
- **The host player** sees it after Host multiplayer on the [title screen](title-screen.md), after the launch option `host=on`, and again after New match: the same screen, with the host's controls on top.

On a dedicated host everybody sees the guest's view, and the player in control also has Start game, Release and Remove player.

## Information Displayed

Every text and every flag that enables a control comes from `HostLobbyModel` in `AgentWars.Presentation/Lobby`. The adapter in `AgentWars.Godot/Net` only copies the host's fields.

### The Layout

The bar holds the title "Multiplayer lobby" with a NEW tag at the left, and Leave lobby at the right. Under it are three columns:

- **Left:** the map, the forces and the match options. From the map row down, the rows of the Forces and Game options parts are one form: the labels start at one x and the controls at another, each control kind has one width in the column (the widest item of its kind, shrunk only as far as the column's width needs), read-only values are left-aligned in the control column, and a NEW tag stands between its label and the control, so rows with and without a tag line up. A label that is too long wraps, and a value that is too long for its column ends in an ellipsis. The column is never narrower than its form needs with the scroll bar's room, and otherwise it keeps the width that the lobby gives it.
- **Middle:** the seat table, with the start row at its foot.
- **Right:** the invitation and the chat.

A window too narrow for the three columns folds the side columns out of the row, and the seat table always stands. The invitation and chat column folds first, below about 1,270 px, and the settings column folds too in a window too narrow for it beside the seat table, below about 1,004 px. Both points follow the width that the settings column's form needs, so a form wider than its share of the window folds sooner. A folded column opens as a panel over the seat table from a button in the bar, Invite & chat or Game setup, before the role words. One panel is open at a time, a second press closes it, and a chat line that arrives while the chat is folded and closed puts a dot after Invite & chat until the panel opens. `NetworkLobbyColumns` holds the widths and the points where the columns fold.

The map of the lobby shows behind the panel, with each seat's home painted, when the pack is installed on this computer.

### The Head and the Foot

- **The role line** reads "Joined", "Dedicated host" or "You are hosting".
- **The status line** reads, for example, "Lobby open · 2 humans · 1 AI · Western Europe".
- **The count** reads "{n} of {m} filled", and " · Host sets AI seats" follows for the host player.
- **The start row** says who the start waits for, or that the match is ready, with Start game for the player in control.
- **The footer** holds the lobby's state and "A player who drops can rejoin the same seat." Between them it shows the sentence of a refusal for a few seconds, or "Reconnecting, attempt {n}".

### The Seat Table

The headings are Player, Seat, Home region, Commander and Status. Each seat that is not closed has a row:

- **Player:** the seat's numbered flag and who sits there ("You", the player's name, "Open seat", or the AI commander's name).
- **Home region:** a home that the player may pick is a drop-down that reads "Choosing…" until one is picked, wide enough for a long name and with the whole name in its tip. A home that another seat holds is shown with that seat's player and cannot be picked. An AI seat's home reads "Assigned at the start" until the host fixes one.
- **Actions** on the player's own row are Leave seat and, under the table, Your name with Rename.

In the lobby of a saved match, a seat that a person holds reads "{side's saved name}, played by {name}", for example "Halyard, played by Corsair", and the person's own row reads "played by you". So a guest can tell which side they get before the start. A seat nobody holds shows the side's saved name alone.

### The Options

A guest sees the options as text, so that they know the rules before taking a seat, and the tip of each row says what it does. The options for several humans are Turn timer, Battles offered, Beat limit between players, Player drops, Pause on disconnect, Knocked-out players see, Knocked-out players can message, and Reveal direct messages after the match. The last two are check boxes that carry their own labels and the NEW tag, each on its own row after the drop-downs, so that the narrow column keeps its width. This is an exception to the paired columns of other forms. A guest sees them disabled and not as text.

Beat limit between players shows only while Battles offered is Every battle with a human, because with no battle between players there is no limit to read.

Step losses is a row between Fog of war and Agreements that shows only when the option is on, as it is by default.

A note says that AI seats run on the host's key and machine, and that what they cost shows for everyone.

### The Chat

The last 100 lines, with a line field and Send.

## Inputs and Responses

The host answers every request, and a refusal shows as a sentence in the footer.

### Every Player

- **Take seat** claims an open human seat. **Leave seat** gives it up, and the seat is open again. Picking a home asks the host for it.
- **Leave lobby,** for a guest, says goodbye to the host and returns to the title screen. The seat is kept, and the others see it as away until the guest rejoins or the person in control releases it. A guest who wants to free the seat presses Leave seat first.
- **When the match starts,** or when the first view of a running match arrives for a player who came back, the loading screen shows and the map loads on a worker. The connection goes on answering pings meanwhile. Cancel leaves the match.
- **A lost connection** shows "Reconnecting, attempt {n}" in the footer, and the lobby stays. A goodbye or the last attempt returns to the join screen with the sentence and the fields kept.

### The Player in Control

- **Release and Remove player** show to whoever is in control: the host player, or the first connected player with a seat on a dedicated host. Both ask first. Release opens the seat of an away player to anyone, and Remove player takes a player out.
- **Start game** asks the host to start. In a match that a player hosts, an empty human seat keeps it disabled, and the start row says "Seat {n} has no player. Close it or give it to an AI commander".
- **On a dedicated host** a start with empty seats asks first, in a dialog headed "Start with empty seats?". It names the seats, says that those sides are left out of the match and that the seats after them move up (in a saved match, that they play their standing orders until somebody takes them), and confirms with "Start without them".

### The Host Player

- **The opening.** The host player sits at seat 1 under their own name, and the lobby starts with three seats (the host player, a second person and a scripted AI commander) on the first installed map.
- **The map.** The tabs Global and Regional at the top of the left column change it. The change opens every seat and clears the homes. When other people hold seats, a dialog headed "Change the map?" names them and says that every seat opens. The host player's own seat is never named in it, because they asked for the change. A map that takes fewer sides than the lobby has is refused with "That map takes at most {n} sides."
- **The forces and the game options** (size and starting month, with the unit caps and costs; victory, fog of war, agreements and Step losses) are the new-game screen's own parts, and Edit game options opens the same panel as the solo screen. The options for several humans are drop-downs and check boxes with a NEW tag.
- **A seat's kind.** The Seat drop-down in the row (Human, AI or Closed) changes what a seat is, and a change that would remove a player who sits there asks first with the host's own sentence. Add a seat opens the first closed seat, up to the most the map takes. In the lobby of a saved match the drop-down of every human seat but the host player's own offers Human and Give to AI, so a seat that nobody will take no longer blocks the start. Giving a seat to the AI does what Play as AI does in the load dialog, and asks first when a player sits there.
- **AI commanders.** An AI seat's commander button opens the commander panel of the solo screen. When Player drops is Pause and ask the host, a stand-in commander row appears under it, set up with the same panel, also in the lobby of a saved match. Keys stay on the host player's computer and are never sent: the lobby carries only the model of an AI seat.
- **Leave lobby,** or closing the window, says goodbye to every guest and closes the hosted game before the program ends.

### The Door

The lobby starts closed. **Open to players…** opens a dialog for the port (47800 to start with) and a password, and only its button starts the listener.

- The dialog repeats the warning of a door with no password, the firewall and router note, and, while the door is open, each address with a Copy button at the dialog's right edge. The notes show from the moment the dialog opens. A busy port is a sentence, a port that the system refuses is another ("This computer does not let the host listen on port N. Choose another port."), and every other failure to open or close the door says "The door could not be opened. The log has the details." or "The door could not be closed. The log has the details." A listener that breaks shows "The door to other computers closed because the listener failed. Open it again to let players in." in the lobby's notice and in the dialog. A request from the lobby to open or close the door that fails is refused in the footer with "The door could not be changed. The host's log has the details."
- The password field never shows its letters, and the password goes to the listener and nowhere else.
- While the door is open the button reads "Stop letting players in". It says first that nobody can join or come back until the door is opened again, and players who are connected stay.
- The door listens on every network. The dialog has no choice of its own for that: only the launch option `network=this-computer` makes the door listen on this computer only, and the dialog then says so. A lobby that the game menu's Load game… opens keeps the same limit.

### Load Saved Match

The button under the seat table opens the system's file dialog. The file's header is read on a worker, and a dialog lists each seat that is still in the game with its colored seat number, the nickname that the file holds and a drop-down. "(AI)" follows the name of an AI seat, and "(AI now)" that of an AI seat that a person held before.

| Seat in the file | Choices |
|---|---|
| A human seat | Me, Open human seat, Play as AI |
| An AI seat that a person held before | Its commander, Me, Open human seat |
| Any other AI seat | Its commander only, because the loader gives back only seats that a person held |

- Only one seat can be Me.
- A file that cannot be opened, a finished match and a map that is not installed show their sentence in the dialog, with no path and only Cancel.
- **Open lobby** closes the lobby that is open, so people who joined read that the host left and join again. It opens a new hosted game for the saved match, with the host player at the seat that was chosen. Saved AI seats that name a model are given the host's first key.
- The same seat dialog opens from the game menu's Load game… during a hosted match. After it, the host is asked once, and the match then ends for everyone. The new lobby's door starts shut, so guests join again once the host presses Open to players.
- The launch options `host=on` with `load=` skip the dialog. A finished match then shows the dialog's sentence, "This match is finished, so it cannot be played on.", on the loading screen.
- The loading screen shows while the map is read. When this lobby, or a new one, cannot open, that screen says why in one sentence, and Back returns to the title screen.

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

### By the User's Decision

- **A Step losses option and row,** which the reference does not have. The option is in Edit game options, on by default, and a guest's summary shows the row only when it is on.
- **The lobby starts closed,** with a dialog to open it. Board 2 shows a host that is already open.
- **A Load saved match button,** which the board does not have.
- **What the AI seats cost shows for everyone,** and the note says so. Board 2's note says that only the host sees it.
- **"Remove player," not "Kick,"** and no control that keeps a seat, because every dropped player's seat is kept by itself.
- **A narrow window folds the side columns into panels.** The mockup is drawn at 1,280 px. Below the width where the three columns fit, the invitation and chat column, and then the settings column, open from buttons in the bar over the seat table, so that nothing runs past the window's right edge down to its 800 px minimum.
- **The left column's values are left-aligned in the control column.** The mockup puts a read-only value at the right edge of its row. Here values and controls start at one x, so that consecutive rows line up (the user's rule for label and control columns, [../ui-style-guide.md](../ui-style-guide.md)). The column scrolls when it is taller than the window, and its form gives up the scroll bar's width and a gap so that the bar never covers a control.
- **The two message options stand one per row.** Knocked-out players can message and Reveal direct messages after the match are check boxes that carry their own labels, as everywhere, but they do not stand side by side in paired columns ([../ui-style-guide.md](../ui-style-guide.md)). Side by side they would widen the settings column to about 620 px, and the invitation and chat column would fold below about 1,500 px instead of 1,270 px.

### Missing or Different

- **Two sentences for a fault on the host.** After a fault in the lobby's own handling, everybody in the lobby reads "Something went wrong on the host, and the last change may not have been made. The host's log has the details." in the lobby's notice. When the match cannot be built, they read "The match could not be started. Nothing was changed. The host's log has the details." The reference has no network play and shows no sentence for a fault on the host, which it only writes to its `debug.log`, and a guest cannot read the host's log, so the sentence says where it is.
- **The door's failures are worded.** The reference has no network play and no door. A failure that is not a busy port, a refused port or a broken listener says that the log has the details, because nothing else on screen says what went wrong.
- **No ping on a seat row.** The host measures the round trip during a match, and the Players tab shows it.
- **No chat lines for people who join.** The seat table shows who sits where.
- **A stand-in commander row,** which the board was drawn without.
- **No Steam sentence in the invitation and no sentence that explains the seat kinds.** Steam invites are not built, and the drop-down names the kinds.
- **An AI seat is named by its commander,** as on the new-game screen.

### Layout

- **No map thumbnail in the left column.** The map shows full screen behind the columns, because the preview is a 3D scene that cannot sit inside a panel without a second viewport. At 1,280 by 720 the settings column and the seat table use the whole width and the map shows only at their edges, and in wider windows it shows to the right.
- **The seat table folds at 1,280 by 720.** The commander control sits under the player's name there, and the window's width is used in full at 1,920 by 1,080. The mockup is drawn at one width.
- **The load dialog names a seat by its nickname, not its side,** and does not say who saved the match. A match file's header holds no home region and no name of the person who saved it. The colored number badge is the board's.
- **A new lobby starts with three seats on the first installed map,** the rest closed up to the most any installed map takes.
- **Homes are picked from a drop-down in the seat row,** as on the new-game screen, with the map behind painting each home. A click on the map does not pick one.
- **The map behind the lobby is loaded a second time for the match.** The match reads its pack again where a solo start reuses the preview.

## Open Questions

None.

## Code Entry Points

- **`AgentWars.Presentation/Lobby`:** `HostLobbyModel`, `LobbyInput`, `LobbySeatRows`, `LobbyWaiting`, `LobbyHomeChoices`, `LobbyPreviewRows`, `HostOptionCycle`, `HostSeatKindChoices`, `NetworkLobbyColumns`, `NetworkShadow`, `HostLobbySetup` and `LoadHandoverModel`.
- **`AgentWars.Godot/Net`:** `LobbyAdapter`.
- **`AgentWars.Godot/Chrome`:** `NetworkLobbyScreen`, `NetworkSetupColumn`, `NetworkSeatTable`, `NetworkInviteColumn`, `NetworkLobbyFold`, `NetworkLobbyRows` and `OpenToPlayersDialog`.
- **`AgentWars.Godot/Play`:** `JoinFlow`, `JoinedLobby`, `HostedLobbyStage`, `HostedLobbyStart`, `HostedLobbyOpener`, `HostSetupSnapshot`, `HostLobbyDriver` and `HostingMatchSession`.
