// Extracts the combat facts of full-detail saved matches, for the port's tests. It reads no prompt, reply or message.
// Usage: node extract-recorded-combat.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

const [output, ...matches] = process.argv.slice(2);
let db;
let appVersion;
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const byFirst = (left, right) => byText(left[0], right[0]);

/** The record types this script may read. Every other type can hold text that a commander wrote. */
const ALLOWED = new Set(['match_started', 'resolution_input', 'state', 'orders_committed', 'random_draws', 'strategic_resolution']);

/** Reads every strategic payload of one allowed type on one turn, in the order it was written. */
const payloads = (type, turn) => {
  if (!ALLOWED.has(type)) throw new Error(`This script must not read ${type}`);
  return db.prepare(`SELECT payload FROM match_records WHERE record_type = ? AND turn_number = ? AND scope = 'strategic' ORDER BY record_id`)
    .all(type, turn).map((row) => JSON.parse(zlib.inflateSync(row.payload).toString('utf8')));
};

/** Turns one recorded table, which is a column list and rows, into objects. */
const table = (tables, name) => tables[name].rows.map((row) =>
  Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

const fortified = (tables) => table(tables, 'res_t_feature_overrides').filter((row) => row.is_fortified === 1).map((row) => row.h3_index).sort(byText);
/** A rubble cell keeps the features that were not hit, so its flags come with it. */
const rubble = (tables) => table(tables, 'res_t_feature_overrides').filter((row) => row.is_rubble === 1)
  .map((row) => [row.h3_index, row.is_urban, row.is_airport, row.is_seaport]).sort(byFirst);
const queues = (tables) => table(tables, 'res_s_build_queue')
  .sort((a, b) => byText(a.h3_index, b.h3_index) || a.queue_index - b.queue_index).map((row) => [row.h3_index, row.unit_type, row.remaining_count]);
const progress = (tables) => table(tables, 'res_s_build_progress').filter((row) => row.stored_points > 0 || row.keep_building === 1)
  .map((row) => [row.h3_index, row.stored_points, row.keep_building, row.keep_building_unit_type]).sort(byFirst);
const cargo = (tables) => table(tables, 'unit_transport_assignments').map((row) => [row.land_unit_id, row.naval_unit_id]).sort(byFirst);

/** Reads one side's committed orders. The recorded sides never used embark orders, so a turn that has one stops the script. */
function readOrders({ owner, orders }) {
  const known = ['movementOrders', 'rangedOrders', 'airStrikeOrders', 'ferryOrders', 'embarkOrders', 'missileLaunchOrders', 'airDropOrders'];
  const other = Object.keys(orders).filter((key) => !known.includes(key));
  if (other.length > 0 || orders.embarkOrders.length > 0) throw new Error(`${owner} has orders this script doesn't know: ${other}`);
  return [owner, {
    moves: orders.movementOrders.map((row) => [row.unitId, row.toH3Index]),
    ranged: orders.rangedOrders.map((row) => [row.unitId, row.targetH3Index]),
    strikes: orders.airStrikeOrders.map((row) => [row.unitId, row.targetH3Index, row.targetType]),
    ferries: orders.ferryOrders.map((row) => [row.unitId, row.destinationH3Index]),
    launches: orders.missileLaunchOrders.map((row) => [row.unitId, row.targetH3Index]),
    drops: (orders.airDropOrders ?? []).map((row) => [row.unitId, row.targetH3Index]),
  }];
}

/**
 * Reads the turn's combat and head-on draws. A turn that stopped for a battle choice has two lists. The second one opens the
 * combat stream again and says how many draws to skip, so the two lists of values follow each other without a gap.
 */
function readDraws(turn) {
  const combat = [];
  const headOn = [];
  const seeds = new Set();
  for (const log of payloads('random_draws', turn).filter((row) => row.kind === 'strategicTurn' || row.kind === 'meleeDecision')) {
    log.streams.forEach((stream, index) => {
      const values = log.draws.filter(([at]) => at === index).map(([, value]) => value);
      if (stream.purpose === 'headOnContact') headOn.push([stream.seed, ...values]);
      if (stream.purpose !== 'combat') return;
      if ((stream.skippedDraws ?? 0) !== combat.length) throw new Error(`Turn ${turn}: the combat stream starts at ${stream.skippedDraws}, after ${combat.length}`);
      seeds.add(stream.seed);
      combat.push(...values);
    });
  }
  if (seeds.size > 1) throw new Error(`Turn ${turn} has ${seeds.size} combat seeds`);
  return { combatSeed: [...seeds][0] ?? null, combatDraws: combat, headOnDraws: headOn };
}

/** Reads what one resolved turn started with, what each side ordered, and how its fights ended. */
function readTurn(turn) {
  const inputs = payloads('resolution_input', turn);
  const input = inputs.find((row) => row.kind === 'strategicTurn').tables;
  const decision = inputs.find((row) => row.kind === 'meleeDecision')?.context;
  if (decision && decision.decision !== 'fight') throw new Error(`Turn ${turn}: unexpected battle choice ${decision.decision}`);
  const next = payloads('state', turn + 1)[0].tables;
  const result = payloads('strategic_resolution', turn)[0];
  const losses = (rows) => (rows ?? []).map((unit) => [unit.id, unit.player, unit.h3Index]);
  return {
    units: table(input, 'units').map((unit) => [unit.id, unit.player, unit.h3_index, unit.display_order, unit.formed_turn, unit.is_mercenary,
      unit.birth_h3_index, unit.birth_res_t_h3_index]),
    cargo: cargo(input), rubble: rubble(input), fortified: fortified(input), queues: queues(input), progress: progress(input),
    neutralOrders: table(input, 'standing_orders').filter((row) => row.player_id === 'neutral')
      .map((row) => [row.unit_id, row.order_type, JSON.parse(row.params).defendHex ?? null]).sort(byFirst),
    orders: payloads('orders_committed', turn).map(readOrders),
    battleHex: decision?.selectedH3Index ?? null,
    ...readDraws(turn),
    dice: ['airStrikeDiceRolls', 'rangedDiceRolls', 'meleeDiceRolls'].map((key) => (result[key] ?? [])
      .map((roll) => [roll.kind, roll.player, roll.unitType ?? roll.infrastructureType, roll.threshold, roll.face, roll.anchorH3Index])),
    launches: (result.missileLaunches ?? []).map((row) => [row.unitId, row.targetH3Index, row.urbanDestroyed, row.airportsDestroyed,
      row.seaportsDestroyed, row.fortificationsDestroyed, row.destroyedAirUnitIds]),
    destroyed: (result.infrastructureDestroyedEvents ?? []).map((row) => [row.h3Index, row.targetType, row.changedRubbleCount, row.destroyedAirUnitsCount]),
    strikeLosses: losses(result.airStrikeRemovedUnits), rangedLosses: losses(result.rangedRemovedUnits), meleeLosses: losses(result.meleeRemovedUnits),
    ferries: (result.resolvedFerryMoves ?? []).map((row) => [row.unitId, row.pathH3Indexes]),
    drops: (result.airDropMoves ?? []).map((row) => [row.unitId, row.targetH3Index, row.returnsToBase ? 1 : 0, row.infantryUnitIds]),
    fortificationLosses: (result.fortificationReports ?? []).map((row) => [row.h3Index, row.ownerId, row.lost, row.remaining]),
    unitsAfter: table(next, 'units').map((unit) => [unit.id, unit.player, unit.h3_index]),
    cargoAfter: cargo(next), rubbleAfter: rubble(next), fortifiedAfter: fortified(next),
  };
}

/** Writes the turns of one saved match and returns its manifest entry. */
function extract(name, save) {
  db = new DatabaseSync(save, { readOnly: true });
  const turns = db.prepare(`SELECT DISTINCT turn_number AS turn FROM match_records
    WHERE record_type = 'strategic_resolution' ORDER BY turn_number`).all().map((row) => row.turn);
  const first = payloads('resolution_input', turns[0]).find((row) => row.kind === 'strategicTurn').tables;
  const config = new Map(table(first, 'game_config').map((row) => [row.key, row.value]));
  const level = (bonus) => (config.get(`${bonus}_bonus_enabled`) === '1' ? config.get(`${bonus}_bonus_level`) : 'off');
  const match = { origin: level('origin'), terrain: level('terrain'), weather: level('weather'), tech: level('tech'), startMonth: Number(config.get('start_month')) };
  ({ appVersion } = payloads('match_started', turns[0])[0]);
  const text = turns.map((turn) => `${JSON.stringify({ args: [match, turn], result: readTurn(turn) })}\n`).join('');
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
