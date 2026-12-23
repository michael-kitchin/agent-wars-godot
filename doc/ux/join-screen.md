# Join Screen

The screen where a player types a host's address and joins a match that runs on another computer.

## Purpose

Let a player sign in to a host with a name, an address and, when the host set one, a password, or come back to a seat from the list of recent games. Joining needs no OpenRouter key, because the host's computer runs the game and every AI seat.

## Availability

Join multiplayer on the [title screen](title-screen.md) opens it. The launch option `join=<address[:port]>` opens it and signs in at once (see Inputs and Responses). It is not shown during a match. The reference is a single-player game and has no such screen, so its look follows the [new-game screen](new-game-dialog.md): the dark ground, the top bar with a Back button, and a bordered panel.

## Information Displayed

Every text comes from `JoinModel` and `RecentGameRows` in `AgentWars.Presentation/Network`, and the screen decides nothing.

- The bar reads "Join multiplayer", with Back at its left.
- Your name, with the hint "Shown to the other players. Up to 16 characters." The saved nickname fills it.
- Host address, with the placeholder `192.168.1.20:47800`. A text that is not a name or an IP address with an optional port gets the sentence under the field. A name is the default port 47800 when it has none.
- Password, shown as dots, up to 64 characters. The field says "Password, if the host set one".
- The note "The host's machine runs the game and every AI seat. Joining needs no OpenRouter key."
- The connection warning, one sentence of `AgentWars.Host` (`ConnectionWarning.Text`) that the client hands to the model as a string. It says what the encryption does and does not do.
- A status line: "Connecting…", "Signing in…", or the host's sentence for a refusal, in the error color. Fields keep their values after a refusal.
- Join lobby, enabled when the address is valid and the password is not too long. Cancel shows while an attempt runs.
- Recent games, newest first, up to eight: the address, "As {name} · {when}", and Rejoin when a token is kept for the host, or Join when not. A small cross removes an entry.

## Inputs and Responses

- Join lobby, or Enter in a field, starts an attempt on the thread pool. Connecting, stretching the password and signing in never run on the main thread, and a frame never waits for them.
- Cancel stops the attempt. Back stops it and returns to the title screen.
- Rejoin signs in at once with the token, with no password. Join fills the name and address and puts the cursor in the password field.
- A sign-in that works clears the password field, and the player lands in the [multiplayer lobby](network-lobby.md), or, for a player who comes back to a running match, in the loading screen and the match.
- `join=<address[:port]>` signs in at once, with `player=<name>` as the name. The password comes only from the environment variable `AGENT_WARS_MATCH_PASSWORD`, because other programs can read a command line, and a `password=` option is refused without being echoed. The launch option uses the token of a recent game of the same address, so it rejoins a kept seat. `match=`, `load=`, `recording=`, `map=` and the other options that start or open something else clash with `join=` and are ignored with a problem.
- Closing the window while connecting ends the connection and the program waits for it, as for every match.

## States

Editing, connecting and signing in. Only editing lets the fields change. A refusal goes back to editing with its sentence. A player who is in a lobby or a match and loses the connection sees the attempts to come back there, and not on this screen.

## Invariants

- The password is never logged, saved, shown or echoed. It is read from the field once, passed to the sign-in, and the field is cleared when the sign-in works. A refused attempt keeps it in the field so that the player can fix a typo.
- A sentence about a host names no address, and nothing here logs the text that a stranger sent.
- Every control that a model disables is disabled, and the host checks every request again.

## Strategic and Tactical Differences

None. The screen exists before any match.

## Several Humans

The whole screen is for several humans. Names may repeat among players, so the seat's numbered flag, and not the name, tells players apart on the later screens.

## Related Documents

- [title-screen.md](title-screen.md)
- [network-lobby.md](network-lobby.md)
- [../multiplayer-v1.md](../multiplayer-v1.md)
- [../ux-specification.md](../ux-specification.md), Join

## Known Deviations

- **The reference has no join screen.** The mockups decide its look, with the look of the new-game screen's panel.
- **The form is a screen of its own.** Board 1 draws it beside the title's menu. Here it opens from Join multiplayer, so the title screen stays short.
- **Recent games are listed here,** and board 1 shows them on the title screen. A row shows the address, the player's name and when it was played. The board's row names the game, the map and the turn, which the client does not keep about a host.
- **The password field, the connection warning and the cross that removes an entry** are not on board 1.
- **No Copy of the address, no scan for hosts and no join code.** The first release joins by address only.
- **A secure connection that cannot be set up has its own sentence.** When something answers at the address but no secure connection can be made, the form reads "Something answered at that address, but a secure connection could not be set up. It may not be an Agent Wars host." and not "No host answered at that address." The reference has no such screen, and the sentence tells the player that the address is wrong.
- **The status says "Connecting…" while the password is stretched,** because the connection does not tell the two apart. "Signing in…" shows once the host has answered.
- **A bar while the host is reached.** The reference shows only the status words while a join connects. Here a 300 by 10 px bar flows under the status line after 2 seconds of connecting, signing in or reconnecting, because the wait can pass 10 seconds over a network ([notifications-and-feedback.md](notifications-and-feedback.md), Machine Work).

## Open Questions

None.

## Code Entry Points

`JoinModel`, `JoinInput`, `RecentGameRows` and `NetworkLaunchOptions` in `AgentWars.Presentation`, `JoinScreen` and `NetworkFrame` in `AgentWars.Godot/Chrome`, `JoinFlow` and `JoinedMapLoad` in `AgentWars.Godot/Play`, and `RemoteConnection` in `AgentWars.Host/Clients`.
