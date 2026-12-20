# Multiplayer

*Version 1.0, December 2026. Design intent for the Godot port. The host plays the real match for human and AI seats, with Ready that can be taken back, reclaimed seats, edits, views that hold only what a seat may know, and seats that are knocked out, for two to six seats on any map, in one process or across several. Movement, standing orders, fog, control, production, fortifications, credits, mercenaries, combat, air power and weather are built, with every kind of order in one order set, and units fight. Cargo slot edits and boarding orders for every seat, and Neutral's transports, are built, and a model can lead an AI seat. Messages, stances and agreements are built, with Public and direct messages between any seats. Every human client gets the AI sides' agreements, stances, postures, broadcasts and strategy notes, and the birth records of the units it sees, and the host seat changes the options for messages and the rules during a match. The client writes messages from its chat panel. Tactical battles are built in the core, the host, the protocol and the client, for one human on each client. Everything else here is design intent.*

Multiplayer is designed in from the start of the port, not added later. This document says what a match with more than one human looks like, which reference rules change, and which questions must be answered before the code that depends on them. The host, seat and protocol design it rests on is in [architecture-v1.md](architecture-v1.md).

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
| Host seat | The human seat whose client started the match. It controls match options and commander settings. A dedicated host has none (see Dedicated Hosts) |
| Player in control | Who makes the host's choices now. In a match that a player hosts, the host seat. On a dedicated host, the connected player with a human seat who signed in first. That player may start the match, release a seat, remove a player and answer for a dropped one, but may not change options or commanders |
| Human seat | A side played by a person, claimed by one connected client or vacant |
| AI seat | A side played by a commander through the host's commander pool |
| Neutral | Not a seat. Units of a knocked-out side and unclaimed land, as in the reference |

---

## The Turn With Several Humans

The reference's WEGO turn already suits networking: everyone commits, the engine resolves, everyone sees the result.

1. **Planning.** Each human plans in their own client against their own view. AI consultations run on the host at the same time.
2. **Ready.** Each human marks Ready and may take it back until the turn resolves. Each client shows who is still planning, human or AI.
3. **Resolve.** The first turn does not resolve until every human seat has been claimed once, so the turns do not run out before anyone joins. After that, when every human seat is Ready and every AI consultation has settled or timed out, the host resolves the turn.
4. **Playback.** Each client plays back the resolution as its seat saw it. The host sends each seated client one `turnPlayed` message for the turn, built for that seat. The new view can arrive before it on a slow connection, and the client then holds the view until the playback is there. A move's two ends are each judged by what the seat saw at that time, the hex it saw before the turn for the start and the hex it sees after for the end, so a hex that comes into sight only afterwards does not tell who stood there. Fire and flights are judged by what the seat saw before the turn. A shot from a hex the seat did not see has no origin and no owner, and all such shots at one hex are one row, so their number is not told. A striker's attack die is sent only with its flight's origin or to its owner. A seat's own return fire at an attacker it did not see is not sent. Missile launches show no origin to other owners. The losses are the ones in the seat's combat report, grouped by the stage that ended with them. The playback also holds `UnseenBattles`: the names of the continents where fighting happened on hexes that the seat did not see before or after the turn and took no part in, sorted and without repeats, with one empty name for a fight on a hex that no continent covers. It is empty with fog off, and the seat never learns a hex, a side or a count from it. An observer of every side has no seat, so its view update and the end of the match carry each seat's last report (`Reports`), which the client merges into one turn summary. An observer who views as one seat, and a player, get none.

   Cargo has a move of its own beside its carrier's, because the view shows it as a unit too. Only its owner, and an observer of every side, is told that it rode along. A unit that goes ashore from a hidden ship has a move with no start, so it does not tell where the ship is. Infantry that was dropped and moved on in the same turn starts its move on the drop's target, so that start is sent only when the target was in sight before the turn. Neutral's transports follow the same rules as any other side's.

   What an AI commander's operations do after the resolution, such as boarding a ship, going off one or taking a new standing order, moves no unit to another hex. It isn't part of the playback and shows in the next view.

   The playback is a description for the eye: the state in the next `seatView` stays the truth.

**Vacant human seats.** A human seat whose player has disconnected runs on its standing orders, like an AI seat whose consultation timed out, so the match does not stall. That is the default, with no pause. Built December 19, 2026 (`AgentWars.Host/Sessions/Pausing`): the answers below are the host's `answerDrop` and `waitForPlayer` requests, and `matchPause` tells every seated client who is waited for.

Orders a player committed before disconnecting still count for that turn, because marking Ready was a commitment and losing a connection does not take it back. A player who reclaims the seat before the turn resolves finds it still Ready, and may take that back or send new orders.

A match option, "Pause and ask the host," instead pauses the match and lets the host choose: wait for the player, run standing orders, or hand the seat to the stand-in commander until the player rejoins and takes it back. As built: a drop of an active seat that was claimed once opens a question, and the match resolves no turn or beat, starts no consultation and no battle (`startBattle` is refused with `matchPaused`), and answers no battle offer for the absent seat until it is answered. The person in control answers with `answerDrop`: **wait** holds until the player returns or the answer changes, **standing orders** lasts until the player returns and covers every later turn, offer and battle of that seat, and **stand-in** is refused with "No stand-in commander is set up" until the stand-in exists. A seat that was knocked out, released or removed raises no question. `waitForPlayer` (seat, on or off) is the switch of the Players tab and works under either option, before or after a drop, and stays until it is changed. On a dedicated host, two minutes after a question opened (on the session's clock, apart from the turn timer, and again for each new question) every seated player may answer too, and the first answer counts. A match that a player hosts has no such rule, because its player is at that computer. Entering a pause writes the match file and stops the turn, beat and offer clocks, which go on with the time they had left.

**A battle whose human parties have all dropped** stays paused, as decided on December 16, 2026, and calls no model while it waits. The answer "standing orders" (from the person in control, under either option, or the same answer by the 2-minute rule) takes back the absent seats' plans for the beat and then exits, so the battle ends and the turn goes on, because other people may be waiting and a human-against-AI battle has no beat limit. Only an explicit answer does this, and so does opening the seat by release or removal. Another battle of that seat that waits in the queue is left in the same way when its turn comes.

**The stand-in commander.** Handing a seat to an AI uses one stand-in commander, set up on the host with its own model, key, reasoning, provider and doctrine, like any AI seat's commander. It is optional, in any match, including one with no AI seats. Several handed-over seats may use it at once, each with its own consultations and memory.

- **Not set up.** The choice to hand over a seat is unavailable, with the reason shown. The host can still wait or run standing orders. No other commander's key is used instead.
- **Set up.** It makes no model call, and costs nothing, until a seat is handed over.
- **When it takes over.** It starts with the next planning phase and sees only what the seat may see. The seat still counts as a human seat for match options.
- **Diplomacy.** It acts like any AI commander: it sends and receives messages, and makes agreements, in the seat's name. Its messages are marked as coming from the stand-in, and the AI-to-AI messages option applies to it as to any commander. It never sees Public, the player's earlier messages, or a direct message from another human, which waits for the player.
- **When the player returns.** A consultation in progress is canceled, the player gets the seat back, and orders already given stand until the player changes them. The player can read every message the stand-in sent or received, and what it agreed to. Other commanders may still expect the seat to keep those agreements, though the engine enforces none of them on a human. The stand-in's own agreement records have no effect while the player holds the seat, because a human keeps none.

Decided December 12, 2026, and built with networked play (G6.1). Built December 19, 2026 (`AgentWars.Host/Sessions/StandIns`):

- **Set-up.** `host` takes `--stand-in-model`, `--stand-in-effort`, `--stand-in-sort` and `--stand-in-doctrine`, and reads the key only from `AGENT_WARS_STAND_IN_KEY`. A model with no key, or a key that is not usable, ends with exit code 2 and one sentence. The key of the AI seats is never used for it. The host seat's answer "stand-in" is refused with "No stand-in commander is set up." when no model is named. The setting is for the host and a load, and `local` and `join` refuse it.
- **Choosing and taking over.** The answer is kept until the next planning phase opens, so the player's orders for the turn in progress stand, or the seat plays its standing orders. A seat that is in a battle changes at once and is played as an AI party. Against a person, the stand-in has no `exitBattle`: its prompt and answer format leave the field out, the reply reader drops it if a model sends it anyway, and only the person's exit ends the battle (`BattleExitRule`). Two stand-ins end a battle only when both exit, as two AI sides do. The first call is made for the seat's first turn as the stand-in, and each stand-in seat has its own commander and memory. If no AI seat is led by a model, the stand-in switches planning on, which was off for lack of one.
- **What the clients see.** The seat's status stays "human" and carries a stand-in mark, and every rule that counts people (the pause, who may claim the seat, the sight lines of an observer, the statistics) counts it as a person's. The match waits for the stand-in's plan like for any commander, and does not wait for the absent player.
- **Privacy.** The stand-in's strategy notes, stances, postures and agreement records (with their reasons, verdicts and attacks) are left out of every client's feed, an observer's too, and out of the seat's returned player's, until the match has ended, when all of it is sent. Its broadcast line is public, as for any commander. A player who comes back reads the messages, not those records.
- **Returning.** A claim of the seat, or a rejoin with the token, gives it back at once: the consultation is released and a late answer commits nothing, the commander and its memory are dropped, the stand-in's own plan for the turn is withdrawn, and the views are sent again. A choice that was not applied yet is simply forgotten.
- **Messages.** What the stand-in may read of Public and direct messages is decided by the rules in `StandInMessages`, which the Core tests cover. No test of the host reads a stand-in's prompt for them yet.

**Pause on disconnect.** A match option for when no human is connected at all. It applies to matches that were set up with at least one human seat, so an AI-only match is never paused.

| Value | What happens when every human has disconnected |
|---|---|
| **Any match** (the default) | The match pauses, with or without AI seats |
| **All-human matches only** | A match with no AI seat pauses. A match with AI seats plays on, with the vacant seats on standing orders or with the stand-in if they were handed over, and its model calls keep costing money |

When a match pauses, the host saves it, stops the turn and beat timers, resolves nothing and starts no new AI consultation. A consultation that is already running may finish, and its orders are kept. The match resumes when any human rejoins, and the other vacant seats then follow the rules above. As built: a pause begins only with a drop, never because nobody has connected yet, so solo play, the console and a loaded match do not begin paused. A person counts as connected when their client holds a human seat, also a knocked-out one that watches. A match with no active human seat left, or whose human seats were all handed to the AI, never pauses. Connected players may still plan and press Ready during the pause. The first human who comes back to a match that was paused with nobody in it is told so (`resumedAfterEmpty` in `matchPause`).

**Three states wait on purpose.**

- **Nobody is connected,** also on a dedicated host. The match is saved and costs nothing while it waits, so an operator can stop the program and load the match later.
- **A battle whose only human party is gone,** with nobody else connected and Pause on disconnect set to all-human matches: it waits for any player, because the decision of December 16, 2026 keeps the battle for them, and it calls no model.
- **The person with control chose to wait.** They can change the answer, and so can whoever has control next.

This option is separate from "Pause and ask the host," which covers one player dropping while others are still connected.

**Turn timer.** Optional per match. When it runs out, unready human seats commit what they have. It never cuts off an AI consultation, which keeps its own deadline. When the turn timer is on, live battles also get a beat timer; when it runs out, unready beat orders commit. There's no separate option.

**How the turn clock runs.** Built December 18, 2026 (`AgentWars.Host/Sessions/Clocks`). A clock is armed when a turn opens for planning and every human seat has been claimed, and it starts when every connected, active human has sent `playbackFinished` for that turn, or 60 seconds after it was armed. A player who drops or is removed during the playback counts at once, a player who joins later does not move the clock, and the console's scripted players send `playbackFinished` at once. The clock stops while a battle holds the turn (also one that began during planning, and the offers of a resolution) and goes on with the time that was left, and a new turn starts a new clock. A change of the timer option takes effect when the next turn opens. At zero the host sends `sendNow` to each connected human seat that is not Ready, and the client answers with `timedReady` and its draft orders; the host keeps the legal ones (`OrderRules.KeepLegal`) and tells the seat what it dropped (`ordersDropped`). A seat that does not answer within 5 seconds commits nothing and plays its standing orders, a seat that is already Ready is left alone, and a player who joins after that commits nothing at once. From zero on nobody can take Ready back or start a battle in that turn (`timeIsUp`), while an edit within the 5 seconds still counts. The turn then resolves when the AI consultations have settled: the clock never cuts one off. A beat clock lasts a quarter of the turn time, at least 30 seconds and at most 2 minutes, and starts when a beat opens for a human party that is connected (or when one returns during the beat); at zero it asks for `timedBeatReady` in the same way, and a party that does not answer commits no orders. A battle offer gets a clock of the same length when it reaches a seat, and at zero it counts as Ignore through the same code as the player's answer. The host tells clients with `clock` (which clock, total and remaining milliseconds, whether it runs) when a clock starts, stops, goes on or ends, and to a client that attaches while one runs. A beat clock goes only to seats that see the battle's hex, an offer clock only to the seat that is asked, and a match with the timer off sends none. The pause and the stand-in of the next parts stop and start the same clocks; waiting for the beat's turn plans (a change on another branch) is not built here, so a beat clock starts when a human party is connected, whether or not AI sides still plan the turn.

---

## Joining and Rejoining

Decided December 12, 2026, with the encryption added on December 18, 2026. Built so far: the encrypted connection, the sign-in, the seats that a player keeps, goodbyes and heartbeats, the client's connection that comes back by itself and the list of recent games, with the console's `host`, `dedicated` and `join` modes using them. A host listens on this computer only unless it is told to listen on every network (`--listen network`). The screens for joining are not built yet.

- **Password.** The host may set a match password, 1 to 64 characters. The console reads it only from the environment variable `AGENT_WARS_MATCH_PASSWORD`, because other programs can read a command line. Without the right one, a client sees nothing about the match and cannot claim a seat. The password is never sent: the client proves that it knows a key stretched from it (PBKDF2 over SHA-512 with 210,000 rounds), and the host proves the same back.
- **Rejoin token.** When a player claims a seat, the host gives that client a random token, sent once, inside the encrypted connection. After a drop, only a client with the token can take the seat back, until the host seat releases it to anyone. Tokens belong to one run of the host. Loading a save makes every human seat vacant and open again. A token stands in for the password: a returning player proves the token instead, the host proves it back, and a valid token is let in also from an address that is blocked and on a host that is full. The host keeps the token itself, in memory, because the token is the key of the proof.
- **Kept seats.** A player who signed in and takes an open seat keeps it and gets the token (a `seatToken` message to that client only). Another player who asks for it is refused with `SeatKept`, while its player is connected or away. A rejoin with a valid token replaces the player's old connection at once, even when the host still counts it alive, and holds the seat again with no claim: the seat changes hands in one step of the host's loop, so nobody sees it vacant, and no question or pause starts. Whoever is in control may send `releaseSeat` (the seat's player is away) or `removePlayer` (connected or away). Both name a seat and never a player's ID. They open the seat to anyone, end the token, and follow the seat's standing orders until somebody claims it. A removed connection is closed, and the host seat cannot be removed. A removed player may sign in again as a new player. A player who holds no seat is forgotten when their connection ends. A client that signed in over the network must hold a human seat to observe, so a stranger cannot read every side or hold up the match. When every human in a network match is knocked out, only the watcher in control has to ask for the next turn. A client of the host's own process keeps the rules of solo play.
- **Signing in.** Inside the encryption and before any other message, the host sends a `greeting` (the protocol number, the game version, whether a password is needed, a random nonce, the salt and the ID of this run), the client answers with a `signIn` (the same two versions, a name, its own nonce, its installed map IDs, and one proof) and the host answers with a `welcome` or a `refused`. Nothing unsigned reaches a session, and an unsigned client cannot even name a game request, because the sign-in messages are a family of their own. An unsigned connection gets 4 KiB a line, 10 seconds for the handshake and 10 more for the sign-in, and the host takes 8 of them at once and 4 from one address. A wrong password is answered after a second, and 5 wrong passwords from one address within a minute block passwords from it for a minute. A client of another version, or without the host's map, is refused with one sentence. A joining client that hears nothing, or whose connection is cut before the sign-in is done, reads "The host did not answer in time. Try again in a moment." and may try again: only a line that is no sign-in marks a wrong program. The host logs a sign-in that ran out of time as "no sign-in in time", apart from "not a sign-in". Refused connections are logged once a minute for each reason, with a count and nothing about who they were.
- **What TLS does and does not do.** The host makes a new certificate for each run, and nobody vouches for it, so a client cannot check it the usual way. Somebody who only listens learns nothing: not the match, the token, or a proof to test passwords against. Somebody between the two computers, with a password set, must show a certificate of their own. Each side puts the fingerprint of the certificate that it sees or uses into its proof, so the proofs do not match and both sides stop. That attacker still holds one proof of the client and can test guesses against it offline, so a long password matters. Without a password, a new player cannot tell a false host from the true one, and the host's screen and the join screen say so, in the words of `ConnectionWarning.Text`. A returning player can tell, because the token's proof covers the fingerprint too. A client that typed a password stops when the host asks for none, because a false host could otherwise skip the check by not asking.
- **Goodbyes, leaving and heartbeats.** When the host ends a connection on purpose it says why first (host left, match over, removed, replaced by the same player's newer connection, host stopped), and a client that was told does not try to come back. A close that the host asked for takes two seconds in all, also when a client does not read. A player who leaves on purpose sends `leave`, which counts as a drop at once while the seat and the token are kept. Both sides of a connection over a network ping every 5 seconds and treat 20 seconds without a single received byte as a lost connection, so a big view over a slow line is not mistaken for silence. One line may take two minutes at most. Time in which a side chose not to read does not count against the other.
- **The client's connection.** `RemoteConnection` (`AgentWars.Host/Clients`) connects, signs in and gives a `SeatClient` its transport. It says where it stands in a `RemoteState`: connecting, signed in (with the host's stage, lobby or match), reconnecting with the attempt number, or ended with a reason. After a lost connection, or a heartbeat that went silent, a player who holds a seat signs in again with the token, with no password, 10 attempts in all: the first at once, then after 1, 2, 4 and 8 seconds, then 15 seconds apart. After the last, the player may retry by hand. Each new connection gets a new `SeatClient`, so the pairing of views and playbacks starts afresh, and a request that was on its way when the connection broke is not sent again; the drafts live in the screen and are not touched. The attempts stop at once for a goodbye, a refusal, a host with another certificate than the first connection's (no proof is sent), and a host of another run (the token is kept). A player with no seat has no token, so a lost connection ends for them and the join screen opens with its fields kept. **Recent games.** `RecentGames` keeps up to eight hosts (address, port, name, last use, and for a seated player the run's ID, the player's ID and the token) in `recent-games.bin` beside the key file, encrypted with the same `IKeyCipher` for this user, and in memory only where the cipher cannot store. It never holds the password. The token is dropped when the host removed the player, left or stopped, or no longer keeps the seat, and kept when the match is over (the host can open the lobby again), when the host is another run, and when it cannot be reached. A client also guards itself against a host: lists and texts of the lobby, pause, players and commander messages are bounded before a screen sees them, 16 refused messages end the connection, and the client stops reading when 1,024 updates or 64 MiB wait, which also leaves the host's pings unanswered so a host that is faster than the screen drops it and it reconnects. The console's `join` plays through `RemoteConnection` with `ScriptedClientPlayer`: in a lobby it takes its seat, asks for the home with its own number, and starts the match when it is in control and every seat is filled; in a match it claims its seat as before.
- **Never kept.** Passwords, proofs, tokens and nonces never go into a log, a save or a recording, and neither does a player's network address.

---

## Dedicated Hosts

Decided December 12, 2026. A dedicated host is `AgentWars.Host` running a match with no window and no player of its own.

- **Setup.** Match options, seats, AI commanders and the stand-in commander come from a settings file on the host machine. AI keys and the match password come from environment variables, not from that file.
- **In-match choices.** There is no host seat, so the connected player with a human seat who signed in first is in control. That player starts the match, releases seats, removes players and answers for a dropped one, such as what to do when a player drops. A stranger who signed in earlier but holds no seat never has control. While that player is away, the next connected one with a human seat does, and it comes back with the first. Nobody can change options or AI commander settings or see a key from a client.
- **When everyone leaves.** The program keeps running, and the Pause on disconnect option decides what the match does.
- **As built.** `dedicated --settings <file.json> [--load <match file>] [--data <folder>] [--matches <folder>] [--log-level info]` starts the program (`DedicatedHost` in `AgentWars.Host/Runner`, which uses `HostedGame`). The file is JSON of at most 256 KiB, nested at most 8 deep. It holds `port` (default 47800, 0 for a free one), `listen` (`this-computer` by default, or `network`), `map`, `seed`, `turns` (no limit by default), the match options under the console's names without the dashes (`ai-messages`, `agreements`, `knocked-out-messages`, `reveal-direct`, `ai-only-battles`, `beat-limit`, `battles`, `turn-timer`, `player-drops`, `pause-on-disconnect`, `knocked-out-see`, `human-beat-limit`, `sight-cues`, `full-detail`, `consult`), `seats` (two to six, each with `kind` `human` or `ai`, and optionally `name`, `home`, and for an AI seat `model`, `effort`, `sort` and `doctrine`) and `standIn` (`model`, `effort`, `sort`, `doctrine`). The values go through the same parsers as the console's options. An unknown name, a wrong value, a name given twice, an unknown or shared home, or a file with no human seat is refused with the place in the file (such as `seats[2].home`) and exit code 2, and no refusal repeats a value or the path of the file. A name that holds `key`, `secret`, `password` or `token`, at any depth, is refused with the environment variable to use. `--load` fixes the map, the seed, the seats and the options, so the file may then hold only `port`, `listen`, `turns` and `standIn`. A match file that is finished is reported, not hosted, and the program exits with 0. The sample is [doc/samples/dedicated-host.json](samples/dedicated-host.json).
- **Run.** The keys come from `AGENT_WARS_OPENROUTER_KEY` (every AI seat with a model) and `AGENT_WARS_STAND_IN_KEY`, and the password from `AGENT_WARS_MATCH_PASSWORD`. A host that listens on the network with no password logs the warning. The program logs `Listening on port N`, waits in the lobby until the person in control starts the match, keeps running when everybody leaves, and exits with 0 when the match ends and its last messages are out, after at most 30 seconds. A player who was away then finds no host. Ctrl+C, the stop signal and a closed console window (SIGINT, SIGTERM and SIGHUP, through `PosixSignalRegistration` in place of `Console.CancelKeyPress`) say goodbye with "host stopped", finish the match file and exit with 1, all within 4 seconds, and the handlers of the stop signal and of the closed window do not return until that is done, because Windows ends the program when a closed window's handler returns. No automated test sends a real signal: the stop is tested by cancelling the host's token.

A match hosted from inside a player's game is different: the host closes with that game, and the other players are disconnected. The match continues when the host loads its save.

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

- **The limit is data.** A regional map's maximum comes from its side groups, and the global map states its own. A match can't have more sides than the map has home regions. `SeatList.MaxSeats` is the ceiling for every map, and is built. Each map's own maximum is built too: `MapProfile.MaxSides` comes from the manifest's side groups, or is 6 for the global map, and creating a match refuses a seat count outside two to that maximum. No other code, message or screen may assume a number of sides.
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

**What a human may see.** Decided December 14, 2026: a human sees what Electron shows its one human, and no AI side is given another side's private records. With several humans that can be unclear, most of all for a fact that belongs to another human, such as their plans, economy or messages. Each such point is asked of the user and listed under Open Decisions below until it is answered, instead of being guessed. The sections below hold the answers given so far.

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

- **Public:** the map, turn, phase, settings and result, each seat's kind, nickname, code, home, knockout and place, the doctrine of each AI seat once the match has ended (a Random choice stays hidden until then), the controller of every home-region hex and, in a match with a turn limit and in every match once it has ended, each side's count of city hexes, in a seat's view and in the view of every side alike.
- **The seat's own:** units (with the carrier of a passenger, the birth hex and the code of the origin flag), standing orders of units that still exist, queues, stored points, credits, hire orders and last report.
- **From its perspective:** other units on visible hexes (ID, owner, hex, display number and the code of the origin flag, never a carrier), the controllers and fortified counts it may know, the current counts of damaged hexes it has explored, and its hex and unit intel.

The origin flag code of a unit is its subdivision code, or else its country code, and a seat that sees a unit learns it. **Decided (December 14, 2026):** a human client or observer also learns where and when each unit it sees was born, because Electron's Bonuses tooltip is the same for every unit: the birth hex, its terrain, the birthplace text, the turn it was formed, whether it is hired, whether a Neutral unit may be hired again, and the tech tier of its birth hex. These come as `UnitBirth` records beside the view (`Births` of the view updates, of `MatchEnded` and of what the client reads), for each unit in the view and each casualty that the seat's last turn report names, and never inside `MatchView`. An AI commander never gets one, so no briefing, tool result or prompt changes. A unit out of sight has no record, and the host keeps the births of the units that a turn removed only until the next turn resolves.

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
- **A model thinks while the humans plan, and only its own seat's part comes back.** Humans edit and Ready meanwhile, and the turn waits for the consultation to settle or time out (675 seconds). The result never overwrites an edit that a human made. A bad row of a model's reply is dropped when the reply is read. What a failed, timed-out or skipped consultation leaves behind is in [hybrid-ai.md](hybrid-ai.md), What Comes Back. No view or seat message holds a commander's memory, prompt or key. Its broadcasts and strategy notes go to every human client, whether the player is in, out or only watching, in a `commanderWords` message of their own that is never part of a view. No AI side ever gets another side's strategy note: not in a prompt, a briefing, a talk prompt, the result of a tool or a view (`CommanderSecretsTests` reads every one of them for a marker).
- **Edits change the state at once and are refused while the seat is Ready.** Ready commits a plan, and the player takes it back first. An edit is answered to its own seat. A queue edit may apply in part: the entries that can't be built are skipped, and the seat gets the reason for the first one and then its new view. Only a dismissal can change what other seats may see, so only it sends them a new view. An edit for another turn is refused as a stale turn.
- **A seat that is out is not waited for.** The turn does not wait for it, its commander is not consulted, its edits are refused, and a Ready from it commits nothing. It still gets its view and the final view.
- **A hosted match has the starting settings it was opened with, and the defaults when none are named.** The new-game screen can choose them for a match that the client hosts, the host seat changes the rules and the options for messages on the Match tab of Settings while it plans a turn, and a match that joins over the network has the defaults, until the lobby for several humans lets the host choose. The defaults are the Default size (medium, which doubles the unit caps of Small), fog on, all four bonuses low (the reference's Default level), a start in January, and an end when one side is left or the turn limit passes. Besides the options for messages and agreements, which Match Options and Commanders describes, the host accepts a size, a victory rule with its turn limit, fog, and the four bonuses with the starting month. The new-game screen offers the rule, the limit, the fog, the bonuses, AI-to-AI messages and the five allowances.

### Boarding and Going Ashore

Every seat, human or AI, can load land units in two ways:

- **A cargo slot edit** loads a unit into a slot of a ship or an air unit, or unloads the slot, at once during planning. Only its own seat gets a new view, where `OwnUnit.Carrier` shows the result. No other seat's view or playback ever shows a carrier.
- **A boarding order** is part of the plan that Ready commits, and is applied when the turn opens.

In the reference, only the human edits slots and only the AI commanders give boarding orders.

Going ashore by a move is the one rule where what a seat may do depends on its kind. The user decided to keep this difference of the reference on December 13, 2026. It holds for every human seat in a match with several, and the code asks `AshoreRules.MoveUnloads`.

| Case | Human seat | AI seat |
|---|---|---|
| A move to another hex for a unit aboard | The whole Ready is refused with the reference's text. The seat unloads the unit on a landing hex with a slot edit first, and the unit can then move on the same turn | The unit leaves its carrier at once, on any hex, when the plan is accepted. The move is then checked like any other |
| That move is not legal | Nothing changes | The move is dropped and the unit stays off its carrier, also in open water. Only a destination off the map leaves it aboard. This is a kept reference bug ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Kept Until the End of the Port) |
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
- **Direct:** a message to one other human or to one AI commander. Only the sender and the recipient see it.

Each human sees Public, their own direct messages and every message between two AI sides, with fog on or off. A message between another human and an AI side stays hidden from a player until the match ends, when every human reads it. An observer sees it during the match (`MessageVisibility`). The host sends them in a separate `messages` update, once: a whole history when a player first holds a seat, and then only new lines. AI commanders still see only their own messages. The lobby has its own chat, which doesn't carry over into the match.

**When a message goes out.** Human messages use the same chat panel, length limit and delivery rule as messages to commanders. **Decided (December 14, 2026):** a message is delivered when the turn resolves, not when the sender presses Ready. Until then the sender can change or cancel it, after taking Ready back. The messages of a seat that is not Ready wait for the next turn.

**What a human sees of agreements.** **Decided (December 14, 2026):** every human client gets, during the match, every AI commander's agreements with their terms, intent, reasons and decisions, every stance (trust and threat, without its written reason) and every posture, also between two AI sides, as the reference's one human sees them in the charts. They come in a `relations` message of their own and never in a view. The view's `SeatDiplomacy` still holds the state of the agreements with the seat's own side, and no AI side gets another side's records. This replaces the rule of December 11, which kept the terms and the reasons from every human but the keeper's counterpart.

[commander-messages.md](commander-messages.md) has the rules as built, and the reason for each difference from the reference.

### Charts, Relationship Graph and Replay

The reference shows charts and the relationship graph to its human only, and AI commanders never see them. With several humans, each human sees either everything (as the single human does today) or only what their seat could know. **Decided (December 14, 2026, replacing the rule of December 11):** during the match every human gets all the AI sides' numbers and relations in the charts and the relationship graph, as the single human does: the agreements, stances and postures of every AI side. Another human's units, production and credits stay hidden until the match ends, unless a human is observing every side after a knockout (see Knocked-Out Humans below). After it ends, charts, the relationship graph and replay show everything to everyone. The host sends the relations and the numbers of the sides in two messages, `relations` and `statistics`. The `statistics` message is filtered for each client's seat (`StatisticsVisibility`): another human's side and its captures are left out until the match ends, an observer gets every side, and the whole history is sent again when the match ends. The recorder (G3.8) extends the same history instead of building another. The replay of a live match keeps the rule of December 11, which is Electron's: until the match ends, each human replays only what their seat could see, unless they observe every side after a knockout.

### Tactical Battles

This is the hardest change. In the reference, a tactical battle pauses the whole strategic map. A battle offer goes to the one human when their hex holds exactly one other owner, and AI-only battles run when no human is playing. With several humans, any battle involving one of them makes the others wait.

Options considered:

| Option | What happens | Cost |
|---|---|---|
| A. Battles for every human | Every battle involving a human is offered; other players wait and may watch | Long waits in large matches |
| B. Human against AI only | Battles between a human and an AI or Neutral are offered; human-against-human contacts resolve with strategic dice | Players lose the most interesting battles |
| C. A match option | The host chooses A, B or off when creating the match | One more option to explain |
| D. Simultaneous battles | Battles in different hexes run in parallel; the strategic turn waits for all of them | Most complex; resolution order across battles must stay deterministic |

**Decided (December 11, 2026): C, with B as the default when the match has an AI seat. Decided (December 12, 2026): when every seat is human, A is the default,** because B would leave such a match with almost no battles. The lobby sets the default from the seats, and the host can change it before the match starts. It does not change by itself during a match, even if a dropped player's seat is handed to an AI. **Decided (December 16, 2026), replacing the earlier rule that it stays fixed:** the host seat may change it during a match with `changeOptions`, as it changes the other battle options.

B keeps the single-player experience unchanged, avoids the worst waits, and leaves A available for small matches between friends.

Battles are offered after resolution, one at a time. While one is fought, the other humans wait and may watch. A player who watches a battle sees only what their own seat can see (everything, with fog off), because the host sends each client only its seat's view. Watching never shows a third party what the fighters see through fog.

**As built (G3.7).** After the strategic ranged phase, the host works out the offers (`BattleOffers`) and asks each human who plays, one at a time in seat order, which of its offered hexes to fight, if any (`battleChoice`). While the offers are open, an offered seat's view shows its offered hexes as seen this turn, as the reference's does (`BattleOffers.Widen`). A human picks at most one hex, and a hex that an earlier choice claimed drops out of later offers. A human may also start a battle from a contested hex it sees during planning (`startBattle`), which holds the turn until the battle ends. A human who has already fought a battle in the turn cannot start one this way. The parties commit their beats (`beatReady`, `beatUnready`), edit cargo slots (`battleCargoSlot`) and leave (`exitBattle`), and a model-led party is consulted. Between two humans, lead and opposing follow seat order, and either may exit. A human's orders are checked and refused with a reason whichever party it is, and are never cleaned as an AI's draft is. A human party whose player drops misses its beats with empty orders while another human party holds its seat. **Decided (December 16, 2026):** when every human party of a battle has dropped, the battle pauses: it plays no beat and writes nothing to the match file, the host goes on reading messages so that the player can reclaim the seat, and every client's view says that the battle waits (`battlePaused`). A player who reclaims a party's seat gets the battle as it stands and carries it on. This is apart from the Pause on disconnect option above, and the person in control can end the wait for an absent seat with the answer "standing orders" (see Vacant human seats).

**The end of a battle between two humans.** Decided by the user for the multiplayer milestone, replacing the rule of December 17, 2026, which ended such a battle after three quiet beats or at the AI-only beat limit because it shares its shape with a battle between two AI sides. A battle between two humans ends only when a side is wiped out, when a player exits, or at its own beat limit, the *beat limit between humans*: 20, 30, 40, 50, 100 or no limit, 50 by default (`BattleSettings.HumanBeatLimit`, in the match file as `human_beat_limit`). The host chooses it, and the host seat may change it during a match. At the limit the battle closes as an AI-only battle does at its own limit, so both sides keep what stands and weakened units are lost. Quiet beats still count but end nothing, and the AI-only limit does not apply. A battle between a human and an AI side or Neutral has neither ending, and a battle between two AI sides ends as before (`AiOnlyBeat.Finish`).

**What the host tells a client about battles:**

- A seat's own view says whether it has fought a battle this turn (`FoughtThisTurn`). No other seat's view does.
- An offer lists the seat's own units in each offered hex. Apart from those, it lists the contested hexes that the seat sees and cannot fight. It never lists a hex that the seat does not see.
- The notice that ends a battle lists the strategic units the battle destroyed: all of them for a viewer that sees the hex, and only its own for any other.
- A human whose beat is refused as it resolves gets the reason.
- A message written during a battle reaches its readers marked as such, and the mark carries no battle or beat.

The sides of a battle are public. Its view goes to the parties and to the seats that see the hex. A seat that sees the hex but does not fight sees the battle and each beat through its own fog: units, marches, shots and losses on hexes it does not see are left out, the rubble and fortifications of cells in hexes it has not explored are hidden, and other sides' units show no cargo or mercenary mark (`BattleWatch`). A seat that does not see the hex gets one notice with the sides and the battle's continents when it starts and one when it ends, never one for each beat, so it cannot count the beats. Every seat that is not a party shows as waiting. As built in the client, a seat that sees the hex gets a banner with Watch, and the battle opens for it only when it presses Watch; it can leave with the "World map (view only)" button or Escape, which send nothing, and it gives no order. A battle between two humans counts its beats against the human beat limit. When a beat clock ends the party answers the host's `sendNow` with `timedBeatReady`, and an offer that the host's clock ended closes the dialog with no answer from the client.

An observer who views as a seat that cannot see the battle's hex is changed to All sides while the battle shows, and goes back to that seat when it closes. A seat that sees the hex keeps its own fog. A local observer of a match with no human seat readies the beats of an AI-only battle one by one and may exit. A battle of AI sides runs while a human plays only when one of its seats was handed to the AI after a load. Nobody may observe then, so its beats play by themselves, and a human who sees the hex has Ready and Exit Battle disabled. A match that the client starts has no AI-only battle unless the observer's new-game screen or the console turns them on, and a match with a human seat offers that human its battles against AI sides. AI-only battles are off there whatever the choice, because only an observer answers an offer between AI seats ([combat-rules-v4.md](combat-rules-v4.md), Tactical Battles in the Port; [architecture-v1.md](architecture-v1.md), The Protocol as Built).

### Match Options and Commanders

Only the host seat changes match options and AI commander settings, as the single human does today. On a dedicated host they come from its settings file instead. Every client can see the options.

**The options for messages and agreements.** A match starts with eight (`DiplomacySettings`): AI-to-AI messages (on by default), one allowance for each of the five agreement kinds (Default, which is `limited`), Knocked-out players can message (off) and Reveal direct messages after the match (off). The console sets them with `--ai-messages`, `--agreements`, `--knocked-out-messages` and `--reveal-direct`, and they are stored in the match file. The new-game screen's Game Options sets the first two, and the Match tab of Settings shows the last two read-only for everyone, as "Knocked-out players can message" and "Reveal direct messages after the match". The lobby of a hosted match carries both in its options (`LobbySettings`), so that every guest reads them before taking a seat and the host player sets them before the start, and the match is built with the values the lobby showed. They stay read-only during the match (decided December 14, 2026).

**The options for battles.** A match also starts with three battle options (`BattleSettings`): which AI-only battles are offered (`ai_only_battles`: None, Balanced, Unbalanced or Random), how many beats an AI-only battle may last (`ai_only_beat_limit`: 20, 30, 40, 50, 100 or no limit), and which humans may fight (`human_battles`: Off, human against AI, or every battle, a port option for several humans). They are stored in the match file with the battle that is being fought, if there is one. **Decided (December 15, 2026), changed when a human could fight (G5.2): the defaults of `BattleSettings` and of the console stay off,** no AI-only battle (the reference's new match uses Balanced), a limit of 30 and no battle for a human, because a console run has no player to answer an offer. The Godot client's new match with a human seat asks for human against AI, and for no AI-only battle. A stored value follows the reference: a missing AI-only mode reads as None, and a missing or unlisted limit reads as no limit. The console sets them with `--ai-only-battles`, `--beat-limit` and `--battles`, the host seat's `changeOptions` request may carry them, and the client keeps its own options read-only during a match. The AI-only default stays off in the client, which is a known difference from the reference.

**The options for several humans.** A match also starts with four options for matches that several people play (`HumanSettings`): the turn timer (off, or 2, 3, 5, 10 or 15 minutes, off by default), what happens when a player drops (`StandingOrders` by default, or `AskHost`), which matches pause when no human is connected (`AnyMatch` by default, or `AllHumanOnly`) and what a knocked-out human sees (`OwnView` by default, or `EverySide`). With the beat limit between humans they are stored in the match file and read as these defaults when a key is missing. The console sets them with `--turn-timer off|2|3|5|10|15`, `--player-drops standing-orders|ask-host`, `--pause-on-disconnect any|all-human`, `--knocked-out-see own|every-side` and `--human-beat-limit 20|30|40|50|100|unlimited`, for `local` and `host`; a load and a join refuse them. The turn timer acts now (see How the turn clock runs below); the pause and the views of knocked-out players come with the work that follows. A match that one person plays never changes because of them.

**Whether a player is offered battles.** The client's launch option `battles=on|off` and the game menu's Offer tactical battles tick decide whether a player is offered battles; the tick is the seat's `offerBattles` request.

**Changing them during a match.** Decided December 14, 2026: the host seat can change six of them with one `changeOptions` request, AI-to-AI messages and the five allowances. The other two are fixed when the match starts, and the request cannot carry them. The same request may also carry the three battle options (the AI-only mode, the beat limit and the mode of battles with humans), and one it does not name stays as it is. Sight cues goes the same way. The request may also carry the turn timer (`turnTimer`: "off", "2", "3", "5", "10" or "15"), what a drop does (`playerDrops`), the pause option (`pauseOnDisconnect`) and the beat limit between humans (`humanBeatLimit`: a number or "unlimited"), as text or names so that "off" and "leave it as it is" differ. A value that is not offered refuses the whole request. What a knocked-out player sees is fixed at the start, like the two message options beside it.

A second request, `changeRules`, changes the victory rule, the turn limit and the four bonuses, and nothing else: the size, the starting month, the fog and the seats stay as they were. A turn limit may not be earlier than the current turn, a limit equal to it ends the match after that turn resolves, and Deathmatch drops the limit. The new values count from the resolution of the turn in progress, a change that arrives while a turn resolves counts for the turn after, and every client reads them from its next view. It has the same right and the same rejections as `changeOptions`. The host seat is the first human seat, and it may send the request whether it is Ready or knocked out, and also while it observes. While that seat is vacant nobody can. A match with no human has no host seat, and the observer that the host's own process makes (never one from a socket) counts as the host, as the reference's watcher can change options, for both requests. A change closes the agreements that a lowered allowance no longer permits, and results that arrive later, such as a round of talks that was out, follow the options in force then.

### Save and Load

Only the host saves. In a match hosted from a player's game, the host seat saves. A dedicated host saves by itself, and no client can ask it to. A save holds every seat's units, orders and messages, so it is never sent to a client. Decided December 12, 2026: this holds for the first release, and letting other players ask the host to save waits until playtesters want it.

The host saves every match and loads one ([save-files.md](save-files.md)), and the client opens one with `load=`. Until G4.3 builds the screens for it, a player cannot open a match from the client's menus, and the client says so before it ends a running match. The client plays one human seat of a loaded match, so a file with another active human seat needs that seat given to the AI.

A saved match records which seats are human. When it loads, each human seat starts vacant, and any client may claim it, also a different person than before. The match waits until every human seat that is still in the match has been claimed.

**A seat that nobody comes back for.** Decided December 17, 2026: the host may hand an active human seat to an AI commander, at the load or while the loaded match waits for its players, and a later load may give the seat back to a person. The seat keeps its side code, units, orders, credits, messages and agreement records. [save-files.md](save-files.md), Handing Over a Seat and Giving It Back, has the details, also for a seat in an open battle.

### Knocked-Out Humans

In the reference, the one human can watch every side after being knocked out, because no other human is left to be helped by it. With several humans, a knocked-out player who sees everything could pass on hidden positions.

**Decided (December 11, 2026):** two match options, side by side, apply while another human is still playing.

The first is Knocked-out players see:

- **Own view** (the default): the host keeps sending only what their own seat could know.
- **Every side:** the host sends them the full state, so the players have to trust each other.

The second is Knocked-out players can message:

- **Off** (the default): they can read their messages but not send any.
- **On:** while another human is still in the match, even a vacant seat, they can send Public and direct messages to other humans, and an active human can write to them. They and the AI commanders cannot write to each other, because a commander is never offered a side that is out as a recipient. Their messages are delivered each time a turn resolves, even when their client has dropped, because a knocked-out seat no longer commits a turn. They can change a message until then.

Neither option opens other people's direct messages. Those stay private, as in Messages above.

Once no other human is playing, a knocked-out human observes every side and can't send messages, as in the reference. Any draft that is left is deleted when that turn resolves, and the client gets the watcher's history when it starts to observe.

**Every side, as built.** When the option is Every side, the host accepts an `observe` request from a human whose seat is out even while other humans play, and sends it the observer's views, so it can pick a seat to view as. Such a watcher never holds up a turn, because a turn waits for observers only once no human plays. It reads messages as a player does, so the option opens no one's direct messages, and it may still write when Knocked-out players can message is on. Its statistics rows are every side's except one that the stand-in plays, which stay hidden until the match ends. With Own view the request is refused while any human plays.

**A client with no seat.** A client that signed in and holds no seat is told the list of players (`players`) and nothing else about the match, and may send only a claim. In a running match it is let go with the goodbye reason `noSeat` after two minutes without a seat, and may sign in again. A new player who signs in when no active human seat is open, held or kept, is refused with "Every seat of this match is taken."; a player who rejoins with a token is not.

**Observing, as built.** An observer is a client that watches and gives no orders. It sends an `observe` request, which names one seat to watch as, or none for every side. The host refuses it while any human seat is still playing, vacant seats included. It is also refused for a seat that does not exist or is out. The client of a knocked-out human may observe, and then gets observer views instead of its seat's view. A second request changes the view at once and keeps what the observer already asked for this turn.

**The lobby, as built.** Before a match the players gather in a lobby that `LobbySession` in `AgentWars.Host/Lobby` runs on its own event queue, so no part of a match is touched. It holds the map, the seats (human, AI or closed), the options of the match and the chat, and tells every client the same `lobbyState`, with its own seat, whether it controls and whether it is the host player. A client takes a seat with `lobbyTakeSeat` (a registered player gets a `seatToken`), leaves with `lobbyLeaveSeat`, picks a home with `lobbyHome`, renames itself with `lobbyName` and writes with `lobbyChat`. A home is on the map and held by one seat only, and a name is cleaned as a nickname is. A chat line has 1 to 300 characters and no control character, a player may write one line a second after a burst of five, the last 100 lines go to a player who arrives later, and nothing of it is logged, saved or kept past the start. Only the host player changes the map (`lobbyMap`), the options (`lobbyOptions`, which carry the options for several humans and, in `setup`, the game options of the solo screen: game size, starting month, victory rule and turn limit, fog of war, sight cues, the four bonus levels, AI messages and the agreement allowances, each checked against the values the match offers and fixed in a saved match), a seat's kind (`lobbySeatKind`), an AI seat's commander name and model (`lobbyCommander`, never a key) and the door (`lobbyOpen`). Closing or handing out a seat that a player holds, and a change of map, need `confirmed`, and the refusal (`needsConfirmation`) names who would lose a seat. A change of map opens every seat and clears the homes, and is refused while a connected player lacks the map. The start waits on facts that `lobbyState` lists as `startWaits`: a human seat with nobody (`seatEmpty`), a holder who is away (`playerAway`), a holder with no home (`needsHome`) and fewer than two sides (`needsTwoSides`). The person in control starts the match with `lobbyStart`. On a host with a player that is the host player, and empty seats block the start. On a dedicated host it is the first connected player who holds a seat, an empty seat blocks nothing but needs `confirmed`, and no one but that player may change the seats. A new match leaves empty and closed seats out and renumbers the rest with their names, homes and commanders, and the checked start (`LobbyStart`) names each seat's old and new number. The lobby of a saved match (`LobbyContents.ForLoaded`) fixes the map, the options and every home, lets active human seats be taken by anyone, lets a knocked-out seat be claimed without needing it, lets the host player hand a human seat to the AI, keeps an empty seat on its standing orders, and is refused for a finished match. A lobby request in a running match is answered with `notInLobby`.

**From the lobby to the match and back, as built.** `HostedGame` in `AgentWars.Host/Hosting` hosts a game from the open door to the last goodbye. It starts closed, with no listener, and owns the run's certificate (made when the door first opens and kept to the end, so a returning player sees the same fingerprint), the gate, the register and the news of the commanders. Each connection has a route to the stage that is current: the lobby, the match, or the room that waits after a match. A sign-in that finishes while the stage changes waits for the next stage, and a connection that a closing stage refuses is offered to the next one, so nobody is lost between them. The start (`StartMatchAsync`) builds the map, the match file and the session first, and only then moves anyone: the register's seats are renumbered from the lobby's numbers to the match's, `matchStarting` names the map and the player's own seat, each connection is attached to the match already seated, and a drop that arrived meanwhile goes to the match too. A match that cannot be built disconnects nobody: the lobby opens again and tells the players in one sentence. A match that ends by its own rules hands its connections back after their last messages, with no goodbye. `HostedGame` keeps them in a small waiting state that answers pings, notes drops and refuses every request with `matchOver` ("The match is over."), and a player who signs in then is refused with the same words. `ReturnToLobbyAsync` closes the match file, clears every seat but keeps every token, and gathers the same connections in the next lobby, so a player who was away at the end rejoins it with the token. A match that was cancelled or failed closes its clients as before, with the goodbye "host left" for a game where a player is the host and "host stopped" for a dedicated one. Closing the door closes the listener and keeps the players. It can open again in a lobby and during a match, on another port or with another password, which applies to later sign-ins. A listener that breaks closes the door with a sentence and leaves the match running. `CloseAsync` says goodbye in every state, stopping the listener first, then the session, and last closing the match file. A game that a player hosts from the client opens its lobby through `HostedLobbies` (`BeginNew` with a `NewLobbyRequest`, or `BeginLoaded` with an opened saved match), because `BeginLobby` takes internal types. The request carries the commanders' keys and the stand-in's set-up as host-side values only, and no message of the lobby holds one (`HostedLobbiesTests`).

While no human is playing and somebody observes, a turn resolves only after every AI consultation has settled and every observer has asked for it, with the same Ready request that a seat uses, for the current turn and with empty orders. An observer may look, change its view and ask while the commanders still think, and it takes the ask back with Unready. A match can be created to wait for an observer: while no human is playing, no turn resolves until an observer is there and asks, and a dropped observer does not set it running. The client's own matches use this, and the console runner does not, so its matches run as they did before.

An observer gets the playback of every side, or that of the seat it watches as. If that seat is knocked out, the observer goes back to every side before that turn's playback and view are sent, so both are those of every side. At the end the observer gets one final message with the view it watches, which says whether it is an observer's and whose.

### The End of a Match

Unchanged: the reference's win rules, knockout and standings apply to every seat. Each human sees the results screen, with the standings of every side and the doctrine that each AI seat drew. A client that joined a match another process hosts gets the status of each AI commander (its model, state and cost) while the match runs, at most twice a second, and the last costs before the end of the match. It still gets no activity log, so its standings show no commander lines ([ux/new-game-dialog.md](ux/new-game-dialog.md), Known Deviations).

Once the match ends, the recording opens with fog lifted to everyone. Public messages and every message to or from an AI commander are revealed. Direct messages between humans stay private unless the match option to reveal them is on, and then they are revealed too. The host sends every client its history, restarted for this row of the table, before it sends the end of the match.

---

## Cost and Trust

- **Every client sees what the models cost.** The host tells each client that holds a seat or watches the model, state, number of consultations and cost of each AI seat. It never sends a key, a prompt, a reply or the set-up of a stand-in. It also sends every joined client the list of human seats, with each player's name, whether they are connected or away, whether a stand-in plays the seat and the round trip, at most every five seconds for round trips alone.
- **The host pays for every model.** All AI consultations run on the host with each AI seat's key. Say this plainly when a match is created.
- **Keys stay on the host.** Keys are only ever entered on the host's machine: in the host player's own game, or in a dedicated host's environment. No key is sent over a socket, in either direction. A key typed in the game is encrypted for the current Windows user and kept in a file of its own, and on Linux and macOS it stays in memory only until those versions ship (decided December 14, 2026).
- **Clients are not trusted.** The host validates every request against the requesting seat, as the reference validates IPC payloads.

---

## Open Decisions

| Decision | Decide by | Decision or working assumption |
|---|---|---|
| What a human may see in general | Decided December 14, 2026 | What Electron shows its one human. A point that several humans make unclear is asked of the user and listed here until it is answered. None is open today |
| Tactical battles with several humans | Decided December 11, 2026 | Match option. The default is human-against-AI only, or every battle when all seats are human (added December 12, 2026). A watcher sees only what their own seat can see |
| What each human sees in charts, the relationship graph and replay | Decided December 11, 2026, changed December 14, 2026 | During the match every human gets all the AI sides' numbers and relations (agreements, stances, postures), and another human's units, production and credits only when the match ends. Replay of a live match keeps the first rule |
| Messages between seats | Decided December 11, 2026 | Public messages to every human at once, plus direct messages to any one human or AI |
| A disconnected human's seat | Decided December 11, 2026 | Standing orders with no pause by default. A match option pauses and asks the host: wait, standing orders, or hand the seat to the stand-in commander until the player rejoins |
| Turn timer | Decided December 11, 2026 | Optional, off by default. Unready human seats commit what they have; it never cuts off an AI consultation. Live battles get a beat timer whenever it's on |
| What a knocked-out human sees | Decided December 11, 2026 | A match option while another human is still playing: own view by default, or every side |
| Whether a knocked-out human can send messages | Decided December 11, 2026 | A second match option beside it, off by default. On, a knocked-out human can write to Public and to other humans, but not to an AI commander |
| Messages after the match | Decided December 11, 2026 | The recording opens fog-lifted to everyone; direct messages between humans stay private unless the match option to reveal them is on |
| What happens when every human seat is vacant | Decided December 12, 2026 | The Pause on disconnect match option: any match pauses by default, or only all-human ones. Built December 19, 2026: the host pauses, saves, and waits for the first human to return |
| Who may connect and claim a seat | Decided December 12, 2026, encryption added December 18, 2026 | An optional password and a rejoin token for each player, inside a TLS connection with a certificate that the host makes for each run. The password and the token are proved and never sent |
| Who controls a match on a dedicated host | Decided December 12, 2026 | A settings file for setup, and the first connected human seat for in-match choices |
| Which commander takes over a dropped seat | Decided December 12, 2026 | An optional stand-in commander set up on the host, with full diplomacy. Without one, a seat cannot be handed to an AI |
| Whether two players may have the same name | Decided December 12, 2026 | Yes. A numbered flag goes with every name, and code identifies seats by ID |
| How many sides a match may have | Decided December 12, 2026 | Each map sets its maximum: six on the global map, and one for each home region on a regional map, three to six today. An experiment, to be judged by playtests |
| Who can save a match | Decided December 12, 2026 | Only the host. The file never goes to a client |
| Side codes in unit IDs and AI prompts | Decided December 12, 2026 | The reference has `h1` for its one human and `a1` to `a4` for AIs, and unit IDs start with them. The port uses `h1` to `h6` and `a1` to `a6`, each numbered in seat order, so a match the reference can play keeps its exact codes. A handed-over seat keeps its `h` code. Players see the numbered flag and name, not the code |
| Reclaiming or converting seats on load | Decided December 17, 2026 | Built: any client may reclaim a vacant human seat, and the host seat may convert it to AI at the load or while the match waits. A seat that a person held can be given back at a later load ([save-files.md](save-files.md)) |
