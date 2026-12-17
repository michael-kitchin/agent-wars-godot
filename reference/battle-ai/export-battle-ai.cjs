// Exports what the reference's AI commanders are told, answer and say inside a tactical battle.
// It is the sibling of ../ai-rules/export-ai.cjs and ../talk-rules/export-talk.cjs, which play strategic turns, and of ../battle-rules/export-battles.cjs, which plays battles with no model.
// Run it in a compiled copy of the reference at its tag. It calls no model and needs no key or network.
// Usage: node export-battle-ai.cjs <output folder>
// ONLY=<match name> limits the run to one match. It is not used for the committed files.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const Module = require('node:module');
const { AsyncLocalStorage } = require('node:async_hooks');

delete process.env.AGENT_WARS_DISABLE_TALK;
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-battle-ai-user-'));
const loadModule = Module._load;
Module._load = function load(request, parent, isMain) {
  if (request === 'electron') return { app: { getPath: () => userData }, safeStorage: { isEncryptionAvailable: () => false } };
  return loadModule.call(this, request, parent, isMain);
};

const from = (file) => require(path.join(process.cwd(), 'dist', file));
// Regional packs are extracted into a stand-in for Electron's user data folder.
from('main/gameMap/regionPackExtract').setRegionPackUserDataRootForTests(userData);
const { gameDbOps } = from('main/gameDb/dbConnection');
const gameDb = from('main/gameDb');
const openRouter = from('main/openRouter/openRouter');
const capabilities = from('main/openRouter/openRouterModelCapabilities');
const callbackEvaluation = from('main/callbackEvaluation');
const afterResolutionModule = from('main/openRouter/afterResolution');
const pool = from('main/openRouter/commanderPool');
const { emptyConsultOutcome } = from('main/openRouter/commanderPoolSupport');
const { tacticalDrafts, listTacticalDrafts } = from('main/openRouter/tacticalDraftStore');
const { speakAndAwaitTalkRound } = from('main/openRouter/talk/talkRound');
const { openCommanderTalkRoundAt, setCommanderTalkRunnerForTests } = from('main/openRouter/commanderPoolRounds');
const { readTalkPromptInput } = from('main/openRouter/talk/talkPromptInput');
const { runEventDrivenAfterTacticalBeatConsultation } = from('main/ipc/readyIpcResolutionMapping');
const { tacticalOpponentPlanFromRequestOrdersSuccess } = from('shared/ipc/tacticalOpponentPlanMerge');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { createSeededRng } = from('main/seededRng');
const session = from('main/tacticalBattle/tacticalBattleSession');
const { commitHumanTacticalDraftOrders } = from('main/gameActions/humanTacticalDraftCommit');
const { tacticalComputeMovementOrderOutcomeForPlayer } = from('main/tacticalBattle/tacticalSnapshotGuards');
const { tacticalAirDropRefusal } = from('main/tacticalBattle/tacticalAirDrop');
const { validateGroupRangedTarget, validateGroupAirStrikeTarget, validateGroupFerryTarget } = from('main/gameActions/strategicOrderValidation');
const { rememberStrategicHexBeforeMove, clearStrategicPreviousHexMemory } = from('main/strategicUnitPreviousHex');
const { getTacticalAnnihilationOutcome } = from('shared/tacticalAnnihilation');
const gameConfigKv = from('main/gameDb/gameConfigKv');
const { gridDisk, gridDistance } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));

// The reference picks between new agreements that fit equally well with Math.random. A seeded source makes the files repeat, and the list keeps what it gave.
const unseeded = { draws: [] };
const unseededSource = createSeededRng(37);
Math.random = () => { const value = unseededSource(); unseeded.draws.push(value); return value; };

const output = process.argv[2];
const MODEL = 'test/model';
const HUMAN = 'human';
/** What the stand-in model is said to support, in turn: nothing known, an answer format, and no tools. */
const PROFILES = [null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], ['temperature']];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** The grid distance, which h3-js refuses for far cells and around pentagons. Such a pair counts as very far. */
const cellDistance = (left, right) => {
  try {
    return gridDistance(left, right);
  } catch {
    return 9999;
  }
};

/** The tables of the match file that a commander, a tool, a talk or a battle reads or changes. Secrets, times and the recorder's rows stay out. */
const TABLES = {
  units: 'SELECT * FROM units ORDER BY rowid',
  turn_state: 'SELECT * FROM turn_state',
  seats: 'SELECT seat_id, seat_order, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place FROM seats ORDER BY seat_order',
  unit_transport_assignments: 'SELECT * FROM unit_transport_assignments ORDER BY land_unit_id',
  standing_orders: 'SELECT * FROM standing_orders ORDER BY player_id, unit_id',
  ai_memory: 'SELECT * FROM ai_memory ORDER BY player_id, key',
  ai_callback_subscriptions: 'SELECT player_id, event_type, params, subscribed_turn FROM ai_callback_subscriptions ORDER BY id',
  ai_combat_since_consultation: 'SELECT * FROM ai_combat_since_consultation ORDER BY player_id, unit_id',
  ai_loss_events_since_consultation: 'SELECT * FROM ai_loss_events_since_consultation ORDER BY player_id, turn_number, victim_unit_id',
  turn_notes_history: 'SELECT * FROM turn_notes_history ORDER BY seat_id, scope, battle_id, turn_number',
  commander_propaganda: 'SELECT seat_id, turn_number, battle_id, body FROM commander_propaganda ORDER BY seat_id, turn_number, battle_id',
  player_hex_intel: 'SELECT * FROM player_hex_intel ORDER BY player_id, h3_index',
  player_unit_intel: 'SELECT * FROM player_unit_intel ORDER BY player_id, enemy_unit_id',
  res_s_control: 'SELECT * FROM res_s_control ORDER BY h3_index',
  res_s_build_queue: 'SELECT h3_index, queue_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index',
  res_s_build_progress: 'SELECT * FROM res_s_build_progress ORDER BY h3_index',
  res_s_treasury: 'SELECT * FROM res_s_treasury ORDER BY player_id',
  res_s_hire_orders: 'SELECT * FROM res_s_hire_orders ORDER BY id',
  rubble: 'SELECT * FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1 ORDER BY h3_index',
  infrastructure: `SELECT * FROM res_s_infrastructure WHERE h3_index IN
    (SELECT parent_h3_index FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1) ORDER BY h3_index`,
  side_messages: 'SELECT * FROM side_messages ORDER BY message_id',
  side_stances: 'SELECT * FROM side_stances ORDER BY seat_id, toward_seat_id',
  side_agreements: 'SELECT * FROM side_agreements ORDER BY agreement_id',
  game_config: "SELECT key, value FROM game_config WHERE key NOT LIKE 'openrouter%' AND key NOT IN ('match_id', 'playthrough_id') ORDER BY key",
};

/** Reads every table as rows with their column names, so that a schema difference shows in the file. */
const readTables = () => Object.fromEntries(Object.entries(TABLES).map(([name, sql]) => [name, all(sql)]));

/** Returns the rows that were added or changed and the keys of rows that are gone, for each table that differs. */
function changesBetween(before, after) {
  const changes = {};
  for (const name of Object.keys(TABLES)) {
    const old = before[name].map((row) => JSON.stringify(row));
    const now = after[name].map((row) => JSON.stringify(row));
    if (old.length === now.length && old.every((row, index) => row === now[index])) continue;
    const kept = new Map();
    old.forEach((row, index) => { if (!kept.has(row)) kept.set(row, index); });
    // A number is the place of an unchanged row in the table before, and an object is a new row.
    changes[name] = now.map((row, index) => kept.get(row) ?? after[name][index]);
  }
  return changes;
}

/** Holds every line of every text once, because the prompts of one match repeat most of their lines. */
function createLineTable() {
  const places = new Map();
  const lines = [];
  return {
    lines,
    add: (text) => text.split('\n').map((line) => {
      if (!places.has(line)) { places.set(line, lines.length); lines.push(line); }
      return places.get(line);
    }),
  };
}

/** Reads the rows of the Markdown table that follows `heading` in a briefing. */
function tableAfter(text, heading) {
  const start = text.indexOf(`${heading}\n`);
  if (start < 0) return [];
  const rows = [];
  for (const line of text.slice(start + heading.length + 1).split('\n')) {
    if (line.startsWith('#')) break;
    if (line.startsWith('| ') && !line.startsWith('| ---')) rows.push(line.slice(2, -2).split(' | '));
  }
  return rows.slice(1);
}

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
const trueCells = (record) => Object.entries(record ?? {}).filter(([, flag]) => flag).map(([cell]) => cell).sort(byText);

// ---- Boards ---------------------------------------------------------------------------------------------------------------------------

/** Lists the strategic hexes of each style that a battle can be crowded into. */
function hexPools() {
  const land = new Set(all("SELECT h3_index FROM hexes WHERE terrain <> 'water'").map((row) => row.h3_index));
  const infra = all('SELECT h3_index, airport_count, seaport_count, urban_hex_count FROM res_s_infrastructure ORDER BY h3_index').filter((row) => land.has(row.h3_index));
  return {
    port: infra.filter((row) => row.airport_count > 0 && row.seaport_count > 0 && row.urban_hex_count > 4).map((row) => row.h3_index),
    plain: [...land].sort(byText),
  };
}

/** Puts random parents of each owner on one hex, some of them with cargo, and gives the defender the hex. */
function crowd(random, seats, pools, owners, types) {
  const pick = picker(random);
  const hex = pick(pools.port.length > 0 ? pools.port : pools.plain);
  gameDbOps.run('DELETE FROM units');
  gameDbOps.run('DELETE FROM unit_transport_assignments');
  gameDbOps.run('DELETE FROM standing_orders');
  const ids = [];
  for (const owner of owners) {
    const parents = 3 + Math.floor(random() * 4);
    for (let at = 0; at < parents; at += 1) {
      const unitType = pick(types);
      const unitOwner = owner === 'neutral' ? seats[0] : owner;
      const id = createStrategicUnit({ owner: unitOwner, unitType, h3Index: hex, turnNumber: 1, isMercenary: false });
      if (owner === 'neutral') gameDbOps.run("UPDATE units SET player = 'neutral' WHERE id = ?", [id]);
      ids.push(id);
      if ((unitType === 'air' || unitType === 'naval') && random() < 0.7) {
        for (let aboard = 0; aboard < (unitType === 'air' ? 1 : 2); aboard += 1) {
          const passenger = createStrategicUnit({ owner: unitOwner, unitType: 'infantry', h3Index: hex, turnNumber: 1, isMercenary: false });
          if (owner === 'neutral') gameDbOps.run("UPDATE units SET player = 'neutral' WHERE id = ?", [passenger]);
          gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, id]);
        }
      }
    }
  }
  const defender = owners[Math.floor(random() * owners.length)];
  gameDb.setHexController(hex, defender === 'neutral' ? 'neutral' : defender);
  const neighbors = gridDisk(hex, 1).filter((cell) => cell !== hex && pools.plain.includes(cell));
  for (const id of ids) if (neighbors.length > 0 && random() < 0.4) rememberStrategicHexBeforeMove(id, pick(neighbors), hex);
  return hex;
}

let battleCounter = 0;
/** Starts a battle with the clock held still, so that the reference's id holds a number the script chose. */
function begin(hex) {
  battleCounter += 1;
  const realNow = Date.now;
  Date.now = () => 1700000000000 + battleCounter;
  try {
    return session.startTacticalBattleForEnclosingHex(hex);
  } finally {
    Date.now = realNow;
  }
}

const active = () => session.getActiveTacticalBattleSnapshot();
const draftOf = (value) => ({ movementOrders: [], rangedAttacks: [], airStrikes: [], airDropOrders: [], ferryOrders: [], embarkOrders: [], ...value });

/** Makes the human's orders for the next beat from legal rows only. */
function makeHumanDraft(random, battle) {
  const pick = picker(random);
  const enemies = battle.subUnits.filter((sub) => sub.player !== HUMAN);
  const mine = battle.subUnits.filter((sub) => sub.player === HUMAN);
  const tacticalSet = new Set(battle.tacticalChildH3Indexes);
  const sub = [...battle.subUnits];
  const byId = new Map(sub.map((unit, index) => [unit.id, index]));
  const draft = draftOf({});
  const nearest = (unit) => enemies.slice().sort((a, b) => cellDistance(unit.h3Index, a.h3Index) - cellDistance(unit.h3Index, b.h3Index) || byText(a.id, b.id))[0];
  const cells = battle.tacticalChildH3Indexes;
  for (const unit of mine) {
    if (unit.embarkedOnSubUnitId !== undefined || random() < 0.15) continue;
    const foe = nearest(unit);
    if (unit.unitType === 'air') {
      const aboard = battle.subUnits.some((row) => row.embarkedOnSubUnitId === unit.id);
      const dropTarget = pick(cells);
      if (aboard && random() < 0.5 && tacticalAirDropRefusal(battle, unit.id, dropTarget) === null) {
        draft.airDropOrders.push({ unitId: unit.id, targetH3Index: dropTarget });
      } else {
        const target = random() < 0.6 && foe ? foe.h3Index : pick(cells);
        if (validateGroupAirStrikeTarget([unit.id], target, 'units', {}).success) draft.airStrikes.push({ unitId: unit.id, targetH3Index: target, targetType: 'units' });
      }
      continue;
    }
    if (unit.unitType === 'missile') continue;
    const shotAt = random() < 0.7 && foe ? foe.h3Index : pick(cells);
    if (random() < 0.7 && validateGroupRangedTarget([unit.id], shotAt, {}).success) draft.rangedAttacks.push({ unitId: unit.id, targetH3Index: shotAt });
    if (random() < 0.5) {
      const order = { unitId: unit.id, toH3Index: random() < 0.7 && foe ? foe.h3Index : pick(cells) };
      if (tacticalComputeMovementOrderOutcomeForPlayer(HUMAN, { byId, sub, order, tacticalSet, battle }).ok) draft.movementOrders.push(order);
    }
  }
  // Boarding is left to the battle files: the reference refuses a boarding row after the fire of the same beat has removed its carrier, and has changed the match by then.
  return draft;
}

// ---- Talk -----------------------------------------------------------------------------------------------------------------------------

const SAYINGS = ['Hold your line and we hold ours.', 'We offer peace until the next season.', 'Your ships are too close to our ports.', 'Strike them from the east, we strike from the west.',
  'He said "never" and we believe him.', 'Two\nlines  and\ttabs.', 'Hidden​marks ‮turn back.', 'Café, naïve, 東京, \u{1F6A2}.', `Long words: ${'on and on '.repeat(40)}`];

/** The side codes that a talk prompt names, with the commander's own first. */
function sideCodesIn(text) {
  const sides = tableAfter(text, '## Sides');
  const own = sides.find((row) => row[0].endsWith('(you)'))?.[1] ?? null;
  // The talk prompt's table and the orders prompt's differ in their columns, so the status is found by its value.
  const others = sides.filter((row) => row[1] !== own && row.includes('Active')).map((row) => row[1]);
  return { own, others };
}

/** Writes one reply of a talk in a strategic turn: both commanders offer the same non-aggression pact. */
function pactReply(random, text) {
  const { others } = sideCodesIn(text);
  const turn = Number(text.match(/# Diplomacy: turn (\d+)/)[1]);
  const partner = others[0];
  return JSON.stringify({
    messages: [{ to: partner, text: 'Let us keep the peace between our two sides.' }],
    stances: [{ toward: partner, stance: 'cordial', trust: 3, threat: 1, reason: 'We want no war with them.' }],
    agreements: [{ id: 0, with: partner, kind: 'non_aggression', terms: 'No attacks on each other.', zone: [], against: 'none', endTurn: turn + 8,
      status: 'active', intent: 'keep', reason: 'It suits us.' }],
  });
}

/** Writes one reply of a talk inside a battle: messages and stances, with odd and bad rows among them. */
function battleTalkReply(random, text) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const { own, others } = sideCodesIn(text);
  const partners = others.length > 0 ? others : [...new Set([...text.matchAll(/\(([ah]\d)\)/g)].map((found) => found[1]))].filter((code) => code !== own);
  const messages = partners.filter(() => chance(0.8)).map((to) => ({ to, text: pick(SAYINGS) }));
  if (chance(0.25)) messages.push(pick([{ to: own ?? 'a1', text: 'To myself.' }, { to: 'q7', text: 'To nobody.' }, { to: partners[0] ?? 'a2', text: ' ​ ' }, 'no object', { to: 7 }]));
  const stances = partners.filter(() => chance(0.6)).map((toward) => ({ toward, stance: pick(['hostile', 'wary', 'neutral', 'cordial', 'friendly']), trust: pick([0, 1, 2, 3, 4, 9]),
    threat: pick([0, 1, 2, 3, 4, -1]), reason: pick(['They kept their word.', 'They broke it.', '']) }));
  const agreements = chance(0.3) ? [{ id: 0, with: partners[0] ?? 'a2', kind: 'non_aggression', terms: 'Stop the fighting.', zone: [], against: 'none', endTurn: 9, status: 'active', intent: 'keep', reason: 'Enough.' }] : [];
  const json = JSON.stringify({ messages, stances, ...(chance(0.5) ? { agreements } : {}) });
  return pick([json, json, json, `Here it is:\n\`\`\`json\n${json}\n\`\`\``]);
}

// ---- The scripted model ---------------------------------------------------------------------------------------------------------------

/** What the stand-in model does in one consultation. `number` counts the consultations of the match. */
function planFor(match, number, beat) {
  const forceExit = match.exitFrom !== undefined && beat >= match.exitFrom;
  return {
    number,
    allTools: number % 3 === 0,
    forbid: match.style.quiet !== true && number % 2 === 0,
    unreadable: !forceExit && match.style.quiet !== true && number % 9 === 5,
    exitOnly: !forceExit && match.style.quiet !== true && number % 7 === 3,
    quiet: match.style.quiet === true,
    forceExit,
    idle: match.style.idle,
    noise: match.style.noise,
  };
}

/** A stand-in for a model. It reads the briefing as a model would and answers with a mix of good, odd and bad rows. */
function createBattleModel(random, plan) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const codesIn = (text) => [...new Set([...text.matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((match) => match[1]))].filter((code) => /[A-Z]/.test(code));

  /** Asks each offered tool for something that the briefing names, and sometimes for nonsense. */
  function toolCalls(body, text) {
    const units = tableAfter(text, '## Unit Status and Threats').map((row) => row[0]);
    const enemies = [...text.matchAll(/([a-z]\d-[a-z]\d+-s\d+) \(/g)].map((found) => found[1]).filter((id) => !units.includes(id));
    const codes = codesIn(text);
    const mapCodes = [...new Set([...text.matchAll(/^\s*((?:[A-Z0-9]{2} ?)+)$/gm)].flatMap((found) => found[1].trim().split(' ')))].filter((code) => /[A-Z]/.test(code));
    const cells = mapCodes.length > 0 ? mapCodes : codes;
    const unit = (bad) => (bad ? 'x9-i9' : pick(units) ?? 'x9-i9');
    const code = (bad) => (bad ? 'ZZ' : pick(cells) ?? 'ZZ');
    const args = {
      plan_route: (bad) => ({ unitId: unit(bad), destination: code(bad), ...(chance(0.4) ? { options: { avoidEnemies: chance(0.5), maxTurns: 1 + Math.floor(random() * 6) } } : {}) }),
      check_distance: (bad) => ({ from: code(bad), to: code(false), unitType: pick(['infantry', 'armor', 'naval', 'air']) }),
      get_map: (bad) => ({ center: code(bad), ...(chance(0.7) ? { radius: Math.floor(random() * 10) } : {}) }),
      rules: () => ({ topic: pick(body.tools.find((tool) => tool.function.name === 'rules').function.parameters.properties.topic.enum) }),
      assess_unit: (bad) => ({ unitId: unit(bad), ...(chance(0.5) ? { radius: 1 + Math.floor(random() * 6) } : {}) }),
      estimate_combat: (bad) => ({ engagementType: pick(['ranged', 'melee']), attackers: chance(0.7) ? { units: [unit(bad), unit(false)] } : { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] },
        targetHex: code(bad), ...(chance(0.6) ? { defenders: chance(0.5) && enemies.length > 0 ? { units: [pick(enemies)] } : { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] } } : {}) }),
    };
    const offered = (body.tools ?? []).map((tool) => tool.function.name).filter((name) => args[name] !== undefined);
    const chosen = plan.allTools ? offered : offered.filter(() => chance(0.6));
    return chosen.flatMap((name) => (plan.allTools ? [[name, args[name](false)], [name, args[name](chance(0.5))]] : [[name, args[name](chance(0.15))]]));
  }

  /** Writes one answer with every field that the battle reply format offers. */
  function envelope(body, text) {
    const beat = Number(text.match(/tactical beat: (\d+)/)?.[1] ?? 1);
    // The Sides table is in the system message, which comes before the situation.
    const wholePrompt = body.messages.map((message) => message.content ?? '').join('\n');
    const orders = [];
    const airStrikes = [];
    const ferryOrders = [];
    const airDrops = [];
    const codes = codesIn(text);
    const roster = tableAfter(text, '## Unit Status and Threats');
    const own = roster.map((row) => row[0]);
    const enemies = [...text.matchAll(/([a-z]\d-[a-z]\d+-s\d+) \(/g)].map((found) => found[1]).filter((id) => !own.includes(id));
    if (plan.exitOnly) {
      return { strategy: `Beat ${beat}: nothing to do.`, propaganda: `Day ${beat}. We stand down.`, orders: [], exitBattle: true };
    }
    for (const [ids, action, hexes, targetUnits] of tableAfter(text, '### Best Options This Turn')) {
      const unitIds = ids.split(', ');
      const target = pick(hexes.split(', '));
      if (chance(plan.idle)) continue;
      if (action === 'air strike') airStrikes.push({ unitIds, targetHexCode: target, targetType: pick(['units', 'units', 'urban', 'airport', 'seaport']) });
      else if (action === 'ferry') ferryOrders.push({ unitIds, destination: target });
      else if (action === 'air drop') airDrops.push({ unitIds, destination: target });
      else if (action.includes('ranged')) {
        const named = (targetUnits ?? '').split(', ').find((id) => enemies.includes(id));
        orders.push({ action: 'ranged_attack', unitIds, ...(named && chance(0.4) ? { targetUnitId: named } : { targetHexCode: target }) });
      } else orders.push({ action: 'explicit_move', unitIds, destination: target });
    }
    const ships = roster.filter((row) => row[1] === 'naval' || row[1] === 'air');
    for (const [unit, type, hex] of roster) {
      const ship = ships.find((row) => row[2] === hex);
      if (ship && type === 'infantry' && chance(0.35 * plan.noise)) orders.push({ action: 'embark', unitId: unit, navalUnitId: ship[0] });
      if (type === 'naval' && chance(0.1 * plan.noise)) orders.push({ action: 'transport_move', unitId: unit, navalUnitId: unit, destination: pick(codes) });
      if (type === 'infantry' && chance(0.1 * plan.noise)) orders.push({ action: 'disembark', unitId: unit, destination: pick(codes) });
      // A far destination is clamped to the first leg that the beat's budget reaches.
      if (type !== 'air' && type !== 'missile' && chance(0.12 * plan.noise)) orders.push({ action: 'explicit_move', unitId: unit, destination: pick(codes) });
      // A target that cannot be shot: the unit's own cell, a cell off the map, a friend, or a row with no target at all.
      if (chance(0.06 * plan.noise)) orders.push(pick([{ action: 'ranged_attack', unitId: unit, targetHexCode: hex }, { action: 'ranged_attack', unitId: unit, targetHexCode: 'ZZ' },
        { action: 'ranged_attack', unitId: unit, targetUnitId: pick(own) }, { action: 'ranged_attack', unitId: unit }, { action: 'ranged_attack', unitId: 'x9-i9-s1', targetHexCode: pick(codes) }]));
      if (chance(0.04 * plan.noise)) orders.push({ action: pick(['march', 'dance']), unitId: unit, destination: pick(codes) });
    }
    const missiles = roster.filter((row) => row[1] === 'missile').map((row) => row[0]);
    const forbidden = plan.forbid ? {
      ...(chance(0.5) ? { agreementDecisions: [{ id: 1, decision: 'keep', reason: 'x' }] } : {}),
      ...(chance(0.5) ? { missileLaunches: [{ unitId: pick([...missiles, own[0]]), targetHexCode: pick(codes) }] } : {}),
      ...(chance(0.5) ? { campaignTarget: pick(codes) } : {}),
      ...(chance(0.5) ? { operations: [{ action: 'launch', objective: pick(codes), method: 'land' }] } : {}),
      ...(chance(0.5) ? { posture: 'blitz' } : {}),
      productionOrders: [{ action: 'set_build_queue', hex: pick(codes), unitType: 'infantry', count: 1 }],
      memoryUpdates: [{ action: 'write', key: 'plan', content: `Beat ${beat}: press on.`, tier: 'persistent' }],
    } : {};
    if (plan.forbid) orders.push({ action: 'assign_order', unitId: own[0], order: { type: 'march', destination: pick(codes) } }, { action: 'cancel_order', unitId: own[0] });
    return {
      strategy: `Beat ${beat}: take ${pick(codes)} and hold ${pick(codes)}.`,
      propaganda: `Day ${beat}. ${pick(['Our lines hold.', 'The enemy tires.', 'Forward!'])}`,
      orders: chance(0.5) ? orders : orders.reverse(), airStrikes, ferryOrders, airDrops,
      ...(plan.forceExit || chance(0.7) ? { exitBattle: plan.forceExit ? true : plan.quiet ? false : chance(0.2) } : {}),
      callbacks: [pick(['turns(2)', 'unit_destroyed(own)', { event: 'unit_destroyed', params: { side: 'enemy' } }, { event: 'unit_engaged', params: { unitId: pick(own) } },
        { event: 'infrastructure_destroyed', params: { targetType: 'urban' } }, { event: 'weather' }])],
      ...forbidden,
      // A commander that leaves the other side alone, while that side does the same, fires no shot and the battle goes quiet.
      ...(plan.quiet ? { holdAutomaticFireAgainst: sideCodesIn(wholePrompt).others } : chance(0.4) ? { holdAutomaticFireAgainst: pick([['none'], [], sideCodesIn(wholePrompt).others.slice(0, 1), ['q7']]) } : {}),
    };
  }

  let rounds = 0;
  return {
    reply(body) {
      const text = body.messages.map((message) => message.content ?? '').find((content) => content.includes('# Current Situation')) ?? '';
      rounds += 1;
      const calls = rounds === 1 && (body.tools ?? []).length > 0 && (plan.allTools || chance(0.8)) ? toolCalls(body, text) : [];
      if (calls.length > 0) {
        return { content: null, tool_calls: calls.map(([name, args], index) => ({ id: `call_${index}`, type: 'function', function: { name, arguments: JSON.stringify(args) } })) };
      }
      if (plan.unreadable || (rounds <= 2 && !plan.forceExit && chance(0.04))) return { content: 'I will hold the line. No JSON today.' };
      const json = JSON.stringify(envelope(body, text));
      return { content: pick([json, json, json, `Here is my plan.\n\`\`\`json\n${json}\n\`\`\``]) };
    },
  };
}

// ---- Playing a match ------------------------------------------------------------------------------------------------------------------

/** The facts of a resolved beat that the port compares: losses, dice, moves and the activity record. */
function beatFacts(result, pre) {
  const playback = result.tacticalResolutionPlayback ?? {};
  const lossRows = (rows) => (rows ?? []).map((unit) => [unit.id, unit.player, unit.h3Index]);
  const diceRows = (rolls) => (rolls ?? []).map((roll) => [roll.kind, roll.player, roll.unitType ?? roll.infrastructureType, roll.threshold, roll.face, roll.anchorH3Index]);
  const after = result.tacticalBattle ?? null;
  return {
    success: result.success === true, reason: result.success === true ? null : result.reason,
    dice: [diceRows(playback.airStrikeDiceRolls), diceRows(playback.rangedDiceRolls), diceRows(playback.meleeDiceRolls)],
    strikeLosses: lossRows(playback.airStrikeRemovedUnits), rangedLosses: lossRows(playback.rangedRemovedUnits), meleeLosses: lossRows(playback.meleeRemovedUnits),
    moves: [...(playback.humanMoves ?? []), ...(playback.opponentMoves ?? [])].map((row) => [row.unitId, row.fromH3Index, row.toH3Index, row.pathH3Indexes ?? null]),
    activity: after?.lastBeatActivity ?? null, quietStreak: after?.quietBeatStreak ?? null, endReason: after?.aiOnlyEndReason ?? null, beat: pre.tacticalTurnNumber,
  };
}

/** Counts of what the files must show, so that a run that misses one stops with an error. */
function createCoverage() {
  return { tools: new Map(), plain: new Map(), consults: 0, unreadable: 0, exitOnly: 0, exits: 0, forbidden: new Map(), clamped: 0, badTarget: 0, dropped: 0, bothExit: 0, endReasons: new Set(), talks: 0, noRecipients: 0, modelCalls: 0 };
}
const coverage = createCoverage();
const bump = (map, key) => map.set(key, (map.get(key) ?? 0) + 1);

/** Plays one match and returns its steps. */
async function playMatch(match, lines) {
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: MODEL, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = match.levels;
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-battle-ai-'));
  gameDb.openGameDatabaseAtPathForTests(path.join(folder, 't.sqlite'));
  const realLimit = gameConfigKv.readAiOnlyBeatLimit;
  try {
    gameDb.resetGameForNewMatch({
      gameMapId: match.mapId, gameSeed: match.seed, gameSize: 'small', fogOfWarEnabled: false, startMonth: match.startMonth,
      originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, aiOnlyBattles: match.aiOnly,
      ...(match.aiMessages === undefined ? {} : { aiMessages: match.aiMessages }), ...(match.allowances ? { sideAgreementOptions: match.allowances } : {}),
      seats: match.homes.map((home, index) => (match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home })),
    });
    clearStrategicPreviousHexMemory();
    session.endTacticalBattleSession();
    openRouter.saveKey('test-key');
    openRouter.setSelectedModel(MODEL);
    const random = mulberry32(match.seed);
    const groups = openRouter.TOOL_GROUP_REGISTRY.map((group) => group.id);
    const seats = all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id);
    const aiSeats = all("SELECT seat_id FROM seats WHERE kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
    pool.resetCommanderPool(gameDb.getSeatRoster());

    const opening = readTables();
    let stored = opening;
    const steps = [];
    const note = (step) => {
      const now = readTables();
      steps.push({ ...step, changes: changesBetween(stored, now) });
      stored = now;
    };
    let consults = 0;
    let transportCalls = 0;
    let currentBeat = 0;
    let spoken = [];
    let talkLimitDraws = [];
    const context = new AsyncLocalStorage();
    const turnOf = () => all('SELECT turn_number FROM turn_state')[0].turn_number;

    // ---- The talk. The seats talk at once in the game. Here one speaks after the other, which gives the same prompts, because nothing is stored before the round closes.
    let talkLine = Promise.resolve();
    let talks = 0;
    setCommanderTalkRunnerForTests((request) => {
      const turnToSpeak = talkLine.then(async () => {
        const number = talks;
        talks += 1;
        const parameters = PROFILES[number % PROFILES.length];
        capabilities.resetOpenRouterModelCapabilitiesForTests();
        if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
        const { addressableSeatIds, sideCodes } = readTalkPromptInput({ seatId: request.seatId, turnNumber: request.turnNumber, battle: request.battle });
        const row = { seat: request.seatId, battle: request.battle?.battleId ?? null, beat: request.battle?.tacticalTurnNumber ?? null, parameters, addressable: addressableSeatIds, codes: sideCodes };
        openRouter.setChatTransportOverrideForTests(async (payload) => {
          transportCalls += 1;
          const body = payload.body;
          row.prompt = body.messages.map((message) => [message.role, lines.add(message.content)]);
          row.request = lines.add(JSON.stringify({ ...body, messages: undefined }, null, 1));
          if (number % 13 === 12) { row.refused = true; return { ok: false, error: 'The service is out of order.' }; }
          row.reply = number % 11 === 10 ? 'I have nothing to say { today.'
            : request.battle ? battleTalkReply(random, body.messages[1].content) : pactReply(random, body.messages[1].content);
          return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message: { content: row.reply }, finish_reason: 'stop' }] }) };
        });
        const result = await openRouter.requestTalk({ seatId: request.seatId, modelId: MODEL, turnNumber: request.turnNumber, battle: request.battle, signal: request.signal });
        row.result = result;
        spoken.push(row);
        coverage.talks += 1;
        if (result.kind === 'silent' && result.reason === 'no_recipients') coverage.noRecipients += 1;
        return result;
      });
      talkLine = turnToSpeak.catch(() => undefined);
      return turnToSpeak;
    });
    /** Writes the talk that has finished since the last step. */
    const flushTalk = (extra = {}) => {
      if (spoken.length === 0) return;
      note({ step: 'talk', turn: turnOf(), mode: from('main/sideMessages/sideMessageModeGate').readSideMessageMode(), spoken, limitDraws: [...unseeded.draws], ...extra });
      spoken = [];
      unseeded.draws.length = 0;
    };

    // ---- The orders. One commander asks after the other, and each reads the match again, because the commanders before it have changed it.
    for (const name of ['evaluateMandatoryOverrides', 'evaluateSubscriptionEvents', 'evaluateTacticalMandatoryOverrides']) {
      if (typeof callbackEvaluation[name] !== 'function') throw new Error(`The reference has no ${name} to watch`);
      const original = callbackEvaluation[name].original ?? callbackEvaluation[name];
      callbackEvaluation[name] = (...args) => {
        const rows = original(...args);
        const store = context.getStore();
        if (store) store.fired[name] = rows;
        return rows;
      };
      callbackEvaluation[name].original = original;
    }
    let orderLine = Promise.resolve();
    const askOrders = (source) => (state, modelId, options) => {
      const turnToAsk = orderLine.then(async () => {
        flushTalk();
        const seat = options.seatId;
        const number = consults;
        consults += 1;
        const plan = planFor(match, number, currentBeat);
        const model = createBattleModel(random, plan);
        const exchanges = [];
        openRouter.setChatTransportOverrideForTests(async (payload) => {
          transportCalls += 1;
          const body = payload.body;
          const message = model.reply(body);
          exchanges.push({ body: JSON.parse(JSON.stringify(body)), message });
          return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message, finish_reason: message.tool_calls ? 'tool_calls' : 'stop' }] }) };
        });
        const parameters = PROFILES[number % PROFILES.length];
        capabilities.resetOpenRouterModelCapabilitiesForTests();
        if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
        const fired = context.getStore()?.fired ?? {};
        const answer = await openRouter.requestOrders(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), modelId, { ...options, usePrecomputation: false });
        const first = exchanges[0]?.body;
        coverage.consults += 1;
        if (plan.unreadable) coverage.unreadable += 1;
        if (plan.exitOnly) coverage.exitOnly += 1;
        for (const { message, body } of exchanges) {
          for (const call of message.tool_calls ?? []) bump(coverage.tools, call.function.name);
          if (message.content) {
            for (const field of ['assign_order', 'missileLaunches', 'agreementDecisions', 'memoryUpdates', 'campaignTarget', 'operations', 'posture', 'productionOrders']) if (message.content.includes(field)) bump(coverage.forbidden, field);
            if (message.content.includes('"exitBattle":true')) coverage.exits += 1;
          }
          void body;
        }
        note({
          step: 'consult', turn: turnOf(), beat: currentBeat, battle: options.tacticalAiBattle?.battleId ?? null, source, seat, plan: { number: plan.number, forceExit: plan.forceExit, exitOnly: plan.exitOnly, unreadable: plan.unreadable },
          groups, parameters, overrides: fired.evaluateTacticalMandatoryOverrides ?? fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents,
          ...(first ? {
            prompt: first.messages.map((message) => [message.role, lines.add(message.content)]),
            request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: exchanges.map(({ body, message }, index) => ({
              // The messages that this request added to the one before it.
              added: index === 0 ? [] : body.messages.slice(exchanges[index - 1].body.messages.length).map((row) => ({ ...row, content: row.content === null ? null : lines.add(row.content) })),
              toolChoice: body.tool_choice ?? null, offersTools: (body.tools ?? []).length > 0, hasFormat: body.response_format !== undefined,
              reply: message,
            })),
            answer: { ...answer, wallClockMs: undefined },
          } : { answer: { ...answer, wallClockMs: undefined } }),
        });
        return answer;
      });
      orderLine = turnToAsk.catch(() => undefined);
      return turnToAsk;
    };
    const askPlanning = askOrders('planning');
    const askAfterBeat = askOrders('afterBeat');

    // The pool's own runner, with the model call put through the same recorder.
    pool.setCommanderConsultRunnerForTests(async (request) => {
      const stored2 = gameDb.commanderModelId(request.seatId);
      const modelId = (stored2 === null ? openRouter.getSelectedModel() : stored2).trim();
      await speakAndAwaitTalkRound(request.talkRound, request.seatId, request.signal);
      const value = await context.run({ fired: {} }, () => askPlanning(null, modelId, {
        seatId: request.seatId, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), signal: request.signal, tacticalAiBattle: request.battle ?? undefined,
      }));
      if (!value.success) return emptyConsultOutcome({ errorMessage: value.error, modelId });
      if (value.absenceReason) return emptyConsultOutcome({ absenceReason: value.absenceReason, modelId });
      const prose = (text) => (text?.trim().length > 0 ? text.trim() : null);
      return {
        finished: true, timedOut: false, movementOrders: value.orders, rangedOrders: value.rangedAttacks ?? [], airStrikeOrders: value.airStrikes ?? [], ferryOrders: value.ferryOrders ?? [],
        airDropOrders: value.airDropOrders ?? [], embarkOrders: value.embarkOrders ?? [], missileLaunchOrders: value.missileLaunches ?? [], strategy: prose(value.strategy), propaganda: prose(value.propaganda),
        costUsd: 0, modelId, tacticalPlan: tacticalOpponentPlanFromRequestOrdersSuccess(value), errorMessage: null, absenceReason: null,
      };
    });

    // ---- The recorder around the reference's after-beat consultation, which reports only the last seat itself.
    const originalAfterBeat = afterResolutionModule.afterTacticalBeatResolution.original ?? afterResolutionModule.afterTacticalBeatResolution;
    const afterBeatResults = [];
    afterResolutionModule.afterTacticalBeatResolution = (state, battle, playback, deps, seatId) => context.run({ fired: {} }, async () => {
      const result = await originalAfterBeat(state, battle, playback, deps, seatId);
      const store = context.getStore();
      afterBeatResults.push({ seat: seatId, consulted: result.consulted, absenceReason: result.absenceReason ?? null, attached: result.attachTacticalOpponentPlanToIpc === true,
        overrides: store.fired.evaluateTacticalMandatoryOverrides ?? null, subscriptions: store.fired.evaluateSubscriptionEvents ?? null,
        plan: result.tacticalOpponentPlan ?? null });
      return result;
    });
    afterResolutionModule.afterTacticalBeatResolution.original = originalAfterBeat;

    const settle = async () => {
      await pool.waitForSeatsSettled(aiSeats, 10 * 60 * 1000);
      flushTalk();
    };

    // ---- Before the battle: one strategic talk, so that the commanders can agree on a pact.
    if (match.pact) {
      const round = openCommanderTalkRoundAt({ seatIds: aiSeats, theater: 'strategic', battle: null, turnNumber: 1, talkRoundTimeoutMs: 75000, schedule: () => ({ cancel: () => undefined }) });
      if (round === null) throw new Error('The pact talk did not open');
      const signal = new AbortController().signal;
      for (const seat of aiSeats) void round.speak(seat, signal);
      await round.whenClosed();
      flushTalk({ pact: true });
      const pact = all("SELECT * FROM side_agreements WHERE kind = 'non_aggression' AND status = 'active'");
      if (process.env.DEBUG_PACT) console.error(JSON.stringify(steps[steps.length - 1].spoken.map((row) => [row.seat, row.reply, row.result])), JSON.stringify(all('SELECT * FROM side_agreements')));
      if (pact.length === 0) throw new Error(`The commanders did not agree on a pact in ${match.name}`);
    }

    // ---- The battle.
    const pools = hexPools();
    const owners = match.owners === 'ai' ? [aiSeats[0], aiSeats[1]] : match.owners === 'neutral' ? [HUMAN, 'neutral'] : [HUMAN, aiSeats[0]];
    const hex = crowd(random, seats, pools, owners, match.types);
    gameDb.refreshFogOfWarIntelFromCurrentState();
    if (match.beatLimit !== undefined) gameConfigKv.readAiOnlyBeatLimit = () => match.beatLimit;
    const started = begin(hex);
    if (!started.success) throw new Error(`The battle of ${match.name} did not start: ${started.reason}`);
    let battle = started.battle;
    note({ step: 'start', turn: turnOf(), battle: battle.battleId, hex, parties: [battle.leadPartyId ?? null, battle.opposingPartyId ?? null] });
    const humanInBattle = battle.leadPartyId == null;
    let ended = null;
    for (let beat = 1; beat <= match.maxBeats; beat += 1) {
      currentBeat = beat;
      battle = active();
      if (beat === 1) {
        pool.startTacticalPlanning(battle);
      } else {
        afterBeatResults.length = 0;
      }
      await settle();
      const humanDraft = humanInBattle ? makeHumanDraft(random, battle) : null;
      const pre = active();
      const draftsBefore = listTacticalDrafts(pre.battleId).map((row) => ({ seat: row.seatId, plan: row.plan }));
      const payload = humanDraft === null ? { movementOrders: [] } : humanDraft;
      const { result, log } = captureRandomDraws(() => commitHumanTacticalDraftOrders(payload));
      const facts = beatFacts(result, pre);
      const draws = log.streams.map((stream, index) => ({ purpose: stream.purpose, seed: stream.seed, skippedDraws: stream.skippedDraws,
        draws: log.draws.filter(([at]) => at === index).map(([, value]) => value) }));
      note({ step: 'beat', turn: turnOf(), battle: pre.battleId, beat: pre.tacticalTurnNumber, human: humanDraft === null ? null : payload, drafts: draftsBefore, facts, draws });
      if (!result.success) throw new Error(`Beat ${beat} of ${match.name} failed: ${result.reason}`);
      const after = result.tacticalBattle;
      if (after.leadPartyId != null && after.aiOnlyEndReason != null) {
        ended = after.aiOnlyEndReason;
        coverage.endReasons.add(ended);
        break;
      }
      const annihilated = after.leadPartyId == null && getTacticalAnnihilationOutcome(after.subUnits) !== null;
      if (annihilated || beat === match.maxBeats) {
        ended = annihilated ? 'annihilation' : 'beats';
        break;
      }
      // After a beat the reference consults by policy, and a seat that has no decided plan then plans again in the background.
      currentBeat = beat + 1;
      const args = {
        useEventDrivenConsultation: true, aiPlanningRunEnabled: true, tacticalBattle: after, tacticalResolutionPlayback: result.tacticalResolutionPlayback,
        modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), hasKey: () => true, requestOrders: askAfterBeat, timeoutMs: 10 * 60 * 1000,
        errorLogMessage: 'The after-beat consultation failed',
      };
      afterBeatResults.length = 0;
      await runEventDrivenAfterTacticalBeatConsultation(args);
      flushTalk();
      note({ step: 'afterBeat', turn: turnOf(), battle: after.battleId, beat: after.tacticalTurnNumber, results: [...afterBeatResults] });
      pool.startTacticalPlanning(active());
    }
    if (ended === 'exit' && coverage.endReasons.has('exit')) coverage.bothExit += 1;
    const endedBattle = active();
    const mode = humanInBattle ? 'human' : 'plain';
    const returned = mode === 'human' ? session.endTacticalBattleSessionForHumanVoluntaryExitBailout() : session.endTacticalBattleSession();
    note({ step: 'end', turn: turnOf(), battle: endedBattle.battleId, reason: ended, mode, destroyed: returned.map((row) => Object.values(row)), model: transportCalls });
    if (match.noModel && transportCalls !== 0) throw new Error(`${match.name} called a model ${transportCalls} times`);
    return { match, opening, steps, transportCalls };
  } finally {
    gameConfigKv.readAiOnlyBeatLimit = realLimit;
    openRouter.setChatTransportOverrideForTests(null);
    setCommanderTalkRunnerForTests(null);
    pool.setCommanderConsultRunnerForTests(null);
    tacticalDrafts.clear();
    gameDb.closeGameDatabaseForTests();
    fs.rmSync(folder, { recursive: true, force: true });
  }
}

/** How the stand-in for a model plays. `idle` is the share of offered actions it leaves out, and `noise` scales its odd and bad rows. */
const BUSY = { idle: 0.3, noise: 1 };
const QUIET = { idle: 1, noise: 0, quiet: true };
const everyKind = (allowance) => Object.fromEntries(['non_aggression', 'ceasefire_in_place', 'no_entry_zone', 'joint_action', 'information_sharing'].map((kind) => [kind, allowance]));

const MATCHES = [
  // Two model-led sides that hold their fire against each other and give no order. Nothing happens, so the battle ends after three quiet beats. Messages are off.
  { name: 'duel', mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium'], kinds: ['ai', 'ai'], levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 8101,
    aiMessages: false, aiOnly: 'balanced', owners: 'ai', types: ['infantry', 'infantry', 'armor', 'naval', 'air'], style: QUIET, maxBeats: 12 },
  // Two of three sides agree on a pact before the battle, talk during it, and leave it together. Origin and terrain bonuses are High, weather is Default.
  { name: 'truce', mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa'], kinds: ['ai', 'ai', 'ai'], levels: ['high', 'high', 'low', 'low'], startMonth: 6, seed: 8102,
    aiOnly: 'balanced', allowances: everyKind('unlimited'), pact: true, owners: 'ai', types: ['infantry', 'infantry', 'armor', 'naval', 'air', 'missile'], style: BUSY, exitFrom: 2, maxBeats: 12 },
  // A human fights a model-led side. Messages are for the human only, so the model has nobody to write to.
  { name: 'player', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'], levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 8103,
    aiMessages: false, aiOnly: 'none', owners: 'player', types: ['infantry', 'infantry', 'armor', 'naval', 'air', 'missile'], style: BUSY, maxBeats: 6 },
  // A human fights a neutral garrison. No model is called.
  { name: 'neutral', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'], levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 8104,
    aiMessages: false, aiOnly: 'none', owners: 'neutral', types: ['infantry', 'infantry', 'armor', 'naval', 'air', 'missile'], style: BUSY, maxBeats: 4, noModel: true },
];

/** Writes one golden file and returns its manifest entry. */
function write(name, rows) {
  const text = rows.map((entry) => `${JSON.stringify({ args: entry })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

/** Stops the run when a file lacks something that the plan requires of it. */
function verifyCoverage(names) {
  if (names.length < MATCHES.length) return;
  const missing = [];
  for (const tool of ['plan_route', 'check_distance', 'get_map', 'rules', 'assess_unit', 'estimate_combat']) if ((coverage.tools.get(tool) ?? 0) < 2) missing.push(`tool ${tool}`);
  for (const field of ['assign_order', 'missileLaunches', 'agreementDecisions', 'memoryUpdates']) if ((coverage.forbidden.get(field) ?? 0) < 1) missing.push(`forbidden ${field}`);
  if (coverage.unreadable < 1) missing.push('an unreadable reply');
  if (coverage.exitOnly < 1) missing.push('an exit with no orders');
  if (!coverage.endReasons.has('exit')) missing.push('an end by exit');
  if (!coverage.endReasons.has('quiet')) missing.push('an end by quiet beats');
  if (coverage.noRecipients < 1) missing.push('a talk with no recipient');
  if (missing.length > 0) throw new Error(`The run lacks: ${missing.join(', ')}`);
}

async function main() {
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  const lines = createLineTable();
  const only = process.env.ONLY;
  const names = [];
  for (const match of MATCHES.filter((row) => !only || row.name === only)) {
    const started = Date.now();
    const { opening, steps } = await playMatch(match, lines);
    files[match.name] = write(match.name, [{ match, opening }, ...steps]);
    names.push(match.name);
    console.error(match.name, steps.length, 'steps', Date.now() - started, 'ms');
  }
  files.lines = write('lines', lines.lines);
  verifyCoverage(names);
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
  fs.rmSync(userData, { recursive: true, force: true });
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
