# Players Tab

The console tab that lists who is in a match between computers, and gives the person in control the host's seat controls.

## Purpose

Show every seat with its player or its AI commander, whether a player is connected or away, what the AI commanders cost, and who the match waits for. The reference is a single-player game and has no such tab, so board 05 and the user's decisions in [multiplayer-v1.md](../multiplayer-v1.md) decide.

## Availability

In a match that this computer hosts or has joined. In solo play the tab stays shown disabled, with the tip "Players is not available in this version." It is built from the host's players, pause and commander messages: a seat's row needs no message of its own, because the view names every seat.

## Information Displayed

- **A card for each seat,** in seat order, with the seat's colored number and:
  - **Its name:** "You" for this client's own seat, "Open seat" for a human seat nobody holds, the side's name for an AI seat. A person's seat is named as the top bar names it, with "Played by {name}" in the detail line when the person signed in under another name, as happens in a loaded match.
  - **Small tags:** Host (only on the hosting computer's own row), Stand-in while the stand-in commander plays a dropped player's seat, and AI.
  - **On the right:** the round trip of a connected player in milliseconds, "Away 0:41" for a player who dropped, with the time since the drop, "Open" for an open seat, or "Knocked out".
- **A detail line:** "Human" or the AI commander's model, then the home region of the seat ("Human · N. America"). A part that repeats the one before it is left out. A seat that an AI commander plays, or that the stand-in plays for a player who dropped, adds "Cost so far $0.00" and the number of consultations, then "last consult 0:12 ago" once a consultation has finished. The host sends both times as elapsed milliseconds, never as clock times, and the client adds its own elapsed time and redraws once a second while a row shows one. Costs show to every player, as the user decided, and a guest sees the cost of every AI seat. No key, prompt or activity log is ever sent.
- **A red outline** on the row of a player who is away, and on any other row that the match waits for.
- **The header's subtitle** counts the human seats, open ones included: "2 players".
- **HOST CONTROLS,** for the person in control only: Copy join address, Save match (disabled, with the tip "The host saves the match by itself, every turn."), and on the hosting computer Open to players or Stop letting players in. A closed door shows its sentence above them.

## Inputs and Responses

- **Stop waiting** or **Wait for this player** on the row of a player who is away, for the person in control. The button is worded by what a press does. The host decides whether the match waits for that player.
- **Release seat** on a row whose player is away, and **Remove player** on a human seat that someone holds and that is not this client's own or the host player's. Both ask first with the sentences of `RemovePlayerText`. The wording is "Remove player", not "Kick".
- **Give to AI** on a human seat that the host flags with `canHandToAi`, for the person in control: a seat of a loaded match that no one has claimed since the load, whether its row reads Open seat or Away (where Release seat stays beside it). It asks first with the sentences of `HandToAiText` ("Give {home} to an AI commander?", and that a scripted commander plays the seat from this turn and only a later load can give it back), then sends the handover. The host re-checks every rule and answers a refusal as it does for Release seat. Solo play never shows it, because a solo load hands every other human seat to the AI before the start.
- **Answer…** on the row that a drop question is open for. It opens the drop dialog again after the person closed it.
- **Copy join address** puts the address on the clipboard and toasts "Join address copied". On the hosting computer it is disabled while the door is closed, because there is no address to join by. A guest copies the address that it joined by.
- **Open to players** opens the same dialog as the lobby, and only its button starts the listener. A busy port is a sentence. Stop letting players in opens that dialog too, and its button closes the listener and keeps the players who are connected.

### The drop dialog

When the host says that a question is open and this client may answer, a dialog names the player who dropped and offers three answers: wait for them, run standing orders, or hand the seat to an AI commander.

- **It blocks nothing.** "Decide later" closes it, the match stays paused, and the question stays on the player's row. The first answer, from anyone, closes it for everyone.
- **With no stand-in commander,** the third answer is disabled on the host player's computer, with the tip "No stand-in commander is set up" and the sentence "Set up a stand-in commander in the lobby to use this." A guest's computer cannot tell whether one is set up, so it offers the answer and the host refuses it when there is none.
- **On a dedicated host** it opens for the player in control, and for every other seated player once the question has been open for two minutes, with the sentence that says so.

### Leaving

The game menu's Leave match and Quit use `LeaveMatchText`. A guest is told that its seat is kept, and leaves by saying goodbye to the host. A host with other players is told that the match ends for everyone. A host with nobody else asks as in solo play. Closing the window follows the same path without a question.

## States

The tab shows the last players message. Before the first one arrives, in a match with one person, the rows come from the view alone. While the connection is down the tab keeps the last rows.

## Invariants

- Every sentence comes from `PlayersTabModel`, `DropDialogModel`, `RemovePlayerText` or `LeaveMatchText`. The client decides nothing, and the host checks every press.
- No address, token or password is shown except the join address that the person in control copies.
- Other people's AI seats are read-only: the Command tab of a guest has no controls in a match between computers. The host player's Command tab has the solo controls.

## Strategic and Tactical Differences

None. The tab does not touch the rules.

## Several Humans

This tab is for them. See [multiplayer-v1.md](../multiplayer-v1.md).

## Related Documents

- [console.md](console.md)
- [game-menu.md](game-menu.md)
- [network-lobby.md](network-lobby.md)
- [../ux-specification.md](../ux-specification.md), Players Tab

## Known Deviations

- **Costs show to everyone,** not only to the host as board 05's note says. The user decided that every player sees what the AI commanders cost.
- **"Remove player," not "Kick,"** by the user's decision.
- **No Mute chat, Seat options, Resume, Turn timer or Change model buttons.** The plan leaves them out. The match's options live in Settings. There is no Stop commander button either, because commanders cannot be changed during a hosted match yet.
- **No "home held" percentage** on a row, because the host does not send one.
- **An AI row names no doctrine.** The host does not send one, and the user chose to keep it out (December 23, 2026). The board's "Dropped" reads "Away" here, as the tab already did.
- **Copy join address, the door's button, Release seat, Give to AI and Wait for this player** are not on board 05. Give to AI takes the words of the lobby's seat drop-down. The header has no "Host view" line and no NEW tag.
- **The drop dialog is plainer than the board's.** It has no numbered flag and no NEW tag, and the map is not dimmed behind it, because the dialog blocks nothing. It says that the orders the player already committed stay.
- **The date block and Ready do not say that the match is paused,** as the board's do ("Paused by host", "Ready · paused"). The banner and the gray clock pill say it.
- **Only the hosting computer's own row has the Host tag,** because the host does not say which seat is its player's.
- **The cards use the console's own look,** not board 05's exact spacing.
- **The drop dialog has Decide later,** which board 05 does not show, so that the dialog blocks nothing and the question stays on the player's row.

## Open Questions

None.

## Code Entry Points

`PlayersFeedModel`, `PlayersTabModel`, `DropDialogModel`, `RemovePlayerText`, `HandToAiText` and `LeaveMatchText` in `AgentWars.Presentation/Players`, `PlayersAdapter` in `AgentWars.Godot/Net`, `PlayersTab`, `DropDialog`, `ConsoleFrame` and `OpenToPlayersDialog` in `AgentWars.Godot/Chrome`, and `MatchPlayers`, `HostDoor` and `GameMenuHost` in `AgentWars.Godot/Play`.
