# Commander Messages

What one side can say to another, what a commander keeps to itself, when those words are delivered, and what the match file keeps of them.

This is the port's counterpart of the reference's `doc/commander-messages.md` at tag `v3.10.3`. The engine is the authority, and the symbols named below are the ones to check when this page and the code disagree. Nothing in these rules makes a message binding. A message is a claim. It does not change orders, alliances or the match.

Everything below is the world map unless it says battle. The battle forms are ported as the reference has them, and the code is the authority:

- **Who may be written to.** In a battle a commander may write only to the other party, and only when that party is a seat that may be written to in the match's message mode (`BattleTalk.OpponentSeat`). Against the neutral garrison and a side that has left the match the talk is silent with no recipient. Against a human party the AI commander writes to the human, as it does on the world map, and the human's messages reach it through the battle's orders prompt. This is a corrected rule, at the owner's request (December 24, 2026): the reference gives the human party no seat id in the battle, so its AI commander talks to nobody there ([parity-gate.md](parity-gate.md), Corrected Rules). A battle against a human offers no truce, because only two commanders can agree to end a battle (`BattleTruceReader`).
- **What the talk prompt shows.** The heading names the beat, the opponent and the one side that may be written to. There is no Standings section, no Your agreements section and no limits text. A battle between two commanders shows a truce section instead (`BattleTalk.TruceText`): the commander's own agreements with the opponent, shown for reference, and the game's count of the attack shots of the last beat. With no agreement kind offered the section is headed Last beat and holds only the count.
- **What the orders prompt shows.** The Messages section of a battle gives the same truce section in place of the agreement and contact lines, and a listed opponent carries its attack shots of the last beat in the Holding automatic fire text. The Broadcasts section lists the commander's own and the opponent's broadcasts only.
- **The host runs a battle's talk** at each beat: the model-led parties whose messages are on talk in one round, stored with the battle and the beat (`BattleTalkSettled`), before any of them is asked for orders. A human party does not talk through the host, and a model-led party against a human writes to the human (see Who may be written to).
- **Battle broadcasts and strategies** are kept in the commander's memory (`CommanderMemory.BattleBeats`), dated with the turn and the beat, and in the match file. The start of a battle clears every commander's strategies of earlier battles and keeps the broadcasts, as in the reference (`BattleSession.Start`). The host sends each beat's broadcast and strategy to the human clients as it sends a turn's, marked with the battle and the beat (`CommanderWords.Battle` and `Beat`), so the message window opens with them during the battle, as the reference's commander pool shows a settled battle consultation.
- **A talk inside a battle** stores no agreement and leaves the note about the limits of agreements as the last talk of a turn wrote it, as in the reference (`TalkResults`).

## What Changes With Several Humans

The reference has one human, and its messages name "the player". The port has any number of seats, human or AI, and every rule below names a seat.

- A human may write to every other active seat, and to Public when another human is in the match. The table is `MessageAudience` in `AgentWars.Core/Diplomacy`.
- An AI commander may write to every other active seat. With AI messages off it may write only to the active humans.
- Only an AI seat that a model leads talks or makes agreements. A scripted commander does neither. A match with only humans has messages and calls no model.
- Direct messages between humans are private. They stay so after the match, unless the reveal option is on. The privacy belongs to the seat: the next person in a seat reads its whole history, and after a load that hands both seats to the AI every player can read the messages between them. The user decided on December 20, 2026 that both stay so ([multiplayer-v1.md](multiplayer-v1.md), Open Decisions).
- Public is a channel that every human reads and only humans write to. A human can use it only while another human can read it. No AI commander sees it, and no prompt mentions it.
- The reference's wording for one human is kept for exactly one active human. With two or more, the orders prompt and the talk prompt name each of them and say "the only sides" instead of "the only side".

## What a Message Is

A message is one short text from one seat to one other seat, or to Public. `SideMessageText.Clean` collapses whitespace, strips control characters and the invisible direction and zero-width characters, trims, and cuts the result to `HumanDrafts.MaxChars` (280) code points with no ellipsis. An empty result is not stored.

`MatchDiplomacy` holds the lines. A `SideMessage` is a sent line with its number, sender, recipient (null for Public), text, turn and seen mark. A `MessageDraft` is text a human has staged and not yet sent. `HumanDrafts` stages, cancels and sends drafts, and keeps at most one draft for a sender and a recipient. Staging another replaces the first.

A commander reads only the lines it sent or received. Fog does not widen that. `MessageVisibility` in `AgentWars.Core/Views` is the table for every client:

| Reader | Reads |
|---|---|
| A player | Public, the lines it sent or received, and every line between two AI seats |
| A watcher | Also every line that involves an AI seat |
| Anyone, after the match | The same as a watcher, and every direct message between humans when the reveal option is on |

**A seat that the stand-in plays** has kind AI so that consultations and orders work, and `MatchSeat.IsStandIn` says that it belongs to a person (`SeatHandover.ToStandIn`).

- **Other people's reading rights.** The seat counts as human. So a line between two handed-over seats, or between one of them and an AI seat, is not a line between two AI seats and stays hidden from other players.
- **Its own player** reads every line the seat sent or received, the stand-in's included. A stored line carries `FromStandIn` and `ToStandIn`, set from who plays each seat when the line is stored (`StandInMessages.Stamp`).
- **The stand-in's own history,** which `CommanderDiplomacy` and the prompt threads read, holds only lines that carry its own mark and never a line from a person. So it never holds Public, the player's earlier lines or a direct message from another human. Those wait for the player.
- **The player's unsent drafts** stay in the match while the stand-in plays. They are not delivered (`HumanDrafts.Send` refuses a seat of kind AI) and not deleted (`HumanDrafts.Prune` leaves them).
- **The mode of the messages** (`DiplomacyGates.MayExchange`) and the rules about who makes the orders ask the kind, so the AI-to-AI messages option applies to the stand-in as to any commander.

A watcher is a client that observes once no human is playing. A knocked-out human reads as a player until then, also one who observes while others play because the match option Knocked-out players see is Every side. A watcher never reads a direct message between two other humans. A player never reads a line between another human and an AI seat while the match runs, whether that human is in or out. A commander still reads only its own lines: what an AI reads goes through `CommanderDiplomacy` and the prompts, never through this table.

Lines are listed in the order they were delivered: within a delivery by the sender's seat, and then by the order of writing.

## What a Stance Is

A stance is a commander's private view of one other side. The values are `Stance`: `Hostile`, `Wary`, `Neutral`, `Cordial` and `Friendly`. A reason of up to 160 characters goes with it, and an empty reason is kept. No other commander is told a stance, but every human client is: it gets the stance, the trust and the threat of each AI side toward each other side, turn by turn, and never the written reason. A stance does not create an alliance.

`StanceRules.Upsert` writes a row only when the stance, the reason, the trust or the threat changed. Trust and threat are whole numbers from 0 to `RelationshipScores.Max` (4). A score that is missing or out of range is stored as null and does not drop the stance. The prompts show `not reported` for a null score.

## The Talk Round

A model-led seat that is about to be asked for orders may first be asked to talk. `TalkPromptReader.Read` collects what the prompt needs, `TalkSystemText.Build` and `TalkPromptText.Situation` write the two texts, and `TalkReplyParser` reads the reply into a `ParsedTalkReply`. The call has no tools and no repair, and it does not retry. An unparseable reply leaves the commander silent.

`TalkRounds` in `AgentWars.Host/Sessions` runs the round. Every talk of a wave starts together, and the orders calls start only after every talk has finished, failed or timed out. `TalkRequest.CallLimit` (60 seconds) bounds one call, and `TalkRound.Limit` (75 seconds) bounds the wave. A seat not done when the round closes is silent with `TimedOut`. A silence is `Abstained`, `Failed`, `TimedOut`, `Unparsed`, `Cancelled` or `NoRecipients`, and none of them writes a line. A seat that was silent is still asked for its orders. When the host stops, the round ends at once and stores nothing.

`TalkResults.Store` stores one seat at a time, in seat order. A fault while one seat's result is stored drops only that seat's talk. A message to a recipient that is out is dropped, and so is a message to a seat that the mode does not allow.

A seat can be stopped during the round. Cancelling one commander, Stop, a change of its model, and taking its model or key away all end that seat's talk at once, even when the call ignores its token: the talk counts as silent, so it writes no message, stance or agreement, and the round closes when the other seats have finished. A talk that had finished before the stop stays in the round's results, which are stored once, when the round closes. Cancelling a seat takes it out of the round, so its standing orders play; Stop takes every seat out; a change of model keeps the seat in the round and the new model writes its orders when the round closes, without a second talk; taking the model away hands the seat to the built-in commander. A seat that Start brings back after the round has closed plans its orders without a new talk, and a built-in seat that is given a model talks from the next turn. A talk is a paid call, so its cost goes to the seat's status like an orders call, and a talk that failed, ran out of time, could not be read or was stopped writes a fixed line in the activity log ([hybrid-ai.md](hybrid-ai.md), Status, Cost and Activity).

A commander talks only when the consult policy is about to ask it for orders. A message that the prompt would show unread (`ConsultOpening.UnreadPromptMessages`) causes an orders consult for a commander whose `ConsultSettings.Messages` is on, and a consult that finishes or runs out of its rounds marks the lines it showed as seen (`MessageRules.MarkSeen`). A failed, canceled or timed-out consult leaves them unread.

Both prompts show the commander's own lines with each side it may exchange messages with, as threads of the newest `TalkSides.ThreadPromptLines` (8) lines each (`TalkSides.Threads`). A line marked `(new)` is unread. Both also show the commander's combat record with each other active side, counted from the loss lines of the turn notes. It is a count the game made, not a message. [ai-commander-prompts/talk-prompt.md](ai-commander-prompts/talk-prompt.md) describes the talk prompt.

## Delivery

A human's draft is delivered when the turn resolves, not when the sender presses Ready. Until then the sender can change or cancel it. While the sender is Ready the host refuses both, so the sender takes Ready back first, as for an order. The one exception is a party of an open battle, whose drafts go out with the next beat ([ux/chat-panel.md](ux/chat-panel.md)).

`HostedMatch` sends the drafts of every seat that committed its orders at the very start of the resolution, in seat order and then in the order of writing:

- **A seat that is not Ready** keeps its drafts for the next turn, for example one whose player dropped before pressing Ready.
- **A player who was Ready and then dropped** has the drafts delivered with the orders.
- **A knocked-out human who may still write** has the drafts sent at every resolution, Ready or not, because that seat commits no turn.
- **A draft that can no longer be sent,** such as one to a side that just fell, is deleted when the turn has resolved (`HumanDrafts.Prune`).

The host sends each client the lines it may read in a `messages` update, apart from its view (see [architecture-v1.md](architecture-v1.md), Messages). A line that a client has had is not sent again, unless what the client may read changes, for example when the match ends. It then gets its whole history anew.

## Who May Write

`MessageAudience.MayWrite` and `MessageAudience.Reaches` decide. In short:

- A seat that is out may write only when **Knocked-out players can message** is on and another active human is in the match, and only to humans.
- An active human reaches every active side, and also the knocked-out humans when that option is on.
- Nobody writes once the match has ended.
- A client that observes writes nothing, except a knocked-out player who observes while others play and may write under the first rule.
- With AI messages off, an AI commander may write only to humans (`SideMessageMode.HumanOnly`). With no human active and AI messages off, nobody exchanges messages (`SideMessageMode.Off`), no talk round opens, and the orders prompt has a Side Records section in place of Messages.

A refused message changes nothing, and the sender gets one of these texts (`HumanDrafts`):

| Case | Text |
|---|---|
| The seat may not write | `Only a player in the match can send messages.` |
| The recipient cannot be written to, or nobody else can read Public | `That side is no longer in the match.` |
| The cleaned text is empty | `Type a message first.` |

## Propaganda

Every orders reply carries a required `propaganda` field: one short broadcast to the commander's own people. It does not depend on the message options. It is stored with the strategy note, and every AI commander reads the last three broadcasts of each other AI seat in the Broadcasts section, and its own last three under `Yours`. A broadcast that a commander made at a battle beat counts among them, also in the prompts of a turn. They stand in the order they were written: by turn, the turn's own broadcast first and then its battle beats. Fog does not hide a broadcast.

Some models fill the required field with a dummy word, such as "placeholder", "..." or a single letter. `BroadcastFiller` recognizes such a text when it is the whole broadcast, and the game then treats the reply as having none: nothing is shown, stored or quoted to any commander. Match files from before this rule may hold such rows, and a load or a playback leaves them out. The reference keeps them.

## Agreements

An agreement is one AI commander's private record of what it believes it has agreed with one other side. The two sides' records may differ, and no commander sees another's. The game never enforces one: no order of a commander or a human is blocked or changed because of it. An agreement can be made with a human seat too, but the human keeps no record of it.

- **Kinds.** `AgreementKind`: `NonAggression`, `CeasefireInPlace`, `NoEntryZone` (names hex codes, and the store keeps their H3 indexes), `JointAction` (names a third side) and `InformationSharing`.
- **Statuses.** `AgreementStatus`: `Proposed`, `Active`, `Ended`, `BrokenByThem` and `BrokenByMe`. A new agreement may start only as `Proposed` or `Active`. The intents are `Keep`, `Opportunistic` and `PlanToBreak`.
- **Standing.** `AgreementStanding` is worked out on read and never stored. A proposed or active agreement is `Lapsed` when the other side is out, `Expired` when its end turn has passed, and otherwise its stored status. An agreement is open while it is proposed or active. Only an open agreement counts toward a limit, can be changed and gets evidence, and only an active one accepts a decision.
- **Limits.** `AgreementLimits` holds at most 10 turns, the turn it is recorded included, 5 open agreements with any one side, 160 characters of terms, 6 hexes in a zone and 15 decisions in a reply. A closed agreement stays in the ledger for 2 turns after it closes.
- **Replies.** A talk reply creates and changes agreements through its `agreements` list, and an orders reply carries `agreementDecisions`, which the answer schema requires while agreements are in play, as `[]` when the side records no decision. An entry that breaks a rule is dropped and the rest of the reply counts. The next talk prompt lists the new agreements that were left out because of a limit per kind. A decision records keep or break and does not change the agreement. It is dropped when the agreement is no longer active, or agreements are off, at the moment it is applied.
- **Evidence.** Each open agreement is shown with the game's count of losses both ways since it began (`AgreementEvidence`), or `No turn has resolved since this agreement began.`
- **Pact partners.** The briefing tells a commander when its units share a hex with an active pact partner. The engine's own campaigns, operations and lifts avoid active pact partners (`CampaignPactPartners`).

### What a Human Sees

A human's view lists the agreements that AI commanders recorded with that human's own side (`SeatDiplomacy`). Each entry holds the commander, the kind, the first and last turn, and the state: proposed, active, ended, broken, expired or lapsed.

- **Broken** does not say who broke it, because that is the commander's own judgment.
- **Closed agreements** stay in the list for 2 turns.
- **The list is empty** while AI messages are off, and for a human who is out.
- **Never in a view:** the terms, the zone, the third side, the intent, the reasons, the decisions, the commander's stances, and any agreement between two AI commanders. The view of an observer lists none. They go to every human client in a message of their own instead, described next.

### The Message Window

A human's client shows what the commanders say in a window ([ux/notifications-and-feedback.md](ux/notifications-and-feedback.md)). `CommanderSpeech` in `AgentWars.Presentation/Messages` puts the broadcast and the strategy note (from `CommanderWordsUpdate`) and the lines (from `MessagesUpdate`) back together for each commander and turn, and for each beat of a battle, and `MessageWindowModel` decides when the window opens and what its tabs say. The client filters nothing: it shows what the host sent, which is every broadcast and strategy note, the lines to the player's own side and the lines between two AI sides. A restart of either feed replaces what the store holds and opens nothing. A player writes from the chat panel ([ux/chat-panel.md](ux/chat-panel.md)).

### The Reports Tab

The same store files one Message entry for each commander and turn in the Reports tab ([ux/reports-tab.md](ux/reports-tab.md)), through `ReportLog.FileSpeech`. An update of the same commander and turn replaces the entry. A restart of a feed files what the log lacks and changes nothing else.

### What Every Human Gets Apart From the View

Every human client, whether its player is in the match, out of it or only watching, gets `RelationsUpdate` messages (`RelationsFeed`, with `WordsFeed`, flushed by `MessageFeed`). They hold:

- each agreement of every AI commander, with its kind, counterpart, third side, turns, terms, zone, intent and reason in each turn in which it changed, the decisions to keep or break it with their reasons, and the units its keeper destroyed by fire, air strike or missile while it was active
- each AI side's stance, trust and threat toward each other side at the end of each turn
- each AI side's posture, whether it declared one and whether its lead activity ran

What a stand-in commander made is left out until the match ends, except that its seat's own player gets the agreements after returning (`StandInPrivacy`). A client with no seat that does not observe gets nothing.

No AI side is given another side's records: the secrecy tests look for marker texts of an agreement's terms, reason and decision, a stance and a posture in every prompt, briefing, talk prompt, tool result and view of a third side.

The host sends the whole history to a client on its first flush after a connection, then only what is new or changed, after each settled commander and each turn. A part holds at most 200 records of all kinds, which is about 110 KB of plain text and 430 KB at the worst, with every character written as six bytes, against the limit of 1 MB for a socket line (`MessageSizeTests`). A usual turn of six sides, with 30 stances, 6 postures and 6 agreements that changed, is about 6 KB. A record replaces an earlier one with the same key (seat, toward and turn for a stance, the id for an agreement, the id and the turn for its versions, decisions and attacks, and the seat and turn for a posture), so updates of different records may arrive in any order. `RelationsRecord` in `AgentWars.Presentation/Relations` is the client's immutable store, with the answers that Electron's `AgreementHistory` and `RelationshipReport` hold. The charts dialog draws them ([ux/charts-dialog.md](ux/charts-dialog.md)).

### Broadcasts and Strategy Notes

Every human client gets what every AI commander broadcast and wrote in its strategy note, including a human who is out and the observer of an all-AI match, in `CommanderWordsUpdate` messages. `WordsFeed` sends the whole history to a client on its first flush after a connection, then only the lines that are new or whose text changed (a second consultation in a turn replaces that turn's text). A battle's beat has a line of its own, marked with the battle and the beat, and keeps the words it had when a later battle clears the commander's strategies from its memory, so that those beats are not sent again. A part holds at most 100 lines and 250,000 characters. Only the strategy text of a turn note is sent: the commander's message text and loss summaries stay in the host. These lines are never part of a `MatchView`, and no AI side reads another side's strategy note. A client with no seat that does not observe gets nothing. The Godot client shows them in its message window ([ux/notifications-and-feedback.md](ux/notifications-and-feedback.md), Commander Message Window) and in the Message entries of the Reports tab ([ux/reports-tab.md](ux/reports-tab.md)).

### Limits per Kind

Each of the five kinds has an allowance, `AgreementAllowance`: `Off`, `Exclusive`, `Limited` (labeled Default) and `Unlimited`. With `n` the other sides in the match, `AgreementCapRules.PartnerCap` turns it into the most other sides one commander may hold that kind with:

| Choice | Sides allowed |
|---|---|
| Off | 0 |
| Exclusive | 1 when `n` is 2 or more, otherwise 0 |
| Default (Limited) | `n - 1` when `n` is 2 or more, otherwise 0 |
| Unlimited | `n` |

A joint action needs a third side, so it allows 0 whenever `n` is below 2.

Under Exclusive and Default a commander also keeps at most one open agreement of a kind with each side, and a newer one replaces the older. A reply that names more new sides than fit records the pick that records the most, and chooses at random, through the host's random numbers, only among equal picks.

`AgreementEnforcement.Enforce` goes through each seat that is still in the match right after the options change and after each knockout. It ends joint actions whose third side has left. When a cap is exceeded, it keeps the agreements that began last and ends the older ones. The game ends an agreement with the reasons of `AgreementGameClose`: a newer one replaced it, or the match no longer allows it.

## The Options

A match has eight options, in `DiplomacySettings`: AI messages, one allowance for each of the five kinds of agreement, and two for matches with several humans.

| Option | Console | Default | Meaning |
|---|---|---|---|
| `AiMessages` | `--ai-messages` | On | Messages between two AI commanders, and agreements. It never decides messages with a human |
| `Agreements` | `--agreements` | `limited` for all five | Five allowances, one for each kind |
| `KnockedOutMayMessage` | `--knocked-out-messages` | Off | A knocked-out human may keep writing to the humans |
| `RevealDirectMessages` | `--reveal-direct` | Off | The direct messages between humans are readable by everyone after the match |

AI messages and the five allowances can change during a match, by the host seat only (`changeOptions`, see [multiplayer-v1.md](multiplayer-v1.md), Match Options and Commanders). The other two are fixed when the match starts. The new-game screen's Game Options sets AI messages and the five allowances before a match, the Match tab of Settings changes them during one, and the tab shows the other two read-only ([ux/settings.md](ux/settings.md)). The host player sets all eight in the multiplayer lobby ([ux/network-lobby.md](ux/network-lobby.md)). `DiplomacyOptionChange.Apply` applies a change, and closes the agreements that the new allowances no longer allow.

No option turns every message off. `ConsultSettings.Messages` does that for one commander, and only tests set it. It stands for the reference's environment flag, which the port does not read.

Turning AI messages off keeps every stored message, stance and agreement untouched, and they come back when it is turned on again. Turning it back on marks every unread message between two AI seats as seen, so the first turn back is not consulted for them.

## The Match File

`AgentWars.Core/Storage` writes the diplomacy into the match file:

- `side_messages` holds the sent lines with their seen marks, the battle and the beat of a line said in a battle, and the drafts that are not yet delivered.
- `side_stances` and `side_agreements` hold the stances and the agreements, with the reason and the intent.
- `relations_history` holds what each turn held of them for the charts: each AI side's stance toward each other side at the end of each turn (without the reason), each agreement's fixed facts, its state in each turn in which it changed, the keeper's decisions, the units the keeper destroyed by fire, air strike or missile while it was active (an attack, which Electron marks as a breach), and each AI side's posture with whether its lead activity ran. The host sends it to the clients as `RelationsUpdate` messages, as described above, and it is never put in a prompt. The opening postures have turn 0. The recorder leaves this table out of its frames, because the file keeps it whole ([save-files.md](save-files.md)).
- `commander_propaganda` holds the broadcasts, and the beat of one made in a battle.
- `game_config` holds the eight options, under `ai_messages`, `side_agreement_options`, `knocked_out_messages` and `reveal_direct_messages`. It also holds the notes of the agreements that a limit left out of a commander's latest talk, under `side_agreement_limit_note_` and the seat.

The host writes the file at the start and after each resolved turn, and a draft or a changed option reaches it at once. The file holds no unfinished plan of the AI sides, so a later load starts that turn again, with its talks. Only in a turn that opened with a battle does the file keep finished plans, and a load that uses them holds no second round of talks. It holds neither the host seat nor what each client has already received ([save-files.md](save-files.md)). `DiplomacyLog` writes the options at the start and the counts after each turn to the log, and never a message text.

## Differences From the Reference

- **Seats, not "the player".** See What Changes With Several Humans.
- **What a human reads.** The reference's chat history lists every message between every side. Here every player reads Public, its own lines and every line between two AI seats, also while it plays, as the reference's one human does. A line between another human and an AI seat stays hidden until the match ends or the reader observes, because it would tell one human what another arranges.
- **What a human sees of agreements.** The reference shows its one human every commander's agreements in the charts, with their terms. Here every human client gets all of them, with terms, intent, reasons and decisions, and every stance (without its written reason) and posture, as the one human does, in a message of its own. The view still holds only the state of the agreements with its own side. No AI side is given another side's records. Decided December 14, 2026.
- **Delivery at the start of the resolution.** The reference sends a player's messages right after the resolution, so a message to a side that falls in the same turn is dropped there. The port delivers them first, so such a message arrives. Decided December 14, 2026: a message goes out when the turn resolves, and its sender can change it until then. A message written in a battle goes out with the next beat instead. Nothing in the resolution reads messages, so nothing else differs.
- **Public.** The channel is new. The reference has no second human to share it with.
- **Knocked-out players can message.** In the reference a player who is out cannot write. With several humans the others play on, so a match can let them keep talking. They cannot write to an AI commander, because a commander is never offered a side that is out as a recipient.
- **The reveal of direct messages.** The option is new, and off by default, so that what two humans wrote to each other stays private unless the match said otherwise from the start.
- **Who changes the options.** The reference's one human does. Here it is the host seat alone, because the options hold for everyone in the match.
- **A talk round stores one seat at a time.** The reference stores a round in one transaction, so one failed write costs every seat its talk. Here it costs only that seat.
- **Only a human party's drafts go out at a beat.** The reference has one human, whose staged messages go out at each beat. With several humans the port sends the drafts of a human who is a party of the battle with the next beat, marked with the battle and the beat. A human outside the battle keeps their drafts until the turn resolves.
- **Readers see only that a line came from a battle.** The host marks such a line (`MessageLine.InBattle`) and names neither the battle nor the beat, because a client that does not see the hex is told the beat nowhere else. The chat shows the line with " (battle)" ([ux/chat-panel.md](ux/chat-panel.md)). The client files a live line under the battle that is open. A line of the history that the host sends after a load names no battle or beat there ([ux/reports-tab.md](ux/reports-tab.md)).
- **No events for messages.** The reference records a `message_sent`, `stance_declared`, `agreement_recorded` and `agreement_decision` event. The port's recorder writes none of them, because the tables above hold the same facts ([save-files.md](save-files.md), Reference Records Without a Counterpart).
