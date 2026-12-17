// Exports tactical battles from the reference. Run it in a compiled copy of the reference at its tag.
// Usage: node export-battles.cjs <output folder>
// ONLY=starts,beats,exits,offers,moves limits the run to some files, and SCALE=0.1 shrinks every file for a trial run. Neither is used for the committed files.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const from = (file) => require(path.join(process.cwd(), 'dist', file));

// Regional packs are extracted into a stand-in for Electron's user data folder.
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-battle-user-'));
from('main/gameMap/regionPackExtract').setRegionPackUserDataRootForTests(userData);

const { gameDbOps } = from('main/gameDb/dbConnection');
const { withTempGameDb } = from('main/testSupport/withTempGameDb');
const gameDb = from('main/gameDb');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { ready, resolveMeleeIntercept } = from('main/gameActions/gameActionsCore');
const { executeStandingOrderActionForPlayer } = from('main/tools/standingOrdersCore');
const { buildLatLngCoordinateMap } = from('main/mapData');
const { holdFireUnitIdsForPlayer } = from('main/tools/standingOrders');
const { displayWeatherForHex } = from('main/weather/weatherPackLoad');
const { computeTacticalBattleSnapshot } = from('main/tacticalBattle/computeTacticalBattleSnapshot');
const session = from('main/tacticalBattle/tacticalBattleSession');
const { setActiveTacticalBattleSnapshotRef } = from('main/tacticalBattle/activeTacticalBattleRef');
const { applyTacticalSealiftSlotChangeInSession } = from('main/tacticalBattle/tacticalSealiftSlotUpdate');
const { commitHumanTacticalDraftOrders, sanitizeOpponentTacticalDraftForReadyCommit } = from('main/gameActions/humanTacticalDraftCommit');
const { withTacticalTempoAttacks } = from('main/tacticalBattle/tacticalRangedTargetResolve');
const { tacticalComputeMovementOrderOutcomeForPlayer } = from('main/tacticalBattle/tacticalSnapshotGuards');
const { tacticalMarchFirstStopAlongPath } = from('main/tacticalBattle/tacticalRulesAdapter');
const { tacticalAirDropRefusal } = from('main/tacticalBattle/tacticalAirDrop');
const { validateTacticalHumanEmbarkOrder, validateTacticalOpponentEmbarkOrder } = from('main/tacticalBattle/tacticalOpponentOrderValidation');
const { validateGroupRangedTarget, validateGroupAirStrikeTarget, validateGroupFerryTarget } = from('main/gameActions/strategicOrderValidation');
const { tacticalDrafts } = from('main/openRouter/tacticalDraftStore');
const { tacticalDraftKey } = from('main/openRouter/commanderPoolSupport');
const { readHoldAutomaticFireAgainstSeatIds, writeHoldAutomaticFireAgainstSeatIds } = from('main/gameDb/holdAutomaticFireAgainstMemory');
const { rememberStrategicHexBeforeMove, listStrategicPreviousHexes, clearStrategicPreviousHexMemory } = from('main/strategicUnitPreviousHex');
const { getSubscriptions, replaceSubscriptions } = from('main/callbackSubscriptions');
const { selectGameConfigValue } = from('main/gameDb/gameConfigRows');
const gameConfigKv = from('main/gameDb/gameConfigKv');
const { effectiveTacticalMovementPointBudgetForMarchLeg } = from('shared/tacticalTerrainCombatModifiers');
const { tacticalMovementUnitTypeForPathfinding } = from('shared/tacticalTerrainMovement');
const { tacticalMarchSetForMover } = from('shared/tacticalFortificationMovement');
const { planTacticalMarch } = from('shared/tacticalMovementPlanner');
const { buildTacticalTerrainKindResolverFromSnapshot } = from('shared/tacticalTerrainMovement');
const { terrainBonusMarchCategoryForMover } = from('shared/terrainBonusMarch');
const { tacticalTerrainBattleView } = from('main/gameActions/tacticalBeatPlayback');
const { createSeededRng } = from('main/seededRng');
const { gridDisk, gridDistance } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

// Operations belong to the AI milestone. The compiled caller reads this function through the module's exports.
const operationTurnFlow = from('main/operations/operationTurnFlow');
if (typeof operationTurnFlow.advanceOperationsAfterTurn !== 'function') throw new Error('The reference has no advanceOperationsAfterTurn to switch off');
operationTurnFlow.advanceOperationsAfterTurn = () => {};

/** The grid distance, which h3-js refuses for far cells and around pentagons. Such a pair counts as very far. */
const cellDistance = (left, right) => {
  try {
    return gridDistance(left, right);
  } catch {
    return 9999;
  }
};

const HUMAN = 'human';
const output = process.argv[2];
const only = process.env.ONLY ? new Set(process.env.ONLY.split(',')) : null;
const scale = Number(process.env.SCALE ?? '1');
const wanted = (name) => only === null || only.has(name);
const count = (full) => Math.max(1, Math.round(full * scale));
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);
const same = (left, right) => JSON.stringify(left) === JSON.stringify(right);
const sortedPairs = (record) => Object.entries(record ?? {}).sort(([left], [right]) => byText(left, right));
const trueCells = (record) => Object.entries(record ?? {}).filter(([, flag]) => flag).map(([cell]) => cell).sort(byText);

const MAPS = [
  { mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa'] },
  { mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany'] },
  { mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'] },
];
const LEVELS = [['off', 'off', 'off', 'off'], ['low', 'low', 'low', 'low'], ['high', 'high', 'high', 'high'], ['low', 'high', 'high', 'low'], ['high', 'low', 'low', 'high']];
const WEATHERS = ['off', 'low', 'high'];

/** A random number generator of the script's own. It never reads the clock or Math.random. */
function mulberry32(seed) {
  let state = seed >>> 0;
  return () => {
    state = (state + 0x6d2b79f5) >>> 0;
    let t = state;
    t = Math.imul(t ^ (t >>> 15), t | 1) >>> 0;
    t = (t ^ (t + Math.imul(t ^ (t >>> 7), t | 61))) >>> 0;
    return ((t ^ (t >>> 14)) >>> 0) / 0x100000000;
  };
}
const picker = (random) => (items) => items[Math.floor(random() * items.length)];

/** Everything that the reference keeps in a game_config row and the exporter reads. */
const config = (key) => selectGameConfigValue({ getOne: gameDbOps.getOne }, key) ?? null;

/** Reads everything that a battle and its end can change, in the layout of the combat export and more. */
function readState(hexes = []) {
  const turn = all('SELECT turn_number FROM turn_state')[0].turn_number;
  const month = Number(config('start_month') ?? 1);
  const weatherOn = config('weather_bonus_enabled') === '1';
  const seats = all('SELECT seat_id, kind, out_turn FROM seats ORDER BY seat_order');
  return {
    turn,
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
    out: seats.filter((seat) => seat.out_turn !== null).map((seat) => seat.seat_id),
    standing: readStanding(),
    previousHexes: listStrategicPreviousHexes().map(([unit, hex]) => [unit, hex]),
    weather: weatherOn ? hexes.map((hex) => [hex, displayWeatherForHex(hex, turn, month)]) : [],
    seats: seats.map((seat) => [seat.seat_id, seat.kind, seat.out_turn === null ? 1 : 0]),
    spared: seats.map((seat) => [seat.seat_id, [...readHoldAutomaticFireAgainstSeatIds(seat.seat_id)].sort(byText)]),
    callbacks: seats.filter((seat) => seat.kind === 'ai').map((seat) => [seat.seat_id,
      getSubscriptions(seat.seat_id).map((row) => [row.event, row.params, row.subscribedTurn ?? null])]),
  };
}

/** Reads the standing orders with the fields that a battle rule can use. */
function readStanding() {
  const cells = all('SELECT h3_index FROM hexes ORDER BY h3_index').map((row) => row.h3_index);
  const { resolveToH3 } = buildLatLngCoordinateMap(cells);
  return all('SELECT unit_id, order_type, params FROM standing_orders ORDER BY unit_id').map((row) => {
    const params = JSON.parse(row.params);
    const target = params.destination ?? params.defendHex;
    return [row.unit_id, row.order_type, target ? resolveToH3(target[0], target[1]) : null, params.avoidEnemies === true ? 1 : 0, params.engageEnRoute === true ? 1 : 0];
  });
}

/** Writes a battle state in the fields and order of Appendix A. */
function snapshotFacts(battle) {
  if (!battle) return null;
  const roads = (record) => sortedPairs(record).map(([cell, sides]) => [cell, sides.map((side) => (side ? '1' : '0')).join('')]);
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
    weatherBonusLevel: battle.weatherBonusLevel ?? null,
    terrainBonusEnabled: battle.terrainBonusEnabled === true,
    techBonusLevel: battle.techBonusLevel ?? null,
    strategicHexTerrain: battle.strategicHexTerrain,
    strategicHexTerrainKind: battle.strategicHexTerrainKind,
    tacticalTerrainKindByH3: sortedPairs(battle.tacticalTerrainKindByH3),
    tacticalIsSeaportByH3: trueCells(battle.tacticalIsSeaportByH3),
    tacticalIsAirportByH3: trueCells(battle.tacticalIsAirportByH3),
    tacticalIsUrbanByH3: trueCells(battle.tacticalIsUrbanByH3),
    tacticalIsRubbleByH3: trueCells(battle.tacticalIsRubbleByH3),
    tacticalCountryNameByH3: sortedPairs(battle.tacticalCountryNameByH3),
    tacticalRoadSidesByH3: roads(battle.tacticalRoadSidesByH3),
    tacticalRailSidesByH3: roads(battle.tacticalRailSidesByH3),
    initialPlacedSubUnitCountByParentId: sortedPairs(battle.initialPlacedSubUnitCountByParentId),
    subUnits: battle.subUnits.map((sub) => [sub.id, sub.parentUnitId, sub.player, sub.unitType, sub.h3Index, sub.embarkedOnSubUnitId ?? null, sub.isMercenary === true ? 1 : 0,
      sub.origin ? [sub.origin.birthH3Index ?? null, sub.origin.birthTacticalH3Index ?? null] : null]),
  };
}

/** Turns a capture into streams with their draws. */
function streamsOf(log) {
  return log.streams.map((stream, index) => ({
    purpose: stream.purpose, seed: stream.seed, skippedDraws: stream.skippedDraws,
    draws: log.draws.filter(([at]) => at === index).map(([, value]) => value),
  }));
}

/** Starts one match in a temporary database and returns what `read` returns. */
function play(spec, seed, read) {
  const key = spec.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: null, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const seats = spec.homes.slice(0, spec.kinds.length).map((home, index) => (spec.kinds[index] === 'ai'
    ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home }));
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = spec.levels;
  let result;
  withTempGameDb('aw-battle-', () => {
    const state = gameDb.getGameState();
    const got = [state.originBonusEnabled ? state.originBonusLevel : 'off', state.terrainBonusEnabled ? state.terrainBonusLevel : 'off',
      state.weatherBonusEnabled ? state.weatherBonusLevel : 'off', state.techBonusEnabled ? state.techBonusLevel : 'off', state.startMonth];
    if (!same(got, [...spec.levels, spec.startMonth])) throw new Error(`The reference stored other bonuses: ${JSON.stringify(got)}`);
    clearStrategicPreviousHexMemory();
    session.endTacticalBattleSession();
    // The stored limit may only be 20 or more. A trial of a short limit reads it through the module's exports instead.
    const realLimit = gameConfigKv.readAiOnlyBeatLimit;
    if (spec.beatLimit !== undefined) gameConfigKv.readAiOnlyBeatLimit = () => spec.beatLimit;
    try {
      result = read(all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id));
    } finally {
      gameConfigKv.readAiOnlyBeatLimit = realLimit;
    }
  }, { reset: { gameMapId: spec.mapId, seats, gameSeed: seed, gameSize: 'small', fogOfWarEnabled: spec.fog === true,
    originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, startMonth: spec.startMonth, aiOnlyBattles: spec.aiOnly ?? 'none' } });
  return result;
}

/** The description of a match as it is written in a case's arguments. */
const matchOf = (spec) => ({ mapId: spec.mapId, homes: spec.homes.slice(0, spec.kinds.length), kinds: spec.kinds, levels: spec.levels,
  startMonth: spec.startMonth, fog: spec.fog === true, aiOnly: spec.aiOnly ?? 'none', beatLimit: spec.beatLimit ?? null });

// ---- Boards ---------------------------------------------------------------------------------------------------------------------------

/** Lists the strategic hexes of each style that a battle can be crowded into. */
function hexPools() {
  const land = new Set(all("SELECT h3_index FROM hexes WHERE terrain <> 'water'").map((row) => row.h3_index));
  const infra = all('SELECT h3_index, airport_count, seaport_count, urban_hex_count FROM res_s_infrastructure ORDER BY h3_index').filter((row) => land.has(row.h3_index));
  return {
    port: infra.filter((row) => row.airport_count > 0 && row.seaport_count > 0 && row.urban_hex_count > 4).map((row) => row.h3_index),
    air: infra.filter((row) => row.airport_count > 0).map((row) => row.h3_index),
    sea: infra.filter((row) => row.seaport_count > 0).map((row) => row.h3_index),
    urban: infra.filter((row) => row.urban_hex_count > 2).map((row) => row.h3_index),
    plain: [...land].sort(byText),
  };
}

/** Puts random parents of each owner on one hex, with cargo, and fortifies some of the defender's urban cells. */
function crowd(random, spec, pools, owners, style, keep = false, types = null) {
  const pick = picker(random);
  const hex = pick(pools[style].length > 0 ? pools[style] : pools.plain);
  if (!keep) {
    gameDbOps.run('DELETE FROM units');
    gameDbOps.run('DELETE FROM unit_transport_assignments');
  }
  const ids = [];
  for (const owner of owners) {
    const parents = 2 + Math.floor(random() * 5);
    for (let at = 0; at < parents; at += 1) {
      const unitType = pick(types ?? ['infantry', 'infantry', 'armor', 'armor', 'naval', 'air', 'air', 'missile']);
      const unitOwner = owner === 'neutral' ? spec.seats[0] : owner;
      const id = createStrategicUnit({ owner: unitOwner, unitType, h3Index: hex, turnNumber: 1, isMercenary: unitType !== 'missile' && random() < 0.1 });
      if (owner === 'neutral') gameDbOps.run("UPDATE units SET player = 'neutral', is_mercenary = 0 WHERE id = ?", [id]);
      ids.push(id);
      if ((unitType === 'air' || unitType === 'naval') && random() < 0.6) {
        for (let aboard = 0; aboard < (unitType === 'air' ? 1 : 2); aboard += 1) {
          const passenger = createStrategicUnit({ owner: unitOwner, unitType: 'infantry', h3Index: hex, turnNumber: 1, isMercenary: false });
          if (owner === 'neutral') gameDbOps.run("UPDATE units SET player = 'neutral', is_mercenary = 0 WHERE id = ?", [passenger]);
          gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, id]);
        }
      }
    }
  }
  gameDbOps.run('DELETE FROM standing_orders');
  const defender = owners[Math.floor(random() * owners.length)];
  gameDb.setHexController(hex, defender === 'neutral' ? 'neutral' : defender);
  if (random() < 0.5) {
    const urban = all('SELECT h3_index FROM res_t_feature_overrides WHERE parent_h3_index = ? AND is_urban = 1 ORDER BY h3_index', [hex]).map((row) => row.h3_index);
    for (const cell of urban) if (random() < 0.15) gameDb.setTacticalCellFortified(cell, true);
  }
  const neighbors = gridDisk(hex, 1).filter((cell) => cell !== hex && pools.plain.includes(cell));
  for (const id of ids) {
    if (neighbors.length > 0 && random() < 0.4) rememberStrategicHexBeforeMove(id, pick(neighbors), hex);
  }
  return { hex, defender };
}

/** Gives some units of an AI seat a hold fire order and lists spared owners. */
function addHoldFire(random, seat) {
  const pick = picker(random);
  const cells = all('SELECT h3_index FROM hexes ORDER BY h3_index').map((row) => row.h3_index);
  const { latLngByH3, resolveToH3 } = buildLatLngCoordinateMap(cells);
  const state = gameDb.getGameState();
  for (const unit of state.units.filter((candidate) => candidate.player === seat && candidate.unitType !== 'missile')) {
    if (random() < 0.3) executeStandingOrderActionForPlayer(seat, 'assign_order', { unitId: unit.id, order: { type: 'hold_fire' } }, state, latLngByH3, resolveToH3);
  }
  return pick;
}

let battleCounter = 0;
/** Starts a battle with the clock held still, so that the reference's id holds a number the script chose. */
function begin(hex) {
  battleCounter += 1;
  const realNow = Date.now;
  Date.now = () => 1700000000000 + battleCounter;
  try {
    const started = session.startTacticalBattleForEnclosingHex(hex);
    return { started, id: `tb-${hex}-${1700000000000 + battleCounter}` };
  } finally {
    Date.now = realNow;
  }
}

const active = () => session.getActiveTacticalBattleSnapshot();
const draftOf = (value) => ({ movementOrders: [], rangedAttacks: [], airStrikes: [], airDropOrders: [], ferryOrders: [], embarkOrders: [], ...value });

// ---- Orders ---------------------------------------------------------------------------------------------------------------------------

/** Makes one party's orders for the next beat. Rows are legal except the few that an AI draft carries on purpose, because the commit drops them. */
function makeDraft(random, battle, player, options) {
  const pick = picker(random);
  const enemies = battle.subUnits.filter((sub) => sub.player !== player);
  const mine = battle.subUnits.filter((sub) => sub.player === player);
  const tacticalSet = new Set(battle.tacticalChildH3Indexes);
  const sub = [...battle.subUnits];
  const byId = new Map(sub.map((unit, index) => [unit.id, index]));
  const draft = draftOf({});
  const nearest = (unit) => enemies.slice().sort((a, b) => cellDistance(unit.h3Index, a.h3Index) - cellDistance(unit.h3Index, b.h3Index) || byText(a.id, b.id))[0];
  const cells = battle.tacticalChildH3Indexes;
  const strikeUnits = new Set();
  const asPlayer = player === HUMAN ? {} : { tacticalAttackerPlayer: player };
  for (const unit of mine) {
    if (unit.embarkedOnSubUnitId !== undefined || random() < (options.idle ?? 0.1)) continue;
    const foe = nearest(unit);
    if (unit.unitType === 'air') {
      const kind = pick(['units', 'units', 'urban', 'airport', 'seaport']);
      const target = random() < 0.6 && foe ? foe.h3Index : pick(cells);
      const aboard = battle.subUnits.some((row) => row.embarkedOnSubUnitId === unit.id);
      const dropTarget = pick(cells);
      if (aboard && random() < (options.dropBias === true ? 0.95 : 0.5) && tacticalAirDropRefusal(battle, unit.id, dropTarget) === null) {
        draft.airDropOrders.push({ unitId: unit.id, targetH3Index: dropTarget });
      } else if (random() < 0.3) {
        const airports = trueCells(battle.tacticalIsAirportByH3).filter((cell) => cell !== unit.h3Index);
        if (airports.length > 0) {
          const to = pick(airports);
          if (validateGroupFerryTarget([unit.id], to, asPlayer).success) draft.ferryOrders.push({ unitId: unit.id, destinationH3Index: to });
        }
      } else if (validateGroupAirStrikeTarget([unit.id], target, kind, asPlayer).success) {
        draft.airStrikes.push({ unitId: unit.id, targetH3Index: target, targetType: kind });
        strikeUnits.add(unit.id);
      }
      continue;
    }
    if (unit.unitType === 'missile') continue;
    const shotAt = random() < 0.7 && foe ? foe.h3Index : pick(cells);
    if (random() < 0.7 && validateGroupRangedTarget([unit.id], shotAt, asPlayer).success) draft.rangedAttacks.push({ unitId: unit.id, targetH3Index: shotAt });
    if (random() < (options.march ?? 0.5)) {
      const to = random() < 0.7 && foe ? foe.h3Index : pick(cells);
      const order = { unitId: unit.id, toH3Index: to };
      const outcome = tacticalComputeMovementOrderOutcomeForPlayer(player, { byId, sub, order, tacticalSet, battle });
      if (outcome.ok) draft.movementOrders.push(order);
    }
  }
  const carriers = mine.filter((unit) => unit.unitType === 'naval' || unit.unitType === 'air');
  for (const unit of mine.filter((row) => row.unitType === 'infantry' && row.embarkedOnSubUnitId === undefined)) {
    const carrier = carriers.find((row) => row.h3Index === unit.h3Index);
    if (!carrier || random() > 0.3) continue;
    const order = { unitId: unit.id, navalUnitId: carrier.id };
    const checked = player === HUMAN ? validateTacticalHumanEmbarkOrder(order, battle.subUnits, battle.enclosingStrategicH3Index)
      : validateTacticalOpponentEmbarkOrder(order, battle.subUnits, battle.enclosingStrategicH3Index);
    if (checked.valid) {
      draft.embarkOrders.push(order);
      draft.movementOrders = draft.movementOrders.filter((row) => row.unitId !== unit.id && row.unitId !== carrier.id);
    }
  }
  if (player !== HUMAN && random() < (options.junk ?? 0.2) && mine.length > 0) {
    // The commit drops rows like these, and the file records which ones it kept.
    draft.rangedAttacks.push({ unitId: pick(mine).id, targetH3Index: pick(cells) });
    draft.movementOrders.push({ unitId: pick(mine).id, toH3Index: pick(cells) });
    draft.airStrikes.push({ unitId: pick(mine).id, targetH3Index: pick(cells), targetType: pick(['units', 'urban']) });
  }
  if (options.exit === true) draft.exitBattle = true;
  return draft;
}

/** Computes what the tempo sweep adds and what the sanitizing keeps for one non-human party, the way the commit does. */
function sweepAndKeep(battle, draft, party, humanPath) {
  const spared = readHoldAutomaticFireAgainstSeatIds(party);
  const swept = withTacticalTempoAttacks(battle, draft, holdFireUnitIdsForPlayer(party), party, spared);
  const sweepRows = (swept?.rangedAttacks ?? []).filter((row) => !(draft?.rangedAttacks ?? []).some((own) => same(own, row)));
  const kept = sanitizeOpponentTacticalDraftForReadyCommit(battle, swept, humanPath ? undefined : party);
  return { sweep: sweepRows, kept: kept ?? null };
}

/** Reads what a stored battle keeps outside the snapshot. */
function storedFacts() {
  return { stash: config('tactical_callback_stash_json_v1'), baseline: config('tactical_transport_baseline_json_v1') };
}

// ---- Starts ---------------------------------------------------------------------------------------------------------------------------

const STYLES = ['port', 'air', 'sea', 'urban', 'plain'];

/** Reads a start: the strategic input and the snapshot with the draws that placed it. */
function readStart(spec, random, pools, owners, style, hexOverride) {
  const crowded = crowd(random, spec, pools, owners, style);
  const hex = hexOverride ?? crowded.hex;
  if (random() < 0.4) for (const seat of spec.seats.filter((candidate) => candidate !== HUMAN)) addHoldFire(random, seat);
  const before = readState([hex]);
  battleCounter += 1;
  const battleId = `tb-${hex}-${1700000000000 + battleCounter}`;
  const { result, log } = captureRandomDraws(() => computeTacticalBattleSnapshot(hex, battleId));
  const placements = streamsOf(log);
  if (placements.some((stream) => stream.purpose !== 'battlePlacement')) throw new Error('A start drew something else than placement');
  return { hex, battleId, before, battle: result.snapshot, result: { failure: result.snapshot ? null : result.failureReason ?? 'no snapshot', snapshot: snapshotFacts(result.snapshot),
    skipped: result.skippedParentDisplayNames.length, draws: placements } };
}

function exportStarts() {
  const cases = [];
  const moves = [];
  const total = count(72);
  const mustFail = ['threeOwners', 'notStrategic', 'oneOwner'];
  for (let index = 0; cases.length < total; index += 1) {
    const map = MAPS[index % MAPS.length];
    const levels = LEVELS[(index >> 1) % LEVELS.length];
    const seat2 = map.homes.length;
    const kinds = ['human', 'ai', 'ai'].slice(0, seat2);
    const spec = { ...map, kinds, levels, startMonth: 1 + ((index * 5) % 12), fog: false };
    const seed = 3000 + index;
    const random = mulberry32(seed);
    const group = play(spec, seed, (seats) => {
      const full = { ...spec, seats };
      const pools = hexPools();
      const made = [];
      for (let at = 0; at < 4 && cases.length + made.length < total; at += 1) {
        const ai = seats.filter((seat) => seat !== HUMAN);
        const shape = (index * 4 + at) % 9;
        const style = STYLES[(index + at) % STYLES.length];
        let owners;
        if (shape < 3) owners = [HUMAN, ai[0]];
        else if (shape < 5) owners = [HUMAN, 'neutral'];
        else owners = [ai[0], ai[1] ?? ai[0]];
        if (new Set(owners).size < 2) owners = [HUMAN, ai[0]];
        const forced = cases.length + made.length >= total - mustFail.length ? mustFail[cases.length + made.length - (total - mustFail.length)] : null;
        if (forced === 'threeOwners') owners = [HUMAN, ai[0], ai[1] ?? 'neutral'];
        if (forced === 'oneOwner') owners = [HUMAN];
        const start = readStart(full, random, pools, owners, style, forced === 'notStrategic' ? null : undefined);
        if (forced === 'notStrategic') {
          const cell = all('SELECT h3_index FROM res_t_feature_overrides ORDER BY h3_index LIMIT 1')[0].h3_index;
          const { result } = captureRandomDraws(() => computeTacticalBattleSnapshot(cell, `tb-${cell}-1`));
          made.push({ args: [matchOf(spec), seed, cell, `tb-${cell}-1`], before: start.before, result: { failure: result.failureReason ?? 'no snapshot', snapshot: null, skipped: 0, draws: [] } });
          continue;
        }
        if (forced !== null && start.result.failure === null) throw new Error(`The case that must fail started: ${forced}`);
        made.push({ args: [matchOf(spec), seed, start.hex, start.battleId], before: start.before, result: start.result });
        if (start.battle) moves.push(...planMoves(random, start.battle, map.mapId, start.battleId, 6));
      }
      return made;
    });
    cases.push(...group);
  }
  return { starts: cases, moves };
}

// ---- Moves ----------------------------------------------------------------------------------------------------------------------------

/** Plans marches of a few sub-units of a start's battle, with the inputs that the commit gives the planner. */
function planMoves(random, battle, mapId, startId, wanted) {
  const pick = picker(random);
  const movers = battle.subUnits.filter((sub) => sub.unitType !== 'air' && sub.unitType !== 'missile' && sub.embarkedOnSubUnitId === undefined);
  const cases = [];
  const terrainBattle = tacticalTerrainBattleView(battle);
  const tacticalSet = new Set(battle.tacticalChildH3Indexes);
  const sub = [...battle.subUnits];
  const byId = new Map(sub.map((unit, index) => [unit.id, index]));
  for (let at = 0; at < wanted && movers.length > 0; at += 1) {
    const mover = pick(movers);
    const near = battle.tacticalChildH3Indexes.filter((cell) => cellDistance(mover.h3Index, cell) <= 6);
    const to = pick(random() < 0.7 ? near : battle.tacticalChildH3Indexes);
    const moveType = tacticalMovementUnitTypeForPathfinding(mover, to);
    const budget = effectiveTacticalMovementPointBudgetForMarchLeg(terrainBattle, mover, battle.subUnits, moveType);
    const set = tacticalMarchSetForMover({ battle, moverPlayer: mover.player, originH3: mover.h3Index });
    const plan = planTacticalMarch({
      fromH3: mover.h3Index, toH3: to, tacticalSet: set, unitTypeForMovement: moveType, movementPointBudget: budget,
      weatherEnabled: battle.weatherBonusEnabled === true, weather: battle.weather, weatherTags: mover.weatherTags,
      terrainBonusCategory: terrainBonusMarchCategoryForMover(battle, mover, moveType), terrain: buildTacticalTerrainKindResolverFromSnapshot(battle),
    });
    const first = budget > 0 ? tacticalMarchFirstStopAlongPath(mover.h3Index, to, budget, set, terrainBattle, moveType, mover)
      : { stopH3: mover.h3Index, consumedFullPath: false };
    const outcome = tacticalComputeMovementOrderOutcomeForPlayer(mover.player, { byId, sub, order: { unitId: mover.id, toH3Index: to }, tacticalSet, battle });
    cases.push({
      args: [mapId, mover.unitType, mover.h3Index, to, { battle: startId, subUnit: mover.id, player: mover.player, weather: battle.weatherBonusEnabled === true,
        terrainBonus: battle.terrainBonusEnabled === true, fortified: Object.keys(battle.tacticalFortificationOwnerByH3 ?? {}).length > 0 }],
      result: {
        moveType, budget, reachable: plan.reachable, reachableThisTurn: plan.reachableThisTurn,
        cost: Number.isFinite(plan.totalCostToDestination) ? plan.totalCostToDestination : null,
        path: plan.pathToDestination, firstStop: plan.firstStopWithinBudget, failure: plan.failureReason ?? null, terrainBonus: plan.usesTerrainBonus === true,
        stop: first.stopH3, consumed: first.consumedFullPath, prefix: first.pathH3Prefix ?? null,
        outcome: outcome.ok ? { ok: true, appliedTo: outcome.appliedToH3Index } : { ok: false, reason: outcome.reason },
      },
    });
  }
  return cases;
}

// ---- Beats ----------------------------------------------------------------------------------------------------------------------------

/** Gives each AI seat a few callback subscriptions and a spared list, so that a battle has something to stash. */
function addCallbacks(random, seats) {
  const pick = picker(random);
  const parents = all('SELECT id FROM units ORDER BY id').map((row) => row.id);
  for (const seat of seats.filter((candidate) => candidate !== HUMAN)) {
    const rows = [{ event: 'turn_start', params: {} }, { event: 'unit_destroyed', params: { side: 'enemy' } }];
    if (parents.length > 0) rows.push({ event: 'unit_engaged', params: { unitId: pick(parents) } }, { event: 'unit_arrived', params: { unitId: pick(parents) } });
    replaceSubscriptions(seat, rows, 1);
    if (random() < 0.3) writeHoldAutomaticFireAgainstSeatIds({ getOne: gameDbOps.getOne, run: gameDbOps.run }, seat, [pick(seats)].filter((other) => other !== seat), 1);
  }
}

/** Crowds a hex, subscribes the AI seats and starts a battle on it. Returns null when the reference could not start one. */
function setUpBattle(random, full, pools, owners, styleAt, types = null) {
  for (let attempt = 0; attempt < STYLES.length; attempt += 1) {
    const style = STYLES[(styleAt + attempt) % STYLES.length];
    const { hex } = crowd(random, full, pools, owners, style, false, types);
    if (random() < 0.4) for (const seat of full.seats.filter((candidate) => candidate !== HUMAN)) addHoldFire(random, seat);
    addCallbacks(random, full.seats);
    const { started, id } = begin(hex);
    if (!started.success) {
      session.endTacticalBattleSession();
      continue;
    }
    if (started.battle.battleId !== id) throw new Error('The battle id is not the expected one');
    return { hex, battle: started.battle };
  }
  return null;
}

const bothSides = (battle) => {
  const players = new Set(battle.subUnits.map((sub) => sub.player));
  return players.size >= 2;
};

/** Reads the stored stash and baseline as data. */
function storedParts() {
  const facts = storedFacts();
  return { stash: facts.stash === null ? null : JSON.parse(facts.stash), baseline: facts.baseline === null ? null : JSON.parse(facts.baseline) };
}

const lossRows = (rows) => (rows ?? []).map((unit) => [unit.id, unit.player, unit.h3Index]);
const diceRows = (rolls) => (rolls ?? []).map((roll) => [roll.kind, roll.player, roll.unitType ?? roll.infrastructureType, roll.threshold, roll.face, roll.anchorH3Index]);
const draftRows = (draft) => (draft === null || draft === undefined ? null : {
  movementOrders: draft.movementOrders, rangedAttacks: draft.rangedAttacks, airStrikes: draft.airStrikes, airDropOrders: draft.airDropOrders ?? [],
  ferryOrders: draft.ferryOrders, embarkOrders: draft.embarkOrders, exitBattle: draft.exitBattle === true,
});

/** Commits one beat of the active battle and reads everything that went in and came out. */
function recordBeat(spec, seed, random, options) {
  const pre = active();
  const hexes = [pre.enclosingStrategicH3Index];
  const edits = options.edits ?? [];
  const before = readState(hexes);
  const parts = storedParts();
  const draws = { before: snapshotFacts(pre) };
  let orders;
  let preview;
  let call;
  const twoAi = pre.leadPartyId != null;
  if (twoAi) {
    const lead = pre.leadPartyId;
    const opposing = pre.opposingPartyId;
    const drafts = { [lead]: options.drafts[0], [opposing]: options.drafts[1] };
    preview = { lead: sweepAndKeep(pre, drafts[lead], lead, false), opposing: sweepAndKeep(pre, drafts[opposing], opposing, false) };
    tacticalDrafts.set(tacticalDraftKey(lead, pre.battleId), drafts[lead]);
    tacticalDrafts.set(tacticalDraftKey(opposing, pre.battleId), drafts[opposing]);
    orders = { lead: draftRows(drafts[lead]), opposing: draftRows(drafts[opposing]) };
    call = () => commitHumanTacticalDraftOrders({ movementOrders: [] });
  } else {
    const party = pre.opposingPartyId;
    const human = options.drafts[0];
    const opponent = options.drafts[1];
    const viaStore = options.viaStore === true && party !== 'neutral' && opponent !== null;
    preview = { opposing: sweepAndKeep(pre, party === 'neutral' ? undefined : opponent ?? undefined, party, true) };
    if (viaStore) tacticalDrafts.set(tacticalDraftKey(party, pre.battleId), opponent);
    orders = { human: draftRows(human), opposing: party === 'neutral' ? null : draftRows(opponent), via: viaStore ? 'store' : 'argument' };
    call = () => commitHumanTacticalDraftOrders({
      movementOrders: human.movementOrders, rangedAttacks: human.rangedAttacks, airStrikes: human.airStrikes, airDropOrders: human.airDropOrders,
      ferryOrders: human.ferryOrders, embarkOrders: human.embarkOrders, ...(viaStore || party === 'neutral' || opponent === null ? {} : { opponentTacticalDraft: opponent }),
    });
  }
  const { result, log } = captureRandomDraws(call);
  for (const key of [...tacticalDrafts.keys()]) if (key.endsWith(`:${pre.battleId}`)) tacticalDrafts.delete(key);
  const after = active();
  const playback = result.tacticalResolutionPlayback ?? {};
  const state = readState(hexes);
  const beforeIds = new Set(before.units.map((row) => row[0]));
  const afterIds = new Set(state.units.map((row) => row[0]));
  const streams = streamsOf(log);
  const entry = {
    args: [matchOf(spec), seed, pre.battleId, pre.tacticalTurnNumber],
    before, battle: draws.before, ...parts, edits, orders,
    result: {
      failure: result.success ? null : result.reason,
      sweep: Object.fromEntries(Object.entries(preview).map(([key, value]) => [key, value.sweep])),
      kept: Object.fromEntries(Object.entries(preview).map(([key, value]) => [key, draftRows(value.kept)])),
      draws: streams,
      dice: [diceRows(playback.airStrikeDiceRolls), diceRows(playback.rangedDiceRolls), diceRows(playback.meleeDiceRolls)],
      strikeLosses: lossRows(playback.airStrikeRemovedUnits), rangedLosses: lossRows(playback.rangedRemovedUnits), meleeLosses: lossRows(playback.meleeRemovedUnits),
      moves: [...(playback.humanMoves ?? []), ...(playback.opponentMoves ?? [])].map((row) => [row.unitId, row.fromH3Index, row.toH3Index, row.pathH3Indexes ?? null]),
      drops: (playback.airDropMoves ?? []).map((row) => [row.unitId, row.targetH3Index, row.returnsToBase ? 1 : 0, row.infantryUnitIds ?? []]),
      fortificationLosses: (playback.fortificationReports ?? []).map((row) => [row.h3Index, row.ownerId, row.lost, row.remaining]),
      destroyedInfrastructure: (playback.infrastructureDestroyedEvents ?? []).map((row) => [row.h3Index, row.targetType, row.changedRubbleCount, row.destroyedAirUnitsCount]),
      destroyedParents: [...beforeIds].filter((id) => !afterIds.has(id)).sort(byText),
      after: { battle: snapshotFacts(after), state },
      activity: after?.lastBeatActivity ?? null, quietStreak: after?.quietBeatStreak ?? null, endReason: after?.aiOnlyEndReason ?? null,
    },
  };
  if (result.success && !after) throw new Error('A beat ended the session');
  // The reference refuses an embark order after the air and ranged phases have already changed its database. The file records which tables changed.
  entry.result.changedWhenRefused = result.success ? [] : Object.keys(before).filter((key) => !same(before[key], state[key]));
  return entry;
}

/** Edits the human's cargo slots in the active battle and records each edit with its outcome. */
function editSlots(random) {
  const pick = picker(random);
  const battle = active();
  const done = [];
  const carriers = battle.subUnits.filter((sub) => sub.player === HUMAN && (sub.unitType === 'naval' || sub.unitType === 'air'));
  for (const carrier of carriers.slice(0, 2)) {
    const here = battle.subUnits.filter((sub) => sub.player === HUMAN && sub.unitType === 'infantry' && sub.h3Index === carrier.h3Index);
    const edit = { h3Index: carrier.h3Index, navalUnitId: carrier.id, slotIndex: Math.floor(random() * 3), landUnitId: here.length > 0 && random() < 0.7 ? pick(here).id : null };
    const outcome = applyTacticalSealiftSlotChangeInSession(edit);
    done.push({ edit, refused: outcome.success ? null : outcome.reason, battle: snapshotFacts(active()) });
  }
  return done;
}

/** Plays a few beats without recording them, so that recorded beats start from a battle that has been fought. */
function warmUp(random, beats, options) {
  for (let at = 0; at < beats; at += 1) {
    const battle = active();
    if (!battle || !bothSides(battle)) return;
    const twoAi = battle.leadPartyId != null;
    const drafts = twoAi
      ? [makeDraft(random, battle, battle.leadPartyId, options), makeDraft(random, battle, battle.opposingPartyId, options)]
      : [makeDraft(random, battle, HUMAN, options), battle.opposingPartyId === 'neutral' ? null : makeDraft(random, battle, battle.opposingPartyId, options)];
    recordBeat({ ...options.spec }, 0, random, { drafts });
    if (active()?.aiOnlyEndReason != null) return;
  }
}

/** Turns the airport under one human air unit to rubble in the battle, so that a ferry order starts from a lost airport. */
function loseOriginAirport() {
  const battle = active();
  const flier = battle.subUnits.find((sub) => sub.player === HUMAN && sub.unitType === 'air' && battle.tacticalIsAirportByH3?.[sub.h3Index]);
  if (!flier) return;
  setActiveTacticalBattleSnapshotRef({ ...battle, tacticalIsRubbleByH3: { ...(battle.tacticalIsRubbleByH3 ?? {}), [flier.h3Index]: true } });
}

function exportBeats() {
  const cases = [];
  const total = count(150);
  for (let index = 0; cases.length < total; index += 1) {
    const map = MAPS[index % MAPS.length];
    const levels = LEVELS[(index >> 1) % LEVELS.length];
    const kinds = ['human', 'ai', 'ai'].slice(0, map.homes.length);
    const spec = { ...map, kinds, levels, startMonth: 1 + ((index * 7) % 12), fog: false };
    const seed = 5000 + index;
    const random = mulberry32(seed);
    const made = play(spec, seed, (seats) => {
      const full = { ...spec, seats };
      const pools = hexPools();
      const ai = seats.filter((seat) => seat !== HUMAN);
      const owners = index % 5 === 4 ? [HUMAN, 'neutral'] : [HUMAN, ai[0]];
      const set = setUpBattle(random, full, pools, owners, index);
      if (set === null) return [];
      warmUp(random, index % 3, { spec, march: 0.5 });
      const battle = active();
      if (!battle || !bothSides(battle)) return [];
      const options = { march: 0.5, dropBias: index % 3 === 0 };
      const edits = index % 4 === 0 ? editSlots(random) : [];
      const now = active();
      const party = now.opposingPartyId;
      if (index % 13 === 0) loseOriginAirport();
      const humanDraft = makeDraft(random, now, HUMAN, options);
      if (index % 11 === 0) {
        const margin = now.tacticalChildH3Indexes.filter((cell) => !now.coreChildH3Indexes.includes(cell));
        const flier = now.subUnits.find((sub) => sub.player === HUMAN && sub.unitType === 'air' && sub.embarkedOnSubUnitId === undefined);
        if (flier && margin.length > 0) humanDraft.airStrikes.push({ unitId: flier.id, targetH3Index: margin[0], targetType: 'urban' });
      }
      const opponent = party === 'neutral' ? null : makeDraft(random, now, party, { ...options, junk: 0.4, idle: 0.3 });
      return [recordBeat(spec, seed, random, { drafts: [humanDraft, opponent], edits, viaStore: index % 2 === 1 })];
    });
    cases.push(...made);
  }
  return cases;
}

/** Plays AI-only battles to their end, one case for each beat. */
function exportAiOnly() {
  const cases = [];
  const plans = [
    { name: 'elimination', map: MAPS[1], limit: undefined, policy: { march: 0.9, idle: 0 }, lopsided: true },
        { name: 'quiet', map: MAPS[2], limit: undefined, policy: { march: 0, idle: 1 }, types: ['missile'] },
    { name: 'exit', map: MAPS[1], limit: undefined, policy: { march: 0.5, idle: 0.2 }, exitAt: 3 },
    { name: 'limit', map: MAPS[0], limit: 4, policy: { march: 0.3, idle: 0.6 }, lopsided: false },
    { name: 'lively', map: MAPS[2], limit: undefined, policy: { march: 0.6, idle: 0.1 }, lopsided: false },
  ];
  for (const [index, plan] of plans.entries()) {
    const spec = { ...plan.map, kinds: ['ai', 'ai', 'ai'].slice(0, plan.map.homes.length), levels: LEVELS[index % LEVELS.length], startMonth: 1 + index * 2, fog: false, aiOnly: 'balanced', beatLimit: plan.limit };
    const seed = 7000 + index;
    const random = mulberry32(seed);
    const made = play(spec, seed, (seats) => {
      const full = { ...spec, seats };
      const set = setUpBattle(random, full, hexPools(), [seats[0], seats[1]], index, plan.types ?? null);
      if (set === null) throw new Error(`The AI-only battle ${plan.name} could not start`);
      const out = [];
      for (let beat = 1; beat <= 60; beat += 1) {
        const battle = active();
        const drafts = [seats[0], seats[1]].map((seat) => makeDraft(random, battle, seat, { ...plan.policy, exit: plan.exitAt !== undefined && beat >= plan.exitAt, junk: 0.1 }));
        const entry = recordBeat(spec, seed, random, { drafts });
        entry.args.push(plan.name);
        out.push(entry);
        if (entry.result.endReason !== null || !bothSides(active() ?? { subUnits: [] })) break;
      }
      return out;
    });
    cases.push(...made);
  }
  return cases;
}

// ---- Exits ----------------------------------------------------------------------------------------------------------------------------

const EXIT_MODES = {
  plain: () => session.endTacticalBattleSession(),
  human: () => session.endTacticalBattleSessionForHumanVoluntaryExitBailout(),
  twoParty: () => session.endTacticalBattleSessionForTwoPartyVoluntaryExit(),
};

/** Replaces the active battle with a copy that holds some of its sub-units, the way the reference's own tests make an exit case. */
function keepSubUnits(keep) {
  const battle = active();
  setActiveTacticalBattleSnapshotRef({ ...battle, subUnits: battle.subUnits.filter(keep) });
}

function exportExits() {
  const cases = [];
  const scenarios = ['plain', 'cut', 'half', 'overHalf', 'annihilated', 'played'];
  const combos = [];
  for (const humanBattle of [true, false]) {
    for (const mode of humanBattle ? ['human', 'plain'] : ['twoParty', 'plain']) for (const scenario of scenarios) combos.push({ humanBattle, mode, scenario });
  }
  const total = Math.min(combos.length, count(24));
  for (let index = 0; index < total; index += 1) {
    const { humanBattle, mode, scenario } = combos[index];
    const map = humanBattle ? MAPS[index % MAPS.length] : MAPS[index % 2];
    const levels = LEVELS[index % LEVELS.length];
    const kinds = ['human', 'ai', 'ai'].slice(0, map.homes.length);
    const spec = { ...map, kinds, levels, startMonth: 1 + ((index * 3) % 12), fog: false, aiOnly: humanBattle ? 'none' : 'balanced' };
    const seed = 9000 + index;
    const random = mulberry32(seed);
    const made = play(spec, seed, (seats) => {
      const full = { ...spec, seats };
      const ai = seats.filter((seat) => seat !== HUMAN);
      const set = setUpBattle(random, full, hexPools(), humanBattle ? [HUMAN, ai[0]] : [ai[0], ai[1]], index);
      if (set === null) throw new Error(`An exit case could not start a battle: ${mode} ${scenario}`);
      warmUp(random, scenario === 'played' ? (humanBattle ? 3 : 25) : index % 3, { spec, march: 0.7 });
      const battle = active();
      const parents = [...new Set(battle.subUnits.map((sub) => sub.parentUnitId))];
      const baselineOf = (parent) => battle.initialPlacedSubUnitCountByParentId?.[parent] ?? 0;
      const ofParent = (parent) => battle.subUnits.filter((sub) => sub.parentUnitId === parent);
      const keepOnly = (parent, kept) => {
        const ids = new Set(ofParent(parent).slice(0, kept).map((sub) => sub.id));
        keepSubUnits((sub) => sub.parentUnitId !== parent || ids.has(sub.id));
      };
      const target = parents.find((parent) => baselineOf(parent) >= 2 && baselineOf(parent) % 2 === 0 && ofParent(parent).length === baselineOf(parent)) ?? parents[0];
      if (scenario === 'cut') keepOnly(target, 1);
      else if (scenario === 'half') keepOnly(target, Math.floor(baselineOf(target) / 2));
      else if (scenario === 'overHalf') keepOnly(target, Math.floor(baselineOf(target) / 2) + 1);
      else if (scenario === 'annihilated') {
        const loser = battle.leadPartyId ?? battle.opposingPartyId;
        keepSubUnits((sub) => sub.player !== loser);
      }
      const now = active();
      const before = readState([now.enclosingStrategicH3Index]);
      const parts = storedParts();
      const battleBefore = snapshotFacts(now);
      const returned = EXIT_MODES[mode]();
      const state = readState([now.enclosingStrategicH3Index]);
      const notes = all('SELECT seat_id, scope, battle_id, turn_number, own_loss_json, enemy_loss_json FROM turn_notes_history ORDER BY seat_id, scope, battle_id, turn_number')
        .map((row) => [row.seat_id, row.scope, row.battle_id, row.turn_number, JSON.parse(row.own_loss_json ?? 'null'), JSON.parse(row.enemy_loss_json ?? 'null')]);
      if (active() !== null) throw new Error('An exit left the session open');
      return [{ args: [matchOf(spec), seed, now.battleId, mode, scenario, target], before, battle: battleBefore, ...parts,
        result: { destroyed: returned.map((row) => Object.values(row)), notes, after: state, baselineAfter: config('tactical_transport_baseline_json_v1'), stashAfter: config('tactical_callback_stash_json_v1') } }];
    });
    cases.push(...made);
  }
  return cases;
}

// ---- Offers ---------------------------------------------------------------------------------------------------------------------------

/** The orders of one seat in the layout of the combat export, and the rows that the reference takes. */
const EMPTY_LISTS = { moves: [], ranged: [], strikes: [], ferries: [], launches: [], drops: [] };
const toOwnedRows = (orders) => ({ movementOrders: orders.moves.map(([unitId, toH3Index]) => ({ unitId, toH3Index })), rangedOrders: [], airStrikeOrders: [], ferryOrders: [],
  missileLaunchOrders: [], airDropOrders: [], embarkOrders: [] });

/** Plans one move for each of a few units toward a neighbor hex, the way a commander sends them to a contested hex. */
function moveToward(random, seat, hex) {
  const state = gameDb.getGameState();
  const moves = [];
  const { getValidDestinations } = from('main/oneStepMoveDestinations');
  for (const unit of state.units.filter((candidate) => candidate.player === seat && (candidate.unitType === 'infantry' || candidate.unitType === 'armor') && candidate.h3Index !== hex)) {
    if (getValidDestinations(unit, state).includes(hex) && random() < 0.8) moves.push([unit.id, hex]);
  }
  return moves;
}

function exportOffers() {
  const cases = [];
  const total = count(48);
  const modes = ['balanced', 'unbalanced', 'random', 'none'];
  for (let index = 0; cases.length < total; index += 1) {
    const map = MAPS[index % MAPS.length];
    const observed = index % 4 === 3;
    const levels = LEVELS[index % LEVELS.length];
    const kinds = (observed ? ['ai', 'ai', 'ai'] : ['human', 'ai', 'ai']).slice(0, map.homes.length);
    const spec = { ...map, kinds, levels, startMonth: 1 + ((index * 5) % 12), fog: index % 3 === 0, aiOnly: observed ? modes[(index >> 2) % modes.length] : 'none' };
    const seed = 11000 + index;
    const random = mulberry32(seed);
    const made = play(spec, seed, (seats) => {
      const full = { ...spec, seats };
      const pools = hexPools();
      const ai = seats.filter((seat) => seat !== HUMAN);
      const first = seats.length > 2 && index % 2 === 0 ? [seats[0], seats[1], seats[2]] : [seats[0], seats[1]];
      const { hex } = crowd(random, full, pools, index % 7 === 6 ? [seats[0], 'neutral'] : first, STYLES[index % STYLES.length]);
      if (index % 5 === 1) crowd(random, full, pools, [seats[1], seats[seats.length - 1] === seats[1] ? 'neutral' : seats[seats.length - 1]], STYLES[(index + 2) % STYLES.length], true);
      gameDb.refreshFogOfWarIntelFromCurrentState();
      const beforeState = readState([hex]);
      const orders = seats.map((seat) => [seat, { ...EMPTY_LISTS, moves: index % 3 === 1 ? moveToward(random, seat, hex) : [] }]);
      if (kinds[0] === 'human' && orders[0][1].moves.length > 0) {
        const { submitOrders } = from('main/gameActions/gameActionsCore');
        const submitted = submitOrders({ movementOrders: orders[0][1].moves.map(([unitId, toH3Index]) => ({ unitId, toH3Index })) });
        if (!submitted.success) throw new Error(`The reference refused the human orders: ${submitted.reason}`);
      }
      const owned = new Map(orders.filter(([seat]) => seat !== HUMAN).map(([seat, given]) => [seat, toOwnedRows(given)]));
      const first1 = captureRandomDraws(() => ready(owned));
      if (!first1.result.success) throw new Error(`The turn failed: ${first1.result.reason}`);
      const awaiting = first1.result.awaitingMeleeDecision === true;
      const record = {
        awaiting, candidates: (first1.result.meleeInterceptCandidates ?? []).map((row) => [row.h3Index, row.parties.map((party) => [party.ownerId, party.unitSummary]), row.tacticalEligible ? 1 : 0]),
        chosen: first1.result.aiOnlyBattleH3Index ?? null, firstDraws: streamsOf(first1.log),
      };
      if (!awaiting) return [{ args: [matchOf(spec), seed, 'none'], before: beforeState, orders, result: { ...record, decision: null, resumeDraws: [], autoStart: null, start: null, after: readState([hex]) } }];
      const selected = record.chosen ?? record.candidates.find((row) => row[2] === 1)?.[0] ?? null;
      const decision = index % 2 === 0 && selected !== null ? 'fight' : 'ignore';
      const token = first1.result.meleeDecisionToken;
      const resumed = captureRandomDraws(() => resolveMeleeIntercept({ decision, meleeDecisionToken: token, ...(decision === 'fight' ? { selectedH3Index: selected } : {}) }));
      if (!resumed.result.success) throw new Error(`The resume failed: ${resumed.result.reason}`);
      const autoStart = resumed.result.tacticalAutoStartH3Index ?? null;
      let start = null;
      if (autoStart !== null) {
        const begun = captureRandomDraws(() => begin(autoStart));
        start = { id: begun.result.id, failure: begun.result.started.success ? null : begun.result.started.reason, battle: snapshotFacts(begun.result.started.battle ?? null), draws: streamsOf(begun.log) };
        session.endTacticalBattleSession();
      }
      return [{ args: [matchOf(spec), seed, decision], before: beforeState, orders, result: { ...record, decision, resumeDraws: streamsOf(resumed.log), autoStart, start, after: readState([hex]) } }];
    });
    cases.push(...made);
  }
  return cases;
}

// ---- Files ----------------------------------------------------------------------------------------------------------------------------

/** Writes one golden file and returns its manifest entry. */
function write(name, cases) {
  // The readers of the golden files see args and result, so the inputs that a case holds go into its result, before the answer.
  const text = cases.map(({ args, result, ...inputs }) => `${JSON.stringify({ args, result: { ...inputs, ...result } })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: cases.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

try {
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  if (wanted('starts') || wanted('moves')) {
    const { starts, moves } = exportStarts();
    if (wanted('starts')) files.starts = write('starts', starts);
    if (wanted('moves')) files.moves = write('moves', moves);
  }
  if (wanted('beats')) files.beats = write('beats', [...exportBeats(), ...exportAiOnly()]);
  if (wanted('exits')) files.exits = write('exits', exportExits());
  if (wanted('offers')) files.offers = write('offers', exportOffers());
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
} finally {
  fs.rmSync(userData, { recursive: true, force: true });
}
