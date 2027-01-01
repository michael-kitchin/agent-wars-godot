# Multiplayer

*Version 1.0, December 2026. This document describes how a match with several humans works in the Godot port. Everything here is built. "Decided" marks a choice of the user's, with its date, and those choices bind the code.*

A match holds two to six seats, each led by a person or by an AI commander. People play from one computer or from several, over an encrypted connection, and one host owns the match. This document says what each person sees and may do, how joining, dropping out and coming back work, and which rules of the reference change. The projects, classes and messages behind it are in [architecture-v1.md](architecture-v1.md), and the screens are in [ux-specification.md](ux-specification.md).

---

## Goals and Non-Goals

**Goals:**

- Any mix of human and AI seats in one match, from two sides up to the map's maximum: six on the global map, and three to six on a regional map (see How Many Sides).
- That includes matches with no AI seat at all (see Matches With No AI Seats).
- The single-player game stays exactly as good. It is simply a match with one human seat.
- Watching an AI-only match (the reference's Observe mode, used for the YouTube matches) keeps working.
- LAN play, and play with a host whose port others can reach directly.

**Non-goals for the first release:**

- NAT traversal, relay servers, matchmaking and accounts. Steam invites come later, with the free Steam build.
- Asynchronous play by exchanging turn files. The reference style guide lists this as an unbuilt target. It stays a candidate after the first release.
- Binding alliances, shared vision or shared victory. Every side still plays for itself, as in the reference.
- Spectators who are not seated. Possible later, since a spectator is a client with an omniscient or chosen-seat view.

---

## Who Is Who

| Role | What it means |
|---|---|
| Host | The process that owns the match. It runs inside one player's game or as a dedicated host with no window |
| Host seat | The human seat of the player whose game hosts the match. In a match that the console starts, the first human seat. It controls the match options. A dedicated host has none (see Dedicated Hosts) |
| Player in control | Who makes the host's choices now. In a match that a player hosts, the host seat. On a dedicated host, the connected player with a human seat who signed in first. That player may start the match, release a seat, remove a player and answer for a dropped one, but may not change options or commanders |
| Human seat | A side played by a person, claimed by one connected client or vacant |
| AI seat | A side played by a commander through the host's commander pool |
| Stand-in seat | A human seat that the stand-in commander plays until its player returns. It still counts as a person's seat |
| Neutral | Not a seat. Units of a knocked-out side and unclaimed land, as in the reference |

---

## The Turn With Several Humans

The reference's WEGO turn already suits networking: everyone commits, the engine resolves, everyone sees the result.

1. **Planning.** Each human plans in their own client against their own view. AI consultations run on the host at the same time.
2. **Ready.** Each human marks Ready and may take it back until the turn resolves. The client holds Ready only while an AI commander or a stand-in is planning, as the reference does. Each client shows who is still planning, human or AI.
3. **Resolve.** When every human seat is Ready and every AI consultation has settled or timed out, the host resolves the turn. The first turn also waits until every human seat has been claimed once, so the turns do not run out before anyone joins. A seat that was left empty on purpose at the start of a dedicated host's match does not hold it up.
4. **Playback.** Each client plays back the resolution as its seat saw it. Nobody waits for another client's animation.

### What Each Client Plays Back

The host sends each seated client one `turnPlayed` message for the turn, built for that seat. The new view can arrive before it on a slow connection, and the client then holds the view until the playback is there. The playback is a description for the eye: the state in the next `seatView` stays the truth.

- **Moves.** A move's two ends are each judged by what the seat saw at that time: the start by what it saw before the turn, and the end by what it sees after. So a hex that comes into sight only afterwards does not tell who stood there.
- **Fire and flights** are judged by what the seat saw before the turn. A shot from a hex the seat did not see has no origin and no owner, and all such shots at one hex are one row, so their number is not told. A striker's attack die is sent only with its flight's origin or to its owner. A seat's own return fire at an attacker it did not see is not sent. Missile launches show no origin to other owners.
- **Losses** are the ones in the seat's combat report, grouped by the stage that ended with them.
- **Battles elsewhere.** `UnseenBattles` holds the names of the continents where fighting happened on hexes that the seat did not see before or after the turn and took no part in. The names are sorted and without repeats, with one empty name for a fight on a hex that no continent covers. The list is empty with fog off, and the seat never learns a hex, a side or a count from it.
- **Cargo** has a move of its own beside its carrier's, because the view shows it as a unit too. Only its owner, and an observer of every side, is told that it rode along. A unit that goes ashore from a hidden ship has a move with no start, so it does not tell where the ship is. Infantry that was dropped and moved on in the same turn starts its move on the drop's target, so that start is sent only when the target was in sight before the turn. Neutral's transports follow the same rules as any other side's.
- **What AI commanders do afterwards,** such as boarding a ship, going off one or taking a new standing order, moves no unit to another hex. It isn't part of the playback and shows in the next view.

An observer of every side has no seat, so its view update and the end of the match carry each seat's last report (`Reports`), which the client merges into one turn summary. An observer who views as one seat, and a player, get none.

### The Turn Timer

The turn timer is optional: off (the default), or 2, 3, 5, 10 or 15 minutes. When it runs out, human seats that are not Ready commit what they have. It never cuts off an AI consultation, which keeps its own deadline.

**When the turn clock runs:**

- It is ready to run when a turn opens for planning and every human seat has been claimed. It starts when every connected, active human's playback has finished, or 60 seconds later at the latest.
- A player who drops or is removed during the playback no longer counts. A player who joins later does not move the clock.
- It stops during a battle, while the offers of a resolution are open, and while the match is paused. It then goes on with the time that was left.
- Each turn starts a new clock, and a change of the option takes effect when the next turn opens.

**When it reaches zero:**

1. The host asks each connected human seat that is not Ready for its draft orders (`sendNow`). The client sends them by itself (`timedReady`).
2. The host keeps the legal orders and drops only the bad ones, and tells the seat what it dropped.
3. A seat that does not answer within 5 seconds commits nothing and plays its standing orders. So does a player who joins after that.
4. From zero on, nobody can take Ready back or start a battle in that turn. An edit within the 5 seconds still counts.
5. The turn resolves when the AI consultations have settled.

**Battles have clocks of their own** whenever the turn timer is on, with no separate option. Each lasts a quarter of the turn time, at least 30 seconds and at most 2 minutes:

- **The beat clock** starts when a beat opens for a human party that is connected, or when one returns during the beat. It does not wait for AI sides that still plan the beat. At zero the party's drafts are sent in the same way, and a party that does not answer commits no orders.
- **The offer clock** starts when a battle offer reaches a seat. At zero the offer counts as Ignore.

The host sends `clock` messages so that each client can show the time. A beat clock goes only to seats that see the battle's hex, and an offer clock only to the seat that is asked. A match with the timer off sends none.

---

## When a Player Drops

A player drops when the connection is lost or when they leave. The seat is kept for them either way (see Kept Seats and the Rejoin Token).

Orders that a player committed before dropping still count for that turn, because marking Ready was a commitment and losing a connection does not take it back. A player who reclaims the seat before the turn resolves finds it still Ready, and may take that back or send new orders.

What happens to the seat meanwhile depends on the match option **Player drops**, which is either Standing orders or Pause and ask the host. The person in control may also set **Wait for this player** for one seat on the Players tab, under either option. It stays set until it is changed.

### Standing Orders

This is the default. The seat runs on its standing orders, like an AI seat whose consultation timed out, and the match goes on with no pause.

### Pause and Ask the Host

The match pauses when the player of an active seat drops, and the person in control answers what the seat does (`answerDrop`):

| Answer | What it does |
|---|---|
| Wait | The match stays paused until the player returns or the answer changes |
| Standing orders | The seat plays its standing orders until the player returns, through every later turn, offer and battle |
| Stand-in | The stand-in commander plays the seat until the player returns. Without one, the answer is refused with "No stand-in commander is set up." |

- **While the match is paused,** the host resolves no turn or beat, starts no consultation and no battle, and answers no battle offer for the absent seat. Connected players may still plan and press Ready. The clocks stop. The host writes the match file when a pause begins, and every seated client is told who is waited for (`matchPause`).
- **On a dedicated host,** any connected player with a seat may answer too, two minutes after the question opened (**decided December 18, 2026**). The first answer counts, and a new question starts the two minutes again. A match that a player hosts has no such rule, because its player is at that computer.
- **No question opens** for a seat that was knocked out, released or removed, or that nobody has claimed yet.

### A Battle That Waits for Its Players

When every human party of a battle has dropped, the battle pauses for them (**decided December 16, 2026**). It plays no beat, writes nothing to the match file and calls no model, and every client's view says that the battle waits (`battlePaused`). A player who reclaims a party's seat gets the battle as it stands and carries it on.

Other people may be waiting, and a battle between a human and an AI side has no beat limit, so the wait can be ended. The person in control answers "standing orders" for the absent players, under either option, or another player does under the two-minute rule. The absent seats then take back their plans for the beat and leave the battle, and the turn goes on. Releasing a seat or removing its player has the same effect. Another battle of that seat that waits in the queue is left in the same way when its turn comes.

While another human party is still there, the absent party misses its beats with empty orders instead.

### The Stand-In Commander

**Decided December 12, 2026.** Handing a seat to an AI uses one stand-in commander, set up on the host with its own model, key, reasoning, provider and doctrine, like any AI seat's commander. It is optional in any match, including one with no AI seats. Several handed-over seats may use it at once, each with its own consultations and memory.

**Setting it up:**

- The host player sets it up in the lobby, also in the lobby of a saved match, when Player drops is Pause and ask the host.
- The console takes `--stand-in-model` and its sister options, and a dedicated host reads `standIn` from its settings file. Both read the key only from `AGENT_WARS_STAND_IN_KEY`.
- Without a set-up, the seat cannot be handed over, and the host can still wait or run standing orders. No other commander's key is used instead.
- It makes no model call, and costs nothing, until a seat is handed over.

**Taking over:**

- It starts with the next planning phase, so the player's orders for the turn in progress stand, or the seat plays its standing orders. A seat that is in a battle changes hands at once and is played as an AI party.
- The match waits for the stand-in's plan as for any commander's, and no longer for the absent player.
- In a battle against a person, the stand-in cannot leave: only the person's exit ends the battle early. Two stand-ins end a battle only when both exit, as two AI sides do.
- The change touches only that seat's part of an open battle. What the other party gave for the beat stands.

**What others see.** The seat's status stays "human" and carries a stand-in mark. Its model, state and cost show as for an AI seat. Every rule that counts people counts the seat as a person's: the pause, who may claim the seat, the battle options, the sight lines of an observer and the statistics.

**Diplomacy.** The stand-in acts like any AI commander: it sends and receives messages and makes agreements in the seat's name. Its messages are marked as coming from the stand-in, and the option for AI-to-AI messages applies to it. It never sees Public, the player's earlier messages, or a direct message from another human, which waits for the player.

**Privacy.** **Decided December 18, 2026:** other players cannot read the stand-in's private notes until the match ends, and the seat's own player can read them after returning. **Decided December 20, 2026:** a person who takes the seat after a release or a removal reads them too, as the seat's history goes with the seat.

| What the stand-in made | Other players and observers | The person who has the seat back |
|---|---|---|
| Public broadcasts | At once | At once |
| Messages it sent or received | As for any human's messages | At once |
| Strategy notes | When the match has ended | At once |
| Agreements, with reasons, verdicts and attacks | When the match has ended | At once |
| Stances and postures | When the match has ended | When the match has ended |
| The seat's row in the charts | When the match has ended | At once, as their own side |

**When the player returns,** claiming the seat or rejoining gives it back at once:

- The consultation in progress is released, and a late answer commits nothing. The stand-in's own plan for the turn is withdrawn, and its memory is dropped.
- Changes it already made to the seat, such as standing orders and build queues, stay until the player changes them.
- Other commanders may still expect the seat to keep the stand-in's agreements, though the engine enforces none of them on a human. The agreement records have no effect while the player holds the seat, because a human keeps none.
- A choice of the stand-in that was not applied yet is forgotten. The person in control may also take it back with another answer.

### When Nobody Is Connected

**Pause on disconnect** is a match option for when no human is connected at all. It is separate from Pause and ask the host, which covers one player dropping while others are still there. It applies to matches with at least one human seat still in play, so an AI-only match is never paused.

| Value | What happens when every human has disconnected |
|---|---|
| **Any match** (the default) | The match pauses, with or without AI seats |
| **All-human matches only** | A match with no AI seat pauses. A match with AI seats plays on, with the vacant seats on standing orders or with the stand-in if they were handed over, and its model calls keep costing money |

When a match pauses, the host saves it, stops the clocks, resolves nothing and starts no new AI consultation. A consultation that is already running may finish, and its orders are kept. The match resumes when any human rejoins, and the other vacant seats then follow the rules above. The first human who comes back is told that the match had been paused.

A pause begins only with a drop, never because nobody has connected yet, so solo play, the console and a loaded match do not begin paused. A person counts as connected when their client holds a human seat, also a knocked-out one that watches. A match with no active human seat left never pauses.

### States That Wait on Purpose

- **Nobody is connected,** also on a dedicated host. The match is saved and costs nothing while it waits, so an operator can stop the program and load the match later.
- **A battle whose only human party is gone,** with nobody else connected and Pause on disconnect set to all-human matches. It waits for any player, and it calls no model.
- **The person in control chose to wait.** They can change the answer, and so can whoever has control next.

---

## Joining and Rejoining

**Decided December 12, 2026, with the encryption added on December 18, 2026.** A host accepts connections from its own computer only, unless it is told to listen on every network: with Open to players in the game, `--listen network` on the console, or `listen` in a dedicated host's settings file.

### Signing In

Inside the encrypted connection, the host and the client exchange a greeting, a sign-in and an answer before anything else. Nothing unsigned reaches a lobby or a match.

- **The password** is optional, 1 to 64 characters. Without the right one, a client sees nothing about the match and cannot claim a seat. It is never sent: the client proves that it knows a key stretched from it, and the host proves the same back. The console and the launch options read it only from the environment variable `AGENT_WARS_MATCH_PASSWORD`, because other programs can read a command line.
- **The versions and the map** must match. A client of another version, or without the host's map, is refused with one sentence. The version has two parts, the game's and the protocol's, and the protocol is number 7 since the replay messages carry one timeline of turns and beats, after 6 for every seat's report in replay steps of every side and the steps that sub-units have lost in battle views, 5 for service records in views and births, 4 for step losses in views and the lobby's game setup, 3 for the request that sends many build edits at once (`editBatch`) and 2 for the goodbye that says an error on the host ended the match and the replay requests, so a host and a client from before it refuse each other.
- **A refusal** is always one sentence, such as "The password is wrong." The `join` program prints it alone and exits with 1.
- **No answer.** A player's first connection tries again for 30 seconds while nobody listens, a handshake runs out of time, or the sign-in gets no answer, so a host that is busy or still starting does not turn the player away. After that, a client that heard nothing, or whose connection was cut before the sign-in was done, reads "The host did not answer in time. Try again in a moment." Only a reply that is no sign-in marks a wrong program.

### What the Encryption Does and Does Not Do

Every connection between computers uses TLS, and no option turns it off. The host makes a new certificate for each run, and nobody vouches for it, so a client cannot check it the usual way.

- **Somebody who only listens** learns nothing: not the match, the token, or a proof to test passwords against.
- **Somebody between the two computers, with a password set,** must show a certificate of their own. Each side puts the fingerprint of the certificate it sees or uses into its proof, so the proofs do not match and both sides stop. That attacker still holds one proof of the client and can test guesses against it offline, so a long password matters.
- **Without a password,** a new player cannot tell a false host from the true one. The host's screen and the join screen say so, in the words of `ConnectionWarning.Text`. A returning player can tell, because the token's proof covers the fingerprint too.
- **A client that typed a password** stops when the host asks for none, because a false host could otherwise skip the check by not asking.

### Kept Seats and the Rejoin Token

When a signed-in player takes a seat, the seat is kept for them, and the host gives that client a random token, sent once inside the encrypted connection.

- **Coming back.** Only a client with the token can take the seat back, until it is released. The token stands in for the password, and a valid one is let in also from an address that is blocked and on a host that is full.
- **Two connections.** A rejoin with a valid token replaces the player's old connection at once, even when the host still counts it alive. The seat changes hands in one step, so nobody sees it vacant, and no question or pause starts.
- **Asking for a kept seat** is refused, whether its player is connected or away.
- **Tokens belong to one run of the host.** After a load, every human seat is vacant and open again.

**Opening a kept seat.** The person in control may release a seat whose player is away, or remove a player, connected or away. Both open the seat to anyone, end the token and delete the messages that the player had not sent. The seat follows its standing orders until somebody claims it. A removed player may sign in again as a new player, and the host seat cannot be removed.

**The next person in the seat** takes over the side as it stands, after a release, a removal or a load. They can read every message the side sent or received, including the direct messages of the person before them, and the notes and agreements of a stand-in that played the seat. **Decided December 20, 2026:** that stays so. The seat's history, its stand-in's notes and agreements go with the seat, while other players still read none of a stand-in's private records before the match ends.

**Players without a seat.** A client that signed in and holds no seat is told the list of players and nothing else about the match, and may only claim a seat. A client that came over the network must hold a human seat to observe, so a stranger cannot read every side or hold up the match.

- In a running match it is let go after two minutes without a seat, and may sign in again. In a lobby it is let go after the same time, but only while the host has no room for another connection.
- A new player who signs in to a running match when every human seat is held or kept is refused with "Every seat of this match is taken."
- A player who holds no seat is forgotten when their connection ends.

**A knocked-out seat that nobody holds or keeps** is open to a new player, who can only watch. So a friend who is out may join a loaded match to see the end, as far as the option Knocked-out players see allows.

### Leaving and Lost Connections

- **Leaving** counts as a drop at once, and the seat and the token are kept (**decided December 18, 2026**). When the host player leaves, the match ends for everyone, after a question that says so.
- **Goodbyes.** When the host ends a connection on purpose, it says why first: the host left, the match is over, the player was removed, the player's newer connection replaced this one, the host stopped, an error on the host ended the match, or the client held no seat. A client that was told does not try to come back.
- **Heartbeats.** Both sides ping every 5 seconds, and treat 20 seconds without a single received byte as a lost connection. A big view over a slow line is not mistaken for silence, and one message may take two minutes at most. Time in which a side chose not to read does not count against the other.
- **Coming back by itself.** A client that holds a seat signs in again with its token after a lost connection, 10 attempts in all: the first at once, then after 1, 2, 4 and 8 seconds, then 15 seconds apart. After the last, the player may retry by hand. The attempts stop at once for a goodbye, a refusal, a host with another certificate and a host of another run.
- **What survives.** Draft orders live on the player's computer and stay. A request that was on its way when the connection broke is not sent again.
- **With no seat** there is no token, so a lost connection ends, and the join screen opens with its fields kept.

### Recent Games

The client keeps up to eight hosts, with the address, the port, the player's name, the last use, and the token of a kept seat. The file is encrypted for this Windows user (**decided December 18, 2026**). Where no such encryption exists, the list stays in memory only. It never holds the password.

The token is dropped when the player was removed, when the host left or stopped, or when the seat is no longer kept. It stays when the player leaves, when the match is over, because the host can open the lobby again, when another run of the host answers, and when the host cannot be reached.

### Limits on Strangers and Hosts

Every byte from the network is treated as hostile.

| What | Limit |
|---|---|
| A connection that has not signed in | 4 KiB a message, 10 seconds for the handshake and 10 more for the sign-in |
| Connections that have not signed in | 8 at once, 4 from one address |
| Signed-in connections | 12 |
| Wrong passwords or tokens | Each is answered after a second, and 5 from one address within a minute block passwords from that address for a minute |
| Requests of a signed-in client | Slowed down above 40 a second, never cut off |
| A patrol, a build queue | 64 waypoints, 100 entries |

A client guards itself against its host too. It bounds lists and texts before a screen sees them, ends the connection after 16 messages that it has to refuse, and stops reading while 1,024 updates or 64 MiB wait.

Passwords, proofs, tokens, nonces and network addresses never go into a log, a save or a recording. Refused connections are logged once a minute for each reason, with a count and nothing about who they were. The encryption, the proofs and the limits are described in [architecture-v1.md](architecture-v1.md), Connections as Built.

---

## The Lobby

Before a match, the players gather in a lobby. It holds the map, the seats, the match options and a chat, and every client sees the same state. The screen is in [ux/network-lobby.md](ux/network-lobby.md).

**Every player** may take an open human seat and leave it, pick a home region, change their name and write in the chat. Two seats cannot share a home. The chat takes 300 characters a line and one line a second after a burst of five, shows the last 100 lines to a player who arrives later, and is never logged, saved or carried into the match.

**The host player** also:

- changes the map. That opens every seat and clears the homes, and it is refused while a connected player lacks the map or when the map takes fewer sides than the lobby has.
- makes each seat human, AI or closed, and names an AI seat's commander and model. A key never enters the lobby's messages.
- sets the match options, which every guest can read before taking a seat.
- opens the door to other computers and closes it again.

A change that takes a seat away from a player who sits there needs a confirmation, which names them. On a dedicated host the settings file decides all of this, and nobody can change it in the lobby.

**Starting.** The person in control starts the match. The lobby names what the start waits for: an empty human seat, a player who is away, a player with no home, or fewer than two sides. An AI seat with no home gets a free one that no player picked.

**Empty seats.** In a match that a player hosts, an empty human seat blocks the start, and the host makes it AI or closes it. On a dedicated host (**decided December 18, 2026**) the person in control may start with empty seats after confirming, if at least two sides remain. A new match leaves them out and renumbers the rest. A loaded match keeps them on their standing orders, and they can still be taken later. A seat whose player is away must be released first.

### The Lobby of a Saved Match

The map, the options, the homes and the AI commanders are fixed by the file. Anyone may take any active human seat, and a knocked-out seat may be claimed but is not needed. A finished match is refused.

A player opens a saved match with Load saved match in the host's lobby, or with the launch options `host=on load=<file>`. The button's dialog asks who sits where, and may give a human seat to the AI. Opening the file closes the lobby that was open, so people who had joined sign in again. The host player's Load game… in the game menu of a hosted match does the same after a question: the match ends for everyone and the saved match's lobby opens with its door shut. A guest cannot load. A dedicated host takes `--load`.

Every active human seat must be taken before a player's hosted match starts. Until the lobby can hand one over, a seat that stays empty means loading the file again and choosing Play as AI for it.

### From the Lobby to the Match and Back

- **The door.** The host's lobby starts closed, and no port is open until the host player sets the port and the password and presses Open to players (**decided December 18, 2026**). Closing the door keeps the players who are connected, but nobody can join or come back until it opens again. It can open in a lobby and during a match, also with another port or password. A listener that breaks closes the door and leaves the match running, and the host player reads in the lobby's notice and in the door's dialog that the door closed because the listener failed. A port that is in use, or that the system refuses, is one sentence in the dialog, and any other failure to open or close the door says that the log has the details. A request from the lobby to change the door that fails tells everyone in the lobby "The door could not be changed. The host's log has the details."
- **The start.** The host builds the match before it moves anyone. When that fails, everybody stays in the lobby and reads in one sentence that the match could not be started and that the host's log has the details, and the log holds the type and the stack of the failure and no message, because a build opens files. A fault in the lobby's own handling also leaves everybody in the lobby, with one sentence that points to the host's log, each time, and the lobby logs the first five of its faults whole and the rest by their type only. The connections carry over, so nobody signs in again, and each client is told its map and seat (`matchStarting`).
- **The end.** A match that ends by its own rules keeps the connections. Until the next lobby opens, the host refuses every request and every new sign-in with "The match is over."
- **New match.** The host player presses it, and the same people gather in a new lobby with the same map, seats, homes, commanders and options, and a new seed. The seats have the numbers of the lobby before the match, closed seats included. After a saved match, the saved commanders stay unless the host player chooses others.
- **Guests who were away.** Tokens outlive the match, so a guest who left can rejoin the next lobby. Until then the seat shows as away, and the host releases it, removes the player or hands it to the AI. A guest who comes back after the next match has started goes straight into it.
- **A cancelled or failed match** closes its clients with a goodbye: the host left, or a dedicated host stopped, or, when an error ended the match, the goodbye that says so and that the host's log has the details (guests forget their token, because that match cannot be rejoined). A connection that signed in as the game closed, and that no stage had taken yet, is sent the same goodbye before it is closed.

A dedicated host offers no New match and exits instead.

---

## Dedicated Hosts

**Decided December 12, 2026.** A dedicated host is `AgentWars.Host` running a match with no window and no player of its own:

```powershell
dotnet run --project AgentWars.Host -- dedicated --settings <file.json> --matches <folder>
```

`--load <match file>`, `--data <pack folder>`, `--logs <folder>` and `--log-level info` are optional. The program prints the path of its log file after its header line. The file is `host-<UTC time>-<process id>.log` in `AgentWars/logs` under the local application data folder, or in the folder of `--logs`, and the newest five stay. Without `--data` the program uses the nearest `data/generated` folder that holds a `SHA256SUMS` file above its own folder, the rule that the client uses. In a download that is the packs beside the game program, so a host there needs no `--data`, and in the repository it is the committed packs. [dedicated-host.md](dedicated-host.md) is the player-facing guide to running it, and every download holds a copy as `DEDICATED-HOST.md`.

### Who Controls It

There is no host seat. The connected player with a human seat who signed in first is in control: they start the match, release seats, remove players and answer for a dropped one. While that player is away, the next connected one with a human seat is in control, and it comes back with the first. Somebody who signed in earlier but holds no seat never has control. Nobody can change options or AI commander settings, or see a key, from a client.

### The Settings File

The file is JSON, at most 256 KiB, and [samples/dedicated-host.json](samples/dedicated-host.json) is an example.

| Setting | Value |
|---|---|
| `port` | 47800 by default, 0 for a free one |
| `listen` | `this-computer` (the default) or `network` |
| `map`, `seed` | As the console's options |
| `turns` | The number of turns after which the host ends the match. No limit by default |
| `ai-messages`, `agreements`, `knocked-out-messages`, `reveal-direct`, `ai-only-battles`, `beat-limit`, `battles`, `human-beat-limit`, `turn-timer`, `player-drops`, `pause-on-disconnect`, `knocked-out-see`, `sight-cues`, `step-losses` | The match options, with the names, values and defaults of the console's options without the dashes. So `battles` is off unless the file sets it |
| `consult`, `full-detail` | As `--consult` and `--full-detail` are for `host`: when a model-led commander is consulted, and whether the match file keeps every prompt, reply and random draw, with the warning that full detail has |
| `seats` | Two to six, each with `kind` (`human` or `ai`), and optionally `name` and `home`. An AI seat may also have `model`, `effort`, `sort` and `doctrine` |
| `standIn` | `model`, `effort`, `sort` and `doctrine` |

The game size, the starting month, the victory rule, fog and the bonuses have no setting, so a new match has their defaults (see Plans and Ready).

- **Secrets stay out of the file.** The keys come from `AGENT_WARS_OPENROUTER_KEY` (every AI seat with a model) and `AGENT_WARS_STAND_IN_KEY`, and the password from `AGENT_WARS_MATCH_PASSWORD`. A name that holds `key`, `secret`, `password` or `token` is refused, at any depth, with the environment variable to use.
- **A bad file** is refused with the place in it, such as `seats[2].home`, and exit code 2. No message repeats a value or the file's path. A file with no human seat is refused, because nobody could start the match. A map whose packs cannot be read is refused the same way, with the type of the failure and no path.
- **With `--load`,** the match file fixes the map, the seed, the seats and the options, so the settings file may hold only `port`, `listen`, `turns` and `standIn`.

### Running It

The program logs `Listening on port N`, waits in the lobby for the person in control to start, and keeps running when everybody leaves. Pause on disconnect decides what the match does then. A host that listens on the network with no password logs the warning about it.

- **The match ends.** The program exits with 0 once the last messages are out, after at most 30 seconds (**decided December 18, 2026**). A player who was away then finds no host. A match that a fault ends exits with 1.
- **A port that is in use,** or that the system refuses, is one sentence, such as "Port 47800 is already in use on this computer. Choose another port.", and the program exits with 1.
- **It is stopped** with Ctrl+C, a stop signal or a closed console window. It says goodbye, finishes the match file and exits with 1, all within 4 seconds, and logs that the match was cancelled in one line with no stack trace. A later `--load` plays on.
- **The match file is finished already.** The program says so and exits with 0.

A match hosted from inside a player's game is different: it closes with that game, and the other players are disconnected. The match continues when the host loads its save.

---

## How Many Sides

Decided December 12, 2026, as an experiment. The reference stops at four sides on every map. The port lets each map set its own maximum:

| Map | Maximum sides |
|---|---|
| Global | 6 |
| Northern America, Southern Europe | 6 |
| Eastern Europe, South America | 5 |
| Australia and New Zealand, Central Asia, Libya, Egypt and Sudan, Maghreb, Middle Africa South, Northern Europe, Southern Asia West | 3 |
| The other 12 regional maps | 4 |

A regional map allows one side for each home region (a side group in its manifest), up to six. The reference already has these home regions, and stops at four sides anyway.

- **The limit is data.** A regional map's maximum comes from its side groups, and the global map states its own. A match can't have more sides than the map has home regions. `SeatList.MaxSeats` is the ceiling for every map. `MapProfile.MaxSides` is each map's own maximum, and creating a match refuses a seat count outside two to that maximum. No other code, message or screen may assume a number of sides.
- **Two to four sides stay exactly as in the reference,** including AI prompts.
- **Five and six have nothing to be compared with.** They need their own tests, then a playtest. Watch for crowded starts where home regions are close together, side colors that are hard to tell apart, long waits while battles are played one at a time, and the cost and length of AI prompts.
- **Scaling back** means lowering a map's maximum for new matches. Keep the ceiling at six, so that saves and recordings with five or six sides still open.

---

## Names

Decided December 12, 2026. Two seats may have the same name, and nobody is renamed or refused. These rules keep them apart:

- **Every seat has a numbered flag,** human or AI, in its color and with its seat number. It is shown wherever the name is ([ux-specification.md](ux-specification.md), Status and Authority).
- **Code identifies a seat by its ID, never by its name.** The reference looks some seats up by name, in its loss summaries for example, so two seats with one name are both treated as the first. Don't port that.
- **Names are cleaned as in the reference** (`Nicknames.Normalize`, the reference's `normalizeSideNickname`, applied when a match is created): at most 16 characters, and no parentheses, so a player can't type a false seat number in the "Human (2)" form.

AI commanders are not affected. Their prompts name sides by home region, and no two sides share one.

---

## Matches With No AI Seats

From two humans up to the map's maximum can play with no AI commander, on any map and with every rule option. Such a match works like any other, with these differences:

- **No key and no model calls.** Creating, hosting, joining and finishing the match needs no OpenRouter account, for anyone. The one exception is optional: a host who sets up a stand-in commander gives it a key.
- **Turns** resolve as soon as every human seat is Ready. There are no consultations to wait for.
- **Tactical battles** between a human and an AI side are offered by default, and between humans only when the match allows every battle (see Tactical Battles).
- **Diplomacy** happens in Public and direct messages. Stances, recorded agreements and propaganda belong to AI commanders in the reference, so they do not appear unless a stand-in commander is playing a seat, and the engine enforces no deal between humans.
- **Neutral** plays by the engine's rules, as in any match, and never calls a model.

---

## Reference Rules That Change

The reference assumes one human everywhere: `HUMAN_SEAT_ID` appears in 103 of its source files. Each assumption below must be restated for many human seats. The rest of the rules carry over unchanged ([combat-rules-v4.md](combat-rules-v4.md)).

**What a human may see.** Decided December 14, 2026: a human sees what Electron shows its one human, and no AI side is given another side's private records. With several humans that can be unclear, most of all for a fact that belongs to another human, such as their plans, economy or messages. Each such point is asked of the user and listed under Open Decisions below until it is answered, instead of being guessed. The sections below hold the answers.

### Seats in a New Match

- **Seats keep the order the host gives.** The reference moves its one human to the front. A match that lists its one human first, as the reference always does, gives the same seats in both, and only such a match can be compared with a recording.
- **Codes follow the kinds.** Humans are `h1` to `h6` and AIs are `a1` to `a6`, each numbered in seat order, so a match with several humans has `h1`, `a1`, `h2`.
- **An unknown home is refused on every map.** The reference quietly picks another home on the global map, and refuses on a regional map. A home that another seat has taken is refused on both.
- **A seat with no home named takes the first home that no earlier seat holds.** Antarctica, Micronesia and Polynesia come last, because their hexes hold no urban cell and a seat there would be knocked out on turn 1. The reference leaves Antarctica out too when a match starts without chosen homes, and its new-game screen draws random homes. The port's new-game screen skips the three for its first homes, for Add another opponent and for the randomize button, and lists them in every home dropdown. A seat may still name any of them. No regional map has such a home.

### Fog of War and Views

Unchanged in principle: each seat sees its own fog. The difference is enforcement. The reference's main process holds the full state and its screen draws the human's fog. The port's host sends each client only its seat's view, so a modified client cannot see through fog.

**Decided (December 12, 2026): every seat, human or AI, is told the current controller and fortifications of every hex it has ever explored, even when the hex is out of sight.**

**Extended (December 12, 2026) to damage:** every seat also knows the current city, airport and seaport counts of every hex it has explored. For any other hex it knows only the map's printed counts.

The reference's data hides no control. Its screen shows its human the controller only of hexes in sight and of home regions, but its AI commanders learn the current controller and fortifications of all explored hexes. In the port every seat learns what those commanders learn, so a human sees a capture or a new fortification in a place explored earlier, out of sight, and the AI briefings stay the same. Units on such a hex are not shown.

A hex that the seat has not explored and that is in no home region has no controller in its view, and a hex that the seat controls is always known. One rule in `SeatPerspective` serves the view and every refusal, so a refusal never says more than the view.

**What a view holds.** `MatchViewProjection` lists each member on purpose:

- **Public, in a seat's view and in the view of every side alike:**
  - the map, turn, phase, settings and result
  - each seat's kind, nickname, code, home, knockout and place
  - the doctrine of each AI seat once the match has ended (a Random choice stays hidden until then)
  - the controller of every home-region hex
  - each side's count of city hexes, in a match with a turn limit and in every match once it has ended
- **The seat's own:** units (with the carrier of a passenger, the birth hex and the code of the origin flag), standing orders of units that still exist, queues, stored points, credits, hire orders and last report.
- **From its perspective:** other units on visible hexes (ID, owner, hex, display number and the code of the origin flag, never a carrier), the controllers and fortified counts it may know, the current counts of damaged hexes it has explored, and its hex and unit intel.

The origin flag code of a unit is its subdivision code, or else its country code, and a seat that sees a unit learns it. **Decided (December 14, 2026):** a human client or observer also learns where and when each unit it sees was born, because Electron's Bonuses tooltip is the same for every unit: the birth hex, its terrain, the birthplace text, the turn it was formed, whether it is hired, whether a Neutral unit may be hired again, and the tech tier of its birth hex.

These facts come as `UnitBirth` records beside the view (`Births` of the view updates, of `MatchEnded` and of what the client reads), for each unit in the view and each casualty that the seat's last turn report names, and never inside `MatchView`. An AI commander never gets one, so no briefing, tool result or prompt changes. A unit out of sight has no record, and the host keeps the births of the units that a turn removed only until the next turn resolves.

**Service records** (what a unit has done) go out in two places. A seat's own units carry theirs in its view. A birth record carries a unit's record when the viewer may read it: the viewer's own unit, every unit for an observer (also one who views as a seat), and every unit for everyone once the match has ended, playback included. A knocked-out player who watches every side while another human still plays reads no record, in the live view or in playback, because their own units are gone and the others are not theirs to read (`ServiceRecordAccess`); once no other human plays, they are an observer like any other. A missile and a destroyed unit have none.

With fog off a view holds every unit, controller, fortified count and damaged hex, and no intel. A view never holds the seed, or another seat's orders, queues, points, credits, hires, sequences or intel. A knocked-out seat gets the same projection, which is the Own view default below.

**What a combat report holds.** `TurnReport.Combat` is built in one place, `CombatReports`, from the seat's perspective before and after the turn. A seat sees a hex when it is visible before or after the turn, and with fog off every hex is:

- **Its own losses:** always, with the owner responsible, whatever fog hides. Return fire names the owner of the unit that hit, also when several seats defend one hex, and cargo lost with its carrier names the owner that destroyed the carrier. Never the ID or hex of a hidden attacker.
- **An enemy loss:** when the seat had a unit in that hex, sees the hex, or destroyed the unit with its own missile. Causing the loss in another way is not enough, so a seat is not told of a unit that it destroyed out of its sight. Return fire can destroy an attacker in such a hex, and the infantry of a drop that was shot down is recorded at its base.
- **An infrastructure loss:** when the seat caused it, controlled the hex before the turn, or sees the hex.
- **A missile strike:** when the seat launched it, controlled the target, or sees the target. Only the launching seat gets the missile's ID and origin. Others get the owner and the target.
- **A fortification loss:** when the seat owns the hex or has explored it.
- **Ferries, air drops and head-on holds:** the seat's own only.

A seat that is knocked out this turn still gets this turn's report.

**What a refusal says.** A unit that the seat does not own gets the text of a unit that does not exist, for orders, cancellations, dismissals, rehires and moves, so a refusal never says that a hidden unit is there. A ship's route is planned on the seaports that the seat knows, so neither the route nor a refusal shows that a seaport in an unexplored hex was destroyed. The reference plans on the true counts.

### Plans and Ready

- **A human's Ready is refused as a whole when it holds a bad order.** An order of any kind (a move, ranged attack, air strike, ferry, air drop, missile launch or boarding) that is not legal, or two orders of one kind for one unit, refuses the whole Ready with the reason of the first bad order, and the seat stays as it was, so the player can fix the plan. A target under fog gets the same answer whether or not a hidden unit stands there. A Ready without a set of orders does not decode and is refused. The reference drops bad rows silently and refuses the whole plan only for two moves of one unit.
- **Going ashore differs by kind of seat.** See Boarding and Going Ashore, below.
- **The host drops the bad rows of a scripted commander's plan one by one.** A bad edit or a bad order of any kind is logged with its seat, turn and reason and nothing else, and the good rows stand. A scripted commander that times out or fails gives an empty plan.
- **A model thinks while the humans plan, and only its own seat's part comes back.** Humans edit meanwhile. The client keeps Ready disabled and shows "AI: {m:ss} (x{n})" while a commander is planning, as the reference does, with one digit of minutes where the reference shows two. The host itself would accept an earlier Ready and hold it, and the turn waits for the consultation to settle or time out (675 seconds). The result never overwrites an edit that a human made. A bad row of a model's reply is dropped when the reply is read. What a failed, timed-out or skipped consultation leaves behind is in [hybrid-ai.md](hybrid-ai.md), What Comes Back.
- **A commander's words reach people, and its secrets reach nobody.** No view or seat message holds a commander's memory, prompt or key. Its broadcasts and strategy notes, of each turn and each beat of a battle, go to every human client, whether the player is in, out or only watching, in a `commanderWords` message of their own that is never part of a view. The strategy notes of a stand-in wait (see The Stand-In Commander). No AI side ever gets another side's strategy note: not in a prompt, a briefing, a talk prompt, the result of a tool or a view (`CommanderSecretsTests` reads every one of them for a marker).
- **Edits change the state at once and are refused while the seat is Ready.** Ready commits a plan, and the player takes it back first. An edit is answered to its own seat, and so is a batch of build queue and Keep building edits of many hexes (`editBatch`), with one view. The host checks every edit of a batch as it checks a single one. A queue edit may apply in part: the entries that can't be built are skipped, and the seat gets the reason for the first one and then its new view. A batch leaves out one such reason, that of the naval rows that keep the queued ships of a seaport without sea access, because the multi-hex build popup sends them only to keep those ships. Only a dismissal can change what other seats may see, so only it sends them a new view. An edit for another turn is refused as a stale turn.
- **A seat that is out is not waited for.** The turn does not wait for it, its commander is not consulted, its edits are refused, and a Ready from it commits nothing. It still gets its view and the final view.
- **A match has the starting settings that its setup names, and the defaults for the rest.** The defaults are:
  - the Default size (medium, which doubles the unit caps of Small)
  - fog on
  - all four bonuses low (the reference's Default level), and a start in January
  - an end when one side is left or the turn limit passes

  The new-game screen and the lobby of a hosted match offer the size, the starting month, the victory rule with its turn limit, fog, the bonuses, AI-to-AI messages and the agreement allowances. The console and a dedicated host's settings file have no option for the size, the month, the rule, fog or the bonuses, so their matches have the defaults. What can change later is in Match Options and Commanders.

### Boarding and Going Ashore

Every seat, human or AI, can load land units in two ways:

- **A cargo slot edit** loads a unit into a slot of a ship or an air unit, or unloads the slot, at once during planning. Only its own seat gets a new view, where `OwnUnit.Carrier` shows the result. No other seat's view or playback ever shows a carrier.
- **A boarding order** is part of the plan that Ready commits, and is applied when the turn opens.

In the reference, only the human edits slots and only the AI commanders give boarding orders.

Going ashore by a move is the one rule where what a seat may do depends on its kind. The user decided to keep this difference of the reference on December 13, 2026. It holds for every human seat in a match with several, and the code asks `AshoreRules.MoveUnloads`.

| Case | Human seat | AI seat |
|---|---|---|
| A move to another hex for a unit aboard | The whole Ready is refused with the reference's text. The seat unloads the unit on a landing hex with a slot edit first, and the unit can then move on the same turn | The unit leaves its carrier at once, on any hex, when the plan is accepted. The move is then checked like any other |
| That move is not legal | Nothing changes | The move is dropped and the unit stays aboard its carrier. A unit leaves only for a move that is allowed, and a move to its own hex unloads it only where unloading is legal. The reference took the unit off first and left it in the water ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port, item 4) |
| A boarding and a move for one unit in one plan | The whole Ready is refused | Both stand: the unit boards when the turn opens, and then leaves with its move |
| A boarding for a unit whose march is due on the same turn | The unit stays aboard | The unit boards, and then leaves with its march |
| A move to the unit's own hex | A hold, which replaces the move of the unit's standing order for that turn | Dropped, so the standing order still runs. A unit aboard still leaves its carrier |

### Mercenaries and Hires

- **Hire numbers count for each seat.** A gap in a number shared by all seats would tell a seat that another seat had hired.
- **The order of filling does not depend on timing.** The reference fills orders in a seeded shuffle of the orders sorted by the time of placing, which depends on network timing when several humans play. The port sorts them by seat order and then number first. All seats share the raise capacity of a hex, and the shuffle decides who gets it.
- **A refusal never depends on what the seat cannot see.** An order is checked against the seat's own view when it is placed, and against the full state when the turn resolves, so an order may be accepted and then refunded in full when a hidden unit or fortification stands in the way.
- **A dismissal of another seat's unit gets the text of a missing unit.** The reference has a second text for it, which would tell a seat that a hidden unit exists.
- **A model-led seat cannot dismiss a mercenary ship that carries units, and a human can.** The reference refuses the commander's row and lets the player's edit through, and the cargo turns Neutral with the ship. The port keeps both (`ProductionApplication` for a reply, `Dismissal` for an edit). Whether a human should be allowed is for after the port.
- **The check that refuses a dismissal that would knock the seat out counts only the Neutral units in the seat's own view.** The reference counts every Neutral unit on the board, and a refusal that depends on a hidden one would reveal it. The cost is that a seat may fire a mercenary and lose a hex to a Neutral unit it could not see.
- **The seed of a desertion names the seat as the reference does.** The first human is `human`, AI seats are `opponent`, `opponent2` and so on, and further humans are `human2`, `human3`, which the reference has no case for. A match with one human first keeps the reference's results.

### Messages

In the reference, the human reads every message between every side, with fog on or off, and each AI commander sees only its own. **Decided (December 11, 2026):** humans get two kinds of message.

- **Public:** one channel shared by every human seat. AI commanders never see it.
- **Direct:** a message to one other human or to one AI commander.

**Who reads what** (`MessageVisibility`):

| Reader | During the match | Once it has ended |
|---|---|---|
| A human seat | Public, its own direct messages, and every message between two AI sides, with fog on or off | Also every message to or from an AI commander. Direct messages between humans only with the option Reveal direct messages |
| An observer with no human playing | Also every message to or from an AI commander | The same |
| An AI commander | Its own messages only | The same |

The seat is the reader, and not the person. Two things follow:

- The next person in a seat reads the whole history of that seat.
- When a load hands a human seat to the AI, its old messages count as an AI side's. So its messages with other AI sides become readable to every player, and when both seats of a conversation go to the AI, so do the direct messages between the two people.

**Decided December 20, 2026:** both stay as they are, and the next person in a seat reads the direct messages of the person before them. A stand-in does not change who may read a seat's messages, because its seat stays a person's.

The host sends messages in a `messages` update of their own, once: the whole history when a player first holds a seat, and then only new lines. The lobby has its own chat, which doesn't carry over into the match.

**When a message goes out.** Human messages use the same chat panel, length limit and delivery rule as messages to commanders. **Decided (December 14, 2026):** a message is delivered when the turn resolves, not when the sender presses Ready. Until then the sender can change or cancel it, after taking Ready back. The messages of a seat that is not Ready wait for the next turn. A message that a party of a battle writes during the battle goes out with the next beat and carries the battle and the beat. A human who is not a party keeps theirs until the turn resolves.

**What a human sees of agreements.** **Decided (December 14, 2026):** every human client gets, during the match, every AI commander's agreements with their terms, intent, reasons and decisions, every stance (trust and threat, without its written reason) and every posture, also between two AI sides, as the reference's one human sees them in the charts. This replaces the rule of December 11, which kept the terms and the reasons from every human but the keeper's counterpart.

- They come in a `relations` message of their own and never in a view. The view's `SeatDiplomacy` still holds the state of the agreements with the seat's own side.
- What a stand-in made stays out until the match ends (see The Stand-In Commander).
- No AI side gets another side's records.

[commander-messages.md](commander-messages.md) has the rules as built, and the reason for each difference from the reference.

### Charts, Relationship Graph and Replay

The reference shows charts and the relationship graph to its human only, and AI commanders never see them. **Decided (December 14, 2026, replacing the rule of December 11):**

- **During the match,** every human gets all the AI sides' numbers and relations, as the single human does: the agreements, stances and postures of every AI side. Another human's units, production and credits stay hidden.
- **After the match,** charts and the relationship graph show everything to everyone. Replay shows every side too, on the computer that hosted the match, as described below.
- **Observers** get every side during the match, except the row of a side that a stand-in plays. That includes a knocked-out human who may see every side (see Knocked-Out Humans).

The host sends two messages, `relations` and `statistics`. The second is filtered for each client's seat (`StatisticsVisibility`), and its whole history is sent again when the match ends.

**Replay** of a match that is still running keeps the rule of December 11, which is Electron's: until the match ends, each human replays only what their seat could see, unless they observe every side after a knockout. The host enforces it: a client asks for the timeline of turns and battle beats with `replayTimeline` and for one step of it with `replayStep`, the host projects the recorded frame for that client's seat (`ReplaySteps`), and a step never goes to another client. A seat's timeline holds the beats that it saw and no others, and a beat that it did not see is refused like one that does not exist. `replayBeats` and `replayBeat` serve only the open battle, which the asking client must see, cut by the battle's own sight rule, and answer "The battle is over, so the replay was closed." for any other. A client with no seat and no observer view gets a refusal, and each client has one read in flight at a time. An answer that a client would refuse as too large, in bytes or in items, goes as a failed answer instead.

After the match ends, the host serves no more replay requests, and a replay that was on closes, also one that was still opening. So does a replay whose connection closed. The computer that hosted the match, or played it alone, replays every side from the match file that it still holds (`MatchFileAccess`). A guest has no file, so its Playback… is disabled with a sentence that the replay is on the computer that hosted the match (the user's decision of December 21, 2026). [ux/replay-panel.md](ux/replay-panel.md) describes both.

### Tactical Battles

In the reference, a tactical battle pauses the whole strategic map. A battle offer goes to the one human when their hex holds exactly one other owner, and AI-only battles run when no human is playing. With several humans, any battle involving one of them makes the others wait.

#### Which Battles Are Offered

A match option of the host decides it (`human_battles`):

| Value | What is offered | Consequence |
|---|---|---|
| Off | No battle to any human | Every contact resolves with strategic dice |
| Human against AI | Battles between a human and an AI side or Neutral | Contacts between humans resolve with strategic dice |
| Every battle | Every battle that involves a human | Long waits in large matches |

**Decided (December 11, 2026):** human against AI is the default when the match has an AI seat. **Decided (December 12, 2026):** every battle is the default when all seats are human, because the other default would leave such a match with almost no battles. Both are built: the lobby sets the option from its seats, so an all-human lobby offers every battle and a seat given to an AI brings back battles against AI only, until the host picks a value, which then stays. A dedicated host's file that names `battles` has picked it, and one that leaves it out follows the seats. The console's `--battles` and solo play keep their own defaults.

The option does not change by itself during a match, even if a dropped player's seat is handed to an AI. **Decided (December 16, 2026), replacing the earlier rule that it stays fixed:** the host seat may change it during a match with `changeOptions`, as it changes the other battle options.

Battles in different hexes never run at the same time. That was considered and left out, because the order of resolution must stay the same for the same seed.

#### How a Battle Starts

- **After resolution.** After the strategic ranged phase, the host works out the offers (`BattleOffers`) and asks each human who plays, one at a time in seat order, which of its offered hexes to fight, if any (`battleChoice`). A human picks at most one hex, and a hex that an earlier choice claimed drops out of later offers. While the offers are open, an offered seat's view shows its offered hexes as seen this turn, as the reference's does (`BattleOffers.Widen`).
- **During planning.** A human may start a battle from a contested hex it sees (`startBattle`), which holds the turn until the battle ends. A human who has already fought a battle in the turn cannot.

**The AI sides plan while an offered battle is open (December 18, 2026).** When a turn starts with an offered battle, the host asks the AI sides about the turn at once and the battle waits for their answers, as in the reference. `TurnOpening.WaitsForTurnPlans` is true only while the battle waits, and the beat clock starts only when it is false, so a slow model costs the players no time. The turn clock waits until planning opens after the last battle.

#### Fighting It

The parties commit their beats (`beatReady`, `beatUnready`), edit cargo slots (`battleCargoSlot`) and leave (`exitBattle`), and a model-led party is consulted. Between two humans, lead and opposing follow seat order, and either may exit. A human's orders are checked and refused with a reason whichever party it is, and are never cleaned as an AI's draft is. What happens when a party's player drops is under A Battle That Waits for Its Players.

**The end of a battle between two humans.** **Decided December 18, 2026,** replacing the rule of December 17, which ended such a battle after three quiet beats or at the AI-only beat limit. It ends only when a side is wiped out, when a player exits, or at its own limit, the *beat limit between humans*: 20, 30, 40, 50, 100 or no limit, 50 by default (`BattleSettings.HumanBeatLimit`, in the match file as `human_beat_limit`).

- At the limit the battle closes as an AI-only battle does at its own limit, so both sides keep what stands and weakened units are lost.
- Quiet beats still count but end nothing, and the AI-only limit does not apply.
- A battle between a human and an AI side or Neutral has neither ending, and a battle between two AI sides ends as before (`AiOnlyBeat.Finish`).

#### Watching and What Each Client Is Told

The sides of a battle are public. While one is fought, every seat that is not a party shows as waiting.

- **A seat that sees the hex** may watch, through its own fog. Units, marches, shots and losses on hexes it does not see are left out, the rubble and fortifications of cells in hexes it has not explored are hidden, and other sides' units show no cargo or mercenary mark (`BattleWatch`). So watching never shows a third party what the fighters see.
- **A seat that does not see the hex** gets one notice with the sides and the battle's continents when it starts, and one when it ends, never one for each beat, so it cannot count the beats (**decided December 18, 2026**).
- **In the client,** a seat that sees the hex gets a banner with Watch, and the battle opens only when the player presses it. "World map (view only)" or Escape leaves it again. Both send nothing, and a watcher gives no order ([ux/match-banners.md](ux/match-banners.md)).

The messages about battles say no more than that:

- A seat's own view says whether it has fought a battle this turn (`FoughtThisTurn`). No other seat's view does.
- An offer lists the seat's own units in each offered hex. Apart from those, it lists the contested hexes that the seat sees and cannot fight. It never lists a hex that the seat does not see.
- The notice that ends a battle lists the strategic units the battle destroyed: all of them for a viewer that sees the hex, and only its own for any other.
- A human whose beat is refused as it resolves gets the reason. A beat is refused only for a reason that no dice decide, so the reason never tells the player part of the beat's dice: a boarding that the beat's fire makes impossible is dropped, and the beat is played ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Fixed in the Port, item 11).
- A message written during a battle reaches its readers marked as such, and the mark carries no battle or beat.

#### Battles of AI Sides

- **With no human playing,** a local observer readies the beats of an AI-only battle one by one and may exit. An observer who views as a seat that cannot see the battle's hex is changed to All sides while the battle shows, and goes back to that seat when it closes.
- **While a human plays,** AI-only battles are off whatever the option says, because only an observer answers an offer between AI seats. A battle that is already open becomes one between AI sides when a load hands its last human party to the AI, or when stand-ins take over. Its beats then play by themselves, and a human who sees the hex watches it with Ready and Exit Battle disabled.
- **In the client,** only an observed match has AI-only battles. From the new-game screen it starts with them on Default, and None switches them off. A `match=` start has none unless `ai-only-battles=` turns them on.

The rules of the battles themselves are in [combat-rules-v4.md](combat-rules-v4.md), Tactical Battles in the Port, and the messages in [architecture-v1.md](architecture-v1.md), The Protocol as Built.

### Match Options and Commanders

Only the host seat changes match options and AI commander settings, as the single human does today. On a dedicated host they come from its settings file instead, and nobody can change them. Every client can see the options.

All of these are stored in the match file. The last column says whether the host seat can still change them during a match:

| Option | Values, default first | During a match |
|---|---|---|
| AI-to-AI messages | On, off | Yes |
| Five agreement allowances | Limited (shown as Default), off, exclusive, unlimited | Yes |
| Knocked-out players can message | Off, on | No |
| Reveal direct messages after the match | Off, on | No |
| AI-only battles | None, Balanced (shown as Default), Unbalanced, Random, and a new game in the client starts on Default | Yes |
| Beat limit of an AI-only battle | 30, or 20, 40, 50, 100, no limit | Yes |
| Battles with humans | See Which Battles Are Offered | Yes |
| Beat limit between humans | 50, or 20, 30, 40, 100, no limit | Yes |
| Turn timer | Off, or 2, 3, 5, 10, 15 minutes | Yes, from the next turn |
| Player drops | Standing orders, pause and ask the host | Yes |
| Pause on disconnect | Any match, all-human matches only | Yes |
| Knocked-out players see | Own view, every side | No |
| Sight cues | On, off | Yes |
| Victory rule, turn limit and the four bonuses | See Plans and Ready | Yes, with `changeRules` |
| Game size, starting month, fog of war | See Plans and Ready | No |
| Step losses | Off, on (on by default for a new match). A rule that the reference does not have ([combat-rules-v4.md](combat-rules-v4.md)). A saved match keeps its own | No |

**Where they are set.** The lobby of a hosted match carries all of them, so every guest reads them before taking a seat. The new-game screen offers the ones that matter to one person, and [AGENTS.md](../AGENTS.md) lists the console's options. During a match the client sends the messages, allowances, sight cues, timer, drop and pause options, the four battle options and the rules from the Match tab of Settings. It shows Knocked-out players can message and Reveal direct messages read-only (decided December 14, 2026).

**Defaults that differ.** **Decided (December 15, 2026), changed when a human could fight (G5.2):** the defaults of `BattleSettings` and of the console offer no battle at all, because a console run has no player to answer an offer. The Godot client's new match with a human seat asks for human against AI. The client's new game starts with AI-only battles on Default (`balanced`), as the reference's new match does. A `match=` start keeps none unless `ai-only-battles=` names a mode, and the console keeps `none`. A stored value follows the reference: a missing AI-only mode reads as None, and a missing or unlisted limit reads as no limit.

**Whether one player is offered battles.** The client's launch option `battles=on|off` and the game menu's Offer tactical battles tick decide whether a player is offered battles. The tick is the seat's own `offerBattles` request and not a match option.

**`changeOptions`** carries any of the options marked Yes above except the rules. An option it does not name stays as it is, and a value that is not offered refuses the whole request. A change closes the agreements that a lowered allowance no longer permits, and results that arrive later, such as a round of talks that was out, follow the options in force then.

**`changeRules`** changes the victory rule, the turn limit and the four bonuses, and nothing else. A turn limit may not be earlier than the current turn, a limit equal to it ends the match after that turn resolves, and Deathmatch drops the limit. The new values count from the resolution of the turn in progress, and a change that arrives while a turn resolves counts for the turn after.

**Who may send them.** The host seat may send both whether it is Ready or knocked out, and also while it observes. While that seat is vacant nobody can. A match with no human has no host seat, and the observer that the host's own process makes, never one from a socket, then counts as the host, as the reference's watcher can change options.

### Save and Load

Only the host saves. A match hosted from a player's game and a dedicated host both save by themselves, and no client can ask for it. A save holds every seat's units, orders and messages, so it is never sent to a client. Decided December 12, 2026: this holds for the first release, and letting other players ask the host to save waits until playtesters want it.

[save-files.md](save-files.md) describes the file and how it is loaded. A match with several humans is opened in a lobby (see The Lobby of a Saved Match). A solo client plays one human seat of a loaded match, so a file with another active human seat needs every other active human seat given to the AI, or the match opened in the host's lobby.

A saved match records which seats are human. When it loads, each human seat starts vacant, and any client may claim it, also a different person than before. The match waits until every human seat that is still in the match has been claimed, except those that a dedicated host's players left empty on purpose.

**A seat that nobody comes back for.** Decided December 17, 2026: the host may hand an active human seat to an AI commander, at the load or while the loaded match waits for its players (the Players tab's Give to AI button sends the request for the seats that the host flags), and a later load may give the seat back to a person. The seat keeps its side code, units, orders, credits, messages and agreement records. [save-files.md](save-files.md), Handing Over a Seat and Giving It Back, has the details, also for a seat in an open battle.

### Knocked-Out Humans

In the reference, the one human can watch every side after being knocked out, because no other human is left to be helped by it. With several humans, a knocked-out player who sees everything could pass on hidden positions.

**Decided (December 11, 2026):** two match options, side by side, apply while another human is still playing.

**Knocked-out players see:**

- **Own view** (the default): the host keeps sending only what their own seat could know.
- **Every side:** the player may observe every side, or view as one seat, so the players have to trust each other.

**Knocked-out players can message:**

- **Off** (the default): they can read their messages but not send any.
- **On:** while another human is still in the match, even a vacant seat, they can send Public and direct messages to other humans, and an active human can write to them. They and the AI commanders cannot write to each other, because a commander is never offered a side that is out as a recipient. Their messages are delivered each time a turn resolves, even when their client has dropped, because a knocked-out seat no longer commits a turn. They can change a message until then.

Neither option opens other people's direct messages. A player who observes while others play reads messages as a player does, and never holds up a turn.

Once no other human is playing, a knocked-out human observes every side and can't send messages, as in the reference. Any draft that is left is deleted when that turn resolves, and the client gets the watcher's history when it starts to observe.

### Observers

An observer is a client that watches and gives no orders. It sends an `observe` request, which names one seat to watch as, or none for every side. A second request changes the view at once and keeps what the observer already asked for this turn.

**Who may observe.** The host refuses the request while any human seat is still playing, vacant seats included, except from a knocked-out human when the option is Every side. It is also refused for a seat that does not exist or is out, and for a client from the network that holds no human seat.

**How the turns run.** While no human is playing and somebody observes, a turn resolves only after every AI consultation has settled and every observer has asked for it, with the same Ready request that a seat uses, for the current turn and with empty orders. An observer may look, change its view and ask while the commanders still think, and it takes the ask back with Unready.

A match can be created to wait for an observer: while no human is playing, no turn resolves until an observer is there and asks, and a dropped observer does not set it running. The client's own matches use this, and the console runner does not.

**What an observer gets.** It gets the playback of every side, or that of the seat it watches as. If that seat is knocked out, the observer goes back to every side before that turn's playback and view are sent, so both are those of every side. At the end the observer gets one final message with the view it watches, which says whether it is an observer's and whose.

### The End of a Match

The reference's win rules, knockout and standings apply to every seat. Each human sees the results screen, with the standings of every side, the doctrine that each AI seat drew, and each AI commander's model, consultations, thinking time and cost. A client that joined over the network gets those facts from the host's `commanderStatus`, at most twice a second while the match runs and once more before its end. It gets no activity log ([ux/new-game-dialog.md](ux/new-game-dialog.md), Known Deviations).

Once the match ends, fog is lifted for everyone. Public messages and every message to or from an AI commander are revealed. Direct messages between humans stay private unless the match option to reveal them is on. The host sends every client its message history again under these rules before it sends the end of the match.

---

## Cost and Trust

- **Every client sees what the models cost** (**decided December 18, 2026**). The host tells each client that holds a seat or watches the model, state, number of consultations and cost of each AI seat, and of a seat that the stand-in plays.
- **Every joined client gets the list of human seats** (`players`), with each player's name, whether they are connected or away, whether a stand-in plays the seat, and the round trip. Round trips alone are sent at most every five seconds.
- **The host pays for every model.** All AI consultations run on the host with each AI seat's key. Say this plainly when a match is created.
- **Keys stay on the host.** Keys are only ever entered on the host's machine: in the host player's own game, or in a dedicated host's environment. No key, prompt or reply is sent over a socket, in either direction. A key typed in the game is encrypted for the current Windows user and kept in a file of its own, and on Linux and macOS it stays in memory only until those versions ship (decided December 14, 2026).
- **Clients are not trusted.** The host validates every request against the requesting seat, as the reference validates IPC payloads.

---

## Open Decisions

### Waiting for the User

Nothing is waiting for the user.

### Decided

| Decision | Decided | What was decided |
|---|---|---|
| What a human may see in general | December 14, 2026 | What Electron shows its one human. A point that several humans make unclear is asked of the user and listed above until it is answered |
| Tactical battles with several humans | December 11 and 12, 2026 | Match option. The default is human-against-AI only, or every battle when all seats are human. A watcher sees only what their own seat can see |
| How a battle between two humans ends | December 18, 2026 | Only by a wipe-out, an exit or its own beat limit |
| What each human sees in charts, the relationship graph and replay | December 11, 2026, changed December 14 | During the match every human gets all the AI sides' numbers and relations (agreements, stances, postures), and another human's units, production and credits only when the match ends. Replay of a live match keeps the first rule |
| Messages between seats | December 11, 2026 | Public messages to every human at once, plus direct messages to any one human or AI |
| A disconnected human's seat | December 11, 2026 | Standing orders with no pause by default. A match option pauses and asks the host: wait, standing orders, or hand the seat to the stand-in commander until the player rejoins |
| Who answers on a dedicated host | December 18, 2026 | The player in control, and any connected seated player after two minutes |
| Turn timer | December 11 and 18, 2026 | Optional, off by default. Unready human seats commit what they have; it never cuts off an AI consultation. Beats and battle offers get a quarter of the time, from 30 seconds to 2 minutes |
| What a knocked-out human sees | December 11, 2026 | A match option while another human is still playing: own view by default, or every side |
| Whether a knocked-out human can send messages | December 11, 2026 | A second match option beside it, off by default. On, a knocked-out human can write to Public and to other humans, but not to an AI commander |
| Messages after the match | December 11, 2026 | Everything opens to everyone; direct messages between humans stay private unless the match option to reveal them is on |
| What happens when every human seat is vacant | December 12, 2026 | The Pause on disconnect match option: any match pauses by default, or only all-human ones |
| Who may connect and claim a seat | December 12, 2026, encryption added December 18 | An optional password and a rejoin token for each player, inside a TLS connection with a certificate that the host makes for each run. The password and the token are proved and never sent |
| Who controls a match on a dedicated host | December 12, 2026 | A settings file for setup, and the first connected human seat for in-match choices |
| Starting a dedicated host's match with empty seats | December 18, 2026 | Allowed after a confirmation when at least two sides remain |
| Which commander takes over a dropped seat | December 12, 2026 | An optional stand-in commander set up on the host, with full diplomacy. Without one, a seat cannot be handed to an AI |
| Who reads a stand-in's private notes | December 18 and 20, 2026 | Nobody else until the match ends, and the seat's own player after returning. The next person in a released or removed seat reads them too |
| Whether the next person in a seat reads the direct messages of the person before | December 20, 2026 | Yes. The messages belong to the seat |
| Whether direct messages between two people open up when a load gives both seats to the AI | December 20, 2026 | Yes, as messages between AI sides are readable to everyone |
| Whether two players may have the same name | December 12, 2026 | Yes. A numbered flag goes with every name, and code identifies seats by ID |
| How many sides a match may have | December 12, 2026 | Each map sets its maximum: six on the global map, and one for each home region on a regional map, three to six today. An experiment, to be judged by playtests |
| Who can save a match | December 12, 2026 | Only the host. The file never goes to a client |
| Side codes in unit IDs and AI prompts | December 12, 2026 | The reference has `h1` for its one human and `a1` to `a4` for AIs, and unit IDs start with them. The port uses `h1` to `h6` and `a1` to `a6`, each numbered in seat order, so a match the reference can play keeps its exact codes. A handed-over seat keeps its `h` code. Players see the numbered flag and name, not the code |
| Reclaiming or converting seats on load | December 17, 2026 | Any client may reclaim a vacant human seat, and the player in control may convert it to AI at the load or while the match waits. A seat that a person held can be given back at a later load ([save-files.md](save-files.md)) |
