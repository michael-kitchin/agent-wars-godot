# Match Banners

The strip of notices at the top of the map in a match between computers, and the clock pill in the top bar. Together they make sure that waiting is never silent.

## Purpose

Say what the match is waiting for, what happened to the connection and when time is about to run out, without blocking the map. The reference is a single-player game and has no such notices, so board 07 and the user's decisions in [multiplayer-v1.md](../multiplayer-v1.md) decide.

## Availability

In a match that this computer hosts or has joined. In solo play nothing is built: no strip, no clock pill and none of the statuses below.

## Information Displayed

- **The strip** sits at the top of the map, to the right of the minimap, and ends 16 px before the console, at 320 to 760 px wide. A banner is a card with a colored dot (red for a loss, amber for a wait, teal for information), a bold title and its sentence, and sometimes one button. A banner takes no focus. A click on a banner with no button reaches the map, and one with a button stops it.
- **The banners,** in this order, and only while their condition holds:
  - *Connection to the host lost.* "Reconnecting, attempt {n} of 10. Your Ready orders are kept on the host." with **Leave match**. It hides every other banner, because their facts are old. The map stays in view and orders stay editable.
  - *A connection that ended for good.* The title says why and the sentence says what to do next, with **Leave match**. Every cause has its own words ([Connection Ends](#connection-ends)).
  - *The match was paused.* "Nobody was connected, so the host waited. It plays on now." It shows for 15 seconds to the first player who comes back to a match that was paused with nobody in it.
  - *{Names} dropped out.* With a question open, the person who may answer reads "The match is paused until you choose what their seat does." with **Answer…**, which opens the drop dialog again. Every other player reads "The host is deciding." While a battle is on, the first sentence says "The battle is paused" in place of "The match is paused", and the second reads "The battle is paused. The host is deciding."
  - *Waiting for {names} to rejoin.* The person in control gets **Stop waiting**. The others read that the host chose to wait. While a battle is on, the sentence says "The battle is paused until {names} is back." for the parties and the watchers alike. A name is the person's own name with the side's name in brackets when they differ, such as "Halyard (Player 2)".
  - *{Names} lost connection.* "Their side plays its standing orders until they rejoin." for a person who is away while no stand-in plays the seat and the match does not wait. This is the only banner that is also filed in Reports.
  - *Waiting for {names} to take their seats.* While a loaded match still waits for human seats that nobody has claimed since the load and the host would hand to an AI commander (the seats that the `players` message flags). Names are the sides' home names. The person in control reads "The match was loaded and waits for every human seat. Give a seat to an AI commander from the Players tab, or wait for its player." with **Players**, which opens the Players tab. Everyone else reads "The match was loaded and waits for every human seat. The host can give a seat to an AI commander." with no button. It sits after the waiting and lost-connection banners and before the clock.
  - *{n} seconds left.* In the last 15 seconds of a clock, with what happens when it runs out.
  - *{Sides} are fighting a battle in {continent}.* "Turn {n} finishes resolving when the battle ends." with **Watch** for a seat that sees the battle's hex, and without it for any other ([tactical-battle-controls.md](tactical-battle-controls.md)). It never names the hex.
- **The clock pill** in the top bar, left of the date: "Turn 1:59", "Beat 0:20" or "Offer 0:45". It turns red in the last 15 seconds and gray, with "(waiting)", while the match is paused, because a clock stops while the match waits. Its tip says what happens at zero. An open offer's clock comes first, then a battle's beat clock, then the turn's. In a battle the pill keeps its place in the bar, left of Settings and right of the battle header, because the header takes the place of the sides, the readouts and the date only.
- **Seat chips** get three more statuses ([top-bar.md](top-bar.md)). The ring with a slash is a person who is away. The diamond is a seat that the stand-in commander plays. The dotted ring is a seat that nobody holds. Each has its sentence as a tip: "Away · standing orders", "Stand-in playing", "Vacant seat".

## Inputs and Responses

- **Leave match** leaves without a question: it is the question. A guest says goodbye to the host and keeps its seat. A host with guests ends the match for them, as the game menu does.
- **Stop waiting** asks the host to stop waiting for every player that the match waits for. The host checks that this client may.
- **Answer…** opens the drop dialog ([players-tab.md](players-tab.md)).
- **Players** opens the console on the Players tab, where Give to AI is ([players-tab.md](players-tab.md)).
- **When a clock runs out,** the host asks every seat that is not ready for its drafts. The client answers with the same orders that Ready sends, through the timed request, and the host keeps the legal ones. The order panel locks when the host marks the seat ready. A toast says what the host dropped: "Time ran out. The host dropped 2 orders from the turn: …", with at most three reasons.
- **The automatic Ready after a battle** does not press while the match is paused or the connection is down.

## Connection Ends

A joined player's connection can end for good in nine ways, and each one is worded by `ConnectionEndText`, in the banner and in the dialog that opens at once:

| Cause | Title |
|---|---|
| The host left | The host left the game. |
| The match is over | The match is over. |
| The host removed the player, or released the seat | The host removed you from the match. |
| The player joined from another computer | You joined from another computer. |
| The dedicated host stopped | The host has stopped. |
| An error on the host ended the match | An error on the host ended the match. |
| The host let a client with no seat go | No seat was open for you. |
| Every attempt to come back failed | The connection to the host could not be restored. |
| The connection closed with no goodbye | The connection to the host was lost. |

Each has a sentence, and **Leave match**. After an error on the host the sentence is "The host's log has the details. Leave to go back to the title screen." Only the one that gave up also offers **Try again**, in the dialog, because the host keeps the seat until it removes the player. The dialog also has **Open log folder**.

**After the result.** A match that has reached its result shows no ended banner and no dialog: the result screen follows. A guest at that screen whose connection ends for good reads the cause in the strip below the result (`ResultEndText`), in one sentence that names the cause with the title above and says what to do:

- A seat that is no longer kept (removed, released, or no seat) says so and offers joining again for another seat from Join multiplayer.
- Retries that ran out point to Recent games.
- A host that left, stopped or closed the game points to Leave in the game menu.
- An error on the host reads "An error on the host ended the match. The host's log has the details. Leave from the game menu to go back to the title screen."

The result stays readable, and the panel shows its solo setup with the sentence, so a new solo match can start.

## States

The strip follows the last facts of the host and the connection, and is redrawn only when its list differs. Before the first message it is empty.

## Invariants

- Every sentence comes from `MatchBanners`, `BannersFeed`, `BattleBannerText`, `BattleWatchText`, `ConnectionEndText`, `ResultEndText`, `ClockModel` or `TimedOrdersText`. The client decides nothing, and `WaitingAdapter` only copies fields.
- A banner's text is drawn as plain text. It may hold a player's name.
- No address, token or password appears in a banner.
- Solo play builds none of it.

## Strategic and Tactical Differences

None. The clock decides when the host commits drafts, and the host decides what is legal.

## Several Humans

This element is for them. See [multiplayer-v1.md](../multiplayer-v1.md).

## Related Documents

- [players-tab.md](players-tab.md)
- [top-bar.md](top-bar.md)
- [console-command-bar.md](console-command-bar.md)
- [../ux-specification.md](../ux-specification.md), Banners

## Known Deviations

- **Banners are one line of bold title and text,** where board 07 sets the title and the sentence as one paragraph at a larger size. The strip uses the console's type.
- **The seat chips show a mark and a tip,** not the status text under the name that board 07 draws. The reference's chip has a mark only, and the three new statuses follow it. The chips carry a human or AI icon from board 07, because the reference's chip has none, but none says "Timed out: standing orders", as the board's do.
- **The battle banner names the continent.** Board 07's names the hex, which would tell a seat something that fog hides (the user's decision of December 18, 2026).
- **An error on the host has a sentence of its own.** The reference has no network play, so it has no sentence for a fault on the host. The port words it as above, and its text says that the host's log has the details, because the guest has no log of the host to open.
- **Answer… and Try again are not on board 07.** Answer… keeps the question reachable after Decide later. Try again offers the hand retry that the connection already has.
- **The banner of a loaded match that waits for its seats, and its Players button, are not on board 07.** The reference has no network play, so no loaded match of its waits for people. The banner keeps that wait from being silent and leads the person in control to Give to AI on the Players tab.

## Open Questions

None.

## Code Entry Points

`MatchBanners`, `BannersFeed`, `BattleBannerText`, `BattleWatchText`, `ConnectionEndText`, `ResultEndText`, `ClockModel` and `TimedOrdersText` in `AgentWars.Presentation/Players`, `WaitingAdapter` in `AgentWars.Godot/Net`, `BannerStrip`, `ClockPill`, `SeatStatusMark`, `TopBar`, `NetworkResultBar` and `MatchStoppedDialog` in `AgentWars.Godot/Chrome`, and `MatchWaiting` in `AgentWars.Godot/Play`.
