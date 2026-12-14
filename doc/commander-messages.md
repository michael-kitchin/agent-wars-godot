# Commander Messages

What one side can say to another, what a commander keeps to itself, when those words are delivered, and what the match file keeps of them.

This is the port's counterpart of the reference's `doc/commander-messages.md` at tag `v3.10.3`. The engine is the authority, and the symbols named below are the ones to check when this page and the code disagree. Nothing in these rules makes a message binding. A message is a claim. It does not change orders, alliances or the match.

Battles are not ported (G3.7). Everything below is the world map only: a battle talk, a battle truce and the battle exit rule have no counterpart yet, and the reference copy describes them.

## What Changes With Several Humans

The reference has one human, and its messages name "the player". The port has any number of seats, human or AI, and every rule below names a seat.

- A human may write to every other active seat, and to Public when another human is in the match. The table is `MessageAudience` in `AgentWars.Core/Diplomacy`.
- An AI commander may write to every other seat. With AI messages off it may write only to the active humans.
- Direct messages between humans are private. They stay so after the match, unless the reveal option is on.
- Public is a channel that every seat reads. It exists only while two or more humans are in the match, and only a human writes to it.
- The reference's wording for one human is kept for exactly one active human. With two or more, the prompts say "the only sides" instead of "the only side", and the talk prompt names no single partner.

## What a Message Is

A message is one short text from one seat to one other seat, or to Public. `SideMessageText.Clean` collapses whitespace, strips control characters and the invisible direction and zero-width characters, trims, and cuts the result to `HumanDrafts.MaxChars` (280) code points with no ellipsis. An empty result is not stored.

`MatchDiplomacy` holds the lines. A `SideMessage` is a sent line with its number, sender, recipient (null for Public), text, turn and seen mark. A `MessageDraft` is text a human has staged and not yet sent. `HumanDrafts` stages, cancels and sends drafts, and keeps at most one draft for a sender and a recipient. Staging another replaces the first.

A commander reads only the lines it sent or received. Fog does not widen that. `MessageVisibility` in `AgentWars.Core/Views` is the table for everyone else:

| Reader | Reads |
|---|---|
| A player | Public and the lines it sent or received |
| A watcher | Also every line that involves an AI seat |
| Anyone, after the match | Every line, and every direct message between humans when the reveal option is on |

A watcher is an observer, and a knocked-out human who is still watching. The order of lines in a turn follows the sender's seat, then the order of writing.

## What a Stance Is

A stance is a commander's private view of one other side. The values are `Stance`: `Hostile`, `Wary`, `Neutral`, `Cordial` and `Friendly`. A reason of up to 160 characters goes with it, and an empty reason is kept. No other commander is told a stance. A stance does not create an alliance.

`StanceRules.Upsert` writes a row only when the stance, the reason, the trust or the threat changed. Trust and threat are whole numbers from 0 to `RelationshipScores.Max` (4). A score that is missing or out of range is stored as null and does not drop the stance. The prompts show `not reported` for a null score.

## The Talk Round

A model-led seat that is about to be asked for orders may first be asked to talk. `TalkPromptReader.Read` collects what the prompt needs, `TalkSystemText.Build` and `TalkPromptText.Situation` write the two texts, and `TalkReplyParser` reads the reply into a `ParsedTalkReply`. The call has no tools and no repair, and it does not retry. An unparseable reply leaves the commander silent.

`TalkRounds` in `AgentWars.Host/Sessions` runs the round. Every talk of a wave starts together, and the orders calls start only after every talk has finished, failed or timed out. `TalkRequest.CallLimit` (60 seconds) bounds one call, and `TalkRound.Limit` (75 seconds) bounds the wave. A seat not done when the round closes is silent with `TimedOut`. A silence is `Abstained`, `Failed`, `TimedOut`, `Unparsed`, `Cancelled` or `NoRecipients`, and none of them writes a line.

`TalkResults.Store` stores one seat at a time, in seat order. A fault while one seat's result is stored drops only that seat's talk. A message to a recipient that is out is dropped, and so is a message to a seat that the mode does not allow.

A commander talks only when the consult policy is about to ask it for orders. A message that the prompt would show unread (`MessageRules.UnreadCount`) causes an orders consult, and a successful consult marks the lines it showed as seen (`MessageRules.MarkSeen`). A failed, timed-out or replaced consult leaves them unread.

Both prompts show the lines `MessageVisibility` allows, as threads of the newest `TalkSides.ThreadPromptLines` (8) lines each. A line marked `(new)` is unread. Both also show the commander's combat record with each other active side, counted from the loss lines of the turn notes. It is a count the game made, not a message. [ai-commander-prompts/talk-prompt.md](ai-commander-prompts/talk-prompt.md) describes the talk prompt.

## Delivery

A human's draft is delivered when the turn resolves, not when the sender presses Ready. `HostedMatch` sends the drafts of every Ready seat at the very start of the resolution, in seat order and then in the order of writing. The drafts of a seat that is not Ready, also one that dropped, wait for the next turn. A knocked-out human who may still write has its drafts sent at every resolution, Ready or not. After the match no one may write.

The host sends each client the lines it may read in a `messages` update, apart from its view (see [architecture-v1.md](architecture-v1.md), Messages). A line a client has had is not sent again.

## Who May Write

`MessageAudience.MayWrite` and `MessageAudience.Reaches` decide. In short:

- A seat that is out may write only when **Knocked-out players may message** is on and another active human is in the match, and only to humans.
- An active human reaches every active side, and also the knocked-out humans when that option is on.
- Nobody writes once the match has ended.
- With AI messages off, an AI commander may write only to humans (`SideMessageMode.HumanOnly`). With no human active and AI messages off, nobody exchanges messages (`SideMessageMode.Off`), no talk round opens, and the orders prompt has a Side Records section in place of Messages.

## Propaganda

Every orders reply carries a required `propaganda` field: one short broadcast to the commander's own people. It does not depend on the message options. It is stored with the strategy note, and every AI commander reads the last three broadcasts of each other AI seat in the Broadcasts section, and its own last three under `Yours`. Fog does not hide a broadcast.

## Agreements

An agreement is one AI commander's private record of what it believes it has agreed with one other side. The two sides' records may differ, and no commander sees another's. The game never enforces one: no order is blocked or changed because of it. An agreement can be made with a human seat too, but the human keeps no record of it, and a human's view shows only the state of the agreements that AI commanders recorded with it (`SeatDiplomacy`).

- **Kinds.** `AgreementKind`: `NonAggression`, `CeasefireInPlace`, `NoEntryZone` (names hex codes, and the store keeps their H3 indexes), `JointAction` (names a third side) and `InformationSharing`.
- **Statuses.** `AgreementStatus`: `Proposed`, `Active`, `Ended`, `BrokenByThem` and `BrokenByMe`. A new agreement may start only as `Proposed` or `Active`. The intents are `Keep`, `Opportunistic` and `PlanToBreak`.
- **Standing.** `AgreementStanding` is worked out on read and never stored. A proposed or active agreement is `Lapsed` when the other side is out, `Expired` when its end turn has passed, and otherwise its stored status. Only an open agreement counts toward a limit, can be changed and gets evidence, and only an active one accepts a decision.
- **Limits.** `AgreementLimits` holds 10 turns from the turn it is recorded, 5 open agreements with any one side, 160 characters of terms, 6 hexes in a zone and 15 decisions in a reply. A closed agreement stays in the ledger for 2 turns after it closes.
- **Replies.** A talk reply creates and changes agreements through its `agreements` list, and an orders reply may carry `agreementDecisions`. Entries that break a rule are dropped and counted, and each gets a reason that the next prompt can show. With agreements off, every decision is dropped.
- **Evidence.** Each open agreement is shown with the game's count of losses both ways since it began (`AgreementEvidence`), or `No turn has resolved since this agreement began.`
- **Pact partners.** The briefing tells a commander when its units share a hex with an active pact partner. The engine's own campaigns, operations and lifts avoid active pact partners (`CampaignPactPartners`).

### Limits per Kind

Each of the five kinds has an allowance, `AgreementAllowance`: `Off`, `Exclusive`, `Limited` (labeled Default) and `Unlimited`. With `n` the other sides in the match, `AgreementCapRules.PartnerCap` turns it into the most other sides one commander may hold that kind with:

| Choice | Sides allowed |
|---|---|
| Off | 0 |
| Exclusive | 1 when `n` is 2 or more, otherwise 0 |
| Default (Limited) | `n - 1` when `n` is 2 or more, otherwise 0 |
| Unlimited | `n` |

A joint action needs a third side, so it allows 0 whenever `n` is below 2. Under Exclusive and Default a commander also keeps at most one open agreement of a kind with each side, and a newer one replaces the older. A reply that names more new sides than fit records the pick that records the most, and chooses at random, through the host's random numbers, only among equal picks. `AgreementEnforcement.Enforce` goes through each AI commander right after the allowances change, after each knockout, and when a match is opened. It ends joint actions whose third side has left, and the newest agreements beyond a cap stay. The game ends an agreement with the reasons of `AgreementGameClose`: a newer one replaced it, or the match no longer allows it.

## The Options

A match has eight options, in `DiplomacySettings`. The first six can change during a match, by the host seat only (`changeOptions`, see [multiplayer-v1.md](multiplayer-v1.md)). The last two are fixed when the match starts.

| Option | Meaning |
|---|---|
| `AiMessages` | Messages between two AI commanders, and agreements. It never decides messages with a human |
| `Agreements` | Five allowances, one for each kind |
| `KnockedOutMayMessage` | A knocked-out human may keep writing to the humans |
| `RevealDirectMessages` | The direct messages between humans are readable by everyone after the match |

`DiplomacyOptionChange.Apply` applies a change, and closes the agreements that the new allowances no longer allow. The environment variable `AGENT_WARS_DISABLE_TALK` turns the talk round off whatever the options say. The console sets the options with `--ai-messages`, `--agreements`, `--knocked-out-messages` and `--reveal-direct`.

Turning AI messages off keeps every stored message, stance and agreement untouched, and they come back when it is turned on again. Turning it back on marks every unread message between two AI seats as seen, so the first turn back is not consulted for them.

## The Match File

`AgentWars.Core/Storage` writes the diplomacy into the match file:

- `side_messages` holds the sent lines with their seen marks and the drafts that are not yet delivered.
- `side_stances` and `side_agreements` hold the stances and the agreements, with the reason and the intent.
- `commander_propaganda` holds the broadcasts.
- `game_config` holds the eight options and the notes of the agreements that a limit left out of a commander's latest reply.

The file holds no unfinished turn, so a later load starts that turn again, with its talks. It holds neither the host seat nor what each client has already received. The host cannot load a file yet (G3.8). `DiplomacyLog` writes the options at the start and the counts after each turn to the log, and never a message text.

## Differences From the Reference

- **Seats, not "the player".** See What Changes With Several Humans.
- **Delivery at the start of the resolution.** The reference sends a player's messages right after the resolution, so a message to a side that falls in the same turn is dropped there. The port delivers them first.
- **A talk round stores one seat at a time.** The reference stores a round in one transaction.
- **Public and the two options.** A Public channel, **Knocked-out players may message** and the reveal option are new, and exist for several humans.
- **No battles.** The battle talk, the battle truce text and the battle exit rule wait for G3.7.
- **No event table.** The reference records a `message_sent`, `stance_declared`, `agreement_recorded` and `agreement_decision` event. The port has no event table, and the match file holds the rows.
