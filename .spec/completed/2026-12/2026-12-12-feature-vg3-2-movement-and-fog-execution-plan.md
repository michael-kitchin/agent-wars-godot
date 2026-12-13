# Execution Plan: Movement, Fog and Production

## Goal

Deliver Milestone G3.2 of `doc/devleopment-plan-godot-v2.md`: standing orders, routes, terrain, fog for each seat, control, production, caps, credits, fortifications and mercenaries. At the end, the host plays a real `MatchState` on a real map, each client gets only its seat's view, and the stub game is gone.

Read the decisions log (`.spec/completed/2026-12/2026-12-12-feature-vg3-2-movement-and-fog-decisions.md`) first. Its `User` rows are binding, and so are the `User` rows of the earlier logs in `.spec/completed/2026-12/`.

| Phase | Result | Depends on |
|---|---|---|
| 1 | Movement, route, production and whole-turn results exported from the running reference | Nothing |
| 2 | Small extracts of the two recorded matches, one with fog, and the documents that said three matches were needed | 1 |
| 3 | Movement traits and sea access on every strategic hex | 1 |
| 4 | Where a unit can go in one turn | 2, 3 |
| 5 | Routes over several turns | 4 |
| 6 | The match state holds orders, production, credits, hires and intel | Nothing |
| 7 | Fog: what each seat sees and remembers | 1, 2, 6 |
| 8 | Standing orders | 2, 5, 7 |
| 9 | What a hex can build, and edits to its queue | 3, 6 |
| 10 | Control and production at the end of a turn | 1, 2, 7, 9 |
| 11 | Mercenaries, and the rest of a knockout | 7, 8, 10 |
| 12 | A whole turn, equal to the reference | 1, 2, 8, 10, 11 |
| 13 | Seat edits, and the view a seat may see | 2, 12 |
| 14 | The host plays the real match, and the stub is deleted | 13 |
| 15 | The console runner plays a real map, in one process and in two | 14 |
| 16 | Remaining documents | All |

### What This Milestone Doesn't Change

**No unit fights yet.** Enemy units can stand on one hex, and nothing happens to them until G3.3. Control doesn't change on a shared hex, so this is safe. Say so in the documents.

**The working tree has a change that isn't ours.** `agent-wars-godot.code-workspace` shows as modified. Never stage, edit or revert it.

### Out of Scope

Don't build these, and don't leave empty versions of them.

| Reference code | Why it waits |
|---|---|
| Missiles, air strikes, drops, ferries, ranged fire, head-on contact, melee, rubble, `destroyAirUnitsWithInvalidBase` | Combat and air power, G3.3 |
| Automatic fire from standing orders: `appendNearestLegalEngagement`, `engageRange`, `engageEnRoute`, the ranged part of `pursue` | G3.3 |
| Weather that slows movement, and the tech bonus that doubles mercenary prices | G3.3. The payroll core takes each unit's upkeep as input, so the bonus can be added later |
| Cargo, embarking, loaded ships, `prepareNeutralTransportsForTurn`, `DISMISS_REASON_EMBARKED` and `DISMISS_REASON_SHIP_CARGO` | G3.4 |
| The tempo rule, `readHoldAutomaticFireAgainstSeatIds`, `moveDefendPostsToExplicitMoveDestinations`, new contact lists, operations, the AI tool texts, `check_distance` | The AI, G3.5 |
| Previews, tooltips, the client's labels, estimates such as `estimateTurnsToCompleteQueuedProduction` | The client, G4. The one plain unit label that refusal texts need is in Phase 12 |
| Pause on disconnect, views for a knocked-out human who watches every side | `doc/multiplayer-v1.md` gives their milestones |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. **The C# in this plan leaves comments out only to save space. Copied without them, it breaks the rule.**
2. Run everything from the repository root, and do the phases in order. Commit only if your run's instructions permit it, one commit per phase, after its **Verify** section passes. Stage by file name, never with `git add -A` or `git commit -a`.
3. Never put phase numbers or other labels from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G3.2 out of code, comments and configuration.
4. A `GameMap` is an immutable value that its user receives as a parameter. Add no static field that holds a map, a match, a seat list or a cache of either.
5. **Every seat is a peer.** No code may assume one human seat, a number of sides, or that a match has an AI seat. A rule may ask for a seat's kind in two places only: the default of `AvoidsEnemies` (Phase 8) and the reference seed text (Phase 11).
6. `AgentWars.Core` never references Godot, and only `AgentWars.Core/Geometry` uses the H3 library.
7. Log as rule 2 says: one `GameLog.Debug` line for each public method that does work, `GameLog.Trace` for one that only reads, and `GameLog.Error` with the exception where one is caught. Properties, constructors, operators and `ToString` don't log. Never log once per hex or cell: inside loops, call private or internal helpers that don't log, such as `HexGrid.DiskCells`.
8. Build with no warnings. Don't suppress one to get a clean build, and don't use the null-forgiving `!`.
9. Keep files at 600 lines or fewer and methods at six parameters or fewer. A record with more than six members uses `required` init properties.
10. Where a step gives an order, use that exact order. Sort text with `StringComparer.Ordinal`. A `Dictionary`, `FrozenDictionary` or `HashSet` has no order, so never let the order of one reach a result. **`SeatId` and `Owner` don't implement `IComparable`**, so an `ImmutableSortedDictionary` or `ImmutableSortedSet` keyed by either throws when it gets a second key. Use a `Dictionary`, `FrozenDictionary` or `IReadOnlyDictionary` for them, and go through seats in `state.Seats` order, never in the order of the dictionary. `HexCell`, `UnitId` and `UnitType` compare, so those may key sorted collections.
11. **`UnitId` compares by number, so `a1-i2` comes before `a1-i10`. The reference sorts unit IDs as text, which puts `a1-i10` first.** Where this plan says *text order*, sort by `ToString()` with `StringComparer.Ordinal`.
12. A record that holds an `ImmutableArray` or a dictionary doesn't compare by content. Tests compare the parts, not whole states.
13. Never change a golden value, an extract, or an expected value taken from a reference test, and never leave a case out to make a test pass. A difference you can't explain is a bug in the port. The user allows a difference that is explained and harmless: keep it only when you can name its cause and show that it changes no outcome. Then write it in `doc/combat-rules-v4.md` and the decisions log, and give the test a named exception for that one case. If you can't explain it, stop and report it.
14. The reference clone is `../agent-wars-public`. It is read-only, and its working tree is **newer than the tag**. Always read it with `git -C ../agent-wars-public show v3.10.3:<path>`. Paths below that start with `src/` are reference paths.
15. When a phase names a reference test file, port its cases with the same meaning. Many of these files have no `test(...)` calls: each block of asserts is a case. Replace `'human'` and `'opponent'` with seat IDs. Skip only the cases the phase lists, or ones whose code is out of scope, and name those in your report.
16. Run only the tests each phase names. The final review runs the full suites.
17. Keep temporary files in a new folder of your own in your scratchpad. Below, `$SCRATCH` is that folder.
18. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase before you commit. Add the table with the first phase, in the layout of the G3.1 one. Name rows by what they build, and leave the hours blank.
19. If the code must differ from this plan, make the change, then log it as a decision.
20. When a phase makes a statement in `doc/`, `AGENTS.md` or `README.md` wrong, correct it in the same phase. This includes the row of **Ported So Far** in `doc/combat-rules-v4.md` for the rules you ported. Phase 16 only checks the whole set.

## Facts Checked While Planning

Both scripts below were run several times, the last time while this plan was reviewed, and gave the checksums in Phases 1 and 2. Trust these.

- **The reference's rules run under plain Node,** so it can play whole turns and report every result. Two runs of the exporter gave the same checksums.
- **The exported matches reach no combat.** The exporter stops with an error when a turn draws a random number for anything but fortifications and mercenaries, or when a unit is lost. So their results need nothing from G3.3.
- **The two recorded matches check this milestone's rules although they are full of combat.** Both are global matches of four AI sides. One has fog off and 14 resolved turns, the other has fog on and 13. The extracts hold what stood where after combat and movement. A throwaway script loaded each of the 27 turns into the reference's own functions and got the recorded result every time. If the port disagrees with an extract, the port is wrong.

  | Checked against the reference's own functions | Fog off | Fog on |
  |---|---|---|
  | Moves that are legal (air and carried units left out) | 818 of 818 | 809 of 809 |
  | March routes that are the same | 745 of 745 | 692 of 692 |
  | Control changes | 165 | 146 |
  | New units with their IDs, hired ones included | 237 | 330 |
  | Hires among them | 79 | 84 |
  | Hex intel and unit intel rows after the turns | None | 7425 and 850 |
  | Units of other owners in the seats' views | None | 671, in 52 views |

  Build queues, stored points, fortified cells and credits are the same too. No hex was fortified in the match with fog.
- **Fog decides many of the recorded routes.** Of the 692 march routes with fog on, 192 come out different when the seat knows every unit instead of only those in sight. So the test fails if a hidden enemy changes a route.
- **Weather slowed some armor in both matches.** It changes where a turn of a route ends, and not the route's hexes. Weather comes in G3.3, so compare the hexes of a recorded route and never its turns.
- **Neither recorded match has a pursuit, a desertion, a rehire or a dismissal.** The exported matches and ported tests cover those.
- **The reference resolves its human first, then the AI seats in number order.** That is the seat order of every exported and recorded match, so the port resolves seats in `state.Seats` order.

### What Each Check Covers

| Rule | Exported results (`strategic-rules/`) | Recorded matches (`recordings/`) | Ported tests |
|---|---|---|---|
| Terrain flags, sea access | All 24 maps | None | Yes |
| One-turn moves, routes | 3 maps | Global, with enemy avoidance, 27 turns, 13 of them under fog | Yes |
| Standing orders | 3 matches | Marches only | Yes |
| Pursuit | 2 matches, one with fog | None | Yes |
| Fog and intel | 2 matches, 14 turns each | 13 turns, four seats | Yes |
| Control, production, caps, fortifications, credits | 40 single passes on two maps, 3 matches | 27 turns. Fortifications only with fog off | Yes |
| Mercenaries | 3 matches | Hires and upkeep, 27 turns | Yes |
| What a seat's view holds | None | 52 views under fog | New tests |
| Regional maps | Western Europe, Northern America | None | Not applicable |
| A human seat | All 3 matches | None | Yes |
| Several human seats, five or six sides | None, the reference can't play them | None | New tests |

**The second recording makes no exported result unnecessary.** It covers the same rules as the exported global match with fog, but only that match has a pursuit under fog, a human seat on the global map, refused edits there, and turns that can be played from start to end because no unit fights. The random passes cover pauses, caps and contested hexes that a recording doesn't report. Keep all five files.

**Combat limits the recordings.** A recorded turn can't be played from its start, because units die between the orders and the new control. So the tests join it at two places: while the seats plan, and after combat and movement. Only the exported matches check a turn as one piece until G3.3.

---

## Phase 1: Golden Results for Movement, Production and Whole Turns

### Steps

1. Create `reference/strategic-rules/export-strategic-rules.cjs` with exactly this text:

```js
// Exports the reference's movement, route, production and turn results. Run it in a compiled copy of the reference at its tag.
// Usage: node export-strategic-rules.cjs <output folder>
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const { withTempGameDb } = from('main/testSupport/withTempGameDb');
const { getGameState, getGameStateForPlayer } = from('main/gameDb');
const { buildLatLngCoordinateMap } = from('main/mapData');
const { executePlanRoute } = from('main/tools/pathfinding');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const { executeStandingOrderActionForPlayer } = from('main/tools/standingOrdersCore');
const { buildUnconsultedCommanderOrders } = from('main/openRouter/commanderReadyGather');
const { ready, submitOrders } = from('main/gameActions/gameActionsCore');
const queues = from('main/gameActions/buildQueue');
const { executePlaceHireOrder, executeRemoveHireOrder } = from('main/gameActions/hireOrders');
const { executeDismissMercenary } = from('main/gameActions/dismissMercenary');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const control = from('main/gameActions/controlAndProduction');
const { createSeededRng } = from('main/seededRng');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { strategicTerrainFlagsFor } = from('shared/strategicTerrainFlags');
const { hasSeaAccess } = from('shared/seaAccess');
const { getScenarioHomeRegionHexes, listScenarioHomeRegions } = from('main/regionScenario');
const { REGIONAL_RULES_BY_ID } = from('shared/regionalRulesCatalog');
const { gridDisk, gridDistance } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

const GLOBAL_HOMES = ['Northern America', 'Australia and New Zealand', 'Eastern Asia', 'Southern Africa'];
const SEED = 12345;
const HUMAN = 'human';
const ALLOWED_DRAWS = new Set(['fortificationPlacement', 'mercenaryOrder']);
const UNIT_TYPES = ['infantry', 'armor', 'naval'];
const output = process.argv[2];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const sha256 = (text) => crypto.createHash('sha256').update(text, 'utf8').digest('hex');

/** Starts one match in a temporary database and returns what `read` returns. */
function start(match, read) {
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: null, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const seats = match.homes.map((home, index) =>
    match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home });
  let result;
  withTempGameDb('aw-rules-', () => { result = read(); }, {
    reset: { gameMapId: match.mapId, seats, gameSeed: SEED, gameSize: match.size, fogOfWarEnabled: match.fog },
  });
  return result;
}

/** Takes every `step`-th item, so that a sample covers the whole list and never changes between runs. */
const sample = (items, count) => items.filter((_, index) => index % Math.max(1, Math.floor(items.length / count)) === 0);

/** Reads the flags that the loaded map gives to strategic hexes. */
function readTerrain() {
  const hexes = all('SELECT h3_index, terrain, terrain_kind FROM hexes ORDER BY h3_index');
  const terrain = new Map(hexes.map((row) => [row.h3_index, { terrain: row.terrain, terrainKind: row.terrain_kind }]));
  const cells = hexes.map((row) => row.h3_index);
  const flagged = (name) => cells.filter((cell) => strategicTerrainFlagsFor(cell)[name]);
  return {
    rugged: flagged('rugged'), arctic: flagged('arctic'), city: flagged('city'),
    seaAccess: cells.filter((cell) => hasSeaAccess(cell, (other) => terrain.get(other))),
  };
}

/** Puts one unit of each type on sampled hexes and reads its one-turn destinations and its routes. */
function readMoves(mapId) {
  const destinations = [];
  const routes = [];
  const base = getGameState();
  const cells = base.hexes.map((hex) => hex.h3Index).sort(byText);
  const { latLngByH3, resolveToH3 } = buildLatLngCoordinateMap(cells);
  for (const unitType of UNIT_TYPES) {
    for (const cell of sample(cells, 60)) {
      const unit = { id: 'probe', player: HUMAN, unitType, h3Index: cell };
      const state = { ...base, units: [unit] };
      destinations.push({ args: [mapId, unitType, cell], result: getValidDestinations(unit, state).sort(byText) });
    }
    for (const [index, cell] of sample(cells, 24).entries()) {
      for (const target of sample(cells, 12).map((_, at, list) => list[(at + index) % list.length])) {
        const state = { ...base, units: [{ id: 'probe', player: HUMAN, unitType, h3Index: cell }] };
        const route = executePlanRoute('probe', latLngByH3.get(target), { avoidEnemies: false }, state, latLngByH3, resolveToH3);
        const result = route.status !== 'ok' ? { error: route.error } : {
          cells: route.pathH3Indexes, turns: route.turnsRequired, next: route.orderToH3, warnings: route.warnings,
          ends: route.path.map((turn) => resolveToH3(turn.endHex[0], turn.endHex[1])),
        };
        routes.push({ args: [mapId, unitType, cell, target], result });
      }
    }
  }
  return { destinations, routes };
}

/** Reads everything this milestone's rules can change, in a fixed order. */
function readTurn(resolveToH3) {
  const cell = (pair) => resolveToH3(pair[0], pair[1]);
  return {
    turn: all('SELECT turn_number FROM turn_state')[0].turn_number,
    units: all('SELECT id, player, h3_index, display_order, formed_turn, is_mercenary FROM units ORDER BY rowid')
      .map((row) => Object.values(row)),
    control: all('SELECT h3_index, controller_player_id FROM res_s_control WHERE controller_player_id IS NOT NULL ORDER BY h3_index')
      .map((row) => Object.values(row)),
    queues: all('SELECT h3_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index')
      .map((row) => Object.values(row)),
    progress: all(`SELECT h3_index, stored_points, keep_building, keep_building_unit_type FROM res_s_build_progress
      WHERE stored_points > 0 OR keep_building = 1 ORDER BY h3_index`).map((row) => Object.values(row)),
    fortified: all('SELECT h3_index, fortified_count FROM res_s_infrastructure WHERE fortified_count > 0 ORDER BY h3_index')
      .map((row) => Object.values(row)),
    fortifiedCells: all("SELECT h3_index FROM res_t_feature_overrides WHERE is_fortified = 1 ORDER BY h3_index")
      .map((row) => row.h3_index),
    credits: all('SELECT player_id, credits FROM res_s_treasury ORDER BY player_id').map((row) => Object.values(row)),
    hexIntel: all(`SELECT player_id, h3_index, seen_state, last_seen_turn FROM player_hex_intel
      WHERE seen_state <> 'unexplored' ORDER BY player_id, h3_index`).map((row) => Object.values(row)),
    unitIntel: all(`SELECT player_id, enemy_unit_id, last_known_h3_index, intel_state, last_seen_turn, stale_until_turn
      FROM player_unit_intel ORDER BY player_id, enemy_unit_id`).map((row) => Object.values(row)),
    standingOrders: all('SELECT * FROM standing_orders ORDER BY player_id, unit_id').map((row) => {
      const params = JSON.parse(row.params);
      const route = row.computed_route ? JSON.parse(row.computed_route) : {};
      return {
        owner: row.player_id, unit: row.unit_id, type: row.order_type, status: row.status, created: row.created_turn,
        origin: cell(JSON.parse(row.origin_hex)),
        target: params.destination ? cell(params.destination) : params.defendHex ? cell(params.defendHex) : params.targetUnitId ?? null,
        waypoints: params.waypoints?.map(cell) ?? [], avoidEnemies: params.avoidEnemies ?? null,
        waypointIndex: params.waypointIndex ?? route.waypointIndex ?? 0,
        turnsRemaining: route.turnsRemaining ?? null, nextMove: route.nextMoveHex ? cell(route.nextMoveHex) : null,
      };
    }),
  };
}

/**
 * Puts units on a few hexes at random, with random queues and points, and reads what one control pass and one production
 * pass do. Combat has no part in either pass, so hexes that two sides share can be covered here.
 */
function readPass(match, number) {
  const random = createSeededRng(SEED + number);
  const pick = (items) => items[Math.floor(random() * items.length)];
  const { resolveToH3 } = buildLatLngCoordinateMap(getGameState().hexes.map((hex) => hex.h3Index));
  const seats = all('SELECT seat_id, home_region FROM seats ORDER BY seat_order');
  const homes = seats.flatMap((seat) => getScenarioHomeRegionHexes(seat.home_region)).sort(byText);
  const busy = Array.from({ length: 12 }, () => pick(homes));
  for (const seat of seats) {
    for (let count = 0; count < 14; count += 1) {
      createStrategicUnit({ owner: seat.seat_id, unitType: pick(['infantry', 'infantry', 'armor', 'naval', 'air']),
        h3Index: pick(busy), turnNumber: 0, isMercenary: random() < 0.2 });
    }
  }
  for (const unit of all('SELECT id FROM units ORDER BY id')) {
    gameDbOps.run('UPDATE units SET h3_index = ? WHERE id = ?', [pick(random() < 0.7 ? busy : homes), unit.id]);
    if (random() < 0.15) gameDbOps.run('UPDATE units SET player = ?, is_mercenary = 0 WHERE id = ?', ['neutral', unit.id]);
  }
  const types = ['infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits'];
  for (const hex of new Set(busy.concat(Array.from({ length: 12 }, () => pick(homes))))) {
    const length = Math.floor(random() * 4);
    for (let index = 0; index < length; index += 1) {
      gameDbOps.run('INSERT INTO res_s_build_queue (h3_index, queue_index, unit_type, remaining_count) VALUES (?, ?, ?, ?)',
        [hex, index, pick(types), 1 + Math.floor(random() * 4)]);
    }
    const keep = random() < 0.5 ? 1 : 0;
    gameDbOps.run('INSERT OR REPLACE INTO res_s_build_progress (h3_index, stored_points, keep_building, keep_building_unit_type) VALUES (?, ?, ?, ?)',
      [hex, Math.floor(random() * 150), keep, keep ? pick(types) : null]);
  }
  const traversed = new Map(seats.map((seat) => [seat.seat_id, new Set(Array.from({ length: 6 }, () => pick(homes)))]));
  traversed.set('neutral', new Set([pick(homes)]));
  const before = readTurn(resolveToH3);
  const transitions = control.resolveStrategicControlAfterCombatAndMovement(traversed).map((row) => Object.values(row)).sort((a, b) => byText(a[0], b[0]));
  const summary = control.processProductionAfterControlResolution();
  const perSeat = (values) => [...values].sort((a, b) => byText(a[0], b[0]));
  return {
    traversed: [...traversed].map(([owner, hexes]) => [owner, [...hexes].sort(byText)]), before, transitions, after: readTurn(resolveToH3),
    deployed: perSeat(summary.deployedByPlayer), capsReached: perSeat(summary.capReachedByPlayer),
    fortificationsBuilt: perSeat(summary.fortificationsBuiltByPlayer), creditsAdded: perSeat(summary.creditsAddedByPlayer),
    paused: perSeat(summary.newlyPausedQueuesByPlayer),
  };
}

/** Plays one match from scripted edits and records each planning phase's edits and the state that follows. */
function playMatch(match) {
  const cells = getGameState().hexes.map((hex) => hex.h3Index).sort(byText);
  const { latLngByH3, resolveToH3 } = buildLatLngCoordinateMap(cells);
  const seats = all('SELECT seat_id, home_region FROM seats ORDER BY seat_order');
  const turns = [];
  let edits;
  const perspective = (seat) => getGameStateForPlayer(seat, { maskUnexploredTerrain: false });
  const record = (seat, edit, outcome) => {
    const reason = outcome.reason ?? outcome.error ?? null;
    edits.push({ seat, ...edit, ...(reason ? { refused: reason } : {}) });
    return reason === null;
  };
  const assign = (seat, unit, type, rest) => {
    const order = { type };
    if (rest.destination) order.destination = latLngByH3.get(rest.destination);
    if (rest.defendHex) order.defendHex = latLngByH3.get(rest.defendHex);
    if (rest.waypoints) order.waypoints = rest.waypoints.map((cell) => latLngByH3.get(cell));
    if (rest.targetUnitId) order.targetUnitId = rest.targetUnitId;
    return record(seat, { edit: 'assignOrder', unit: unit.id, type, ...rest },
      executeStandingOrderActionForPlayer(seat, 'assign_order', { unitId: unit.id, order }, perspective(seat), latLngByH3, resolveToH3));
  };
  const cancel = (seat, unitId) => record(seat, { edit: 'cancelOrder', unit: unitId },
    executeStandingOrderActionForPlayer(seat, 'cancel_order', { unitId }, perspective(seat), latLngByH3, resolveToH3));
  const template = (seat, hex, entries) => {
    const result = queues.executeApplyBuildQueueTemplateToHexes([hex], entries, seat);
    record(seat, { edit: 'setQueue', hex, entries }, { reason: result.reason ?? result.skipped?.[0]?.reason });
  };
  const keepBuilding = (seat, hex, on) => {
    const result = queues.executeSetHexesKeepBuilding([hex], on, seat);
    record(seat, { edit: 'keepBuilding', hex, on }, { reason: result.reason ?? result.skipped?.[0]?.reason });
  };
  const hire = (seat, request) => record(seat, { edit: 'hire', ...request }, executePlaceHireOrder(seat, request));
  const apart = (left, right) => {
    try { return gridDistance(left, right); } catch { return Number.POSITIVE_INFINITY; }
  };
  const near = (cell, range) => gridDisk(cell, range).filter((other) => latLngByH3.has(other)).sort(byText);

  // A mercenary that leaves turns Neutral and would fight any unit on its hex, so each seat hires one unit in each of
  // three cities, and its other units keep away from them.
  const hiringCities = new Map();
  const hiringCitiesOf = (seatId, cities) => {
    if (!hiringCities.has(seatId)) {
      const taken = all('SELECT DISTINCT h3_index FROM units').map((row) => row.h3_index);
      const chosen = [];
      for (let count = 0; count < 3; count += 1) {
        const room = (city) => Math.min(...taken.concat(chosen).map((cell) => apart(city, cell)));
        const [best] = cities.slice().sort((a, b) => room(b) - room(a) || byText(a, b));
        if (best && room(best) > 1) chosen.push(best);
      }
      hiringCities.set(seatId, chosen);
    }
    return hiringCities.get(seatId);
  };

  /** Orders that reach every standing order type, each type of unit and some refusals. */
  const order = (seat, turn, moves) => {
    const home = getScenarioHomeRegionHexes(seat.home_region).slice().sort(byText);
    const cities = all('SELECT h3_index, urban_hex_count FROM res_s_infrastructure WHERE urban_hex_count >= 25 ORDER BY urban_hex_count DESC, h3_index')
      .filter((row) => home.includes(row.h3_index)).map((row) => row.h3_index);
    const hiring = hiringCitiesOf(seat.seat_id, cities);
    const clear = (cell) => hiring.every((city) => apart(cell, city) > 1);
    const builders = cities.filter((city) => clear(city));
    const units = all('SELECT id, unit_type, h3_index, is_mercenary FROM units WHERE player = ? ORDER BY id', [seat.seat_id]);
    const enemies = perspective(seat.seat_id).units.filter((unit) => unit.player !== seat.seat_id).sort((a, b) => byText(a.id, b.id));
    for (const [index, unit] of units.entries()) {
      if (unit.is_mercenary === 1) {
        if (turn === 9) record(seat.seat_id, { edit: 'dismiss', unit: unit.id }, executeDismissMercenary(seat.seat_id, unit.id));
        continue;
      }
      const around = (unit.unit_type === 'naval' ? near(unit.h3_index, 4) : home.concat(near(unit.h3_index, 2)))
        .filter(clear);
      const pick = (at) => around[(index * 7 + at * 5 + turn) % around.length];
      const choice = (index + turn) % 12;
      // Ships and aircraft shoot on their own when they defend or patrol, and these matches must not reach combat.
      const quiet = unit.unit_type === 'air' || (unit.unit_type === 'naval' && turn > 4);
      if (choice === 0) assign(seat.seat_id, unit, 'march', { destination: pick(1) });
      if (choice === 1 && !quiet) assign(seat.seat_id, unit, 'defend', index % 2 ? {} : { defendHex: pick(2) });
      if (choice === 2 && !quiet) assign(seat.seat_id, unit, 'patrol', { waypoints: [pick(3), pick(4), unit.h3_index] });
      if (choice === 3 || (quiet && (choice === 1 || choice === 2))) assign(seat.seat_id, unit, 'hold_fire', {});
      if (choice === 4 && turn % 3 === 0) cancel(seat.seat_id, unit.id);
      const target = enemies.find((enemy) => enemy.player !== 'neutral' && apart(enemy.h3Index, unit.h3_index) > 14);
      if (choice === 5 && target && turn > match.turns - 5 && (match.fog || seat.seat_id === HUMAN)) assign(seat.seat_id, unit, 'pursue', { targetUnitId: target.id });
      if (choice === 6 && unit.unit_type !== 'air' && unit.unit_type !== 'missile') {
        const options = getValidDestinations({ id: unit.id, h3Index: unit.h3_index, unitType: unit.unit_type }, perspective(seat.seat_id))
          .filter(clear);
        if (options.length === 0) continue;
        moves.push({ unitId: unit.id, toH3Index: options.sort(byText)[(index + turn) % options.length] });
      }
    }
    const lists = [
      [{ unitType: 'credits', count: seat.seat_id === HUMAN ? 2 : 99 }],
      [{ unitType: 'fortification', count: 2 }, { unitType: 'infantry', count: 1 }, { unitType: 'armor', count: 2 }],
      [{ unitType: 'infantry', count: 2 }, { unitType: 'naval', count: 1 }],
      [{ unitType: 'naval', count: 1 }, { unitType: 'air', count: 1 }, { unitType: 'credits', count: 5 }],
      [{ unitType: 'missile', count: 1 }, { unitType: 'armor', count: 1 }],
    ];
    if (turn === 1) for (const [index, hex] of builders.slice(0, 8).entries()) template(seat.seat_id, hex, lists[index % lists.length]);
    if (turn === 2) for (const hex of builders.slice(1, 5)) keepBuilding(seat.seat_id, hex, true);
    if (turn === 6 && builders[1]) keepBuilding(seat.seat_id, builders[1], false);
    if (turn === 7 && builders[0]) template(seat.seat_id, builders[0], [{ unitType: 'infantry', count: 3 }]);
    if (turn >= 4 && turn <= 6 && hiring.length > 0) {
      const taken = new Set(units.map((unit) => unit.h3_index));
      const city = hiring[(turn - 4) % hiring.length];
      if (!taken.has(city)) hire(seat.seat_id, { kind: 'raise', h3Index: city, unitType: turn === 5 ? 'armor' : 'infantry', count: 1 });
      hire(seat.seat_id, { kind: 'raise', h3Index: city, unitType: 'armor', count: 99 });
    }
    if (turn === 12) {
      for (const city of hiring.slice(0, 1)) hire(seat.seat_id, { kind: 'raise', h3Index: city, unitType: 'infantry', count: 1 });
      const [last] = all('SELECT id FROM res_s_hire_orders WHERE player_id = ? ORDER BY id DESC LIMIT 1', [seat.seat_id]);
      if (last) record(seat.seat_id, { edit: 'removeHire' }, executeRemoveHireOrder(seat.seat_id, last.id));
    }
    for (const unit of enemies.filter((enemy) => enemy.player === 'neutral').slice(0, 2)) hire(seat.seat_id, { kind: 'rehire', unitId: unit.id });
  };

  const opening = readTurn(resolveToH3);
  for (let turn = 1; turn <= match.turns; turn += 1) {
    edits = [];
    const moves = [];
    const idsBefore = all('SELECT id FROM units').map((row) => row.id);
    const aiOrders = new Map();
    for (const seat of seats) {
      const seatMoves = [];
      order(seat, turn, seatMoves);
      moves.push(...seatMoves.map((move) => [seat.seat_id, move.unitId, move.toH3Index]));
      if (seat.seat_id === HUMAN) {
        const result = submitOrders({ orders: seatMoves });
        if (!result.success) throw new Error(`The reference refused the scripted moves: ${result.reason}`);
        continue;
      }
      const generated = buildUnconsultedCommanderOrders(seat.seat_id, perspective(seat.seat_id));
      const explicit = new Set(seatMoves.map((move) => move.unitId));
      const movementOrders = generated.movementOrders.filter((move) => !explicit.has(move.unitId)).concat(seatMoves);
      aiOrders.set(seat.seat_id, { ...generated, movementOrders });
    }
    const { result, log } = captureRandomDraws(() => ready(aiOrders));
    if (!result.success || result.awaitingMeleeDecision) throw new Error(`Turn ${turn} did not finish: ${JSON.stringify(result).slice(0, 300)}`);
    const streams = log.draws.map(([stream]) => log.streams[stream].purpose);
    const other = streams.find((purpose) => !ALLOWED_DRAWS.has(purpose));
    if (other) throw new Error(`${match.mapId} turn ${turn} drew a random number for ${other}`);
    const left = new Set(all('SELECT id FROM units').map((row) => row.id));
    const lost = idsBefore.filter((id) => !left.has(id));
    if (lost.length > 0) throw new Error(`${match.mapId} turn ${turn} lost units: ${lost.join(', ')}`);
    turns.push({ edits, moves, after: readTurn(resolveToH3) });
  }
  return { seats: seats.map((seat) => seat.seat_id), opening, turns };
}

/** Writes one golden file and returns its manifest entry. */
function write(name, cases) {
  const text = cases.map((entry) => `${JSON.stringify(entry)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: cases.length, sha256: sha256(text) };
}

/** Every map once, with its first two homes, in the order the scenario export uses. */
function everyMap() {
  let globalHomes;
  withTempGameDb('aw-rules-', () => { globalHomes = listScenarioHomeRegions(); });
  return ['global', ...Object.keys(REGIONAL_RULES_BY_ID).sort()].map((mapId) => {
    const manifest = path.join('data', 'generated', 'regions', mapId, 'region_manifest.json');
    const ids = mapId === 'global' ? globalHomes
      : JSON.parse(fs.readFileSync(manifest, 'utf8')).side_groups.map((group) => group.id);
    return { mapId, homes: ids.slice(0, 2), kinds: ['human', 'ai'], size: 'small', fog: false };
  });
}

/** Matches whose homes are far enough apart that the scripted orders never cause combat. */
const MATCHES = [
  { mapId: 'global', homes: GLOBAL_HOMES, kinds: ['human', 'ai', 'ai', 'ai'], size: 'small', fog: true, turns: 14 },
  { mapId: 'northern_america', homes: ['northeast_quebec_maritimes', 'pacific_british_columbia'], kinds: ['human', 'ai'], size: 'small', fog: true, turns: 14 },
  { mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'], size: 'small', fog: false, turns: 9 },
];
const MAPS_WITH_MOVES = new Set(['global', 'western_europe', 'northern_america']);

const terrain = [];
const destinations = [];
const routes = [];
for (const match of everyMap()) {
  terrain.push({ args: [match.mapId], result: start(match, readTerrain) });
  if (!MAPS_WITH_MOVES.has(match.mapId)) continue;
  const moves = start(match, () => readMoves(match.mapId));
  destinations.push(...moves.destinations);
  routes.push(...moves.routes);
}
const matches = MATCHES.map((match) => ({ args: [match, SEED], result: start(match, () => playMatch(match)) }));
const PASS_MATCHES = [
  { mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'], kinds: ['human', 'ai', 'ai'], size: 'small', fog: false },
  { mapId: 'global', homes: GLOBAL_HOMES, kinds: ['human', 'ai', 'ai', 'ai'], size: 'small', fog: false },
];
const passes = PASS_MATCHES.flatMap((match) => Array.from({ length: 20 }, (_, number) =>
  ({ args: [match, SEED, number], result: start(match, () => readPass(match, number)) })));
fs.mkdirSync(output, { recursive: true });
const files = {
  terrain: write('terrain', terrain), destinations: write('destinations', destinations),
  routes: write('routes', routes), passes: write('passes', passes), matches: write('matches', matches),
};
const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
```

2. Save this script in your scratchpad and run it in Git Bash from the repository root. It is the one that built `reference/scenarios/`, with another exporter. It only reads the reference clone. Never run `npm`, a build or a test inside the clone. It downloads one file, the SQLite module for Node, at a fixed version. If its checksum doesn't match, the script stops before it unpacks or runs anything. Don't work around that.

```bash
# Run from the repository root in Git Bash. $SCRATCH is a new, empty folder of yours, outside the repository.
set -e
REF="$(cd ../agent-wars-public && pwd)"
REPO="$(pwd -W)"
BUILD="$SCRATCH/reference-build"
DOWNLOAD="$SCRATCH/sqlite-download"
SQLITE=better-sqlite3-v12.8.0-node-v137-win32-x64.tar.gz
SQLITE_SHA256=cf91c2200c721b717a0562ecb399f60575566c5507e72426c96fb85ad2dd3d57
stop() { echo "STOP: $1" >&2; exit 1; }

[ "$(git -C "$REF" rev-parse 'v3.10.3^{commit}')" = 0177090ef99562e9f3cc2dfce6129ff100fa0473 ] || stop "the tag moved"
[ "$(node -p 'process.versions.modules + process.platform + process.arch')" = 137win32x64 ] || stop "needs Node 24 on Windows x64"
BEFORE="$(git --no-optional-locks -C "$REF" status --porcelain)"

mkdir -p "$BUILD/data/generated" "$DOWNLOAD"
git -C "$REF" archive v3.10.3 src package.json tsconfig.base.json tsconfig.main.json | tar -x -C "$BUILD"
tar -c -C "$REF" --exclude=node_modules/electron --exclude=node_modules/.cache node_modules | tar -x -C "$BUILD"
for zip in data/generated/*.json.zip data/generated/regions/*/*.json.zip; do
  mkdir -p "$BUILD/$(dirname "$zip")"
  unzip -oq "$zip" -d "$BUILD/$(dirname "$zip")"
done

cd "$BUILD"
for wanted in h3-js@4.4.0 better-sqlite3@12.8.0 typescript@5.9.3; do
  grep -q "\"version\": \"${wanted#*@}\"" "node_modules/${wanted%@*}/package.json" || stop "the clone does not have $wanted"
done
curl -fsSL -o "$DOWNLOAD/$SQLITE" "https://github.com/WiseLibs/better-sqlite3/releases/download/v12.8.0/$SQLITE"
(cd "$DOWNLOAD" && echo "$SQLITE_SHA256  $SQLITE" | sha256sum -c -) || stop "the SQLite download is not the published file"
rm -rf "$BUILD/node_modules/better-sqlite3/build"
tar --force-local -xzf "$DOWNLOAD/$SQLITE" -C "$BUILD/node_modules/better-sqlite3"

node node_modules/typescript/bin/tsc -p tsconfig.main.json > "$SCRATCH/tsc.log" || true
[ -f dist/main/testSupport/withTempGameDb.js ] || stop "tsc wrote no files, see $SCRATCH/tsc.log"
TEMP="$(cygpath -w "$SCRATCH")" TMP="$(cygpath -w "$SCRATCH")" \
  node "$REPO/reference/strategic-rules/export-strategic-rules.cjs" "$REPO/reference/strategic-rules" > "$SCRATCH/export.log"
[ "$(git --no-optional-locks -C "$REF" status --porcelain)" = "$BEFORE" ] || stop "the reference clone changed"
cat "$REPO/reference/strategic-rules/manifest.json"
```

   `tsc` reports errors because the `electron` package is left out. It still writes the files, so ignore them. The whole script takes about six minutes, so run it in the background or with a long time limit, and wait for it to end.

3. Compare the manifest with these values. If they differ, stop and report it.

   | File | Cases | Size | SHA-256 in the manifest |
   |---|---|---|---|
   | `terrain.jsonl.gz` | 24 | 17 KB | `97cb8af7b070b54326a45d92b7d273a66d016cb2c374dddad18e2efe8d0b5e9a` |
   | `destinations.jsonl.gz` | 570 | 9 KB | `c6c24bd395c1a8d041251654337e0402bb30afc38862838923f3ec6da7c49e80` |
   | `routes.jsonl.gz` | 2964 | 37 KB | `5497607609be92cb408139043590b07df37a50f82a4abe74de1db2abfd6b3fc5` |
   | `passes.jsonl.gz` | 40 | 49 KB | `4fe86c023ab60bf04f532bd5f18e73c5d224dc8c4b531cf7cee047d95ee19e40` |
   | `matches.jsonl.gz` | 3 | 46 KB | `70cf8678474ddae23d3298f3637f860e4c7dd3e7f063855add7bfff033cfaffa` |

4. Add a `strategic-rules/` section to `reference/README.md` in the style of the `scenarios/` one, with the formats below. Link to the `scenarios/` steps for building the copy instead of repeating them. Say that the seed is 12345, that all units, orders and edits are made up by the script, and that the files hold no model text and no personal data.

   - **`terrain`:** `args` is `[mapId]`. `result` has four sorted cell lists: `rugged`, `arctic`, `city` and `seaAccess`.
   - **`destinations`:** `args` is `[mapId, unitType, cell]`. `result` is the sorted list of hexes that one unit can reach in one turn.
   - **`routes`:** `args` is `[mapId, unitType, from, to]`. `result` is `{ error }`, or `cells` (the whole path, empty when the unit is already there), `turns`, `next` (where the first turn ends), `warnings` and `ends` (where each turn ends). Enemies are not avoided.
   - **`passes`:** `args` is `[match, seed, number]`. One control pass and one production pass on random units and queues, on turn 1. `result` has `traversed` (`[owner, cells]`), `before`, `transitions` (`[cell, from or null, to]`), `after`, and by seat `deployed`, `capsReached`, `fortificationsBuilt`, `creditsAdded` and `paused`.
   - **`matches`:** `args` is `[match, seed]`, where `match` has `mapId`, `homes`, `kinds`, `size`, `fog` and `turns`. `result` has `seats`, `opening`, and for each turn its `edits` in order, its explicit `moves` (`[seat, unit, cell]`) and the state `after` it. An edit with `refused` gave that reason. For `setQueue` the reason is for the first entry that can't be built there, and the other entries still apply. For every other edit, nothing changed. A `removeHire` removes the seat's newest order.
   - **A state** (`before`, `after`, `opening`) has `turn`, `units` (`[id, owner, cell, displayOrder, formedTurn, isMercenary]` in creation order), `control`, `queues` (`[cell, item, count]` in queue order), `progress` (`[cell, points, keepBuilding, keepBuildingItem]`), `fortified` (`[cell, count]`), `fortifiedCells`, `credits`, `hexIntel` (`[seat, cell, state, lastSeenTurn]`), `unitIntel` (`[seat, unit, cell, state, lastSeenTurn, staleUntilTurn]`) and `standingOrders`.
   - `human`, `opponent`, `opponent2`, `opponent3` and `neutral` are the reference's owner names. Match seats by their place in `seats`, as in `scenarios/`. Unit IDs such as `h1-i1` are already the port's.

5. Link the files into `AgentWars.Core.Tests.csproj`, beside the scenario line:

```xml
<None Include="..\reference\strategic-rules\*.gz;..\reference\strategic-rules\manifest.json" LinkBase="StrategicRulesGolden" CopyToOutputDirectory="PreserveNewest" />
```

6. Add `Support/StrategicRulesGolden.cs` in the style of `ScenarioGolden`, with one method for each file, and `Support/StrategicRulesGoldenFileTests.cs`: every file reads with its case count, and the three matches have 14, 14 and 9 turns.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~StrategicRulesGoldenFileTests|FullyQualifiedName~ScenarioGoldenFileTests"
dotnet test AgentWars.Guardrails.Tests
git status --short
```

`git status` must show the new files in `reference/strategic-rules/` and nothing unexpected.

**Commit:** `Add movement, production and turn results exported from the reference`

---

## Phase 2: Two Recorded Matches

The user approved recorded matches that aren't finished in place of the three reference matches that the documents ask for, and approved committing extracts from them. They are in the `Documents` folder of the user's profile:

| Name of the extract | File | Match |
|---|---|---|
| `fog-off` | `global-4x-gfl35-med-v3.10.3.agentwars` | Fog off, 14 resolved turns |
| `fog-on` | `global-4x-gfl35-med-v3.10.3+fow.agentwars` (the name has a plus sign) | Fog on, 13 resolved turns |

**Read them only to copy them. Never commit a file or a copy of it, and never make a build or a test depend on one.** Only the extractor, run by hand, needs them.

### Steps

1. Create `reference/recordings/extract-recorded-turns.cjs` with exactly this text. It needs no copy of the reference and no packages.

```js
// Extracts the strategic facts of full-detail saved matches, for the port's tests. It reads no prompt, reply or message.
// Usage: node extract-recorded-turns.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

const [output, ...matches] = process.argv.slice(2);
let db;
let lastIntel;
let appVersion;
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const byFirst = (left, right) => byText(left[0], right[0]);

/** Reads every strategic payload of one type on one turn, in the order it was written. */
const payloads = (type, turn) => db.prepare(`SELECT payload FROM match_records
  WHERE record_type = ? AND turn_number = ? AND scope = 'strategic' ORDER BY record_id`).all(type, turn)
  .map((row) => JSON.parse(zlib.inflateSync(row.payload).toString('utf8')));

/** Turns one recorded table, which is a column list and rows, into objects. */
const table = (tables, name) => tables[name].rows.map((row) =>
  Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

const queues = (tables) => table(tables, 'res_s_build_queue')
  .sort((a, b) => byText(a.h3_index, b.h3_index) || a.queue_index - b.queue_index)
  .map((row) => [row.h3_index, row.unit_type, row.remaining_count]);
const progress = (tables) => table(tables, 'res_s_build_progress').filter((row) => row.stored_points > 0 || row.keep_building === 1)
  .map((row) => [row.h3_index, row.stored_points, row.keep_building, row.keep_building_unit_type]).sort(byFirst);
const credits = (tables) => table(tables, 'res_s_treasury').map((row) => [row.player_id, row.credits]).sort(byFirst);
const fortified = (tables) => table(tables, 'res_t_feature_overrides').filter((row) => row.is_fortified === 1)
  .map((row) => row.h3_index).sort(byText);

/** A stored route repeats the hex where one turn ends and the next begins. */
const withoutRepeats = (points) => points.filter((point, index) => index === 0 || point.join() !== points[index - 1].join());

/** Reads the last unit number and display number that each side has used for each unit type. */
const sequences = (tables) => {
  const config = new Map(table(tables, 'game_config').map((row) => [row.key, row.value]));
  return [...config].filter(([key]) => key.startsWith('unit_id_sequence_')).map(([key, value]) => {
    const [seat, unitType] = key.slice('unit_id_sequence_'.length).split('_');
    return [seat, unitType, Number(value), Number(config.get(`unit_display_sequence_${seat}_${unitType}`))];
  }).sort((a, b) => byText(a[0], b[0]) || byText(a[1], b[1]));
};

const hexIntel = (tables) => table(tables, 'player_hex_intel')
  .map((row) => [row.player_id, row.h3_index, row.seen_state, row.last_seen_turn]).sort((a, b) => byFirst(a, b) || byText(a[1], b[1]));
const unitIntel = (tables) => table(tables, 'player_unit_intel')
  .map((row) => [row.player_id, row.enemy_unit_id, row.last_known_h3_index, row.intel_state, row.last_seen_turn, row.stale_until_turn])
  .sort((a, b) => byFirst(a, b) || byText(a[1], b[1]));

/**
 * Reads which units of other owners each seat was shown while it planned. A recorded view repeats the intel tables and
 * has every controller, so this only checks that, and stops if it isn't so.
 */
function readViews(turn, tables) {
  const seatCount = table(tables, 'seats').filter((seat) => seat.out_turn === null).length;
  const controlled = table(tables, 'res_s_control').length;
  return payloads('seat_view', turn).slice(0, seatCount).map(({ seatId, snapshot }) => {
    const same = (name, left, right) => {
      if (left.slice().sort().join() !== right.slice().sort().join()) throw new Error(`Turn ${turn}, ${seatId}: the view has other ${name}`);
    };
    const known = hexIntel(tables).filter((row) => row[0] === seatId);
    same('visible hexes', snapshot.visibleHexes, known.filter((row) => row[2] === 'visible').map((row) => row[1]));
    same('explored hexes', snapshot.exploredHexes, known.map((row) => row[1]));
    same('unit intel', snapshot.enemyIntel.map((row) => [row.unitId, row.lastKnownH3Index, row.intelState].join()),
      unitIntel(tables).filter((row) => row[0] === seatId).map((row) => [row[1], row[2], row[3]].join()));
    if (snapshot.strategicControl.length !== controlled) throw new Error(`Turn ${turn}, ${seatId}: the view hides control`);
    return [seatId, snapshot.units.filter((unit) => unit.player !== seatId).map((unit) => unit.id).sort(byText)];
  });
}

/** With fog on, reads the intel that a turn started with and left. Only the first turn needs the start: the others repeat the turn before. */
function readFog(turn, isFirst, planning, next) {
  if (hexIntel(planning).length === 0) return {};
  if (!isFirst && JSON.stringify([hexIntel(planning), unitIntel(planning)]) !== lastIntel) throw new Error(`Turn ${turn} starts with other intel`);
  lastIntel = JSON.stringify([hexIntel(next), unitIntel(next)]);
  const before = isFirst ? { hexIntelBefore: hexIntel(planning), unitIntelBefore: unitIntel(planning) } : {};
  return { ...before, views: readViews(turn, planning), hexIntelAfter: hexIntel(next), unitIntelAfter: unitIntel(next) };
}

/** Reads what one resolved turn started with, what it did, and what it left. */
function readTurn(turn, isFirst) {
  const inputs = payloads('resolution_input', turn);
  const input = inputs.find((row) => row.kind === 'strategicTurn').tables;
  // Bombing clears a hex's queue. A turn that paused for a battle choice was recorded again after the bombing.
  const beforeProduction = inputs.find((row) => row.kind === 'meleeDecision')?.tables ?? input;
  // Commanders plan before the battles of the same turn, so their routes avoided units that stood here then.
  const planning = payloads('state', turn)[0].tables;
  const planned = table(planning, 'units');
  const result = payloads('strategic_resolution', turn)[0];
  const next = payloads('state', turn + 1)[0].tables;
  const view = payloads('view_snapshot', turn).find((row) => row.view === 'all').snapshot;
  const advanced = new Set(view.units.filter((unit) => unit.techLevel === 'advanced').map((unit) => unit.id));
  const carrier = new Map(table(input, 'unit_transport_assignments').map((row) => [row.land_unit_id, row.naval_unit_id]));
  const unitsBefore = table(input, 'units');
  const ownerBefore = new Map(unitsBefore.map((unit) => [unit.id, unit]));
  const unitsAfter = table(next, 'units');
  const plannedHex = new Map(planned.map((unit) => [unit.id, unit.h3_index]));
  // A unit that died before movement still has a row in the result's move list. It took no hex, so it is left out.
  const deadBeforeMoving = new Set([...(result.rangedRemovedUnits ?? []), ...(result.airStrikeRemovedUnits ?? [])].map((unit) => unit.id));
  const moves = result.aiMoves.filter((move) => move.player && !deadBeforeMoving.has(move.unitId))
    .map((move) => [move.unitId, move.player, move.fromH3Index, move.toH3Index]);
  const rubble = new Set(table(next, 'res_t_feature_overrides').filter((row) => row.is_rubble === 1).map((row) => row.parent_h3_index));
  const marches = table(input, 'standing_orders').filter((row) => row.order_type === 'march' && row.computed_route).map((row) => {
    const params = JSON.parse(row.params);
    const route = JSON.parse(row.computed_route);
    return { unit: row.unit_id, origin: route.cachedOriginH3 ?? null, avoidEnemies: params.avoidEnemies, path: withoutRepeats(route.totalPath ?? []) };
  }).filter((row) => row.path.length > 1 && row.origin === plannedHex.get(row.unit)).sort((a, b) => byText(a.unit, b.unit));
  return {
    units: unitsBefore.map((unit) => [unit.id, unit.player, unit.h3_index, unit.display_order, unit.formed_turn,
      unit.is_mercenary, advanced.has(unit.id) ? 1 : 0, carrier.get(unit.id) ?? null]),
    moves,
    occupants: unitsAfter.filter((unit) => ownerBefore.has(unit.id))
      .map((unit) => [unit.id, ownerBefore.get(unit.id).player, unit.h3_index]),
    control: table(input, 'res_s_control').filter((row) => row.controller_player_id)
      .map((row) => [row.h3_index, row.controller_player_id]).sort(byFirst),
    transitions: (result.controlTransitions ?? []).map((row) => [row.h3Index, row.from, row.to]).sort(byFirst),
    damaged: table(next, 'res_s_infrastructure').filter((row) => rubble.has(row.h3_index))
      .map((row) => [row.h3_index, row.urban_hex_count, row.airport_count, row.seaport_count, row.fortifiable_count]).sort(byFirst),
    queuesBefore: queues(beforeProduction), progressBefore: progress(beforeProduction), creditsBefore: credits(input), fortifiedBefore: fortified(input),
    hireOrders: table(input, 'res_s_hire_orders').sort((a, b) => a.id - b.id)
      .map((row) => [row.player_id, row.kind, row.h3_index, row.unit_type, row.unit_count, row.neutral_unit_id, row.reserved_credits]),
    formed: unitsAfter.filter((unit) => !ownerBefore.has(unit.id))
      .map((unit) => [unit.id, unit.player, unit.h3_index, unit.display_order, unit.is_mercenary]),
    outBefore: table(input, 'seats').filter((seat) => seat.out_turn !== null).map((seat) => seat.seat_id),
    knockedOut: table(next, 'seats').filter((seat) => seat.out_turn === turn).map((seat) => seat.seat_id),
    queuesAfter: queues(next), progressAfter: progress(next), creditsAfter: credits(next), fortifiedAfter: fortified(next),
    sequences: sequences(input), plannedUnits: planned.map((unit) => [unit.id, unit.player, unit.h3_index]), marches,
    ...readFog(turn, isFirst, planning, next),
  };
}

/** Writes the turns of one saved match and returns its manifest entry. */
function extract(name, save) {
  db = new DatabaseSync(save, { readOnly: true });
  const turns = db.prepare(`SELECT DISTINCT turn_number AS turn FROM match_records
    WHERE record_type = 'strategic_resolution' ORDER BY turn_number`).all().map((row) => row.turn);
  const first = payloads('resolution_input', turns[0]).find((row) => row.kind === 'strategicTurn').tables;
  const config = new Map(table(first, 'game_config').map((row) => [row.key, row.value]));
  const seats = table(first, 'seats').sort((a, b) => a.seat_order - b.seat_order).map((seat) => [seat.seat_id, seat.kind, seat.home_region]);
  const match = { mapId: config.get('game_map_id'), seed: Number(config.get('game_seed')), size: config.get('game_size'),
    fog: config.get('fog_of_war_enabled') === '1', seats };
  ({ appVersion } = payloads('match_started', turns[0])[0]);
  const text = turns.map((turn, index) => `${JSON.stringify({ args: [match, turn], result: readTurn(turn, index === 0) })}\n`).join('');
  db.close();
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: turns.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

fs.mkdirSync(output, { recursive: true });
const files = Object.fromEntries(matches.map((match) => {
  const separator = match.indexOf('=');
  const name = match.slice(0, separator);
  return [name, extract(name, match.slice(separator + 1))];
}));
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion, files }, null, 2)}\n`);
```

2. Copy the matches into `$SCRATCH` and run the extractor on the copies, in Git Bash with Node 24:

```bash
DOCUMENTS="$(cygpath "$USERPROFILE")/Documents"
mkdir "$SCRATCH/recorded-matches"
cp "$DOCUMENTS/global-4x-gfl35-med-v3.10.3.agentwars" "$SCRATCH/recorded-matches/fog-off.agentwars"
cp "$DOCUMENTS/global-4x-gfl35-med-v3.10.3+fow.agentwars" "$SCRATCH/recorded-matches/fog-on.agentwars"
node reference/recordings/extract-recorded-turns.cjs reference/recordings \
  "fog-off=$(cygpath -m "$SCRATCH")/recorded-matches/fog-off.agentwars" "fog-on=$(cygpath -m "$SCRATCH")/recorded-matches/fog-on.agentwars"
```

   If a file isn't there, stop and report it. The extractor also stops when a recorded view doesn't agree with the intel tables. Compare the manifest with these values, and delete your copies of the matches afterwards:

   | File | Cases | Size | SHA-256 in the manifest |
   |---|---|---|---|
   | `fog-off.jsonl.gz` | 14 | 75 KB | `0afefbbb3eff9ab06633f345ab73bde434f52066127eb0a62fa4d5081acb384d` |
   | `fog-on.jsonl.gz` | 13 | 110 KB | `f87093a7cb43b3327dedbaf8d836d7567d47a72dedb99e8b1b49abcd12e6190a` |

3. Replace the `recordings/` section of `reference/README.md`. Say what the two files are, how to write them again, and that the source matches stay with their owner. The extracts hold unit IDs, hexes, home names and numbers, with no prompt, reply, message, nickname or path. Give the format: `args` is `[match, turn]`, where `match` has `mapId`, `seed`, `size`, `fog` and `seats` (`[seatId, kind, home]`). `result` has:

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

4. Link both files and the manifest into `AgentWars.Core.Tests.csproj` with `LinkBase="RecordedMatches"`, as in Phase 1. Add to `Support`:
   - `RecordedMatches.cs`, with the methods `FogOff()` and `FogOn()`.
   - `RecordedTurn.cs`, which reads one case and is shared by every test below that uses a recording. It gives the intel before a turn from the first turn's own fields or from the turn before. Later phases add to it as the types they need appear.
   - **Building a `MatchState` from a recorded turn** is done once, in `RecordedTurn`, when Phase 7 first needs it. Follow `ScenarioStartComparison`: build the request from `match.seats` (homes found by `HomeRegion.DisplayName` or `Id`, kinds from the recorded kind, `GameSize` from `match.size`, `FogOfWar` from `match.fog`, the recorded seed) and call `MatchSetup.Create` for the seats and the settings. Then replace `Units`, `Control` and the other fields with the recorded ones. The recorded owner names are the reference's, so map them to seats by their place in `match.seats`, and `neutral` to `Owner.Neutral`. A recorded unit has no birth origin, so give each one a placeholder `UnitOrigin(cell, null, TerrainKind.Plains, false)`, which no test compares. Unit IDs are the port's own, so parse them with `UnitId.TryParse`.
   - `RecordedMatchesFileTests.cs`. It checks that 14 and 13 turns read, that only `fog-on` has intel and views, and that the uncompressed text of both has no `\`, no `@`, no `http`, and none of the words `prompt`, `message`, `nickname`, `apiKey` and `Users`.

5. Update every document that asks for three matches. Search `doc/`, `AGENTS.md` and `reference/README.md` for `reference match`, `recorded`, `recording:coverage` and `recordings/`. These were found while planning:

   - `doc/devleopment-plan-godot-v2.md`: **The Three Steps**, the Groundwork row. **What Only the User Can Do**, the row about recording matches: remove it. **Milestone G0.1**: the deliverable sentence, build item 4, and **Still to do** in the outcome. The end of step 1. **How the Core Is Checked**: the recorded turns check, the paragraph about replaying each recorded turn, and **Several humans**. The outcomes of G2.2 and G3.1 are history, so leave them. **Core Parity Gate**: item 1.
   - `doc/architecture-v1.md`: the `AgentWars.Core.Tests` row of the project table, **Randomness as Built**, and the verification section.
   - `AGENTS.md`: the sentence that says match recordings will join `reference/`.
   - Read the mentions in `doc/game-vision-v3.md`, `doc/multiplayer-v1.md` and `doc/README.md`, and change the ones that are now wrong.

   Say this, in the words that fit each place:

   - **What was decided:** on December 12, 2026 the user chose to use matches that don't have an end instead of recording three finished ones. There are two full-detail recordings of global matches with four AI sides: one with fog off and 14 resolved turns, and one with fog on and 13. `recording:coverage` rejects a match without an end, so that check is no longer required.
   - **What they don't cover, and what checks that instead:**

     | Gap | Checked by |
     |---|---|
     | No regional map | Matches and passes exported from the running reference, on two regional maps |
     | No human seat | The same exports, with one human seat. Several humans need the port's own tests |
     | No pursuit, desertion, rehire or dismissal | The same exports, and ported tests |
     | No human battle | Ported tests and battles exported from the running reference, when battles are ported |
     | Air strikes on infrastructure hit only cities | Ported tests and exported results for airports and seaports, when air power is ported |
     | No air drop in the match with fog | Ported tests and exported results, when air power is ported |
     | No finished match | The win rules are already ported with their tests |

   - **What fog means for the comparison:** the recorded views hold every controller on the map, and a view in the port leaves out those of hexes that the seat hasn't explored, doesn't control and that are in no home region. This difference is intended. Link to where `doc/multiplayer-v1.md` describes fog.
   - **The standard:** a difference that nobody can explain is a bug. One that is explained and harmless may be written down and kept, because the user doesn't need the port to repeat every calculation of the Electron version. This never allows an expected value to be changed, or a comparison loosened, to hide a difference that isn't explained.
   - The parity gate's item 1 becomes: the verification suite passes for every turn of the recorded matches and every exported result, or each remaining mismatch is documented and explained.

6. In `AGENTS.md`, **Building and Testing**, rename **Reference Scenario Data** to **Reference Data**, and add how to run the exporter of Phase 1 and the extractor. Check that no document links to the old heading.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedMatchesFileTests|FullyQualifiedName~StrategicRulesGoldenFileTests"
dotnet test AgentWars.Guardrails.Tests
git grep -n -i -E "three (finished )?(reference )?match|recording:coverage" -- doc AGENTS.md reference
git status --short
```

Read each line that `git grep` prints, and confirm that it says what was decided and not what was planned before.

**Commit:** `Check the port against two recorded matches instead of three finished ones`

---

## Phase 3: Movement Traits and Sea Access

Read `src/shared/strategicTerrainFlags.ts`, `src/main/strategicTerrainFlagBuild.ts` and `src/shared/seaAccess.ts`.

### Steps

1. In `AgentWars.Core/Maps`, add `public readonly record struct HexTraits(bool IsRugged, bool IsArctic, bool IsCity)`, with `EndsArmorMove`, which is true when any of the three is. Give `StrategicHex` two init properties: `HexTraits Traits` and `bool HasSeaAccess`. Both default to false, so tests that build a hex by hand stay valid.
2. Work out the traits in `GameMapLoader`, where it classifies the tactical cells of a hex. Put the arithmetic in a new internal class, `HexTraitRules`.
   - Count only tactical cells whose own kind isn't water. These are the land cells.
   - A hex is rugged when at least half of its land cells pass `TerrainClassifier.IsMountain`, and arctic when at least half have the kind `Arctic`. Compare `count * 2 >= land` in whole numbers, and require `land > 0`.
   - **The mountain test is separate from the kind.** An arctic cell can pass it too, so call `IsMountain` (make it internal) instead of testing for the kind `Mountain`.
   - A hex is a city when its urban cell count from the map is 86 or more, with or without land cells. Name the constant.
   - **How the loader gets the mountain test.** A `TacticalCell` keeps only the finished kind, so `IsMountain` (which reads a `MetadataRecordJson`) must run in the loop of `GameMapLoader.Build` where the record is at hand. Add a `bool isMountain` parameter to `Accumulator.Add`, and count mountain cells there beside the kind counts. Land cells are the total minus the `Water` count, and arctic cells are the `Arctic` count, both already in the accumulator. Leave `TacticalCell` as it is. `HexTraitRules` takes the three counts and the urban count, so its tests need no map.
3. A hex has sea access when it, or one of its neighbors on the map, has the strategic kind `Water` or `Coastal`. This needs the finished kinds of all hexes, so set it in a second pass.

### Verify

Add `StrategicTraitParityTests` in `AgentWars.Core.Tests/Maps`: for all 24 maps, the four lists equal `terrain`. Load the maps the way `ScenarioParityTests` does. Add `HexTraitRulesTests` with the cases of the reference's terrain flag tests, and port `src/shared/seaAccess.test.ts` (skip label cases).

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~StrategicTraitParityTests|FullyQualifiedName~HexTraitRulesTests|FullyQualifiedName~SeaAccess|FullyQualifiedName~ScenarioParityTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Mark rugged, arctic and city hexes and find which have sea access`

---

## Phase 4: One-Turn Moves

Read `src/shared/landTraversalStrategic.ts`, `src/shared/navalStrategicEdges.ts`, `src/main/navalStrategicPath.ts` and `src/main/oneStepMoveDestinations.ts`.

### Steps

1. Create `AgentWars.Core/Movement`. The first type is the board that movement reads, the other two hold the rules:

```csharp
public sealed record MovementGround(GameMap Map, IReadOnlyDictionary<HexCell, HexInfrastructure> Infrastructure);

public static class OneTurnMoves
{
    public static int RangeOf(UnitType type);   // infantry 1, armor 2, naval 2, air 0, missile 0
    public static ImmutableArray<HexCell> Destinations(MovementGround ground, UnitType type, HexCell origin);
}
```

   Add internal classes `LandMovement` and `NavalMovement`, each with `CanOccupy(ground, cell)` and `CanStep(ground, from, to)`. `MovementGround` exists because a seaport can be destroyed during a match. The map has the original counts, and the infrastructure has the current ones.

2. **Land.** A hex can be occupied when its `LandMass` has a continent or an island. A step needs a shared continent ID or a shared island ID, and a destination with less than 85% water. The origin's water share doesn't matter. The terrain kind plays no part.
3. **Naval.** A hex is *open* when its kind is `Water` or `Coastal`. A *land seaport* is any other hex with a seaport. A ship may occupy both. A step needs at least one open end, and both ends occupiable, so two land seaports are never linked. A walk never goes on through a land seaport, except from the origin. A ship that starts on a land seaport moves one hex in that turn.
4. **The walk** is breadth first. `HexGrid.DiskCells` is internal and its remarks say that only geometry code may call it, so change that remark to allow movement code too. Neighbors come in the order of `HexGrid.DiskCells(cell, 1)`, without the cell itself and without hexes that aren't on the map. **Keep that order, because the route planner chooses between equally short paths by it.** Put the walk in one internal helper that returns each reached hex in order with the hex it came from, and use it for land, naval and routes.
5. **Armor** stops on the first hex whose `EndsArmorMove` is true. The walk doesn't go on from such a hex. The origin is exempt.
6. `Destinations` is sorted by cell. The origin is in the list when the unit's hex is on the map. A ship on a hex that it may not occupy gets an empty list. Air and missile units can't change hex by a move order.

### Verify

Add `MovementParityTests`: all 570 `destinations` cases. Add `RecordedMoveTests`: every move in the 27 recorded turns is a legal destination for its unit, or its own hex, for units that aren't air and have no carrier. Build the ground from the map, with the `damaged` counts in place. Weather isn't ported, so the port lets a slowed unit go farther than the recording did, and the recorded move is still legal. Port `landTraversalStrategic.test.ts` and `navalStrategicEdges.test.ts` in `src/shared`, and `armorStop.test.ts`, `navalStrategicPath.test.ts` and `oneStepMoveDestinations.test.ts` (find each with `git ls-tree -r --name-only v3.10.3`). Skip cache, weather and embarked cases. Route cases belong to the next phase.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Movement"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Find where a unit can move in one turn`

---

## Phase 5: Routes

Read `src/main/pathfinding.ts`, `src/main/navalStrategicPath.ts`, the files in `src/main/tools` whose names start with `pathfinding`, the stateful land search they call, and `src/main/navalMovementMessages.ts`.

### Steps

1. Add to `Movement`:

```csharp
public sealed record RouteRequest(UnitType Type, HexCell Origin, HexCell Destination)
{
    public ImmutableHashSet<HexCell> Avoided { get; init; } = [];
}
public sealed record Route(HexCell Destination, ImmutableArray<HexCell> Cells, ImmutableArray<HexCell> TurnEnds, ImmutableArray<string> Warnings);
public sealed record RouteResult(Route? Route, string? Problem);
public static class RoutePlanner { public static RouteResult Plan(MovementGround ground, RouteRequest request); }
```

   `Route` also gets `Turns` (the number of turn ends) and `NextMove` (the first turn end, or the destination of an empty route). A route has no turn limit in this milestone, because only the AI's route tool sets one.

2. **Land and armor.** Follow `findLandPathWithStatefulOptionalAvoidanceRetry` exactly. It first looks for a path around the avoided hexes. If there is none, it looks again without avoiding any and adds the warning `Route passes through enemy-occupied hexes - avoidance was not possible.` The destination itself is never avoided. **This search ignores armor's stops,** because `resolveRoutePathForUnit` doesn't pass `endMoveOnEnter`. A route for armor may therefore go on through a hex that ends its move, and only the split into turns (step 4) stops there. Don't reuse the one-turn walk of armor here, because it never goes on from such a hex.
3. **Naval.** Follow `resolveNavalStrategicRoutePath` step by step: the start check, the change of destination when it is on land, the check that a seaport has a way out, the first search, its warnings, and the second search toward another water body. Take care with these:
   - The nearest water hex comes from its own walk (`nearestReachableWaterHexTo`), not from the ship's. This walk enters only *open* hexes, never a land seaport, has no limit of steps and goes around avoided hexes. It finds nothing when the origin isn't open, so a ship on a land seaport gets no change of destination.
   - Between two equally near water hexes, the one that the walk reached first wins. Compare with `<`, never `<=`.
   - Remove the destination from the avoided hexes after its first change, as the reference does. The second search keeps the avoided hexes and doesn't remove its new destination.
   - Distance is `HexRange.Distance`. A pair with no distance is skipped. `HexRange.Distance` logs a trace line on each call, which rule 7 forbids inside a loop over hexes. Add an internal `HexRange.MeasureDistance` with the same answer and no log line, make `Distance` call it, and use it in the loops.
   - The first turn from a land seaport is one hex long.
4. **Turns.** Cut the path into turns with the unit's range, as `partitionPathByTurn` does. Armor also ends its turn on a hex whose `EndsArmorMove` is true.
5. **Already there.** When the final destination is the origin, the route has no cells and no turn ends, and the special warning that the reference gives.
6. Put all texts in one internal class, `RouteMessages`, copied character for character. A later milestone shows them to the AI. Use the hint rules of `planRouteNoPathHint` for a route that doesn't exist. Skip the suggested destinations.

### Verify

Add `RouteParityTests`: all 2964 `routes` cases, compared by `cells`, `turns`, `next`, `warnings`, `ends` and `error`. Add `RecordedRouteTests`: all 745 `marches` of `fog-off` and 692 of `fog-on`, compared by their hexes and not by their turns, because weather slowed some armor. Resolve each `path` point with `HexGrid.CellAt(point, map.Profile.Resolutions.Strategic)` (1 on the global map, the only map in the recordings). The destination is the last cell. When `avoidEnemies` is true, the avoided hexes are those of other owners in `plannedUnits`. With fog on, leave out the ones that aren't `visible` in the hex intel of the march's owner before the turn. Port `pathfinding.test.ts` in `src/main` and in `src/main/tools`, and the route cases of `navalStrategicPath.test.ts`. Skip `check_distance`, cache, tactical and tool argument cases.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Movement"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Plan routes over several turns as the reference does`

---

## Phase 6: A Match State With Orders, Production and Intel

Only data in this phase. The rules come next.

### Steps

1. Add these types, each in its own file. Records with more than six members use `required` init properties.

   | Type | Folder | Members |
   |---|---|---|
   | `QueueItem` (enum) | `Production` | `Infantry`, `Armor`, `Naval`, `Air`, `Missile`, `Fortification`, `Credits` |
   | `QueueEntry` | `Production` | `QueueItem Item`, `int Count` |
   | `HexProduction` | `Production` | `ImmutableArray<QueueEntry> Queue`, `int StoredPoints`, `QueueItem? KeepBuilding` |
   | `HireKind` (enum) | `Mercenaries` | `Raise`, `Rehire` |
   | `HireOrder` | `Mercenaries` | `int Number`, `HireKind Kind`, `HexCell Cell`, `UnitType Type`, `int Count`, `int ReservedCredits`, `UnitId? NeutralUnit` |
   | `StandingOrderType` (enum) | `Orders` | `Defend`, `March`, `Pursue`, `Patrol`, `HoldFire` |
   | `StandingOrderStatus` (enum) | `Orders` | `EnRoute`, `Holding`, `Patrolling`, `Closing`, `Blocked`, `Contact`, `TargetOutOfRange` |
   | `StandingOrder` | `Orders` | `UnitId Unit`, `Owner Owner`, `StandingOrderType Type`, `StandingOrderStatus Status`, `HexCell Origin`, `int CreatedTurn`, then `HexCell? Target` (a destination or a post), `UnitId? TargetUnit`, `int? MaxDistance` (how far a pursuit may go), `bool AvoidsEnemies`, `ImmutableArray<HexCell> Waypoints`, `int WaypointIndex`, `ImmutableArray<HexCell> TurnEnds`, `int TurnsRemaining`, `HexCell? NextMove` |
   | `HexIntel` | `Fog` | `bool IsVisible`, `int LastSeenTurn` |
   | `UnitIntel` | `Fog` | `UnitId Unit`, `Owner Owner`, `HexCell Cell`, `bool IsCurrent`, `int LastSeenTurn`, `int StaleUntilTurn` |
   | `SeatIntel` | `Fog` | `ImmutableSortedDictionary<HexCell, HexIntel> Hexes`, `ImmutableSortedDictionary<UnitId, UnitIntel> Units` |
   | `UnitSequence` | `State` | `int LastOrdinal`, `int LastDisplayOrder` |

   If a reference order parameter has no place in `StandingOrder`, read `src/main/tools/standingOrdersShared.ts` and add it. Don't store a computed value that can be derived.

2. `MatchState` gains `ImmutableSortedDictionary<HexCell, HexProduction> Production`, `ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>> FortifiedCells` (tactical cells by strategic hex) and `ImmutableSortedDictionary<UnitId, StandingOrder> StandingOrders`. Each is empty by default.
   - A hex with nothing to remember has no entry in `Production`: no queue, no points and no item kept building. Give `MatchState` one method, `WithProduction(cell, production)`, that keeps this true, and use it everywhere.
   - `StandingOrders` sorts by `UnitId`. Code that needs *text order* sorts for itself (rule 11).
3. `MatchSeat` gains `int Credits`, `int NextHireNumber` (starts at 1), `ImmutableArray<HireOrder> HireOrders`, `SeatIntel Intel`, `ImmutableSortedDictionary<UnitType, UnitSequence> Sequences` and `ImmutableSortedSet<HexCell> PausedQueues`. Add an internal method that returns a seat's next unit ID, its next display number and the changed seat.
   - **Hire numbers count for each seat, not for the match.** The reference uses one counter, and a seat could tell from a gap that another seat has hired.
4. `MatchSetup.Create` sets the sequences to the last numbers that the opening units used.
5. Add a `Fortifications` class in `Production` with the fortified count of a hex and the list of cells it can still fortify: urban cells that belong to the hex and aren't fortified, ordered by cell. On a `NeutralBorder` hex, follow the reference's rollup in `src/main/gameDb/strategicInfrastructureRollup.ts`. No rubble exists yet, so add a comment that names this.

### Verify

Tests: a new match has empty production, zero credits and the right sequences for each seat. `WithProduction` removes an empty entry. The sequences of each type count alone. All 35 starts still match.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.State|FullyQualifiedName~ScenarioParityTests|FullyQualifiedName~FortificationsTests|FullyQualifiedName~SixSidedMatchTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Hold orders, production, credits, hires and intel in the match state`

---

## Phase 7: Fog for Each Seat

Read `src/main/visibility.ts`, the home region functions in `src/shared/homeRegionRules.ts`, and `refreshFogOfWarIntelForPlayer` and `getGameStateForPlayer` in `src/main/gameDb/fogState.ts`.

### Steps

1. `Fog/SeatSight.VisibleHexes(map, state, seat)` returns every map hex within 1 of the seat's infantry, 2 of armor or naval, 3 of air and 0 of a missile. Add the hexes that the home region rules always show: the seat's home, and the hexes where homes intersect. Compute homes from all of `state.Seats`. A knocked-out seat's home still counts for the intersections.
2. `Fog/IntelRefresh.Apply(map, state, traversed)`, where `traversed` is an `IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>>`, the same type that `Traversal` returns (step 5) and that control uses in a later phase. A seat or Neutral with no entry traversed nothing. With fog off, it removes all intel and does nothing else. With fog on, do this for each seat that is still in, with the state's current turn number:
   1. Mark every visible hex and every traversed hex as seen this turn. Skip a traversed cell that isn't on the map.
   2. Set `IsVisible` on the hexes that are visible now, and clear it on all others. **A hex that was only traversed is explored, with this turn as its last turn, and not visible.**
   3. For each unit of another owner on a visible hex, Neutral included, write current intel: its hex, this turn, and stale until this turn plus 2.
   4. Then go through every other unit intel entry, in this order of tests: remove it if its hex now holds a unit seen this turn; remove it if its hex is visible and the unit isn't there; remove it if this turn is later than `StaleUntilTurn`; otherwise mark it stale.
3. `Fog/SeatPerspective` is what a seat knows, and every rule that must not use hidden facts takes it instead of the state:

```csharp
public sealed record SeatPerspective(MatchState State, SeatId Seat, ImmutableArray<MatchUnit> Units, FrozenSet<HexCell> Visible, FrozenSet<HexCell> Explored);
```

   With fog on, `Units` has the seat's own units and those on visible hexes, in the order of `state.Units`. `Explored` has every hex with intel, plus the hexes that the home region rules always show (step 1). With fog off, all three have everything.

   Give it two methods that say what the seat knows about a hex. The view and every refusal use them, so the rule is in one place:

   - `KnowsFortifications(cell)`: the seat has explored the hex or controls it.
   - `KnowsController(cell)`: the same, and also every hex of any seat's home region.

   **This is a decision of the user:** every seat, human or AI, knows the *current* controller and fortifications of every hex it has explored, even out of sight. It is what the reference tells its AI commanders. The reference's screen shows its human less: borders only on hexes in sight, and "Unknown" in the tooltip for others. So this is a difference for humans, and Phase 13 documents it.

4. `MatchSetup.Create` ends with a refresh, with nothing traversed.
5. `Movement/Traversal.cs` finds the hexes that each owner traversed, from a list of `UnitMove(UnitId Unit, HexCell To)`, a new type in `Movement`, and the units before they move. It's the cells of `HexRange.Path` from the unit's hex to its destination, or both ends when that returns null. It returns the `IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>>` of step 2. Seats count infantry, armor and naval. Neutral counts only infantry and armor. Skip cells that aren't on the map: on a regional map a straight path can leave it, and the reference would then store a controller for a cell that doesn't exist. No exported result has such a cell. Write this in `doc/combat-rules-v4.md`. Fog and control both use this list.

### Verify

Port `src/main/visibility.test.ts`, the fog cases of the home region rules test, and `src/main/gameDb/fogSeats.test.ts`. Add a test for each way that intel is removed or goes stale, for a traversed hex, for what a seat knows of a hex that is visible, explored, its own, in another seat's home or none of these, and for **six seats, three of them human, where each seat's intel depends only on its own units**. Compare `hexIntel` and `unitIntel` in `opening` of the three golden matches.

Add `RecordedFogTests`, with all 13 turns of `fog-on`:

- **While the seats plan:** build the state from `plannedUnits` and the intel before the turn. For each seat, the visible hexes of `SeatPerspective` are the recorded `visible` ones, its explored hexes are all the recorded ones, and its units of other owners are the ones in `views`.
- **After the turn:** start from the same intel, with the units in `occupants` and `formed`, the next turn number, and the hexes traversed by `moves` from where the units stand in `units`. `IntelRefresh` gives exactly `hexIntelAfter` and `unitIntelAfter`. Combat is already in these fields, so nothing has to be left out.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Fog|FullyQualifiedName~ScenarioParityTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Track what each seat sees and remembers`

---

## Phase 8: Standing Orders

Read the files in `src/main/tools` whose names start with `standingOrders`, and `missileHoldOrder.ts` beside them.

### Steps

1. Create `AgentWars.Core/Orders/StandingOrderAssignment.cs` with `Assign` and `Cancel`. Both take the map, the state, the owner and the request, and return a new state or a refusal text. Copy every refusal text character for character into one internal class, `StandingOrderMessages`. Check in the reference's order, because the first failure decides the text.
   - A missile takes only `HoldFire`, and its order can't be cancelled.
   - Air can't march, pursue or patrol. An air `Defend` is always `Holding`.
   - A march to the unit's own hex removes its order.
   - Routes avoid enemies as the request says for a march, never for `Defend` or `Patrol`, and always for `Pursue`.
   - A route is planned from a `SeatPerspective`, so a hidden enemy can't change it, and no refusal can reveal one.
   - **Default of `AvoidsEnemies`:** false for a human seat, true for an AI seat and Neutral. Put this in one method, `AvoidsEnemiesByDefault(Owner, MatchState)`.
   - Neutral has no perspective. With fog on, the reference then avoids nothing. Keep that, with a comment.
2. `StandingOrderRefresh` ports `expireAndUpdateStatus`. It removes the order of a march that has arrived, of a unit that is gone and of a pursuit whose target isn't in the owner's perspective (so a target that goes out of sight ends the pursuit), moves `NextMove` on when the unit already stands there, and refreshes defend posts. `TurnEnds` replaces the reference's cached route segments.
3. `StandingOrderMoves.Generate(map, state, owner)` ports `generateOrdersForStandingOrders` without its ranged attacks. It refreshes first, then goes through the owner's orders in **text order** of unit ID. It returns the changed state and a list of `UnitMove` (Phase 7).
   - A march whose route fails becomes `Blocked` with no turns remaining, and gives no move. A `Blocked` march isn't tried again, but the refresh still removes it when the unit stands on its destination.
   - A patrol, pursuit or defend order whose route fails gives no move this turn, and its order doesn't change. It is tried again next turn.
   - A pursuit beyond its `MaxDistance` becomes `TargetOutOfRange` and gives no move. Otherwise it becomes `Closing`.
   - After a move is generated, `TurnsRemaining` is the route's turns minus 1. When an order is assigned or a defend post is refreshed, it is the route's turns.
   - A patrol goes to its next waypoint when the remaining route takes one turn or less.
   - `Contact` is only for patrols, and means an enemy in the owner's perspective at a distance of exactly 1.
   - An explicit move for the unit replaces the generated one. Phase 12 does that, not this class.
4. A defend order follows an explicit move only when the AI gives the move, which is out of scope. Don't change posts here.
5. Where the reference builds one route for each order, build the ground and the avoided hexes once for the owner and pass them in.

### Verify

Port `standingOrders.test.ts`, `standingOrdersDefendHex.test.ts`, `standingOrdersDefendPost.test.ts` and `standingOrdersNextMove.test.ts` in `src/main/tools`, and `strategicMarchStacking.test.ts`. Skip fire, weather, tempo, cargo, text table and stored text cases. Add tests for two human seats with orders at once, and for a hidden enemy that changes neither a route nor a refusal.

Add `RecordedOrderTests`, with every turn of both recordings. Give each unit in `marches` its march order in the planning state, as in `RecordedFogTests`, and generate the moves of each seat. Every order gives a move and stays `EnRoute`, and the move goes to a hex on the recorded `path` after the first one. Don't compare the recorded `moves`: a commander's own move replaces a generated one, and weather shortens some. The recordings have no pursuit, so test the end of a pursuit whose target goes out of sight with the ported tests and Phase 12's exported matches.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Orders"
dotnet test AgentWars.Guardrails.Tests
```

The stub's `OrderGuardsTests` are in the same folder and must still pass. They go when the stub goes.

**Commit:** `Assign, refresh and follow standing orders`

---

## Phase 9: Build Queues

Read `src/main/gameActions/buildQueue.ts`, `src/shared/productionBuildability.ts`, `src/shared/gameRules.ts`, `src/shared/creditsRules.ts` and the production rules they import.

### Steps

1. `Production/BuildRules.cs` answers what a hex can build: the items available from its current infrastructure, its capacity, the cost of each item, and whether a hex is *buildable* for a seat. A hex is buildable when it is in the seat's home, holds one of the seat's units or has a fortified cell.
   - A ship also needs sea access (Phase 3).
   - A unit's minimum number of urban cells and its cost come from `MapRules`.
   - A `Credits` item costs as much as infantry on this map. It pays the amount in `creditsRules.ts`, which uses the **global** map's infantry cost (`MapCatalog.Global.Rules`). Keep the two apart.
2. `Production/BuildQueueEdits.cs` has the edits: set the whole queue, and turn "keep building" on or off. Each returns a new state or a refusal text, with the texts in one internal class.
   - Set the whole queue in one edit. The reference has add, remove, reorder and count edits, each with a row ID. An edit that sends the whole list needs no IDs and reaches the same queues.
   - Follow the reference's queue template (`executeApplyBuildQueueTemplateToHexes` in `buildQueue.ts`) for limiting counts to 1 to 99, keeping ships that are already queued where sea access is missing, and reporting entries that can't be built there. It doesn't join equal neighbors, so keep them apart. Entries that can be built still apply when another one is refused. `matches` shows this in `setQueue`.
   - **A changed queue also changes the kept item.** When "keep building" is on, an empty queue turns it off, and any other queue makes its last entry the kept item.
   - "Keep building" is a switch. Turning it on keeps the item of the last queue entry. With an empty queue it stays on if it already was, and is otherwise refused with `Keep building requires at least one queued unit.`
   - A queue can be edited only in the planning phase and only by the seat that controls the hex.

### Verify

Port `buildQueue.test.ts`, `productionRules.test.ts`, `creditsRules.test.ts`, the queue cases of `fortificationProduction.test.ts`, and `navalSeaAccessProduction.test.ts`. Skip tooltip, estimate and label cases. Add tests for another seat's hex and for the resolution phase.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Production"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Decide what a hex can build and edit its queue`

---

## Phase 10: Control and Production

Read `src/main/gameActions/controlAndProduction.ts`, the production files it calls, `queuePauseRecording.ts` beside it, and the fortification placement.

### Steps

1. `Production/ControlResolution.cs` takes the state and the hexes traversed by each owner, and returns the new state and the changes.
   - One owner alone on a hex takes it. Any of the five unit types counts.
   - On an empty hex, Neutral takes it if Neutral traversed it. Otherwise exactly one traversing seat takes it, and two or more change nothing.
   - A hex with several owners keeps its controller. So does a hex with a fortified cell.
   - When a hex that had a controller changes hands, its queue, points and kept item are removed.
2. The traversed hexes come from `Traversal` (Phase 7).
3. `Production/ProductionPass.cs` follows `processProductionAfterControlResolution`. Split it into small private methods, because the reference function is long:
   - Go through the controlled hexes in cell order. Skip a hex with no urban cells, and one with neither a queue nor a kept item.
   - A hex on the neutral border adds no points, and its available items are worked out with no urban cells and nothing left to fortify.
   - A hex that isn't buildable, or whose queue pauses for any reason, keeps no points.
   - Build items in queue order until the points run out. Refill the queue from the kept item as the reference does, which also updates the kept item, and clears it when the hex can't build it.
   - A unit that would break its seat's cap pauses the queue. Mercenaries don't count toward caps. Caps come from `UnitCaps.ForSize(state.Settings.Size)`, and both recorded matches are `medium`.
   - Create the units after the last hex, in the order they were built. They form on the next turn (`TurnNumber + 1`), and their birthplace comes from `BirthOriginSelection`. Each new missile also gets a `HoldFire` order with the status `Holding`, its hex as the origin and the current turn as `CreatedTurn`, as `createStrategicUnit` does.
   - Report the pause reasons in the reference's order: occupation, all cells fortified, unit cap. Report only hexes that weren't in the seat's `PausedQueues` before.
4. `Production/FortificationPlacement.cs` chooses the cells. Open the random source with `RandomPurpose.FortificationPlacement` and the `StableHash` of `"{seed}|{turn}|{hex}"`. Do the partial shuffle from the start of the sorted list, as the reference does.
5. Return a `ProductionReport` for each seat: units built by type, fortifications, credits and newly paused hexes. Compute caps and counts for each seat once, and keep them current as units are built.

### Verify

Add `ProductionPassParityTests`: all 40 `passes`, compared by control changes, units with IDs and display numbers, queues, points, fortified cells, credits and pauses. Add `RecordedProductionTests`: the 27 recorded turns of both matches, from `occupants`, `moves` and the `...Before` fields. Set up each turn like this:

- Replace the infrastructure of the hexes in `damaged`.
- The fortified cells at this point are the ones in both `fortifiedBefore` and `fortifiedAfter`, because combat may have removed some.
- Set the seats in `outBefore` as knocked out, and the sequences from `sequences`.
- Compare everything except the hexes and units of a seat in `knockedOut`, whose knockout comes later in the turn.
- Leave mercenary hires out of the comparison here. Units with `isMercenary` in `formed`, and the credits, are compared in the next phase.

Port `controlAndProduction.test.ts`, `controlAndProductionSeats.test.ts`, `fortificationProductionFlow.test.ts`, `fortificationControl.test.ts`, `creditsProduction.test.ts`, `creditsProductionFlow.test.ts`, `navalSeaportBerth.test.ts` and `queuePauseReasons.test.ts`. Add a test with six seats.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Production"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Resolve control and production at the end of a turn`

---

## Phase 11: Mercenaries and Knockouts

Read `src/shared/mercenaryRules.ts`, `src/main/mercenaryPayroll.ts`, `src/main/mercenaryHireRules.ts`, and in `src/main/gameActions`: `mercenaryTurnStep.ts`, `hireOrders.ts`, `dismissMercenary.ts`, `mercenaryFireRisk.ts` and `unitOwnershipTransfer.ts`.

### Steps

1. `Mercenaries/MercenaryPrices.cs`: upkeep is a quarter of the unit's cost, rounded up. Raising costs one upkeep, and rehiring costs two. Only these two use the **global** map's costs on every map (`mercenaryReferenceCost`, read from `MapCatalog.Global.Rules`). Everything else about hiring uses the rules of the map being played.
2. `Mercenaries/HireOrders.cs` places and removes hire orders and returns a new state or a refusal text. Placing one reserves its fee, and removing it returns the fee. The room for raising is the unused capacity of the hex divided by the cost, where capacity is twice the urban cells, or 0 on the neutral border. The unit's cost here, and the minimum of urban cells for each type, come from the **map being played**. At resolution, all seats share the capacity that a hex has used this turn.
3. `Mercenaries/HireRules.cs` decides whether an order can be filled. **Keep the texts from revealing hidden units:** check an order when it is placed against the seat's perspective, and against the full state only when the turn resolves. "Fortified by another side" follows `KnowsFortifications` and `KnowsController` (Phase 7). An unexplored hex is refused when the order is placed. When the turn resolves, only a raise checks that again (explored or home). A rehire is checked on the hex where the Neutral unit stands by then, explored or not, and is filled or refunded. The home of another seat that is still in is closed. A knocked-out seat's home is open.
4. `Mercenaries/Payroll.cs` charges upkeep for each seat that is still in and has mercenaries, in seat order. When a seat can't pay, some units desert. Put the choice in a core method that takes the credits, the units with their upkeep, and the random source. Open the sources with `RandomPurpose.MercenaryOrder` and the stable hash of these seed texts:
   - Desertion: `"{seed}|{turn}|desert|{seatText}"`. Ships use that seed plus 1, as the reference does.
   - Order of hires: `"{seed}|{turn}|hire"`.
   - `seatText` is the reference's seat name. Add one method for it, `ReferenceSeatText.Of`: the first human is `human`, AI seats are `opponent`, `opponent2` and so on by their AI number. Further humans are `human2`, `human3` and so on, which the reference doesn't have.
   - Shuffle from the end of the list, unlike the fortification placement.
5. `Mercenaries/HireFilling.cs` fills orders. The public method sorts all orders by seat order and then number, shuffles them, and calls a core method that takes an ordered list. Check each order against the state as the ones before it left it. For each unit that wasn't hired, return the order's reserved credits divided by its count, rounded down. The orders of a seat that is already out are dropped without a refund. Delete all orders at the end.
6. `State/UnitTransfer.cs` ports the two ownership changes. To Neutral: the unit is no mercenary, its old order is removed, and it gets a `Defend` order on its own hex, or `HoldFire` for a missile. To a seat: its order and the seat's intel about it are removed, and it gets a new display number and becomes a mercenary.
7. `Mercenaries/Dismissal.cs` ports the dismissal of a mercenary in the planning phase, without its cargo rules, and `FireRisk.cs` the check that **refuses** a dismissal which would knock the seat out (`DISMISS_REASON_KNOCKOUT`).
   - A missing unit and another owner's unit get one text, `DISMISS_REASON_MISSING`. The reference tells them apart with `DISMISS_REASON_NOT_YOURS`, which would reveal that a hidden unit exists.
   - The reference's check counts every Neutral unit on the board. Count only those in the seat's perspective, because a refusal that depends on a hidden one reveals it. Write both differences in `doc/multiplayer-v1.md`.
8. Extend `KnockoutConsequences.Apply`: remove the seat's hire orders, credits, intel and standing orders, remove the production of its hexes, and move its units with `UnitTransfer`. Their new orders get the turn that just ended as `CreatedTurn`, because knockouts come before the turn number goes up.

### Verify

Extend the recorded turns test: after production, run payroll and hiring with `hireOrders` in their recorded order, and compare `formed`, the credits and all that Phase 10 left out. `hireOrders` is the order of placing, over all seats. **Shuffle that list with the hire seed, as the reference does,** and pass the result to the core method. Don't sort it by seat first. Units that were lost in combat get no upkeep, so take the mercenaries from `units` that are still in `occupants`. Where a unit has `isAdvanced`, pass twice its upkeep, because both matches had the tech bonus on. With fog on, set the intel from before the turn first, because a raise checks again that the hex is explored.

Port `mercenaryRules.test.ts` and `mercenaryDismiss.test.ts` in `src/shared`, and `mercenaryHireRules.test.ts`, `mercenaryPayroll.test.ts`, `mercenaryTurnFlow.test.ts`, `dismissMercenary.test.ts`, `mercenaryFireRisk.test.ts`, `knockoutConsequences.test.ts` and `unitOwnershipTransfer.test.ts`. Skip cargo, tech and label cases. Add these tests:

- Three human seats hire at once, and the order doesn't favor the first seat.
- A refusal for a hex with a hidden enemy is the same as without the enemy, for a hire and for a dismissal near a knockout.
- On a regional map, fees use the global costs, and capacity and minimums use that map's own.
- A knocked-out seat has no intel, orders, credits or hires left, and another seat's data doesn't change.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Mercenaries|FullyQualifiedName~AgentWars.Core.Tests.Outcomes|FullyQualifiedName~UnitTransferTests|FullyQualifiedName~RecordedProductionTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Hire, pay and dismiss mercenaries and finish the knockout rules`

---

## Phase 12: A Whole Turn

Read `src/main/gameActions/meleeInterceptReadyFinalize.ts`, `src/main/gameActions/strategicOrderValidation.ts`, `src/main/gameActions/orderPlanSanitize.ts` (the duplicate check) and `src/shared/unitDisplayNames.ts` (the unit label).

### Steps

1. `Orders/MoveRules.cs` ports `validateOrder` of `strategicOrderValidation.ts`: it returns null or the refusal text of one explicit move, checked against the seat's perspective. Keep its order of checks: owner, destination on the map, unit on the map, distance, range, the three ship texts, whether land units can stand there, the land route along the *straight* grid path, and last armor's reachable hexes (`ARMOR_MOVE_ENDS_ON_ENTER_REASON`). A second method refuses a list that has two moves for one unit, with `Duplicate order for` and the unit's label (`strategicMovementDuplicateReason`).
   - **The unit label** that these texts and some refusals contain comes from `fallbackDisplayNameFromUnitId`: the unit's number from its ID, then the noun for its type. AI units use a Roman numeral and human units an ordinal such as `2nd`. Port it as `Units/UnitLabels.Of(UnitId)` with its test cases. The reference's own lookup (`buildStrategicUnitDisplayLabelResolver`) also uses a unit's display number when it differs from its ID, which only happens to hired and transferred units. The port uses the ID alone, so a transferred unit's label can differ. Write that in `doc/combat-rules-v4.md` as an explained difference, and log it. A move to the unit's own hex means *hold*, and is legal except for a ship where no ship may stand. Skip the embarked and air branches. Air can't move by a move order until G3.3, so refuse that with its own text.
2. `Turns/StrategicTurn.cs` is the only place that resolves a turn:

```csharp
public static class StrategicTurn
{
    public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, ImmutableArray<UnitMove>> moves, IRandomSources random);
}
```

   `moves` has no entry for a seat that sent none. `SeatId` isn't `IComparable`, so it can't key a sorted dictionary. `TurnResult(MatchState State, ImmutableArray<TurnReport> Reports)` holds the new state and one `TurnReport` for each seat, in `state.Seats` order, each with only what that seat may know. Do the steps in this order:

   1. `TurnLifecycle.BeginResolution`.
   2. Standing orders for each seat that is still in, in seat order, then Neutral. All orders of this step see the same positions, because nothing has moved yet.
   3. Explicit moves replace generated ones for the same unit.
   4. Move all units at once. Find the traversed hexes.
   5. Control, then production, then payroll, then hires.
   6. `TurnLifecycle.FinishTurn`: outcomes, knockouts and the next turn number.
   7. `IntelRefresh`, with the hexes traversed by each seat. It runs with the new turn number.

3. Leave a short comment where combat will come, between steps 3 and 5. Don't add a hook or an empty method.
4. `TurnReport` has what the seat built, what was paused, its hires, desertions and refunds, and the hexes it gained and lost. A seat learns of a lost hex because it controlled it. Name who took it only when `KnowsController` is true for the hex after the turn.

### Verify

Add `TurnParityTests`: play the three golden matches. For each turn, apply the edits in order, compare each refusal text, resolve, and compare the whole state `after`: units, control, queues, progress, fortified cells, credits, hex intel, unit intel and standing orders. Report the first difference with the match, the turn and the field, because later ones usually follow from it. Use a small test-only class that turns an edit into a call, `GoldenEdits`, in `Support`.

Add `RecordedTurnTests`: the 13 turns of `fog-on`, as one chain from the state after combat. Run control, production, payroll, hires, `FinishTurn` and `IntelRefresh` on one state, each step from the result of the one before, and compare the units, control, queues, points, credits and intel with the recorded state after the turn. Use the core methods for payroll and hires, with the doubled upkeep and the recorded order as in Phase 11. No seat was knocked out, so `FinishTurn` must knock out nobody, and nothing is left out of the comparison. The part before this, from orders to combat, can't be compared until combat is ported. Say so in the test's comment.

Port `armorMoveEndsOrderValidation.test.ts` and the cases of `neutralTurn.test.ts` without ships and fire. Add a test of six seats, three of them human, that plays five turns with every seat in another order of `moves` and gets the same state.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~MoveRulesTests|FullyQualifiedName~RecordedTurnTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Resolve a whole turn as the reference does`

---

## Phase 13: Seat Edits and Seat Views

Read `doc/multiplayer-v1.md` in full, and **Protocol as Built** and **Host Session as Built** in `doc/architecture-v1.md`.

### Steps

1. Create `AgentWars.Core/Edits`: an abstract record `SeatEdit` with one sealed record for each edit, and `SeatEdits.Apply(map, state, seat, edit)`, which returns an `EditResult(MatchState State, string? Refusal)`. A refusal returns the state unchanged, except that a queue edit may apply in part (Phase 9).

   | Edit | Members |
   |---|---|
   | `AssignOrderEdit` | unit, type, target, target unit, maximum distance or null, waypoints, avoid enemies or null |
   | `CancelOrderEdit` | unit |
   | `SetQueueEdit` | hex, entries |
   | `KeepBuildingEdit` | hex, on or off |
   | `PlaceHireEdit` | kind, hex, unit type, count, Neutral unit |
   | `RemoveHireEdit` | hire number |
   | `DismissMercenaryEdit` | unit |

   Each edit checks that the seat owns what it changes. A unit that the seat doesn't own gets the same text as one that doesn't exist. The reference has two texts in places, and a separate one would reveal a hidden unit, so write this in `doc/multiplayer-v1.md`. Change `GoldenEdits` to use these.

2. Create `MatchView` and `MatchViewProjection.For(map, state, seat)` in `AgentWars.Core/Views`. The view is the only thing a client gets, so list each member on purpose, and never hand out the state or a part of it.
   - Public: map ID, turn number, phase, settings, the seats with nickname, code, home and knockout, the result, who controls each home-region hex, and, in a match with a turn limit, each side's count of city hexes. The reference shows the last two to its human under fog too.
   - The seat's own: units, standing orders, queues, stored points, credits, hire orders and its last `TurnReport`.
   - From its perspective: other units on visible hexes with ID, owner, type, hex and display number; the current controller of each hex where `KnowsController` is true; the current fortified count of each hex where `KnowsFortifications` is true; its hex and unit intel. A hex that fails a test has no entry at all.
   - **With fog off**, show all units, control and fortified counts. Intel is empty, and a flag says that fog is off.
   - Never in any view: the seed, another seat's orders, queues, points, credits, hires, sequences or intel.
   - **Document the difference for humans** in this phase. The reference's data hides no control, and its screen shows a human the controller only of hexes in sight and of home regions. Its AI commanders learn the current controller and fortifications of all explored hexes. In the port every seat learns what those commanders learn, so a human sees a capture or a new fortification in a place explored earlier, out of sight. Write it in:
     - `doc/multiplayer-v1.md`, **Fog of War and Views**, which now says "Unchanged in principle", and in its table of decisions;
     - `doc/combat-rules-v4.md`, at **Visibility (fog on)**;
     - `doc/ux-specification.md`, the hex tooltip row: "Unknown" is now only for hexes that the seat hasn't explored and that are in no home region.
   - A knocked-out seat gets the same projection as any other. Without units and intel it has little, which is the **Own view** default in `doc/multiplayer-v1.md`, and its last report tells it what happened. The options for seeing every side come later.
3. Put `MatchSeat.LastTurn` (the `TurnReport`) in the state, set by `StrategicTurn`.

### Verify

Add `SeatEditsTests`, with each edit by its owner and by another seat. Add `MatchViewProjectionTests`:

- **Hidden state test:** build two states that differ only in what a seat can't see (a hidden unit's hex, the controller and fortifications of a hex that it hasn't explored and that is in no home region, another seat's credits, queue, hires and orders, and the seed). The two views are equal when written as JSON. Do this for human and AI seats, with two, four and six seats.
- A hex that was explored and is out of sight shows its *current* controller and fortifications after a capture, the same for a human and an AI seat. Its units don't show.
- A view has city counts only in a match with a turn limit.
- A knocked-out seat's view, with fog on and off.
- With fog off, a view has all units and still none of another seat's private data.
- A refusal is the same text with and without a hidden unit, for each edit.

Add `RecordedViewTests`: the 52 views of `fog-on`, four seats on 13 turns. Build the planning state as in `RecordedFogTests`, with `control`. The view's units of other owners are the ones in `views`, and its intel is the recorded intel. **Control differs on purpose.** The recorded views have every controller on the map, 10984 entries in all. The view must have exactly those where the seat has explored the hex, controls it, or it's in a home region, 9980 in all, each with the recorded controller. It must not have the other 1004. Say in the test's comment that this is the user's decision and not a fault of the port. Nothing is fortified in this match, so the tests above check fortifications.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SeatEditsTests|FullyQualifiedName~MatchViewProjectionTests|FullyQualifiedName~RecordedViewTests|FullyQualifiedName~TurnParityTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Apply a seat's edits and show it only what it may see`

---

## Phase 14: The Host Plays the Real Match

This phase replaces the stub in one change, because the host can't play half of each. Read `AgentWars.Host/Sessions/HostSession.cs` and its tests first.

### Steps

1. **Core commanders.** `ICommander` takes a `MatchView` and the map, and returns a `CommanderPlan(ImmutableArray<SeatEdit> Edits, ImmutableArray<UnitMove> Moves)`. Keep the deadline and the failure rule of `CommanderPool`: no answer means an empty plan. `ScriptedCommander` becomes a simple script that marches infantry toward the nearest hex the seat doesn't control and keeps one hex building. It reads only its view and the map. Put the script in one static method, `Commanders/ScriptedPlay.Plan(MatchView, GameMap)` returning a `CommanderPlan`, so that `ScriptedCommander` and the host's `ScriptedPlayer` share it.
2. **`Sessions/HostedMatch.cs`** owns the `MatchState`, the `GameMap` and the random sources, and is the only class that changes the state. `HostSession` keeps connections, seats and turn commitments. It has 553 lines now, and it must end with 600 or fewer. The constructor `HostSession(SeatList seats, int turnLimit, CommanderPool commanders, IRandomSource random)` becomes `HostSession(GameMap map, SeatList seats, int turnLimit, CommanderPool commanders, IRandomSources random, uint seed)`, and it builds the opening state with `MatchSetup.Create`. Its `RunAsync` returns a `MatchState`. A human seat has `SeatKind.Human`, so the session takes a seat's kind from `SeatList` and never from the state.
3. **Messages.**
   - Add the client message `edit`, with a turn number and a `SeatEdit`. The host answers a success with that seat's new view, and a refusal with the reason text. Send every seat its view when an edit changes what others may see, which only a dismissal does.
   - `ReadyRequest` carries the turn number and the explicit moves. A human's Ready with a bad move, or with two moves for one unit, is refused as a whole, with the reason, so the player can fix it. The reference refuses the whole plan only for two moves, and drops other bad rows, so write the change in `doc/multiplayer-v1.md`.
   - The host drops the bad edits and moves of an AI plan one by one, and logs each as a warning without private data.
   - An edit while the seat is Ready is refused: the player withdraws first. An old turn number is refused as `StaleTurn`.
   - `SeatViewUpdate` and `MatchEnded` carry a `MatchView`.
4. **JSON.** In `MessageCodec`, add converters for `HexCell`, `UnitId`, `Owner` and `SideCode` that write their text, and set up the edit types with a `kind` there, so Core needs no JSON attributes. Reject unknown kinds and bad text as an invalid message, and log the exception.
5. **Size.** A view of a global match is larger than 64 KB. Raise `SocketLimits.MaxLineBytes` to 1 MB. Add a test that builds a six-seat global match with fog off at the unit caps and checks that its largest view is below half the limit. If it isn't, stop and report the size.
6. **Knocked-out seats.** The turn doesn't wait for them, their commander isn't called, and their edits are refused.
7. **The console runner must compile and play in this phase.** `MatchRunner.CreateSession`, `HostMatch`, `JoinMatch`, `LoggedPlayer` and `ScriptedPlayer` use the stub. Add `--map` (a map ID, default `global`; `local` and `host` modes only) and `--data` (the folder of the map packs; all three modes) to `RunnerOptions` and its `UsageText` now, load the map in `MatchRunner` with `GameMapLoader.Load`, and give `ScriptedPlayer` the shared Core script through client messages (edits, then Ready). A joiner loads the map named in its first view from its own `--data` folder. Find the default folder by walking up from `AppContext.BaseDirectory` to the folder that holds `AgentWars.slnx` and taking its `data/generated`, as the tests' `PackFolder` does. The next phase adds the limits and exit codes. Change the `Runner` tests and `RunnerOptionsTests` to match.
8. **Delete the stub:** in Core `Orders/MoveOrder`, `OrderEnvelope` and `OrderGuards`, `State/GameState`, `GameUnit` and `StubScenario`, `Turns/TurnResolution`, `Views/SeatView` and `SeatViewProjection`, `Commanders/StubOrderScript`, and their tests. Keep the meaning of each host test and change it to the new types. A test may go only when the thing it tested is gone. Name each one in your report.

### Verify

Every host test of drops, hidden state, lifecycle, ready, seat lists and sockets passes with the new types. Add tests for: an edit that only its own seat hears about, a refused edit, an edit while Ready, an old turn, a whole-refused Ready, two moves for one unit, a partly dropped AI plan, a match with only humans that never calls a commander, two and three humans in one match, and a knocked-out human whom the turn doesn't wait for. The hidden state test reads every message a client received, not only the view type. `AgentWars.Host.Tests` can't use `TestMaps`, which is in `AgentWars.Core.Tests`, and has no map helper. Add `Support/PackFolder.cs` (the same walk up to `AgentWars.slnx` as the one in `AgentWars.Core.Tests/Support`) and a fixture that loads one small regional map once with `GameMapLoader.Load` and shares it, never through a static field. Use `caribbean`, the smallest real regional map, and check that it allows the seats a test needs (`MapProfile.MaxSides`), else use `western_europe`. Never load the global map in a host test, except the one size test.

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Commanders|FullyQualifiedName~MatchViewProjectionTests"
dotnet test AgentWars.Guardrails.Tests
git grep -n -E "StubScenario|StubOrderScript|OrderEnvelope|OrderGuards|GameUnit|SeatViewProjection" -- "*.cs"
```

The last command must print nothing.

**Commit:** `Play the real match in the host and delete the stub`

---

## Phase 15: The Console Runner

### Steps

1. `RunnerOptions` already has `--map` and `--data` from the last phase. An unknown map, a missing pack folder, or more seats than the map allows (`MapProfile.MaxSides`) gives the usage line and exit code 2. Check `MapCatalog.Exists` and the seat count before any pack is read.
2. The host gives each seat a home in the map's order. Both `--turns` and an earlier result end the match. At the turn limit the host ends it with `TurnLifecycle.EndByHost`. Keep the log lines `seatN finished T turns` and `Match finished after T turns`, because the two-process tests and `AGENTS.md` use them.
3. Check that `ScriptedPlayer` and the joiner work across two processes: a joiner loads the map from its own packs, the first view names the map, and the joiner needs no map option.
4. Change `TwoProcessMatchTests` to play `western_europe`, with a time limit that allows for loading the map.
5. Update `AGENTS.md` (**Playing a Stub Match** becomes **Playing a Match**, with `--map` and `--data`) now, because rule 20 asks for it in the same phase. Phase 16 only checks it.

### Verify

This phase changes the program that the two-process tests start, so run those tests here.

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Runner|FullyQualifiedName~TwoProcessMatchTests"
dotnet run --project AgentWars.Host -- local --seats human,ai,human --map western_europe --turns 3
dotnet test AgentWars.Guardrails.Tests
```

The `dotnet run` command must log one `finished 3 turns` line for each human seat and exit with 0. If a host process is left over after a failed test, stop only the one you started, by its process ID.

**Commit:** `Play a real map from the console runner`

---

## Phase 16: Remaining Documents

Each phase already updates what it makes wrong. This one checks the whole set.

### Steps

1. `doc/combat-rules-v4.md`: in **Ported So Far**, name the C# types for movement, fog, control, production, fortifications, credits and mercenaries. Remove "no game uses them yet" where it is now wrong. Say that units don't fight yet.
2. `doc/architecture-v1.md`: the header status, **What Each Project Holds**, **Host Session as Built**, **Protocol as Built** (edits, moves, views, the 1 MB line limit) and the verification section.
3. `doc/multiplayer-v1.md`: what a view has, with and without fog, the difference for humans under fog (explored hexes show their current controller and fortifications), refusals that don't reveal hidden units, hire numbers for each seat, whole refusal of a human's Ready, the desertion seed text of further humans, and the order of seats. Remove sentences about the stub.
4. `doc/devleopment-plan-godot-v2.md`: add **Outcome of G3.2** in the style of the G3.1 one: what was built, how it was checked, which differences are documented, and what is left for G3.3, G3.4 and G3.5.
5. `AGENTS.md`: the project paragraph, and **Playing a Stub Match**, which becomes **Playing a Match** with the new options. `README.md` and `doc/README.md`: the status lines.
6. Check `doc/region-vs-region.md` and the UX documents for statements that this work made wrong. Where a UX document is silent about something the port decided, add an Open Question.
7. Complete the table in `doc/agent-effectiveness.md`.

### Verify

```powershell
git grep -n -i -E "stub (game|match|host)|no game uses|does not use .MatchState" -- doc AGENTS.md README.md
dotnet test AgentWars.Guardrails.Tests
git status --short
```

Read each line that is printed and correct the ones that describe the present. Check that every link and heading that you changed still resolves.

**Commit:** `Update the documents for movement, fog and production`

---

## Risks

| Risk | What to do |
|---|---|
| A whole-turn test fails and the cause is far away | Fix the first difference only, then run again. The single checks of Phases 3 to 11 narrow it down |
| An order differs: neighbors, text order of unit IDs, shuffles | Look here first when the right items come out in the wrong order |
| JavaScript rounding | Integer division and `Math.Ceiling` are safe for the positive numbers here. Check each `Math.round` and `Math.trunc` in the reference |
| A refusal or a view reveals a hidden unit | Rules for clients take a `SeatPerspective`. The hidden state tests compare JSON |
| Parity tests are slow because each loads maps | Share loaded maps through an xUnit fixture. Never through a static field |
| `HostSession` or the production pass grows past the limit | Split by responsibility as the phases describe, not by line count |
| A recorded match isn't on this machine | Only Phase 2 needs them. Stop and report instead of making up a file |
| A test of a recording fails in a place that combat, weather or the tech bonus touches | Check the limits in **What Each Check Covers** and **Facts Checked While Planning** first. The reference's own functions give every compared value without those rules |
| Line endings differ on Linux | Read golden text with `GoldenFile`, and build paths with `Path.Combine` |

## Done When

- All 24 maps have the reference's terrain flags and sea access.
- All 570 one-turn moves, 2964 routes and 40 production passes equal the exported results.
- The three exported matches play 37 turns with the same state after each turn and the same refusals.
- All 27 recorded turns give the recorded control, production, hires and credits, and all 1437 recorded march routes are the same.
- All 13 recorded turns with fog give the recorded hex intel and unit intel for each seat, and the 52 recorded views show the same units. Their controllers differ only as the user decided.
- Each remaining difference, if there is one, is named, explained and documented.
- Every seat, human or AI, gets the current controller and fortifications of every hex it has explored, and the documents call this a difference from the reference's screen.
- No view, message or refusal gives a seat something it may not know, with two to six seats and any mix of humans and AI.
- The host plays a real map with humans only, AI only and a mix, in one process and in two, and no stub type is left.
- The documents say that two recorded matches are used, what they don't cover and what checks that instead.
- The recordings themselves aren't in the repository, and no build or test needs them.
- `agent-wars-godot.code-workspace` is in no commit.
