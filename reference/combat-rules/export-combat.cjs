// Exports single turns full of combat from the reference. Run it in a compiled copy of the reference at its tag.
// Usage: node export-combat.cjs <output folder>
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const { withTempGameDb } = from('main/testSupport/withTempGameDb');
const gameDb = from('main/gameDb');
const { buildLatLngCoordinateMap } = from('main/mapData');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const { executePlanRoute } = from('main/tools/pathfinding');
const { executeStandingOrderActionForPlayer } = from('main/tools/standingOrdersCore');
const { generateOrdersForStandingOrders } = from('main/tools/standingOrdersGeneration');
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { validateAirStrikeOrder, validateFerryOrder } = from('main/gameActions/airValidation');
const { validateAirDropOrder } = from('main/gameActions/airDropValidation');
const { validateMissileLaunchOrder } = from('main/gameActions/missileValidation');
const { validateOrder, validateRangedAttack } = from('main/gameActions/strategicOrderValidation');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { createSeededRng } = from('main/seededRng');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { displayWeatherForHex, weatherTagsForBirthHex } = from('main/weather/weatherPackLoad');
const { techLevelForBirthHex } = from('main/techBonus/techLevelForBirthHex');
const { gridDisk } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

// Operations belong to the AI milestone. The compiled caller reads this function through the module's exports.
const operationTurnFlow = from('main/operations/operationTurnFlow');
if (typeof operationTurnFlow.advanceOperationsAfterTurn !== 'function') throw new Error('The reference has no advanceOperationsAfterTurn to switch off');
operationTurnFlow.advanceOperationsAfterTurn = () => {};

const HUMAN = 'human';
const KINDS = ['human', 'ai', 'ai'];
const output = process.argv[2];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const same = (left, right) => JSON.stringify(left) === JSON.stringify(right);

const MAPS = [
  { mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa'] },
  { mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'] },
  { mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'] },
];
const LEVELS = [['off', 'off', 'off', 'off'], ['low', 'low', 'low', 'low'], ['high', 'high', 'high', 'high'], ['low', 'high', 'high', 'low'], ['high', 'low', 'low', 'high']];

/** The seven order lists of the reference, with the name of the column that holds the target in the human's stored orders. */
const LISTS = [
  ['moves', 'movementOrders', 'movementOrders', 'pending_orders', ['unitId', 'toH3Index']],
  ['ranged', 'rangedOrders', 'rangedAttacks', 'pending_ranged_orders', ['unitId', 'targetH3Index']],
  ['strikes', 'airStrikeOrders', 'airStrikes', 'pending_air_orders', ['unitId', 'targetH3Index', 'targetType']],
  ['ferries', 'ferryOrders', 'ferryOrders', 'pending_ferry_orders', ['unitId', 'destinationH3Index']],
  ['launches', 'missileLaunchOrders', 'missileLaunches', 'pending_missile_launches', ['unitId', 'targetH3Index']],
  ['drops', 'airDropOrders', 'airDropOrders', 'pending_air_drop_orders', ['unitId', 'targetH3Index']],
];

/** Reads everything that a strategic turn's combat can change, in a fixed order. */
const readState = () => ({
  turn: all('SELECT turn_number FROM turn_state')[0].turn_number,
  units: values('SELECT id, player, h3_index, display_order, formed_turn, is_mercenary, birth_h3_index, birth_res_t_h3_index FROM units ORDER BY rowid'),
  cargo: values('SELECT land_unit_id, naval_unit_id FROM unit_transport_assignments ORDER BY land_unit_id'),
  control: values('SELECT h3_index, controller_player_id FROM res_s_control WHERE controller_player_id IS NOT NULL ORDER BY h3_index'),
  rubble: values('SELECT h3_index, is_urban, is_airport, is_seaport FROM res_t_feature_overrides WHERE is_rubble = 1 ORDER BY h3_index'),
  damaged: values(`SELECT h3_index, urban_hex_count, airport_count, seaport_count FROM res_s_infrastructure WHERE h3_index IN
    (SELECT parent_h3_index FROM res_t_feature_overrides WHERE is_rubble = 1) ORDER BY h3_index`),
  fortified: all('SELECT h3_index FROM res_t_feature_overrides WHERE is_fortified = 1 ORDER BY h3_index').map((row) => row.h3_index),
  queues: values('SELECT h3_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index'),
  progress: values(`SELECT h3_index, stored_points, keep_building, keep_building_unit_type FROM res_s_build_progress
    WHERE stored_points > 0 OR keep_building = 1 ORDER BY h3_index`),
  credits: values('SELECT player_id, credits FROM res_s_treasury ORDER BY player_id'),
  out: all('SELECT seat_id FROM seats WHERE out_turn IS NOT NULL ORDER BY seat_order').map((row) => row.seat_id),
});

/** Crowds random units of every seat and of Neutral onto a few neighboring hexes, with cargo, fortifications and queues. */
function fill(random, seats) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const onMap = new Set(all('SELECT h3_index FROM hexes').map((row) => row.h3_index));
  const ports = all('SELECT h3_index FROM res_s_infrastructure WHERE airport_count > 0 AND seaport_count > 0 AND urban_hex_count > 4 ORDER BY h3_index')
    .map((row) => row.h3_index);
  const land = new Set(all("SELECT h3_index FROM hexes WHERE terrain <> 'water'").map((row) => row.h3_index));
  const center = pick(ports);
  const area = gridDisk(center, 2).filter((cell) => onMap.has(cell)).sort(byText);
  const airports = all('SELECT h3_index FROM res_s_infrastructure WHERE airport_count > 0 ORDER BY h3_index').map((row) => row.h3_index);
  const bases = airports.filter((cell) => gridDisk(center, 3).includes(cell));
  const ground = area.filter((cell) => land.has(cell));
  const busy = Array.from({ length: 5 }, () => pick(ground)).concat(center);
  gameDbOps.run('DELETE FROM units');
  const owners = [...seats, 'neutral'];
  for (const cell of area.concat(bases)) if (random() < 0.8) gameDb.setHexController(cell, pick(owners));
  for (const seat of seats) {
    for (let count = 0; count < 16; count += 1) {
      const unitType = pick(['infantry', 'infantry', 'armor', 'armor', 'naval', 'air', 'air', 'missile']);
      const cell = unitType === 'air' ? pick(bases) : unitType === 'naval' ? pick(area) : pick(random() < 0.6 ? busy : ground);
      const id = createStrategicUnit({ owner: seat, unitType, h3Index: cell, turnNumber: 1, isMercenary: unitType !== 'missile' && random() < 0.1 });
      if (unitType === 'air' && random() < 0.85) gameDb.setHexController(cell, seat);
      if ((unitType === 'air' || unitType === 'naval') && random() < 0.6) {
        for (let aboard = 0; aboard < (unitType === 'air' ? 1 : 2); aboard += 1) {
          const passenger = createStrategicUnit({ owner: seat, unitType: 'infantry', h3Index: cell, turnNumber: 1, isMercenary: false });
          gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, id]);
        }
      }
    }
  }
  for (const unit of all("SELECT id FROM units WHERE unit_type <> 'missile' AND id NOT IN (SELECT land_unit_id FROM unit_transport_assignments) AND id NOT IN (SELECT naval_unit_id FROM unit_transport_assignments) ORDER BY id")) {
    if (random() < 0.12) gameDbOps.run("UPDATE units SET player = 'neutral', is_mercenary = 0 WHERE id = ?", [unit.id]);
  }
  for (const cell of all('SELECT h3_index FROM res_t_feature_overrides WHERE is_urban = 1 ORDER BY h3_index').map((row) => row.h3_index)) {
    const parent = all('SELECT parent_h3_index FROM res_t_feature_overrides WHERE h3_index = ?', [cell])[0].parent_h3_index;
    if (busy.includes(parent) && gameDb.getHexController(parent) && random() < 0.08) gameDb.setTacticalCellFortified(cell, true);
  }
  for (const cell of busy.concat(bases)) {
    gameDbOps.run('DELETE FROM res_s_build_queue WHERE h3_index = ?', [cell]);
    ['naval', 'air', 'infantry'].forEach((type, index) => gameDbOps.run(
      'INSERT INTO res_s_build_queue (h3_index, queue_index, unit_type, remaining_count) VALUES (?, ?, ?, 2)', [cell, index, type]));
    gameDbOps.run('INSERT OR REPLACE INTO res_s_build_progress (h3_index, stored_points, keep_building, keep_building_unit_type) VALUES (?, 3, 1, ?)', [cell, 'infantry']);
  }
  // A new unit comes with a standing order. Each case gives its own, so these go.
  gameDbOps.run('DELETE FROM standing_orders');
  return { area, bases, airports, onMap };
}

/** Gives most units of one seat a random legal order. A unit gets one order, as a commander's unit does. */
function orderUnits(random, seat, board) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const state = gameDb.getGameState();
  const orders = Object.fromEntries(LISTS.map(([name]) => [name, []]));
  const options = { allowedPlayer: seat };
  const cargo = new Set(all('SELECT land_unit_id FROM unit_transport_assignments').map((row) => row.land_unit_id));
  const near = [...new Set(board.area.concat(board.bases))];
  for (const unit of all('SELECT id, unit_type AS unitType, h3_index AS h3Index FROM units WHERE player = ? ORDER BY id', [seat])) {
    const legal = (check) => near.filter((cell) => check(cell).valid);
    if (random() < 0.1 || cargo.has(unit.id)) continue;
    if (unit.unitType === 'missile') {
      const target = pick(legal((cell) => validateMissileLaunchOrder(unit.id, cell, options)));
      if (target && random() < 0.4) orders.launches.push([unit.id, target]);
      continue;
    }
    if (unit.unitType === 'air') {
      const drop = pick(legal((cell) => validateAirDropOrder(unit.id, cell, options)));
      const ferry = pick(board.airports.filter((cell) => validateFerryOrder(unit.id, cell, options).valid));
      const type = pick(['units', 'units', 'urban', 'airport', 'seaport']);
      const strike = pick(legal((cell) => validateAirStrikeOrder(unit.id, cell, type, options)));
      if (drop && random() < 0.7) orders.drops.push([unit.id, drop]);
      else if (ferry && random() < 0.35) orders.ferries.push([unit.id, ferry]);
      else if (strike) orders.strikes.push([unit.id, strike, type]);
      continue;
    }
    const shot = pick(legal((cell) => validateRangedAttack(unit.id, cell, options)));
    if (shot && random() < 0.6) orders.ranged.push([unit.id, shot]);
    // For its human, the reference silently drops an armor move that its own destination list offers when the straight line is blocked.
    const refused = (cell) => seat === HUMAN && !validateOrder(unit.id, cell, (id) => id).valid;
    const to = pick(getValidDestinations(unit, state).filter((cell) => cell !== unit.h3Index && board.onMap.has(cell) && !refused(cell)).sort(byText));
    if (to && random() < 0.6) orders.moves.push([unit.id, to]);
  }
  return orders;
}

const toRows = (orders, shape) => Object.fromEntries(LISTS.map(([name, owned, human, , columns]) =>
  [shape === 'human' ? human : owned, orders[name].map((row) => Object.fromEntries(columns.map((column, index) => [column, row[index]])))]));

/** Submits the human seat's orders and stops when the reference stored anything else than what it was given. */
function submitHuman(orders) {
  const result = submitOrders(toRows(orders, 'human'));
  if (!result.success) throw new Error(`The reference refused the human orders: ${result.reason}`);
  for (const [name, , , stored] of LISTS) {
    const got = values(`SELECT * FROM ${stored}`).sort((a, b) => byText(a[0], b[0]));
    const given = orders[name].slice().sort((a, b) => byText(a[0], b[0]));
    if (!same(got, given)) throw new Error(`The reference stored other ${name}: ${JSON.stringify(got)} and not ${JSON.stringify(given)}`);
  }
}

/** Plays one crowded turn and reads what went in and what came out. */
function playTurn(number, seats) {
  const random = createSeededRng(number);
  const board = fill(random, seats);
  gameDb.refreshFogOfWarIntelFromCurrentState();
  const before = readState();
  const orders = seats.map((seat) => [seat, orderUnits(random, seat, board)]);
  submitHuman(orders[0][1]);
  const logs = [];
  const run = (action) => {
    const { result, log } = captureRandomDraws(action);
    logs.push(log);
    if (!result.success) throw new Error(`Case ${number} failed: ${result.reason}`);
    return result;
  };
  let result = run(() => ready(new Map(orders.slice(1).map(([seat, given]) => [seat, { ...toRows(given, 'owned'), embarkOrders: [] }]))));
  if (result.awaitingMeleeDecision) {
    const { meleeDecisionToken } = result;
    result = run(() => resolveMeleeIntercept({ decision: 'ignore', meleeDecisionToken }));
  }
  const drawsOf = (purpose) => logs.flatMap((log) => log.streams.flatMap((stream, index) => (stream.purpose === purpose
    ? [[stream.seed, ...log.draws.filter(([at]) => at === index).map(([, value]) => value)]] : [])));
  const losses = (rows) => (rows ?? []).map((unit) => [unit.id, unit.player, unit.h3Index]);
  return {
    before, orders, after: readState(),
    combatDraws: drawsOf('combat').flatMap(([, ...draws]) => draws), headOnDraws: drawsOf('headOnContact'),
    dice: ['airStrikeDiceRolls', 'rangedDiceRolls', 'meleeDiceRolls'].map((key) => (result[key] ?? [])
      .map((roll) => [roll.kind, roll.player, roll.unitType ?? roll.infrastructureType, roll.threshold, roll.face, roll.anchorH3Index])),
    launches: (result.missileLaunches ?? []).map((row) => [row.unitId, row.targetH3Index, row.urbanDestroyed, row.airportsDestroyed,
      row.seaportsDestroyed, row.fortificationsDestroyed, row.destroyedAirUnitIds]),
    destroyed: (result.infrastructureDestroyedEvents ?? []).map((row) => [row.h3Index, row.targetType, row.changedRubbleCount, row.destroyedAirUnitsCount]),
    strikeLosses: losses(result.airStrikeRemovedUnits), rangedLosses: losses(result.rangedRemovedUnits), meleeLosses: losses(result.meleeRemovedUnits),
    ferries: (result.resolvedFerryMoves ?? []).map((row) => [row.unitId, row.pathH3Indexes]),
    drops: (result.airDropMoves ?? []).map((row) => [row.unitId, row.targetH3Index, row.returnsToBase ? 1 : 0, row.infantryUnitIds ?? []]),
    fortificationLosses: (result.fortificationReports ?? []).map((row) => [row.h3Index, row.ownerId, row.lost, row.remaining]),
  };
}

/** Gives each unit of one AI seat a standing order and reads the moves and shots that follow from them, without playing the turn. */
function readFire(number, seats) {
  const random = createSeededRng(number);
  const pick = (items) => items[Math.floor(random() * items.length)];
  const board = fill(random, seats);
  const owner = seats[1];
  const { latLngByH3, resolveToH3 } = buildLatLngCoordinateMap([...board.onMap].sort(byText));
  const state = gameDb.getGameState();
  const enemies = state.units.filter((unit) => unit.player !== owner);
  const given = [];
  for (const unit of state.units.filter((candidate) => candidate.player === owner && candidate.unitType !== 'missile').sort((a, b) => byText(a.id, b.id))) {
    const type = unit.unitType === 'air' ? pick(['defend', 'hold_fire']) : pick(['defend', 'defend', 'march', 'march', 'pursue', 'patrol', 'hold_fire']);
    // The reference accepts a march to the unit's own hex and stores nothing.
    const target = pick(board.area.filter((cell) => cell !== unit.h3Index));
    const engage = random() < 0.7;
    const enemy = pick(enemies);
    const order = { type };
    if (type === 'march') Object.assign(order, { destination: latLngByH3.get(target), avoidEnemies: false, engageEnRoute: engage });
    if (type === 'pursue') order.targetUnitId = enemy.id;
    if (type === 'patrol') order.waypoints = [latLngByH3.get(target), latLngByH3.get(unit.h3Index)];
    const result = executeStandingOrderActionForPlayer(owner, 'assign_order', { unitId: unit.id, order }, state, latLngByH3, resolveToH3);
    if (result.status === 'error') continue;
    given.push([unit.id, type, type === 'march' || type === 'patrol' ? target : type === 'pursue' ? enemy.id : null, type === 'march' ? engage : null]);
  }
  const stored = all('SELECT unit_id, order_type FROM standing_orders WHERE player_id = ? ORDER BY unit_id', [owner]).map((row) => [row.unit_id, row.order_type]);
  if (!same(stored, given.map((row) => row.slice(0, 2)))) {
    throw new Error(`Case ${number}: the reference stored other standing orders: ${JSON.stringify(stored)} and not ${JSON.stringify(given)}`);
  }
  const before = readState();
  const orders = generateOrdersForStandingOrders(owner, state, latLngByH3, resolveToH3, { mutateProgress: false });
  return { before, owner, given, moves: orders.movementOrders.map((row) => Object.values(row)), ranged: orders.rangedAttacks.map((row) => Object.values(row)),
    strikes: orders.airStrikes.map((row) => [row.unitId, row.targetH3Index, row.targetType]) };
}

/** Reads the weather, the slowed moves, the acclimation tags and the tech level of sampled hexes. */
function readWeather(turn) {
  gameDbOps.run('UPDATE turn_state SET turn_number = ?', [turn]);
  const state = gameDb.getGameState();
  const cells = all('SELECT h3_index FROM hexes ORDER BY h3_index').map((row) => row.h3_index);
  const { latLngByH3, resolveToH3 } = buildLatLngCoordinateMap(cells);
  const sampled = cells.filter((_, index) => index % Math.max(1, Math.floor(cells.length / 80)) === 0);
  const month = state.startMonth;
  return {
    weather: cells.map((cell) => displayWeatherForHex(cell, turn, month)),
    tags: sampled.map((cell) => [cell, weatherTagsForBirthHex(cell), techLevelForBirthHex(cell)]),
    moves: sampled.flatMap((cell, index) => ['armor', 'naval'].map((unitType) => {
      const unit = { id: 'probe', player: HUMAN, unitType, h3Index: cell };
      const probe = { ...state, units: [unit] };
      const target = sampled[(index + 7) % sampled.length];
      const route = executePlanRoute('probe', latLngByH3.get(target), { avoidEnemies: false }, probe, latLngByH3, resolveToH3);
      return [unitType, cell, getValidDestinations(unit, probe).sort(byText), target, route.status === 'ok' ? route.turnsRequired : route.error];
    })),
  };
}

/** Starts one match in a temporary database and returns what `read` returns for its seats. */
function start(map, levels, startMonth, seed, read) {
  const key = map.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: null, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const seats = map.homes.map((home, index) => (KINDS[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home }));
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = levels;
  let result;
  withTempGameDb('aw-combat-', () => {
    const state = gameDb.getGameState();
    const got = [state.originBonusEnabled ? state.originBonusLevel : 'off', state.terrainBonusEnabled ? state.terrainBonusLevel : 'off',
      state.weatherBonusEnabled ? state.weatherBonusLevel : 'off', state.techBonusEnabled ? state.techBonusLevel : 'off', state.startMonth];
    if (!same(got, [...levels, startMonth])) throw new Error(`The reference stored other bonuses: ${JSON.stringify(got)}`);
    result = read(all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id));
  }, { reset: { gameMapId: map.mapId, seats, gameSeed: seed, gameSize: 'small', fogOfWarEnabled: false,
    originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, startMonth } });
  return result;
}

/** Writes one golden file and returns its manifest entry. */
function write(name, cases) {
  const text = cases.map((entry) => `${JSON.stringify(entry)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: cases.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

/** Runs `count` cases over the three maps, the five level sets and the twelve months. */
const spread = (count, offset, read) => Array.from({ length: count }, (_, index) => {
  const map = MAPS[index % MAPS.length];
  const levels = LEVELS[index % LEVELS.length];
  const startMonth = 1 + ((index * 5) % 12);
  const seed = offset + index;
  return { args: [{ ...map, kinds: KINDS.slice(0, map.homes.length), levels, startMonth }, seed], result: start(map, levels, startMonth, seed, (seats) => read(seed, seats)) };
});

fs.mkdirSync(output, { recursive: true });
const turns = spread(60, 1000, playTurn);
const fire = spread(15, 2000, readFire);
const weather = MAPS.flatMap((map) => ['low', 'high'].flatMap((level) => [1, 6, 13].map((turn) =>
  ({ args: [map.mapId, level, 11, turn], result: start(map, ['off', 'off', level, level], 11, 12345, () => readWeather(turn)) }))));
const files = { turns: write('turns', turns), fire: write('fire', fire), weather: write('weather', weather) };
const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
