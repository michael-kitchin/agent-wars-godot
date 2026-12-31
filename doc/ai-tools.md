# AI Tools (Engine)

What an AI seat's model can call during a consultation, and how the engine answers. The reference copy at tag `v3.10.3` is [ai-tools.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ai-tools.md). The tools of a tactical battle are described under Tools in a Battle.

The tools live in `AgentWars.Core/CommanderTools`. Where the code and this file disagree, the code wins, and the file is fixed.

## How a Tool Call Runs

- `ToolCatalog.Definitions` writes the function definitions that go into a request, in the reference's order, from the enabled tool names. The tool names come from the enabled groups: `ToolGroups.NamesForGroups`, then `ToolGroups.ForConsult` for the precomputation filter.
- `ToolRunner.Run` takes a consultation's workspace, the enabled names, the tool name and the arguments as the model wrote them. It returns the answer as the text the model reads.
- A call to a tool that is not enabled gets `Tool X is disabled.` Arguments are read by the parser that repairs small JSON mistakes (`ReplyJson`). What it can't read counts as an empty object, so the tool answers with its own usage error. A hex code of the right shape that is not on the map refuses the whole call with `Invalid briefing hex code in tool arguments.` A tool that throws answers `The tool failed due to an internal error.`
- Hex arguments and results are two-character briefing codes (`MapCodes`). The tools work on `HexCell` values and write codes, with one exception (`query_orders`, below). Engine error text passes through.
- A tool reads units and the map from the consultation's view, which the seat sees as the consultation starts, and reads queues, memory, orders and hires from the workspace's current copy of the match, which the writing tools change. `ConsultWorkspace` holds both. No tool reads the host's live state.

## Groups Shown to the Model

| Group id | Tools on the model | Notes |
|---|---|---|
| `planning` | `plan_route`, `check_distance`, `get_map`, `rules` | `ToolGroups.Pathfinding` and `ToolGroups.Reference` |
| `assessment` | `assess_unit`, `assess_hex` | Left out of the list when the briefing is precomputed |
| `estimation` | `estimate_combat` | Left out of the list when the briefing is precomputed |
| `memory` | `memory_read` | Writes are `memoryUpdates` in the reply, not tools |
| `orders` | `query_orders` | Assigning and cancelling are reply actions |
| `production` | `query_production`, `set_build_queue`, `query_mercenaries`, `hire_mercenaries` | `set_build_queue` and `hire_mercenaries` write, and queues and hires can also arrive as reply fields |
| `precomputation` | none | Not callable. It turns the assessment and estimation tools off |

A model whose listing does not include `tools` is consulted with every callable group off. The briefing is still attached.

## Pathfinding

`RouteTool` and `DistanceTool`.

- **`plan_route`:** A multi-turn path for a land or naval unit. An air unit gets the airport chain for a ferry and its hop count, not a march, and `RouteTool` runs `FerryRoutes.Find` with the seat's perspective, so the destination is judged by what the seat knows, as the order check does: an airport out of sight that was destroyed is answered as one that stands (the reference read the true state). A missile is refused. A naval call whose destination is land is measured to the nearest water hex.
- **`check_distance`:** Hexes and turns between two hexes for a unit type. A type with no steps each turn, such as air, has `estimatedTurns` of `null`.
- Armor that enters a rugged, arctic or city hex ends its move there, and both tools count that halt in the turns.

## Map and Rules

`MapTool` and `RulesTool`, both in the planning group.

- **`get_map`:** The map around a briefing code. `radius` is 0 to 8 grid steps and defaults to 2. The radius is checked before the center. A center that isn't a code returns `That cell is not on the map.` The answer holds `center`, `radius`, `cellCount` and `map`, the legend and the drawing.
- **`rules`:** The full rule for one topic, with every situation gate open. An unknown topic returns an error that lists the topics.

## Assessment

`AssessUnitTool` and `AssessHexTool`.

- **`assess_unit`:** The unit, its nearby enemies and friends, the threats and what it can attack this turn. `radius` defaults to 4. Without fog of war, every unit counts at its straight hex distance, whatever the radius. With fog, an enemy counts when its route or its straight distance is within the radius, a friend only when its route is, and the route length is shown. Stale enemy intel is not listed, because every consultation is for an AI seat. A missile's `canAttackThisTurn` is empty.
- **`assess_hex`:** Terrain, who can enter, the units on the hex, the enemies that can hit it, the terrain around it and notes on exposure and chokepoints. An explored hex with fortifications adds `fortifiedCount`.
- **Bonus fields:** Present only while the bonus is on. `UnitBonusFields` writes `originBonusHere`, `originBonusAmount`, `birthOrigin`, `techLevel`, and the weather fields `weatherTags`, `weatherHere`, `rangedAttackPenalized` and `airStrikePenalizedAtBase`. `assess_hex` adds `origin` and `weather`.
- **Naming a hex:** The tools name a hex by its majority area, which is the country on the global map and an area ID on a region. Strategic combat compares the same area, so the origin bonus that the tools report and estimate is the one that combat applies.

## Combat Estimation

`EstimateCombatTool`, with `EstimateField`, `EstimateSides` and `EngagementOdds`.

- **`estimate_combat`:** Exact hit probabilities, a Poisson binomial over twenty-sided dice, for a ranged or melee engagement. It never rolls a die. Melee averages the two random role assignments and reports both in `meleeRoleOutcomes`.
- **Arguments:** `attackers` and the optional `defenders` each take real `units` IDs or assumed `{ type, count }` entries, and non-empty `units` wins. Entries of the wrong shape are dropped, counts are cut to whole numbers of at least 0, and a count may be numeric text.
- **Sides:** Real ranged attackers out of reach are dropped with a warning, and the call fails when none can reach. Assumed attackers stand on the target hex, so return fire is not evaluated for them. Without `defenders`, every unit on the target hex that is not the asking seat's defends, and an empty hex is `uncontested`. Land units embarked at sea sit out.
- **Bonuses:** The values include origin, tech, weather and terrain cover as in resolution. Real ranged attackers are judged where they stand, and real melee attackers and all defenders at the target. Assumed units never qualify.
- **Soak:** Fortifications absorb hits before defenders fall, for the seat that controls the target hex, unless it is the asking seat. Assumed defenders take the side of whoever controls the hex.

**Step losses (a rule of the port).** With the option on, the answer of `assess_unit` about the commander's own unit, if it is not a missile, also has `rank` ("Green", "Seasoned", "Veteran" or "Old Guard"), and the `rules` tool states what rank gives. No answer about another side's unit has it. With the option on, `estimate_combat` counts hits left. A real unit has the hits of its record in the seat's view, and an assumed unit has the hits of its type. A number of hits destroys units by the rule of who takes a hit (`UnitStrength.DestroyedByHits`), so no unit of a type falls until the others of that type are down to one hit, and in a ranged attack return fire goes to the hex with the most attackers alive. "Every defender falls" needs all their hits, plus the fortifications. Expected hits are capped at the hits left, and expected losses count the units destroyed. Rows of `assess_unit` and `assess_hex` about units in view carry `hitsLeft` and `hits`. In a battle, `estimate_combat` counts the hits each sub-unit has left in the same way, an assumed sub-unit has the hits of its type, and the rows of `assess_unit` about sub-units carry `hitsLeft` and `hits`.

## The Odds Column

`BestOptionsOdds` writes the Odds cell of the Best Options table: `Kill: N%, Hurt: N%, Loss: N%` from `estimate_combat`, or a dash for a fight with no odds. Only `ranged` and `move/melee` rows have odds, and rows with the same units and target are estimated once. `BestOptionsOdds.Preview` gives a client the same odds for a ranged order.

## The Options of Each Unit

`OptionRows` (in `Briefings/Options`) lists what each of a seat's units may do this turn on the strategic map: march, ferry, strike, drop and fire. `ActionIndex` holds what the seat knows of each hex: infrastructure, the controller, visible enemies, and fortified cells where it has explored.

- **Marches.** Only moves onto enemies and uncontrolled cities are shown. Without one, the rows are the hexes that close on the nearest enemy (`approach`) or on the campaign waypoint (`advance`). A unit that holds shows none.
- **Air units.** A unit that can strike does not also list a ferry.
- **Merging and order.** Rows of one unit and hex are merged, with the actions in a fixed order. Rows are sorted from south to north and west to east within each place against the enemy homeland.
- **The campaign plan** is an input. The caller passes null when standing orders are off.

`BestOptionsTable` makes the table from those rows:

- **Five rows for each unit:** enemies first, then strikes and drops, then ranged attacks, then the most urban cells, then the nearest.
- **Grouping.** Rows with the same action and target are joined, and `BestOptionsOdds` writes the Odds cell.
- **Distance.** The row distance is the plain grid distance. It is 999 where none exists, so such a hex ranks last. The `approach` rule falls back to the length of a path instead.

## Memory, Orders and Production

- **`memory_read`:** Reads stored notes by key, tag or tier. There are 5 persistent slots and 15 stored ones (`MemoryLimits`). The briefing shows persistent notes in every consultation.
- **`query_orders`:** Standing order statuses, with the cached route. The route's hexes are codes, but `cachedOriginH3` holds the raw H3 index of its first hex, as in the reference.
- **`query_production`, `set_build_queue`:** Controlled hexes and their queues. `set_build_queue` replaces a hex's queue with one type and a count of 1 to 99.
- **`query_mercenaries`, `hire_mercenaries`:** The treasury and hire orders, and raising, rehiring and cancelling. The fee is taken when the order is placed and returned when it is cancelled.

## Tools in a Battle

When a consultation belongs to a battle, `ConsultWorkspace.Battle` holds a `BattleView` and `ToolRunner` answers from it. The view is the battle form of the commander's view: the footprint's cells, each sub-unit on its own cell (cargo on its carrier's cell), and no fog of war.

- **Offered:** `plan_route`, `check_distance`, `get_map`, `rules`, `assess_unit` and `estimate_combat`. The memory, orders and production groups and `assess_hex` are left out (`ToolGroups.ForBattle`). A call to `assess_hex` answers `assess_hex is not available during tactical battles.`
- **`plan_route`, `check_distance`:** Use the battle march planner (`BattleMarch`). Air units and embarked cargo are refused.
- **`get_map`:** Codes name cells of the battle. A cell outside it answers `That cell is not on this battle map.`, the radius is 0 to 8 and defaults to 2, and the drawing marks fortified cells with `F` (own) and `f`.
- **`assess_unit`:** Default radius 4, distances in battle cells, and the battle's range, cover and weather rules.
- **`estimate_combat`:** Ranged and melee attacks by ground and naval units. Air attackers are refused. Reach is the battle range, and fortification soak counts only for a defender that is not the asking seat.
- **`rules`:** The topics are written in their battle forms (`BattleRuleText`).
- **Tests:** `ExportedBattleToolTests` replays every battle tool call of the exported battles against the recorded answer.

### The Battle Briefing

`BattleBriefingFormatter` writes the Commander's Briefing of a battle: the narrative, Unit Status and Threats, Attention Flags, the Operational Map with Best Options, Recent Beat Notes when earlier beats left notes, and Active Callbacks. The shared builders take a `battle` flag where the reference passes a tactical one, so a battle never uses the grid hop budget, the same-hex-contact rule or the word "turn".

- **Own units only:** Unit Status assesses the consulted seat's sub-units, each with the nearest enemy, the threat and the shot it can take.
- **Best Options:** `BattleOptionRows` takes the moves of the battle's march rules. Where an enemy is on a cell the row is `move/melee`; where none can be reached the rows are `approach` toward the nearest enemies. Odds come from the battle's estimate, and only ranged and `move/melee` rows have them. An air strike row counts no urban cell, as the reference reads its strategic map.
- **Recent Beat Notes:** The section is built from notes the caller passes in (`BattleBeatNote`). The host passes them in (`BattleConsultInput`), and the match file holds the open battle's notes, so a loaded battle goes on with them ([save-files.md](save-files.md)). The loss legend starts its Return fire sentence on a new line, as the recorded battle prompts do.
- **System prompt:** `BattleSystemPrompt` writes the first message of a battle consultation: the command and goal, Sides, tactical Coordinates, the battle Rules (`BattleRulesSections`), Battle Context and Orders Guidance (`BattleCoachingText`), the battle Reading the Briefing guide, the tools and the answer format. The answer has no standing orders, memory, production, missile, campaign, operation, posture or agreement fields, and has `exitBattle` only when `IncludeExitBattle` is set (an AI-only battle). The rule block of messages names the battle agreement record and shot count when `BattleTalkWording` says so. `ExportedBattleSystemPromptTests` compares the prompt of every exported battle consultation with the recorded text, and checks that no strategic marker appears.
- **Tests:** `ExportedBattleBriefingTests` compares the briefing of every consultation of the four exported battles with the recorded text.

## Related

- How a consultation uses them: [hybrid-ai.md](hybrid-ai.md)
- The rules these tools report: [combat-rules-v4.md](combat-rules-v4.md)
- The seats and views they read: [multiplayer-v1.md](multiplayer-v1.md)
