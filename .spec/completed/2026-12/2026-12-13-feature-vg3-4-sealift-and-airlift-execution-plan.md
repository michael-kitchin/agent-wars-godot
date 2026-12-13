# Execution Plan: Sealift and Airlift

## Goal

Build Milestone G3.4 of `doc/devleopment-plan-godot-v2.md`. When it's done:

- Every seat can load land units onto ships and air units, and unload them, within the reference's slot limits and port rules.
- Neutral's loaded transports unload or sail to a landing each turn.
- All of that is compared with turns exported from the running reference.
- As a separate last part, each seat's turn report holds the moves and dice that the seat may know about, so a client can play the turn back.

| Phase | Result | Depends on |
|---|---|---|
| 1 | Boarding, slot edits, landings and Neutral transports exported from the reference, committed | Nothing |
| 2 | Cargo slots, and the hexes where a ship can load and unload | 1 |
| 3 | The cargo slot edit, in the core and in the protocol | 2 |
| 4 | Boarding orders: checked, merged, and applied when the turn opens | 3 |
| 5 | Going ashore by a move, with one rule for each kind of seat | 4 |
| 6 | Neutral transports | 2 |
| 7 | Exported turns compared whole, crowded turns with cargo, hosted matches, and the remaining documents | 3 to 6 |
| 8 | Moves and dice in each seat's turn report | 7 |

### Choices the User Made

These are settled. Don't reopen them.

| Subject | Choice |
|---|---|
| Two ways to load | Every seat may use both. A **cargo slot edit** takes effect at once during planning. A **boarding order** is part of the plan that Ready commits, and is applied when the turn opens, before missiles |
| Limits | A ship has 4 slots and an air unit 2. Infantry takes 1 and armor 2. Air units carry infantry only. A ship loads only on the reference's boarding hexes |
| Going ashore by a move | **The two kinds of seat differ, as in the reference.** A human seat must first unload on a landing hex. An AI seat can order a unit aboard to move, which takes it off the carrier in that one order |
| An illegal AI move | Copy the reference, also where it leaves a unit in open water, and list it as a kept reference bug. Don't invent another rule |
| Neutral | Exactly as in the reference, including deleting a loaded ship that has no landing |
| Scripted seats | They don't use transports |
| Moves and dice | Included here, as the last and separate phase, with leak tests and a written rule for a move that is only partly in sight |

### What This Milestone Doesn't Change

- `AgentWars.Godot` and `AgentWars.Presentation`. Another session builds the client in its own worktree. A build is enough to show that they still compile.
- `AgentWars.Core.Tests/Support/PackFolder.cs`, which that session links.
- Existing files in `reference/` other than `README.md`.
- `AgentWars.Core/Commanders`.
- The reference clone, `F:\Data` and the user's recorded matches. Nothing here needs the last two.

### Out of Scope

| Left out | Where it belongs |
|---|---|
| AI operations that board and unload units, parsing a model's reply, the change of a too-long AI move into a march | G3.5 |
| Boarding inside a tactical battle | G3.7 |
| The stack callout where a player picks slots, the context modes that only decide what that screen shows, and drawing the playback | G4 |
| Sight cues, toast and report texts, the legs that a strike or drop flies | G4 |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment (Purpose, When to use, Expected outcome, Exceptions) on every type and member except an `override`, including private fields, enum members, constructors and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. **The C# in this plan leaves out `using` lines, comments, and some argument checks and log lines, only to save space. Copied as it is, it breaks the rules.**
2. Run everything from the repository root, in phase order. Commit only if your run's instructions permit it, one commit per phase, after its **Verify** section passes. Stage files by name, never with `git add -A` or `git commit -a`.
3. `agent-wars-godot.code-workspace` holds the user's own change, which the user wants committed on this branch exactly as it is. Commit it once, in a commit of its own, with the first commit you are permitted to make. Never edit it.
4. Never put labels from this plan (phase numbers, table rows) in commit messages, the pull request, code, configuration, `doc/` or the decisions log. Milestone names such as G3.4 are allowed only in `doc/`, `README.md` and `AGENTS.md`.
5. **Every seat is a peer.** Never assume one human seat, a number of sides, or that a match has an AI seat. The one exception is `AshoreRules.MoveUnloads` in Phase 5. No other new code asks for a seat's kind.
6. `AgentWars.Core` never references Godot. Only `AgentWars.Core/Geometry` uses the H3 library.
7. Log as rule 2 says: `GameLog.Debug` at the start of a public method that does work, `GameLog.Trace` in one that only reads. Never log once per hex, unit or slot: code that runs inside a loop calls helpers that don't log. Guard public reference arguments with `ArgumentNullException.ThrowIfNull`.
8. Build with no warnings. Don't suppress one, and don't use the null-forgiving `!`.
9. Keep files at 600 lines or fewer and methods at six parameters or fewer. `HostSession.cs` already has 575 lines, and this plan needs no change in it.
10. Sort text with `StringComparer.Ordinal`. `UnitId` compares by number, so `a1-i2` comes before `a1-i10`, while the reference sorts IDs as text. Where this plan says *text order*, sort by `ToString()` with `StringComparer.Ordinal`. Where it says *creation order*, keep the order of `state.Units`.
11. Nothing in Phases 2 to 8 draws a random number. If a draw count changes, you have a bug.
12. Never change a golden value or an expected value taken from a reference test, and never leave a case out to make a test pass. A difference you can't explain is a bug in the port. If you can't find it, stop and report it.
13. The reference clone is `../agent-wars-public`. It's read-only, and its working tree is newer than the tag. Read it with `git -C ../agent-wars-public show v3.10.3:<path>`. Paths below that start with `src/` are reference paths. Open each one a phase names before you write its code.
14. When a phase names a reference test file, port its cases with the same meaning, with seat IDs in place of `'human'` and `'opponent'`. Skip only cases whose code is out of scope, and name each one in your report.
15. Keep temporary files in a new folder of your own in your scratchpad, never in the repository. Below, `$SCRATCH` is that folder.
16. Run only the tests that each phase names. A later stage runs the full suites. No test may depend on a short time limit.
17. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase. Add the table `G3.4 Sealift and Airlift` with the first phase, in the layout of the G3.3 one. Name rows by what they build, and leave the hours blank.
18. If the code must differ from this plan, make the change, then log it as a decision.
19. When a phase makes a statement in `doc/`, `AGENTS.md`, `README.md` or `reference/README.md` wrong, correct it in the same phase. The client session edits the same status paragraphs, so keep edits to them short.

## Facts Checked While Planning

- **The exporter in Phase 1 was run twice** in the compiled copy of the reference at `v3.10.3`, and gave the same manifest both times. It takes about four minutes.
- **The core rules below were built and run.** A scratch copy of `AgentWars.Core` with the listings of Phases 2 to 6 gave the reference's answer for every row of the four exported files: 1,419 hexes, 540 slot edits, 15 Neutral preparations and 30 whole turns (units, cargo, control and Neutral's orders). So a difference you see most likely comes from your code, not from the design.
- **A review repeated it in a scratch clone of the repository.** The listings of Phases 2 to 6 build there with no warnings. All 30 turns end with the same units, cargo, control, rubble, damage, fortifications, queues, stored points, credits and knockouts, so step 2 of Phase 7 can compare every table.
- **Only two existing tests fail with the new rules**, out of the core tests for orders, combat, turns, state and edits, and the `HostSession` tests. Both expect the old rule, and Phase 5 changes them: `TurnMovesTests.CargoFollowsItsShipAndAPassengerWithAMoveGoesAshore` and `HostSessionOrderTests.AnAiPlanLosesOnlyItsBadRows`. If another one fails, look for a bug in your code first.
- **Crowded turns with boardings** (three, five and six seats, human and AI) kept every check in the clone, with `UnloadForMoves` and the rule against a boarding and a move for one unit in place. Each map kept 10 to 12 boardings over its two seeds.
- **Nothing was run for** the ported reference tests, hosted matches with cargo, the slot edit in the protocol, a loaded Neutral transport in a crowded turn, or Phase 8.
- **Two traps were found that way**, and both are easy to bring back:
  - Distances to Neutral's landings must come from `HexLines.Distance`, not from `HexRange.Distance`. The reference skips a hex that H3 can't measure, and `HexRange` measures it anyway.
  - An AI move to the unit's own hex must be dropped before the turn. If it stays, the unit boards a ship, the ship sails, and the move pulls the unit back off it.
- **The recorded matches hold no loaded Neutral transport and no embark order**, so they prove nothing new here. They must still pass. `RecordedTurnTests` accepts 48 boardings and 15 landings that the AI's operations made after a turn. Operations come with G3.5, so don't change those two counts.
- **No new package, dataset or vendored file is needed**, so `THIRD-PARTY-NOTICES.md` doesn't change.

### What Each Check Covers

| Rule | Exported | Only in ported or new tests |
|---|---|---|
| Boarding and landing hexes for every owner, with lost seaports | 1,419 hexes on three maps | |
| Slot edits and their refusals | 540 edits, with every refusal but one | The texts for a carrier with no room |
| Boarding orders, legal and not, and transfers between carriers | 521 orders | The refusal texts. The reference skips a bad row without a word |
| AI moves of units aboard | 230, of which 133 are dropped after the unit has left its carrier | |
| A unit that boards and moves on the same turn | 181 | |
| Neutral transports | 75 loaded ones alone, 150 in whole turns | An occupied landing, which no exported ship chooses |
| Human boarding orders, several human seats, five or six sides, fog | None, the reference can't play them | Crowded turns and host tests |

---

## Phase 1: Turns Exported From the Reference

No recorded or exported turn holds an embark order, so this phase makes its own data. It changes no product code.

### Steps

1. Create `reference/sealift-rules/export-sealift.cjs` with exactly this text:

```js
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
```

2. Run it in the compiled copy of the reference. Your run's instructions name its folder. If it's gone, make one as `reference/README.md` describes under `scenarios/`. Check first that its `package.json` says `3.10.3`.

```powershell
$repo = (Get-Location).Path
Push-Location <the compiled copy>
node "$repo/reference/sealift-rules/export-sealift.cjs" "$SCRATCH/sealift"
Pop-Location
```

   Use Node 24, as `AGENTS.md` says for the exporters (check `node --version` first). Run it in the background, or with a time limit of at least eight minutes. It prints the reference's log, which you can ignore.

3. Compare its `manifest.json` with these values. If one differs, stop and find out why before you go on.

| File | Cases | SHA-256 of the text |
|---|---|---|
| `turns` | 30 | `ccd8ecee2a5ba8f0ca793222cbc2c1c2fa2518928662716f1991fa4ec8d56e82` |
| `slots` | 9 | `8a22ea093c396a2dc08f7b60706e2188ff3eaa1dafc4daa59b7ad022b0a8838d` |
| `hexes` | 3 | `4ef379adf78eefdbd68834edee583c283f7acc35cd1ee15bc53de9690945688f` |
| `neutral` | 15 | `d6059d9ec5760141e68826d35f4073e7c5820abc6ada90c73778030c1afcdb32` |

4. Copy the four `.jsonl.gz` files and `manifest.json` into `reference/sealift-rules/`. `.gitattributes` already covers `reference/**/*.gz`.
5. In `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj`, add one line like the others, with `LinkBase="ExportedSealift"`.
6. Create `AgentWars.Core.Tests/Support/ExportedSealift.cs`, modeled on `ExportedCombat.cs`, with `Turns()`, `Slots()`, `Hexes()` and `Neutral()`.
7. Create `AgentWars.Core.Tests/Support/ExportedSealiftFileTests.cs`, modeled on `ExportedCombatFileTests.cs`. It checks these totals:
   - `turns`: 30 cases. Over all cases, `before.cargo` has 951 rows, `cargoAfterReplies` 721 and `after.cargo` 789. `orders` has 521 boardings, 109 moves of the human and 504 of the AI seats, and `keptMoves` has 273 of the AI seats.
   - `slots`: 9 cases with 60 edits each, 277 of them accepted.
   - `hexes`: 842, 272 and 305 rows, in that order.
   - `neutral`: 15 cases, with 70 `defend` and 28 `march` rows in `after.standing`, and 24 fewer units after than before.
8. Documents:
   - `reference/README.md`: a section `sealift-rules/` in the layout of `combat-rules/`, with the formats below and how to write the files again.
   - `AGENTS.md`, Reference Data: one sentence with the folder and its command.
   - `doc/agent-effectiveness.md`: the new table.

### Formats

Every case has `args` `[match, seed]`, with the same `match` as in `combat-rules/`, so `CombatStates.Start` reads it. Bonuses and fog are off. A state (`before`, `after`) has the fields of `combat-rules/` and also `standing`: `[unit, type, hex or null, avoidEnemies, engageEnRoute]`. `CombatStates.With` reads `before` as it is.

- **`turns`:** `orders` is `[owner, { moves, boardings }]` for each seat, as a player or a model would give them. `keptMoves` is `[owner, moves]` after the reference checked them. `cargoAfterReplies` is the cargo after the AI replies were read, before the turn. `after` is the state after the turn.
- **`slots`:** `before`, then `edits`, each with `edit` (`[carrier, slot, unit or null]`), `refused` (text or null), and the `cargo` and `marches` (unit IDs) after it. The edits follow each other on one state.
- **`hexes`:** `control`, then `hexes` as `[cell, seaports, board, unload]`. `board` and `unload` have one flag for each owner, in seat order and then Neutral, for example `0100`.
- **`neutral`:** `before`, and then, after `prepareNeutralTransportsForTurn` alone, the `units` (IDs), `cargo` and `standing`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedSealiftFileTests"
```

Done when both pass, the manifest equals the table, and `git status` shows only files in `reference/`, the test project, `AGENTS.md`, `doc/`, `.spec/` and the user's workspace file.

---

## Phase 2: Cargo Slots and Transport Hexes

Two sets of pure rules that the engine uses now and the client's slot screen will use later, so both are public.

Read first: `src/shared/carrierCargoRules.ts`, `src/shared/sealiftEmbarkEligibility.ts`, `src/main/gameActions/sealiftHexEligibility.ts` and the tests of the first two.

### Steps

1. Create `AgentWars.Core/State/CargoSlots.cs`. Give `CargoSlot` a file of its own if the naming check asks for it:

```csharp
public readonly record struct CargoSlot(UnitId? Unit, UnitId? CoveredBy);

public static class CargoSlots
{
    public const int ShipSlots = 4;
    public const int AirSlots = 2;
    private const int InfantryCost = 1;
    private const int ArmorCost = 2;
    public const string CannotCarry = "That unit cannot carry land units.";

    public static int CountOf(UnitType carrier) => carrier switch
    {
        UnitType.Naval => ShipSlots,
        UnitType.Air => AirSlots,
        _ => 0,
    };

    public static bool Carries(UnitType carrier, UnitType unit) => carrier switch
    {
        UnitType.Naval => unit is UnitType.Infantry or UnitType.Armor,
        UnitType.Air => unit == UnitType.Infantry,
        _ => false,
    };

    public static bool Fits(UnitType carrier, IEnumerable<UnitType> cargo) => cargo.Sum(CostOf) <= CountOf(carrier);

    public static string FullReason(UnitType carrier) => carrier switch
    {
        UnitType.Naval => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"That naval unit has no room for it. A naval unit has {ShipSlots} cargo slots: infantry takes {InfantryCost} and armor {ArmorCost}."),
        UnitType.Air => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"That air unit has no room for it. An air unit carries up to {AirSlots / InfantryCost} infantry."),
        _ => CannotCarry,
    };

    public static ImmutableArray<CargoSlot> Layout(UnitType carrier, IEnumerable<UnitId> cargo)
    {
        ArgumentNullException.ThrowIfNull(cargo);
        var slots = new CargoSlot[CountOf(carrier)];
        int next = 0;
        foreach (UnitId unit in cargo.Where(unit => Carries(carrier, unit.Type)).OrderBy(unit => unit.Type == UnitType.Armor ? 0 : 1).ThenBy(unit => unit.ToString(), StringComparer.Ordinal))
        {
            int cost = CostOf(unit.Type);
            if (next + cost > slots.Length)
            {
                continue;
            }

            slots[next] = new CargoSlot(unit, null);
            if (cost == ArmorCost)
            {
                slots[next + 1] = new CargoSlot(null, unit);
            }

            next += cost;
        }

        return [.. slots];
    }

    private static int CostOf(UnitType unit) => unit switch
    {
        UnitType.Infantry => InfantryCost,
        UnitType.Armor => ArmorCost,
        _ => 0,
    };
}
```

   `Layout` puts armor first, then infantry, each in text order, and leaves out what doesn't fit.

2. Create `AgentWars.Core/State/TransportHexes.cs`:

```csharp
public static class TransportHexes
{
    public static bool CanBoard(GameMap map, MatchState state, Owner owner, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return false;
        }

        return hex.Terrain switch
        {
            TerrainKind.Coastal => true,
            TerrainKind.Water => HasSeaport(state, cell) && Controls(state, owner, cell),
            _ => HasSeaport(state, cell) && hex.HasSeaAccess,
        };
    }

    public static bool CanUnload(GameMap map, MatchState state, Owner owner, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return false;
        }

        return hex.Terrain switch
        {
            TerrainKind.Coastal or TerrainKind.Wetlands => true,
            TerrainKind.Water => HasSeaport(state, cell) && Controls(state, owner, cell),
            _ => HasSeaport(state, cell),
        };
    }

    private static bool HasSeaport(MatchState state, HexCell cell) => state.Infrastructure.GetValueOrDefault(cell).Seaports > 0;

    private static bool Controls(MatchState state, Owner owner, HexCell cell) => state.Control.TryGetValue(cell, out Owner controller) && controller == owner;
}
```

   Seaports come from `state.Infrastructure`, so a bombed seaport no longer counts. A seat asks only about the hex of its own carrier, which it always sees, so a refusal can't show anything about a hidden hex.

### Tests

- `AgentWars.Core.Tests/State/CargoSlotsTests.cs`: port `src/shared/carrierCargoRules.test.ts`. Its last case, who fights while embarked, should already be in `CargoTests`. Check that, and port it there if it isn't.
- `AgentWars.Core.Tests/State/TransportHexesTests.cs`: port `src/shared/sealiftEmbarkEligibility.test.ts`, and compare all rows of `ExportedSealift.Hexes()` for every owner. For that, take `Control` from the case, and set the seaport count of every listed hex. Collect all differences and show the first few, as `ExportedTurnTests` does.

### Documents

In `doc/combat-rules-v4.md`:

- In **Ported So Far**, add a row for the slots and the transport hexes (§9.1).
- In §9.2, correct the sentence on manual debark. It names only coastal hexes and controlled water seaports, but the reference code also allows wetlands and land seaports, as §14.1 says.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CargoSlotsTests|FullyQualifiedName~TransportHexesTests|FullyQualifiedName~CargoTests"
```

---

## Phase 3: The Cargo Slot Edit

A seat changes one slot of one carrier during planning, with immediate effect. Picking a unit replaces the slot's occupant and takes the unit off any other carrier. An empty choice unloads the slot.

Read first: `src/main/gameActions/sealiftStackPopup.ts` (`executeSealiftSlotUpdate`), `sealiftSlotAssignment.ts` and `sealiftSlotActions.ts`, with the tests of the first two.

### Steps

1. Create `AgentWars.Core/Orders/BoardingRules.cs` with only the constants `AirTakesInfantry`, `AtSea` and `NeedsPort` and the method `HexProblem`, as listed in Phase 4. Phase 4 adds the rest.
2. Create `AgentWars.Core/Orders/CargoEdits.cs`. The order of the checks decides which text a seat gets, so keep it:

```csharp
public static class CargoEdits
{
    public const string CarrierNotHere = "Selected naval unit is not in this stack.";
    public const string CannotUnloadHere = "Debark is not available at this location.";
    public const string UnitNotHere = "Selected land unit is not available for this stack.";
    public const string SlotCovered = "That slot is filled by the armor in the slot before it.";

    public static StateChange SetSlot(GameMap map, MatchState state, SeatId seat, (UnitId Carrier, int Slot, UnitId? Unit) edit)
    {
        var owner = Owner.Of(seat);
        MatchUnit? carrier = state.Units.FirstOrDefault(unit => unit.Id == edit.Carrier && unit.Owner == owner);
        if (carrier is null || CargoSlots.CountOf(carrier.Type) == 0 || (carrier.Type == UnitType.Air && !HasInfantry(state, carrier)))
        {
            return StateChange.Refused(CarrierNotHere);
        }

        if (HexProblem(map, state, carrier, edit.Unit) is { } hexProblem)
        {
            return StateChange.Refused(hexProblem);
        }

        if (edit.Unit is { } wanted)
        {
            if (carrier.Type == UnitType.Air && wanted.Type != UnitType.Infantry)
            {
                return StateChange.Refused(BoardingRules.AirTakesInfantry);
            }

            if (wanted.Type is not (UnitType.Infantry or UnitType.Armor) || !state.Units.Any(unit => unit.Id == wanted && unit.Owner == owner && unit.Cell == carrier.Cell))
            {
                return StateChange.Refused(UnitNotHere);
            }
        }

        ImmutableArray<CargoSlot> slots = CargoSlots.Layout(carrier.Type, Cargo.Passengers(state, carrier.Id).Select(unit => unit.Id));
        if (edit.Slot < 1 || edit.Slot > slots.Length)
        {
            return StateChange.Refused(string.Create(CultureInfo.InvariantCulture, $"That carrier has only {slots.Length} cargo slots."));
        }

        CargoSlot slot = slots[edit.Slot - 1];
        if (slot.CoveredBy is not null)
        {
            return StateChange.Refused(SlotCovered);
        }

        UnitId[] cargo = [.. slots.Select(row => row.Unit).OfType<UnitId>().Where(unit => unit != slot.Unit && unit != edit.Unit)];
        if (edit.Unit is { } boarding && !CargoSlots.Fits(carrier.Type, cargo.Append(boarding).Select(unit => unit.Type)))
        {
            return StateChange.Refused(CargoSlots.FullReason(carrier.Type));
        }

        return StateChange.Applied(Changed(state, carrier.Id, slot.Unit, edit.Unit));
    }

    private static bool HasInfantry(MatchState state, MatchUnit carrier) =>
        state.Units.Any(unit => unit.Type == UnitType.Infantry && unit.Owner == carrier.Owner && unit.Cell == carrier.Cell);

    private static string? HexProblem(GameMap map, MatchState state, MatchUnit carrier, UnitId? unit)
    {
        if (carrier.Type == UnitType.Air)
        {
            return null;
        }

        if (unit is null)
        {
            return TransportHexes.CanUnload(map, state, carrier.Owner, carrier.Cell) ? null : CannotUnloadHere;
        }

        return BoardingRules.HexProblem(map, state, carrier);
    }

    private static MatchState Changed(MatchState state, UnitId carrier, UnitId? leaving, UnitId? boarding)
    {
        MatchState changed = state with
        {
            Units = [.. state.Units.Select(unit => unit.Id == boarding ? unit with { Carrier = carrier } : unit.Id == leaving ? unit with { Carrier = null } : unit)],
        };
        return boarding is { } aboard && changed.StandingOrders.TryGetValue(aboard, out StandingOrder? order) && order.Type == StandingOrderType.March
            ? changed with { StandingOrders = changed.StandingOrders.Remove(aboard) }
            : changed;
    }
}
```

   - Loading cancels the unit's `march` and no other standing order. Unloading cancels nothing. The reference also deletes the unit's pending move. The port's host stores no pending moves, so there's nothing to delete. A client drops its own planned move.
   - A unit the seat doesn't own, a unit that doesn't exist and a unit on another hex all get `UnitNotHere`. The reference answers a missing unit on an air carrier with the infantry text. Here the text depends only on the unit type in the ID, so it never shows whether a hidden unit exists.

3. In `AgentWars.Core/Edits/SeatEdit.cs`, add `SetCargoSlotEdit(UnitId Carrier, int Slot, UnitId? Unit) : SeatEdit`. Slots count from 1.
4. In `SeatEdits.Apply`, add its case through the existing `Orders(...)` helper, which refuses outside planning and for a seat that is out.
5. In `MessageCodec.EditKinds`, add `(typeof(SetCargoSlotEdit), "setCargoSlot")`.

`HostSession` needs no change. It already answers an edit to its own seat and sends that seat its new view, where `OwnUnit.Carrier` shows the result.

### Tests

- `AgentWars.Core.Tests/Orders/CargoEditsTests.cs`:
  - Port `sealiftSlotAssignment.test.ts` and `sealiftStackPopup.test.ts`, and the slot case of `airlift.test.ts`. Skip cases that only test the screen's data (`showSealiftSection`, disabled controls, row order), and name them in your report.
  - Play all nine cases of `ExportedSealift.Slots()`. Give each unit of `before.standing` a stored order of its type first. After each edit compare the refusal, the cargo and the units with a `march`.
  - The full text for a ship and for an air unit, which the export doesn't reach.
  - An enemy's carrier and a missing carrier get the same text. So do an enemy's infantry and a missing one.
- `AgentWars.Core.Tests/Edits/SeatEditsTests.cs`: the edit works for a human seat and for an AI seat, and is refused outside planning and for a seat that is out.
- `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`: add the edit, with and without a unit, to `EveryEditKindRoundTrips`.

### Documents

- `doc/combat-rules-v4.md`: in §9.1, name the C# symbols. In **Ported So Far**, add a row.
- `doc/multiplayer-v1.md`, Plans and Ready: a cargo slot edit is one of the edits that change the state at once, is open to every seat, and sends a new view only to its own seat.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CargoEditsTests|FullyQualifiedName~SeatEditsTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~MessageCodecTests"
```

---

## Phase 4: Boarding Orders

A boarding order is a row of the order set. It's checked when the plan is given, and again when the turn opens.

Read first: `src/main/gameActions/sealiftEmbarkOrders.ts` (`applyEmbarkOrdersForPlayer`) with its test, `airlift.ts`, and the part of `readyStrategicResolutionPipeline.ts` from the merge of the orders to the missiles.

### Steps

1. Create `AgentWars.Core/Orders/BoardingOrder.cs` with `public readonly record struct BoardingOrder(UnitId Unit, UnitId Carrier);`.
2. In `OrderSet`, add `ImmutableArray<BoardingOrder> Boardings { get; init; } = []` as the first list, and add it to `Normalized()`. A Ready that leaves it out still decodes.
3. Complete `AgentWars.Core/Orders/BoardingRules.cs`:

```csharp
public static class BoardingRules
{
    public const string OnlyLandUnits = "Only infantry and armor can board a carrier.";
    public const string OtherHex = "A unit can board only a carrier on its own hex.";
    public const string AirTakesInfantry = "An air unit can carry only infantry.";
    public const string AtSea = "Sealift assignments cannot be changed while at sea.";
    public const string NeedsPort = "Embarkation requires a valid port.";

    public static string? Check(GameMap map, MatchState state, SeatId seat, BoardingOrder order)
    {
        if (OrderTargets.Own(state, seat, order.Unit, out string? refusal) is not { } unit || OrderTargets.Own(state, seat, order.Carrier, out refusal) is not { } carrier)
        {
            return refusal;
        }

        if (unit.Type is not (UnitType.Infantry or UnitType.Armor))
        {
            return OnlyLandUnits;
        }

        if (!CargoSlots.Carries(carrier.Type, unit.Type))
        {
            return carrier.Type == UnitType.Air ? AirTakesInfantry : CargoSlots.CannotCarry;
        }

        if (unit.Cell != carrier.Cell)
        {
            return OtherHex;
        }

        if (carrier.Type == UnitType.Naval && HexProblem(map, state, unit) is { } problem)
        {
            return problem;
        }

        IEnumerable<UnitType> cargo = Cargo.Passengers(state, carrier.Id).Where(aboard => aboard.Id != unit.Id).Select(aboard => aboard.Type).Append(unit.Type);
        return CargoSlots.Fits(carrier.Type, cargo) ? null : CargoSlots.FullReason(carrier.Type);
    }

    internal static string? HexProblem(GameMap map, MatchState state, MatchUnit unit) =>
        TransportHexes.CanBoard(map, state, unit.Owner, unit.Cell) ? null
        : map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water ? AtSea : NeedsPort;

    internal static MatchState Board(MatchState state, BoardingOrder order) =>
        state with { Units = [.. state.Units.Select(unit => unit.Id == order.Unit ? unit with { Carrier = order.Carrier } : unit)] };

    internal static MatchState Apply(GameMap map, MatchState state, SeatId seat, ImmutableArray<BoardingOrder> orders) =>
        orders.Aggregate(state, (current, order) => Check(map, current, seat, order) is null ? Board(current, order) : current);
}
```

   - **Rows depend on each other.** The first may fill the last slot, and one may free a slot by moving a unit to another carrier. So rows are always checked in the order given, each on the state after the rows before it.
   - A row for the carrier that the unit is already on is legal and changes nothing.

4. `OrderRules.FindProblem` (a whole human Ready):
   - Add the duplicate check with the text `"Duplicate boarding order for {0}"` after the other duplicate checks.
   - Check the rows after all other kinds, in order, each on the state with the earlier rows applied.
   - Check every other kind against the state **without** the boardings, as the reference does. So a drop by an air unit whose infantry boards on the same turn is refused.
5. `OrderRules.KeepLegal` (an AI plan):
   - Keep rows the same way, and drop a bad one with its reason.
   - **Look for a duplicate before applying a row.** The existing `Keep` helper checks a row before it looks for a duplicate, so a row that is dropped as a duplicate must not change the running state. The simplest correct form is a loop of its own for boardings.
6. `OrderMerge.Merge`: keep the rows of units the owner owns, in the order sent, and the last row of a unit. Don't sort these rows by unit text as the other lists are, because their order decides who gets the last slot:

```csharp
Boardings = [.. explicitSet.Boardings.Where(row => owned.Contains(row.Unit)).Reverse().DistinctBy(row => row.Unit).Reverse()],
```

7. `TurnCombat.Resolve`: after the argument checks and the log line, apply the boardings of every seat in the order of `orders`, and build the `CombatLedger` on the result. This is before missiles, and after standing orders have made their moves. Neutral has no rows. A row that is no longer legal does nothing:

```csharp
MatchState boarded = orders.Aggregate(state, (current, row) => row.Owner.Seat is { } seat ? BoardingRules.Apply(map, current, seat, row.Orders.Normalized().Boardings) : current);
```

### Tests

- `AgentWars.Core.Tests/Orders/BoardingRulesTests.cs`: port `sealiftEmbarkOrders.test.ts` and the order case of `airlift.test.ts`. Add every refusal text, a missing unit and an enemy's (same text, also for the carrier), and a row for a unit's present carrier.
- `OrderRulesTests`: the existing test of sets with missing lists also covers `Boardings`. A human set with one bad boarding is refused with its reason, and an AI set loses only that row. The second of two rows can be legal only because the first made room. A dropped duplicate leaves no trace on later rows.
- `OrderMergeTests`: the sent order is kept, and another owner's unit is dropped.
- New `AgentWars.Core.Tests/Combat/BoardingTurnTests.cs`, on a `CombatScene`:
  - A unit boards and sails with its ship on the same turn.
  - A unit that boards a ship destroyed by an air strike on the same turn is lost with it, which proves that boarding comes first.
- `CrowdedTurnTests`:
  - Give `RandomOrders` boardings: some of the seat's land units, half of them to a carrier on the same hex and the rest to any of its carriers.
  - Leave `Boardings` unreversed in `Reversed`, with a comment that says why.
  - Assert that at least five boardings are kept for each map, so the test can't pass without any.
- `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`: a Ready with a boarding decodes to the same row, and a Ready without the list decodes to none.

### Documents

- `doc/combat-rules-v4.md`:
  - §4.0, §5 and §9.2, with the C# symbols, and a row in **Ported So Far**.
  - In §9.1, correct "Armor units are assigned before infantry". That holds for the layout of the slots. Boarding orders are applied in the order given.
  - Under **What a Player May Notice**: every seat may give boarding orders, while the reference's human only edits slots. Also an exception to **The order of explicit rows**: boardings are applied in the order given.
- `doc/multiplayer-v1.md`, Plans and Ready: add boarding orders to the kinds of order.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~BoardingRulesTests|FullyQualifiedName~BoardingTurnTests|FullyQualifiedName~OrderRulesTests|FullyQualifiedName~OrderMergeTests|FullyQualifiedName~CrowdedTurnTests|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~ExportedTurnTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~MessageCodecTests"
```

---

## Phase 5: Going Ashore by a Move

The user chose to keep the reference's two rules. It's a deliberate exception to treating every seat alike, so it lives in one method, `AshoreRules.MoveUnloads`. Everything else asks that method.

| Seat | A move to another hex for a unit aboard | How the unit gets ashore |
|---|---|---|
| Human | Refused: `Embarked land units cannot receive independent movement orders. Debark first.` | It's unloaded with a cargo slot edit on a landing hex, and can then move on the same turn |
| AI | Takes the unit off its carrier as soon as the plan is accepted, on any hex. Then the move is checked like any other | The move itself. A move to its own hex unloads it and it stays |
| Neutral | No one orders Neutral. A generated move would unload the unit | `NeutralTransports`, in Phase 6 |

Read first: in `src/main/openRouter/envelopeOrderRows.ts` the rows `explicit_move` and `disembark`, and in `src/main/gameActions/sealift.ts` `autoDebarkNonHumanLandUnitIfMovingIndependently` and `shouldSkipEmbarkedLandIndependentMove`, with `sealift.test.ts`.

### Steps

1. Create `AgentWars.Core/Orders/AshoreRules.cs`:

```csharp
public static class AshoreRules
{
    public static bool MoveUnloads(MatchState state, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(state);
        return !state.IsHuman(owner);
    }

    public static (MatchState State, OrderSet Orders) UnloadForMoves(GameMap map, MatchState state, SeatId seat, OrderSet orders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(orders);
        var owner = Owner.Of(seat);
        if (!MoveUnloads(state, owner))
        {
            return (state, orders);
        }

        Dictionary<UnitId, MatchUnit> own = state.Units.Where(unit => unit.Owner == owner).ToDictionary(unit => unit.Id);
        HashSet<UnitId> leaving = [.. orders.Moves.Where(move => own.ContainsKey(move.Unit) && map.Hexes.ContainsKey(move.To)).Select(move => move.Unit)];
        MatchState unloaded = state with { Units = [.. state.Units.Select(unit => unit.Carrier is not null && leaving.Contains(unit.Id) ? unit with { Carrier = null } : unit)] };
        return (unloaded, orders with { Moves = [.. orders.Moves.Where(move => !own.TryGetValue(move.Unit, out MatchUnit? unit) || unit.Cell != move.To)] });
    }
}
```

   - The orienting comment of `MoveUnloads` says that this is the one place where the kinds of seat differ in what they may do, that the difference is deliberate, and that `doc/multiplayer-v1.md` records it.
   - `StandingOrderAssignment.AvoidsEnemiesByDefault` asks for the kind of seat for another purpose. Put the shared question in `public bool IsHuman(Owner owner)` on `MatchState` (true only for a seat of kind Human, so false for Neutral), and let both methods call it. The listing above already does so for `MoveUnloads`.
   - The reference drops every AI move to the unit's own hex, because it counts as already there. So `UnloadForMoves` removes those rows for an AI seat, also for a unit that isn't aboard. A generated move of the unit then stands, as in the reference.

2. `MoveRules.Check`: refuse with `Embarked` only when `!AshoreRules.MoveUnloads(state, unit.Owner)`. For an AI seat the other checks then apply from the unit's hex, at sea too.
3. `HostedMatch.ApplyAiPlan`: after the edits and before `OrderRules.KeepLegal`, normalize the orders, call `UnloadForMoves`, store the returned state in `State`, and pass the returned orders on. **The unit stays off its carrier even when `KeepLegal` then drops the move.** That is the reference's bug, copied on purpose. Say so in a comment at that line.
4. `TurnMovement.Resolve`: before head-on contact, leave out the moves of units aboard whose owner's moves don't unload:

```csharp
HashSet<UnitId> staying = [.. ledger.State.Units.Where(unit => unit.Carrier is not null && !AshoreRules.MoveUnloads(ledger.State, unit.Owner)).Select(unit => unit.Id)];
```

   This matters when a human's unit has a march and a boarding order on the same turn. The march made its move before the unit boarded, and the unit must stay aboard. Leave the rest of `TurnMovement` as it is. It already takes an AI's passenger ashore.

5. A human set that holds a boarding and a move for the same unit contradicts itself. In `OrderRules`, one private helper finds it for a seat whose moves don't unload: `FindProblem` refuses the set with `MoveRules.Embarked`, and `KeepLegal` drops the move. An AI may send both, as in the reference: its unit boards, and then leaves with its move.
   - It covers every move of the unit, also one to its own hex.
   - In `KeepLegal`, only a boarding that was kept counts. A unit whose boarding was dropped keeps its move.
   - In `FindProblem`, look for it last, after every row was checked, so that a more exact reason comes first.

### Tests

- `AgentWars.Core.Tests/Orders/AshoreRulesTests.cs`:
  - A human seat, a second human seat, an AI seat and Neutral in `MoveUnloads`.
  - An AI's unit with a march and a move to its own hex still marches.
  - `UnloadForMoves` takes off only the seat's own units, ignores a destination off the map, drops a move to the own hex after unloading, and changes nothing for a human seat.
- `MoveRulesTests`: the same move of a unit aboard is refused for a human seat and legal for an AI seat.
- `TurnMovesTests.CargoFollowsItsShipAndAPassengerWithAMoveGoesAshore`: it expects one rule for every seat. Split it into a case for each kind of seat, with comments that fit. Port what `sealift.test.ts` has that `CargoTests` doesn't cover.
- `BoardingTurnTests`: a human's unit with a march and a boarding order sails with its ship. An AI's unit with a boarding and a move leaves with its move.
- `OrderRulesTests`: a boarding and a move for one unit, for both kinds of seat. With a bad boarding, a human's set in `KeepLegal` keeps the move.
- `HostSessionOrderTests.AnAiPlanLosesOnlyItsBadRows`: its good move is one to the unit's own hex, which an AI seat no longer keeps. Give the armor a legal move to another hex instead, and keep every other check. Find the hex with `OneTurnMoves.Destinations`. Add a check that a move to the own hex is left out.
- New `AgentWars.Host.Tests/Sessions/HostSessionCargoTests.cs`, with a commander that returns a fixed plan as `MixedPlanCommander` does, and at least two human seats in the match:
  - An AI seat's passenger goes ashore in one order.
  - An AI seat's passenger on open water with an illegal move is off its ship and still on the water hex after the plan is accepted.
  - A human seat's Ready with a move for a passenger is refused. After a slot edit that unloads the unit, the same Ready is accepted.

  The session builds its own opening state. If it has no way to start with a loaded ship, use the `HostedMatch` constructor that takes a state, as the existing tests do, and test that class directly where a session can't be set up.

### Documents

Write these in this phase, because the user asked for the exception to be on record.

- `doc/multiplayer-v1.md`, in **Plans and Ready**: a paragraph that starts "**Going ashore differs by kind of seat.**"
  - It says what the table above says, that the user decided it on December 13, 2026, that the code is `AshoreRules.MoveUnloads`, and that it holds for every human seat in a match with several.
  - It also says what follows for a move to the unit's own hex. A human's is a hold, which replaces the move of its standing order for that turn. An AI's is dropped, so its standing order still runs.
- `doc/architecture-v1.md`: where it states that every seat is a peer, one sentence that points to that paragraph.
- `doc/devleopment-plan-godot-v2.md`: under **To Settle in G3.5**, delete **An AI move to the unit's own hex**. `UnloadForMoves` settles it. Keep the other points of that section.
- `doc/combat-rules-v4.md`:
  - Under **What a Player May Notice**, delete **A move for a unit aboard**. The port now does what the reference does.
  - Under **Seats**, name the exception next to "apply to every seat the same way", and in the table of one-human assumptions add a row for §9.2.
  - In the **Ported So Far** row for head-on contact, remove the sentence that a passenger can't be ordered to another hex.
  - In **Reference Bugs Kept Until the End of the Port**, add the next number: **An AI unit leaves its carrier before its move is checked.** The reference takes the unit off when it reads the order. If the move is then refused, the unit stands where the carrier is, also in open water, where no ship can pick it up without a port. It should check the move first and leave the unit aboard when it's refused. In the port, `HostedMatch.ApplyAiPlan` calls `AshoreRules.UnloadForMoves` before `OrderRules.KeepLegal`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AshoreRulesTests|FullyQualifiedName~MoveRulesTests|FullyQualifiedName~TurnMovesTests|FullyQualifiedName~BoardingTurnTests|FullyQualifiedName~OrderRulesTests|FullyQualifiedName~StandingOrderAssignmentTests|FullyQualifiedName~CrowdedTurnTests|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~ExportedTurnTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionOrderTests|FullyQualifiedName~HostSessionCargoTests"
```

---

## Phase 6: Neutral Transports

Units become Neutral when their side is knocked out or a loaded mercenary ship deserts. Before each turn, Neutral's loaded ships and air units are prepared.

Read first: `src/main/gameActions/neutralTurn.ts` (`prepareNeutralTransportsForTurn`) and `neutralLanding.ts` with their tests.

### Steps

1. Create `AgentWars.Core/Turns/NeutralTransports.cs`:

```csharp
internal static class NeutralTransports
{
    private readonly record struct Landing(HexCell Cell, bool IsOccupied);

    public static MatchState Prepare(GameMap map, MatchState state)
    {
        GameLog.Debug("Preparing the transports of Neutral for turn {0}", state.TurnNumber);
        ImmutableArray<MatchUnit> ships = Loaded(state, UnitType.Naval);
        MatchState current = state;
        if (ships.Length > 0)
        {
            HashSet<HexCell> occupied = [.. state.Units.Where(unit => unit.Owner.Seat is not null).Select(unit => unit.Cell)];
            Landing[] landings = [.. map.Hexes.Keys.Order().Where(cell => TransportHexes.CanUnload(map, state, Owner.Neutral, cell)).Select(cell => new Landing(cell, occupied.Contains(cell)))];
            foreach (MatchUnit ship in ships)
            {
                current = TransportHexes.CanUnload(map, current, Owner.Neutral, ship.Cell) ? Unload(current, ship) : Sail(map, current, ship, landings);
            }
        }

        return Loaded(current, UnitType.Air).Aggregate(current, Unload);
    }

    private static ImmutableArray<MatchUnit> Loaded(MatchState state, UnitType type)
    {
        HashSet<UnitId> carriers = [.. state.Units.Select(unit => unit.Carrier).OfType<UnitId>()];
        return [.. state.Units.Where(unit => unit.Owner == Owner.Neutral && unit.Type == type && carriers.Contains(unit.Id))];
    }

    private static MatchState Unload(MatchState state, MatchUnit carrier)
    {
        UnitId[] holding = [carrier.Id, .. Cargo.Passengers(state, carrier.Id).Select(unit => unit.Id)];
        return state with
        {
            Units = [.. state.Units.Select(unit => unit.Carrier == carrier.Id ? unit with { Carrier = null } : unit)],
            StandingOrders = state.StandingOrders.SetItems(holding.Select(unit => KeyValuePair.Create(unit, NewUnitOrders.Defend(unit, Owner.Neutral, carrier.Cell, state.TurnNumber)))),
        };
    }

    private static MatchState Sail(GameMap map, MatchState state, MatchUnit ship, Landing[] landings)
    {
        var routes = new OrderRoutes(map, state, Owner.Neutral);
        if ((Nearest(routes, ship, landings, false) ?? Nearest(routes, ship, landings, true)) is not { } landing)
        {
            return Delete(state, ship);
        }

        StateChange march = StandingOrderAssignment.Assign(map, state, Owner.Neutral, new StandingOrderRequest(ship.Id, StandingOrderType.March) { Target = landing.Cell, AvoidsEnemies = !landing.IsOccupied, EngagesEnRoute = true });
        return march.State ?? state;
    }

    private static Landing? Nearest(OrderRoutes routes, MatchUnit ship, Landing[] landings, bool isOccupied)
    {
        Landing? best = null;
        int bestTurns = int.MaxValue;
        int moves = Math.Max(1, OneTurnMoves.RangeOf(UnitType.Naval));
        foreach ((Landing landing, int distance) in landings
            .Where(candidate => candidate.IsOccupied == isOccupied)
            .Select(candidate => (candidate, HexLines.Distance(ship.Cell, candidate.Cell)))
            .Where(row => row.Item2 is not null)
            .Select(row => (row.candidate, row.Item2 ?? 0))
            .OrderBy(row => row.Item2))
        {
            if (best is not null && (distance + moves - 1) / moves > bestTurns)
            {
                break;
            }

            if (routes.Plan(ship, landing.Cell, !isOccupied).Route is { Turns: > 0 } route && route.Turns < bestTurns)
            {
                best = landing;
                bestTurns = route.Turns;
            }
        }

        return best;
    }

    private static MatchState Delete(MatchState state, MatchUnit ship)
    {
        (MatchState rest, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = Cargo.RemovePassengers(state, [ship.Id]);
        return rest with
        {
            Units = [.. rest.Units.Where(unit => unit.Id != ship.Id)],
            StandingOrders = rest.StandingOrders.RemoveRange(cargo.Select(row => row.Passenger.Id).Append(ship.Id)),
        };
    }
}
```

   - **A landing is empty when no seat has a unit there.** Neutral's own units don't count. Both the occupied hexes and the landings are read once, before the first ship.
   - **Any empty landing with a route wins over every occupied one**, even a closer one.
   - **Use `HexLines.Distance`.** See the trap under Facts Checked While Planning. Say why in a comment.
   - Stop looking when even a straight line takes more turns than the best route. On equal turns, the first in order of distance and then of cell stays. `OrderBy` is stable, so this follows.
   - A ship with no landing is deleted with its cargo and their standing orders. It isn't a loss in any report, as in the reference.
   - An air unit unloads where it stands.

2. `StrategicTurn.Resolve`: prepare the transports before `OrderMerge.Merge`, so that the new march moves the ship on this same turn. Don't put it in `ResolveMerged`. `RecordedTurnTests` enters there with orders that the reference had already merged.

```csharp
MatchState prepared = NeutralTransports.Prepare(map, state);
(MatchState followed, List<(Owner Owner, OrderSet Orders)> merged) = OrderMerge.Merge(map, prepared, orders);
```

### Tests

`AgentWars.Core.Tests/Turns/NeutralTransportsTests.cs`:

- All 15 cases of `ExportedSealift.Neutral()`: units, cargo and standing orders.
- Port the two transport cases of `neutralTurn.test.ts`, the Neutral case of `airlift.test.ts`, and the four cases of `neutralLanding.test.ts`. The last four give the distances and turns by hand. To port them, let the choice of a landing be an internal method that takes both as functions, as the reference does.
- A ship with no route: the ship, its cargo and their orders are gone, and no report of any seat names them.
- With two human seats and one AI seat, a hex held by any of them counts as occupied.

### Documents

`doc/combat-rules-v4.md`:

- §5 and §14.1, with the C# symbols, and a row in **Ported So Far**.
- In **Reference Bugs Kept Until the End of the Port**, the next number: **A Neutral ship ignores landings that H3 can't measure.** The distance between some hexes near a pentagon fails in H3, and the reference then skips that landing. A ship can be deleted with its cargo although it could sail to one, which happens in 2 of the 15 exported cases. It should measure with the same fallback as its other rules. In the port, `NeutralTransports` uses `HexLines.Distance` where `HexRange.Distance` would be right.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~NeutralTransportsTests|FullyQualifiedName~StrategicTurnTests|FullyQualifiedName~ExportedTurnTests|FullyQualifiedName~RecordedTurnTests|FullyQualifiedName~TurnLifecycleTests"
```

---

## Phase 7: Whole Turns, Hosted Matches and Documents

### Steps

1. Move `WithUnitCounters`, `Tables`, `Flag` and `Text` from `ExportedTurnTests` into a new internal static class `AgentWars.Core.Tests/Support/ExportedTurnTables.cs`, without changing what they compare.
2. Create `AgentWars.Core.Tests/Turns/ExportedSealiftTurnTests.cs`. For each of the 30 turns:
   1. Build the state with `CombatStates.Start` and `CombatStates.With`.
   2. The first owner of `orders` is the human. `OrderRules.FindProblem` finds nothing in its set.
   3. For each AI seat in order, do what `HostedMatch.ApplyAiPlan` does: `UnloadForMoves`, then `KeepLegal`.
   4. Compare the kept moves with `keptMoves` in text order, and the cargo with `cargoAfterReplies`.
   5. Play the turn through `StrategicTurn.Resolve` and compare every table with `after`.
   6. Compare Neutral's standing orders with the rows of `after.standing` whose unit was Neutral in `before`. Both sides keep the order of a unit that died on the turn, so don't filter by living units.
3. `CrowdedTurnTests`: before `KeepLegal`, pass each seat's orders through `UnloadForMoves` as the host does, so that AI passengers land in crowded turns too. Use the state that comes back for everything after it: `KeepLegal`, `FindProblem`, both runs of the turn, and the check of the reports. Put a loaded Neutral ship and a loaded Neutral air unit in the scene. Keep the existing checks that every passenger is with a living carrier of its own side on the same hex. Add that every carrier's cargo passes `CargoSlots.Fits`.
4. Extend `HostSessionCargoTests.cs`. Run these in process and over a socket, as the topology tests in that folder do, with at least two human seats and one AI seat:
   - A human loads a unit with a slot edit and gets a view with its `Carrier`. The other human gets no new view.
   - A human boards by order with Ready, the turn resolves, and the next view shows the unit with its carrier.
   - Another seat that sees the hex never gets a carrier in its view.
   - A slot edit while Ready is refused, like any edit.

   Wait for messages as the other session tests do. Don't add short time limits.
5. Match storage needs nothing new. `UnitTransportTable` already stores carriers, and boarding orders aren't stored because the host keeps no pending plan. `StoredStateRoundTripTests` must still pass.

### Documents

Check the whole set against the code, and correct every line that is now wrong. Search for `G3.4`, `embark`, `aboard`, `cargo` and `No order boards`.

| File | Change |
|---|---|
| `doc/combat-rules-v4.md` | Remove **Cargo orders and Neutral transports** from What Is Not Ported Yet. §9 says that the port has one path for every seat except for going ashore by a move. §9.1 to §9.4 name the C# symbols |
| `doc/devleopment-plan-godot-v2.md` | Add **Outcome of G3.4** in the layout of Outcome of G3.3. Delete **Left for G3.4** and the links to it. Update the status in the step table and the next work |
| `doc/architecture-v1.md` | The new comparison under Limits of the Whole-Turn Comparison, with what it doesn't prove: one human seat, fog and bonuses off, single turns |
| `doc/multiplayer-v1.md` | The status line |
| `AGENTS.md` | The Project: cargo orders are ported |
| `README.md`, `doc/README.md` | Only lines that name what is built |

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedSealiftTurnTests|FullyQualifiedName~ExportedTurnTests|FullyQualifiedName~CrowdedTurnTests|FullyQualifiedName~StoredStateRoundTripTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionCargoTests|FullyQualifiedName~HostSessionOrderTests|FullyQualifiedName~HostSessionEditTests"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 8: Moves and Dice in the Turn Report

**Dropped by the user on December 13, 2026. Do not build it.** The playable map branch has already built turn playback, with its own message to each seat. Nothing of this phase is on this branch, the match file format stays at version 2, and every mention of moves and dice in the report elsewhere in this plan, including Done When and the risks, no longer applies.

The client will show each turn as it happened. It knows only what the host sends, so the host decides here what a seat may see. Drawing it belongs to the client.

Read first: `doc/multiplayer-v1.md`, **What a combat report holds**, and in the reference `doc/ux/resolution-playback.md` and `pickPlaybackDiceRolls` in `src/shared/combatDiceChips.ts`.

### The Rules

A seat *sees* a hex when it's visible to the seat before or after the turn. With fog off it sees every hex. `CombatReports` already uses this rule. It now also decides these:

- **The seat's own moves:** the whole path, whatever the fog hides.
- **Another owner's move, Neutral included:** only the hexes of its path that the seat sees.
  - A path that goes out of sight and comes back is reported as separate pieces. Each piece is one unbroken run of path entries that the seat sees.
  - One hex alone is a piece too. The unit appeared there, left from there or passed through.
  - A piece says whether it starts where the unit's move started and whether it ends where the move ended. It never names a hidden hex, a direction or the number of hidden hexes.
  - A path with no seen hex isn't reported.
- **A carried unit** is reported like any other unit that changed its hex. Nothing says who carries it.
- **A die:** when the seat sees the hex that the die is shown at **and** the hex that it was rolled against. For every die but one these are the same hex. A ranged attack is shown at the shooter and rolled against its target. So a seat that fires at a hidden hex isn't told that dice were rolled, because the engine rolls only when something stands there. This is stricter than the reference, which shows every die at a hex in sight.
- **The order** is by stage: strikes and drops, then ranged fire, then melee.

### Steps

1. `AgentWars.Core/Combat/MoveRecord.cs`: `internal sealed record MoveRecord(UnitId Unit, Owner Owner, ImmutableArray<HexCell> Path);`. Add `List<MoveRecord> Moves` to `CombatLedger`.
2. `TurnMovement.Resolve`: keep the units as they were at its start. At its end, add one record for each unit that is still there and stands on another hex, in creation order. Put this in a new internal static class `MoveRecords` in `AgentWars.Core/Combat`, so `TurnMovement` stays short. The path is:
   - for an air unit that ferried, `FerryMove.Path`, which holds both ends. The infantry aboard it gets the same path.
   - for every other unit, `HexRange.Path(from, to)`, or both ends when there's none, without cells that aren't on the map. `Traversal.Collect` does the same.

   A unit that is lost in melee afterward keeps its record. Infantry that an air drop lands isn't in it, because drops come before movement and are in `AirDrops`.
3. `DieRoll` gets `required HexCell Against`, and `RollSource` an optional `HexCell? Against = null`, which means the same hex as `Cell`. Only the two attack rolls in `RangedFire` (at units, and at an empty fortified hex) pass the target. Return fire is shown at the defender, which stands on the attacked hex, so it needs nothing.
4. In `AgentWars.Core/Turns`:
   - `MoveReport(UnitId Unit, Owner Owner, ImmutableArray<HexCell> Path, bool StartsInSight, bool EndsInSight)`. Both flags are true for a seat's own move.
   - `DiceReport`, with `required` properties `Kind`, `Owner` (nullable), `Unit` (nullable), `Defense` (nullable), `Threshold`, `Cell` and `ImmutableArray<double> Faces`. One row holds all dice of one stage that agree in everything but the face, in the order of their first die. This keeps the message small, and it's what the screen shows.
   - `CombatReport` gets `ImmutableArray<MoveReport> Moves` and `ImmutableArray<DiceReport> Dice`, both empty by default.
   - An internal static class `PlaybackReports` with `Moves(...)` and `Dice(...)`, which take the ledger's rows and the `Sees` function, and for moves the owner. `CombatReports.For` calls both.
5. Match storage keeps the last report as JSON. Add texts for `DieRollKind` to `StoredCombatText`: `air_strike`, `anti_air`, `ranged`, `return_fire`, `melee`, `counter_fire`, `melee_defense`. Register it in `StoredEnumConverter`. The content of a stored value changes, so raise `MatchFileSettings.FormatVersion` from 2 to 3, as its comment and `doc/architecture-v1.md` require. A file of version 2 is then refused, like any other version, and needs no migration, because the host can't load a match yet.

### Tests

- `AgentWars.Core.Tests/Turns/PlaybackReportsTests.cs`, with a hand-made path and set of seen hexes for each case:
  - A seat's own move under fog is whole.
  - An enemy's move that enters sight, leaves it, crosses it, goes out and comes back (two pieces), shows one hex, or is never seen. Check both flags in each.
  - A die at a seen hex against a hidden one is left out, and so is the reverse.
  - Dice are grouped, and stay in stage order.
- `TurnMovesTests`: records for a march, a ship with cargo, a passenger that goes ashore, a ferry with infantry aboard, and a unit that doesn't move.
- `CombatReportsTests`: a seat that fires at a hidden hex gets the same report of dice and moves whether or not a unit stands there. Use infantry as the hidden unit, because it can't return fire and destroy the shooter, which would change the moves. Two human seats get different reports of the same turn.
- **Leak test.** In `CrowdedTurnTests.AssertReportsHideTheUnseen`, for every seat: every hex of another owner's move, and the hex of every die, is visible before or after the turn.
- `ReplayedTurnTests` must pass unchanged. The new field isn't part of its dice text.
- `StoredStates` gets a report with moves and dice, so that `StoredStateCoverageTests` and `StoredStateRoundTripTests` cover them, and `StoredTextTests` covers the new texts.
- `MatchFileTests` expects the format version 2 in two places. Change both to 3.
- `AgentWars.Host.Tests/Sessions/HostSessionHiddenStateTests.cs`: the encoded view of one human seat holds no hex of a move that only another human seat saw.
- `AgentWars.Host.Tests/Protocol/MessageSizeTests.cs`: leave both existing tests as they are. Add one with `FullReport` plus these rows:
  - a three-hex move for every unit except missiles. The viewer's air units and two infantry for each of them get a path of `RouteTurns` hexes instead, as a long ferry gives them
  - 300 rows of dice with three faces each

  It must stay under 7/8 of `SocketLimits.MaxLineBytes` (917,504 bytes). The full report without them takes 646,753 bytes, and these rows should add about 200,000 by estimate. If it doesn't fit, stop and report it. Don't raise the limit or leave rows out.

### Documents

- `doc/multiplayer-v1.md`, **What a combat report holds**: the rules above, in the style of its list.
- `doc/architecture-v1.md`: in the protocol table, the playback is part of the seat's view (`TurnReport.Combat`, `Moves` and `Dice`), and isn't a message of its own. Under the match file, the `user_version` is 3.
- `doc/combat-rules-v4.md`: under **What a Player May Notice**, the stricter rule for dice. A row in **Ported So Far**.
- `doc/devleopment-plan-godot-v2.md`, Outcome of G3.4: the playback data is there for the client, and what it leaves out (the legs of other seats' strikes and drops, and sight cues).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~PlaybackReportsTests|FullyQualifiedName~TurnMovesTests|FullyQualifiedName~CombatReportsTests|FullyQualifiedName~CrowdedTurnTests|FullyQualifiedName~ReplayedTurnTests|FullyQualifiedName~StoredStateCoverageTests|FullyQualifiedName~StoredStateRoundTripTests|FullyQualifiedName~StoredTextTests|FullyQualifiedName~MatchFileTests"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionHiddenStateTests|FullyQualifiedName~MessageSizeTests|FullyQualifiedName~MessageCodecTests"
dotnet test AgentWars.Guardrails.Tests
```

---

## Risks

| Risk | What to do |
|---|---|
| A slot or boarding difference in the exported files | Compare your code with the listings here first, above all the order of the checks |
| The host tells one seat about another's cargo | `SeenUnit` has no carrier. Never add one. The host tests look for it |
| A new list in the order set changes an older test | Old sets have no boardings, so no draw or result may change. If one does, the boarding step runs on the wrong state |
| The client session raises the match file's format version too, or already sends an AI hold | Check for both when the branches are merged. The version must be higher than on either branch |
| The client session changes the same documents | Keep the edits short. Conflicts are settled when the branches are merged, not here |
| Many route searches for a Neutral ship with no landing | The slowest exported case took about 0.1 seconds while planning. If a test gets slow, measure before you change the search, because its order decides the result |

## Done When

- A human and an AI seat can load, sail and unload in a hosted match, each by its own rule for going ashore, and `doc/multiplayer-v1.md` says so.
- All 30 exported turns, 540 slot edits, 15 Neutral preparations and 1,419 hexes agree with the reference, with no exception in a test.
- The older recorded and exported turns still agree, with no changed value.
- Each seat's report holds its moves and dice, and the leak tests pass.
- Both newly found reference bugs are on the list of kept bugs.
- No document says that cargo orders or Neutral transports are missing.
