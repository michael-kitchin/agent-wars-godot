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
