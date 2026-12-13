// Exports boarding, cargo slot edits, landings and Neutral transports from the reference. Run it in a compiled copy of the reference at its tag.
// Usage: node export-sealift.cjs <output folder>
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
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { canManualDebarkFromHex, canPlayerEmbarkFromHex, isEmbarkedLandUnit } = from('main/gameActions/sealift');
const { updateSealiftSlot } = from('main/gameActions/sealiftSlotActions');
const { prepareNeutralTransportsForTurn } = from('main/gameActions/neutralTurn');
const { processV3OrdersArray } = from('main/openRouter/envelopeOrderRows');
const { h3ToCode } = from('main/briefing/map/hexCodeTranslator');
const { ensureStrategicCoordinateRegistryInitialized } = from('main/briefing/map/hexCoordinates');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { createSeededRng } = from('main/seededRng');
const { gridDisk } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

// Operations belong to the AI commanders. The compiled caller reads this function through the module's exports.
const operationTurnFlow = from('main/operations/operationTurnFlow');
if (typeof operationTurnFlow.advanceOperationsAfterTurn !== 'function') throw new Error('The reference has no advanceOperationsAfterTurn to switch off');
operationTurnFlow.advanceOperationsAfterTurn = () => {};

const HUMAN = 'human';
const KINDS = ['human', 'ai', 'ai'];
const output = process.argv[2];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const run = (sql, params) => gameDbOps.run(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

const MAPS = [
  { mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa'] },
  { mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'] },
  { mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'] },
];
const LEVELS = ['off', 'off', 'off', 'off'];

/** The reference's map between hexes and coordinates for the map being played. */
const mapCoordinates = () => buildLatLngCoordinateMap(all('SELECT h3_index FROM hexes ORDER BY h3_index').map((row) => row.h3_index));

const readCargo = () => values('SELECT land_unit_id, naval_unit_id FROM unit_transport_assignments ORDER BY land_unit_id');

/** Reads the standing orders with the fields that a transport rule can set. The target of a march or a defended post is a hex. */
const readOrders = () => {
  const { resolveToH3 } = mapCoordinates();
  return all('SELECT unit_id, order_type, params FROM standing_orders ORDER BY unit_id').map((row) => {
    const params = JSON.parse(row.params);
    const target = params.destination ?? params.defendHex;
    return [row.unit_id, row.order_type, target ? resolveToH3(target[0], target[1]) : null, params.avoidEnemies === true ? 1 : 0, params.engageEnRoute === true ? 1 : 0];
  });
};

/** Reads everything that a strategic turn can change, in the layout of the combat export. */
const readState = () => ({
  turn: all('SELECT turn_number FROM turn_state')[0].turn_number,
  units: values('SELECT id, player, h3_index, display_order, formed_turn, is_mercenary, birth_h3_index, birth_res_t_h3_index FROM units ORDER BY rowid'),
  cargo: readCargo(),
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
  standing: readOrders(),
});

/** Puts transports and land units of every seat, and loaded transports of Neutral, on ports, shores and open water. */
function fill(random, seats) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const hexes = all('SELECT h3_index AS cell, terrain, terrain_kind AS kind FROM hexes ORDER BY h3_index');
  const kindOf = new Map(hexes.map((row) => [row.cell, row.kind]));
  const ports = values('SELECT h3_index FROM res_s_infrastructure WHERE seaport_count > 0 ORDER BY h3_index').map(([cell]) => cell);
  const water = hexes.filter((row) => row.terrain === 'water').map((row) => row.cell);
  const shore = hexes.filter((row) => row.terrain === 'coastal' || row.kind === 'coastal').map((row) => row.cell);
  const airports = values('SELECT h3_index FROM res_s_infrastructure WHERE airport_count > 0 ORDER BY h3_index').map(([cell]) => cell);
  // Open water that touches land, so that some landings from the sea are possible and some are not.
  const nearShore = water.filter((cell) => gridDisk(cell, 1).some((other) => kindOf.has(other) && kindOf.get(other) !== 'water'));
  run('DELETE FROM units');
  run('DELETE FROM unit_transport_assignments');
  const place = (owner, unitType, cell) => createStrategicUnit({ owner, unitType, h3Index: cell, turnNumber: 1, isMercenary: false });
  const load = (unit, carrier) => run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [unit, carrier]);
  for (const seat of seats) {
    for (let stack = 0; stack < 6; stack += 1) {
      const cell = pick([ports, shore, nearShore, ports, shore, water][stack]);
      if (random() < 0.6) gameDb.setHexController(cell, pick([seat, seat, ...seats, 'neutral']));
      const ships = [place(seat, 'naval', cell), ...(random() < 0.4 ? [place(seat, 'naval', cell)] : [])];
      for (const ship of ships) for (let aboard = Math.floor(random() * 3); aboard > 0; aboard -= 1) load(place(seat, pick(['infantry', 'infantry', 'armor']), cell), ship);
      if (kindOf.get(cell) !== 'water') for (let ashore = 1 + Math.floor(random() * 4); ashore > 0; ashore -= 1) place(seat, pick(['infantry', 'infantry', 'armor']), cell);
    }
    for (let stack = 0; stack < 2; stack += 1) {
      const cell = pick(airports);
      gameDb.setHexController(cell, seat);
      const air = place(seat, 'air', cell);
      if (random() < 0.6) load(place(seat, 'infantry', cell), air);
      for (let ashore = 0; ashore < 2; ashore += 1) place(seat, pick(['infantry', 'infantry', 'armor']), cell);
    }
  }
  const neutral = [];
  for (const cell of [pick(shore), pick(nearShore), pick(water), pick(water), pick(airports)]) {
    const type = neutral.length === 4 ? 'air' : 'naval';
    const carrier = place(seats[1], type, cell);
    const cargo = [place(seats[1], 'infantry', cell)];
    load(cargo[0], carrier);
    neutral.push(carrier, ...cargo);
  }
  for (const unit of neutral) run("UPDATE units SET player = 'neutral' WHERE id = ?", [unit]);
  // A new unit comes with a standing order. Each case gives its own, so these go.
  run('DELETE FROM standing_orders');
}

/** Gives some units of one AI seat rows to move and to board, legal or not, as its model would write them. */
function orderUnits(random, seat) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const units = all('SELECT id, unit_type AS unitType, h3_index AS cell FROM units WHERE player = ? ORDER BY id', [seat]);
  const carriers = units.filter((unit) => unit.unitType === 'naval' || unit.unitType === 'air');
  const onMap = new Set(all('SELECT h3_index FROM hexes').map((row) => row.h3_index));
  const moves = [];
  const boardings = [];
  for (const unit of units) {
    if (unit.unitType === 'air') continue;
    const near = gridDisk(unit.cell, 1).filter((cell) => onMap.has(cell)).sort(byText);
    const aboard = isEmbarkedLandUnit(unit.id);
    const land = unit.unitType !== 'naval';
    if (land && random() < 0.45) {
      const here = carriers.filter((carrier) => carrier.cell === unit.cell);
      boardings.push([unit.id, pick(here.length > 0 && random() < 0.9 ? here : carriers).id]);
    }
    if (random() < (aboard ? 0.5 : 0.25)) moves.push([unit.id, pick(near)]);
  }
  for (let index = boardings.length - 1; index > 0; index -= 1) {
    const other = Math.floor(random() * (index + 1));
    [boardings[index], boardings[other]] = [boardings[other], boardings[index]];
  }
  return { moves, boardings };
}

/** Reads one seat's rows as the reference reads a model's reply, and keeps the moves that its destination list offers. */
function readReply(seat, rows) {
  const { latLngByH3, resolveToH3 } = mapCoordinates();
  const context = { mode: 'strategic', seatId: seat };
  ensureStrategicCoordinateRegistryInitialized();
  const parsed = processV3OrdersArray([
    ...rows.moves.map(([unitId, to]) => ({ action: 'explicit_move', unitId, destination: h3ToCode(to, context) })),
    ...rows.boardings.map(([unitId, navalUnitId]) => ({ action: 'embark', unitId, navalUnitId })),
  ], gameDb.getGameState(), latLngByH3, resolveToH3, context);
  if (parsed.dropReasons.length > 0 || parsed.movementOrders.length !== rows.moves.length || parsed.embarkOrders.length !== rows.boardings.length) {
    throw new Error(`The reference read other rows: ${JSON.stringify(parsed.dropReasons)}`);
  }
  const state = gameDb.getGameState();
  const kept = parsed.movementOrders.filter(({ unitId, toH3Index }) => {
    const unit = state.units.find((candidate) => candidate.id === unitId);
    return unit.h3Index !== toH3Index && getValidDestinations(unit, state).includes(toH3Index);
  });
  return { kept, boardings: parsed.embarkOrders };
}

/** Plays one turn with transports and reads what went in and what came out. */
function playTurn(number, seats) {
  const random = createSeededRng(number);
  fill(random, seats);
  gameDb.refreshFogOfWarIntelFromCurrentState();
  const before = readState();
  const human = orderUnits(random, HUMAN);
  const state = gameDb.getGameState();
  const humanMoves = human.moves.filter(([id, to]) => {
    const unit = state.units.find((candidate) => candidate.id === id);
    return !isEmbarkedLandUnit(id) && unit.h3Index !== to && getValidDestinations(unit, state).includes(to);
  });
  const submitted = submitOrders({ movementOrders: humanMoves.map(([unitId, toH3Index]) => ({ unitId, toH3Index })) });
  if (!submitted.success) throw new Error(`The reference refused the human moves: ${submitted.reason}`);
  const stored = values('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY unit_id');
  const given = seats.slice(1).map((seat) => [seat, orderUnits(random, seat)]);
  const replies = given.map(([seat, rows]) => [seat, readReply(seat, rows)]);
  const cargoAfterReplies = readCargo();
  let result = ready(new Map(replies.map(([seat, reply]) => [seat, { movementOrders: reply.kept, rangedOrders: [], airStrikeOrders: [], ferryOrders: [],
    missileLaunchOrders: [], airDropOrders: [], embarkOrders: reply.boardings }])));
  if (result.awaitingMeleeDecision) result = resolveMeleeIntercept({ decision: 'ignore', meleeDecisionToken: result.meleeDecisionToken });
  if (!result.success) throw new Error(`Case ${number} failed: ${result.reason}`);
  return {
    before,
    orders: [[HUMAN, { moves: stored, boardings: [] }], ...given],
    keptMoves: [[HUMAN, stored], ...replies.map(([seat, reply]) => [seat, reply.kept.map((row) => [row.unitId, row.toH3Index])])],
    cargoAfterReplies,
    after: readState(),
  };
}

/** Edits random cargo slots as the human does and reads each answer. */
function editSlots(number, seats) {
  const random = createSeededRng(number);
  const pick = (items) => items[Math.floor(random() * items.length)];
  fill(random, seats);
  const own = all('SELECT id, unit_type AS unitType, h3_index AS cell FROM units WHERE player = ? ORDER BY id', [HUMAN]);
  const carriers = own.filter((unit) => unit.unitType === 'naval' || unit.unitType === 'air');
  const land = own.filter((unit) => unit.unitType === 'infantry' || unit.unitType === 'armor');
  for (const unit of land) {
    run(`INSERT INTO standing_orders (player_id, unit_id, order_type, params, status, created_turn, origin_hex) VALUES (?, ?, ?, '{}', 'holding', 1, ?)`,
      [HUMAN, unit.id, pick(['march', 'defend', 'hold_fire']), unit.cell]);
  }
  const before = readState();
  const edits = [];
  for (let count = 0; count < 60; count += 1) {
    const carrier = pick(carriers);
    const here = land.filter((unit) => unit.cell === carrier.cell);
    const unit = random() < 0.3 ? null : pick(here.length > 0 && random() < 0.92 ? here : land).id;
    const slot = random() < 0.05 ? pick([0, 5]) : 1 + Math.floor(random() * (carrier.unitType === 'air' ? 3 : 4));
    const answer = updateSealiftSlot({ h3Index: carrier.cell, navalUnitId: carrier.id, slotIndex: slot, landUnitId: unit });
    edits.push({ edit: [carrier.id, slot, unit], refused: answer.success ? null : answer.reason, cargo: readCargo(),
      marches: values("SELECT unit_id FROM standing_orders WHERE order_type = 'march' ORDER BY unit_id").map(([id]) => id) });
  }
  return { before, edits };
}

/** Reads where each seat may board and unload on a map with random control and some lost seaports. */
function readHexes(number, seats) {
  const random = createSeededRng(number);
  const pick = (items) => items[Math.floor(random() * items.length)];
  const cells = all('SELECT h3_index FROM hexes ORDER BY h3_index').map((row) => row.h3_index);
  for (const cell of cells) if (random() < 0.5) gameDb.setHexController(cell, pick([...seats, 'neutral']));
  for (const [cell] of values('SELECT h3_index FROM res_s_infrastructure WHERE seaport_count > 0 ORDER BY h3_index')) {
    if (random() < 0.3) run('UPDATE res_s_infrastructure SET seaport_count = 0 WHERE h3_index = ?', [cell]);
  }
  const owners = [...seats, 'neutral'];
  const flags = (check, cell) => owners.map((owner) => (check(cell, owner) ? 1 : 0)).join('');
  return {
    control: values('SELECT h3_index, controller_player_id FROM res_s_control WHERE controller_player_id IS NOT NULL ORDER BY h3_index'),
    hexes: cells.map((cell) => [cell, all('SELECT seaport_count AS n FROM res_s_infrastructure WHERE h3_index = ?', [cell])[0]?.n ?? 0,
      flags(canPlayerEmbarkFromHex, cell), flags(canManualDebarkFromHex, cell)]),
  };
}

/** Prepares the transports of Neutral and nothing else. */
function readNeutral(number, seats) {
  const random = createSeededRng(number);
  fill(random, seats);
  const before = readState();
  prepareNeutralTransportsForTurn(mapCoordinates());
  const after = readState();
  return { before, after: { units: after.units.map((row) => row[0]), cargo: after.cargo, standing: after.standing } };
}

/** Starts one match in a temporary database and returns what `read` returns for its seats. */
function start(map, seed, read) {
  const key = map.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: null, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const seats = map.homes.map((home, index) => (KINDS[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home }));
  let result;
  withTempGameDb('aw-sealift-', () => {
    result = read(all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id));
  }, { reset: { gameMapId: map.mapId, seats, gameSeed: seed, gameSize: 'small', fogOfWarEnabled: false,
    originBonusLevel: 'off', terrainBonusLevel: 'off', weatherBonusLevel: 'off', techBonusLevel: 'off', startMonth: 1 } });
  return result;
}

/** Writes one golden file and returns its manifest entry. */
function write(name, cases) {
  const text = cases.map((entry) => `${JSON.stringify(entry)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: cases.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

/** Runs `count` cases over the three maps. */
const spread = (count, offset, read) => Array.from({ length: count }, (_, index) => {
  const map = MAPS[index % MAPS.length];
  const seed = offset + index;
  return { args: [{ ...map, kinds: KINDS.slice(0, map.homes.length), levels: LEVELS, startMonth: 1 }, seed], result: start(map, seed, (seats) => read(seed, seats)) };
});

fs.mkdirSync(output, { recursive: true });
const files = { turns: write('turns', spread(30, 3000, playTurn)), slots: write('slots', spread(9, 4000, editSlots)),
  hexes: write('hexes', spread(3, 5000, readHexes)), neutral: write('neutral', spread(15, 6000, readNeutral)) };
const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
