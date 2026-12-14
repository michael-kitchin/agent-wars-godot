# Hybrid AI

How a model leads an AI seat in the port. The reference copy at tag `v3.10.3` is [hybrid-ai.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/hybrid-ai.md). This copy leaves out tactical battles, which are not ported, and it speaks of seats where the reference speaks of "the player" and "the opponent".

Where the code and this file disagree, the code wins, and the file is fixed. What the model is told is catalogued in [ai-commander-prompts](ai-commander-prompts/README.md), and the tools are in [ai-tools.md](ai-tools.md).

## The Picture

A seat led by a model does not see the true board. It gets a briefing built from its own view (or the whole board when fog is off), may call a small set of tools, and then submits one JSON reply of orders. Standing orders and the engine's attack sweep carry the turns when the commander is not consulted, or when a consultation fails. Consulting happens in one of two modes: **events** (the default), where something that happened has to call for it, and **every turn**. `--consult` picks the mode, and When a Consultation Happens, below, has the rules.

Every seat is a peer. A human seat and a model-led seat plan at the same time, and the turn resolves when every human seat is Ready and every consultation has settled or timed out ([multiplayer-v1.md](multiplayer-v1.md), The Turn With Several Humans).

A seat's doctrine (balanced, aggressive, cautious or random) adds its own block to the prompt. Random draws one of the three when the match starts, from the match seed and the seat's order, and keeps it. A model-led seat gets a random doctrine unless the command line names one, and a scripted seat is balanced.

## What Runs Where

| Part | Project | What it does |
|---|---|---|
| `ConsultEvents`, `ConsultOpening` | `AgentWars.Core/Consultations` | Decides on the live state whether a seat is consulted, and makes its workspace |
| `ConsultWorkspace` | `AgentWars.Core/Consultations` | A lock-guarded copy of the match that the commander's tools change. It is frozen when the consultation ends |
| `Consultation` | `AgentWars.Core/Consultations` | The tool rounds, the final round and the repair (see [consultation-flow.md](ai-commander-prompts/consultation-flow.md)) |
| `ReplyReader`, `ReplyApplication`, `ReplyOrders` | `AgentWars.Core/Replies` | Reads a reply, applies its rows and choices and builds the orders |
| `SeatPlanning` | `AgentWars.Core/Consultations` | The part of the workspace that belongs to the seat, put back into the live state |
| `ModelCommander`, `CommanderPool` | `AgentWars.Core/Commanders` | Runs the consultation against the pool's deadline and returns a `ModelPlan` |
| `OpenRouterClient` | `AgentWars.Core/ModelCalls` | The model calls ([architecture-v1.md](architecture-v1.md), Model Calls as Built) |
| `AiConsultations`, `TalkRounds`, `HostedMatch` | `AgentWars.Host/Sessions` | Starts the round of talks and each consultation off the session's loop, and applies their results on it |
| `ModelWiring` | `AgentWars.Host/Runner` | Makes the client and the model-led seats from the command line |

## Layers

1. **Pre-computation.** Before a consultation the engine runs the assessment of enemy units and relevant hexes and adds the tables to the briefing: unit status, best options, production, memory, standing orders, air, missile forces and sealift. With standing orders on, the campaign objective is worked out and stored before the briefing is built.
2. **Tools.** The tools of the groups that are on. When a briefing is present, the assessment and estimate tools are usually left out because the briefing holds the same facts.
3. **Reply rows.** Standing-order assignments and cancellations, memory writes, callbacks, production queues, operations, the posture and the campaign target are applied from the parsed reply, not through tools. Production also has the tools `set_build_queue` and `hire_mercenaries`, which write at once.
4. **Standing orders** run when the turn is gathered. A defending unit fires on its own, and `hold_fire` suppresses automatic fire and the sweep. Fire skips the sides in the seat's spared list.
5. **The sweep.** One legal attack for each unit that can shoot and was not already ordered.

## When a Consultation Happens

`ConsultEvents.Evaluate` decides it for each led seat that is still in the match, when a turn opens.

In **every turn** mode, the seat is always consulted. In **events** mode, it is consulted when at least one of these holds:

- **A mandatory override fires.** In the order they are checked: `first_consultation`, `first_combat`, `new_contact`, `unit_destroyed`, `unordered_unit`, `standing_order_blocked`, `deadman` (5 turns with no consultation), `attack_mix_changed`, `campaign_ready` and `operation_update`.
- **A subscription of the commander fires.** `turns`, `unit_engaged`, `unit_destroyed` and `infrastructure_destroyed` can fire. `unit_arrived`, `threat_escalation` and `territory_changed` are accepted and never fire, as in the reference.
- **The seat was idle.** None of its units marched or fought in the last turn.
- **Another seat did something.** It marched, ferried, struck, dropped, launched a missile at a hex that this seat held, or destroyed a unit. The reference asks this of its one human, and the port asks it of every other seat.

**An unread message also calls for one.** When the policy would skip the seat, the host still consults it if its prompt would show a message that it has not seen (`ConsultOpening.UnreadPromptMessages`). That holds only for a commander that runs with messages (`ConsultSettings.Messages`) and may exchange them. Such a seat does not talk first. A consultation that finishes or runs out of its rounds marks the messages it showed as seen.

Some cases need a word more:

- A seat with no units left is still consulted, so it can set production on its cities. A seat that is knocked out is not.
- A seat that is not consulted still keeps what the evaluation changed in its memory.

The evaluation and the preparation run on the session's loop. The consultation itself runs off it, while the humans plan, edit and press Ready. The turn waits for it, up to the pool's deadline of 675 seconds. That is the reference's 600 seconds for a consultation and 75 for the talk round before it. At the deadline or on a failure the seat keeps what its tools changed and gives no orders.

## The Round of Talks

When a turn opens, the host decides for every led seat whether it is consulted, and then the seats that will be consulted, and whose messages setting is on, talk together before any of them is asked for orders. A talk is a separate call with no tools ([ai-commander-prompts/talk-prompt.md](ai-commander-prompts/talk-prompt.md)). The round waits for every talk to finish, fail or run out the 75 seconds, stores each seat's messages, stances and agreements one seat at a time, and sends every client a new view. Only then does each led seat get its workspace and its orders call, so its prompt shows what the others just said.

A turn that opens with no seat that may talk has no round. A seat that fails or times out in its talk is silent, and is still consulted for orders. [commander-messages.md](commander-messages.md) has the rules for who may write to whom.

In the orders reply, `agreementDecisions` records whether the seat keeps or breaks an agreement of its own. No other side is told. Nothing in the orders reply is sent to another side, except the propaganda, which every AI commander reads.

## What Comes Back

A `ModelPlan` holds the orders of the final reply and the seat's own part of the workspace.

| Outcome | Orders | Why |
|---|---|---|
| Finished | The orders of the final reply | The normal case |
| Used up its tool rounds, and the final round gave no orders or could not start in time | An empty set | The reference counts this as a success and stores an empty plan, so the seat does not even play its standing orders this turn |
| Failed, canceled, timed out, could not be opened or was not consulted | None | The turn then plays standing orders and the sweep |

The host puts the seat's own part into the live state field by field, so an edit that a human made while the model thought is never overwritten. That part is:

- The commander's memory.
- Credits, hire orders and the number of the next hire.
- Paused queues, and the production of hexes it still controls.
- Standing orders of units it still owns, and the cargo of its units.
- Its dismissals, which are repeated through the dismissal rule on the live state.
- The messages it has now seen, and its decisions on agreements that are still active. Messages and agreements stored meanwhile are kept.

### When Something Goes Wrong

A fault in one seat's consultation never ends the match, and a seat never keeps half of a reply:

- **A tool that throws** answers the model with an error, and the consultation goes on.
- **Operation commands that cannot be applied** are dropped with a reason, and the rest of the reply counts, as in the reference.
- **Any other fault while a reply is applied,** or the pool's deadline in the middle of it, takes back the whole reply (`ConsultWorkspace.DropReply`). What the tools changed before stays, and the consultation counts as failed.
- **A plan that cannot be put into the live state** changes nothing, and the seat plays as one that was not consulted.
- **Orders that cannot be gathered, or operations that cannot advance after the turn,** cost that seat its orders or leave its operations as stored. The turn resolves for everyone.

## What the Console Logs

When a turn opens, each led seat gets one info line that says whether it is consulted and how many overrides and subscriptions fired.

A finished consultation writes three more:

- The rounds, tool calls and tokens it used.
- The orders it gave, by kind.
- The rows that were refused, with the number for each cause.

A round is one call of the model in the loop, and the final round and the repair are not counted. A consultation of one round answered without using a tool.

A refusal's full text can quote the model, such as a memory key or a unit ID it made up, so the log holds only fixed words for the cause (`RefusalCounts`). The reference writes the full texts to its debug log.

## Holding Automatic Fire

A seat has a list of sides its units do not fire at on their own, with the turn each was first listed. A reply sets it, and the briefing shows it. A knockout removes a side from every list.

## Differences From the Reference

Each known difference is described in one place. These are described here:

- **No second try in every-turn mode.** When a seat has no stored plan at Ready, for example because its consultation failed, the reference consults once more before it resolves the turn. In the port every human seat may already be Ready by then, so the turn goes on and the seat plays its standing orders and the sweep.
- **No half of a reply.** When applying a reply fails or the deadline cuts it off, the port takes the whole reply back, and the reference keeps the rows it had applied (When Something Goes Wrong, above).
- **A player's messages go out at the start of the resolution.** The reference sends them right after the resolution, so a message to a side that falls in the same turn is dropped there. The port delivers them first, before anything reads the state, so such a message arrives. Nothing in the resolution reads messages, so nothing else differs.
- **A talk round keeps what each seat said, one seat at a time.** The reference stores a whole round in one transaction, so one failed write drops every seat's talk. The port stores each seat in its own step, and a fault drops only that seat's talk. Every seat of a round starts together and a seat that is not done after 75 seconds counts as timed out, as in the reference.
- **No counts for each seat in the match file.** The reference adds up each seat's consultations, cost and thinking time. The port's `seats` table has the columns, and they stay at 0.
- **No new aim for a stored plan.** The reference picks new targets for the automatic attacks of a stored plan when the list of spared sides changes (`repickStoredPlanAttacks`). That can only happen while an earlier plan is stored, which needs battles, so the port leaves it for them (G3.7).

These are described elsewhere:

- **Dismissing a loaded ship.** An AI may not, and a human may, as in the reference ([multiplayer-v1.md](multiplayer-v1.md), Mercenaries and Hires).
- **Routes and weather tags.** The reference can plan an AI seat's routes without them, and the port never does ([combat-rules-v4.md](combat-rules-v4.md), A Reference Bug the Port Does Not Copy).

## Bounds

See [consultation-flow.md](ai-commander-prompts/consultation-flow.md) for the rounds, the repair, the retries and the deadline.

## Writes and Reads

| Path | Used for |
|---|---|
| Tools | `plan_route`, `check_distance`, `get_map`, `rules`, `assess_unit`, `assess_hex`, `estimate_combat`, `memory_read`, `query_orders`, `query_production`, `set_build_queue`, `query_mercenaries`, `hire_mercenaries` |
| The reply | `strategy`, `propaganda`, `orders`, `callbacks` and `holdAutomaticFireAgainst` always. `airStrikes`, `ferryOrders` and `airDrops` with an air unit, `missileLaunches` with a missile, `memoryUpdates` and `productionOrders` with their tool groups, `campaignTarget`, `operations` and `posture` with standing orders on, and `agreementDecisions` while agreements are in play (`EnvelopeContract`). There is no `message` field, and a stray `message` key is ignored |

An explicit move onto the unit's own hex is held. With standing orders on, a move past this turn's budget becomes a standing march when a route of two turns or more exists and its first step is legal.

## Coordinates

The two-character briefing codes of the loaded map are the contract, in the prompt, the tool calls and the reply. No prompt holds a raw H3 cell. One tool answer does, as in the reference: `query_orders` names the hex where a cached route starts by its H3 index (`cachedOriginH3`).

## What a Model Can Never See

The briefing and every tool answer are built from the seat's own view. A unit that the seat cannot see is "not found" for a tool, exactly as a unit that does not exist, and no prompt names it.

Three things still depend on more than the seat sees, as in the reference, and none of them names a hidden unit: the Fortifications rule and the planning of campaign lifts, which are both kept bugs ([combat-rules-v4.md](combat-rules-v4.md), Reference Bugs Kept Until the End of the Port), and the airport chain that `plan_route` finds for an air unit.

A commander reads only the messages it sent or received. The humans' Public channel, messages between two other sides, and other commanders' stances and agreements are in no prompt ([commander-messages.md](commander-messages.md)).

A seat's memory, strategy, prompt and key reach no client and no other seat ([multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views).

## Related

- [ai-tools.md](ai-tools.md)
- [ai-commander-prompts](ai-commander-prompts/README.md)
- [commander-messages.md](commander-messages.md)
- [multiplayer-v1.md](multiplayer-v1.md)
- [architecture-v1.md](architecture-v1.md)
- [combat-rules-v4.md](combat-rules-v4.md)
