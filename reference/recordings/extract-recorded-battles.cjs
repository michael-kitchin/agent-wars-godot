// Extracts the tactical battles of full-detail saved matches, for the port's tests. It reads no prompt, reply, message, note,
// nickname or country name, and it refuses to write any string that is not a game fact.
// Usage: node extract-recorded-battles.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
//        node extract-recorded-battles.cjs --self-check
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const byFirst = (left, right) => byText(left[0], right[0]);

/** The record types this script may read. Every other type can hold text that a commander wrote. */
const ALLOWED_RECORDS = new Set(['match_started', 'resolution_input', 'random_draws', 'tactical_orders_committed', 'tactical_resolution', 'state']);
/** The tables of a recorded input or state that this script may read. `seats` holds nicknames and `ai_memory` holds notes. */
const ALLOWED_TABLES = new Set(['units', 'unit_transport_assignments', 'res_s_control', 'res_s_infrastructure', 'res_t_feature_overrides',
  'turn_state', 'game_config']);
/** The `game_config` keys this script may read. */
const ALLOWED_CONFIG = new Set(['tactical_battle_snapshot_json_v1', 'ai_only_battles', 'ai_only_beat_limit', 'origin_bonus_level',
  'terrain_bonus_level', 'weather_bonus_level', 'tech_bonus_level', 'origin_bonus_enabled', 'terrain_bonus_enabled', 'weather_bonus_enabled',
  'tech_bonus_enabled', 'start_month', 'game_seed', 'game_map_id', 'hold_automatic_fire_against']);

// ---- What a written string may be ---------------------------------------------------------------------------------------------------------

const H3 = /^[0-9a-f]{15}$/;
const UNIT = /^[ha][1-6]-[itnam][1-9][0-9]*(-s[1-9][0-9]*)?$/;
const BATTLE_ID = /^tb-[0-9a-f]{15}-[0-9]+$/;
const SIDES = /^[01]{6}$/;
const MAP_IDS = new Set(['global', 'western_europe', 'southern_europe', 'northern_europe', 'eastern_europe', 'northern_america',
  'central_america', 'caribbean', 'south_america', 'maghreb', 'libya_egypt_sudan', 'west_africa_coast', 'middle_africa_north',
  'middle_africa_south', 'horn_and_great_lakes', 'southern_east_africa', 'southern_africa', 'western_asia_north', 'central_asia',
  'southern_asia_west', 'southern_asia_east', 'eastern_asia', 'south_eastern_asia', 'australia_new_zealand']);
/** Each closed list of words, by what the word is. A string is accepted only through one of these or one of the patterns above. */
const WORDS = {
  seat: new Set(['human', 'opponent', 'opponent2', 'opponent3', 'opponent4', 'opponent5', 'neutral']),
  unitType: new Set(['infantry', 'armor', 'naval', 'air', 'missile']),
  targetType: new Set(['units', 'urban', 'airport', 'seaport']),
  terrain: new Set(['water', 'coastal', 'wetlands', 'plains', 'forest', 'mountain', 'desert', 'arctic', 'land']),
  weather: new Set(['mild', 'heat', 'snow', 'rain']),
  level: new Set(['off', 'low', 'high']),
  endReason: new Set(['elimination', 'beat_limit', 'quiet', 'exit', 'unknown']),
  dice: new Set(['ranged', 'meleeAttack', 'meleeDefense', 'returnFire', 'airStrike', 'antiAir']),
  lineStyle: new Set(['ranged', 'airStrike']),
  purpose: new Set(['combat', 'headOnContact', 'battlePlacement']),
  aiOnly: new Set(['balanced', 'unbalanced', 'random', 'none']),
};
/** Every property name that the extract may hold. */
const NAMES = new Set(['args', 'result', 'origin', 'terrain', 'weather', 'tech', 'startMonth', 'seed', 'mapId', 'aiOnlyBattles', 'aiOnlyBeatLimit',
  'start', 'beats', 'end', 'snapshot', 'previousHexes', 'draws', 'state', 'turn', 'units', 'cargo', 'control', 'rubble', 'damaged', 'fortified',
  'beat', 'before', 'after', 'drafts', 'human', 'seat', 'moves', 'ranged', 'strikes', 'ferries', 'drops', 'embarks', 'exit', 'spared', 'dice',
  'losses', 'kills', 'shots', 'airMoves', 'hexes', 'destroyed', 'attempts', 'aiSeats', 'reason', 'destroyedParents', 'purpose', 'skippedDraws',
  'values', 'removed', 'added', 'battleId', 'enclosingStrategicH3Index', 'strategicTurnNumber', 'tacticalTurnNumber', 'leadPartyId', 'opposingPartyId',
  'quietBeatStreak', 'lastBeatActivity', 'aiOnlyEndReason', 'tacticalChildH3Indexes', 'coreChildH3Indexes', 'tacticalFortificationOwnerByH3',
  'weatherBonusLevel', 'terrainBonusEnabled', 'techBonusLevel', 'strategicHexTerrain', 'strategicHexTerrainKind', 'tacticalTerrainKindByH3',
  'tacticalIsSeaportByH3', 'tacticalIsAirportByH3', 'tacticalIsUrbanByH3', 'tacticalIsRubbleByH3', 'tacticalRoadSidesByH3', 'tacticalRailSidesByH3',
  'initialPlacedSubUnitCountByParentId', 'subUnits', 'humanMoves', 'beatNumber', 'leadShots', 'opposingShots', 'meleeFought', 'seed', 'streams', 'kills']);

/** Tells whether one string is a game fact. Nothing else may be written. */
const isFact = (text) => H3.test(text) || UNIT.test(text) || BATTLE_ID.test(text) || SIDES.test(text) || MAP_IDS.has(text)
  || Object.values(WORDS).some((words) => words.has(text));

/** Walks a whole value and throws, naming the property and the battle and never the value, for any name or string that is not allowed. */
function assertFacts(value, where, property = 'root') {
  if (Array.isArray(value)) value.forEach((item) => assertFacts(item, where, property));
  else if (value !== null && typeof value === 'object') {
    for (const [name, inner] of Object.entries(value)) {
      if (!NAMES.has(name)) throw new Error(`${where}: the property '${name.length <= 40 && /^[A-Za-z0-9_]+$/.test(name) ? name : '(unnamed)'}' is not on the list`);
      assertFacts(inner, where, name);
    }
  } else if (typeof value === 'string' && !isFact(value)) throw new Error(`${where}: the property '${property}' holds a text that is not a game fact`);
}

// ---- Reading the records -------------------------------------------------------------------------------------------------------------------

let db;

/** Reads the payload of one allowed record. */
function payload(row) {
  if (!ALLOWED_RECORDS.has(row.record_type)) throw new Error(`This script must not read ${row.record_type}`);
  return JSON.parse(zlib.inflateSync(row.payload).toString('utf8'));
}

/** Lists the allowed records of one type that match a condition, in the order they were written, with their payloads. */
function records(type, where = '1 = 1', ...values) {
  if (!ALLOWED_RECORDS.has(type)) throw new Error(`This script must not read ${type}`);
  return db.prepare(`SELECT record_id, record_type, scope, turn_number, beat_number, battle_id, payload FROM match_records
    WHERE record_type = ? AND ${where} ORDER BY record_id`).all(type, ...values).map((row) => ({ ...row, body: payload(row) }));
}

/** Turns one recorded table, which is a column list and rows, into objects. Only the tables on the list can be read. */
function table(tables, name) {
  if (!ALLOWED_TABLES.has(name)) throw new Error(`This script must not read the table ${name}`);
  return tables[name].rows.map((row) => Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));
}

/** Reads one allowed `game_config` key, or undefined. */
function config(tables, key) {
  if (!ALLOWED_CONFIG.has(key)) throw new Error(`This script must not read the key ${key}`);
  return table(tables, 'game_config').find((row) => row.key === key)?.value;
}

const sortedPairs = (record) => Object.entries(record ?? {}).sort(byFirst);
const trueCells = (record) => Object.entries(record ?? {}).filter(([, flag]) => flag).map(([cell]) => cell).sort(byText);

/** Writes the battle state of a recorded frame in the fields and order of the battle export, without the country names. */
function snapshotFacts(battle) {
  const sides = (record) => sortedPairs(record).map(([cell, flags]) => [cell, flags.map((flag) => (flag ? '1' : '0')).join('')]);
  return {
    battleId: battle.battleId,
    enclosingStrategicH3Index: battle.enclosingStrategicH3Index,
    strategicTurnNumber: battle.strategicTurnNumber,
    tacticalTurnNumber: battle.tacticalTurnNumber,
    leadPartyId: battle.leadPartyId ?? null,
    opposingPartyId: battle.opposingPartyId ?? null,
    quietBeatStreak: battle.quietBeatStreak ?? null,
    lastBeatActivity: battle.lastBeatActivity ?? null,
    aiOnlyEndReason: battle.aiOnlyEndReason ?? null,
    tacticalChildH3Indexes: battle.tacticalChildH3Indexes,
    coreChildH3Indexes: battle.coreChildH3Indexes,
    tacticalFortificationOwnerByH3: sortedPairs(battle.tacticalFortificationOwnerByH3),
    weather: battle.weather ?? null,
    weatherBonusLevel: battle.weatherBonusEnabled ? battle.weatherBonusLevel : 'off',
    terrainBonusEnabled: battle.terrainBonusEnabled === true,
    techBonusLevel: battle.techBonusEnabled ? battle.techBonusLevel : 'off',
    strategicHexTerrain: battle.strategicHexTerrain,
    strategicHexTerrainKind: battle.strategicHexTerrainKind,
    tacticalTerrainKindByH3: sortedPairs(battle.tacticalTerrainKindByH3),
    tacticalIsSeaportByH3: trueCells(battle.tacticalIsSeaportByH3),
    tacticalIsAirportByH3: trueCells(battle.tacticalIsAirportByH3),
    tacticalIsUrbanByH3: trueCells(battle.tacticalIsUrbanByH3),
    tacticalIsRubbleByH3: trueCells(battle.tacticalIsRubbleByH3),
    tacticalRoadSidesByH3: sides(battle.tacticalRoadSidesByH3),
    tacticalRailSidesByH3: sides(battle.tacticalRailSidesByH3),
    initialPlacedSubUnitCountByParentId: sortedPairs(battle.initialPlacedSubUnitCountByParentId),
    subUnits: battle.subUnits.map((sub) => [sub.id, sub.parentUnitId, sub.player, sub.unitType, sub.h3Index, sub.embarkedOnSubUnitId ?? null,
      sub.isMercenary === true ? 1 : 0]),
  };
}

/** Keeps only the fields of a snapshot or a strategic state that differ from the battle's first one, because most of a battle never changes them. */
function snapshotChanges(snapshot, first) {
  return Object.fromEntries(Object.entries(snapshot).filter(([name, value]) => JSON.stringify(value) !== JSON.stringify(first[name])));
}

/**
 * Writes what a strategic state changed since the battle's first one: for each list its `removed` and `added` rows, and for the turn its value.
 * Rows that stay are left out. The rows that remain keep the order of the first state.
 */
function stateChanges(state, first) {
  const changes = {};
  for (const [name, value] of Object.entries(state)) {
    if (!Array.isArray(value)) {
      if (value !== first[name]) changes[name] = value;
      continue;
    }
    const before = new Set(first[name].map((row) => JSON.stringify(row)));
    const now = new Set(value.map((row) => JSON.stringify(row)));
    const removed = first[name].filter((row) => !now.has(JSON.stringify(row)));
    const added = value.filter((row) => !before.has(JSON.stringify(row)));
    if (removed.length > 0 || added.length > 0) changes[name] = { removed, added };
  }
  return changes;
}

/** Reads the snapshot that a recorded frame holds. */
function frameSnapshot(frame) {
  const text = config(frame.body.tables, 'tactical_battle_snapshot_json_v1');
  if (text === undefined) throw new Error(`Battle frame ${frame.beat_number} has no snapshot`);
  return snapshotFacts(JSON.parse(text));
}

/** Writes the strategic state of a recorded table set in the format of the combat export, so a start can be placed again from it. */
function strategicState(tables) {
  const overrides = table(tables, 'res_t_feature_overrides');
  const rubble = overrides.filter((row) => row.is_rubble === 1);
  const parents = new Set(rubble.map((row) => row.parent_h3_index));
  return {
    turn: table(tables, 'turn_state')[0].turn_number,
    units: table(tables, 'units').map((unit) => [unit.id, unit.player, unit.h3_index, unit.display_order, unit.formed_turn, unit.is_mercenary,
      unit.birth_h3_index, unit.birth_res_t_h3_index]),
    cargo: table(tables, 'unit_transport_assignments').map((row) => [row.land_unit_id, row.naval_unit_id]).sort(byFirst),
    control: table(tables, 'res_s_control').filter((row) => row.controller_player_id !== null).map((row) => [row.h3_index, row.controller_player_id]).sort(byFirst),
    rubble: rubble.map((row) => [row.h3_index, row.is_urban, row.is_airport, row.is_seaport]).sort(byFirst),
    damaged: table(tables, 'res_s_infrastructure').filter((row) => parents.has(row.h3_index))
      .map((row) => [row.h3_index, row.urban_hex_count, row.airport_count, row.seaport_count]).sort(byFirst),
    fortified: overrides.filter((row) => row.is_fortified === 1).map((row) => row.h3_index).sort(byText),
  };
}

/** Reads the streams of one `random_draws` record with their values. */
function streamsOf(log) {
  return log.streams.map((stream, index) => ({
    purpose: stream.purpose, seed: stream.seed, skippedDraws: stream.skippedDraws ?? 0,
    values: log.draws.filter(([at]) => at === index).map(([, value]) => value),
  }));
}

/** Reads one side's orders, as game facts only. An order kind that no recorded match used stops the script. */
function readPlan(plan) {
  const known = ['movementOrders', 'rangedAttacks', 'airStrikes', 'ferryOrders', 'airDropOrders', 'embarkOrders', 'exitBattle'];
  const other = Object.keys(plan).filter((key) => !known.includes(key));
  if (other.length > 0 || plan.ferryOrders.length > 0 || plan.airDropOrders.length > 0 || plan.embarkOrders.length > 0) {
    throw new Error(`A side has orders this script doesn't know: ${other}`);
  }
  return {
    moves: plan.movementOrders.map((row) => [row.unitId, row.toH3Index]),
    ranged: plan.rangedAttacks.map((row) => [row.unitId, row.targetH3Index]),
    strikes: plan.airStrikes.map((row) => [row.unitId, row.targetH3Index, row.targetType]),
    exit: plan.exitBattle === true,
  };
}

/** Reads the hold-fire orders of every seat that a beat started with, as `[seat, [[owner, turns]]]`. */
function sparedOf(tables) {
  const stored = JSON.parse(config(tables, 'hold_automatic_fire_against') ?? '{}');
  return Object.entries(stored).sort(byFirst).map(([seat, owners]) => [seat, Object.entries(owners).sort(byFirst)]);
}

/** Reads what the resolution of one beat recorded: dice, losses, kills, moves, shots and hexes. */
function readResolution(result) {
  const dice = (key) => (result[key] ?? []).map((roll) => [roll.kind, roll.player, roll.unitType, roll.threshold, roll.face, roll.anchorH3Index]);
  const removed = (key) => (result[key] ?? []).map((unit) => [unit.id, unit.player, unit.unitType, unit.h3Index]);
  const kills = (key) => (result[key] ?? []).map((row) => [row.victimId, row.killerIds]);
  return {
    humanMoves: (result.humanMoves ?? []).map((row) => [row.unitId, row.fromH3Index, row.toH3Index, row.pathH3Indexes]),
    moves: (result.opponentMoves ?? []).map((row) => [row.unitId, row.fromH3Index, row.toH3Index, row.pathH3Indexes]),
    aiSeats: result.aiSeatsWithRangedOrAirOrders ?? [],
    dice: [dice('airStrikeDiceRolls'), dice('rangedDiceRolls'), dice('meleeDiceRolls')],
    losses: [removed('airStrikeRemovedUnits'), removed('rangedRemovedUnits'), removed('meleeRemovedUnits')],
    kills: [kills('killsByAirStrike'), kills('killsByDirectFire'), kills('killsByReturnFire'), kills('killsByMelee')],
    shots: (result.rangedResolutionShotLines ?? []).map((row) => [row.fromH3Index, row.toH3Index, row.lineStyle]),
    airMoves: (result.airStrikeMoves ?? []).map((row) => [row.unitId, row.player, row.unitType, row.fromH3Index, row.targetH3Index, row.returnsToBase ? 1 : 0]),
    hexes: [result.airStrikeHexes, result.airStrikeCasualtyHexes, result.rangedCombatHexes, result.rangedCasualtyHexes, result.meleeCombatHexes,
      result.meleeCasualtyHexes].map((cells) => cells ?? []),
    destroyed: (result.infrastructureDestroyedEvents ?? []).map((row) => [row.h3Index, row.targetType, row.changedRubbleCount, row.destroyedAirUnitsCount]),
    attempts: result.airStrikeAttemptCount ?? 0,
  };
}

/** Reads one battle of a saved match: its start, each beat and its end. */
function readBattle(battleId) {
  const frames = records('state', "scope = 'tactical' AND battle_id = ?", battleId);
  const inputs = records('resolution_input', "scope = 'tactical' AND battle_id = ?", battleId);
  const draws = records('random_draws', "scope = 'tactical' AND battle_id = ?", battleId);
  const committed = records('tactical_orders_committed', "scope = 'tactical' AND battle_id = ?", battleId);
  const resolved = records('tactical_resolution', "scope = 'tactical' AND battle_id = ?", battleId);
  const startInput = records('resolution_input', "scope = 'strategic'")
    .filter((row) => row.body.kind === 'battleStart' && row.record_id < frames[0].record_id).at(-1);
  const startDraws = records('random_draws', "scope = 'strategic'")
    .filter((row) => row.body.kind === 'battleStart' && row.record_id > startInput.record_id && row.record_id < frames[0].record_id).at(0);
  const first = frameSnapshot(frames[0]);
  const startState = strategicState(startInput.body.tables);
  const beats = inputs.filter((row) => row.body.kind === 'tacticalBeat').map((input) => {
    const number = input.beat_number;
    const frame = frames.find((row) => row.beat_number === number);
    const next = frames.find((row) => row.beat_number === number + 1);
    const where = `${battleId} beat ${number}`;
    if (!frame || !next) throw new Error(`${where} has no frame before or after it`);
    const orders = committed.find((row) => row.beat_number === number)?.body;
    return {
      beat: number,
      before: snapshotChanges(frameSnapshot(frame), first),
      state: stateChanges(strategicState(input.body.tables), startState),
      drafts: input.body.context.storedDrafts.map((draft) => ({ seat: draft.seatId, ...readPlan(draft.plan) })).sort((a, b) => byText(a.seat, b.seat)),
      human: orders ? readPlan({ ...orders, exitBattle: false }) : null,
      spared: sparedOf(input.body.tables),
      draws: streamsOf(draws.find((row) => row.beat_number === number).body),
      ...readResolution(resolved.find((row) => row.beat_number === number).body),
      after: snapshotChanges(frameSnapshot(next), first),
    };
  });
  const exitInput = inputs.find((row) => row.body.kind === 'battleExit');
  const lastFrame = frames.at(-1);
  const lastSnapshot = JSON.parse(config(lastFrame.body.tables, 'tactical_battle_snapshot_json_v1'));
  const strategicAfter = exitInput
    ? records('state', "scope = 'strategic'").find((row) => row.record_id > exitInput.record_id) : null;
  const lastDrafts = beats.at(-1)?.drafts ?? [];
  const reason = lastSnapshot.aiOnlyEndReason ?? (exitInput && lastDrafts.some((draft) => draft.exit) ? 'exit' : 'unknown');
  const afterState = strategicAfter ? strategicState(strategicAfter.body.tables) : null;
  const afterIds = afterState ? new Set(afterState.units.map((unit) => unit[0])) : null;
  const result = {
    start: {
      snapshot: first,
      previousHexes: startInput.body.strategicPreviousHexes.map(([unit, hex]) => [unit, hex]),
      draws: startDraws ? streamsOf(startDraws.body) : [],
      state: startState,
    },
    beats,
    end: { reason, destroyedParents: afterIds ? startState.units.map((unit) => unit[0]).filter((id) => !afterIds.has(id)) : [], state: afterState ? stateChanges(afterState, startState) : null },
  };
  assertFacts(result, battleId);
  return { args: [first.strategicTurnNumber, battleId], result };
}

/** Reads the options that a saved match began with, from the first tactical frame. */
function readMatch(frame) {
  const tables = frame.body.tables;
  const level = (name) => (config(tables, `${name}_bonus_enabled`) === '1' ? config(tables, `${name}_bonus_level`) : 'off');
  const match = {
    mapId: config(tables, 'game_map_id'), origin: level('origin'), terrain: level('terrain'), weather: level('weather'), tech: level('tech'),
    startMonth: Number(config(tables, 'start_month')), seed: Number(config(tables, 'game_seed')),
    aiOnlyBattles: config(tables, 'ai_only_battles') ?? 'none', aiOnlyBeatLimit: Number(config(tables, 'ai_only_beat_limit') ?? 0),
  };
  assertFacts(match, 'the match');
  return match;
}

/** Writes the battles of one saved match and returns its manifest entry and its app version. */
function extract(name, save, output) {
  db = new DatabaseSync(save, { readOnly: true });
  const battleIds = db.prepare(`SELECT battle_id FROM match_records WHERE scope = 'tactical' AND battle_id IS NOT NULL
    GROUP BY battle_id ORDER BY MIN(record_id)`).all().map((row) => row.battle_id);
  const appVersion = records('match_started')[0].body.appVersion;
  const match = readMatch(records('state', "scope = 'tactical' AND battle_id = ?", battleIds[0])[0]);
  const text = battleIds.map((id) => {
    const made = readBattle(id);
    return `${JSON.stringify({ args: [match, ...made.args], result: made.result })}\n`;
  }).join('');
  db.close();
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { appVersion, entry: { cases: battleIds.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') } };
}

// ---- The self-check ----------------------------------------------------------------------------------------------------------------------

/** Proves that the refusals work: a nickname, a country name, a note, a table and a record type that are not allowed all stop the script. */
function selfCheck() {
  const refuses = (label, action) => {
    try { action(); } catch { return; }
    throw new Error(`Self-check failed: ${label} was not refused`);
  };
  const accepts = (label, action) => {
    try { action(); } catch (error) { throw new Error(`Self-check failed: ${label} was refused: ${error.message}`); }
  };
  accepts('a cell', () => assertFacts(['844cda9ffffffff'], 'x'));
  accepts('a unit id', () => assertFacts([['a3-i2-s1', 'a3-i2', 'h1-t4']], 'x'));
  accepts('a battle id', () => assertFacts(['tb-81677ffffffffff-1797051420909'], 'x'));
  accepts('sides', () => assertFacts(['010010'], 'x'));
  accepts('a word of its list', () => assertFacts({ weather: 'heat' }, 'x'));
  refuses('a nickname', () => assertFacts(['General Gray'], 'x'));
  refuses('a country name', () => assertFacts([['844cda9ffffffff', 'Netherlands']], 'x'));
  refuses('a display name', () => assertFacts({ seat: '3rd Infantry (08)' }, 'x'));
  refuses('a path', () => assertFacts(['C:\\Users\\somebody\\match.agentwars'], 'x'));
  refuses('a word that is only close', () => assertFacts(['Heat'], 'x'));
  refuses('a cell with a letter too many', () => assertFacts(['844cda9fffffffff'], 'x'));
  refuses('a property that is not on the list', () => assertFacts({ strategy: 1 }, 'x'));
  refuses('a record type', () => payload({ record_type: 'consultation_exchange', payload: Buffer.alloc(0) }));
  refuses('a seat view', () => payload({ record_type: 'seat_view', payload: Buffer.alloc(0) }));
  refuses('a table', () => table({ seats: { columns: [], rows: [] } }, 'seats'));
  refuses('a memory table', () => table({ ai_memory: { columns: [], rows: [] } }, 'ai_memory'));
  refuses('a config key', () => config({ game_config: { columns: ['key', 'value'], rows: [] } }, 'ai_memory_text'));
  refuses('a record query', () => records('commander_strategy'));
  console.log('Self-check passed.');
}

if (process.argv[2] === '--self-check') {
  selfCheck();
} else {
  const [output, ...matches] = process.argv.slice(2);
  if (!output || matches.length === 0) throw new Error('Usage: node extract-recorded-battles.cjs <output folder> <name>=<copy> ...');
  fs.mkdirSync(output, { recursive: true });
  let appVersion;
  const files = Object.fromEntries(matches.map((match) => {
    const separator = match.indexOf('=');
    const name = match.slice(0, separator);
    const made = extract(name, match.slice(separator + 1), output);
    appVersion = made.appVersion;
    return [name, made.entry];
  }));
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion, files }, null, 2)}\n`);
}
