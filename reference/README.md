# Reference Data

Data exported from the reference build, the Electron game Agent Wars at tag `v3.10.3` of [michael-kitchin/agent-wars](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3). The port is checked against it.

## `h3/`

The answers of the 18 h3-js functions that the reference's production code imports, one file per function: `<functionName>.jsonl.gz`. Each file is gzip-compressed JSON lines, one case per line.

- **Line format.** `{"args": [...], "result": ...}`. `args` are the arguments in call order, and `result` is what h3-js returned. A cell is a lowercase hexadecimal string. A coordinate is a `[lat, lng]` pair in degrees. A boundary is an array of such pairs.
- **Errors.** A call that throws is a case too: `{"args": [...], "errorCode": n}`, where `n` is the h3-js error code (1 is a failure with no more specific cause). A distant pair of cells in `gridPathCells`, `gridDistance`, and `cellToLocalIj` often fails, and the reference's fallback code depends on that, so the port must fail on the same inputs.
- **Comparing.** Compare coordinates with a small tolerance, because pocketken.H3 and h3-js can differ in the last digits. Compare cells, strings, booleans, and arrays exactly, including the order of an array.
- **Precision.** Numbers are written at full double precision.
- **Maps covered.** The global map at resolutions 1 and 4, Western Europe at its strategic and battle resolutions, and Eastern Asia at its strategic and battle resolutions, plus every pentagon at resolutions 1 to 6 and points near the poles and the 180 degree meridian. `latLngToCell` has more than 400 points.
- **`manifest.json`.** The h3-js version, the reference app version, and for each file its case count and the SHA-256 of its uncompressed text. A line-ending or sorting change shows up there.

To write the files again, run this in a copy of the reference repository at the tag, after `npm install` and `npm run generated:extract`:

```bash
npm run golden:h3 -- <path to this folder>/h3
```

The output has no timestamps and no random values, so two runs of the same version give the same manifest.

## `scenarios/`

The reference's loaded maps and new matches, exported by running its own engine under Node: `maps.jsonl.gz` has 24 cases (the global map and 23 regions) and `starts.jsonl.gz` has 35. Each file is gzip-compressed JSON lines, one case per line, with `{"args": [...], "result": ...}`. The files hold no model text and no personal data.

- **`maps`:** `args` is `[mapId]`. `result` has `profile` (names, resolutions, control share, rules, scaleranks), `homes` (`id`, `displayName`, sorted `hexes`), `hexes` (`[cell, terrainKind, role or null, urban cells, airports, seaports]`, sorted) and `features` (`count` and `sha256`). The hash covers one line for each tactical cell that is urban or has an airport or seaport, sorted by cell: `cell,terrainKind,isUrban,isAirport,isSeaport` and `\n`, with flags as 0 or 1. On the global map a home's ID is its name.
- **`starts`:** `args` is `[mapId, homeIds, kinds, seed]`. The seed of every start is 12345. `result` has `seats` (in seat order, with the drawn doctrine), `units` (in creation order, with the reference's column names) and `control` (`[cell, seatId]`, sorted). `human`, `opponent`, `opponent2` and `opponent3` are the reference's seat names. Match them to seats by their place in `seats`.
- **`manifest.json`.** The reference app version, and for each file its case count and the SHA-256 of its uncompressed text. Compare the hashes and not the `.gz` bytes, because another Node version can compress differently.

To write the files again, run `reference/scenarios/export-scenarios.cjs` in a compiled copy of the reference at the tag, with `node export-scenarios.cjs <output folder>`. The copy is made outside the reference clone and the clone is only read:

1. Extract `src`, `package.json` and the `tsconfig` files with `git archive v3.10.3`, copy `node_modules` without `electron`, and unzip the packs in `data/generated` beside them.
2. Replace the SQLite module with the release file `better-sqlite3-v12.8.0-node-v137-win32-x64.tar.gz` from the `v12.8.0` release of WiseLibs/better-sqlite3, after checking its SHA-256, `cf91c2200c721b717a0562ecb399f60575566c5507e72426c96fb85ad2dd3d57`. Unpack it with `tar --force-local`, because a Windows drive letter otherwise reads as a host name.
3. Compile with `tsc -p tsconfig.main.json`. It reports errors for the missing `electron` package and still writes the files.
4. Run the exporter in the compiled copy. It needs Node 24 on Windows x64, and takes about three minutes.

The output has no timestamps. Two runs give the same manifest.

## `strategic-rules/`

The reference's movement, route, production and whole-turn results, exported by running its own rules under Node: terrain flags, one-turn destinations, routes, control and production passes, and three scripted matches. Each file is gzip-compressed JSON lines with `{"args": [...], "result": ...}`, and `manifest.json` has the case count and the SHA-256 of the uncompressed text of each file. The seed is 12345. All units, orders and edits are made up by the script, and the files hold no model text and no personal data.

To write the files again, make the compiled copy as described under `scenarios/` and run `node export-strategic-rules.cjs <output folder>` there with Node 24. It takes about six minutes.

The exporter stops with an error in these cases:

- **Combat:** a turn draws a random number for anything but fortifications and mercenaries, or a unit is lost. These matches must not reach combat.
- **A dropped move:** the reference drops one of the human seat's scripted moves. Its submit action drops an invalid row and still reports success, so the script reads the stored rows back.

The script switches off the reference's `advanceOperationsAfterTurn` in memory, because the AI operations would otherwise give AI seats standing orders at the end of a turn. The compiled caller reads the function through the module's exports, and the reference's source is not changed.

The files and formats:

- **`terrain`:** `args` is `[mapId]`. `result` has four sorted cell lists: `rugged`, `arctic`, `city` and `seaAccess`.
- **`destinations`:** `args` is `[mapId, unitType, cell]`. `result` is the sorted list of hexes that one unit can reach in one turn.
- **`routes`:** `args` is `[mapId, unitType, from, to]`. `result` is `{ error }`, or `cells` (the whole path, empty when the unit is already there), `turns`, `next` (where the first turn ends), `warnings` and `ends` (where each turn ends). Enemies are not avoided.
- **`passes`:** `args` is `[match, seed, number]`. One control pass and one production pass on random units and queues, on turn 1. `result` has `traversed` (`[owner, cells]`), `before`, `transitions` (`[cell, from or null, to]`), `after`, and by seat `deployed`, `capsReached`, `fortificationsBuilt`, `creditsAdded` and `paused`.
- **`matches`:** `args` is `[match, seed]`, where `match` has `mapId`, `homes`, `kinds`, `size`, `fog` and `turns`. `result` has `seats`, `opening`, and for each turn its `edits` in order, its explicit `moves` (`[seat, unit, cell]`) and the state `after` it. An edit with `refused` gave that reason. For `setQueue` the reason is for the first entry that can't be built there, and the other entries still apply. For every other edit, nothing changed. A `removeHire` removes the seat's newest order.
- **A state** (`before`, `after`, `opening`) has `turn`, `units` (`[id, owner, cell, displayOrder, formedTurn, isMercenary]` in creation order), `control`, `queues` (`[cell, item, count]` in queue order), `progress` (`[cell, points, keepBuilding, keepBuildingItem]`), `fortified` (`[cell, count]`), `fortifiedCells`, `credits`, `hexIntel` (`[seat, cell, state, lastSeenTurn]`), `unitIntel` (`[seat, unit, cell, state, lastSeenTurn, staleUntilTurn]`) and `standingOrders`.
- `human`, `opponent`, `opponent2`, `opponent3` and `neutral` are the reference's owner names. Match seats by their place in `seats`, as in `scenarios/`. Unit IDs such as `h1-i1` are already the port's.

## `recordings/`

Extracts of two full-detail recordings of global matches with four AI sides: `fog-off` (14 resolved turns) and `fog-on` (13). The user chose them on December 12, 2026 in place of three finished matches. The source matches stay with their owner and are never committed, because a full-detail recording holds every prompt and reply of its commanders. The extracts hold unit IDs, hexes, home names and numbers, with no prompt, reply, message, nickname or path. `RecordedMatchesFileTests` checks that.

To write them again, copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-turns.cjs <output folder> fog-off=<copy> fog-on=<copy>` with Node 24. It needs no copy of the reference and no packages. It stops when a recorded view disagrees with the intel tables.

Each file is gzip-compressed JSON lines. `args` is `[match, turn]`, where `match` has `mapId`, `seed`, `size`, `fog` and `seats` (`[seatId, kind, home]`). `result` has:

| Field | Contents |
|---|---|
| `units` | Units just before the turn resolved: `[id, owner, cell, displayOrder, formedTurn, isMercenary, isAdvanced, carrierId or null]` |
| `moves` | Moves of units that were still alive to move: `[id, owner, from, to]` |
| `occupants` | The units that were left after combat and movement: `[id, owner, cell]`, with the owner from before any knockout |
| `control`, `transitions` | Control before the turn, and its changes `[cell, from or null, to]` |
| `damaged` | `[cell, urban, airports, seaports, fortifiable]` for hexes with rubble. Every other hex has the map's own counts |
| `queuesBefore`, `progressBefore`, `creditsBefore`, `fortifiedBefore` | Production before the turn, in the formats of `strategic-rules/`. Queues and points are read after any bombing, because bombing clears them |
| `queuesAfter`, `progressAfter`, `creditsAfter`, `fortifiedAfter` | The same after the turn |
| `hireOrders` | `[owner, kind, cell, unitType, count, neutralUnitId, reservedCredits]` in the order they were placed |
| `formed` | New units: `[id, owner, cell, displayOrder, isMercenary]` |
| `outBefore`, `knockedOut` | Seats out before the turn, and knocked out by it |
| `sequences` | `[seat, unitType, last unit number, last display number]` before the turn |
| `plannedUnits` | `[id, owner, cell]` at the start of planning. Battles come after planning, so the routes below avoided these units and not `units` |
| `marches` | March routes planned this turn: `unit`, `origin`, `avoidEnemies` and `path`, the center of each hex as a latitude and longitude rounded to two decimals |
| `hexIntelBefore`, `unitIntelBefore` | Only in the first turn of `fog-on`: what each seat knew while it planned, in the `hexIntel` and `unitIntel` formats of `strategic-rules/`. On every later turn it's the `...After` of the turn before |
| `hexIntelAfter`, `unitIntelAfter` | Only in `fog-on`: what each seat knew after the turn, with the new turn number |
| `views` | Only in `fog-on`: `[seat, unit IDs]`, the units of other owners that the seat's recorded view had while it planned. The rest of a view adds nothing: its visible and explored hexes and its intel equal the two intel tables, and it has every controller on the map |

## `recordings/combat/`

Extracts of the combat facts of the same two recordings, written by `extract-recorded-combat.cjs`: `fog-off` (14 cases) and `fog-on` (13). Each case is one resolved turn, from the units and orders it started with to the first state of the next turn. The files are new, and the extracts above stay as they are. The extractor reads only the record types `match_started`, `resolution_input`, `state`, `orders_committed`, `random_draws` and `strategic_resolution`, so it reads no prompt, reply or message. `RecordedCombatFileTests` checks the totals and that no forbidden text is in the files.

To write them again, copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-combat.cjs <output folder> fog-off=<copy> fog-on=<copy>` with Node 24. It needs no copy of the reference and no packages. It stops on an embark order or an unknown order list.

Each file is gzip-compressed JSON lines. `args` is `[match, turn]`, where `match` has the four bonus levels (`origin`, `terrain`, `weather`, `tech`, each `off`, `low` or `high`) and `startMonth`. `result` has:

| Field | Contents |
|---|---|
| `units` | Before the turn, in creation order: `[id, owner, cell, displayOrder, formedTurn, isMercenary, birthCell, birthTacticalCell]` |
| `cargo`, `cargoAfter` | `[landUnit, carrier]` |
| `rubble`, `rubbleAfter` | `[cell, isUrban, isAirport, isSeaport]`, with the features that the cell still has |
| `fortified`, `fortifiedAfter` | Tactical cells |
| `queues`, `progress` | Before the turn's bombing, in the formats of `strategic-rules/` |
| `neutralOrders` | Neutral's standing orders: `[unit, type, defendCell or null]` |
| `orders` | `[owner, {moves, ranged, strikes, ferries, launches, drops}]`, each row `[unit, cell]`, and `[unit, cell, targetType]` for strikes |
| `battleHex` | The hex left to a battle, or null |
| `combatSeed`, `combatDraws` | The combat stream of the turn |
| `headOnDraws` | `[seed, value]` for each head-on contact |
| `dice` | Air, ranged and melee dice: `[kind, owner, unitType or targetType, threshold, face, cell]` |
| `launches` | `[unit, target, urban, airports, seaports, fortifications, [airUnits]]` destroyed |
| `destroyed` | `[cell, targetType, rubbleCount, airUnits]` |
| `strikeLosses`, `rangedLosses`, `meleeLosses` | `[unit, owner, cell]`. `strikeLosses` holds the losses of the strikes and then those of the drops. Cargo is left out, except the infantry of a drop that was shot down |
| `ferries`, `drops` | `[unit, path]` and `[unit, target, returns, [infantry]]` |
| `fortificationLosses` | `[cell, owner, lost, remaining]` |
| `unitsAfter` | `[id, owner, cell]` at the start of the next turn |

## `combat-rules/`

Single turns full of combat, automatic fire and weather, exported from the running reference by `export-combat.cjs`. The recordings have no human seat, no regional map and no strike on an airport or seaport, so this folder fills those gaps. The script plays in a compiled copy of the reference at `v3.10.3` with Node 24, switches off `advanceOperationsAfterTurn`, and stops when the reference stored anything other than the orders it was given. Write it again the same way as `strategic-rules/`, with `node export-combat.cjs <output folder>`. It takes about 12 minutes.

Each file is gzip-compressed JSON lines, and `manifest.json` has the case counts and the `sha256` of each file's text. `ExportedCombatFileTests` checks the totals.

- **`turns`** (60 cases): `args` is `[match, seed]`. `match` has `mapId`, `homes`, `kinds`, `levels` (`[origin, terrain, weather, tech]`) and `startMonth`. The game seed is `seed`, the turn is 1, the size is small and fog is off. `result` has `before`, `orders`, `after`, `combatDraws`, `headOnDraws`, `dice`, `launches`, `destroyed`, `strikeLosses`, `rangedLosses`, `meleeLosses`, `ferries`, `drops` and `fortificationLosses`, in the formats of `recordings/combat/`.
- **A state** (`before`, `after`) has `turn`, `units`, `cargo`, `control`, `rubble`, `damaged` (`[cell, urban, airports, seaports]` left in hexes with rubble), `fortified` (cells), `queues`, `progress`, `credits` and `out`.
- **`fire`** (15 cases): standing orders of one AI seat and what they generate. `result` has `before`, `owner`, `given` (`[unit, type, hex or unit or null, engageEnRoute or null]`), `moves`, `ranged` and `strikes`. Nothing is resolved.
- **`weather`** (18 cases): `args` is `[mapId, level, startMonth, turn]`. The level is of both weather and tech. `result` has `weather` (one state for each hex of the map in cell order), `tags` (`[cell, tags, techLevel]` for a birth in that cell) and `moves` (`[unitType, cell, destinations, target, turns or error]` for a unit without a birth cell).

## `recordings/battles/`

Extracts of the tactical battles of the same two recordings, written by `extract-recorded-battles.cjs`: `fog-off` (10 cases) and `fog-on` (10). Each case is one battle, from its placement to the strategic state after it. All of them are AI-only battles in the default mode (`balanced`) with 30 beats at most, so no human orders are recorded. The last case of each match is a battle that had begun when the match was saved: it has a start and no beat, and its end reason is `unknown`.

The script reads only `match_started`, `resolution_input`, `random_draws`, `tactical_orders_committed`, `tactical_resolution` and the `state` frames. Of their tables it reads `units`, `unit_transport_assignments`, `res_s_control`, `res_s_infrastructure`, `res_t_feature_overrides`, `turn_state` and some `game_config` keys, and never `seats` (nicknames), `ai_memory`, a note, a message or a consultation. It writes no string that is not a cell, a unit, sub-unit or battle id, a seat id, a unit type, a target type, a terrain kind, a weather state, a bonus level, a dice kind, a line style, a draw purpose, an end reason, an AI-only mode, a map id or a road and railway side string. Each is checked against its own closed list or pattern, so a country name or a display name stops the script. `node extract-recorded-battles.cjs --self-check` proves the refusals. To write the files again, copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-battles.cjs <output folder> fog-off=<copy> fog-on=<copy>` with Node 24. It needs no copy of the reference and no packages, takes about a second, and two runs give the same manifest.

Each file is gzip-compressed JSON lines, and `manifest.json` has the case counts and the `sha256` of each file's text. `args` is `[match, turn, battleId]`, where `match` has `mapId`, the four bonus levels (`origin`, `terrain`, `weather`, `tech`), `startMonth`, the game `seed`, `aiOnlyBattles` and `aiOnlyBeatLimit`, and `turn` is the strategic turn of the battle. A battle begins at the start of the turn after the melee choice that picked its hex, so it agrees with the `battleHex` of `recordings/combat/` one turn earlier. `result` has:

| Field | Contents |
|---|---|
| `start.snapshot` | The battle state of the first frame, in the fields and order of `battle-rules/` without the country names, which the port reads from the map. A recorded frame with no road or railway data gives empty lists. |
| `start.previousHexes`, `start.state` | `[unit, hex]` and the strategic state the battle started from, in the layout of `combat-rules/`: `turn`, `units`, `cargo`, `control`, `rubble`, `damaged` and `fortified`. |
| `start.draws` | The placement streams: `{purpose, seed, skippedDraws, values}`. |
| `beats[]` | One entry for each beat, in number. |
| `beats[].before`, `after` | Only the snapshot fields that differ from `start.snapshot`: the tactical turn, the quiet streak, the last beat's activity, rubble, fortification owners and the sub-units. `after` is the next frame. |
| `beats[].state` | The strategic state of the beat's input, as `{removed, added}` rows for each list that differs from `start.state`, and the turn when it differs. |
| `beats[].drafts`, `human` | The stored orders of each AI seat, as `{seat, moves, ranged, strikes, exit}` with `[unit, cell]` and `[unit, cell, targetType]` rows, and the human's committed orders (null in these matches). Text, callbacks and strategy are left out. |
| `beats[].spared` | `[seat, [[owner, turns]]]`, the hold-fire orders in force. |
| `beats[].draws` | The beat's draw streams. |
| `beats[].moves`, `humanMoves` | `[unit, from, to, path]`. |
| `beats[].dice` | Three lists, for air strikes, ranged fire and melee: `[kind, player, unitType, threshold, face, anchor]`. |
| `beats[].losses`, `kills` | Removed units as `[id, player, unitType, cell]` in the same three groups, and `[victim, killers]` for air strike, direct fire, return fire and melee. |
| `beats[].shots`, `airMoves`, `hexes`, `destroyed`, `attempts`, `aiSeats` | The shot lines, the air strike moves, six lists of combat and casualty cells, the destroyed infrastructure, the air strike attempts and the seats that fired. |
| `end` | The `reason` (`elimination`, `beat_limit`, `quiet` or `unknown`), the `destroyedParents` and the strategic state after, as changes from `start.state`. |

## `battle-rules/`

Tactical battles exported from the running reference by `export-battles.cjs`: starts with their placement draws, whole beats of human and AI-only battles, exits, turns that pause before melee, and marches on battle footprints. The script plays in a compiled copy of the reference at `v3.10.3` with Node 24, switches off `advanceOperationsAfterTurn`, and never reads the clock or `Math.random`: it holds `Date.now` still while a battle starts, so an id is `tb-<hex>-<number>` with a number the script chose, and the port passes the id of a case in. Write it again the same way as `combat-rules/`, with `node export-battles.cjs <output folder>` and with `TEMP` and `TMP` set to a new folder, because the script extracts regional packs under the system's temporary folder. It takes about 35 minutes, and two runs give the same manifest. Regional packs are extracted into a temporary stand-in for user data, so the copy needs no extracted region folders. `ONLY=starts,beats,exits,offers,moves` limits a run, and `SCALE=0.1` shrinks every file for a trial. The reference logs dropped orders on the error stream, which is expected.

Each file is gzip-compressed JSON lines, and `manifest.json` has the case counts and the `sha256` of each file's text. `ExportedBattlesFileTests` checks the totals. `args` and `result` are read by every golden reader, so the whole input of a case is in its `result`. `match` has `mapId`, `homes`, `kinds`, `levels` (`[origin, terrain, weather, tech]`), `startMonth`, `fog`, `aiOnly` (the AI-only battle choice) and `beatLimit` (a number when a case plays a short limit, which the reference stores only from 20 up, so the script gives the limit through the module's exports).

- **A state** (`before`, `after.state`) has the fields of `combat-rules/` and also `standing` (`[unit, type, hex or null, avoidEnemies, engageEnRoute]`), `previousHexes` (`[unit, hex]`), `weather` (`[hex, state]` for the hexes of the case, when the weather bonus is on), `seats` (`[seatId, kind, active]` in seat order), `spared` (`[seat, owners]`) and `callbacks` (`[seat, [[event, params, subscribedTurn]]]` for AI seats).
- **A battle** (`battle`, `result.snapshot`, `after.battle`) has the fields of the reference's snapshot in a fixed order: the ids and turn numbers, the parties and the quiet streak, the footprint and its core, fortification owners, the frozen weather and bonus levels, the terrain, the flags of each cell as lists of cells, country names, road and railway sides as strings of `0` and `1`, the placed count of each parent, and `subUnits` as `[id, parent, player, unitType, cell, embarkedOn or null, isMercenary, origin or null]`, where `origin` is `[birthHex, birthCell or null]` as the snapshot's sub-unit holds it.
- **A draw stream** (`draws`) is `{purpose, seed, skippedDraws, draws}`, in the order the reference opened them.
- **`starts`:** `args` is `[match, seed, hex, battleId]`. `result` has `before`, `snapshot`, `failure` (text or null), `skipped` (parents that did not fit) and the `battlePlacement` `draws`. Some cases crowd the hex with fortified cells, previous hexes, cargo and hold-fire orders, and three must fail.
- **`beats`:** `args` is `[match, seed, battleId, beat]`, and an AI-only battle adds its plan name. `result` has `before`, `battle`, `stash` and `baseline` (the stored callback stash and transport baseline), `edits` (cargo slot edits applied first, each with its refusal and the battle after it), `orders` (each party's draft in the reference's field names, with `exitBattle`), `sweep` and `kept` (what the tempo sweep added and what sanitizing kept), `draws`, `dice` (airStrike, ranged and melee, in the format of `recordings/combat/`), the losses of each stage, `moves`, `drops`, `fortificationLosses`, `destroyedInfrastructure`, `destroyedParents`, `after`, `activity`, `quietStreak` and `endReason`. `failure` holds the reason of a refused beat, and `changedWhenRefused` the tables that it changed anyway (see Reference Bugs Kept Until the End of the Port in `doc/combat-rules-v4.md`). Six AI-only battles are played to their end, one case for each beat.
- **`exits`:** `args` is `[match, seed, battleId, mode, scenario, parent]`, where `mode` names the reference function (`plain` is `endTacticalBattleSession`, `human` the voluntary bailout, `twoParty` the two-party exit). `result` has `before`, `battle`, `stash`, `baseline`, `destroyed`, `notes` (the loss notes of every row of `turn_notes_history`), `after`, `baselineAfter` and `stashAfter`.
- **`offers`:** `args` is `[match, seed, decision]`. A turn is played to the melee pause with `ready`, and then `resolveMeleeIntercept` answers it. `result` has `before`, `orders`, `awaiting`, `candidates` (`[hex, [[owner, summary]], eligible]`), `chosen` (the AI-only battle's hex), `firstDraws`, `resumeDraws` (with their `skippedDraws`), `autoStart`, `start` (the battle that a fight starts) and `after`.
- **`moves`:** `args` is `[mapId, unitType, from, to, flags]`, where `flags` names the start case (`battle`) and the sub-unit. `result` has the budget, the planned path, its cost, the first stop, the refusal and the reference's order check.

## `battle-ai/`

What the reference's AI commanders are told, answer and say inside a tactical battle, exported by `export-battle-ai.cjs` from the running reference. It is the sibling of `ai-rules/` and `talk-rules/` for battles, and plays through the same code that a battle uses: the commander pool's planning, the consultation after each beat with its policy (mandatory overrides, subscriptions, an idle or unobserved opponent), the background planning that follows it, and the talk round. A scripted model answers in place of OpenRouter, so no key, network or model is used, and the files hold no model id. The script plays four battles in a compiled copy of the reference at `v3.10.3` with Node 24:

- **`duel`** (western Europe, two AI sides, messages off): both sides fire, lose units, answer with tool calls and bad replies, and then agree by `holdAutomaticFireAgainst` to stop. The battle ends quiet.
- **`truce`** (global map, three AI sides, every agreement kind unlimited, a non-aggression pact made first): the sides talk in the battle (no agreements are offered there), one answers with only an exit, and the battle ends when it exits.
- **`player`** (northern America, a human against an AI side, messages off): the AI side has no one to write to, so each talk is silent with `no_recipients`. The battle ends at its beat limit.
- **`neutral`** (a human against Neutral): no model is called, and the battle ends at its beat limit.

The scripted model calls each of the six battle tools (`plan_route`, `check_distance`, `get_map`, `rules`, `assess_unit` and `estimate_combat`) at least twice. It answers with every order action, with the fields a battle drops (standing orders, missile launches, memory updates, production, `agreementDecisions`), with bad targets and marches that are clamped, with an exit and no orders, and once with a reply that cannot be read. The export refuses to finish when any of that is missing.

The format is that of `ai-rules/`: the first line of a match has `match` and `opening`, each later line has a `step` and its `changes`, and prompts, requests and talk replies are lists of places in `lines.jsonl.gz`. `ExportedBattleAiFileTests` checks the totals. The steps are:

- **`start`** has the `battle` id, its `hex` and its `parties`.
- **`talk`** has the `mode` (`all`, `human_only` or `off`) and the `spoken` parts of each seat: `parameters`, `addressable` sides, `codes`, the `prompt`, `request` and `reply`, and the `result`. A seat with no one to write to has only the `result`.
- **`consult`** has the `beat`, the `source` (`planning` or `afterBeat`), the `seat`, its `plan` (the scripted behavior of the reply), the `groups` of tools offered, the request `parameters`, the `prompt`, the first `request`, the `exchanges` and the `answer` (with `dropReasons`).
- **`beat`** has the `human` draft, the `drafts` of the AI seats, the `facts` of the beat and its `draws`. **`afterBeat`** has the `results` that the policy gave each seat (a new consultation or `no_new_consult`).
- **`end`** has the `reason` (`quiet`, `exit`, `elimination` or `beats`), the `mode` and the `destroyed` rows.

To write the files again, make the compiled copy as described under `scenarios/`, set `TEMP` and `TMP` to a new folder, and run `node export-battle-ai.cjs <output folder>` there with Node 24. It takes about one minute, and two runs give the same manifest. `ONLY=duel` runs one match and skips the coverage check. The reference logs refused tool arguments and telemetry on the error stream, which is expected.

## `sealift-rules/`

Boarding, cargo slot edits, landing hexes and Neutral transports, exported from the running reference by `export-sealift.cjs`. No recorded or exported turn holds an embark order, so this folder makes its own. The script plays in a compiled copy of the reference at `v3.10.3` with Node 24, switches off `advanceOperationsAfterTurn`, and stops when the reference reads other rows than it was given. Write it again the same way as `combat-rules/`, with `node export-sealift.cjs <output folder>`. It takes about four minutes.

Each file is gzip-compressed JSON lines, and `manifest.json` has the case counts and the `sha256` of each file's text. `ExportedSealiftFileTests` checks the totals. Every case has `args` `[match, seed]`, with the same `match` as in `combat-rules/`. Bonuses and fog are off. A state (`before`, `after`) has the fields of `combat-rules/` and also `standing`: `[unit, type, hex or null, avoidEnemies, engageEnRoute]`.

- **`turns`** (30 cases): `orders` is `[owner, {moves, boardings}]` for each seat, as a player or a model would give them. `keptMoves` is `[owner, moves]` after the reference checked them. `cargoAfterReplies` is the cargo after the AI replies were read, before the turn. `after` is the state after the turn.
- **`slots`** (9 cases): `before`, then `edits`, each with `edit` (`[carrier, slot, unit or null]`), `refused` (text or null), and the `cargo` and `marches` (unit IDs) after it. The edits follow each other on one state.
- **`hexes`** (3 cases): `control`, then `hexes` as `[cell, seaports, board, unload]`. `board` and `unload` have one flag for each owner, in seat order and then Neutral, for example `0100`.
- **`neutral`** (15 cases): `before`, and then, after `prepareNeutralTransportsForTurn` alone, the `units` (IDs), `cargo` and `standing`.

## `ai-rules/`

What the reference's AI commanders are told, what they may answer and what the engine does with it, exported by `export-ai.cjs` from the running reference. The script plays four scripted matches in a compiled copy of the reference at `v3.10.3` with Node 24: `europe`, `world`, `islands` and `with-human`. A scripted model answers in place of OpenRouter, so no key, network or model is used. It holds 50 turns, 140 consultations, 255 model requests and 931 tool calls of all 13 tools. Seven consultations fail because their scripted model never answers with JSON, and one side is knocked out. Messages are off, and so are battles.

The files hold no key, user name or machine path, and `ExportedAiFileTests` searches them for one. Each file is gzip-compressed JSON lines, and `manifest.json` has the case count and the SHA-256 of the uncompressed text of each. Compare the hashes and not the `.gz` bytes. A line is `{"args": ...}`, so that the test reader for the other exports can read it.

- **The first line of a match** has `match` (its setup) and `opening` (every table as a list of rows).
- **`step`** names each later line: `consult`, `gather` and `turn`, and in `islands` also `losses` and `coup`, which take units and hexes from the side that falls.
- **`changes`** holds, for each table that changed, its whole new row list. A number is the place of an unchanged row in the table before, and an object is a new row. A table that is not in `changes` is unchanged.
- **`lines`** is the table of text lines. A prompt, a request or a reply is a list of places in it, joined with `\n`.
- **`consult`** has the consulted `seat`, its `overrides` and `subscriptions`, the three `prompt` messages, the first `request`, the `exchanges` with each reply, and the `answer`.
- **`gather`** has the complete orders of each AI seat and the human's moves. **`turn`** has the `draws` with their purpose and the `facts` of the turn.

To write the files again, make the compiled copy as described under `scenarios/`, set `TEMP` and `TMP` to a new folder, and run `node export-ai.cjs <output folder>` there with Node 24. It takes about four minutes. The reference logs refused tool arguments on the error stream, which is expected. Two runs give the same manifest.

## `talk-rules/`

What the reference's AI commanders say to each other, what they agree on, and how that changes their orders, exported by `export-talk.cjs` from the running reference. It is the sibling of `ai-rules/`, which plays with messages off. The script plays four scripted matches in a compiled copy of the reference at `v3.10.3` with Node 24, with a scripted model in place of OpenRouter, so no key, network or model is used:

- **`concert`** (western Europe, four AI sides, fog on): the default options, then messages between commanders switched off on turn 7 and on again on turn 9.
- **`player`** (global, one human and three AI sides): each kind of agreement has its own allowance, and the options change twice. The human stages, cancels and sends drafts.
- **`fall`** (the Caribbean, three AI sides): every side may agree with every other, until the options are tightened and a side falls.
- **`duel`** (northern America, one human and one AI): two sides and the default options, which offer no agreement, and messages between commanders off from turn 3.

The four matches hold 36 talk steps with 98 talks and 106 consultations. The format is that of `ai-rules/`: a first line with `match` and `opening`, then one line for each step with its `changes`, and a `lines` table of text. The steps are:

- **`options`** has `change`, the options that change before a turn.
- **`talk`** has `mode` (`all`, `human_only` or `off`), `spoken` (for each seat `parameters`, `addressable`, `prompt`, `request`, `result`, and `refused` when the call failed), `limitDraws` and `evaluations` (the `overrides` and `subscriptions` of each seat). A `result` is `spoke` with the parsed `reply` and a `droppedCount`, or `silent` with a `reason`.
- **`consult`**, **`gather`** and **`turn`** are as in `ai-rules/`.
- **`drafts`** has the `seat` and its `actions`, each a `stage` or `cancel` with its result, and **`send`** has the drafts that became messages.
- **`losses`** and **`coup`** take units or hexes from a side, so that it falls.

The tables also include `side_messages`, `side_stances` and `side_agreements`, and `game_config` holds `ai_messages`, `side_agreement_options` and `side_agreement_limit_note_<seat>`.

The exporter replaces the reference's `Math.random` with a seeded one, and runs the talks of a round one after another, where the reference starts them together. Neither changes a prompt, because nothing is stored before the round closes. What the files do not cover: the time limit of a round, talks in every-turn mode, and battle talk.

The files hold no key, user name or machine path, and `ExportedTalkFileTests` searches them for one. To write the files again, make the compiled copy as described under `scenarios/`, set `TEMP` and `TMP` to a new folder, and run `node export-talk.cjs <output folder>` there with Node 24. It takes about two minutes. The reference logs refused arguments and failed calls on the error stream, which is expected. Two runs give the same manifest.

## `battle-match/`

Whole matches of the reference's AI commanders with tactical battles between their strategic turns, exported by `export-battle-match.cjs` (with the stand-in models in `battle-match-support.cjs` beside it) from the running reference. It is the sibling of `talk-rules/` and `battle-ai/`: it plays strategic consultations, talks and turns, and fights the battles that a turn offers in the order that a player's game plays them. A scripted model answers in place of OpenRouter, so no key, network or model is used, and the files hold no model id. The script plays three matches in a compiled copy of the reference at `v3.10.3` with Node 24:

- **`campaign`** (western Europe, four AI sides, fog on, 8 turns, every battle offered with the mode Random): on most turns the script moves units of one side onto a hex of another, so that the turn has a contest. Both parties are led by the stand-in model, which is busy in some battles, quiet in others, and leaves a battle by an exit in some.
- **`quiet-front`** (the Caribbean, three AI sides, fog off, every bonus off, 8 turns, mode Balanced): three contests, fought by the stand-in in the same ways.
- **`player`** (northern America, one human and one AI side, fog on, 6 turns): the script puts AI units on the human's hex twice, and the human fights the first hex that is offered both times. The human's drafts are legal rows made by the script.

**The order of a turn with a battle** was read at `v3.10.3` and is written in the script's header: `ready` returns `awaitingMeleeDecision` (with `aiOnlyBattleH3Index` in an observed match, or with the candidates for a human), `resolveMeleeIntercept` with `fight` finishes the turn without that hex's melee and returns `tacticalAutoStartH3Index`, the battle starts, the strategic talk and consultations of the new turn run while the battle is open and before its first beat, then the battle's own talk and consultations, its beats and its end. A battle is never offered in the last turn, so none is open when a match ends. `SWAP=1` plans the battle's first beat before the strategic round of the turn, for the check that only the callbacks of the battle's parties may differ. The stand-in models draw from sequences that depend on the order of the calls, so a swapped run diverges from the first changed call on and the check cannot be made with it yet.

The broadcast rows (`commander_propaganda`) carry the columns `scope` and `beat_number`, which tell a strategic broadcast from a battle's and give the beat. The format is that of `talk-rules/`: the first line of a match has `match` and `opening`, each later line has a `step` and its `changes`, and prompts, requests and talk replies are lists of places in `lines.jsonl.gz`. The tables are those of `talk-rules/` and `battle-ai/` and `ai_pending_orders`, which holds the plan that a battle's answer aims again. `ExportedBattleMatchFileTests` checks the totals. The steps are `talk`, `consult`, `gather` (with the `meet` that the script made), `turn` (with the `offer` and the hex that was `fought`), `start`, `beat`, `afterBeat` and `end`, with the fields of `talk-rules/` and `battle-ai/`. A step inside a battle has its `battle` id, and a strategic step of the turn that a battle opened has it too.

The script stops when the files lack any of these: 8 battles and 2 end reasons, 2 battles in which a party lost a unit and was consulted afterwards, 10 strategic prompts and 3 talk prompts that hold a battle note, a strategic consultation with a trigger that a battle caused, a battle of a human, and a battle answer that aims a stored plan again. The files hold 13 battles of 5 end reasons (elimination 2, exit 2, quiet 3, beat limit 4, the script's own limit 2), 2 of them the human's.

To write the files again, make the compiled copy as described under `scenarios/`, copy both scripts into it, set `TEMP` and `TMP` to a new folder, and run `node export-battle-match.cjs <output folder>` there with Node 24. It takes about three minutes, and two runs give the same manifest. `ONLY=player` runs one match and skips the coverage check. The reference logs refused tool arguments and telemetry on the error stream, which is expected.

## `recordings/agreements/`

The agreements that the AI commanders held in the two full-detail recordings, written by `extract-recorded-agreements.cjs` the same way as `recordings/operations/`: copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-agreements.cjs <output folder> fog-off=<copy> fog-on=<copy>` with Node 24. The extractor reads no prompt, reply or message. The files hold only the turn of each recorded state, and the kind, two sides, first and last turn and status of each agreement. They hold no number, term, reason, intent or zone.

Each file is gzip-compressed JSON lines, one for each recorded state (24 for `fog-off`, 23 for `fog-on`), in order. Most turns have two states: one at the start and one after the talks. `args` is `{"turn": n}`, and `result` is a list of `{kind, seat, counterpart, startTurn, endTurn, status}`. The orders prompts of a turn were written after its talks, so they match the last state of the turn. `RecordedAgreementsFileTests` checks the totals.

## `recordings/operations/`

The operations that the AI commanders stored in the two full-detail recordings, written by `extract-recorded-operations.cjs` the same way as `recordings/`: copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-operations.cjs <output folder> fog-off=<copy> fog-on=<copy>` in a compiled copy of the reference, which holds `h3-js`. The files hold only units, ships, hexes, turns and stages. They hold no prompt, reply, message, posture, agreement or campaign target.

Each file is gzip-compressed JSON lines, one for each resolved turn (14 for `fog-off`, 13 for `fog-on`). `args` is `{"turn": n}`, and `result` has `before` and `after` (`[seat, operations]`, where an operation has `id`, `method`, `purpose`, `phase`, `source`, `objective`, `muster`, `landing`, `units`, `carriers`, `launchedTurn`, `phaseTurn`, `minGroundUnits`, `sailWatch` and `landingRepicked`), `ordersBefore` and `ordersAfter` (`[unit, type, hex, engagement]` of the units that an operation uses) and `cargoBefore` and `cargoAfter` (`[unit, ship]`). `RecordedOperationsFileTests` checks the totals.

## `recordings/replay/`

What the replay of an Electron recording reads, written by `extract-recorded-replay.cjs` from the same two recordings: copy the two `.agentwars` files into a scratch folder and run `node extract-recorded-replay.cjs <output folder> fog-off=<copy> fog-on=<copy>` with Node 24. Two runs give the same hashes.

The exporter reads only the record types `view_snapshot`, `resolution_view`, `match_started` and `state`, and from the state frames only the tables `units`, `res_s_control` and `res_s_infrastructure`. It reads no prompt, reply or message. Nicknames, area names, country names and model names are left out, not emptied.

Before it writes anything, it walks every value of its output. Every property name must be on a fixed list, and every string must be an H3 index, a unit ID, a seat ID, a map ID, a home ID of the global map, an area code or a word of a fixed list of enum texts. Otherwise it throws, naming the property and the turn but never the value. `node extract-recorded-replay.cjs --self-check` tests that rule on built-in samples.

Each file is gzip-compressed JSON lines of `{ args: [kind, turn, position], result }`, where `position` numbers the rows of a kind in file order. `fog-off` holds 15 turns and `fog-on` 14, and each file is about 200 KB. The kinds:

- **`view`** is a snapshot cut to the members that `AgentWars.Core/Recordings` reads.
- **`resolution`** is a result cut to the members of the playback, plus the hex lists that decide Electron's stages (`airStrikeHexes`, `airStrikeCasualtyHexes`, `rangedCombatHexes`, `rangedCasualtyHexes`, `meleeCombatHexes`, `meleeCasualtyHexes`, `combatHexes` and `casualtyHexes`).
- **`expected`** is read from the first state frame of the turn, or the newest for the last turn, so it does not depend on the snapshots. It has `units` (`[id, owner, hex]`), `control` (`[hex, owner]`) and `infrastructure` (`[hex, urban, airports, seaports, fortified]`).

`RecordedReplayFileTests` checks the turns and that no text is in the files, and `RecordedReplayTests` compares both matches with what the port reads on every turn.
