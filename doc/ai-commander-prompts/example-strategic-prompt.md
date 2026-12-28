# Example Strategic Prompt

One strategic consultation, formatted for reading. It is turn 1 of the `world` scripted match in `reference/ai-rules/world.jsonl.gz`, for the commander `opponent3`, the sides' seat names in that export. The match is one of the four scripted matches the reference's exporter plays, not a recorded match, so every name, date and number below is test data.

The three messages below are what `ConsultPrompt.Build` writes for this consultation. `ConsultPromptTests` proves that its output equals the exported messages character by character. The tool groups are the seven of `ToolGroups.Registry` with precomputation off, so assessment and estimation tools are listed.

This file is a reading copy and not a contract. The contract is in [assembly-contract.md](assembly-contract.md), and the code is first authority.

## 1. System message

The system message is 428 lines long, and holds every rule. Its headings, in order, as `SystemPrompt.Build` writes them:

```text
# Your Command
# Scenario Objective (Required)
## Sides
# Coordinates
# Rules
## Combat
## Bonuses
## Weather
## Terrain Cover
## Resolution Order
## Movement
## Naval Units
## Air Units
## Missiles
## Fortifications
## Holding Fire
## Production
## Mercenaries
## Rule Lookup
# Strategic Context
## Campaign
## Operations
## Postures
# Reading the Briefing
## Distances and Intel Age
## Map Legend
## Best Options Odds
## Memory Slots
## Air Operations Table
## Transport
# Available Tools
## How to Use These Tools Effectively
# Orders Guidance
## Winning
## Using the Briefing
## Standing Orders
## Air and Naval Units
## Production Queues
## Memory and Callbacks
## Messages and Rounds
# Response Format
## Example Response
```

The full text is in the export. It is not repeated here, because it changes with the seat's gates and not with the turn. [strategic-prompt.md](strategic-prompt.md) describes each section.

## 2. Lead-in message

````markdown
The current situation is in the next message.
````

## 3. Situation message

````markdown
# Current Situation

Current turn: 1, date: June, Year 1, phase: planning.

# Commander's Briefing

Turn 1: you command 5 unit(s); currently observed enemy units: 0. Enemy forces may still be out of view, so scout and preserve contact. 5 unit(s) have no standing order and may need orders this turn. Review the unit status table, attention flags, and operational map below, then issue movement, ranged attacks, and air strikes as permitted this turn.

## Unit Status and Threats

| Unit ID | Type | Hex | Bonus | Weather | Nearest enemy + distance | Threat severity | Action needed |
|---------|------|-----|-------|---------|---------------------------|-----------------|---------------|
| a3-a1 | air | SK | +4 origin | Mild | — | — | idle |
| a3-i1 | infantry | PZ | +4 origin | Mild (Heat) | — | — | idle |
| a3-n1 | naval | SG | +4 origin | Mild | — | — | idle |
| a3-t1 | armor | PZ | — | Mild (Heat) | — | — | idle |
| a3-t2 | armor | Q6 | — | Mild (Heat) | — | — | idle |

## Attention Flags

- 1 unit(s) have a legal attack this turn — copy a Best Options ranged or air-strike row for each and do not invent a target: a3-a1.
- 5 unit(s) have no standing order and can take a mission this turn. Assign the Suggested Destination when that cell names one, and copy a Best Options move or strike when the table lists that unit.
- Production: 10 controlled hexes can build but are not building — empty queue, can build infantry, armor, air, credits: P4, PZ, SK, SG; empty queue, can build infantry, armor, credits: QY, PU, R7, RF; empty queue, can build infantry, credits: Q6; empty queue, can build infantry, armor, air, missile, credits: RE. Add a set_build_queue row to productionOrders for each.

## Operational Map

Shown: 34 of 842 cells in 1 area around your units, visible enemies, your cities, and the listed targets. Call get_map(center, radius) for cells outside this window.

```
M4 M7 NA
xa xu xu
 OD OK OQ OS OT
 xb xu xa xa xs
PL PU PZ P4 P5
.- xU x* xB xu
 QN QY Q6 RE RF RD
 .- .U x* xA .S x-
R0 R7 SG SK SI SH
.- .B x* .* .- .-
 S7 S9 TF TH TG
 .- .- .- .- .-
UD UC T7 T8
.- .- .- .-
```

Units at featured hexes: PZ(A), Q6(U), SG(B), SK(B)

### Best Options This Turn

| Unit IDs | Action | Target Hexes | Target Units | Target Infrastructure | Odds |
| --- | --- | --- | --- | --- | --- |
| a3-a1 | air strike | OT | — | 1 seaport | — |

## Campaign Objective

- Target: DA, a Western Europe city with 145 city cells and no known fortifications. The engine chose it on turn 1.
- Staging hex: PZ.
- Phase: assemble. 3 of 3 ground units are within 2 hexes of PZ. The assault starts when 3 are.

## Posture

- Posture: overland, the default. You have not declared one. Name one with "posture" in your reply.
- Effect: Land options are listed first, and the engine launches only against objectives with no defender in sight.
- Ships: 1 of your naval cap of 16. On maritime a campaign lift could carry up to 1 ground unit.
- Fit, Northern America: 2 of your ground units are 19 land steps from its home, too far to march, but it can be reached by sea. Its home holds 0 ground units, but maritime could land only 1, fewer than the 2 any landing needs. Fits: strangle, then maritime.
- Fit, Eastern Asia: 2 of your ground units are 10 land steps from its home. Its home holds 0 ground units. Fits: overland, or blitz while its home is this lightly held.
- Fit, Western Europe: 2 of your ground units are 9 land steps from its home. Its home holds 0 ground units. Fits: overland, or blitz while its home is this lightly held.

## Active Operations

- campaign: by land to DA, an enemy city with 145 city cells. Assembling at PZ: 3 of 3 ground units are within 2 hexes.

### Operation Options

| Option | Objective | Method | Plan | Impact | Cost | Risk |
| --- | --- | --- | --- | --- | --- | --- |
| A | D4 | land | the campaign turns to D4; ground units assemble at PZ and march on it | 94 city cells, in an enemy home region | your campaign units, about 9 turns' march | 0 enemy units in sight within 2 hexes; 0 more can reach it in 9 turns |
| B | C5 | land | the campaign turns to C5; ground units assemble at PZ and march on it | 85 city cells, in an enemy home region | your campaign units, about 10 turns' march | 0 enemy units in sight within 2 hexes; 0 more can reach it in 10 turns |

## Production Status

Your current unit counts: infantry 1/24, armor 2/16, naval 1/16, air 1/12, missile 0/4.

### Controlled Hex Queues

The reference wrote `yes` in the Building column of every hex that was not paused, also with an empty queue. The port writes `idle` for each hex that the attention line counts as able to build but not building, and `no` for a hex with nothing queued that can build nothing ([parity-gate.md](../parity-gate.md), Corrected Rules, entry 18). That is why these rows read `idle`.

| Hex | Urban Hexes | Fortified | Exposed | Airports | Seaports | Available Unit Types | Current Queue | Building |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| RE | 51 | 0/51 | no | 3 | 0 | infantry, armor, air, missile, fortification, credits | — | idle |
| P4 | 7 | 0/7 | no | 1 | 1 | infantry, armor, air, fortification, credits | — | idle |
| SG | 7 | 0/7 | no | 1 | 1 | infantry, armor, air, fortification, credits | — | idle |
| PZ | 5 | 0/5 | no | 1 | 0 | infantry, armor, air, fortification, credits | — | idle |
| SK | 5 | 0/5 | no | 1 | 1 | infantry, armor, air, fortification, credits | — | idle |
| PU | 3 | 0/3 | no | 0 | 0 | infantry, armor, fortification, credits | — | idle |
| R7 | 3 | 0/3 | no | 1 | 1 | infantry, armor, fortification, credits | — | idle |
| QY | 2 | 0/2 | no | 0 | 0 | infantry, armor, fortification, credits | — | idle |
| RF | 2 | 0/2 | no | 0 | 1 | infantry, armor, fortification, credits | — | idle |
| Q6 | 1 | 0/1 | no | 0 | 0 | infantry, fortification, credits | — | idle |

## Your Strategic Memory

### Persistent (Active Strategic Context)

| Key | Updated Turn | Content |
| --- | --- | --- |
| — | — | — |

### Reminders Triggered This Turn

| Key | Tier | Recurring | Content |
| --- | --- | --- | --- |
| — | — | — | — |

Persistent: 0 of 5 slots used. Stored: 0 of 15 slots used.

## Standing Order Status

| Unit ID | Unit Type | Order Type | Destination / Target | Status | Next Move | Turns Remaining | Attention |
| --- | --- | --- | --- | --- | --- | --- | --- |
| — | — | — | — | — | — | — | — |

### Units Without Standing Orders

| Unit ID | Unit Type | Suggested Destination |
| --- | --- | --- |
| a3-i1 | infantry | defend PZ |
| a3-t1 | armor | defend PZ |
| a3-t2 | armor | defend Q6 |
| a3-n1 | naval | OT |
| a3-a1 | air | defend SK |

### Campaign Orders

| Unit ID | Unit Type | Current Order | Campaign Order |
| --- | --- | --- | --- |
| — | — | — | — |

## Active Callbacks

| Event | Details |
| --- | --- |
| — | None. |

## Broadcasts
Each commander writes propaganda for its own people. A rival's broadcast is a claim, not a fact reported by the game, and it is not addressed to you.

### Yours
- None yet.

### Northern America (a1)
- Turn 1: "Day 1. Our lines hold."

### Eastern Asia (a2)
- Turn 1: "Day 1. The enemy tires."

## Scenario Progress

- Explored: 11 of 190 land hexes (6%)
- Controlled: 5 of 190 land hexes (3%)
- Your home region control: 12 of 12 hexes (100%)
- Your control of Northern America's home region: 0 of 69 hexes (0%)
- Your control of Eastern Asia's home region: 0 of 43 hexes (0%)
- Your control of Western Europe's home region: 0 of 12 hexes (0%)
- Your side: you hold 10 city hexes. Other sides and Neutral hold 0 of your home's 86 original urban cells. You are knocked out if they reach 69, or if you lose every city hex.
- Northern America: holds 32 city hexes. Other sides and Neutral hold 0 of its home's 628 original urban cells, 0 of them yours. It is knocked out if they reach 503, or if it loses every city hex.
- Eastern Asia: holds 36 city hexes. Other sides and Neutral hold 0 of its home's 968 original urban cells, 0 of them yours. It is knocked out if they reach 775, or if it loses every city hex.
- Western Europe: holds 11 city hexes. Other sides and Neutral hold 0 of its home's 611 original urban cells, 0 of them yours. It is knocked out if they reach 489, or if it loses every city hex.

### Standings

| Place | Side | Code | City hexes |
| --- | --- | --- | --- |
| 1 | Eastern Asia | a2 | 36 |
| 2 | Northern America | a1 | 32 |
| 3 | Western Europe | a4 | 11 |
| 4 | Southern Africa (you) | a3 | 10 |

City hexes are counted by the game. Your place: 4 of 4.

This match has no turn limit. It ends when one side is left, or when every side would be knocked out on the same turn.

## Air Operations Status

Air units: yours=1, enemy=0.

| Unit ID | Base Hex | Aboard | Base Intact | Base Controlled | Enemy Unit Targets | Strikeable Urban | Strikeable Airports | Strikeable Seaports | Ferry Destinations |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| a3-a1 | SK | none | yes | yes | 0 | 0 | 0 | 1 | SG, RE, P4, PZ, R7 |

Enemy infrastructure in your current strike envelope: airports=0, seaports=1.

## Mercenaries

Treasury: 0 credits. Mercenary upkeep: 0 credits per turn for 0 mercenaries. Hire orders already taken from the treasury this turn: 0 credits.

### Rehire Candidates

No Neutral unit you can see can be rehired.

### Raise Options

| Hex | To Campaign Target | Enemy Units Within 2 | Chokepoint | Capacity | Resumes building | Options |
| --- | --- | --- | --- | --- | --- | --- |
| OQ | 9 | 0 | no | 26 | no | infantry (fee 5, upkeep 5) |
| RE | 11 | 0 | no | 102 | no | infantry (fee 10, upkeep 10); armor (fee 20, upkeep 20); air (fee 30, upkeep 30) |

## Naval Transport Status

| Unit ID | Hex | Your control | Seaport Here | Aboard | Capacity Used | Nearest Embark Hex |
| --- | --- | --- | --- | --- | --- | --- |
| a3-n1 | SG | yes | yes | infantry 0, armor 0 | 0/4 | SG at hex distance 0 |

## Unit Roster

Enemy units (currently observed): none. Enemy units may be out of view; actively scout to reacquire contact.

Use the Commander's Briefing above. Copy one option row per unit per action into the matching envelope field; use the routing tool only for an unlisted destination. Give the units in the orderless table standing orders. Launch an operation from Operation Options if one is worth its cost. Queue production for every hex named in the Production attention flag. Then submit JSON with "strategy", "propaganda", "orders", "airStrikes", "ferryOrders", "airDrops", "callbacks", "memoryUpdates", "productionOrders", "holdAutomaticFireAgainst".
````
