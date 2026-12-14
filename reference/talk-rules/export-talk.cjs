// Exports what the reference's AI commanders say to each other, what they agree on, and how that changes their orders.
// It is the sibling of ../ai-rules/export-ai.cjs, which plays with messages switched off.
// Run it in a compiled copy of the reference at its tag. It calls no model and needs no key or network.
// Usage: node export-talk.cjs <output folder>
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const Module = require('node:module');

delete process.env.AGENT_WARS_DISABLE_TALK;
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-user-'));
const loadModule = Module._load;
Module._load = function load(request, parent, isMain) {
  if (request === 'electron') return { app: { getPath: () => userData }, safeStorage: { isEncryptionAvailable: () => false } };
  return loadModule.call(this, request, parent, isMain);
};

const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const gameDb = from('main/gameDb');
const openRouter = from('main/openRouter/openRouter');
const capabilities = from('main/openRouter/openRouterModelCapabilities');
const callbackEvaluation = from('main/callbackEvaluation');
const { afterResolution } = from('main/openRouter/afterResolution');
const { gatherCommanderOrdersForReady } = from('main/openRouter/commanderReadyGather');
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { createSeededRng } = from('main/seededRng');
const { openCommanderTalkRoundAt, setCommanderTalkRunnerForTests } = from('main/openRouter/commanderPoolRounds');
const { readTalkPromptInput } = from('main/openRouter/talk/talkPromptInput');
const { readSideMessageMode } = from('main/sideMessages/sideMessageModeGate');
const { stageHumanSideMessage, cancelStagedHumanSideMessage, sendStagedHumanSideMessages } = from('main/sideMessages/humanSideMessages');
const { strategicStep } = from('shared/matchRecording');
const { validateMatchOptionsUpdate, writeMatchOptions } = from('main/gameDb/matchOptionsWrite');
const { enforceSideAgreementLimits } = from('main/sideAgreements/sideAgreementLimitEnforcement');

// The reference picks between new agreements that fit equally well with Math.random. A seeded source makes the files repeat, and the list keeps what it gave.
const unseeded = { draws: [] };
const unseededSource = createSeededRng(36);
Math.random = () => { const value = unseededSource(); unseeded.draws.push(value); return value; };

const output = process.argv[2];
const MODEL = 'test/model';
/** What the stand-in model is said to support, in turn: nothing known, an answer format, and no tools. */
const PROFILES = [null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], ['temperature']];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** The tables of the match file that a commander, a tool or a turn reads or changes. Secrets, times and the recorder's rows stay out. */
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

/** Reads the second table of the missile section, which lists the targets. */
function missileTargets(text) {
  const start = text.indexOf('| Target | Owner | City Cells |');
  return start < 0 ? [] : tableAfter(`## Targets\n${text.slice(start)}`, '## Targets');
}

/** Reads the agreements that a prompt lists. */
const agreementsIn = (text) => [...text.matchAll(/^- Agreement (\d+) with .*? \(([ah]\d)\): (\w+), turns (\d+) to (\d+), (\w+)/gm)]
  .map(([, id, code, kind, start, end, standing]) => ({ id: Number(id), code, kind, start: Number(start), end: Number(end), standing }));

const KINDS = ['non_aggression', 'ceasefire_in_place', 'no_entry_zone', 'joint_action', 'information_sharing'];
const SAYINGS = ['Hold your line and we hold ours.', 'We offer peace until the next season.', 'Your ships are too close to our ports.', 'Strike them from the east, we strike from the west.',
  'He said "never" and we believe him.', 'Two\nlines  and\ttabs.', 'Hidden\u200bmarks \u202eturn back.', 'Café, naïve, 東京, \u{1F6A2}.', `Long words: ${'on and on '.repeat(40)}`];

/** Writes one reply of the talk round: messages, stances and agreements, with odd and bad rows among them. */
function talkReply(random, text, codes) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const turn = Number(text.match(/# Diplomacy: turn (\d+)/)[1]);
  const sides = tableAfter(text, '## Sides');
  const own = sides.find((row) => row[0].endsWith('(you)'))[1];
  const others = sides.filter((row) => row[1] !== own && row[2] === 'Active').map((row) => row[1]);
  const messages = others.filter(() => chance(0.6)).map((to) => ({ to, text: pick(SAYINGS) }));
  if (chance(0.2)) messages.push(pick([{ to: own, text: 'To myself.' }, { to: 'q7', text: 'To nobody.' }, { to: others[0], text: ' \u200b ' }, { to: others[0], text: 'Again.' }, 'no object', { to: 7 }]));
  const stances = others.filter(() => chance(0.6)).map((toward) => ({ toward, stance: pick(['hostile', 'wary', 'neutral', 'cordial', 'friendly']),
    trust: pick([0, 1, 2, 3, 4, 2.5, 9, '3']), threat: pick([0, 1, 2, 3, 4, -1]), reason: pick(['They kept their word.', 'They broke it.', '']) }));
  if (chance(0.15)) stances.push(pick([{ toward: others[0], stance: 'jealous' }, { toward: own, stance: 'friendly' }, null]));
  const changes = agreementsIn(text).filter(() => chance(0.35)).map((row) => ({ id: chance(0.05) ? 9999 : row.id, with: row.code, kind: row.kind, terms: pick(['Keep to it.', 'Changed terms.']),
    zone: row.kind === 'no_entry_zone' ? [pick(codes) ?? 'ZZ'] : [], against: 'none', endTurn: row.end + pick([0, 1, 3]), status: pick(['active', 'active', 'proposed', 'ended', 'broken_by_them', 'broken_by_me']), intent: 'keep', reason: 'Reviewed.' }));
  const added = Array.from({ length: pick([0, 1, 2, 4]) }, () => {
    const partner = chance(0.95) ? pick(others) : pick([own, 'q7']);
    const kind = pick([KINDS[0], KINDS[0], ...KINDS, KINDS[3], 'marriage']);
    return { id: 0, with: partner, kind, terms: pick(['No attacks on each other.', 'NO ATTACKS ON EACH OTHER.', 'Share what we see.', '']),
      zone: kind === 'no_entry_zone' ? Array.from({ length: pick([1, 3, 8]) }, () => (chance(0.9) ? pick(codes) ?? 'ZZ' : 'ZZ')) : [],
      against: kind === 'joint_action' ? pick([...others, 'none']) : 'none', endTurn: turn + pick([-1, 0, 2, 5, 15]), status: chance(0.8) ? 'active' : pick(['proposed', 'ended']), intent: pick(['keep', 'opportunistic', 'plan_to_break']), reason: 'It suits us.' };
  });
  const json = JSON.stringify({ messages, stances, agreements: chance(0.5) ? [...changes, ...added] : [...added, ...changes] });
  return pick([json, json, json, `Here it is:\n\`\`\`json\n${json}\n\`\`\``]);
}

/** A stand-in for a model. It reads the briefing as a model would and answers with a mix of good, odd and bad rows. */
function createScriptedModel(random, style) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const codesIn = (text) => [...new Set([...text.matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((match) => match[1]))].filter((code) => /[A-Z]/.test(code));

  /** Asks each offered tool for something that the briefing names, and sometimes for nonsense. */
  function toolCalls(body, text) {
    const units = tableAfter(text, '## Unit Status and Threats').map((row) => row[0]);
    const codes = codesIn(text);
    const unit = () => (chance(0.1) ? 'x9-i9' : pick(units) ?? 'x9-i9');
    const code = () => (chance(0.08) ? 'ZZ' : pick(codes) ?? 'ZZ');
    const args = {
      plan_route: () => ({ unitId: unit(), destination: code(), ...(chance(0.4) ? { options: { avoidEnemies: chance(0.5), maxTurns: 1 + Math.floor(random() * 6) } } : {}) }),
      check_distance: () => ({ from: code(), to: code(), unitType: pick(['infantry', 'armor', 'naval', 'air']) }),
      get_map: () => ({ center: code(), ...(chance(0.7) ? { radius: Math.floor(random() * 10) } : {}) }),
      rules: () => ({ topic: pick(body.tools.find((tool) => tool.function.name === 'rules').function.parameters.properties.topic.enum) }),
      assess_unit: () => ({ unitId: unit(), ...(chance(0.5) ? { radius: 1 + Math.floor(random() * 6) } : {}) }),
      assess_hex: () => ({ position: code(), ...(chance(0.5) ? { forUnitType: pick(['infantry', 'armor', 'naval', 'air', 'missile']) } : {}) }),
      estimate_combat: () => ({ engagementType: pick(['ranged', 'melee']), attackers: chance(0.7) ? { units: [unit(), unit()] } : { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] },
        targetHex: code(), ...(chance(0.6) ? { defenders: { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] } } : {}) }),
      memory_read: () => pick([{ all: true }, { tier: 'persistent' }, { key: 'plan' }, {}]),
      query_orders: () => (chance(0.5) ? { all: true } : { unitId: unit() }),
      query_production: () => (chance(0.4) ? { all: true } : { hex: code() }),
      set_build_queue: () => ({ hex: code(), unitType: pick(['infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits']), count: pick([1, 2, 3, 0, 100]) }),
      query_mercenaries: () => (chance(0.5) ? {} : { hex: code() }),
      hire_mercenaries: () => pick([{ action: 'raise', hex: code(), unitType: pick(['infantry', 'armor']), count: 1 }, { action: 'cancel', orderId: 1 }, { action: 'rehire', unitId: unit() }]),
    };
    return (body.tools ?? []).filter(() => chance(0.75)).flatMap((tool) => Array.from({ length: chance(0.3) ? 2 : 1 }, () => [tool.function.name, args[tool.function.name]()]));
  }

  /** Writes one answer with every field that the reply format offers. */
  function envelope(body, text) {
    const turn = Number(text.match(/Current turn: (\d+)/)[1]);
    const orders = [];
    const airStrikes = [];
    const ferryOrders = [];
    const airDrops = [];
    const missileLaunches = [];
    const codes = codesIn(text);
    for (const [ids, action, hexes] of tableAfter(text, '### Best Options This Turn')) {
      const unitIds = ids.split(', ');
      const target = pick(hexes.split(', '));
      if (chance(style.idle)) continue;
      if (action === 'air strike') airStrikes.push({ unitIds, targetHexCode: target, targetType: pick(['units', 'urban', 'airport', 'seaport']) });
      else if (action === 'ferry') ferryOrders.push({ unitIds, destination: target });
      else if (action === 'air drop') airDrops.push({ unitIds, destination: target });
      else if (action.includes('ranged')) orders.push({ action: 'ranged_attack', unitIds, targetHexCode: target });
      else orders.push({ action: 'explicit_move', unitIds, destination: target });
    }
    for (const [target, , , , , , , missiles] of missileTargets(text)) {
      if (chance(0.15)) missileLaunches.push({ unitId: pick(missiles.split(', ')), targetHexCode: target });
    }
    for (const [unit, type, destination] of tableAfter(text, '### Units Without Standing Orders')) {
      const to = /^[A-Z0-9]{2}$/.test(destination ?? '') ? destination : pick(codes);
      const order = type === 'air' || type === 'missile' ? { type: 'hold_fire' } : pick([
        { type: 'march', destination: to }, { type: 'march', destination: to, engageEnRoute: true, avoidEnemies: chance(0.5) },
        { type: 'defend', defendHex: to }, { type: 'patrol', waypoints: [to, pick(codes)] }, { type: 'hold_fire' }]);
      if (chance(0.7)) orders.push({ action: 'assign_order', unitId: unit, order });
    }
    const roster = tableAfter(text, '## Unit Status and Threats');
    const ships = roster.filter((row) => row[1] === 'naval' || row[1] === 'air');
    for (const [unit, type, hex] of roster) {
      const ship = ships.find((row) => row[2] === hex);
      if (ship && (type === 'infantry' || type === 'armor') && chance(0.35 * style.noise)) orders.push({ action: 'embark', unitId: unit, navalUnitId: ship[0] });
      if (chance(0.08 * style.noise)) orders.push({ action: 'cancel_order', unitId: unit });
      if (chance(0.1 * style.noise)) orders.push({ action: 'explicit_move', unitId: unit, destination: pick(codes) });
      if (chance(0.05 * style.noise)) orders.push({ action: pick(['disembark', 'transport_move', 'dance']), unitId: unit, destination: pick(codes), navalUnitId: ships[0]?.[0] });
    }
    for (const [unit, , , campaign] of tableAfter(text, '### Campaign Orders')) {
      const to = campaign?.match(/\b([A-Z0-9]{2})\b(?!.*\b[A-Z0-9]{2}\b)/)?.[1];
      if (unit !== '—' && to && chance(0.8)) orders.push({ action: 'assign_order', unitId: unit, order: { type: 'march', destination: to } });
    }
    const queues = tableAfter(text, '### Controlled Hex Queues').filter(() => chance(0.5)).map(([hex, , , , , , types]) =>
      ({ action: 'set_build_queue', hex, unitType: chance(0.95) ? pick(types.split(', ')) : 'zeppelin', count: 1 + Math.floor(random() * 3) }));
    const raises = tableAfter(text, '### Raise Options').filter(() => chance(0.2))
      .map(([hex, , , , , , types]) => ({ action: 'raise_mercenaries', hex, unitType: chance(0.9) ? pick(types.split('; ')).split(' ')[0] : 'armor', count: 1 }));
    const rehires = tableAfter(text, '### Rehire Candidates').filter(() => chance(0.4)).map(([unitId]) => ({ action: 'rehire_mercenary', unitId }));
    const dismissals = tableAfter(text, '### Your Mercenaries').filter((row) => chance(0.15) || (turn === 1 && row[1] === 'naval')).map(([unitId]) => ({ action: 'dismiss_mercenary', unitId }));
    const options = tableAfter(text, '### Operation Options').map((row) => row[0]);
    const active = [...text.matchAll(/^- (campaign|[a-z0-9]+-op\d+): /gm)].map((match) => match[1]);
    const operations = chance(0.6 * style.noise) && options.length > 0 ? [{ action: 'launch', option: pick(options) }]
      : chance(0.25 * style.noise) && active.length > 0 ? [{ action: 'cancel', id: pick(active) }] : chance(0.2) ? [{ action: 'launch', objective: pick(codes), method: pick(['land', 'sea', 'air']) }] : [];
    const others = [...new Set([...text.matchAll(/\(([ah]\d)\)/g)].map((match) => match[1]))];
    const decisions = agreementsIn(text).filter(() => chance(0.5)).map((row) => ({ id: row.id, decision: pick(['keep', 'keep', 'break']), reason: pick(['It still suits us.', '']) }));
    if (chance(0.15)) decisions.push(pick([{ id: 9999, decision: 'keep', reason: 'x' }, { id: '1', decision: 'keep' }, { id: 1, decision: 'maybe' }]));
    return {
      strategy: `Turn ${turn}: take ${pick(codes)} and hold ${pick(codes)}.`,
      propaganda: `Day ${turn}. ${pick(['Our lines hold.', 'The enemy tires.', 'Forward!'])}`,
      orders: chance(0.5) ? orders : orders.reverse(), airStrikes, ferryOrders, airDrops, missileLaunches,
      callbacks: [pick(['turns(2)', 'unit_destroyed(own)', { event: 'turns', params: { n: 3 } }, { event: 'unit_arrived', params: { unitId: roster[0]?.[0] } }, { event: 'infrastructure_destroyed', params: { targetType: 'urban' } }, { event: 'weather' }])],
      memoryUpdates: [pick([{ action: 'write', key: 'plan', content: `Turn ${turn}: press on.`, tier: 'persistent' }, { action: 'write', key: `note_${turn}`, content: 'Seen.', tier: 'stored' }, { action: 'delete', key: 'plan' }, { action: 'write', key: 'bad key', content: 'x', tier: 'stored' }])],
      productionOrders: [...queues, ...raises, ...rehires, ...dismissals],
      ...(chance(0.2 * style.noise) ? { campaignTarget: pick([...codes, 'nowhere']) } : {}),
      operations,
      posture: pick(style.postures),
      ...(decisions.length > 0 || chance(0.1) ? { agreementDecisions: decisions } : {}),
      ...(chance(0.4) ? { holdAutomaticFireAgainst: pick([['none'], [], others.slice(0, 1), ['q7']]) } : {}),
    };
  }

  // A mute model never answers with JSON, so its consultation fails after the repair.
  const mute = chance(0.05);
  let rounds = 0;
  return {
    reply(body) {
      const text = body.messages.map((message) => message.content ?? '').find((content) => content.includes('# Current Situation')) ?? '';
      rounds += 1;
      const calls = rounds === 1 && (body.tools ?? []).length > 0 && chance(0.8) ? toolCalls(body, text) : [];
      if (calls.length > 0) {
        return { content: null, tool_calls: calls.map(([name, args], index) => ({ id: `call_${index}`, type: 'function', function: { name, arguments: JSON.stringify(args) } })) };
      }
      if (mute || (rounds <= 2 && chance(0.08))) return { content: 'I will hold the line. No JSON today.' };
      const json = JSON.stringify(envelope(body, text));
      return { content: pick([json, json, json, `Here is my plan.\n\`\`\`json\n${json}\n\`\`\``]) };
    },
  };
}

/** Gives each AI seat the ships, land units, missiles and credits that the match asks for, on its own ports and cities. */
function equip(match) {
  for (const { seat_id: seat } of all("SELECT seat_id FROM seats WHERE kind = 'ai' ORDER BY seat_order")) {
    const held = (column) => values(`SELECT c.h3_index FROM res_s_control c JOIN res_s_infrastructure i ON i.h3_index = c.h3_index
      WHERE c.controller_player_id = ? AND i.${column} > 0 ORDER BY c.h3_index`, [seat]).map(([cell]) => cell);
    const ports = held('seaport_count');
    const cities = held('urban_hex_count');
    for (const [unitType, count] of Object.entries(match.extra ?? {})) {
      const places = unitType === 'missile' ? cities : unitType === 'air' ? held('airport_count') : ports;
      for (let made = 0; made < count && places.length > 0; made += 1) {
        // The first three units of a kind share a port, so that a lift has a force to load.
        createStrategicUnit({ owner: seat, unitType, h3Index: places[Math.floor(made / 3) % places.length], turnNumber: 1, isMercenary: false });
      }
    }
    if (match.loadedMercenaryShip && ports.length > 0) {
      // A commander may not dismiss a mercenary ship that carries a unit.
      const ship = createStrategicUnit({ owner: seat, unitType: 'naval', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      const passenger = createStrategicUnit({ owner: seat, unitType: 'infantry', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, ship]);
    }
    if (match.credits) gameDbOps.run('INSERT OR REPLACE INTO res_s_treasury (player_id, credits) VALUES (?, ?)', [seat, match.credits]);
  }
  gameDb.refreshFogOfWarIntelFromCurrentState();
}

/** Plays one match and returns its steps: the consultations and the turns, in order. */
async function playMatch(match, lines) {
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: MODEL, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = match.levels;
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-'));
  gameDb.openGameDatabaseAtPathForTests(path.join(folder, 't.sqlite'));
  try {
    gameDb.resetGameForNewMatch({
      gameMapId: match.mapId, gameSeed: match.seed, gameSize: match.size, fogOfWarEnabled: match.fog, startMonth: match.startMonth,
      originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, aiOnlyBattles: match.battles ?? 'none', turnLimit: match.turnLimit,
      ...(match.aiMessages === undefined ? {} : { aiMessages: match.aiMessages }), ...(match.allowances ? { sideAgreementOptions: match.allowances } : {}),
      ...(match.turnLimit ? { victoryRule: 'most_city_hexes_at_turn_limit' } : {}),
      seats: match.homes.map((home, index) => (match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home })),
    });
    openRouter.saveKey('test-key');
    openRouter.setSelectedModel(MODEL);
    const random = createSeededRng(match.seed);
    const groups = openRouter.TOOL_GROUP_REGISTRY.map((group) => group.id);
    equip(match);
    const opening = readTables();
    let stored = opening;
    const steps = [];
    const note = (step) => {
      const now = readTables();
      steps.push({ ...step, changes: changesBetween(stored, now) });
      stored = now;
    };
    let consults = 0;
    let talks = 0;
    const codesBySeat = new Map();
    let last = { success: true };
    for (let turn = 1; turn <= match.turns; turn += 1) {
      if (match.coup?.turn === turn + 1) {
        // The side that falls next turn plays one turn without a unit, because a commander without units is still consulted.
        gameDbOps.run('DELETE FROM unit_transport_assignments WHERE land_unit_id IN (SELECT id FROM units WHERE player = ?)', [match.coup.from]);
        gameDbOps.run('DELETE FROM units WHERE player = ?', [match.coup.from]);
        note({ step: 'losses', turn });
      }
      const change = match.options?.[turn];
      if (change) {
        // The player changes the options while the turn is planned, before any commander is asked.
        const current = gameDb.getGameState();
        const stored = Object.fromEntries(all("SELECT key, value FROM game_config WHERE key IN ('sight_cues', 'ai_messages', 'side_agreement_options')").map((row) => [row.key, row.value]));
        const checked = validateMatchOptionsUpdate({ victoryRule: match.turnLimit ? 'most_city_hexes_at_turn_limit' : 'last_side_standing', turnLimit: match.turnLimit ?? null, aiOnlyBattles: 'none', aiOnlyBeatLimit: null,
          sightCues: stored.sight_cues === '1', aiMessages: change.aiMessages ?? stored.ai_messages === '1', originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel,
          sideAgreementOptions: { ...JSON.parse(stored.side_agreement_options), ...change.allowances } }, current.turnNumber);
        if (!checked.ok) throw new Error(checked.reason);
        writeMatchOptions(checked.update);
        enforceSideAgreementLimits({ cause: 'options_changed' });
        note({ step: 'options', turn, change });
      }
      const active = () => all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
      const seats = active();
      const mode = readSideMessageMode();
      const spoken = new Map();
      let line = Promise.resolve();
      // The seats talk at once in the game. Here one speaks after the other, which gives the same prompts, because nothing is stored before the round closes.
      setCommanderTalkRunnerForTests((request) => {
        const turnToSpeak = line.then(async () => {
          const number = talks;
          talks += 1;
          const parameters = PROFILES[number % PROFILES.length];
          capabilities.resetOpenRouterModelCapabilitiesForTests();
          if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
          const { addressableSeatIds } = readTalkPromptInput({ seatId: request.seatId, turnNumber: turn, battle: null });
          const row = { seat: request.seatId, parameters, addressable: addressableSeatIds };
          openRouter.setChatTransportOverrideForTests(async (payload) => {
            const body = payload.body;
            row.prompt = body.messages.map((message) => [message.role, lines.add(message.content)]);
            row.request = lines.add(JSON.stringify({ ...body, messages: undefined }, null, 1));
            if (number % 13 === 12) { row.refused = true; return { ok: false, error: 'The service is out of order.' }; }
            row.reply = number % 11 === 10 ? 'I have nothing to say { today.' : talkReply(random, body.messages[1].content, codesBySeat.get(request.seatId) ?? []);
            return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message: { content: row.reply }, finish_reason: 'stop' }] }) };
          });
          const result = await openRouter.requestTalk({ seatId: request.seatId, modelId: MODEL, turnNumber: turn, battle: null, signal: request.signal });
          row.result = result;
          spoken.set(request.seatId, row);
          return result;
        });
        line = turnToSpeak.catch(() => undefined);
        return turnToSpeak;
      });
      const round = openCommanderTalkRoundAt({ seatIds: seats, theater: 'strategic', battle: null, turnNumber: turn, talkRoundTimeoutMs: 75000, schedule: () => ({ cancel: () => undefined }) });
      const runs = seats.map((seat) => {
        // The caller adds the campaign and operation events to this list later, so it is written out only at the end.
        const fired = {};
        for (const name of ['evaluateMandatoryOverrides', 'evaluateSubscriptionEvents']) {
          const original = callbackEvaluation[name].original ?? callbackEvaluation[name];
          callbackEvaluation[name] = (...args) => { const rows = original(...args); fired[name] = rows; return rows; };
          callbackEvaluation[name].original = original;
        }
        const run = { seat, fired, answer: null, exchanges: [], about: {} };
        run.mayOrder = new Promise((resolve) => { run.release = resolve; });
        run.done = afterResolution(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), last, {
          modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), hasKey: () => true, talkRound: round,
          requestOrders: async (_state, modelId, options) => {
            await run.mayOrder;
            const model = createScriptedModel(random, match.style);
            openRouter.setChatTransportOverrideForTests(async (payload) => {
              const body = payload.body;
              const message = model.reply(body);
              run.exchanges.push({ body: JSON.parse(JSON.stringify(body)), message });
              return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message, finish_reason: message.tool_calls ? 'tool_calls' : 'stop' }] }) };
            });
            const number = consults;
            consults += 1;
            const parameters = PROFILES[number % PROFILES.length];
            capabilities.resetOpenRouterModelCapabilitiesForTests();
            if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
            run.about = { groups, usePrecomputation: true, parameters };
            // Read again, because the commanders before this one have changed the match since the round opened.
            run.answer = await openRouter.requestOrders(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), modelId, options);
            return run.answer;
          },
        }, seat);
        return run;
      });
      unseeded.draws.length = 0;
      if (round) await round.whenClosed();
      note({ step: 'talk', turn, mode, spoken: seats.flatMap((seat) => (spoken.has(seat) ? [spoken.get(seat)] : [])), limitDraws: [...unseeded.draws],
        evaluations: runs.map(({ seat, fired }) => ({ seat, overrides: fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents })) });
      for (const run of runs) {
        run.release();
        const result = await run.done;
        const first = run.exchanges[0]?.body;
        if (first) codesBySeat.set(run.seat, [...new Set([...first.messages.map((message) => message.content).join('\n').matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((found) => found[1]))].filter((code) => /[A-Z]/.test(code)));
        note({
          step: 'consult', turn, seat: run.seat, consulted: result.consulted, ...run.about,
          ...(first ? {
            prompt: first.messages.map((message) => [message.role, lines.add(message.content)]),
            request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: run.exchanges.map(({ body, message }, index) => ({
              // The messages that this request added to the one before it.
              added: index === 0 ? [] : body.messages.slice(run.exchanges[index - 1].body.messages.length).map((row) => ({ ...row, content: row.content === null ? null : lines.add(row.content) })),
              toolChoice: body.tool_choice ?? null, offersTools: (body.tools ?? []).length > 0, hasFormat: body.response_format !== undefined,
              reply: message,
            })),
            answer: { ...run.answer, wallClockMs: undefined },
          } : {}),
        });
      }
      if (match.coup?.turn === turn) {
        // One side loses its units and every hex it holds, so that the turn knocks it out.
        gameDbOps.run('DELETE FROM unit_transport_assignments WHERE land_unit_id IN (SELECT id FROM units WHERE player = ?)', [match.coup.from]);
        gameDbOps.run('DELETE FROM units WHERE player = ?', [match.coup.from]);
        gameDbOps.run('DELETE FROM res_s_hire_orders WHERE player_id = ?', [match.coup.from]);
        gameDbOps.run('UPDATE res_s_control SET controller_player_id = ? WHERE controller_player_id = ?', [match.coup.to, match.coup.from]);
        note({ step: 'coup', turn });
      }
      const humans = all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'human'").map((row) => row.seat_id);
      for (const seat of humans) {
        const state = gameDb.getGameState();
        const moves = state.units.filter((unit) => unit.player === seat && ['infantry', 'armor', 'naval'].includes(unit.unitType) && random() < 0.6).flatMap((unit) => {
          const to = getValidDestinations(unit, state).filter((cell) => cell !== unit.h3Index).sort(byText);
          return to.length > 0 ? [{ unitId: unit.id, toH3Index: to[Math.floor(random() * to.length)] }] : [];
        });
        const submitted = submitOrders({ movementOrders: moves });
        if (!submitted.success) throw new Error(`The reference refused the human moves: ${submitted.reason}`);
      }
      const humanMoves = values('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY unit_id');
      const orders = await gatherCommanderOrdersForReady({ useEventDriven: true, turnNumber: turn, aiPlanningRunEnabled: true, hasKey: true,
        getGameStateForPlayer: (seat) => gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }) });
      note({ step: 'gather', turn, orders: [...orders], humanMoves });
      if (humans.length > 0) {
        // The player writes, changes and takes back messages, and Ready sends what is left.
        const actions = [...all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id), 'opponent9'].filter(() => random() < 0.6).flatMap((to) => {
          const text = SAYINGS[Math.floor(random() * SAYINGS.length)];
          const rows = [{ action: 'stage', to, text: random() < 0.1 ? ' \n ' : text, result: null }];
          if (random() < 0.2) rows.push({ action: 'stage', to, text: 'On second thought, no.', result: null });
          if (random() < 0.15) rows.push({ action: 'cancel', to });
          return rows;
        });
        for (const row of actions) {
          if (row.action === 'stage') row.result = stageHumanSideMessage(row.to, row.text);
          else cancelStagedHumanSideMessage(row.to);
        }
        note({ step: 'drafts', turn, seat: humans[0], actions });
        note({ step: 'send', turn, seat: humans[0], sent: sendStagedHumanSideMessages(strategicStep(turn)) });
      }
      const logs = [];
      const run = (action) => {
        const { result, log } = captureRandomDraws(action);
        logs.push(log);
        if (!result.success) throw new Error(`Turn ${turn} failed: ${result.reason}`);
        return result;
      };
      last = run(() => ready(orders));
      const draws = () => logs.flatMap((log) => log.streams.map((stream, index) => [stream.purpose, stream.seed, log.draws.filter(([at]) => at === index).map(([, value]) => value)]));
      if (last.awaitingMeleeDecision) {
        const { meleeDecisionToken } = last;
        last = run(() => resolveMeleeIntercept({ decision: 'ignore', meleeDecisionToken }));
      }
      note({ step: 'turn', turn, draws: draws(), facts: { combatants: last.combatParticipantUnitIdsBySeat ?? {}, removed: last.removedUnitIds ?? [], removedBySeat: last.removedUnitIdsBySeat ?? {},
        destroyed: last.infrastructureDestroyedEvents ?? [], marched: last.hadStrategicMarchResolutionBySeat ?? {} } });
      if (last.gameOver || active().length === 0) break;
    }
    return { match, opening, steps };
  } finally {
    openRouter.setChatTransportOverrideForTests(null);
    setCommanderTalkRunnerForTests(null);
    gameDb.closeGameDatabaseForTests();
    fs.rmSync(folder, { recursive: true, force: true });
  }
}

/** How the stand-in for a model plays. `idle` is the share of offered actions it leaves out, and `noise` scales its odd and bad rows. */
const BUSY = { postures: ['overland', 'maritime', 'strangle', 'blitz', 'blitz', 'siege'], idle: 0.45, noise: 1 };

/** Every kind of agreement with one allowance. */
const everyKind = (allowance) => Object.fromEntries(KINDS.map((kind) => [kind, allowance]));

const MATCHES = [
  // The default options, then messages between commanders switched off, and on again.
  { name: 'concert', mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany', 'southern_eastern_germany_austria_switzerland'], kinds: ['ai', 'ai', 'ai', 'ai'],
    size: 'small', fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 7101, turns: 11, style: BUSY, options: { 7: { aiMessages: false }, 9: { aiMessages: true } } },
  // One player. Each kind has its own allowance, and the options change twice.
  { name: 'player', mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa', 'Western Europe'], kinds: ['human', 'ai', 'ai', 'ai'],
    size: 'small', fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 4, seed: 7102, turns: 10, style: BUSY,
    allowances: { non_aggression: 'exclusive', ceasefire_in_place: 'limited', no_entry_zone: 'unlimited', joint_action: 'exclusive', information_sharing: 'off' },
    options: { 5: { aiMessages: false }, 7: { aiMessages: true, allowances: { non_aggression: 'unlimited', no_entry_zone: 'exclusive' } } } },
  // Every side may agree with every other, until the options are tightened and one of them falls.
  { name: 'fall', mapId: 'caribbean', homes: ['puerto_rico_leeward_islands', 'hispaniola', 'cuba_jamaica_bahamas'], kinds: ['ai', 'ai', 'ai'],
    size: 'small', fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 9, seed: 7103, turns: 10, style: BUSY, allowances: everyKind('unlimited'),
    options: { 4: { allowances: { ceasefire_in_place: 'exclusive', joint_action: 'limited' } }, 6: { allowances: { non_aggression: 'exclusive', information_sharing: 'off' } } }, coup: { turn: 7, from: 'opponent3', to: 'opponent2' } },
  // Two sides and the default options, which offer no agreement. Messages between commanders are off from the start.
  { name: 'duel', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'],
    size: 'small', fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 1, seed: 7104, turns: 5, turnLimit: 30, style: BUSY, options: { 3: { aiMessages: false } } },
];

/** Writes one golden file and returns its manifest entry. */
function write(name, rows) {
  const text = rows.map((entry) => `${JSON.stringify({ args: entry })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

async function main() {
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  const lines = createLineTable();
  const only = process.env.ONLY;
  for (const match of MATCHES.filter((row) => !only || row.name === only)) {
    const started = Date.now();
    const { opening, steps } = await playMatch(match, lines);
    files[match.name] = write(match.name, [{ match, opening }, ...steps]);
    console.error(match.name, steps.length, 'steps', Date.now() - started, 'ms');
  }
  files.lines = write('lines', lines.lines);
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
  fs.rmSync(userData, { recursive: true, force: true });
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
