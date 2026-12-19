// Exports whole matches of the reference's AI commanders with tactical battles between their strategic turns: consultations, talks, turns and battles in the order that a player's game plays them.
// It is the sibling of ../talk-rules/export-talk.cjs (strategic turns and talks) and ../battle-ai/export-battle-ai.cjs (one battle), and uses the stand-ins of battle-match-support.cjs beside it.
// Run it in a compiled copy of the reference at its tag, with both files copied in. It calls no model and needs no key or network.
// Usage: node export-battle-match.cjs <output folder>
//
// The order of one turn that has a battle, read at v3.10.3:
//  1. `ready` returns `awaitingMeleeDecision`: with `aiOnlyBattleH3Index` in an observed match, or with the candidates for a human (src/main/gameActions/readyStrategicResolutionPipeline.ts).
//  2. `resolveMeleeIntercept({ decision: 'fight', selectedH3Index, meleeDecisionToken })` finishes the turn without that hex's melee and returns `tacticalAutoStartH3Index` (meleeInterceptStrategicResolve.ts).
//  3. The battle starts (src/renderer/gameplay/readyHandler.ts, src/main/tacticalBattle/tacticalBattleSession.ts).
//  4. The strategic talk and consultations of the new turn run while the battle is open and before its first beat (src/main/ipc/deferredResolutionPlaybackConsult.ts).
//  5. The battle's own talk and consultations, then its beats, until it ends (startTacticalOpponentPlanAfterStrategicConsult in src/renderer/openRouter/openRouterControls.ts).
// SWAP=1 plans the battle's first beat (step 5, up to its first beat) before the strategic round of step 4, for the check that only the callbacks of the battle's parties differ.
// ONLY=<match name> limits the run to one match. It is not used for the committed files.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const Module = require('node:module');
const { AsyncLocalStorage } = require('node:async_hooks');
const support = require('./battle-match-support.cjs');

delete process.env.AGENT_WARS_DISABLE_TALK;
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-battle-match-user-'));
const loadModule = Module._load;
Module._load = function load(request, parent, isMain) {
  if (request === 'electron') return { app: { getPath: () => userData }, safeStorage: { isEncryptionAvailable: () => false } };
  return loadModule.call(this, request, parent, isMain);
};

const from = (file) => require(path.join(process.cwd(), 'dist', file));
from('main/gameMap/regionPackExtract').setRegionPackUserDataRootForTests(userData);
const { gameDbOps } = from('main/gameDb/dbConnection');
const gameDb = from('main/gameDb');
const openRouter = from('main/openRouter/openRouter');
const capabilities = from('main/openRouter/openRouterModelCapabilities');
const callbackEvaluation = from('main/callbackEvaluation');
const afterResolutionModule = from('main/openRouter/afterResolution');
const { gatherCommanderOrdersForReady } = from('main/openRouter/commanderReadyGather');
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const pool = from('main/openRouter/commanderPool');
const { emptyConsultOutcome } = from('main/openRouter/commanderPoolSupport');
const { tacticalDrafts, listTacticalDrafts } = from('main/openRouter/tacticalDraftStore');
const { speakAndAwaitTalkRound } = from('main/openRouter/talk/talkRound');
const { openCommanderTalkRoundAt, setCommanderTalkRunnerForTests } = from('main/openRouter/commanderPoolRounds');
const { readTalkPromptInput } = from('main/openRouter/talk/talkPromptInput');
const { readSideMessageMode } = from('main/sideMessages/sideMessageModeGate');
const { runEventDrivenAfterTacticalBeatConsultation } = from('main/ipc/readyIpcResolutionMapping');
const { tacticalOpponentPlanFromRequestOrdersSuccess } = from('shared/ipc/tacticalOpponentPlanMerge');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { createSeededRng } = from('main/seededRng');
const session = from('main/tacticalBattle/tacticalBattleSession');
const { commitHumanTacticalDraftOrders } = from('main/gameActions/humanTacticalDraftCommit');
const { tacticalComputeMovementOrderOutcomeForPlayer } = from('main/tacticalBattle/tacticalSnapshotGuards');
const { tacticalAirDropRefusal } = from('main/tacticalBattle/tacticalAirDrop');
const { validateGroupRangedTarget, validateGroupAirStrikeTarget } = from('main/gameActions/strategicOrderValidation');
const { clearStrategicPreviousHexMemory } = from('main/strategicUnitPreviousHex');
const { getTacticalAnnihilationOutcome } = from('shared/tacticalAnnihilation');
const gameConfigKv = from('main/gameDb/gameConfigKv');
const { gridDistance } = require(path.join(process.cwd(), 'node_modules', 'h3-js'));
const { byText, PROFILES, TABLES, changesBetween, createLineTable, tableAfter, talkReply, createScriptedModel, mulberry32, picker, battleTalkReply, planFor, createBattleModel } = support;

// The reference picks between new agreements that fit equally well with Math.random. A seeded source makes the files repeat, and the list keeps what it gave.
const unseeded = { draws: [] };
const unseededSource = createSeededRng(38);
Math.random = () => { const value = unseededSource(); unseeded.draws.push(value); return value; };

const output = process.argv[2];
const MODEL = 'test/model';
const HUMAN = 'human';
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));

/** Reads every table as rows with their column names, so that a schema difference shows in the file. */
const readTables = () => Object.fromEntries(Object.entries(TABLES).map(([name, sql]) => [name, all(sql)]));

/** The grid distance, which h3-js refuses for far cells and around pentagons. Such a pair counts as very far. */
const cellDistance = (left, right) => {
  try {
    return gridDistance(left, right);
  } catch {
    return 9999;
  }
};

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

/** How the stand-ins play. `idle` is the share of offered actions that a model leaves out, and `noise` scales its odd and bad rows. */
const STRATEGIC = { postures: ['overland', 'maritime', 'strangle', 'blitz', 'blitz', 'siege'], idle: 0.45, noise: 1 };
const BUSY = { idle: 0.3, noise: 1 };
const QUIET = { idle: 1, noise: 0, quiet: true };

/** Moves land units of one side onto a hex that holds land units of another, so that the next Ready has a contest there. Returns the ids that must not march away. */
function meet(random, [first, second], count) {
  const free = (seat) => all(`SELECT id, h3_index FROM units WHERE player = ? AND unit_type IN ('infantry', 'armor')
    AND id NOT IN (SELECT land_unit_id FROM unit_transport_assignments) ORDER BY id`, [seat]);
  const hosts = free(first);
  const arrivals = free(second).slice(0, count);
  if (hosts.length === 0 || arrivals.length === 0) return null;
  const hex = hosts[Math.floor(random() * hosts.length)].h3_index;
  for (const unit of arrivals) gameDbOps.run('UPDATE units SET h3_index = ? WHERE id = ?', [hex, unit.id]);
  const held = values('SELECT id FROM units WHERE h3_index = ? AND player = ? ORDER BY id', [hex, first]).map(([id]) => id);
  const ids = [...held, ...arrivals.map((unit) => unit.id)];
  for (const id of ids) gameDbOps.run('DELETE FROM standing_orders WHERE unit_id = ?', [id]);
  gameDb.refreshFogOfWarIntelFromCurrentState();
  return { hex, first, second, ids };
}

/** Counts of what the files must show. The rest is read from the steps by verifyCoverage. */
const coverage = { battles: 0, endReasons: new Set(), human: 0 };

/** Plays one match and returns its steps: the talks, consultations and turns with the battles between them, in order. */
async function playMatch(match, lines) {
  const swap = process.env.SWAP === '1';
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: MODEL, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = match.levels;
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-battle-match-'));
  gameDb.openGameDatabaseAtPathForTests(path.join(folder, 't.sqlite'));
  const realLimit = gameConfigKv.readAiOnlyBeatLimit;
  try {
    gameDb.resetGameForNewMatch({
      gameMapId: match.mapId, gameSeed: match.seed, gameSize: 'small', fogOfWarEnabled: match.fog, startMonth: match.startMonth,
      originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, aiOnlyBattles: match.battles,
      seats: match.homes.map((home, index) => (match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home })),
    });
    clearStrategicPreviousHexMemory();
    session.endTacticalBattleSession();
    openRouter.saveKey('test-key');
    openRouter.setSelectedModel(MODEL);
    const random = createSeededRng(match.seed);
    const battleRandom = mulberry32(match.seed);
    const groups = openRouter.TOOL_GROUP_REGISTRY.map((group) => group.id);
    const seatIds = all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id);
    const aiSeats = all("SELECT seat_id FROM seats WHERE kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
    pool.resetCommanderPool(gameDb.getSeatRoster());
    if (match.beatLimit !== undefined) gameConfigKv.readAiOnlyBeatLimit = () => match.beatLimit;

    const opening = readTables();
    let stored = opening;
    const steps = [];
    const note = (step) => {
      const now = readTables();
      steps.push({ ...step, changes: changesBetween(stored, now) });
      stored = now;
    };
    let consults = 0;
    let battleConsults = 0;
    let talks = 0;
    let currentBeat = 0;
    let spoken = [];
    let open = null;
    const codesBySeat = new Map();
    const context = new AsyncLocalStorage();
    const turnOf = () => all('SELECT turn_number FROM turn_state')[0].turn_number;
    const profile = (number) => {
      const parameters = PROFILES[number % PROFILES.length];
      capabilities.resetOpenRouterModelCapabilitiesForTests();
      if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
      return parameters;
    };
    const reply = (body, message) => ({ ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message, finish_reason: message.tool_calls ? 'tool_calls' : 'stop' }] }) });
    /** Writes each exchange of a consultation: what a request added to the one before it, and the model's reply. */
    const exchangesOf = (exchanges) => exchanges.map(({ body, message }, index) => ({
      added: index === 0 ? [] : body.messages.slice(exchanges[index - 1].body.messages.length).map((row) => ({ ...row, content: row.content === null ? null : lines.add(row.content) })),
      toolChoice: body.tool_choice ?? null, offersTools: (body.tools ?? []).length > 0, hasFormat: body.response_format !== undefined, reply: message,
    }));

    // The seats talk at once in the game. Here one speaks after the other, which gives the same prompts, because nothing is stored before the round closes.
    let talkLine = Promise.resolve();
    setCommanderTalkRunnerForTests((request) => {
      const turnToSpeak = talkLine.then(async () => {
        const number = talks;
        talks += 1;
        const parameters = profile(number);
        const { addressableSeatIds, sideCodes } = readTalkPromptInput({ seatId: request.seatId, turnNumber: request.turnNumber, battle: request.battle });
        const row = { seat: request.seatId, battle: request.battle?.battleId ?? null, beat: request.battle?.tacticalTurnNumber ?? null, parameters, addressable: addressableSeatIds, codes: sideCodes };
        openRouter.setChatTransportOverrideForTests(async (payload) => {
          const body = payload.body;
          row.prompt = body.messages.map((message) => [message.role, lines.add(message.content)]);
          row.request = lines.add(JSON.stringify({ ...body, messages: undefined }, null, 1));
          if (number % 13 === 12) { row.refused = true; return { ok: false, error: 'The service is out of order.' }; }
          row.reply = number % 11 === 10 ? 'I have nothing to say { today.'
            : request.battle ? battleTalkReply(battleRandom, body.messages[1].content) : talkReply(random, body.messages[1].content, codesBySeat.get(request.seatId) ?? []);
          return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message: { content: row.reply }, finish_reason: 'stop' }] }) };
        });
        const result = await openRouter.requestTalk({ seatId: request.seatId, modelId: MODEL, turnNumber: request.turnNumber, battle: request.battle, signal: request.signal });
        row.result = result;
        spoken.push(row);
        return result;
      });
      talkLine = turnToSpeak.catch(() => undefined);
      return turnToSpeak;
    });
    /** Writes the talk that has finished since the last step. */
    const flushTalk = (extra = {}) => {
      if (spoken.length === 0) return;
      note({ step: 'talk', turn: turnOf(), battle: open?.battleId ?? null, mode: readSideMessageMode(), spoken, limitDraws: [...unseeded.draws], ...extra });
      spoken = [];
      unseeded.draws.length = 0;
    };

    // What fired in a consultation is read from the store of the call that made it, because the commanders run side by side.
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

    // ---- The commanders' orders inside a battle. One commander asks after the other, and each reads the match again, because the commanders before it have changed it.
    let orderLine = Promise.resolve();
    const askOrders = (source) => (state, modelId, options) => {
      const turnToAsk = orderLine.then(async () => {
        flushTalk();
        const number = battleConsults;
        battleConsults += 1;
        const plan = planFor({ ...open.match }, number, currentBeat);
        const model = createBattleModel(battleRandom, plan);
        const exchanges = [];
        openRouter.setChatTransportOverrideForTests(async (payload) => {
          const message = model.reply(payload.body);
          exchanges.push({ body: JSON.parse(JSON.stringify(payload.body)), message });
          return reply(payload.body, message);
        });
        const parameters = profile(number);
        const fired = context.getStore()?.fired ?? {};
        const answer = await openRouter.requestOrders(gameDb.getGameStateForPlayer(options.seatId, { maskUnexploredTerrain: false }), modelId, { ...options, usePrecomputation: false });
        const first = exchanges[0]?.body;
        note({
          step: 'consult', turn: turnOf(), beat: currentBeat, battle: options.tacticalAiBattle?.battleId ?? null, source, seat: options.seatId,
          plan: { number: plan.number, forceExit: plan.forceExit, exitOnly: plan.exitOnly, unreadable: plan.unreadable },
          groups, parameters, overrides: fired.evaluateTacticalMandatoryOverrides ?? fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents,
          ...(first ? { prompt: first.messages.map((message) => [message.role, lines.add(message.content)]), request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: exchangesOf(exchanges), answer: { ...answer, wallClockMs: undefined } } : { answer: { ...answer, wallClockMs: undefined } }),
        });
        return answer;
      });
      orderLine = turnToAsk.catch(() => undefined);
      return turnToAsk;
    };
    const askPlanning = askOrders('planning');
    const askAfterBeat = askOrders('afterBeat');
    pool.setCommanderConsultRunnerForTests(async (request) => {
      const storedModel = gameDb.commanderModelId(request.seatId);
      const modelId = (storedModel === null ? openRouter.getSelectedModel() : storedModel).trim();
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
    // The reference's after-beat consultation reports only the last seat itself, so each seat's result is recorded here.
    const originalAfterBeat = afterResolutionModule.afterTacticalBeatResolution.original ?? afterResolutionModule.afterTacticalBeatResolution;
    const afterBeatResults = [];
    afterResolutionModule.afterTacticalBeatResolution = (state, battle, playback, deps, seatId) => context.run({ fired: {} }, async () => {
      const result = await originalAfterBeat(state, battle, playback, deps, seatId);
      const { fired } = context.getStore();
      afterBeatResults.push({ seat: seatId, consulted: result.consulted, absenceReason: result.absenceReason ?? null, attached: result.attachTacticalOpponentPlanToIpc === true,
        overrides: fired.evaluateTacticalMandatoryOverrides ?? null, subscriptions: fired.evaluateSubscriptionEvents ?? null, plan: result.tacticalOpponentPlan ?? null });
      return result;
    });
    afterResolutionModule.afterTacticalBeatResolution.original = originalAfterBeat;

    // ---- The strategic talk and consultations of a turn. They run while a battle of the turn before is open, and before its first beat.
    let last = { success: true };
    const strategicRound = async (turn) => {
      const seats = all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
      const mode = readSideMessageMode();
      spoken = [];
      const round = openCommanderTalkRoundAt({ seatIds: seats, theater: 'strategic', battle: null, turnNumber: turn, talkRoundTimeoutMs: 75000, schedule: () => ({ cancel: () => undefined }) });
      const runs = seats.map((seat) => {
        const run = { seat, fired: {}, answer: null, exchanges: [], about: {} };
        run.mayOrder = new Promise((resolve) => { run.release = resolve; });
        run.done = context.run({ fired: run.fired }, () => afterResolutionModule.afterResolution(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), last, {
          modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), hasKey: () => true, talkRound: round,
          requestOrders: async (_state, modelId, options) => {
            await run.mayOrder;
            const model = createScriptedModel(random, match.style);
            openRouter.setChatTransportOverrideForTests(async (payload) => {
              const message = model.reply(payload.body);
              run.exchanges.push({ body: JSON.parse(JSON.stringify(payload.body)), message });
              return reply(payload.body, message);
            });
            const number = consults;
            consults += 1;
            run.about = { groups, usePrecomputation: true, parameters: profile(number) };
            // Read again, because the commanders before this one have changed the match since the round opened.
            run.answer = await openRouter.requestOrders(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), modelId, options);
            return run.answer;
          },
        }, seat));
        return run;
      });
      unseeded.draws.length = 0;
      if (round) await round.whenClosed();
      note({ step: 'talk', turn, battle: open?.battleId ?? null, mode, spoken: [...spoken], limitDraws: [...unseeded.draws],
        evaluations: runs.map(({ seat, fired }) => ({ seat, overrides: fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents })) });
      spoken = [];
      for (const run of runs) {
        run.release();
        const result = await run.done;
        const first = run.exchanges[0]?.body;
        if (first) codesBySeat.set(run.seat, [...new Set([...first.messages.map((message) => message.content).join('\n').matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((found) => found[1]))].filter((code) => /[A-Z]/.test(code)));
        note({ step: 'consult', turn, battle: open?.battleId ?? null, seat: run.seat, consulted: result.consulted, ...run.about,
          ...(first ? { prompt: first.messages.map((message) => [message.role, lines.add(message.content)]), request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: exchangesOf(run.exchanges), answer: { ...run.answer, wallClockMs: undefined } } : {}) });
      }
    };

    // ---- One battle, from its first beat to its end.
    const settle = async () => {
      await pool.waitForSeatsSettled(aiSeats, 10 * 60 * 1000);
      flushTalk();
    };
    // The first beat's planning, which SWAP=1 does before the strategic round of the turn.
    const planFirstBeat = async () => { currentBeat = 1; pool.startTacticalPlanning(session.getActiveTacticalBattleSnapshot()); await settle(); open.planned = true; };
    const fightBattle = async () => {
      let battle = session.getActiveTacticalBattleSnapshot();
      let ended = null;
      for (let beat = 1; beat <= open.match.maxBeats; beat += 1) {
        currentBeat = beat;
        battle = session.getActiveTacticalBattleSnapshot();
        if (beat === 1 && !open.planned) pool.startTacticalPlanning(battle);
        else if (beat > 1) afterBeatResults.length = 0;
        if (beat > 1 || !open.planned) await settle();
        const humanDraft = open.humanInBattle ? makeHumanDraft(battleRandom, battle) : null;
        const pre = session.getActiveTacticalBattleSnapshot();
        const draftsBefore = listTacticalDrafts(pre.battleId).map((row) => ({ seat: row.seatId, plan: row.plan }));
        const payload = humanDraft === null ? { movementOrders: [] } : humanDraft;
        const { result, log } = captureRandomDraws(() => commitHumanTacticalDraftOrders(payload));
        const facts = beatFacts(result, pre);
        const draws = log.streams.map((stream, index) => ({ purpose: stream.purpose, seed: stream.seed, skippedDraws: stream.skippedDraws,
          draws: log.draws.filter(([at]) => at === index).map(([, value]) => value) }));
        note({ step: 'beat', turn: turnOf(), battle: pre.battleId, beat: pre.tacticalTurnNumber, human: humanDraft === null ? null : payload, drafts: draftsBefore, facts, draws });
        if (!result.success) throw new Error(`Beat ${beat} of ${match.name} failed: ${result.reason}`);
        const after = result.tacticalBattle;
        if (after.leadPartyId != null && after.aiOnlyEndReason != null) { ended = after.aiOnlyEndReason; break; }
        const annihilated = after.leadPartyId == null && getTacticalAnnihilationOutcome(after.subUnits) !== null;
        if (annihilated || beat === open.match.maxBeats) { ended = annihilated ? 'annihilation' : 'beats'; break; }
        // After a beat the reference consults by policy, and a seat that has no decided plan then plans again in the background.
        currentBeat = beat + 1;
        afterBeatResults.length = 0;
        await runEventDrivenAfterTacticalBeatConsultation({
          useEventDrivenConsultation: true, aiPlanningRunEnabled: true, tacticalBattle: after, tacticalResolutionPlayback: result.tacticalResolutionPlayback,
          modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), hasKey: () => true, requestOrders: askAfterBeat, timeoutMs: 10 * 60 * 1000,
          errorLogMessage: 'The after-beat consultation failed',
        });
        flushTalk();
        note({ step: 'afterBeat', turn: turnOf(), battle: after.battleId, beat: after.tacticalTurnNumber, results: [...afterBeatResults] });
        pool.startTacticalPlanning(session.getActiveTacticalBattleSnapshot());
      }
      const endedBattle = session.getActiveTacticalBattleSnapshot();
      const mode = open.humanInBattle ? 'human' : 'plain';
      const returned = mode === 'human' ? session.endTacticalBattleSessionForHumanVoluntaryExitBailout() : session.endTacticalBattleSession();
      note({ step: 'end', turn: turnOf(), battle: endedBattle.battleId, reason: ended, mode, destroyed: returned.map((row) => Object.values(row)) });
      coverage.battles += 1;
      coverage.endReasons.add(ended);
      if (mode === 'human') coverage.human += 1;
      open = null;
    };

    for (let turn = 1; turn <= match.turns; turn += 1) {
      if (swap && open) await planFirstBeat();
      await strategicRound(turn);
      if (open) await fightBattle();
      const humans = all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'human'").map((row) => row.seat_id);
      const meeting = match.meets?.[turn];
      const humanMoves = [];
      for (const seat of humans) {
        const state = gameDb.getGameState();
        const moves = meeting ? [] : state.units.filter((unit) => unit.player === seat && ['infantry', 'armor', 'naval'].includes(unit.unitType) && random() < 0.6).flatMap((unit) => {
          const to = getValidDestinations(unit, state).filter((cell) => cell !== unit.h3Index).sort(byText);
          return to.length > 0 ? [{ unitId: unit.id, toH3Index: to[Math.floor(random() * to.length)] }] : [];
        });
        const submitted = submitOrders({ movementOrders: moves });
        if (!submitted.success) throw new Error(`The reference refused the human moves: ${submitted.reason}`);
        humanMoves.push(...moves);
      }
      const orders = await gatherCommanderOrdersForReady({ useEventDriven: true, turnNumber: turn, aiPlanningRunEnabled: true, hasKey: true,
        getGameStateForPlayer: (seat) => gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }) });
      let met = null;
      if (meeting) {
        met = meet(battleRandom, meeting.map((index) => seatIds[index]), meeting[2] ?? 3);
        if (met) {
          const kept = new Set(met.ids);
          for (const [, seatOrders] of orders) seatOrders.movementOrders = seatOrders.movementOrders.filter((order) => !kept.has(order.unitId));
          gameDbOps.run(`DELETE FROM pending_orders WHERE unit_id IN (${met.ids.map(() => '?').join(', ')})`, met.ids);
        }
      }
      note({ step: 'gather', turn, orders: [...orders], humanMoves: values('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY unit_id'), meet: met });
      const logs = [];
      const run = (action) => {
        const { result, log } = captureRandomDraws(action);
        logs.push(log);
        if (!result.success) throw new Error(`Turn ${turn} failed: ${result.reason}`);
        return result;
      };
      last = run(() => ready(orders));
      const draws = () => logs.flatMap((log) => log.streams.map((stream, index) => [stream.purpose, stream.seed, log.draws.filter(([at]) => at === index).map(([, value]) => value)]));
      let fought = null;
      let offer = null;
      if (last.awaitingMeleeDecision) {
        const { meleeDecisionToken } = last;
        offer = { aiOnly: last.aiOnlyBattleH3Index ?? null, candidates: last.meleeInterceptCandidates ?? [] };
        const chosen = last.aiOnlyBattleH3Index ?? offer.candidates.find((row) => row.tacticalEligible)?.h3Index ?? null;
        const fight = chosen !== null && turn < match.turns && (last.aiOnlyBattleH3Index != null || match.fightTurns?.includes(turn));
        last = run(() => resolveMeleeIntercept(fight ? { decision: 'fight', selectedH3Index: chosen, meleeDecisionToken } : { decision: 'ignore', meleeDecisionToken }));
        if (fight) fought = chosen;
      }
      note({ step: 'turn', turn, draws: draws(), offer, fought, facts: { combatants: last.combatParticipantUnitIdsBySeat ?? {}, removed: last.removedUnitIds ?? [], removedBySeat: last.removedUnitIdsBySeat ?? {},
        destroyed: last.infrastructureDestroyedEvents ?? [], marched: last.hadStrategicMarchResolutionBySeat ?? {} } });
      if (fought !== null) {
        const index = coverage.battles + (open ? 1 : 0);
        const battleMatch = { ...match, style: match.styles[index % match.styles.length], exitFrom: match.exitFroms?.[index % match.exitFroms.length] };
        const started = begin(fought);
        if (!started.success) throw new Error(`The battle of ${match.name} did not start: ${started.reason}`);
        const battle = started.battle;
        open = { match: { ...battleMatch, maxBeats: match.maxBeats }, battleId: battle.battleId, humanInBattle: battle.leadPartyId == null };
        note({ step: 'start', turn: turnOf(), battle: battle.battleId, hex: fought, parties: [battle.leadPartyId ?? null, battle.opposingPartyId ?? null], fightedBy: open.humanInBattle ? 'human' : 'ai' });
      }
      if (last.gameOver || aiSeats.length === 0) break;
    }
    return { match, opening, steps };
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

const MATCHES = [
  // Four sides, fog on, and a contest on most turns. Every battle is offered, and both parties are led by the stand-in model.
  { name: 'campaign', mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany', 'southern_eastern_germany_austria_switzerland'], kinds: ['ai', 'ai', 'ai', 'ai'],
    fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 9101, turns: 8, battles: 'random', style: STRATEGIC, styles: [BUSY, BUSY, QUIET], exitFroms: [undefined, 2, undefined], beatLimit: 4, maxBeats: 6,
    meets: { 1: [0, 1], 2: [2, 3], 3: [1, 2], 4: [3, 0], 5: [0, 2], 6: [1, 3], 7: [2, 0] } },
  // Three sides, fog off and every bonus off. The most balanced contest is offered.
  { name: 'quiet-front', mapId: 'caribbean', homes: ['puerto_rico_leeward_islands', 'hispaniola', 'cuba_jamaica_bahamas'], kinds: ['ai', 'ai', 'ai'],
    fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 9, seed: 9102, turns: 8, battles: 'balanced', style: STRATEGIC, styles: [QUIET, BUSY, BUSY], exitFroms: [undefined, undefined, 3], beatLimit: 4, maxBeats: 6,
    meets: { 2: [0, 1], 4: [1, 2], 6: [2, 0] } },
  // One player and one commander. The player fights the first hex that is offered on two turns.
  { name: 'player', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'],
    fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 9103, turns: 6, battles: 'none', style: STRATEGIC, styles: [BUSY], maxBeats: 3, fightTurns: [2, 4],
    meets: { 2: [0, 1], 4: [0, 1] } },
];

/** Writes one golden file and returns its manifest entry. */
function write(name, rows) {
  const text = rows.map((entry) => `${JSON.stringify({ args: entry })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

/** Stops the run when the files lack something that they must show, so that a run that misses one fails and the output is never edited. */
function verifyCoverage(matches, lines) {
  const text = (ids) => ids.map((id) => lines[id]).join('\n');
  const promptText = (prompt) => prompt.map(([, ids]) => text(ids)).join('\n');
  const noted = (prompt) => /Battle at |battle beat/.test(promptText(prompt));
  const missing = [];
  const steps = matches.flatMap(({ steps: rows }) => rows);
  if (coverage.battles < 8) missing.push(`8 battles, found ${coverage.battles}`);
  if (coverage.endReasons.size < 2) missing.push('two end reasons');
  if (coverage.human < 1) missing.push('a battle of a human');
  let losses = 0;
  let strategicNotes = 0;
  let talkNotes = 0;
  let caused = 0;
  let repicked = 0;
  for (const { steps: rows } of matches) {
    rows.forEach((step, index) => {
      if (step.step === 'end') {
        const owners = new Set(step.destroyed.map((row) => row[1]));
        for (const owner of owners) {
          const next = rows.slice(index + 1).find((row) => row.step === 'consult' && !row.source && row.seat === owner);
          if (next?.consulted === true) losses += 1;
        }
      }
      if (step.step === 'consult' && !step.source && step.prompt && noted(step.prompt)) strategicNotes += 1;
      if (step.step === 'talk') for (const row of step.spoken) if (row.battle === null && row.prompt && noted(row.prompt)) talkNotes += 1;
      if (step.step === 'talk' && step.battle !== null) {
        for (const evaluation of step.evaluations ?? []) if ([...(evaluation.overrides ?? []), ...(evaluation.subscriptions ?? [])].some((row) => row.type === 'unit_destroyed')) caused += 1;
      }
      if (step.step === 'consult' && step.source && step.changes.ai_pending_orders) repicked += 1;
    });
  }
  if (losses < 2) missing.push(`2 battle losses followed by a consultation, found ${losses}`);
  if (strategicNotes < 10) missing.push(`10 strategic prompts with a battle note, found ${strategicNotes}`);
  if (talkNotes < 3) missing.push(`3 talk prompts with a battle note, found ${talkNotes}`);
  if (caused < 1) missing.push('a strategic consultation with a trigger that a battle caused');
  if (repicked < 1) missing.push('a battle answer that aims a stored plan again');
  console.error(JSON.stringify({ battles: coverage.battles, endReasons: [...coverage.endReasons], human: coverage.human, losses, strategicNotes, talkNotes, caused, repicked }));
  if (missing.length > 0 && steps.length > 0) throw new Error(`The run lacks: ${missing.join('; ')}`);
}

async function main() {
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  const lines = createLineTable();
  const only = process.env.ONLY;
  const played = [];
  for (const match of MATCHES.filter((row) => !only || row.name === only)) {
    const started = Date.now();
    const { opening, steps } = await playMatch(match, lines);
    played.push({ steps });
    files[match.name] = write(match.name, [{ match, opening }, ...steps]);
    console.error(match.name, steps.length, 'steps', Date.now() - started, 'ms');
  }
  files.lines = write('lines', lines.lines);
  if (!only) verifyCoverage(played, lines.lines);
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
  fs.rmSync(userData, { recursive: true, force: true });
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
