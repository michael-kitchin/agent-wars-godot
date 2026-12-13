# Execution Plan: Combat and Air Power

## Goal

Build Milestone G3.3 of `doc/devleopment-plan-godot-v2.md`: the full resolution order, missiles, air strikes, air drops, ferries, ranged fire, head-on contact, melee with two or more sides, sieges, bonuses, weather, tech, rubble and infrastructure loss. When it's done, units fight in a hosted match, every seat can give every kind of combat order through one path, and all 27 recorded turns are compared whole, from the orders to the next turn.

The phases follow the order in which a turn resolves. Each resolution phase adds one step and replays the same 87 reference turns (27 recorded and 60 exported) up to that step. So a wrong die shows up in the phase that caused it.

| Phase | Result | Depends on |
|---|---|---|
| 1 | Combat facts of the two recorded matches, committed | Nothing |
| 2 | 60 crowded turns, automatic fire and weather exported from the reference, committed | Nothing |
| 3 | Match bonuses, calendar, weather and majority areas on the map | 2 |
| 4 | Weather in moves and routes, tech in mercenary prices | 3 |
| 5 | Rubble, damage and queue pruning in the state | 3 |
| 6 | Carriers, and what they change in orders, payroll, hires and dismissals | 4, 5 |
| 7 | The order set, and the check of each kind of order | 6 |
| 8 | Ferry routes, the check of a whole set, and states built from the exported turns | 2, 7 |
| 9 | Automatic fire from standing orders | 8 |
| 10 | Hit numbers, dice, fortification absorb and the combat ledger | 5, 7 |
| 11 | Missiles, and the test that replays reference turns | 1, 8, 10 |
| 12 | Air strikes and counter-fire | 11 |
| 13 | Air drops | 12 |
| 14 | Ranged fire and return fire | 9, 13 |
| 15 | Head-on contact, moves and ferries | 14 |
| 16 | Melee and sieges | 15 |
| 17 | The whole turn, and the exported turns compared whole | 16 |
| 18 | The recorded turns compared whole | 17 |
| 19 | Combat reports and views for each seat | 18 |
| 20 | The host and the commanders use order sets | 19 |
| 21 | Scripted seats fight, and the runner proves it | 20 |
| 22 | Remaining documents | 21 |

### What This Milestone Doesn't Change

- `AgentWars.Godot` and `AgentWars.Presentation`. Another session works there, in its own worktree. They don't use the types that change here, so a build is enough to show it.
- `AgentWars.Core.Tests/Support/PackFolder.cs`. That session links it.
- The existing extracts and exports in `reference/`. New files go into new folders.
- The reference repository, `F:\Data` and the recorded matches.

### Out of Scope

| Left out | Where it belongs |
|---|---|
| Tactical battles, the choice to fight or ignore one, the battle's draws, entry from a strategic march, rubble made inside a battle | G3.7 |
| Embark and disembark orders, transport slots, cargo display, `prepareNeutralTransportsForTurn`, auto-embark | G3.4 |
| `advanceOperationsAfterTurn`, the tempo rule, `readHoldAutomaticFireAgainstSeatIds` (the owners an AI spares), loss notes for prompts | G3.5 |
| Sight cues, kill edges, playback moves, toast and tooltip text, `formatGameDate`, range perimeters | G4 |
| A screen or option where the host picks the bonuses | The client, G4. The setting itself exists after Phase 3 |

### Where Battles and Cargo Begin and End

Both appear in the recordings although they aren't built here. These facts come from the reference's code and from all 27 recorded turns.

- **Battles.** The reference looks for a battle after movement. When one starts in a hex, strategic melee and siege leave out **exactly that hex**. Everything else in the turn is finished first, and the turn number goes up. The battle's beats are recorded under the next turn number, before the next turn's `strategicTurn` input. So a battle lies wholly between two recorded turns. Comparing from that input to the first `state` of the next turn needs no battle rule at all.
- **The battle hex is an argument.** The internal turn method takes a set of hexes left to a battle. It's empty in play until G3.7, so strategic dice settle every contested hex. A recorded test passes the recorded `battleHex`. The shuffle of the sides still counts the units in that hex, because the reference shuffles before it skips.
- **No drawn number is lost at a battle choice.** The reference opens the combat stream a second time and skips the draws already used. The extractor proved that the second list starts where the first ended on every turn. One continuous stream gives the same numbers.
- **Cargo in a turn.** A carried unit follows its ship or air unit, is lost with it, lands in an air drop, and takes no part in fights at sea or in an air unit. Those effects are built here, on one new field, `MatchUnit.Carrier`.
- **Cargo between turns.** No recorded turn has an embark order. 48 units board and 15 land at the end of a recorded turn, always on their own hex. The last step of the reference's turn, `advanceOperationsAfterTurn`, does that for the AI. It changes no position. Each of the 63 units belongs to an operation that the match stored, and no unit that lands had a move order. So compare every unit's hex exactly, and compare cargo as Phase 18 says.

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. **The C# in this plan leaves comments out only to save space. Copied without them, it breaks the rule.**
2. Run everything from the repository root, and do the phases in order. Commit only if your run's instructions permit it, one commit per phase, after its **Verify** section passes. Stage by file name, never with `git add -A` or `git commit -a`. Never stage `agent-wars-godot.code-workspace`.
3. Never put phase numbers or other labels from this plan in commit messages, the pull request, code, configuration, `doc/` or the decisions log. Milestone names such as G3.3 are allowed only in `doc/` and `README.md`. They are **not** allowed in commit messages, code or comments. Describe the work instead.
4. A `GameMap` is an immutable value that its user receives as a parameter. Add no static field that holds a map, a match, a seat list or a cache of either.
5. **Every seat is a peer.** No code may assume one human seat, a number of sides, or that a match has an AI seat. The reference's `'human'` paths and its AI paths become one path. A rule may ask for a seat's kind only where the port already does: the default of `AvoidsEnemies`, and `ReferenceSeatText`.
6. `AgentWars.Core` never references Godot, and only `AgentWars.Core/Geometry` uses the H3 library. Stay out of `AgentWars.Godot` and `AgentWars.Presentation`, and never touch the worktree `agent-wars-godot-map`.
7. Log as rule 2 says: one `GameLog.Debug` line for each public method that does work, `GameLog.Trace` for one that only reads, and `GameLog.Error` with the exception where one is caught. Never log once per hex, unit or die: inside loops, call private or internal helpers that don't log.
8. Build with no warnings. Don't suppress one to get a clean build, and don't use the null-forgiving `!`.
9. Keep files at 600 lines or fewer and methods at six parameters or fewer. A record with more than six members uses `init` properties. `HostSession.cs` has 574 lines and `ProductionPass.cs` 541, so move code out before you add much.
10. Where a step gives an order, use that exact order. Sort text with `StringComparer.Ordinal`. A `Dictionary`, `FrozenDictionary` or `HashSet` has no order, so never let the order of one reach a result or a draw. `SeatId` and `Owner` don't implement `IComparable`, so never key a sorted collection by them. `HexCell`, `UnitId` and `UnitType` compare, and `HexCell` order equals the reference's text order of cells.
11. **`UnitId` compares by number, so `a1-i2` comes before `a1-i10`. The reference sorts unit IDs as text, which puts `a1-i10` first.** Where this plan says *text order*, sort by `ToString()` with `StringComparer.Ordinal`. Where it says *creation order*, keep the order of `state.Units`, which is the reference's table order.
12. **Draws decide everything.** One extra, missing or moved draw changes all later dice of the turn. Draw only where a step says so, and never draw to decide something that has one possible answer unless the step says the reference does.
13. A record that holds an `ImmutableArray` or a dictionary doesn't compare by content. Tests compare the parts, not whole states.
14. Never change a golden value, an extract, or an expected value taken from a reference test, and never leave a case out to make a test pass. A difference you can't explain is a bug in the port. The user allows a difference that is explained and harmless: keep it only when you can name its cause and show that it changes no outcome. Then write it in `doc/combat-rules-v4.md` and the decisions log, and give the test a named exception for that one case. If you can't explain it, stop and report it.
15. The reference clone is `../agent-wars-public`. It is read-only, and its working tree is **newer than the tag**. Always read it with `git -C ../agent-wars-public show v3.10.3:<path>`. Paths below that start with `src/` are reference paths.
16. **Open every reference file a phase names before you write its code.** Never report a reference file as empty, missing or already covered without opening it at the tag and naming what you found.
17. When a phase names a reference test file, port its cases with the same meaning. Many of these files have no `test(...)` calls: each block of asserts is a case, so the counts below are of what the file separates. Replace `'human'` and `'opponent'` with seat IDs. Skip only cases whose code is out of scope, and name each one in your report.
18. Run only the tests each phase names. The final review runs the full suites.
19. Keep temporary files in a new folder of your own in your scratchpad. Below, `$SCRATCH` is that folder.
20. Never read, print or export AI prompts, replies or messages from a recorded match. The extractor in Phase 1 lists the record types it may open. Don't add to that list.
21. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase before you commit. Add the table `G3.3 Combat and Air Power` with the first phase, in the layout of the G3.2 one. Name rows by what they build, and leave the hours blank.
22. If the code must differ from this plan, make the change, then log it as a decision.
23. When a phase makes a statement in `doc/`, `AGENTS.md`, `README.md` or `reference/README.md` wrong, correct it in the same phase. This includes the row of **Ported So Far** in `doc/combat-rules-v4.md` for the rules you ported. Keep those edits to single lines, because another session edits the same status paragraphs. Phase 22 only checks the whole set.

## Facts Checked While Planning

- **Both scripts in Phases 1 and 2 were run.** Both were run a second time in full and gave the same files. The checksums and counts below are from those runs.
- **The combat dice are proven to come from one stream.** For every recorded turn, the recorded dice faces equal `floor(draw * 20) + 1` of the recorded combat draws, in order. The draws without a die are missile rolls, fortification and rubble picks, and shuffles.
- **The running reference confirms what it was given.** The exporter reads back the stored orders, standing orders and bonuses, and stops when they differ. This already caught one case: a march to the unit's own hex returns success and stores nothing.
- **The G3.2 exports ran with all bonuses off, and the recordings with all four at low.** So a `MatchSettings` without bonuses must mean *off*, or the older tests change.

### What Each Check Covers

| Rule | Recorded turns (27) | Exported turns (60) | Ported tests |
|---|---|---|---|
| Seats | Four AI | One human and one or two AI | Any |
| Maps | Global | Global, Western Europe, Northern America | Small maps |
| Bonuses | All low | Off, low, high and mixed | Yes |
| Missiles, ranged, two-sided melee | Yes | Yes | Yes |
| Strikes on units and cities | Yes | Yes | Yes |
| Strikes on airports and seaports | None | Yes | Yes |
| Three-sided and four-sided melee | Few | Yes | Yes |
| Air drops onto enemies, shot down | None, the three recorded drops meet nobody | Yes, 74 | Yes |
| A strike at the base of a loaded air unit that was just shot down | Not counted | Yes, 21 | New test |
| Upkeep of a mercenary aboard a ship that is no mercenary | None | None | Yes |
| Sieges, fortification absorb | Four report rows | Yes | Yes |
| Cargo lost with its carrier | Yes | Yes | Yes |
| Ferries | Yes | Yes | Yes |
| Hexes left to a battle | Yes, 21 turns | None | One new test |
| Neutral's standing orders in combat | Two turns | None, Neutral has no orders | Yes |
| Fog | 13 turns | None | New tests |
| Several human seats, five or six sides | None | None, the reference can't play them | New tests |

Automatic fire has 15 exported cases of its own, and weather has 18.

---

## Phase 1: Combat Facts of the Two Recorded Matches

The recordings are `C:\Users\mcoyo\Documents\global-4x-gfl35-med-v3.10.3.agentwars` (fog off) and `...-v3.10.3+fow.agentwars` (fog on). They are read-only. Copies may already be in the scratchpad as `match\m.db` and `match2\m.db`. Otherwise copy them there first. Never commit a copy.

### Steps

1. Create `reference/recordings/extract-recorded-combat.cjs` with exactly this text:

```js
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
```

2. Run it with Node 24 on the two copies, with the output folder `reference/recordings/combat`:

```bash
node reference/recordings/extract-recorded-combat.cjs reference/recordings/combat fog-off=<copy> fog-on=<copy>
```

3. Compare `reference/recordings/combat/manifest.json` with these values. Stop if one differs.

| File | Cases | `sha256` of the uncompressed text |
|---|---|---|
| `fog-off` | 14 | `f1ca39bcc83798fd3530888579e723791bd02b4a9c4d8766fee441426c6a37e0` |
| `fog-on` | 13 | `9bc1fe58024b18f1ac7419a9dd61c94f73cab47ed3394d4e7453d554f326106e` |

4. Describe the folder in `reference/README.md`, after `recordings/`, with the fields below, how to write it again, and that it reads no prompt, reply or message. Add the command of the extractor next to `extract-recorded-turns.cjs` in **Reference Data** in `AGENTS.md`.
5. Add `AgentWars.Core.Tests/Support/RecordedCombat.cs` with `IReadOnlyList<RecordedCombatTurn> FogOff()` and `FogOn()`, where `RecordedCombatTurn(JsonElement Match, int Turn, JsonElement Result)`. Read the files as `RecordedMatches` does, through `new GoldenFile("RecordedCombat")`. **`GoldenFile` reads from the test output folder, so add this line to `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj`**, beside the line for `RecordedMatches`. The glob of that line is not recursive, so the new folder doesn't clash with it:

```xml
<None Include="..\reference\recordings\combat\*.gz;..\reference\recordings\combat\manifest.json" LinkBase="RecordedCombat" CopyToOutputDirectory="PreserveNewest" />
```
6. Extend `Support/RecordedMatchesFileTests.cs` so its check for text (`TheExtractsHoldNoForbiddenText`, which reads `AppContext.BaseDirectory/RecordedMatches`) also covers the `RecordedCombat` folder, and add `RecordedCombatFileTests` with the counts below.

The fields of one line, `{"args":[match, turn],"result":{...}}`, where `match` has the four bonus levels and `startMonth`:

| Field | Contents |
|---|---|
| `units` | Before the turn, in creation order: `[id, owner, cell, displayOrder, formedTurn, isMercenary, birthCell, birthTacticalCell]` |
| `cargo`, `cargoAfter` | `[landUnit, carrier]` |
| `rubble`, `rubbleAfter` | `[cell, isUrban, isAirport, isSeaport]`, with the features that the cell still has |
| `fortified`, `fortifiedAfter` | Tactical cells |
| `queues`, `progress` | Before the turn's bombing, in the formats of `strategic-rules/` |
| `neutralOrders` | Neutral's standing orders: `[unit, type, defendCell or null]` |
| `orders` | `[owner, {moves, ranged, strikes, ferries, launches, drops}]`, each row `[unit, cell]`, and `[unit, cell, targetType]` for strikes |
| `battleHex` | The hex left to a battle, or null |
| `combatSeed`, `combatDraws` | The combat stream of the turn |
| `headOnDraws` | `[seed, value]` for each head-on contact |
| `dice` | Air, ranged and melee dice: `[kind, owner, unitType or targetType, threshold, face, cell]` |
| `launches` | `[unit, target, urban, airports, seaports, fortifications, [airUnits]]` destroyed |
| `destroyed` | `[cell, targetType, rubbleCount, airUnits]` |
| `strikeLosses`, `rangedLosses`, `meleeLosses` | `[unit, owner, cell]`. `strikeLosses` holds the losses of the strikes and then those of the drops. Cargo is left out, except the infantry of a drop that was shot down: the air unit's row has the target hex, and the infantry rows have the base. Air units lost on the ground to a missile are only in `launches` |
| `ferries`, `drops` | `[unit, path]` and `[unit, target, returns, [infantry]]` |
| `fortificationLosses` | `[cell, owner, lost, remaining]` |
| `unitsAfter` | `[id, owner, cell]` at the start of the next turn |

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedCombatFileTests|FullyQualifiedName~RecordedMatchesFileTests"
git status --short
```

`RecordedCombatFileTests.HoldsTheRecordedFights` asserts these totals:

| Total | Fog off | Fog on |
|---|---|---|
| Turns, and turns with a battle hex | 14, 11 | 13, 10 |
| Combat draws, head-on draws | 1387, 11 | 1388, 10 |
| Moves, ranged orders, strikes | 873, 106, 52 | 901, 143, 64 |
| Ferry orders, launches, drops | 31, 12, 3 | 25, 25, 0 |
| Dice: `airStrike`, `antiAir`, `infrastructureCounterFire` | 40, 22, 14 | 49, 39, 2 |
| Dice: `ranged`, `returnFire` | 91, 25 | 108, 35 |
| Dice: `meleeAttack`, `meleeDefense` | 56, 60 | 50, 58 |
| Strike, ranged and melee losses | 26, 38, 22 | 42, 55, 26 |
| Infrastructure events, fortification rows, Neutral orders | 35, 4, 12 | 51, 0, 0 |

Commit: `Add the combat facts of the two recorded matches`

---

## Phase 2: Combat Turns Exported From the Reference

The recordings have no human seat, no regional map and no strike on an airport or seaport. This script plays crowded random turns in the running reference: one human and up to two AI seats, Neutral units, cargo, fortifications, queues, three maps, five sets of bonus levels and all start months.

### Steps

1. Create `reference/combat-rules/export-combat.cjs` with exactly this text:

```js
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
```

2. Build the compiled copy of the reference as `reference/README.md` describes for `strategic-rules/`. One may already be in the scratchpad as `reference-build`. Check that it has `dist/main/testSupport/withTempGameDb.js` and `data/generated/regions`. If not, build it. Never run or write anything in the reference clone.
3. From inside the compiled copy, run the script with Node 24. Set `TEMP` and `TMP` to a folder in `$SCRATCH`, and send the log to a file, because the reference writes a lot of it. It takes about 12 minutes, so run it in the background.

```bash
TEMP="$(cygpath -w "$SCRATCH")" TMP="$(cygpath -w "$SCRATCH")" node "$REPO/reference/combat-rules/export-combat.cjs" "$REPO/reference/combat-rules" > "$SCRATCH/export.log"
```

4. Compare `manifest.json` with these values. Stop if one differs.

| File | Cases | `sha256` of the uncompressed text |
|---|---|---|
| `turns` | 60 | `b6bd4ff822a28879b6c7066825b28fc16531cd86d6d4e0e8277d87f26cbac813` |
| `fire` | 15 | `d8b8203077dd90f63beec66e603e1b2f2511af5e6f61ae3958061bacf9e482e6` |
| `weather` | 18 | `031b1f4274fb115439ec6d46169509f342ef7aab12a8d6c7cd5d28aff1ad173d` |

5. Describe the folder in `reference/README.md`, add its command to **Reference Data** in `AGENTS.md`, and add `AgentWars.Core.Tests/Support/ExportedCombat.cs` (`Turns()`, `Fire()`, `Weather()`), each the list of `GoldenCase` that `new GoldenFile("ExportedCombat").Read(name)` returns. For `turns` and `fire`, `Args[0]` is the match and `Args[1]` the seed. For `weather`, `Args` is `[mapId, level, startMonth, turn]`. **Add this line to `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj`**, or the files never reach the test output:

```xml
<None Include="..\reference\combat-rules\*.gz;..\reference\combat-rules\manifest.json" LinkBase="ExportedCombat" CopyToOutputDirectory="PreserveNewest" />
```

The formats:

- **`turns`:** `args` is `[match, seed]`. `match` has `mapId`, `homes`, `kinds`, `levels` (`[origin, terrain, weather, tech]`) and `startMonth`. The game seed is `seed`, the turn is 1, the size is small and fog is off. `result` has `before`, `orders`, `after`, `combatDraws`, `headOnDraws`, `dice`, `launches`, `destroyed`, the three loss lists, `ferries`, `drops` and `fortificationLosses`, as in Phase 1.
- **A state** (`before`, `after`) has `turn`, `units`, `cargo`, `control`, `rubble`, `damaged` (`[cell, urban, airports, seaports]` left in hexes with rubble), `fortified` (cells), `queues`, `progress`, `credits` and `out`. No AI operation ran, so `after.cargo` is exactly what the turn left.
- **`fire`:** standing orders of one AI seat and what they generate. `result` has `before`, `owner`, `given` (`[unit, type, hex or unit or null, engageEnRoute or null]`), `moves`, `ranged` and `strikes`. Nothing is resolved. Moves follow from the orders too.
- **`weather`:** `args` is `[mapId, level, startMonth, turn]`. The level is of both weather and tech. `result` has `weather` (one state for each hex of the map in cell order), `tags` (`[cell, tags, techLevel]` for a birth in that cell) and `moves` (`[unitType, cell, destinations, target, turns or error]` for a unit without a birth cell).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedCombatFileTests"
git -C ../agent-wars-public status --short
```

`ExportedCombatFileTests` asserts these totals:

| Total over the 60 turns | Count |
|---|---|
| Combat draws, head-on draws | 5994, 11 |
| Launches, infrastructure events, fortification rows | 97, 189, 105 |
| Infrastructure events: urban, airport, seaport | 86, 52, 51 |
| Ferries, drops, drops shot down | 70, 158, 74 |
| Dice: `airStrike`, `antiAir` | 151, 140 |
| Dice: `infrastructureCounterFire` from urban, airport, seaport | 25, 30, 36 |
| Dice: `ranged`, `returnFire` | 447, 475 |
| Dice: `meleeAttack`, `meleeDefense` | 573, 712 |
| Strike, ranged and melee losses | 247, 351, 371 |
| Cargo pairs before and after | 750, 378 |
| Orders of the human seat: moves, ranged, strikes, ferries, launches, drops | 268, 187, 64, 34, 35, 68 |
| Orders of the AI seats, in the same order | 449, 309, 101, 56, 62, 112 |
| `fire`: cases, given orders, moves, ranged attacks, strikes | 15, 253, 73, 45, 30 |
| `weather`: cases | 18 |

The reference clone's status must be the same as before the run.

Commit: `Add combat turns exported from the reference`

---

## Phase 3: Match Bonuses, the Calendar, Weather and Majority Areas

Open first: `src/shared/weatherBonusRules.ts`, `src/shared/weatherBonusTypes.ts`, `src/shared/gameCalendar.ts` (`gameDateForTurn`, `weeklyDate`, `parseStartMonth`), `src/main/weather/weatherPackLoad.ts`, `src/main/unitOrigin/strategicMajorityCountry.ts`, `src/main/unitOrigin/tacticalOriginAreas.ts` (`loadTacticalOriginAreas`, `majorityOriginId`), and `src/shared/techBonusRules.ts`.

### Steps

1. Add the settings in a new namespace `AgentWars.Core.Bonuses`:

```csharp
public enum BonusLevel { Off, Low, High }

public sealed record MatchBonuses(BonusLevel Origin, BonusLevel Terrain, BonusLevel Weather, BonusLevel Tech, int StartMonth)
{
    public static MatchBonuses Off { get; } = new(BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1);
    public static MatchBonuses Default { get; } = new(BonusLevel.Low, BonusLevel.Low, BonusLevel.Low, BonusLevel.Low, 1);
}
```

2. Add `public MatchBonuses Bonuses { get; init; } = MatchBonuses.Off;` to `MatchSettings`. Keep its constructor, because many tests use it. `MatchSetup.Create` throws `ArgumentException` for a `StartMonth` outside 1 to 12. `HostedMatch.Settings` sets `Bonuses = MatchBonuses.Default`, the levels that the reference's new game screen starts with. That screen also picks a random start month. Here it stays January until the host can choose. The terrain bonus changes only tactical battles, so nothing reads `Terrain` yet. Say so in its comment.
3. Add `GameCalendar.DateFor(string mapId, int turn, int startMonth)`, which returns `GameDate(int Year, int MonthIndex, int? Day)`:
   - The global map is monthly: year `(turn - 1) / 12 + 1`, month index `(turn - 1 + startMonth - 1) % 12`, no day.
   - Every other map is weekly. Start on day 1 of the start month in year 1. Each turn adds 7 days and carries over the month's length. The year goes up after 12 months **elapsed**, not in January. February has 29 days when `(year - 1) % 4 == 0`, so year 1 is a leap year.
4. Read the weather pack. Add `PackPaths.StrategicWeather` (`terrain_res1_weather.json.zip` for the global map, `terrain_res_s_weather.json.zip` for a region), `WeatherPackJson` and an internal `WeatherYears.Build`. The format is `{"version":1,"records":[{"h3Index":"...","months":[{"display":"mild","countsAsHeat":false}, ...12 of them]}]}`, where `display` is `mild`, `rain`, `snow` or `heat`. **Its keys are camelCase, while `PackReader` expects snake_case**, so give the properties `[JsonPropertyName]`. Refuse another version, a wrong month count or an unknown state with `InvalidDataException`, as the other packs do.
5. Add to `GameMap`, as `init` properties with empty defaults so that its constructor stays: `Weather` (`FrozenDictionary<HexCell, ImmutableArray<WeatherMonth>>`) and `MajorityAreas` (`FrozenDictionary<HexCell, string>`). `WeatherMonth` is a `readonly record struct (WeatherState Display, bool CountsAsHeat)`, and `WeatherState` is `Mild, Rain, Snow, Heat`.
6. `MajorityAreas` holds, for each strategic hex, the area with the most tactical cells in it. A tie goes to the lowest text. On a regional map count `OriginAreas` by `Id`. On the global map count `BirthCountries` by `Name`. `GameMapLoader.cs` has 429 lines, so put this in an internal builder of its own.
7. Add `Bonuses/WeatherRules.cs`:
   - `StateAt(GameMap map, HexCell cell, int turn, int startMonth)`: the month's display state. A hex without a record is mild.
   - `TagsFor(GameMap map, HexCell? birthCell)`: count the birth hex's snow months and rain months by `Display`, and its heat months by `CountsAsHeat`. Keep the states with 3 months or more, the most first, ties in the order snow, heat, rain. Take 2, then list them in the order snow, rain, heat.
   - `Slows(UnitType, WeatherState, tags, BonusLevel)`: low is armor in snow or rain, and naval in snow. High adds armor in heat and naval in rain. A tag for the state exempts the unit.
   - The attack penalty is 3 at low and 5 at high. A ranged attack suffers only for armor in snow or heat at its own hex. An air strike suffers for snow, rain or heat at the base **or** the target. A tag exempts from that state only.
   - The range of one ferry hop is 4, or 2 when weather is on at any level, the hop's destination has snow, and the unit has no snow tag.
8. Add `Bonuses/TechRules.cs`: a unit is advanced when its birth hex's **printed** urban count (`StrategicHex.Infrastructure`, never the current one) is at least `MapRules.AdvancedMinUrbanCells`. A unit without a birth hex is basic. The attack bonus is 2 for an advanced unit at low or high. The defense bonus is 2 only at high.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~GameCalendarTests|FullyQualifiedName~WeatherRulesTests|FullyQualifiedName~WeatherPackTests|FullyQualifiedName~TechRulesTests|FullyQualifiedName~MajorityAreasTests|FullyQualifiedName~ExportedWeatherTests|FullyQualifiedName~MapLoading|FullyQualifiedName~ScenarioParityTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionLifecycle|FullyQualifiedName~MessageCodec|FullyQualifiedName~MessageSize"
```

| Test class | Ported from | Cases |
|---|---|---|
| `GameCalendarTests` | `src/shared/gameCalendar.test.ts` | 6, without the text formatting |
| `WeatherRulesTests` | `src/shared/weatherBonusRules.test.ts` | 11, without the tactical and label cases |
| `WeatherPackTests` | `src/main/weather/weatherPackLoad.test.ts` | 2. Also: the global pack has 842 records and Western Europe 272 |
| `TechRulesTests` | `src/shared/techBonusRules.test.ts`, `src/main/techBonus/techHitBonusLookup.test.ts` | 2 and 2 |
| `MajorityAreasTests` | `src/main/unitOrigin/strategicMajorityCountry.test.ts` | All |
| `ExportedWeatherTests` | `weather` and `tags` of `weather.jsonl.gz` | 18 |

Commit: `Add match bonuses, the calendar, weather and majority areas`

---

## Phase 4: Weather in Moves and Routes, Tech in Mercenary Prices

Open first: `src/main/weather/weatherMatch.ts` (`strategicRangeOnState`), `src/main/oneStepMoveDestinations.ts`, `src/main/tools/pathfinding.ts` where it calls `strategicRangeOnState`, `src/main/mercenaryHireRules.ts` (`evaluateHexHire` and the rehire candidates) and `src/shared/mercenaryRules.ts` where they use the tech bonus.

### Steps

1. Add `Movement/MovementPace.cs`, which answers how many hexes a unit may move this turn:

```csharp
public sealed record MovementPace(GameMap Map, MatchBonuses Bonuses, int Turn)
{
    public static MovementPace Of(GameMap map, MatchState state);
    public int RangeOf(UnitType type, HexCell cell, HexCell? birthCell);
}
```

   It returns `OneTurnMoves.RangeOf(type)`, or 1 when `WeatherRules.Slows` is true for the weather **at the given cell on this turn**.
2. `OneTurnMoves.Destinations` and the route code get the range as an argument instead of calling `RangeOf(type)`. Find every use of `OneTurnMoves.RangeOf` with a search and decide each one.
3. Routes use the weather of the **route's origin** on the **current turn** for all their turns. That is what the reference does: its budget is computed once. The hexes of a route don't change, but the hex where each turn ends does. Ships use the same budget.
4. `MoveRules.Check` uses the slowed range, so its refusal names the slowed number: `armor can move at most 1 hex(es)`.
5. `OrderRoutes` builds one `MovementPace` for its state. The unit's `Origin.StrategicCell` is the birth cell.
6. Where the tech bonus is at low or high, an advanced mercenary costs twice as much. `MercenaryPrices.Upkeep(type, advanced)` already doubles. `advanced` is always false at `Off`. Both tests read the **printed** urban count, through `TechRules`:
   - The fee and upkeep of a **raise** follow the tech of the **hex where it is hired**.
   - The fee of a **rehire** and the upkeep that `Payroll` charges follow the tech of the **unit's birth hex**, `Origin.StrategicCell`. A unit without one is basic.

   `HireRules.Evaluate` has the map and the state, so it needs no new parameter. `HireFilling` takes its fees from it. `Payroll.Run` gets the map as its first parameter, and its default price becomes the rule above. Keep its optional `upkeepOf`, because `RecordedProductionTests` uses it.
7. `ScriptedPlay` moves infantry only, which weather never slows. Leave it.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Movement|FullyQualifiedName~AgentWars.Core.Tests.Orders|FullyQualifiedName~AgentWars.Core.Tests.Mercenaries|FullyQualifiedName~ExportedWeatherTests|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~RecordedProductionTests|FullyQualifiedName~TurnParityTests"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~MatchRunner|FullyQualifiedName~HostSessionReady)"
```

The hosted match has its bonuses at low from Phase 3, so this is the first phase in which they change what a hosted match does. The two host test classes play whole matches.

Existing tests that this phase changes: `MercenaryTurnFlowTests` (two calls of `Payroll.Run`), `RecordedProductionTests` (one call), and every test in `AgentWars.Core.Tests/Movement` and `Orders` that calls `OneTurnMoves.Destinations` or `RoutePlanner.Plan` (`MovementRuleTests`, `MovementParityTests`, `RoutePlannerTests`, `RouteParityTests`, `RecordedMoveTests`, `RecordedRouteTests`, `MoveRulesTests`, `StandingOrderAssignmentTests`, `StrategicTurnTests`). Make the range argument required in the code, so that no caller can forget the weather, and have these tests pass the printed range, `OneTurnMoves.RangeOf(type)`, so that their results stay as they are.

- `ExportedWeatherTests.UnitsMoveAsFarAsWeatherAllows` compares the destinations and the route's turns, or its error, for every `moves` row of the 18 cases. The probe unit has no birth cell, so it has no tags.
- `src/shared/mercenaryRules.test.ts` has 12 cases. Port those that `AgentWars.Core.Tests/Mercenaries` doesn't have yet, above all the ones with the tech bonus.
- The older parity tests must pass unchanged, because their bonuses are off. The recorded turns have the bonuses at low, and Phase 11 sets them.

Update **Weather** and **The tech bonus** in `doc/combat-rules-v4.md`, What Is Not Ported Yet.

Commit: `Slow units in bad weather and double advanced mercenary prices`

---

## Phase 5: Rubble, Damage and Queue Pruning

Open first: `src/main/gameActions/airStrikeResolution.ts` (`pruneBuildQueueForInfrastructureState`, `replaceRandomTacticalFeaturesWithRubble`), and `src/main/gameDb/strategicInfrastructureRollup.ts`.

### Steps

1. Add to `MatchState`:

```csharp
// The features that each damaged tactical cell still has. A cell in this dictionary is rubble.
public ImmutableSortedDictionary<HexCell, TacticalFeatures> Rubble { get; init; } = ImmutableSortedDictionary<HexCell, TacticalFeatures>.Empty;

// In its own file, State/TacticalFeatures.cs, because the naming check wants a type named after each file.
public readonly record struct TacticalFeatures(bool IsUrban, bool IsAirport, bool IsSeaport);
```

   A rubble cell keeps the features that were not hit. A city cell whose airport was destroyed is rubble and still counts as urban. The recordings have such cells.
2. Add `State/CellFeatures.cs` with the features of a cell now (the rubble entry, or the map's own flags) and the feature cells of a hex in cell order. Don't scan all tactical cells on each call. Add an `init` property `FeatureCells` (`FrozenDictionary<HexCell, ImmutableArray<HexCell>>`) to `GameMap`, filled by the loader and by `TestMaps`.
3. Add `State/InfrastructureDamage.cs` with one method that takes features from a cell and returns the new state. It sets the `Rubble` entry and recounts `Infrastructure` of the hex from the flags. The count takes each flag **whether or not the cell is rubble**, as the reference's rollup does.
4. Add `Production/QueuePruning.Apply(map, state, hex)`, in this order:
   1. No urban cell is left: clear the queue, the stored points and the kept item.
   2. Find the allowed items from the current counts. **Treat sea access as present**, because a queued ship finishes when the port has no water next to it. The intact city cells are the fortified plus the fortifiable cells.
   3. With an empty queue: stop keeping an item that is missing or no longer allowed.
   4. Otherwise drop the rows that are not allowed. If none is left, stop keeping. If some are left and the hex keeps building, keep the **last** row's item. Stored points stay.
5. Replace the empty rubble set in `SeatEdits` (`NoRubble`), the two empty sets in `ProductionPass` and the one in `HireRules` with the match's rubble. `BuildRules.AvailableItems` and `Fortifications.FortifiableCells` already take a set. A rubble cell can't be fortified, even when it still has its urban flag. Every caller then passes the state's own set, so remove the `rubble` parameter from `AvailableItems`, `FortifiableCells` and `SetQueue`, and let them read the state. Tests that passed a set put it in `MatchState.Rubble`. The callers in tests are `BuildQueueEditsTests`, `ControlAndProductionTests` and `FortificationsTests` (which builds a rubble set at its line 88), all in `AgentWars.Core.Tests/Production`, and **`AgentWars.Host.Tests/Sessions/HostSessionEditTests.cs`, which calls `BuildRules.AvailableItems` with a set**. The solution doesn't build until that one is changed too.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.State|FullyQualifiedName~AgentWars.Core.Tests.Production|FullyQualifiedName~AgentWars.Core.Tests.Edits|FullyQualifiedName~AgentWars.Core.Tests.Mercenaries|FullyQualifiedName~RecordedTurnTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionEdit"
```

- `InfrastructureDamageTests`: a cell with a city and an airport that loses the airport is rubble, still urban, and can't be fortified. Also recount the hexes of every `rubble` list: they equal `damaged` in `before` and `after` of the 60 exported turns. For the recorded turns, `rubbleAfter` gives the first three counts of `damaged` in `recordings/`, which were read after the turn.
- `QueuePruningTests`: one case for each numbered branch in step 4.

Commit: `Add rubble and queue pruning to the match state`

---

## Phase 6: Carriers

Open first: `src/shared/carrierCargoRules.ts` (`landUnitFightsWhileEmbarked`), `landUnitSitsOutCombat` and `isLandUnitEmbarkedOnAir` in `src/main/gameActions/airlift.ts`, `src/main/gameActions/transportCargoLoss.ts`, `src/main/gameActions/unitOwnershipTransfer.ts`, `src/main/gameActions/dismissMercenary.ts`, `src/main/mercenaryPayroll.ts` and `payrollRows` in `src/main/gameActions/mercenaryTurnStep.ts`.

No seat can board a unit in this milestone. The exported and recorded turns hold carriers, so these rules must be right before the first turn is replayed.

### Steps

1. Add `public UnitId? Carrier { get; init; }` to `MatchUnit`, and `State/Cargo.cs` with four answers:
   - The passengers of a carrier, in creation order.
   - `SitsOut`: true for a land unit whose carrier is an air unit, or is a ship while the **passenger's own hex** has water as its terrain. A passenger of a ship in a land hex fights. **A carrier that is no longer in `state.Units` doesn't count**, so its passenger doesn't sit out. `RidesInAir` answers by the same rule whether the carrier is a living air unit.
   - Removing the passengers of a list of lost ships and air units. It returns the lost passengers with their carrier, in the order of the carriers, and skips a passenger that is already gone.
   - `Follow`: puts every passenger on its living carrier's hex.
2. **A passenger outlives its carrier until the step ends.** The reference keeps the pair when a ship or air unit dies and removes the cargo only after the whole strike phase or the whole ranged phase. Until then such a passenger is an ordinary unit in its hex. The exported turns have 21 strikes at the base of a loaded air unit that was lost in the same phase, so this changes dice. Only two losses take the cargo at once: an air unit lost on the ground with its airport, and an air unit shot down in a drop.
3. A land unit with a carrier gets no move and no fire from its standing order, on any terrain. In `StandingOrderActions` (still `StandingOrderMoves` here), skip it before its order is read. In `StandingOrderRefresh`, remove the order when the unit is gone, as now, and otherwise leave it unchanged.
4. `UnitTransfer.ToNeutral` **keeps** `Carrier`, as the reference keeps the pair. `UnitTransfer.ToSeat` throws when the unit has a carrier or passengers.
5. Port the carrier rules of `settleMercenaryPayroll`. Give `PayrollUnit` the init properties `UnitId? Carrier` and `ImmutableArray<UnitId> Cargo`, and read `Cargo` with `IsDefaultOrEmpty`. `Payroll.Run` fills them from the state. The cargo of a mercenary carrier is everything aboard, whether or not it is a mercenary.
   1. The total of all upkeeps covers everyone. When the credits pay it, nobody deserts, as now.
   2. A mercenary aboard a carrier that isn't in the list is a *rider*. It never deserts. Its upkeep goes into `riderUpkeep` and into no group.
   3. A mercenary aboard a carrier that is in the list belongs to that carrier's group.
   4. Each carrier with cargo is one group. Its upkeep is its own plus that of the mercenaries aboard, and its deserters are the carrier and then all its cargo. Every other unit is a group of its own, a *walker*.
   5. Leave out groups with no upkeep. Sort walkers and carrier groups separately by the first unit in text order. Shuffle the walkers with the seed, and the carrier groups with `unchecked(seed + 1)`.
   6. Draw from the walkers first and then from the carrier groups, and give groups back in reverse, as the code does now for single units.
   7. The credits left are `Math.Max(0, credits - remaining - riderUpkeep)`.
6. `HireRules.Evaluate` leaves out a Neutral unit that has a carrier or passengers, **only when it checks the full state** (`view` is null). A seat can't see who is aboard (Phase 19), so its order is accepted and then refunded in full, like any order that something hidden prevents.
7. `Dismissal.Dismiss`: after the mercenary test, refuse a unit with a carrier with `A mercenary aboard a ship cannot be dismissed.` A ship or air unit with cargo turns Neutral together with all its cargo, and `Units` lists the carrier and then the cargo. The reference refuses its commanders that case in their own entry, `executeCommanderDismissMercenary`. That entry comes with the AI milestone.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.State|FullyQualifiedName~AgentWars.Core.Tests.Mercenaries|FullyQualifiedName~AgentWars.Core.Tests.Orders|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~RecordedProductionTests"
```

- `CargoTests`: `SitsOut` at sea, on a coast, in an air unit, and after the carrier is gone. Loss with two passengers, and following.
- `PayrollTests`: the five carrier cases of the 9 in `src/main/mercenaryPayroll.test.ts`, and the other four where they are missing.
- `DismissalTests`: the loaded ship, the loaded air unit and the passenger, from `gameActions/dismissMercenary.test.ts`.
- `HireOrdersTests`: the embarked and loaded units of the candidates case in `src/main/mercenaryHireRules.test.ts`, checked against the full state, and an accepted rehire that is refunded.
- `UnitTransferTests`: a unit turned Neutral keeps its carrier, and `ToSeat` refuses one with cargo.
- `StandingOrderMovesTests`: the march and the defend case of `src/main/tools/standingOrdersEmbarkedCases.ts`.

Commit: `Add carriers with their effect on orders, pay and hires`

---

## Phase 7: The Order Set and the Check of Each Order

Open first, in `src/main/gameActions/`: `strategicOrderValidation.ts` (`validateRangedAttack`), `airValidation.ts`, `airDropValidation.ts`, `missileValidation.ts`, `missileReach.ts` and `gridRange.ts`. In `src/shared/`: `missileRules.ts`, `airStrikeInfrastructure.ts` and `tacticalRanges.ts`.

### Steps

1. Add in `AgentWars.Core/Orders`:

```csharp
public readonly record struct RangedAttack(UnitId Unit, HexCell Target);
public enum StrikeTarget { Units, Urban, Airport, Seaport }
public readonly record struct AirStrike(UnitId Unit, HexCell Target, StrikeTarget TargetType);
public readonly record struct FerryOrder(UnitId Unit, HexCell Destination);
public readonly record struct AirDropOrder(UnitId Unit, HexCell Target);
public readonly record struct MissileLaunch(UnitId Unit, HexCell Target);

public sealed record OrderSet
{
    public static OrderSet Empty { get; } = new();
    public ImmutableArray<UnitMove> Moves { get; init; } = [];
    public ImmutableArray<RangedAttack> RangedAttacks { get; init; } = [];
    public ImmutableArray<AirStrike> AirStrikes { get; init; } = [];
    public ImmutableArray<FerryOrder> Ferries { get; init; } = [];
    public ImmutableArray<AirDropOrder> AirDrops { get; init; } = [];
    public ImmutableArray<MissileLaunch> MissileLaunches { get; init; } = [];
}
```

   A message from outside may hold a default array, so add `Normalized()`, which turns those into empty ones. Nothing else may read the arrays of an untrusted set.
2. Add `Combat/CombatValues.cs` with the weapon range: infantry 0, armor 1, naval 2, air 3, missile 0. Phase 10 adds the rest.
3. Add `Orders/FireRules.cs` (ranged attacks and missile launches), `Orders/AirRules.cs` (strikes and drops, and ferries in Phase 8) and `OrderMessages` for the texts. Each rule has one `Check(map, state, seat, order)` that returns a refusal or null, and an internal overload that takes the `SeatPerspective`, so that a whole set builds it once. Strikes, drops and launches also have an internal form for the unit's owner and the true state. **Only these three are checked again when they are carried out.** A ranged attack isn't, and a ferry only finds its route again (Phase 15). In the seat's form, a unit that doesn't exist and a unit of another seat get the same text, as `SeatEdits.CheckMove` already does.
4. After the ownership check, test in this order:

| Order | Checks and texts |
|---|---|
| Ranged | The table's `{type}` is the lower-case type name. Air: `Air units use Strike mode, not ranged attack mode`. Range 0: `{type} has no ranged attack (melee only)`. `SitsOut`: `Embarked land units cannot attack while at sea.` Off map: `Target hex not on map`. Too far: `Target out of range ({type} range {n})`. No enemy unit and no enemy fortification: `Target hex has no enemy units` |
| Strike | Not air: `Only air units can execute strikes`. Off map: `Target hex not on map`. Beyond 3: `Target out of range (air range 3)`. Base is a Neutral border hex (`HexRole.NeutralBorder`) or has no airport: `Air unit must be based at an intact airport to strike`. `Units` without an enemy: `Target hex has no enemy units`. Else `Target hex has no urban infrastructure`, `Target hex has no airport` or `Target hex has no seaport` |
| Drop | Not air: `Only air units can air drop`. Base: `Air unit must be based at an intact airport to drop`. No cargo, or not all infantry: `Air drop needs infantry aboard.` Off map: `Target hex not on map`. Own hex: `Air drop cannot target the air unit's own hex.` `LandMovement.CanOccupy` is false: `MoveRules.LandDestination`. Beyond 3: `Target out of range (air range 3)` |
| Launch | Not a missile: `Only missiles can launch.` Off map: `That target is not on the map.` Beyond `MapRules.MissileRangeHexes`: `That target is more than {n} hexes from the missile.` Not explored: `A missile can only target a hex its side has explored.` |

   Use `HexRange.IsWithin` for ranged attacks, strikes and drops. It falls back near pentagons as `gridRange.ts` does. For a launch, the target must be in `HexGrid.DiskCells(missile cell, range)`, because the reference tests membership in that disk. A unit may fire at, strike or launch at its own hex. Only a drop may not.
5. **A refusal must not tell a seat what it can't know.** The reference's checks read the true state. Here the seat's form reads only what `SeatPerspective` shows:
   - `Target hex has no enemy units` is given only when the target hex is **visible** to the seat and shows no enemy unit. For a ranged attack it must show no enemy fortifications either, but a strike at `Units` needs a unit. For any other hex the order is accepted, and it does nothing if the hex turns out empty.
   - A missing city, airport or seaport at a strike's target is judged by the current counts when `SeatPerspective.KnowsFortifications` is true for the hex, and by the map's printed counts otherwise. Add `KnownInfrastructure(map, cell)` to `SeatPerspective` for this. Phase 8 uses it for a ferry's destination, and Phase 19 shows the same counts in the view.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Orders|FullyQualifiedName~AgentWars.Core.Tests.Edits|FullyQualifiedName~AgentWars.Core.Tests.Combat"
```

| Test class | Ported from (`src/main/gameActions/` unless shown) | Cases |
|---|---|---|
| `AirRulesTests` | `airValidation.test.ts`, `airDropValidation.test.ts` | The strike cases of 2, and 3 |
| `FireRulesTests` | `fortifiedRangedTargetValidation.test.ts`, `missileValidation.test.ts` | 1 and 1, with their inner blocks |
| `WeaponRangeTests` | `gridRange.test.ts` | 2 |

- `OrderSecrecyTests`: two states that differ only in what a seat can't know give the same answer for ranged attacks, strikes of every type, drops and launches. Cover a hidden unit on an unseen hex, a hidden fortification, and damage in an unexplored hex.
- `AirRulesTests` also has a strike at the unit's own base, which is legal.

Commit: `Add the order set and the checks of fire, strikes and drops`

---

## Phase 8: Ferry Routes and Whole Order Sets

Open first: `submitOrders.ts`, `orderPlanSanitize.ts`, `airValidation.ts` (`validateFerryOrder`) and `airFerryRoute.ts` in `src/main/gameActions/`, and `src/shared/airportFerryRoute.ts`.

### Steps

1. Add `Orders/FerryRoutes.cs`, which takes the map, the state, the unit and the destination and returns the path with both ends, or a reason:
   1. The destination must have an airport and not be a Neutral border hex: `Destination airport is not intact`.
   2. The owner must control it: `Destination airport must be controlled by unit owner`.
   3. Search breadth first over the owner's airports that are not on Neutral border hexes, and visit neighbors in cell order. The origin starts the search even if it isn't one of them.
   4. A hop is allowed when `HexLines` measures a distance from 1 to the ferry range **at the hop's destination** (Phase 3). When it measures none, use `HexRange.IsWithin` with that range.
   5. With no route: `No chain of your airports stays within ferry range.`
2. Add the ferry check to `AirRules`, after the ownership check, in this order: not air: `Only air units can ferry`. Own hex: `Air unit is already based at that airport`. Off map: `Destination hex not on map`. No airport at the origin: `Origin airport is not intact`. Then the route's reason. **In the seat's form, judge the destination's airport by `SeatPerspective.KnownInfrastructure`.** With the true count, the two texts for a hex the seat doesn't control would tell it whether an airport out of sight was bombed. The seat always knows which hexes it controls and their counts, so the search itself can't leak.
3. Add `OrderRules.FindProblem(map, state, seat, OrderSet)`, which checks a whole set for one seat and returns the first problem. First come repeated units within each list, then pairs of actions, then every row. Take the lists in the order moves, ranged attacks, strikes, ferries, drops, launches. `X` is `UnitLabels.Of(unit)`:

| Problem | Text |
|---|---|
| A unit twice in one list | `Duplicate order for X`, `Duplicate ranged order for X`, `Duplicate strike order for X`, `Duplicate ferry order for X`, `Duplicate air drop order for X`, `Duplicate missile launch for X.` Only the last one ends with a period |
| Strike and ferry | `Air unit X cannot strike and ferry in the same turn` |
| Strike and drop | `Air unit X cannot strike and drop in the same turn` |
| Ferry and drop | `Air unit X cannot ferry and drop in the same turn`. This text is new, because the reference keeps the drop and says nothing |

   A unit may move and fire in one turn.
4. Add `OrderRules.KeepLegal(map, state, seat, OrderSet)`, which returns the legal rows and one problem for each dropped row. Of repeated rows the first stays. For one unit, a strike stays before a drop, and a drop before a ferry. A row that fails its own check is dropped first, so an illegal strike never costs the unit its legal ferry.
5. Move the duplicate check out of `MoveRules` into `OrderRules`, and change `HostedMatch` to call it there (`FindMoveProblem` and `ApplyAiPlan` both call `MoveRules.DuplicateProblem` now). The two cases of `MoveRulesTests` that call `DuplicateProblem` (around its line 178) move to `OrderRulesTests`. `SeatEdits.CheckMove` stays the check of one move. A unit that doesn't exist and a unit of another seat get the same text in every kind of order.
6. Add `AgentWars.Core.Tests/Support/CombatStates.cs`, which builds a `MatchState` for an exported case. It creates the match with `MatchSetup` from `homes` and `kinds`, as the turn parity tests do, with the case's bonuses. Then it replaces the units, carriers, control, rubble, infrastructure, fortified cells, queues, points and credits with the rows of `before`. Keep the order of the `units` rows, which is creation order. **Build each unit's `UnitOrigin` as `BirthOriginSelection` does, from the two birth cells:** `new UnitOrigin(birthCell, tacticalBirthCell, terrain, isUrban)` with `Country = map.BirthCountries.GetValueOrDefault(tacticalBirthCell)` and `Area = map.OriginAreas.GetValueOrDefault(tacticalBirthCell)`, and take `terrain` and `isUrban` from the map's tactical cell. `RecordedStates.UnitOf` gives no country or area, which would switch off the origin bonus on every replayed turn. A null tactical birth cell (81 units of the exported turns) gives no country or area. Later phases use it.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Orders|FullyQualifiedName~AgentWars.Core.Tests.Edits"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSession"
```

| Test class | Ported from | Cases |
|---|---|---|
| `FerryRoutesTests` | `src/shared/airportFerryRoute.test.ts`, `src/main/gameActions/airFerryRoute.test.ts` | 10 and 2 |
| `AirRulesTests` | The ferry cases of `airValidation.test.ts` | All |
| `OrderRulesTests` | New | Each repeated unit, each pair of actions, dropped rows |

- `AcceptedOrdersTests`: the reference accepted every order in `turns.jsonl.gz`, so `FindProblem` returns null for each seat's whole set in all 60 cases.
- `OrderSecrecyTests`: a ferry to an unexplored hex that the seat doesn't control gets the same text whether or not its airport was destroyed.

Commit: `Check whole order sets and ferry routes for every seat`

---

## Phase 9: Automatic Fire From Standing Orders

Open first: `src/main/tools/nearestLegalEngagement.ts`, `src/main/tools/standingOrdersGeneration.ts` (all of it), and `src/main/tools/standingOrdersCore.ts` where it reads `engageEnRoute`.

### Steps

1. Add `bool EngagesEnRoute` to `StandingOrder` and `bool? EngagesEnRoute` to `StandingOrderRequest`. Only a march reads it, and its default is false, as in the reference. **Declare both as plain `init` properties, not `required` and not positional:** `StandingOrder` is built with `required` properties in `StandingOrderAssignment` and in `MatchViewProjectionTests`, and `AssignOrderEdit` already has seven positional members, so rule 10 forbids another (and a seventh-plus parameter would break its six call sites). Give `AssignOrderEdit` a `bool? EngagesEnRoute { get; init; }`, copy it in `SeatEdits.Request` and set it in `StandingOrderAssignment`. The view shows whole standing orders already.
2. Rename `GeneratedMoves(State, Moves)` to `GeneratedOrders(MatchState State, OrderSet Orders)`, and `StandingOrderMoves` to `StandingOrderActions`. `StrategicTurn` reads only its `Moves` for now. Put the new code in an internal `AutomaticFire`. The callers to change are `StrategicTurn`, `StandingOrderMovesTests` and `RecordedOrderTests`. Rename `StandingOrderMovesTests` to `StandingOrderActionsTests` and its file with it.
3. The enemies are the other owners' units that the owner can see (`OrderRoutes.Others`), in creation order. *Nearest* means that a later enemy must be strictly nearer, so the first one wins a tie. The distance is measured from the unit's hex before any move. Fire comes from the order as it stands after the refresh:

| Order | Fires when | At |
|---|---|---|
| Defend, armor or ship | Always: at its post, on the way to it, and when its route fails | The nearest enemy at distance 0 up to the weapon range |
| Defend, air unit | Always | `Units` at the nearest enemy for which the internal strike check passes, distance 0 included |
| March | `EngagesEnRoute` is true, the weapon range is 1 or more, and the march moves this turn. A march that was already blocked, that finds no route now and becomes blocked, or that has an empty route and is removed doesn't fire | A ranged attack at the nearest enemy at distance **1** up to the weapon range |
| Pursue | The target is seen, is inside the leash, and the route to it doesn't fail. An empty route still fires | A ranged attack at the target itself, at distance 0 up to the weapon range |
| Patrol, hold fire | Never | |

   A land unit with a carrier is skipped before its order is read (Phase 6). Infantry and missiles have range 0 and never fire.
4. The distance is `HexRange.Distance`. An enemy without a distance is skipped for ranged fire and ranks last for a strike.
5. Leave out `sparedOwnerIds`, with a comment that the AI's hold on automatic fire comes with the AI.
6. Neutral sees everything, as before.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Orders|FullyQualifiedName~ExportedFireTests|FullyQualifiedName~TurnParityTests|FullyQualifiedName~RecordedTurnTests"
```

- `ExportedFireTests` assigns the `given` orders of the 15 `fire` cases and compares moves, ranged attacks and strikes, in order. Expected totals: 253 given orders, 73 moves, 45 ranged attacks and 30 strikes.
- Port the cases of `src/main/tools/standingOrders.test.ts` that fire. Name the ones already ported and the ones left to the AI.
- `AHiddenEnemyDrawsNoFire`: with fog on, an unseen enemy in range changes nothing.

Commit: `Let units fire on their own under their standing orders`

---

## Phase 10: Hit Numbers, Dice, Fortifications and the Combat Ledger

Open first, in `src/main/`: `combatConstants.ts`, `combatDice.ts`, `combatHitThresholds.ts`, `fortificationCombat.ts`, `gameActions/fortificationCombatLedger.ts`, `originBonus/originHitBonusLookup.ts` and `terrainCover/terrainCoverLookup.ts`. Also `src/shared/originBonusRules.ts` (`originBonusSources`, `originHitBonusForSource`).

### Steps

1. Complete `CombatValues`:

| Type | Attack | Defense | Weapon range |
|---|---|---|---|
| Infantry | 3 | 7 | 0 |
| Armor | 10 | 7 | 1 |
| Naval | 7 | 7 | 2 |
| Air | 10 | 3 | 3 |
| Missile | 10, only at launch | 0 | 0 |

   Casualty order: missiles last, then the lowest defense first, then infantry, armor, naval, air. So an air unit dies first. Sort stably, so equal units keep the order they came in.
2. Add `HitNumbers`. The attack number is `min(17, max(2, printed - weatherPenalty - cover) + originBonus + techBonus)`. The defense number is `min(17, printed + originBonus + techBonus)`. Weather and cover never lower a defense.
3. The origin bonus is 2 at low and 4 at high, when the unit's area equals the hex's majority area. The unit's area is `Origin.AreaId`, which already falls back to the country's name. Compare it with `GameMap.MajorityAreas` of the hex **where the unit stands when it rolls**. A null area never matches.
4. Strategic cover is `TerrainCoverRules.CoverFor` with the hex's terrain kind, its rugged flag and its city flag. It has no match setting, so it always applies. City and rugged come from the printed map.
5. `CombatDice` wraps the turn's one `IRandomSource`. A roll is `(int)Math.Floor(next * 20) + 1`, and a hit is a roll at or below the number. It also gives the raw value for picks.
6. `CombatLedger` is an internal sealed class for one turn. It is the only mutable object of the resolution, and it never leaves the method that resolves the turn:

```csharp
internal sealed class CombatLedger(GameMap map, MatchState state, IRandomSource draws)
{
    public MatchState State { get; set; }
    public CombatDice Dice { get; }
    public List<DieRoll> AirDice { get; }
    public List<DieRoll> RangedDice { get; }
    public List<DieRoll> MeleeDice { get; }
    public List<UnitLoss> Losses { get; }
    public List<InfrastructureLoss> InfrastructureLosses { get; }
    public SortedDictionary<HexCell, int> FortificationsLost { get; }
}

// Seven members, so rule 10 wants `required` init properties and not positional ones.
public sealed record DieRoll
{
    public required DieRollKind Kind { get; init; }
    public required Owner? Owner { get; init; }
    public required UnitType? Unit { get; init; }
    public required StrikeTarget? Defense { get; init; }
    public required int Threshold { get; init; }
    public required double Face { get; init; }
    public required HexCell Cell { get; init; }
}
public sealed record UnitLoss(UnitId Unit, Owner Owner, HexCell Cell, LossCause Cause, Owner? By);
public sealed record InfrastructureLoss(HexCell Cell, StrikeTarget Type, int Cells, int AirUnits, Owner By);
```

   `DieRollKind` has the seven kinds of the `dice` fields in Phase 1. The cell of a die is where the roller stands, except that anti-air and counter-fire use the target hex. Counter-fire has no owner. `Face` is a `double` only because of the quirk in Phase 13. `LossCause` is `Missile, AirStrike, AntiAir, RangedAttack, ReturnFire, Melee, CarrierLost, AirBaseLost, FerryFailed`. `By` is the one owner responsible, or null when several owners fought.
7. Add `FortificationCombat` on the ledger:
   - **Absorb a hit:** only when the victim's owner controls the hex and it has a fortified cell. Draw one number, remove `cells[floor(next * count)]` of the hex's fortified cells in cell order, and count the loss. Without a fortification, **draw nothing**.
   - **Strip one:** the same without the controller test.
   - **Enemy fortified:** the hex has a controller (Neutral counts), who isn't the attacker, and at least one fortified cell.
   - **Take hits:** go through the victims in casualty order. An absorbed hit spends the hit and stays on the same victim. Any other removes the victim and moves on. Hits left over when no victim is left draw nothing.
   - **Reports:** `(cell, owner, lost, remaining)` in cell order, with the controller and count after melee and before the control step.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Combat"
```

| Test class | Ported from (`src/main/` unless shown) | Cases |
|---|---|---|
| `HitNumbersTests` | `combatHitThresholds.test.ts`, `terrainCover/terrainCoverLookup.test.ts`, `missileCombatRules.test.ts` | 6 and 3, strategic ones, and the casualty order and hit number of a missile |
| `OriginBonusTests` | `src/shared/originBonusRules.test.ts`, `originBonus/originHitBonusLookup.test.ts` | 5 and 4, strategic ones |
| `FortificationCombatTests` | `gameActions/fortificationCombatLedger.test.ts`, and the cases of `takeHitsInCasualtyOrder` in `fortificationCombat.test.ts` | 2, and part of 10 |

Commit: `Add hit numbers, combat dice and fortification losses`

---

## Phase 11: Missiles, and Replaying Reference Turns

Open first: `src/main/gameActions/missileLaunchResolution.ts`, and `destroyBasedAirUnitsAtHex` in `airStrikeResolution.ts`.

### Steps

1. Add `Combat/MissileStrikes.Resolve(ledger, launches)`:
   1. Sort by the missile's hex, then by unit ID in text order.
   2. Check each launch again with the internal form of `FireRules`. Skip one that fails, without a draw.
   3. Go through the target hex's feature cells in cell order. **A fortified cell rolls one die** and, at 10 or less, loses only its fortification. It rolls nothing else. Any other cell rolls one die for its city, one for its airport and one for its seaport, in that order, for each feature it still has. A 10 or less destroys that feature. A rubble cell that still has a feature rolls for it.
   4. If an airport was destroyed, every air unit in the hex is lost with its cargo, whoever owns it and even when another airport is left. Take them in creation order.
   5. If a feature was destroyed, prune the hex's queue.
   6. Remove the missile and its standing order. It isn't a loss.
   7. Record the launch: unit, owner, origin, target, the target's controller, the four counts and the lost air units. Add one infrastructure loss for each type with a count above zero, in the order city, airport, seaport. The number of lost air units goes on the airport's row.
   The dice of missiles are not in the dice lists.
2. Add `Combat/TurnCombat.cs`, internal, which calls the steps in order and grows with each phase. It opens the stream once, with `new RandomSequence(RandomPurpose.Combat, seed, 0)` and `seed = unchecked((uint)(state.Seed + (state.TurnNumber * 7919L)))`. That equals the reference's `(gameSeed + turnNumber * 7919) >>> 0`. Compare it with the recorded `combatSeed` of every turn.
3. Add the replay test, `AgentWars.Core.Tests/Combat/ReplayedTurnTests.cs`, which all later phases extend:
   - A recorded turn starts from `RecordedStates` with the combat extract on top: units, carriers, rubble, fortified cells, queues and points **before the turn's bombing**, infrastructure recounted from the rubble, bonuses and start month. Put this in `Support/CombatStates.cs`.
   - The orders are the recorded lists in their recorded order, owner by owner, with Neutral's generated orders at the end. Pass them to the **internal** method. The public one puts orders into its own order, and the recorded AI lists are not always in text order. That matters for the draws of ranged attacks and drops.
   - Run with `SeededRandomSources` behind a test source, `Support/RememberingRandomSources.cs`, that keeps every value drawn for each purpose and seed.
   - After each step, the values drawn so far must be the **start** of `combatDraws`. Report the first index that differs.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MissileStrikesTests|FullyQualifiedName~ReplayedTurnTests"
```

- `MissileStrikesTests`: `missileLaunchResolution.test.ts` (8 cases). `src/main/missileCombatRules.test.ts` belongs to Phases 10 and 16, and there is no `missileCombatRules.ts` at the tag.
- `ReplayedTurnTests.MissilesHitAsInTheReference`: every `launches` row, in order, for both recordings and the 60 exported turns. Expected rows: 12, 25 and 97.

Commit: `Resolve missile launches and replay reference turns`

---

## Phase 12: Air Strikes and Counter-Fire

Open first: `src/main/gameActions/airStrikeResolution.ts` (all), `airCounterFire.ts`, and `weatherPenaltyForRoll` in `src/main/weather/weatherMatch.ts`.

### Steps

Add `Combat/AirStrikes.Resolve(ledger, strikes)` and `Combat/AntiAirFire`:

1. Sort by base hex, then by unit ID in text order. Skip a unit that is gone. Check the strike again with the internal form of `AirRules`, and skip one that fails without a draw. An earlier strike or missile can make a later one illegal.
2. The striker rolls one die, kind `AirStrike`. Its number is the attack number of an air unit with the origin bonus at its base, its tech bonus and the air strike weather penalty for base and target. Cover at the target with the air shooter counts **only against units**, never against infrastructure.
3. **Against units:**
   1. List the target hex's enemies in creation order **before** any casualty. Passengers of a carrier lost earlier in this phase are still there and count as ordinary units (Phase 6).
   2. On a hit, take the first in casualty order among the enemies that don't ride in a living air unit. Try to absorb, else remove it.
   3. Then, whether or not the strike hit, go through the listed defenders that don't sit out and have a weapon range of 1 or more. Each rolls one `AntiAir` die until one hits. **The unit just killed still rolls**, because the list was made first. Its number is the attack number with origin, tech and the **ranged** weather penalty at its hex, without cover. A hit removes the striker.
4. **Against infrastructure:**
   1. On a hit, pick among the hex's cells that have the feature and are **not rubble**, in cell order. Draw `pool[floor(next * pool.Count)]` and take the pick out of the pool. For a city, pick `min(StrategicStrikeUrbanCells, current urban count)` times or until the pool is empty. For an airport or seaport, pick once. An empty pool draws nothing.
   2. A fortified pick loses its fortification and counts as a pick. Any other loses that feature and becomes rubble.
   3. If any cell became rubble: for an airport, every air unit in the hex is lost with its cargo, the striker's own side included. Then prune the queue.
   4. Add an infrastructure loss only when a cell became rubble or an air unit was lost.
   5. Then, **always**, one `InfrastructureCounterFire` die: 3 for a city, 7 for an airport, 3 for a seaport. A hit removes the striker. **The striker may be gone already:** a unit may strike the airport of its own base, and a destroyed airport takes every air unit there. The die is rolled even then, and the striker is lost once, with the row of its first loss.
5. A lost striker's loss row has the **target** hex, not its base. After all strikes, remove the cargo that is left of the lost carriers, in the order the carriers were lost. Cargo of an air unit lost with its airport went at once.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AirStrikesTests|FullyQualifiedName~FortificationStrikesTests|FullyQualifiedName~ReplayedTurnTests"
```

- `AirStrikesTests` ports `src/shared/airStrikeInfrastructure.test.ts` (2). New cases: the dead defender fires, a defender that sits out doesn't, a strike draws nothing after a missile destroyed its airport, a strike at the striker's own airport rolls counter-fire and loses the striker once, and an armored passenger of a striker shot down earlier in the phase rolls anti-air and can be the victim.
- `FortificationStrikesTests` ports `gameActions/fortificationStrikes.test.ts` (3).
- `ReplayedTurnTests.AirStrikesHitAsInTheReference`: the `strikeLosses` up to the rows of the drops, which come last and are not built yet, the `destroyed` rows, and the air dice with kind, owner, type, threshold, face and cell. The list `destroyed` starts with the rows of missiles. The air dice list also holds the dice of drops at its end, so compare the rolled dice with the start of the list too.

Commit: `Resolve air strikes with anti-air and infrastructure counter-fire`

---

## Phase 13: Air Drops

Open first: `src/main/gameActions/airDropResolution.ts` (all) and the parts of `airlift.ts` it calls.

### Steps

1. Add `Combat/AirDrops.Resolve(ledger, drops)`. Keep the **list order**. Skip a drop whose unit is gone or whose check fails.
2. The defenders are the other owners' units in the target hex, in creation order, without those that sit out. They fire as in Phase 12.
3. **Keep a quirk of the reference.** It gives this anti-air fire the raw random number, from 0 to 1, instead of a die from 1 to 20. Every number is at or below the threshold, so the **first eligible defender always shoots the drop down, with exactly one draw**. This is a slip in the reference: `resolveAirDropPhase` takes a die roller, and `readyStrategicResolutionPipeline.ts` passes it the generator. The evidence is the code and the exported turns. All 74 drops that were shot down have exactly one face below 1. The three recorded drops went to hexes without units, so they prove nothing about it. Rule changes wait for the parity gate, so port it and mark it with a comment that says why. Describe it in `doc/combat-rules-v4.md` under Differences From the Reference with the word *quirk*, and name it in your report. The reference logs the raw number as the face, such as `0.3544917081017047`, so log the same.
4. A drop that is shot down loses the air unit and its infantry. Otherwise the infantry land on the target in text order, lose their carrier, and the air unit returns to its base.
5. Landed infantry are in the hex before ranged fire. They can be hit there and can meet others in melee.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AirDropsTests|FullyQualifiedName~ReplayedTurnTests"
```

- `AirDropsTests` ports `airDropResolution.test.ts` (7) and the drop cases of `airlift.test.ts`. Name the embark cases that you leave to the cargo milestone.
- `ReplayedTurnTests.AirDropsLandAsInTheReference`: all `drops` rows, 3 recorded and 158 exported, of which 74 were shot down. The whole air dice list and all `strikeLosses` must now be equal on all 87 turns.

Commit: `Resolve air drops`

---

## Phase 14: Ranged Fire and Return Fire

Open first: `src/main/combatResolution.ts` (`buildRangedEngagementGroups`, `resolveOneRangedEngagement`, `runRangedPhase`), `src/shared/returnFireEligibility.ts`, and `rollRangedAgainstFortifiedHex` in `src/main/fortificationCombat.ts`.

### Steps

1. Add an internal `OwnerTexts` that gives each owner its reference text: `ReferenceSeatText.Of` for a seat, `neutral` for Neutral. Sorting owners by it with `StringComparer.Ordinal` gives `human`, `human2`, `neutral`, `opponent`, `opponent2`. The text is only a key for a fixed order, as it already is in seed texts.
2. Add `Combat/RangedFire.Resolve(ledger, attacks)`. It sees all living units except those that sit out, at their positions before movement, with origin, tech and ranged weather penalty. **Make that list once, before the first group.** A passenger at sea therefore never joins in, even after its ship is lost in an earlier group. The attacks are not checked again.
3. Group the attacks by target hex and attacking owner. Order the groups by hex, then by owner text. Inside a group keep the list order. Skip attackers that are gone.
4. For each group, the defenders are the living units of other owners in the target hex, in creation order.
   - **With defenders:**
     1. Every attacker rolls (`Ranged`), with the cover of the target hex for its own shooter type.
     2. Each defender that can reach **any** attacker's hex rolls (`ReturnFire`) with its **attack** value, origin, tech and its own weather penalty, without cover. An air defender also needs an airport at its base.
     3. The attackers' hits remove defenders, as *Take hits* in Phase 10 says.
     4. The return hits fall one by one. Each goes to the attacker hex with the most attackers still alive, and a tie goes to the lowest cell. There it takes the first in casualty order, or is absorbed.
   - **Without defenders, against an enemy-fortified hex:** the attackers roll in order, with cover, until no fortification is left. Each hit strips one. Roll nothing after that.
   - **Without both:** nothing happens and nothing is drawn.
5. All dice of a group are rolled before its casualties, so a defender that dies still returned fire. Casualties count for the next group. The loss list has the group's defenders first, then its attackers.
6. After all groups, remove the cargo of lost ships and air units.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RangedFireTests|FullyQualifiedName~ReturnFireTests|FullyQualifiedName~FortificationCombatTests|FullyQualifiedName~ReplayedTurnTests"
```

- `RangedFireTests`: the ranged cases among the 17 of `combatResolution.test.ts`.
- `ReturnFireTests`: the strategic cases among the 14 of `returnFireEligibility.test.ts`.
- `FortificationCombatTests`: the ranged cases of `fortificationCombat.test.ts`.
- `ReplayedTurnTests.RangedFireEndsAsInTheReference`: `rangedLosses` in order and the ranged dice. Expected dice: 91 and 25, 108 and 35, and 447 and 475 exported.

On turns 13 and 14 of `fog-off`, Neutral's automatic fire takes part. Its orders come from `StandingOrderActions` with the recorded `neutralOrders`.

Commit: `Resolve ranged attacks and return fire`

---

## Phase 15: Head-On Contact, Moves and Ferries

Open first: `src/shared/headOnContact.ts`, `src/main/headOnInitiative.ts`, `src/main/gameActions/strategicHeadOnContact.ts`, `airFerryResolution.ts`, and `sealift.ts` (`autoDebarkNonHumanLandUnitIfMovingIndependently`, `shouldSkipEmbarkedLandIndependentMove`). Also the part of `readyStrategicResolutionPipeline.ts` from `withoutStrategicHeadOnHolderMoves` to `syncEmbarkedLandUnitPositionsWithNaval`.

### Steps

1. Add `Combat/HeadOnContact.cs`. Movers are the living units whose order leads to another hex, without passengers. Group them by their unordered pair of cells. A pair is a contact when opposed owners cross it in both directions.
2. For each contact, open a stream of its own: purpose `HeadOnContact`, with the seed from the text `{gameSeed}|strategic|{turn}|headOn|{lowCell}|{highCell}` through `StableHash`, as the mercenary code does for `hashStringToUint32`. Draw once. Below 0.5 the low cell is held, else the high cell. The moves of the units that stand in the held cell are cancelled. The others go on and meet them there.
3. Collect the traversal from the moves that are left, with the units that are alive after ranged fire.
4. Move ground units and ships, all at once. An air unit or a missile never moves this way.
5. A passenger with a move of its own goes ashore first and then moves. The reference does this for every owner but its human, whose order it refuses. In the port, the check refuses such a move for **every** seat, and a passenger gets no generated move, so the rule only serves the internal entry. The cargo milestone decides how an AI puts a unit ashore. Add the refusal `Embarked land units cannot receive independent movement orders. Debark first.` to `MoveRules.Check`, for a move to another hex, (the reference has it in `landMovementConstraints.ts`). Write one test. No recorded or exported turn reaches this.
6. Then passengers follow their ships.
7. Carry out the ferries in list order, after the moves and before control changes. Skip a unit that is gone or already stands at its destination. Find the route again with the true state, and check nothing else. If there's one, move the air unit to its end. If not, and the origin no longer has an airport that the owner controls, the unit and its cargo are lost. The reference lists that loss nowhere. The port records it as `FerryFailed`, so its owner learns of it. In any other case the unit stays.
8. Cargo follows its air unit.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~HeadOnContactTests|FullyQualifiedName~FerriesTests|FullyQualifiedName~TurnMovesTests|FullyQualifiedName~MoveRulesTests|FullyQualifiedName~ReplayedTurnTests"
```

- `HeadOnContactTests`: `src/shared/headOnContact.test.ts` (4), `gameActions/strategicHeadOnContact.test.ts` (2) and `src/main/headOnInitiative.test.ts`.
- `FerriesTests`: `airFerryResolution.test.ts` (4) and the route cases of `src/main/tools/pathfindingAirFerry.test.ts`.
- `TurnMovesTests`: `strategicMarchStacking.test.ts` (2), and the passenger that goes ashore.
- `ReplayedTurnTests.HeadOnContactsAndFerriesEndAsInTheReference`: the seeds and values of `headOnDraws` (11, 10 and 11) and every `ferries` row with its path (31, 25 and 70).

Commit: `Resolve head-on contact, moves and ferries`

---

## Phase 16: Melee and Sieges

Open first: `src/main/combatResolution.ts` (`resolveOneMeleeEngagement`, `runMeleePhase`), `src/main/multiSideMelee.ts`, and `runSiegeRolls` in `src/main/fortificationCombat.ts`.

### Steps

1. Add `Combat/Melee.Resolve(ledger, hexesLeftToBattle)`. Work out origin and tech again at the hexes after movement. Melee has no weather and no cover. Leave out the units that sit out.
2. Find every hex with units of two or more owners. Take all owners in any of them, **the hexes left to a battle included**, sort them by owner text, and shuffle: for `i` from the last index down to 1, swap places `i` and `floor(next * (i + 1))`. With no contested hex, draw nothing.
3. Resolve the contested hexes in cell order, without those left to a battle. Units are in creation order within a side.
   - **Two owners:** the one earlier in the shuffled list attacks. All its units roll `MeleeAttack` with attack numbers, then all defenders roll `MeleeDefense` with defense numbers. The defenders' losses come first, then the attackers'.
   - **Three or more:** the first owner rolls attack numbers and the others defense numbers, owner by owner in the shuffled order. Then, owner by owner in that order, each hit picks a victim owner with one draw. `next * total` runs over the other owners in shuffled order, weighted by the units they have left. The hit takes that owner's first unit in casualty order. An absorbed hit spends the hit and leaves the unit in the count. Stop without a draw when nobody is left to hit.
   - Missiles never roll in melee, and they die last.
4. **Sieges** follow all melee, in cell order. A siege needs a hex without melee, not left to a battle, with units of exactly one owner, and fortified by an enemy. The units roll in text order with attack numbers, kind `MeleeAttack`, until no fortification is left. Each hit strips one.
5. Remove the cargo of the lost carriers. Then build the fortification reports.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MeleeTests|FullyQualifiedName~SiegeTests|FullyQualifiedName~ReplayedTurnTests"
```

- `MeleeTests`: the melee cases of `combatResolution.test.ts` and all 5 of `multiSideMelee.test.ts`, and the missile case of `missileCombatRules.test.ts`. New: a hex left to a battle keeps its units while the shuffle still counts its owners, and six seats in one hex resolve.
- `SiegeTests`: `gameActions/fortificationSiege.test.ts` and the siege cases of `fortificationCombat.test.ts`.
- `ReplayedTurnTests.MeleeEndsAsInTheReference`: `meleeLosses`, `fortificationLosses`, and the melee dice. Expected dice: 56 and 60, 50 and 58, and 573 and 712 exported.
- `ReplayedTurnTests.EveryDrawIsTheRecordedOne`: on all 87 turns, the combat stream gave exactly the recorded draws, 1387, 1388 and 5994 in total, with none left and none extra.

Commit: `Resolve melee between any number of sides, and sieges`

---

## Phase 17: The Whole Turn

Open first: `finalizeReadyTurnAfterMelee` in `src/main/gameActions/meleeInterceptReadyFinalize.ts`, `invalidAirBase.ts`, `ownerTurnOrders.ts`, and `reconcileHumanAirActions` in `airDropResolution.ts`.

### Steps

1. Split `StrategicTurn` into a public and an internal entry:

```csharp
public static TurnResult Resolve(MatchState state, GameMap map, IReadOnlyDictionary<SeatId, OrderSet> orders, IRandomSources random);
internal static TurnResult ResolveMerged(MatchState state, GameMap map, OrderSet merged, IReadOnlySet<HexCell> hexesLeftToBattle, IRandomSources random);
```

   `HostedMatch` still has only moves until Phase 20, so it wraps each seat's moves in an `OrderSet` here.
2. `Resolve` merges the orders, owner by owner: the active seats in seat order, then Neutral. An internal class of its own does this.
   1. Drop the rows of units that the seat doesn't own.
   2. Generate the owner's standing order actions. Every owner's actions follow from the same positions.
   3. An explicit row replaces the generated one of the same unit **in its place**. Other explicit rows follow **in text order of their units**, so the order in which a client lists its orders changes nothing.
   4. A generated strike goes away when the unit has an explicit ferry or drop. After the merge, a strike beats a drop, and a drop beats a ferry.
3. `ResolveMerged` runs this order and nothing else:

| Step | What |
|---|---|
| 1 | `TurnLifecycle.BeginResolution` |
| 2 | Missiles, strikes, drops, ranged fire (Phases 11 to 14) |
| 3 | Head-on contact, traversal, moves, ferries (Phase 15) |
| 4 | Melee, sieges, fortification reports (Phase 16) |
| 5 | `ControlResolution` |
| 6 | Air units without a base are lost with their cargo, in creation order: those in a hex with units of fewer than two owners, where no airport is left or the owner doesn't control the hex |
| 7 | `ProductionPass`, `Payroll`, `HireFilling`, `TurnLifecycle.FinishTurn`, `IntelRefresh` and the reports, as before |

   Keep the refusal of a match that isn't planning in both entries.
4. Leave the standing orders of lost units in the state. The reference does too, and the next refresh of their owner removes them. No unit ID is ever used again. **`MatchViewProjection.OwnData` does not filter them today** (it lists every order whose owner is the viewer), so change it to list only the orders of units that are still in `state.Units`, and add a case to `MatchViewProjectionTests`. Then a player never sees an order of a lost unit. Make sure that no report or `IntelRefresh` fails for an order without a unit. A spent missile is the exception: it takes its order with it (Phase 11).
5. Keep `StrategicTurn.cs` under 400 lines.
6. Add `ExportedTurnTests`: all 60 cases through the **public** entry, with each seat's orders as given. Compare the whole `after` state, cargo included, exactly. 136 mercenaries desert in these turns, 38 of them carriers with cargo, so this also proves the payroll of Phase 6.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~AgentWars.Core.Tests.Views|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~InvalidAirBaseTests"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~HostSession|FullyQualifiedName~MatchRunner)"
```

From this phase, the units in a hosted match fight. `MatchRunnerTests` plays whole matches (ten turns, and a three-turn case) and `HostSessionKnockoutTests` plays knockouts. If a scripted infantry march now brings on a fight that changes one of their results, don't loosen the assertion: say in your report what fought and why, and move the units or change the setup only where the test is about something else.

- `ExportedTurnTests`: 60 turns.
- `InvalidAirBaseTests`: `gameActions/invalidAirBase.test.ts` (2).
- `OrderMergeTests`, new: the same result when the seats' sets arrive in another dictionary order and when rows are shuffled. A generated strike goes away for a ferry. A unit of another seat in a set changes nothing. Four human seats fight a whole turn.
- `StrategicTurnTests` and `TurnParityTests` pass order sets now. Change how they call the method, not what they expect. If a unit in `StrategicTurnTests` now fights where the test was about something else, move the units apart and say so in your report.

Update **Randomness as Built** in `doc/architecture-v1.md`.

Commit: `Resolve whole turns with combat`

---

## Phase 18: Recorded Turns Compared Whole

Open first: `AgentWars.Core.Tests/Turns/RecordedTurnTests.cs`, `AgentWars.Core.Tests/Production/RecordedProductionTests.cs` and `AgentWars.Core.Tests/Support/RecordedStates.cs`. This phase changes tests and documents only. A difference it finds is a bug in an earlier phase, so fix it there and run that phase's tests again.

### Steps

1. Replace the two-part `RecordedTurnTests.EveryRecordedTurnEndsAsRecorded` with a whole turn. Start from the recorded state of Phase 11 with the recorded hire orders and intel, call `ResolveMerged` with the recorded `battleHex`, and compare everything the old test compared, plus `rubbleAfter` and `fortifiedAfter`. `unitsAfter` gives every unit's hex. Delete the helpers that joined the two parts and have no other user.
2. Compare recorded cargo by counting the pairs that only one side has. Only the recording has 48 pairs over both matches, which the AI's operations boarded at the end of a turn. Only the port has 15, which they landed. For each of these pairs, both units must live and stand on the same hex. Assert both numbers.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~RecordedProductionTests"
```

- `RecordedTurnTests`: 14 and 13 whole turns, with 1 and 0 knockouts.

Update in `doc/architecture-v1.md`, Limits of the Whole-Turn Comparison: draws are compared now, recorded turns are compared whole, and neither the surviving fortifications nor weather limits it any more. Write the battle and cargo boundary there. Update the sentence on two parts in `doc/devleopment-plan-godot-v2.md`.

Commit: `Compare recorded turns whole, combat included`

---

## Phase 19: Combat Reports and Views

Open first: `missileLaunchVisibleToViewer` in `src/shared/missileStrikeReport.ts`, `fortificationReportVisibleToViewer` in `src/shared/fortificationReport.ts`, and Reference Rules That Change in `doc/multiplayer-v1.md`.

### Steps

1. Add `public CombatReport Combat { get; init; } = CombatReport.Empty;` to `TurnReport`. Its members are all immutable and use `init`:

| Member | Holds |
|---|---|
| `OwnLosses` | `UnitLoss` rows of the seat's own units, with the cause and the owner responsible |
| `EnemyLosses` | Rows of other owners' units that the seat may know |
| `Infrastructure` | Hex, type, number of cells, number of air units lost on the ground |
| `MissileStrikes` | Launcher, target, the four counts |
| `Fortifications` | Hex, owner, lost, remaining |
| `Ferries`, `AirDrops` | The seat's own, with the path or the outcome |
| `HeadOnHeld` | The seat's own units whose move a head-on contact cancelled |

2. Build **what a seat may know** in one place, `Turns/CombatReports.cs`, from the seat's perspective before and after the turn. *Sees* means that the hex is visible before or after it.
   - Its own losses always, with the owner responsible. The reference tells its commanders that owner whatever fog hides. Never a unit ID or hex of a hidden attacker.
   - An enemy loss when the seat caused it, fought in that hex, or sees the hex.
   - An infrastructure loss when the seat caused it, controlled the hex before the turn, or sees the hex.
   - A missile strike when the seat launched it, controlled the target, or sees the target. Only the launching seat gets the missile's ID and origin. Others get the owner and the target.
   - Fortification losses when the seat owns the hex or has explored it.
   - With fog off, all of it.
   - A seat that is knocked out this turn still gets this turn's report.
3. Give `OwnUnit` a `UnitId? Carrier` (its sixth member). Give `MatchView` a `Damage` array as an `init` property with an empty default, because it already has fourteen positional members. The array holds `HexDamage(HexCell Cell, HexInfrastructure Infrastructure)`, for the hexes whose current counts differ from the printed ones and for which `SeatPerspective.KnowsFortifications` is true. These are the counts of `KnownInfrastructure` (Phase 7). The user decided that a seat learns the current controller and fortifications of every hex it has ever explored, and damage follows the same rule. The reference's commanders also read current damage of all explored hexes. `MatchSettings` now shows the bonuses, which every seat may know. The weather is on the map, so the view needs none.
4. A `SeenUnit` gets no carrier, because a seat can't tell that a seen unit is aboard another. The hire check of Phase 6 depends on this.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CombatReportsTests|FullyQualifiedName~AgentWars.Core.Tests.Views|FullyQualifiedName~RecordedTurnTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionHiddenState|FullyQualifiedName~MessageSize|FullyQualifiedName~MessageCodec"
```

- `CombatReportsTests`: the visibility cases of `missileStrikeReport.test.ts` and `fortificationReport.test.ts`, without the text cases. New: for each rule in step 2, a seat that knows and one that doesn't.
- `ReportsNameNoHiddenUnit`: over the 13 recorded turns with fog, every unit of another owner that a report names was seen before or after the turn, was in a fight with the seat, or was lost to it.
- Extend the test that strips what a view may show, so that it covers `Damage` and the combat report.
- `MessageSizeTests`: a six-seat view with a full combat report stays under the 1 MB line limit.

Update `doc/multiplayer-v1.md` with the report rules, the orders accepted at unseen hexes, and the damage a seat knows.

Commit: `Report each seat's fights and show known damage`

---

## Phase 20: The Host and the Commanders Use Order Sets

### Steps

1. Change `ReadyRequest(int TurnNumber, OrderSet Orders)`, `CommanderPlan(ImmutableArray<SeatEdit> Edits, OrderSet Orders)` and `TurnCommitments` to hold order sets. Search for `Moves` in `AgentWars.Host`, `AgentWars.Core/Commanders`, `AgentWars.Host.Tests` and `AgentWars.Core.Tests/Commanders`. About 25 calls of `new ReadyRequest(n, [])` in `AgentWars.Host.Tests` and `TestClient` become `OrderSet.Empty`, and the ones with a move become `OrderSet.Empty with { Moves = [...] }`. `ScriptedPlayer`, `ScriptedPlay`, `TestPlans`, `IllegalCommander`, `MixedPlanCommander` and `ScriptedPlayTests` read `plan.Moves` too. Change the documented JSON of the Ready message in `MessageCodecTests` with the type. Delete the wrapping of moves that Phase 17 left in `HostedMatch`.
2. `HostedMatch.FindMoveProblem` becomes `FindOrderProblem` and calls `OrderRules.FindProblem`. `ApplyAiPlan` calls `OrderRules.KeepLegal` and logs one line for each dropped row. Both normalize the set first, because it comes from outside. A human's Ready with one bad row is refused as a whole, and an AI's bad rows are dropped one by one, as today.
3. A null set or a malformed row must refuse the message and not stop the match, as `ApplyEdit` does.
4. Never tell a client that an order at an unseen hex found nothing. The host's own log may say so.
5. `HostSession.cs` has 574 lines. Only its Ready handler changes. If it grows, move that handler into a class of its own first.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Sessions|FullyQualifiedName~Protocol|FullyQualifiedName~Runner)"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Commanders"
```

New tests in `AgentWars.Host.Tests/Sessions/HostSessionOrderTests.cs`:

- A Ready with a legal strike, launch or ranged attack is accepted and resolved, for a human in the first seat and in the third.
- A Ready with one bad row of each kind is refused whole, with its text, and the seat can send another.
- A Ready without one of the arrays is accepted, and a null set is refused.
- The answer for a target under fog is the same with and without a hidden unit there.
- An AI plan with one bad row of each kind loses only those rows.

Update the Ready message and the `HostedMatch` text in `doc/architecture-v1.md`.

Commit: `Accept every kind of order from every seat in the host`

---

## Phase 21: Scripted Seats Fight

### Steps

1. Extend `ScriptedPlay.Plan` with a new class `ScriptedFire`. It sees only a `MatchView` and the map. In the order of `view.Own.Units`:
   - Armor and ships fire at the nearest unit in `OtherUnits` within weapon range, the first on a tie.
   - An air unit at an own airport strikes `Units` at the nearest one within 3 hexes. Otherwise it does nothing.
   - A missile launches at the first hex within the map's missile range, in cell order, that the seat has explored (a row in `HexSightings`, or any hex when fog is off), that another seat controls and that still has a city. Skip it when there's none. A view also names the controllers of home regions that nobody explored, and a launch there is refused.
   Use the counts in `Damage` before the printed ones. A unit with a carrier does nothing.
2. Make every row legal by construction, because the host refuses a human's whole Ready for one bad row.
3. The scripted commander and the scripted human player share this plan already. Keep it so.
4. `RunnerOptions` and the usage line stay as they are.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ScriptedPlay|FullyQualifiedName~ScriptedFire"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~Runner"
```

- `ScriptedFireTests.EveryScriptedOrderIsLegal`: on `western_europe`, with the seats human, AI, human, AI and a fixed seed, play ten turns in the core. `OrderRules.FindProblem` returns null for every plan, at least one unit is lost, and at least two kinds of fire were used. If ten turns bring no contact, start from a state where two seats stand next to each other, and say so in the test.
- The same match with the same seed gives the same final state twice. Compare its JSON through `ViewJson` for each seat.

Commit: `Let scripted seats fire, strike and launch`

---

## Phase 22: Remaining Documents

Each phase corrected what it made wrong. This one checks the whole set against the code.

### Steps

1. `doc/combat-rules-v4.md`:
   - **Ported So Far** has a row for each new rule with its C# symbols.
   - **What Is Not Ported Yet** keeps only cargo orders and Neutral transports (G3.4), AI operations and spared owners (G3.5), and tactical battles (G3.7).
   - **Differences From the Reference** lists what a seat may be told about a target under fog, the order of explicit rows, a ferry and a drop for one unit, a move of a unit aboard, a rehire of a unit that is secretly aboard a ship, the failed ferry that its owner now learns of, and the air drop quirk.
   - Correct §1, §4 and §8 where the code showed them wrong.
2. `doc/architecture-v1.md`: the status line, What Each Project Holds (`Bonuses` and `Combat`, and units now fight), Randomness as Built, Limits of the Whole-Turn Comparison, and the packs that the loader reads.
3. `doc/devleopment-plan-godot-v2.md`: add **Outcome of G3.3** after the outcome of G3.2, in the same form, with what was compared, what was left for later and the quirk. In the G3.2 outcome, correct only lines that read as current.
4. `doc/multiplayer-v1.md`, `doc/terrain-pipeline.md` (the weather pack is read now), `doc/README.md`, `README.md`, and The Project and Reference Data in `AGENTS.md`. Another session edits the status paragraphs of these files, so change only the words about combat and weather.
5. `doc/agent-effectiveness.md`: every row of this milestone's table is filled in.
6. Search `doc/`, `AGENTS.md`, `README.md` and `reference/README.md` for `do not fight`, `not ported`, `G3.3`, `two parts`, `StandingOrderMoves`, `GeneratedMoves`, `FindMoveProblem` and `DuplicateProblem`, and settle each hit.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
git diff --check
git status --short
```

The guardrail tests are quick and cover names, notices and project references. No file under `AgentWars.Godot` or `AgentWars.Presentation` may be in the status, and `agent-wars-godot.code-workspace` must not be staged.

Commit: `Update the documents for combat, air power and weather`

---

## Risks

| Risk | What to do |
|---|---|
| A draw is off by one, and every later die differs | `ReplayedTurnTests` names the first draw that differs and its step. Fix that one only, then run it again. Never reorder steps to make a later one pass |
| A reference rule treats its human on a path of its own | The exported turns have a human seat with orders of every kind. Use one path, and report a case where both paths really differ |
| Recorded AI lists are not in text order | The recorded tests use the internal entry with the recorded order. Only `Resolve` puts rows in text order |
| `UnitId` sorts by number | Rule 11. The exported turns have units with ordinals above 9 |
| A refusal, view or report leaks a hidden unit | `OrderSecrecyTests`, `CombatReportsTests` and the host's hidden state tests |
| The export script gets success from the reference for an order it dropped | It reads back what was stored and stops. Keep those checks if you change it |
| The other session changes the same status paragraphs | Edit single lines in them, and leave conflicts to the merge |
| A phase is too large for one run | Stop after a step whose tests pass, leave the tree building, and say in the report where the next run starts |

## Done When

- `StrategicTurn` resolves missiles, strikes, drops, ranged fire, head-on contact, moves, ferries, melee, sieges and everything after them, for any mix of two to six seats.
- All 27 recorded turns and all 60 exported turns are compared whole, with every combat draw, head-on draw and die equal.
- Every kind of order goes through one checked path for human and AI seats. No refusal, view or report tells a seat what it may not know.
- A scripted match on `western_europe` has fights, and the host stays the only one that changes the state.
- `AgentWars.Godot`, `AgentWars.Presentation` and `PackFolder.cs` are unchanged.
- The documents name what is ported, what differs, and what waits for G3.4, G3.5 and G3.7.
