// Extracts the AI's operations from full-detail saved matches: their units, ships, hexes and turns. It reads no prompt, reply, message or plan text.
// Run it in a compiled copy of the reference, which holds h3-js.
// Usage: node extract-recorded-operations.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');
const { latLngToCell } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

const [output, ...matches] = process.argv.slice(2);
const STRATEGIC_RESOLUTION = 1;
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** Turns one recorded table, which is a column list and rows, into objects. */
const table = (tables, name) => tables[name].rows.map((row) => Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

/** Keeps the fields of one operation that name units, ships, hexes, turns and its stage. */
const operationFacts = (operation) => ({
  id: operation.id, method: operation.method, purpose: operation.purpose ?? null, phase: operation.phase, source: operation.source,
  objective: operation.objectiveH3, muster: operation.musterH3, landing: operation.landingH3, units: operation.unitIds, carriers: operation.carrierIds,
  launchedTurn: operation.launchedTurn, phaseTurn: operation.phaseTurn, minGroundUnits: operation.minGroundUnits ?? null,
  sailWatch: operation.sailWatch ?? null, landingRepicked: operation.landingRepicked === true,
});

/** Reads the stored operations of every seat from a recorded state. */
function operationsOf(tables) {
  const row = table(tables, 'game_config').find((entry) => entry.key === 'operations');
  const stored = row ? JSON.parse(row.value) : {};
  return Object.keys(stored).sort(byText).map((seat) => [seat, stored[seat].map(operationFacts)]);
}

/** Reads the kind and target hex of the standing orders of the units that an operation uses. */
function ordersOf(tables, unitIds) {
  return table(tables, 'standing_orders').filter((row) => unitIds.has(row.unit_id)).map((row) => {
    const params = JSON.parse(row.params);
    const target = params.destination ?? params.defendHex;
    return [row.unit_id, row.order_type, target ? latLngToCell(target[0], target[1], STRATEGIC_RESOLUTION) : null, row.status];
  }).sort((left, right) => byText(left[0], right[0]));
}

/** Reads the units aboard a carrier. */
const cargoOf = (tables) => table(tables, 'unit_transport_assignments').map((row) => [row.land_unit_id, row.naval_unit_id]).sort((left, right) => byText(left[0], right[0]));

/** Compares the last state of each turn's planning with the first state of the next turn. */
function extract(file) {
  const db = new DatabaseSync(file, { readOnly: true });
  const states = db.prepare("SELECT turn_number, payload FROM match_records WHERE record_type = 'state' AND scope = 'strategic' ORDER BY record_id").all()
    .map((row) => ({ turn: row.turn_number, tables: JSON.parse(zlib.inflateSync(row.payload).toString('utf8')).tables }));
  db.close();
  const rows = [];
  for (let index = 1; index < states.length; index += 1) {
    const [before, after] = [states[index - 1], states[index]];
    if (after.turn !== before.turn + 1) continue;
    const stored = operationsOf(before.tables);
    const next = operationsOf(after.tables);
    const units = new Set([...stored, ...next].flatMap(([, operations]) => operations.flatMap((operation) => [...operation.units, ...operation.carriers])));
    rows.push({ args: { turn: before.turn }, result: { before: stored, after: next, ordersBefore: ordersOf(before.tables, units), ordersAfter: ordersOf(after.tables, units), cargoBefore: cargoOf(before.tables), cargoAfter: cargoOf(after.tables) } });
  }
  return rows;
}

const files = {};
fs.mkdirSync(output, { recursive: true });
for (const match of matches) {
  const [name, file] = match.split('=');
  const rows = extract(file);
  const text = rows.map((row) => `${JSON.stringify(row)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  files[name] = { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ files }, null, 2)}\n`);
