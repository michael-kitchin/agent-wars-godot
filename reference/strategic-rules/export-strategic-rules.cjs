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

// The reference's AI operations give AI seats standing orders at the end of a turn. They belong to the AI milestone, so this export
// leaves them out: the compiled caller reads the function through the module's exports, and the copy in memory does nothing.
// Nothing else in the module's turn advance changes a rule that the exported matches hold.
const operationTurnFlow = from('main/operations/operationTurnFlow');
if (typeof operationTurnFlow.advanceOperationsAfterTurn !== 'function') throw new Error('The reference has no advanceOperationsAfterTurn to switch off');
operationTurnFlow.advanceOperationsAfterTurn = () => {};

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
        const result = submitOrders({ movementOrders: seatMoves });
        if (!result.success) throw new Error(`The reference refused the scripted moves: ${result.reason}`);
        // The reference drops an invalid row silently and still reports success, so read back what it stored.
        const stored = all('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY rowid').map((row) => `${row.unit_id}>${row.to_h3_index}`);
        const scripted = seatMoves.map((move) => `${move.unitId}>${move.toH3Index}`);
        if (JSON.stringify(stored) !== JSON.stringify(scripted)) {
          throw new Error(`The reference dropped scripted moves on turn ${turn}: stored ${JSON.stringify(stored)}, scripted ${JSON.stringify(scripted)}`);
        }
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
