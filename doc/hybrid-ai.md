# Hybrid AI

How a model leads an AI seat in the port. The reference copy at tag `v3.10.3` is [hybrid-ai.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/hybrid-ai.md). This copy leaves out tactical battles, messages, stances and agreements, none of which are ported, and it speaks of seats where the reference speaks of "the player" and "the opponent".

Where the code and this file disagree, the code wins, and the file is fixed. What the model is told is catalogued in [ai-commander-prompts](ai-commander-prompts/README.md), and the tools are in [ai-tools.md](ai-tools.md).

## The Picture

A seat led by a model does not see the true board. It gets a briefing built from its own view (or the whole board when fog is off), may call a small set of tools, and then submits one JSON reply of orders. Standing orders and the engine's attack sweep carry the turns when the commander is not consulted, or when a consultation fails. Consulting happens in one of two modes: **events**, where the commander is consulted only when a mandatory override or a callback fires, and **every turn**.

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
| `AiConsultations`, `HostedMatch` | `AgentWars.Host/Sessions` | Starts each consultation off the session's loop and applies its plan on it |
| `ModelWiring` | `AgentWars.Host/Runner` | Makes the client and the model-led seats from the command line |

## Layers

1. **Pre-computation.** Before a consultation the engine runs the assessment of enemy units and relevant hexes and adds the tables to the briefing: unit status, best options, production, memory, standing orders, air, missile forces and sealift. On a regional match with standing orders the campaign objective is stored before the briefing is built.
2. **Tools.** The tools of the groups that are on. When a briefing is present, the assessment and estimate tools are usually left out because the briefing holds the same facts.
3. **Reply rows.** Standing-order assignments and cancellations, memory writes, callbacks, production queues, operations, the posture and the campaign target are applied from the parsed reply, not through tools. Production also has the tools `set_build_queue` and `hire_mercenaries`, which write at once.
4. **Standing orders** run when the turn is gathered. A defending unit fires on its own, and `hold_fire` suppresses automatic fire and the sweep. Fire skips the sides in the seat's spared list.
5. **The sweep.** One legal attack for each unit that can shoot and was not already ordered.

## When a Consultation Happens

- **Every turn:** each seat that is still in the match is consulted.
- **Events:** a seat is consulted when a mandatory override or a fired callback calls for it. The overrides are `first_consultation`, `first_combat`, `new_contact`, `unit_destroyed`, `unordered_unit`, `standing_order_blocked`, `attack_mix_changed` and `deadman` (5 turns), then `campaign_ready` and `operation_update`. The subscriptions that fire are `turns`, `unit_engaged`, `unit_destroyed`, `threat_escalation` and `infrastructure_destroyed`. `unit_arrived` is accepted and never fires, and `territory_changed` is a no-op, as in the reference.
- A seat with no units left is still consulted, so it can set production on its cities. A seat that is knocked out is not.
- A seat that is not consulted still keeps what the evaluation changed in its memory.
- Another seat's launch counts as observable when the target hex's controller is this seat. The port works this out for every other seat.

A consultation starts when a turn opens, on the host's thread, and runs while the humans plan. Humans may edit and Ready while it runs. The turn waits for it, up to the pool's deadline of 675 seconds, which is 600 for the consultation and 75 for the talk round that the port does not run. At the deadline or on a failure the seat keeps what its tools changed and gives no orders.

## What Comes Back

A `ModelPlan` holds the orders of the final reply and the seat's own part of the workspace.

| Outcome | Orders | Why |
|---|---|---|
| Finished | The orders of the final reply | The normal case |
| Ran out of rounds or time after a final round | An empty set | The reference counts this as a success and stores an empty plan |
| Failed, canceled, timed out or not consulted | None | The turn then plays standing orders and the sweep |

The host puts the seat's own part into the live state field by field, so an edit that a human made while the model thought is never overwritten: memory, credits, the hire orders and the number of the next hire, paused queues, standing orders of units it still owns, the production of hexes it still controls, the cargo of its units, and its dismissals, which are repeated through the dismissal rule on the live state. A commander cannot dismiss a mercenary ship with units aboard. A human can ([multiplayer-v1.md](multiplayer-v1.md), Plans and Ready).

## Holding Automatic Fire

A seat has a list of sides its units do not fire at on their own, with the turn each was first listed. A reply sets it, and the briefing uses it. A knockout removes a side from every list. The reference also re-aims a stored plan when the list changes (`repickStoredPlanAttacks`). The port does not do that re-aim yet.

## Bounds

See [consultation-flow.md](ai-commander-prompts/consultation-flow.md) for the rounds, the repair, the retries and the deadline.

## Writes and Reads

| Path | Used for |
|---|---|
| Tools | `plan_route`, `check_distance`, `get_map`, `rules`, `assess_unit`, `assess_hex`, `estimate_combat`, `memory_read`, `query_orders`, `query_production`, `set_build_queue`, `query_mercenaries`, `hire_mercenaries` |
| The reply | `orders`, `airStrikes`, `ferryOrders`, `missileLaunches` for a commander with a missile, `callbacks`, `memoryUpdates`, `productionOrders`, `strategy`, and with standing orders on `campaignTarget`, `operations` and `posture`. There is no `message` field, and a stray `message` key is ignored |

An explicit move onto the unit's own hex is held. With standing orders on, a move past this turn's budget becomes a standing march when a route of two turns or more exists and its first step is legal.

## Coordinates

The model never sees raw H3 cells. The two-character briefing codes of the loaded map are the contract, and every tool answer is rewritten to them.

## What a Model Can Never See

The briefing and every tool answer are built from the seat's own view. A unit that the seat cannot see is "not found" for a tool, exactly as a unit that does not exist, and no prompt names it. A seat's memory, strategy, prompt and key reach no client and no other seat ([multiplayer-v1.md](multiplayer-v1.md), Fog of War and Views).

## Related

- [ai-tools.md](ai-tools.md)
- [ai-commander-prompts](ai-commander-prompts/README.md)
- [multiplayer-v1.md](multiplayer-v1.md)
- [architecture-v1.md](architecture-v1.md)
