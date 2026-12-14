// Extracts which agreements the AI commanders of full-detail saved matches held at the start of each recorded state: kind, sides, turns and status.
// It reads no prompt, reply or message, and leaves out the numbers, terms, reasons, intents and zones of the agreements.
// Usage: node extract-recorded-agreements.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

const [output, ...matches] = process.argv.slice(2);

/** Turns one recorded table, which is a column list and rows, into objects. A match recorded before the table existed has none. */
const table = (tables, name) => (tables[name]?.rows ?? []).map((row) => Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

/** Reads every recorded state of a match's planning, in order. */
function extract(file) {
  const db = new DatabaseSync(file, { readOnly: true });
  const states = db.prepare("SELECT turn_number, payload FROM match_records WHERE record_type = 'state' AND scope = 'strategic' ORDER BY record_id").all();
  db.close();
  return states.map((row) => {
    const { tables } = JSON.parse(zlib.inflateSync(row.payload).toString('utf8'));
    const agreements = table(tables, 'side_agreements').sort((left, right) => left.agreement_id - right.agreement_id)
      .map((entry) => ({ kind: entry.kind, seat: entry.seat_id, counterpart: entry.counterpart_seat_id, startTurn: entry.start_turn, endTurn: entry.end_turn, status: entry.status }));
    return { args: { turn: row.turn_number }, result: agreements };
  });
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
