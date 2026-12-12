// Exports the reference's loaded maps and starting positions. Run it in a compiled copy of the reference at its tag.
// Usage: node export-scenarios.cjs <output folder>
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const { withTempGameDb } = from('main/testSupport/withTempGameDb');
const { listScenarioHomeRegions, getScenarioHomeRegionHexes, installedSideGroups } = from('main/regionScenario');
const { activeGameMap } = from('shared/activeGameMap');
const { REGIONAL_RULES_BY_ID } = from('shared/regionalRulesCatalog');

const SEED = 12345;
const MAX_SIDES = 4;
const output = process.argv[2];
const sha256 = (text) => crypto.createHash('sha256').update(text, 'utf8').digest('hex');
const all = (sql) => gameDbOps.getAll(sql);

/** Starts one match in a temporary database and returns what `read` returns. */
function start(mapId, homes, kinds, read) {
  const key = mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: null, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const seats = homes.map((home, index) =>
    kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home });
  let result;
  withTempGameDb('aw-scenario-', () => { result = read(); },
    { reset: { gameMapId: mapId, seats, gameSeed: SEED, gameSize: 'small' } });
  return result;
}

/** Reads the loaded map. Tactical features are too many to list, so they are counted and hashed. */
function readMap() {
  const infrastructure = new Map(all('SELECT * FROM res_s_infrastructure').map((row) => [row.h3_index, row]));
  const features = all(`SELECT h3_index, terrain_kind, is_urban, is_airport, is_seaport
    FROM res_t_feature_overrides ORDER BY h3_index`)
    .map((row) => `${row.h3_index},${row.terrain_kind},${row.is_urban},${row.is_airport},${row.is_seaport}\n`);
  const groups = installedSideGroups() ?? listScenarioHomeRegions().map((name) => ({ id: name, displayName: name }));
  return {
    profile: activeGameMap(),
    homes: groups.map((group) => ({ ...group, hexes: getScenarioHomeRegionHexes(group.id) })),
    hexes: all('SELECT * FROM hexes ORDER BY h3_index').map((row) => {
      const counts = infrastructure.get(row.h3_index);
      return [row.h3_index, row.terrain_kind, row.map_role, counts.urban_hex_count, counts.airport_count, counts.seaport_count];
    }),
    features: { count: features.length, sha256: sha256(features.join('')) },
  };
}

/** Reads the seats, units and control at the start of turn 1. */
function readStart() {
  return {
    seats: all('SELECT seat_id, seat_order, kind, home_region, doctrine FROM seats ORDER BY seat_order'),
    units: all('SELECT * FROM units ORDER BY rowid'),
    control: all('SELECT h3_index, controller_player_id FROM res_s_control ORDER BY h3_index')
      .map((row) => [row.h3_index, row.controller_player_id]),
  };
}

/** Writes one golden file and returns its manifest entry. */
function write(name, cases) {
  const text = cases.map((entry) => `${JSON.stringify(entry)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: cases.length, sha256: sha256(text) };
}

const maps = [];
const starts = [];
const addStart = (mapId, homes, kinds) => {
  starts.push({ args: [mapId, homes, kinds, SEED], result: start(mapId, homes, kinds, readStart) });
};
for (const mapId of ['global', ...Object.keys(REGIONAL_RULES_BY_ID).sort()]) {
  const oneHuman = ['human', 'ai', 'ai', 'ai'];
  let ids;
  if (mapId === 'global') {
    withTempGameDb('aw-scenario-', () => { ids = listScenarioHomeRegions(); });
  } else {
    const manifest = path.join('data', 'generated', 'regions', mapId, 'region_manifest.json');
    ids = JSON.parse(fs.readFileSync(manifest, 'utf8')).side_groups.map((group) => group.id);
  }
  maps.push({ args: [mapId], result: start(mapId, ids.slice(0, 2), oneHuman, readMap) });
  for (let index = 0; index < ids.length; index += MAX_SIDES) {
    const first = Math.max(0, Math.min(index, ids.length - MAX_SIDES));
    addStart(mapId, ids.slice(first, first + MAX_SIDES), oneHuman);
  }
}
addStart('global', ['Eastern Europe', 'Northern Europe', 'Western Europe', 'Southern Europe'], ['human', 'ai', 'ai', 'ai']);
addStart('western_europe', ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'], ['ai', 'ai', 'ai']);

fs.mkdirSync(output, { recursive: true });
const files = { maps: write('maps', maps), starts: write('starts', starts) };
const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
