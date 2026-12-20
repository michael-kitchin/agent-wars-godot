# Players Tab

The console tab that lists who is in a match between computers, and gives the person in control the host's seat controls.

## Purpose

Show every seat with its player or its AI commander, whether a player is connected or away, what the AI commanders cost, and who the match waits for. The reference is a single-player game and has no such tab, so board 05 and the user's decisions in [multiplayer-v1.md](../multiplayer-v1.md) decide.

## Availability

In a match that this computer hosts or has joined (built with G6.1). In solo play the tab stays shown disabled, with the tip "Players is not available in this version." It is built from the host's players, pause and commander messages: a seat's row needs no message of its own, because the view names every seat.

## Information Displayed

- **A card for each seat,** in seat order, with the seat's colored number, its name ("You" for this client's own seat, "Open seat" for a human seat nobody holds, the side's name for an AI seat; a person's seat is named as the top bar names it, with "Played by {name}" in the detail line when the person signed in under another name, as happens in a loaded match) and small tags: Host (only on the hosting computer's own row), Stand-in while the stand-in commander plays a dropped player's seat, and AI. On the right: the round trip of a connected player in milliseconds, "Away" for a player who dropped, "Open" for an open seat, "Knocked out".
- **A detail line:** "Human" or the AI commander's model, then the home region of the seat ("Human · N. America"). A part that repeats the one before it is left out. A seat that an AI commander plays, or that the stand-in plays for a player who dropped, adds "Cost so far $0.00" and the number of consultations. Costs show to every player, as the user decided, and a guest sees the cost of every AI seat. No key, prompt or activity log is ever sent.
- **A red outline** on a row that the match waits for.
- **The header's subtitle** counts the people: "2 players".
- **HOST CONTROLS,** for the person in control only: Copy join address, Save match (disabled, with the tip "The host saves the match by itself, every turn."), and on the hosting computer Open to players or Stop letting players in. A closed door shows its sentence above them.

## Inputs and Responses

- **Stop waiting** or **Wait for this player** on the row of a player who is away, for the person in control. The button is worded by what a press does. The host decides whether the match waits for that player.
- **Release seat** on a row whose player is away, and **Remove player** on a human seat that someone holds and that is not this client's own or the host player's. Both ask first with the sentences of `RemovePlayerText`. The wording is "Remove player", not "Kick".
- **Answer…** on the row that a drop question is open for. It opens the drop dialog again after the person closed it.
- **Copy join address** puts the address on the clipboard and toasts "Join address copied". On the hosting computer it is disabled while the door is closed, because there is no address to join by. A guest copies the address that it joined by.
- **Open to players** opens the same dialog as the lobby, and only its button starts the listener. A busy port is a sentence. Stop letting players in closes the listener and keeps the players who are connected.

### The drop dialog

When the host says that a question is open and this client may answer, a dialog names the player who dropped and offers three answers: wait for them, run standing orders, or hand the seat to an AI commander (disabled, with the tip "No stand-in commander is set up" and the sentence "Set up a stand-in commander in the lobby to use this." on the computer that knows there is none). It blocks nothing: "Decide later" closes it, the match stays paused, and the question stays on the player's row. The first answer, from anyone, closes it for everyone. On a dedicated host it also opens for another player after the host has been silent for two minutes, with the sentence that says so. A guest's computer cannot tell whether a stand-in is set up, so it offers the answer and the host refuses it when there is none.

### Leaving

The game menu's Leave match and Quit use `LeaveMatchText`. A guest is told that its seat is kept, and leaves by saying goodbye to the host. A host with other players is told that the match ends for everyone. A host with nobody else asks as in solo play. Closing the window follows the same path without a question.

## States

The tab shows the last players message. Before the first one arrives, in a match with one person, the rows come from the view alone. While the connection is down the tab keeps the last rows.

## Invariants

- Every sentence comes from `PlayersTabModel`, `DropDialogModel`, `RemovePlayerText` or `LeaveMatchText`. The client decides nothing, and the host checks every press.
- No address, token or password is shown except the join address that the person in control copies.
- Other people's AI seats are read-only: a guest's Commander tab has no controls.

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
- **No Mute chat, Seat options, Resume, Turn timer or Change model buttons.** The plan leaves them out. The match's options live in Settings, and the Commander tab holds the commanders.
- **No "home held" percentage** on a row, because the host does not send one.
- **Only the hosting computer's own row has the Host tag,** because the host does not say which seat is its player's.
- **The cards use the console's own look,** not board 05's exact spacing.
- **The drop dialog has Decide later,** which board 05 does not show, so that the dialog blocks nothing and the question stays on the player's row.

## Open Questions

None.

## Code Entry Points

`PlayersFeedModel`, `PlayersTabModel`, `DropDialogModel`, `RemovePlayerText` and `LeaveMatchText` in `AgentWars.Presentation/Players`, `PlayersAdapter` in `AgentWars.Godot/Net`, `PlayersTab`, `DropDialog`, `ConsoleFrame` and `OpenToPlayersDialog` in `AgentWars.Godot/Chrome`, and `MatchPlayers`, `HostDoor` and `GameMenuHost` in `AgentWars.Godot/Play`.
