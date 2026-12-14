// Extracts what the replay of an Electron recording reads, for the port's tests. It reads no prompt, reply or message,
// and it refuses to write any text that is not a game fact: no nickname, area name, country name or model name.
// Usage: node extract-recorded-replay.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
//        node extract-recorded-replay.cjs --self-check
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

/** The 24 map IDs of the port. Home IDs of the global map are the same words. */
const MAP_IDS = new Set(['global', 'western_europe', 'southern_europe', 'northern_europe', 'eastern_europe', 'northern_america',
  'central_america', 'caribbean', 'south_america', 'maghreb', 'libya_egypt_sudan', 'west_africa_coast', 'middle_africa_north',
  'middle_africa_south', 'horn_and_great_lakes', 'southern_east_africa', 'southern_africa', 'western_asia_north', 'central_asia',
  'southern_asia_west', 'southern_asia_east', 'eastern_asia', 'south_eastern_asia', 'australia_new_zealand']);
/** The IDs of the homes of the global map, which are the names of its regions. */
const HOME_IDS = new Set(['Antarctica', 'Australia and New Zealand', 'Caribbean', 'Central America', 'Central Asia', 'Eastern Africa',
  'Eastern Asia', 'Eastern Europe', 'Melanesia', 'Micronesia', 'Middle Africa', 'Northern Africa', 'Northern America', 'Northern Europe',
  'Polynesia', 'Seven seas (open ocean)', 'South America', 'South-Eastern Asia', 'Southern Africa', 'Southern Asia', 'Southern Europe',
  'Western Africa', 'Western Asia', 'Western Europe']);
/** The words that enum members may hold. */
const ENUM_WORDS = new Set(['strategic', 'ai', 'human', 'small', 'medium', 'large', 'last_side_standing', 'most_city_hexes_at_turn_limit',
  'turn_limit', 'mutual_elimination', 'ended_by_human', 'home_control', 'no_city_hexes', 'home_cities_destroyed', 'low', 'high',
  'ranged', 'airStrike', 'urban', 'airport', 'seaport', 'infantry', 'armor', 'naval', 'air', 'missile', 'airStrike',
  'antiAir', 'infrastructureCounterFire', 'returnFire', 'meleeAttack', 'meleeDefense', 'neutral', 'view', 'resolution', 'expected']);
const SEAT_IDS = new Set(['human', 'opponent', 'opponent2', 'opponent3', 'opponent4', 'neutral', '']);
const H3 = /^[0-9a-f]{15}$/;
const UNIT = /^[ha][1-6]-[itnam][1-9][0-9]*$/;
const AREA_CODE = /^[A-Z]{2}(-[A-Z0-9]{1,3})?$/;
/** Every property name that the extract may hold. */
const NAMES = new Set(['args', 'result', 'turnNumber', 'gameSize', 'victory', 'rule', 'turnLimit', 'fogOfWarEnabled', 'gameOver', 'winner',
  'gameEndReason', 'gameMap', 'id', 'startMonth', 'originBonusEnabled', 'originBonusLevel', 'terrainBonusEnabled', 'terrainBonusLevel',
  'weatherBonusEnabled', 'weatherBonusLevel', 'techBonusEnabled', 'techBonusLevel', 'seats', 'seatId', 'seatOrder', 'kind', 'homeRegion',
  'outTurn', 'outBy', 'outReasons', 'place', 'units', 'player', 'h3Index', 'displayOrder', 'embarkedOnCarrierUnitId', 'isMercenary', 'origin',
  'birthSubdivisionCode', 'birthCountryCode', 'strategicControl', 'controllerPlayerId', 'strategicInfrastructure', 'urbanHexCount',
  'airportCount', 'seaportCount', 'fortifiedCount', 'missileLaunches', 'unitId', 'fromH3Index', 'targetH3Index', 'sightCues', 'isNewContact',
  'airStrikeMoves', 'returnsToBase', 'airDropMoves', 'infantryUnitIds', 'rangedResolutionShotLines', 'toH3Index', 'lineStyle', 'removedUnits',
  'missileStrikeRemovedUnits', 'airStrikeRemovedUnits', 'rangedRemovedUnits', 'meleeRemovedUnits', 'humanMoves', 'aiMoves', 'pathH3Indexes',
  'airStrikeDiceRolls', 'rangedDiceRolls', 'meleeDiceRolls', 'unitType', 'anchorH3Index', 'face', 'threshold', 'infrastructureType',
  'controlLossLightningHexes', 'airStrikeHexes', 'airStrikeCasualtyHexes', 'rangedCombatHexes', 'rangedCasualtyHexes', 'meleeCombatHexes',
  'meleeCasualtyHexes', 'combatHexes', 'casualtyHexes', 'control', 'infrastructure']);

/** Tells whether one string is a game fact. Nothing else may be written. */
const isFact = (text) => H3.test(text) || UNIT.test(text) || SEAT_IDS.has(text) || MAP_IDS.has(text) || HOME_IDS.has(text) || AREA_CODE.test(text) || ENUM_WORDS.has(text);

/** Walks a whole value and throws, naming the property and the turn and never the value, for any name or string that is not allowed. */
function assertFacts(value, turn, property = 'root') {
  if (Array.isArray(value)) value.forEach((item) => assertFacts(item, turn, property));
  else if (value !== null && typeof value === 'object') {
    for (const [name, inner] of Object.entries(value)) {
      if (!NAMES.has(name)) throw new Error(`Turn ${turn}: the property '${name.length <= 40 && /^[A-Za-z0-9_]+$/.test(name) ? name : '(unnamed)'}' is not on the list`);
      assertFacts(inner, turn, name);
    }
  } else if (typeof value === 'string' && !isFact(value)) throw new Error(`Turn ${turn}: the property '${property}' holds a text that is not a game fact`);
}

const pick = (source, names) => Object.fromEntries(names.filter((name) => source[name] !== undefined).map((name) => [name, source[name]]));
const mapRows = (rows, names) => (Array.isArray(rows) ? rows : []).map((row) => pick(row, names));

/** Cuts a snapshot to the members that the replay reads. A nickname is left out. */
function cutView(snapshot) {
  return {
    ...pick(snapshot, ['turnNumber', 'gameSize', 'fogOfWarEnabled', 'gameOver', 'winner', 'gameEndReason', 'startMonth', 'originBonusEnabled',
      'originBonusLevel', 'terrainBonusEnabled', 'terrainBonusLevel', 'weatherBonusEnabled', 'weatherBonusLevel', 'techBonusEnabled', 'techBonusLevel']),
    victory: pick(snapshot.victory ?? {}, ['rule', 'turnLimit']),
    gameMap: pick(snapshot.gameMap ?? {}, ['id']),
    seats: snapshot.seats.map((seat) => ({ ...pick(seat, ['seatId', 'seatOrder', 'kind', 'outTurn', 'outBy', 'outReasons', 'place']), homeRegion: seat.homeRegion })),
    units: snapshot.units.map((unit) => ({ ...pick(unit, ['id', 'player', 'h3Index', 'displayOrder', 'embarkedOnCarrierUnitId', 'isMercenary']), origin: pick(unit.origin ?? {}, ['birthSubdivisionCode', 'birthCountryCode']) })),
    strategicControl: mapRows(snapshot.strategicControl, ['h3Index', 'controllerPlayerId']),
    strategicInfrastructure: mapRows(snapshot.strategicInfrastructure, ['h3Index', 'urbanHexCount', 'airportCount', 'seaportCount', 'fortifiedCount']),
  };
}

/** Cuts a result to the members that the animation reads, and the hex lists that decide Electron's stages. */
function cutResolution(result) {
  const removed = (rows) => mapRows(rows, ['id', 'player', 'h3Index']);
  return {
    missileLaunches: mapRows(result.missileLaunches, ['unitId', 'player', 'fromH3Index', 'targetH3Index']),
    sightCues: mapRows(result.sightCues, ['seatId', 'fromH3Index', 'toH3Index', 'isNewContact']),
    airStrikeMoves: mapRows(result.airStrikeMoves, ['unitId', 'player', 'fromH3Index', 'targetH3Index', 'returnsToBase']),
    airDropMoves: mapRows(result.airDropMoves, ['unitId', 'player', 'fromH3Index', 'targetH3Index', 'returnsToBase', 'infantryUnitIds']),
    rangedResolutionShotLines: mapRows(result.rangedResolutionShotLines, ['fromH3Index', 'toH3Index', 'lineStyle']),
    removedUnits: removed(result.removedUnits),
    missileStrikeRemovedUnits: removed(result.missileStrikeRemovedUnits),
    airStrikeRemovedUnits: removed(result.airStrikeRemovedUnits),
    rangedRemovedUnits: removed(result.rangedRemovedUnits),
    meleeRemovedUnits: removed(result.meleeRemovedUnits),
    humanMoves: mapRows(result.humanMoves, ['unitId', 'fromH3Index', 'toH3Index', 'player', 'pathH3Indexes']),
    aiMoves: mapRows(result.aiMoves, ['unitId', 'fromH3Index', 'toH3Index', 'player', 'pathH3Indexes']),
    airStrikeDiceRolls: mapRows(result.airStrikeDiceRolls, ['kind', 'player', 'unitType', 'anchorH3Index', 'face', 'threshold', 'infrastructureType']),
    rangedDiceRolls: mapRows(result.rangedDiceRolls, ['kind', 'player', 'unitType', 'anchorH3Index', 'face', 'threshold', 'infrastructureType']),
    meleeDiceRolls: mapRows(result.meleeDiceRolls, ['kind', 'player', 'unitType', 'anchorH3Index', 'face', 'threshold', 'infrastructureType']),
    controlLossLightningHexes: result.controlLossLightningHexes ?? [],
    ...Object.fromEntries(['airStrikeHexes', 'airStrikeCasualtyHexes', 'rangedCombatHexes', 'rangedCasualtyHexes', 'meleeCombatHexes',
      'meleeCasualtyHexes', 'combatHexes', 'casualtyHexes'].map((name) => [name, result[name] ?? []])),
  };
}

/** Turns one recorded table, which is a column list and rows, into objects. Only the named columns are kept. */
const table = (tables, name, columns) => {
  const source = tables[name];
  const indexes = columns.map((column) => source.columns.indexOf(column));
  if (indexes.includes(-1)) throw new Error(`The table ${name} lacks a column that the replay needs`);
  return source.rows.map((row) => indexes.map((index) => row[index]));
};

/** What a state frame says, from only the three tables that the check needs. */
function cutExpected(frame) {
  const tables = frame.tables;
  return {
    units: table(tables, 'units', ['id', 'player', 'h3_index']).sort((a, b) => (a[0] < b[0] ? -1 : 1)),
    control: table(tables, 'res_s_control', ['h3_index', 'controller_player_id']).filter((row) => row[1]).sort((a, b) => (a[0] < b[0] ? -1 : 1)),
    infrastructure: table(tables, 'res_s_infrastructure', ['h3_index', 'urban_hex_count', 'airport_count', 'seaport_count', 'fortified_count'])
      .sort((a, b) => (a[0] < b[0] ? -1 : 1)),
  };
}

/** Reads one payload. */
const unpack = (blob) => JSON.parse(zlib.inflateSync(blob).toString('utf8'));

/** Builds the lines of one saved match. */
function extract(save) {
  const db = new DatabaseSync(save, { readOnly: true });
  const events = db.prepare(`SELECT record_type, turn_number, payload FROM match_records
    WHERE kind = 'event' AND scope = 'strategic' AND visibility = 'engine' AND format_version = 1
    AND record_type IN ('view_snapshot', 'resolution_view') ORDER BY record_id`).all();
  const frames = db.prepare(`SELECT turn_number, payload FROM match_records
    WHERE kind = 'frame' AND record_type = 'state' AND scope = 'strategic' ORDER BY record_id`).all();
  const appVersion = db.prepare(`SELECT payload FROM match_records WHERE record_type = 'match_started' ORDER BY record_id LIMIT 1`).all()
    .map((row) => unpack(row.payload).appVersion)[0];
  const lines = [];
  const positions = { view: 0, resolution: 0 };
  const lastTurn = Math.max(...events.filter((row) => row.record_type === 'view_snapshot').map((row) => row.turn_number));
  for (const row of events) {
    const payload = unpack(row.payload);
    if (row.record_type === 'view_snapshot') {
      lines.push({ args: ['view', row.turn_number, positions.view++], result: cutView(payload.snapshot) });
    } else if (payload.kind === 'strategic') {
      lines.push({ args: ['resolution', row.turn_number, positions.resolution++], result: cutResolution(payload.result) });
    }
  }
  const turns = [...new Set(frames.map((frame) => frame.turn_number))].sort((a, b) => a - b);
  for (const turn of turns) {
    const ofTurn = frames.filter((frame) => frame.turn_number === turn);
    const frame = ofTurn[turn === lastTurn ? ofTurn.length - 1 : 0];
    lines.push({ args: ['expected', turn, 0], result: cutExpected(unpack(frame.payload)) });
  }
  db.close();
  for (const line of lines) assertFacts(line, line.args[1]);
  return { lines, appVersion, turns: turns.length };
}

/** Checks the walk with samples, and exits with 1 when one gets the wrong verdict. */
function selfCheck() {
  const clean = { args: ['view', 1, 0], result: { seats: [{ seatId: 'opponent', homeRegion: 'Eastern Asia' }], units: [{ id: 'a1-i1', h3Index: '81003ffffffffff', origin: { birthCountryCode: 'US' } }] } };
  const samples = [
    ['a clean sample', clean, true],
    ['a nickname', { args: ['view', 1, 0], result: { seats: [{ seatId: 'opponent', nickname: 'Somebody' }] } }, false],
    ['a nickname in a known property', { args: ['view', 1, 0], result: { seats: [{ seatId: 'Somebody Else' }] } }, false],
    ['a sentence where an enum belongs', { args: ['view', 1, 0], result: { gameSize: 'a long free sentence' } }, false],
    ['an unknown property', { args: ['view', 1, 0], result: { commanderNote: 'low' } }, false],
  ];
  let failed = false;
  for (const [name, sample, expected] of samples) {
    let passed = true;
    try { assertFacts(sample, 0); } catch { passed = false; }
    if (passed !== expected) { console.error(`Wrong verdict for ${name}`); failed = true; }
  }
  if (failed) process.exit(1);
  console.log('The self-check passed.');
}

if (process.argv[2] === '--self-check') {
  selfCheck();
} else {
  const [output, ...matches] = process.argv.slice(2);
  const built = Object.fromEntries(matches.map((match) => {
    const separator = match.indexOf('=');
    return [match.slice(0, separator), extract(match.slice(separator + 1))];
  }));
  fs.mkdirSync(output, { recursive: true });
  const files = Object.fromEntries(Object.entries(built).map(([name, { lines, turns }]) => {
    const text = lines.map((line) => `${JSON.stringify(line)}\n`).join('');
    fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9, mtime: 0 }));
    return [name, { cases: lines.length, turns, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') }];
  }));
  const appVersion = Object.values(built)[0].appVersion;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion, files }, null, 2)}\n`);
}
