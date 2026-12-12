# Multiplayer

*Version 1.0, December 2026. Design intent for the Godot port. A stub host loop with human and AI seats, Ready that can be taken back, and reclaimed seats is built. Everything else here is design intent.*

Multiplayer is designed in from the start of the port, not added later. This document says what a match with more than one human looks like, which reference rules change, and which questions must be answered before the code that depends on them. The host, seat and protocol design it rests on is in [architecture-v1.md](architecture-v1.md).

---

## Goals and Non-Goals

**Goals:**

- Any mix of human and AI seats in one match, two to four sides, on the global map or any regional map.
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
| Human seat | A side played by a person, claimed by one connected client or vacant |
| AI seat | A side played by a commander through the host's commander pool |
| Neutral | Not a seat. Units of a knocked-out side and unclaimed land, as in the reference |

---

## The Turn With Several Humans

The reference's WEGO turn already suits networking: everyone commits, the engine resolves, everyone sees the result.

1. **Planning.** Each human plans in their own client against their own view. AI consultations run on the host at the same time.
2. **Ready.** Each human marks Ready and may take it back until the turn resolves. Each client shows who is still planning, human or AI.
3. **Resolve.** The first turn does not resolve until every human seat has been claimed once, so the turns do not run out before anyone joins. After that, when every human seat is Ready and every AI consultation has settled or timed out, the host resolves the turn.
4. **Playback.** Each client plays back the resolution as its seat saw it.

**Vacant human seats.** A human seat whose player has disconnected runs on its standing orders, like an AI seat whose consultation timed out, so the match does not stall. That is the default, with no pause.

Orders a player committed before disconnecting still count for that turn, because marking Ready was a commitment and losing a connection does not take it back. A player who reclaims the seat before the turn resolves finds it still Ready, and may take that back or send new orders.

A match option, "Pause and ask the host," instead pauses the match and lets the host choose: wait for the player, run standing orders, or hand the seat to an AI commander until the player rejoins and takes it back.

**Pause on disconnect.** A match option for when no human is connected at all. It applies to matches that were set up with at least one human seat, so an AI-only match is never paused.

| Value | What happens when every human has disconnected |
|---|---|
| **Any match** (the default) | The match pauses, with or without AI seats |
| **All-human matches only** | A match with no AI seat pauses. A match with AI seats plays on, with the vacant seats on standing orders, and its model calls keep costing money |

When a match pauses, the host saves it, stops the turn and beat timers, resolves nothing and starts no new AI consultation. A consultation that is already running may finish, and its orders are kept. The match resumes when any human rejoins, and the other vacant seats then follow the rules above.

This option is separate from "Pause and ask the host," which covers one player dropping while others are still connected.

**Turn timer.** Optional per match. When it runs out, unready human seats commit what they have. It never cuts off an AI consultation, which keeps its own deadline. When the turn timer is on, live battles also get a beat timer; when it runs out, unready beat orders commit. There's no separate option.

---

## Joining and Rejoining

Decided December 12, 2026. Not built yet: today's listener accepts connections from its own machine only.

- **Password.** The host may set a match password. Without the right one, a client sees nothing about the match and cannot claim a seat.
- **Rejoin token.** When a player claims a seat, the host gives that client a random token. After a drop, only a client with the token can take the seat back, until the host seat releases it to anyone. Tokens belong to one run of the host. Loading a save makes every human seat vacant and open again.
- **No encryption in the first release.** The password keeps strangers out, but someone who can watch the network can read it and the match. Say so on the host screen, and tell players not to reuse a password. Passwords and tokens never go into a log, a save or a recording.

---

## Dedicated Hosts

Decided December 12, 2026. A dedicated host is `AgentWars.Host` running a match with no window and no player of its own.

- **Setup.** Match options, seats and AI commanders come from a settings file on the host machine. AI keys and the match password come from environment variables, not from that file.
- **In-match choices.** There is no host seat, so the first human seat makes the choices the host seat would, such as what to do when a player drops, or releasing a seat. While that player is away, the next connected human seat does. Nobody can change AI commander settings or see a key from a client.
- **When everyone leaves.** The program keeps running, and the Pause on disconnect option decides what the match does.

A match hosted from inside a player's game is different: the host closes with that game, and the other players are disconnected. The match continues when the host loads its save.

---

## Matches With No AI Seats

Two to four humans can play with no AI commander, on any map and with every rule option. Such a match works like any other, with these differences:

- **No key and no model calls.** Creating, hosting, joining and finishing the match needs no OpenRouter account, for anyone.
- **Turns** resolve as soon as every human seat is Ready. There are no consultations to wait for.
- **Tactical battles** between humans are offered by default (see Tactical Battles).
- **Diplomacy** happens in Public and direct messages. Stances, recorded agreements and propaganda belong to AI commanders in the reference, so they do not appear, and the engine enforces no deal between humans.
- **Neutral** plays by the engine's rules, as in any match, and never calls a model.

---

## Reference Rules That Change

The reference assumes one human everywhere: `HUMAN_SEAT_ID` appears in 103 of its source files. Each assumption below must be restated for many human seats. The rest of the rules carry over unchanged ([combat-rules-v4.md](combat-rules-v4.md)).

### Fog of War and Views

Unchanged in principle: each seat sees its own fog. The difference is enforcement. The reference's main process holds the full state and its screen draws the human's fog. The port's host sends each client only its seat's view, so a modified client cannot see through fog.

### Messages

In the reference, the human sees only their own messages with fog on and every message with fog off, and each AI commander sees only its own. **Decided (December 11, 2026):** humans get two kinds of message.

- **Public:** one channel shared by every human seat. AI commanders never see it.
- **Direct:** a message to one other human or to one AI commander. Only the sender and the recipient see it.

Each human sees only Public and their own direct messages, with fog on or off. AI commanders still see only their own messages. Human messages use the same chat panel, the same length limit and the same delivery rule as messages to commanders: delivered when the sender's turn commits. The lobby has its own chat, which doesn't carry over into the match.

### Charts, Relationship Graph and Replay

The reference shows charts and the relationship graph to its human only, and AI commanders never see them. With several humans, each human sees either everything (as the single human does today) or only what their seat could know. **Decided (December 11, 2026):** each human sees only what their seat could know until the match ends, unless they are observing every side after a knockout (see Knocked-Out Humans below). After it ends, charts, the relationship graph and replay show everything to everyone.

### Tactical Battles

This is the hardest change. In the reference, a tactical battle pauses the whole strategic map. A battle offer goes to the one human when their hex holds exactly one other owner, and AI-only battles run when no human is playing. With several humans, any battle involving one of them makes the others wait.

Options considered:

| Option | What happens | Cost |
|---|---|---|
| A. Battles for every human | Every battle involving a human is offered; other players wait and may watch | Long waits in large matches |
| B. Human against AI only | Battles between a human and an AI or Neutral are offered; human-against-human contacts resolve with strategic dice | Players lose the most interesting battles |
| C. A match option | The host chooses A, B or off when creating the match | One more option to explain |
| D. Simultaneous battles | Battles in different hexes run in parallel; the strategic turn waits for all of them | Most complex; resolution order across battles must stay deterministic |

**Decided (December 11, 2026): C, with B as the default when the match has an AI seat. Decided (December 12, 2026): when every seat is human, A is the default,** because B would leave such a match with almost no battles. The lobby sets the default from the seats, and the host can change it before the match starts. It does not change during a match, even if a dropped player's seat is handed to an AI.

B keeps the single-player experience unchanged, avoids the worst waits, and leaves A available for small matches between friends.

Battles are offered after resolution, one at a time. While one is fought, the other humans wait and may watch. A player who watches a battle sees only what their own seat can see (everything, with fog off), because the host sends each client only its seat's view. Watching never shows a third party what the fighters see through fog.

### Match Options and Commanders

Only the host seat changes match options and AI commander settings, as the single human does today. On a dedicated host they come from its settings file instead. Every client can see the options.

### Save and Load

The host saves. A saved match records which seats are human. When it loads, each human seat starts vacant and is reclaimed by a client. The save format must allow a seat to be reclaimed by a different person, and say whether a human seat may be turned into an AI seat on load.

### Knocked-Out Humans

In the reference, the one human can watch every side after being knocked out, because no other human is left to be helped by it. With several humans, a knocked-out player who sees everything could pass on hidden positions.

**Decided (December 11, 2026):** two match options, side by side, apply while another human is still playing.

The first is Knocked-out players see:

- **Own view** (the default): the host keeps sending only what their own seat could know.
- **Every side:** the host sends them the full state, so the players have to trust each other.

The second is Knocked-out players can message:

- **Off** (the default): they can read their messages but not send any.
- **On:** they can still send Public and direct messages. The messages are delivered when the turn resolves, because a knocked-out seat no longer commits a turn.

Neither option opens other people's direct messages. Those stay private, as in Messages above.

Once no other human is playing, a knocked-out human observes every side and can't send messages, as in the reference.

### The End of a Match

Unchanged: the reference's win rules, knockout and standings apply to every seat. Each human sees the results screen.

Once the match ends, the recording opens with fog lifted to everyone. Public messages and every message to or from an AI commander are revealed. Direct messages between humans stay private forever.

---

## Cost and Trust

- **The host pays for every model.** All AI consultations run on the host with each AI seat's key. Say this plainly when a match is created.
- **Keys stay on the host.** Keys are only ever entered on the host's machine: in the host player's own game, or in a dedicated host's environment. No key is sent over a socket, in either direction.
- **Clients are not trusted.** The host validates every request against the requesting seat, as the reference validates IPC payloads.

---

## Open Decisions

| Decision | Decide by | Decision or working assumption |
|---|---|---|
| Tactical battles with several humans | Decided December 11, 2026 | Match option. The default is human-against-AI only, or every battle when all seats are human (added December 12, 2026). A watcher sees only what their own seat can see |
| What each human sees in charts, the relationship graph and replay | Decided December 11, 2026 | Only what their seat could know, until the match ends; then everything |
| Messages between seats | Decided December 11, 2026 | Public messages to every human at once, plus direct messages to any one human or AI |
| A disconnected human's seat | Decided December 11, 2026 | Standing orders with no pause by default. A match option pauses and asks the host: wait, standing orders, or hand the seat to an AI commander until the player rejoins |
| Turn timer | Decided December 11, 2026 | Optional, off by default. Unready human seats commit what they have; it never cuts off an AI consultation. Live battles get a beat timer whenever it's on |
| What a knocked-out human sees | Decided December 11, 2026 | A match option while another human is still playing: own view by default, or every side |
| Whether a knocked-out human can send messages | Decided December 11, 2026 | A second match option beside it, off by default |
| Messages after the match | Decided December 11, 2026 | The recording opens fog-lifted to everyone; direct messages between humans stay private forever |
| What happens when every human seat is vacant | Decided December 12, 2026 | The Pause on disconnect match option: any match pauses by default, or only all-human ones. Not built yet. The stub host still plays the remaining turns without them |
| Who may connect and claim a seat | Decided December 12, 2026 | An optional password and a rejoin token for each player, with no encryption in the first release |
| Who controls a match on a dedicated host | Decided December 12, 2026 | A settings file for setup, and the first connected human seat for in-match choices |
| Reclaiming or converting seats on load | Start of G3.8 | Any client may reclaim a vacant human seat; the host seat may convert it to AI |
