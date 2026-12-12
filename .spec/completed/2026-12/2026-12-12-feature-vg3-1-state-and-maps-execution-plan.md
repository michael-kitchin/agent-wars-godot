# Execution Plan: Match State, Maps and Scenarios

## Goal

Deliver Milestone G3.1 of `doc/devleopment-plan-godot-v2.md`. At the end, `AgentWars.Core` can load the global map and all 23 regional maps from the committed packs, start a match on any of them as the reference does, move that match from turn to turn, and decide knockouts and the winner.

Read the decisions log (`.spec/2026-12-12-feature-vg3-1-state-and-maps-decisions.md`) first. Its `User` rows are binding.

| Phase | Result | Depends on |
|---|---|---|
| 1 | Maps and starting positions exported from the running reference, as golden data | Nothing |
| 2 | One random number generator for each purpose, and a replay version | Nothing |
| 3 | Unit types, unit IDs, side codes, unit caps and nickname cleaning | Nothing |
| 4 | Map catalog, regional manifests and the pack reader | Nothing |
| 5 | Terrain, features and home regions of every map, equal to the reference | 1, 4 |
| 6 | Birth country and origin area of every tactical cell | 5 |
| 7 | Match state, seats, homes, doctrine and win rule settings | 2, 3, 6 |
| 8 | Opening units, birth origins and control, equal to the reference | 1, 7 |
| 9 | Home loss, knockout and win rules | 7 |
| 10 | The turn lifecycle, and all-human matches | 8, 9 |
| 11 | Remaining documents | All |

### What This Milestone Doesn't Change

**The host keeps playing the stub game.** `GameState`, `GameUnit`, `StubScenario`, `TurnResolution`, `MoveOrder`, the views and `HostSession` stay as they are. The new match has no movement orders, routes or fog until G3.2, so a host that ran it now could give no orders and would have to show every seat everything. The new types therefore have different names (`MatchState`, `MatchUnit`) and live beside the stub. Say so in the documents. G3.2 connects them and deletes the stub.

### Out of Scope

Don't build these, and don't leave empty versions of them.

| Reference code | Why it waits |
|---|---|
| Routes, movement costs, `canLandUnitTraverseEdge` and the rest of `landTraversalStrategic.ts`, `strategicTerrainFlags`, checks that a move stays on the map | Movement, G3.2 |
| Fog intel, build queues, treasury, hire orders, fortified and fortifiable counts, the `defend` order a knocked-out unit gets | G3.2 |
| Rubble, bombed airports, the weather pack, bonuses and the starting month | G3.3 |
| Commander model, key and provider settings, AI memory, operations, map captions, continent names | G3.5 |
| `enforceSideAgreementLimits` after a knockout, stances, messages | G3.6 |
| AI-only battle options, tactical sub-unit IDs (`-s1`) | G3.7 |
| Match and playthrough IDs, recording the port's own draws, `footprintReconcile` (it repairs old saves), changing the turn limit during a match | G3.8 |
| City, road and rail overlays, the new game preview, map list order, knockout and win texts, `nicknameFieldValue`, `sideDisplayName` | Display, G4 |
| Every place that draws combat, mercenary or battle numbers | The slice with that rule. Only the generators are built here |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. **The C# in this plan leaves comments out only to save space. Copied without them, it breaks the rule.**
2. Run everything from the repository root, and do the phases in order. Commit only if your run's instructions permit it, one commit per phase, after its **Verify** section passes. Stage by file name, not with `git add -A`.
3. Never put phase numbers or other labels from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G3.1 out of code, comments and configuration.
4. **No static current map.** The reference keeps the loaded map in module variables. Here a `GameMap` is an immutable value that its user receives as a parameter, because several matches and clients can share one process.
5. **Every seat is a peer.** No code may assume one human seat, a number of sides, or that a match has an AI seat. Never look a seat up by name.
6. `AgentWars.Core` never references Godot, and only `AgentWars.Core/Geometry` uses the H3 library.
7. Log as rule 2 says: one `GameLog.Debug` line for each public method that does work, `GameLog.Trace` for one that only reads, and `GameLog.Error` with the exception where one is caught. Properties, constructors, operators and `ToString` don't log. Never log once per hex or cell: inside loops, call private helpers.
8. Build with no warnings. Don't suppress one to get a clean build, and don't use the null-forgiving `!`.
9. Keep files at 600 lines or fewer and methods at six parameters or fewer.
10. Where a step gives an order, use that exact order. Sort text with `StringComparer.Ordinal`. A `Dictionary`, `FrozenDictionary` or `HashSet` has no order, so never let the order of one reach a result.
11. A record that holds an `ImmutableArray` or a dictionary doesn't compare by content. Tests compare the parts, not whole states.
12. Never change a golden value, or an expected value taken from a reference test. If such a test fails, the port is wrong, and there are no exceptions. If you can't explain a mismatch, stop and report it.
13. The reference clone is `../agent-wars-public`. It is read-only, and its working tree may be **newer than the tag**. Always read it with `git -C ../agent-wars-public show v3.10.3:<path>`. Paths below that start with `src/` are reference paths.
14. When a phase names a reference test file, port its cases with the same meaning. Replace `'human'` and `'opponent'` with seat IDs. Skip only the cases the phase lists, or ones whose code is out of scope, and name those in your report.
15. Run only the tests each phase names. The final review runs the full suites.
16. Keep temporary files in your scratchpad. Below, `$SCRATCH` is that folder.
17. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase before you commit. Add the table with the first phase, in the layout of the G2.2 one. Name rows by what they build, and leave the hours blank.
18. If the code must differ from this plan, make the change, then log it as a decision.

## Facts Checked While Planning

These were tried in throwaway code outside the repository. A C# prototype loaded the packs, worked out 35 starting positions, and was compared with the same matches started by the reference itself. Trust these.

- **The reference's engine runs under plain Node without Electron**, so it can export real starting positions. The plan review ran the recipe in Phase 1 from an empty folder and got the same checksums.
- **The terrain and feature rules in Phase 5 match the reference** for every strategic hex of all 24 maps, and the feature hash of each map matches too. So do the home regions, and the birth cells, countries, origin areas and starting control of all 35 starts.
- **The opening units match in all 35 starts** with the ranking rule described below. The plan review then compared the full ranking of all 215 home and unit type combinations that have a candidate, for opening hexes and for the flex unit. C# gave the reference's order in every one.
- **The reference's screen always lists the human first**, or no human at all (`initialSidesState` and `setObserveOnly` in `src/shared/newGameSides.ts`). So no match it can start, and no recording, has the human in a later seat.
- **Every tactical cell of every strategic hex has a record** in the packs.
- **Every map can hold its maximum number of sides.** With homes given by default, every side got units on all 24 maps, including six sides on the global map, Northern America and Southern Europe.
- **Every regional manifest** has schema 1.2.0, 242 to 608 hexes in sorted order, and 3 to 6 side groups. The roles in the packs are `land`, `sea` and `neutral_border`.
- **`HexCell` order equals the reference's string order** for cells. For the 24 global home names, ordinal order equals the reference's `localeCompare`.
- **Missing JSON fields.** The packs can leave out `side_group_id` (hexes), `cities` and `urban_by_scalerank` (strategic records), and `naval_passages`. Make these optional. The prototype read every other field it used as required, but read these fields of naming rows as optional: `country`, `region`, `population`, `scalerank` and `country_code`.
- **JSON names.** `JsonNamingPolicy.SnakeCaseLower` fits every field the plan uses except `h3_index` and `iso_3166_2`, which need `[JsonPropertyName]`.
- **Time.** A Debug build of the prototype loaded a map and worked out a start in 1 to 2 seconds for a region and about 3 for the global map. All 35 starts, each with a fresh load, took about a minute.

### Ties Between Two Opening Hexes

The reference ranks candidate hexes by their distance to the average position of all candidates. When a home has exactly two candidates, both are equally far from that average. The reference then picks whichever came out smaller in the last digits of a floating-point number. C# gets different last digits, and Linux may get others again. Without a rule for this, the port placed a ship differently on the Eastern Europe map.

So the port rounds the squared distance to nine decimals, and breaks a tie by the lower hex ID. Six of the 215 combinations have a tie, and all six have exactly two candidates. The lower ID is the reference's answer in five. The sixth is the land of Central Thailand on the South-Eastern Asia map, where the reference puts `82658ffffffffff` ahead of the lower `8264a7fffffffff`.

**The port copies that answer too,** with one named constant. `AGENTS.md` allows no change of behavior here before the parity gate, and the exact order costs one line. No other gap between two candidates is below 0.000001, and no tied distance is close enough to a rounding boundary for the last digits to matter. The reference gives the same order under Node and under its own Electron runtime.

---

## Phase 1: Golden Maps and Starting Positions

The recorded matches don't exist yet. The reference itself can still say what a loaded map and a new match look like, and that is a strong check on Phases 5 to 8.

### Steps

1. Create `reference/scenarios/export-scenarios.cjs` with exactly this text:

```js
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
```

2. Export the data. Save the script below in your scratchpad. Run it in Git Bash from the repository root, with `SCRATCH` exported as your scratchpad and `EXPORTER` as the full path of the script from step 1, in the `C:/...` form. It needs Node 24 on Windows x64.

   It only reads the reference clone. Never run `npm`, a build or a test inside the clone. The script builds a copy in your scratchpad and downloads one file, the SQLite module for Node, at a fixed version. The SHA-256 is the one GitHub publishes for that release file. If it doesn't match, the script stops before it unpacks or runs anything. Don't work around that.

```bash
# Run from the repository root in Git Bash. $SCRATCH is your scratchpad folder, and $EXPORTER is export-scenarios.cjs.
set -e
REF="$(cd ../agent-wars-public && pwd)"
REPO="$(pwd -W)"
BUILD="$SCRATCH/reference-build"
DOWNLOAD="$SCRATCH/sqlite-download"
SQLITE=better-sqlite3-v12.8.0-node-v137-win32-x64.tar.gz
SQLITE_SHA256=cf91c2200c721b717a0562ecb399f60575566c5507e72426c96fb85ad2dd3d57
stop() { echo "STOP: $1" >&2; exit 1; }

[ "$(git -C "$REF" rev-parse 'v3.10.3^{commit}')" = 0177090ef99562e9f3cc2dfce6129ff100fa0473 ] || stop "the tag moved"
[ "$(node -p 'process.versions.modules + process.platform + process.arch')" = 137win32x64 ] || stop "needs Node 24 on Windows x64"
BEFORE="$(git --no-optional-locks -C "$REF" status --porcelain)"

mkdir -p "$BUILD/data/generated" "$DOWNLOAD"
git -C "$REF" archive v3.10.3 src package.json tsconfig.base.json tsconfig.main.json | tar -x -C "$BUILD"
tar -c -C "$REF" --exclude=node_modules/electron --exclude=node_modules/.cache node_modules | tar -x -C "$BUILD"
for zip in data/generated/*.json.zip data/generated/regions/*/*.json.zip; do
  mkdir -p "$BUILD/$(dirname "$zip")"
  unzip -oq "$zip" -d "$BUILD/$(dirname "$zip")"
done

cd "$BUILD"
for wanted in h3-js@4.4.0 better-sqlite3@12.8.0 typescript@5.9.3; do
  grep -q "\"version\": \"${wanted#*@}\"" "node_modules/${wanted%@*}/package.json" || stop "the clone does not have $wanted"
done
curl -fsSL -o "$DOWNLOAD/$SQLITE" "https://github.com/WiseLibs/better-sqlite3/releases/download/v12.8.0/$SQLITE"
(cd "$DOWNLOAD" && echo "$SQLITE_SHA256  $SQLITE" | sha256sum -c -) || stop "the SQLite download is not the published file"
rm -rf "$BUILD/node_modules/better-sqlite3/build"
tar -xzf "$DOWNLOAD/$SQLITE" -C "$BUILD/node_modules/better-sqlite3"

node node_modules/typescript/bin/tsc -p tsconfig.main.json > "$SCRATCH/tsc.log" || true
[ -f dist/main/testSupport/withTempGameDb.js ] || stop "tsc wrote no files, see $SCRATCH/tsc.log"
TEMP="$(cygpath -w "$SCRATCH")" TMP="$(cygpath -w "$SCRATCH")" node "$EXPORTER" "$REPO/reference/scenarios"
[ "$(git --no-optional-locks -C "$REF" status --porcelain)" = "$BEFORE" ] || stop "the reference clone changed"
cat "$REPO/reference/scenarios/manifest.json"
```

   `tsc` reports errors because the `electron` package is left out. It still writes the files, so ignore them. The run takes about three minutes. The exporter writes its log and its temporary databases inside your scratchpad.

3. Compare `reference/scenarios/manifest.json` with these values. If they differ, stop and report it.

   | File | Cases | SHA-256 of the uncompressed text |
   |---|---|---|
   | `maps.jsonl.gz` | 24 | `edb4e646e5232583217e84b3cec35a946116643bb4e3d503fc4549f17cb72d8b` |
   | `starts.jsonl.gz` | 35 | `4cd71f0896b07f184601c962cb20a3f67948f920e73099fc54bdc0241e9b51f8` |

4. Add a `scenarios/` section to `reference/README.md` in the style of the `h3/` one. Give the line formats below, the recipe from step 2, and the case counts. Say that 12345 is the seed of every start, that a `units` row has the reference's column names, and that the files hold no model text and no personal data.

   - **`maps`:** `args` is `[mapId]`. `result` has `profile` (names, resolutions, control share, rules, scaleranks), `homes` (`id`, `displayName`, sorted `hexes`), `hexes` (`[cell, terrainKind, role or null, urban cells, airports, seaports]`, sorted) and `features` (`count` and `sha256`). The hash covers one line for each tactical cell that is urban or has an airport or seaport, sorted by cell: `cell,terrainKind,isUrban,isAirport,isSeaport` and `\n`, with flags as 0 or 1. On the global map a home's ID is its name.
   - **`starts`:** `args` is `[mapId, homeIds, kinds, seed]`. `result` has `seats` (in seat order, with the drawn doctrine), `units` (in creation order) and `control` (`[cell, seatId]`, sorted). `human`, `opponent`, `opponent2` and `opponent3` are the reference's seat names. Match them to seats by their place in `seats`.

5. In `AgentWars.Core.Tests/Support`, move the shared part of `H3GoldenFile` (find the manifest, unzip, check the hash and the case count) into a new `GoldenFile` class that takes a folder name, and let both sets of tests use it. `H3GoldenFile` keeps its public methods, so its callers don't change. Add this to `AgentWars.Core.Tests.csproj`:

```xml
<None Include="..\reference\scenarios\*.gz;..\reference\scenarios\manifest.json" LinkBase="ScenarioGolden" CopyToOutputDirectory="PreserveNewest" />
```

6. Add `Support/ScenarioGoldenFileTests.cs`: both files read, with 24 and 35 cases, and every start's map is one of the maps.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ScenarioGoldenFileTests|FullyQualifiedName~GoldenCoverageTests|FullyQualifiedName~HexGridTests"
dotnet test AgentWars.Guardrails.Tests
git status --short
```

`git status` must show the new files in `reference/scenarios/` and nothing unexpected.

**Commit:** `Add maps and starting positions exported from the reference`

---

## Phase 2: A Random Number Generator for Each Purpose

Read `src/main/seededRng.ts`, `src/main/randomDrawCapture.ts`, and the `random_draws` row of the reference's `doc/match-recording.md`.

### Steps

1. Add these to `AgentWars.Core/Randomness`, one type in each file. A stream's seed is null for the two unseeded purposes. `SkippedDraws` numbers are drawn and thrown away first.

```csharp
public enum RandomPurpose
{
    Combat, HeadOnContact, FortificationPlacement, MercenaryOrder,
    Doctrine, BattlePlacement, GameSeed, AgreementLimits,
}

public sealed record RandomStream(RandomPurpose Purpose, uint? Seed, int SkippedDraws = 0);

public interface IRandomSources
{
    IRandomSource Open(RandomStream stream);
}
```

2. `SeededRandomSources : IRandomSources` is for play. `Open` makes a `SeededRandomSource` for the seed and draws `SkippedDraws` numbers from it. For a null seed it returns an `UnseededRandomSource`, which takes 53 random bits from `RandomNumberGenerator`: `(BitConverter.ToUInt64(bytes) >> 11) * (1.0 / (1UL << 53))`. `GameSeed` and `AgreementLimits` must have a null seed, and no other purpose may. Any other combination, or a negative skip count, throws an `ArgumentException`. Never use `Random.Shared`.

3. `RandomDrawLog` holds the reference's recorded draws: `ImmutableArray<RandomStream> Streams` and `ImmutableArray<RandomDraw> Draws`, with `RandomDraw(int StreamIndex, double Value)`. `RandomDrawLog.Parse(string json)` reads the `streams` and `draws` of a `random_draws` payload and ignores other fields. Purposes are written in camelCase, such as `headOnContact`. A draw is a two-item array. An unknown purpose, or a draw whose stream doesn't exist, throws a `FormatException`.

4. `ReplayRandomSources(RandomDrawLog log) : IRandomSources` is for tests:
   - The n-th `Open` must ask for the n-th recorded stream. A different purpose, seed or skip count throws an `InvalidOperationException` that names both streams.
   - Draws come back in the order of the whole log, across all streams. A draw from any stream but the next recorded one throws, and so does a draw past the end.
   - `AssertFinished()` throws if streams or draws are left over.
   - Skipped draws aren't in the log, so replay draws nothing for them.

5. Tests in `AgentWars.Core.Tests/Randomness`. Port `src/main/randomDrawCapture.test.ts` as replay tests where the meaning carries over (call order across two streams, skipped draws). Its other cases test the recorder, which waits. Also test each replay failure, and that a seeded stream with two skipped draws starts at the third known value in `SeededRandomSourceTests`.

6. `HostSession` still takes one `IRandomSource` for its stub storm roll. Leave it.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Randomness"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Add a random number generator for each purpose and a replay version`

---

## Phase 3: Units, Side Codes, Unit Caps and Names

Read `src/shared/unitIds.ts`, `src/shared/gameSize.ts`, `src/shared/sideNicknames.ts` and `src/shared/shortSideName.ts`.

### Steps

1. `AgentWars.Core/Units/UnitType.cs`: `Infantry, Armor, Naval, Air, Missile`.

2. `AgentWars.Core/Seats/SideCode.cs`: `readonly record struct SideCode(SeatKind Kind, int Number)`, printed as `h1` to `h6` for humans and `a1` to `a6` for AIs. Numbers run from 1 to `SeatList.MaxSeats`, and the constructor throws outside that. `SideCode.ForSeats(IReadOnlyList<SeatKind> kinds)` numbers each kind in seat order, so `human, ai, human` gives `h1, a1, h2`. This is the user's decision. A seat that is handed to a stand-in keeps its `h` code, so a match stores the codes and never works them out again.

3. `AgentWars.Core/Units/UnitId.cs`: `readonly record struct UnitId(SideCode Side, UnitType Type, int Ordinal) : IComparable<UnitId>`.
   - It prints as `h1-i1`. The type letters are `i` infantry, `t` armor, `n` naval, `a` air and `m` missile.
   - `TryParse` returns null for anything that doesn't print back to the same text. That covers leading zeros, ordinal 0, unknown letters and side numbers above 6.
   - Order by side letter, side number, type letter, then ordinal. This is the reference's natural order: `a1-a2` comes before `a1-a10`, and every `a` code before every `h` code. Add the comparison operators that the analyzer asks for.

4. `AgentWars.Core/Units/GameSize.cs` (`Small, Medium, Large`) and `UnitCaps.cs`: `UnitCaps(int Infantry, int Armor, int Naval, int Air, int Missile)` with `For(UnitType)` and a static `ForSize(GameSize)`. Small is 12, 8, 8, 6 and 2. Medium doubles it and large triples it.

5. `AgentWars.Core/Seats/Nicknames.cs`: `string Normalize(string? value)`, a port of `normalizeSideNickname`. In this order:
   1. Remove every character that isn't a letter, mark, number, space, or one of `.`, `'`, `’` (U+2019) and `-`. Work on runes, so a letter outside the basic plane survives. Tabs and line breaks are removed here too.
   2. Turn each run of spaces into one space, and trim.
   3. Keep the first 16 code points, and trim again.
   4. Return an empty string when the lower-case (invariant) result is `you`, `your` or `neutral`, or contains ` lost `, ` took ` or ` and `.

6. `AgentWars.Core/Seats/ShortSideName.cs` is a port of `shortSideName` and `sideHomeNameKey` from `src/shared/shortSideName.ts`. Add `string? Nicknames.ForAiSeat(string? value, string homeDisplayName)`, a port of `storedAiNickname`: null when the cleaned name is empty, or when it equals the cleaned short name of the home. The reference does this when it creates a match, because its screen fills in the short name. Without it, a name the player never chose would be stored, cut to 16 characters.

7. Port `src/shared/unitIds.test.ts`, `gameSize.test.ts`, the `normalizeSideNickname` and `storedAiNickname` cases of `sideNicknames.test.ts`, and the `shortSideName` cases of `seatRoster.test.ts`. Where a unit ID case refuses a code only because the reference has one human and four AIs, change it: `h1` to `h6` and `a1` to `a6` are valid here, and `h7` and `a7` aren't. Skip the old `human-infantry-1` ID forms and the sub-unit forms. Add a side code test for `human, ai, human` and for six seats.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Units|FullyQualifiedName~AgentWars.Core.Tests.Seats"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Add unit types, unit IDs, side codes, unit caps and nickname cleaning`

---

## Phase 4: Map Catalog, Manifests and the Pack Reader

Read `src/shared/regionalRulesCatalog.ts`, `src/shared/activeGameMap.ts` and `src/main/gameMap/regionManifestRead.ts`.

Everything in this phase goes in `AgentWars.Core/Maps`.

### Steps

1. `MapProfile.cs` is what the rest of the game knows about a map before its hexes:

```csharp
public sealed record MapProfile(
    string Id, string DisplayName, MapResolutions Resolutions,
    MapRules Rules, MapScaleranks Scaleranks, int MaxSides)
{
    public bool IsGlobal => string.Equals(Id, MapCatalog.GlobalId, StringComparison.Ordinal);
    public double HomeLossShare => IsGlobal ? 0.8 : 0.9;
}
```

   Give the two shares named constants. `MapScaleranks` is `(int UrbanOverlay, int Airport, int Seaport, int CityLabel)`. `MapRules` has eleven integers, so give it required `init` properties instead of parameters: `InfantryCost`, `ArmorCost`, `NavalCost`, `AirCost`, `MissileCost`, `MissileRangeHexes`, `ArmorMinUrbanCells`, `AirMinUrbanCells`, `NavalMinUrbanCells`, `AdvancedMinUrbanCells`, `StrategicStrikeUrbanCells`.

2. `MapCatalog.cs` lists the maps that exist, so that a wrong ID fails early and never becomes part of a file path:
   - `GlobalId` is `global`.
   - `Global` is the global profile: name `Global`, resolutions `MapResolutions.Global`, infantry 20, armor 40, naval 100, air 60, missile 200, missile range 12, armor minimum 2, air 5, naval 10, advanced 21, strike cells 9, scaleranks 5, 5, 5 and 6, and **`MaxSides` 6**.
   - `Regions` maps each regional ID to its `MapResolutions`. These six use 2 and 5: `australia_new_zealand`, `eastern_asia`, `eastern_europe`, `northern_america`, `south_america`, `south_eastern_asia`. These 17 use 3 and 6: `caribbean`, `central_america`, `central_asia`, `horn_and_great_lakes`, `libya_egypt_sudan`, `maghreb`, `middle_africa_north`, `middle_africa_south`, `northern_europe`, `southern_africa`, `southern_asia_east`, `southern_asia_west`, `southern_east_africa`, `southern_europe`, `west_africa_coast`, `western_asia_north`, `western_europe`.
   - `Ids` lists `global` first, then the regions in ordinal order.

3. `PackReader.cs` reads one zipped pack: `static T Read<T>(string zipPath)`. Open the zip with `ZipFile.OpenRead`, require exactly one entry, and deserialize its stream. Never unpack to disk, because the unpacked JSON is git-ignored and a fresh clone has only the zips. Use one static `JsonSerializerOptions`:

```csharp
private static readonly JsonSerializerOptions Options = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
};
```

   With these options, a record parameter without a default value is a required field. A missing file, a bad zip or bad JSON becomes an `InvalidDataException` that names the pack file, with the original exception inside. Log it once with `GameLog.Error`. The message has the file name, not the full path.

4. `RegionManifest.cs` and `RegionManifestReader.cs`. Keep the records that mirror the JSON `internal` and in their own file, and return a checked `RegionManifest` with:
   - `Id`, `DisplayName`, `Resolutions`, `Rules` and `Scaleranks`.
   - `Hexes`: `RegionHex(HexCell Cell, HexRole Role, string? SideGroupId)`.
   - `SideGroups`: `SideGroup(string Id, string DisplayName)`.
   - `NavalPassages`: `NavalPassage(string Id, string DisplayName, ImmutableArray<HexCell> Hexes)`.
   - `OriginAreas`: `OriginArea(string Id, string Name, string? CountryCode, string? SubdivisionCode)`, from `origin_units`. The subdivision code is `iso_3166_2`.

   Checks, each failing with an `InvalidDataException` that names the map and the field:
   - `schema_version` is at least 1.2.0, compared number by number, so 1.10.0 is newer than 1.2.0. A missing part counts as 0. Don't use `System.Version`, which can't read every text that the reference accepts.
   - `region_id` and `display_name` aren't blank. Trim them. The ID and name of a passage aren't empty.
   - Every economy value is a positive integer. Armor costs 2 times infantry, naval 5, air 3 and missile 10.
   - Every passage has hexes, and all are on the map.
   - Roles: `land` and `member_land` become `HexRole.MemberLand`, `sea` is `Sea`, and `neutral_border` is `NeutralBorder`. `HexRole.None` is for the global map. Any other text fails. Create `HexRole` in `AgentWars.Core/Maps` (`None, MemberLand, Sea, NeutralBorder`), since nothing defines it yet.
   - There are at least two side groups, and no two share an ID.

   `MaxSides` for a region is `Math.Min(SideGroups.Length, SeatList.MaxSeats)`. Give `RegionManifest` a `ToProfile()` method that builds the `MapProfile`.

5. `AgentWars.Core.Tests/Support/PackFolder.cs` finds `data/generated` by walking up from the test assembly to the folder with `AgentWars.slnx`, as `RepositoryFiles.Root` in the guardrail tests does. The packs are about 474 MB, so never copy them to the test output.

6. Tests in `AgentWars.Core.Tests/Maps`:
   - Port `src/main/gameMap/regionManifestRead.test.ts` with small manifests in code. `RegionManifestReader` needs an internal method that takes the parsed document, so these tests need no zip.
   - Every regional ID in the catalog has a folder of packs, and every folder that holds a `region_manifest.json.zip` is in the catalog. `data/generated/regions/qa` is a tracked folder of notes with no manifest, so skip any folder without one. Every manifest reads, its `region_id` is its folder name, and its resolutions match the catalog.
   - Port the table of infantry costs from that test file, and the table of passages from `src/main/gameMap/regionalNavalPassages.test.ts`. Skip the sailing cases, which need movement.
   - `MaxSides` of every map equals the table in `doc/multiplayer-v1.md`, How Many Sides. Write the 24 expected numbers in the test.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Maps"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Read the map catalog and the regional manifests`

---

## Phase 5: Terrain, Features and Home Regions

Read these in `src/main`: `terrainClassificationCache.ts` (`buildSnapshot`), `terrainClassifierFromMetadata.ts`, `terrainMetadataLoad.ts`, `terrainLandMassLoad.ts`, `terrainTacticalOverrideRows.ts` and `regionScenario.ts`. Then read `storedStrategicTerrainKind` in `src/shared/landTraversalStrategic.ts`, and `src/shared/navalPassageTerrain.ts`.

### Steps

1. `AgentWars.Core/Terrain/TerrainKind.cs`: `Arctic, Coastal, Desert, Forest, Mountain, Plains, Water, Wetlands`. `TerrainKindNames.Of(TerrainKind)` gives the frozen lower-case name. Keep the members in this alphabetical order, because a tie in step 4 goes to the name that sorts first.

2. In `AgentWars.Core/Maps`:

```csharp
public sealed record GameMap(
    MapProfile Profile,
    ImmutableArray<HomeRegion> Homes,
    ImmutableSortedDictionary<HexCell, StrategicHex> Hexes,
    FrozenDictionary<HexCell, TacticalCell> TacticalCells);

public sealed record HomeRegion(string Id, string DisplayName, ImmutableArray<HexCell> Hexes);

public sealed record StrategicHex(
    HexCell Cell, TerrainKind Terrain, HexRole Role, LandMass LandMass, HexInfrastructure Infrastructure);

public sealed record LandMass(double WaterPercent, ImmutableArray<int> ContinentIds, ImmutableArray<int> IslandIds);

public readonly record struct HexInfrastructure(int UrbanCells, int Airports, int Seaports);

public readonly record struct TacticalCell(TerrainKind Terrain, bool IsUrban, bool IsAirport, bool IsSeaport);
```

   `StrategicHex.Infrastructure` is the hex at the start of a match, and never changes. The home loss rule needs that original number. What bombing leaves is match state.

3. `TerrainClassifier.cs` decides one cell from its metadata record. Use the first row that fits:

   | Test | Result |
   |---|---|
   | `arctic_mean`, `forest_mean` and `desert_mean` are all null | Water |
   | `all_water` | Water |
   | `intersects_water`, and `water_edges` is 2 or less | Wetlands |
   | `intersects_water` | Coastal |
   | `arctic_mean` at least 26 | Arctic |
   | `forest_mean` at least 38 | Forest |
   | `tri_mean` at least 24, or `slope_mean` at least 5 and `elevation_max` at least 700 | Mountain |
   | `desert_mean` at least 28 | Desert |
   | Anything else | Plains |

   After the first row, a null value fails its test. Name the thresholds as constants.

   A tactical cell is urban when an `urban_by_scalerank` row has a scalerank from 0 to `UrbanOverlay` and `intersects_urban` or `all_urban`. It has an airport when an `airport_count_by_scalerank` row has a count above 0 and a scalerank from 0 to `Airport`. Seaports work the same way, with `seaport_count_by_scalerank` and `Seaport`. Don't use the `_total` fields.

4. `GameMapLoader.cs`: `static GameMap Load(string packFolder, string mapId)`. The file names start with `terrain_res1_` and `terrain_res4_` in `packFolder` for the global map, and with `terrain_res_s_` and `terrain_res_t_` in `packFolder/regions/<id>` for a region. All end in `.json.zip`. Put the paths in one `PackPaths` type. An unknown ID throws an `ArgumentException` before any file is touched.

   1. Read the manifest (regions only), the strategic `metadata`, the tactical `metadata` and the strategic `landmass`. A manifest whose ID or resolutions differ from the catalog's is an error.
   2. Check each file: `schema_version` is exactly `2.0.0`, the resolution is the map's, `record_count` equals the number of records and is above 0, no cell appears twice, and `water_pct` is from 0 to 100.
   3. The strategic hexes are the manifest's, or for the global map `AllStrategicCells()`. The metadata and landmass records must cover exactly those cells.
   4. Classify every tactical cell. Count its terrain kind and features for its parent, `StrategicParentOf(cell)`. A parent that isn't on the map is an error.
   5. A strategic hex gets the kind that most of its tactical cells have. A tie goes to the first name in alphabetical order. With no tactical cells, classify the strategic record itself.
   6. Then a water hex becomes coastal when it has a continent or island ID and its water share is below 85. After that, a naval passage hex that is neither water nor coastal becomes coastal.
   7. `HexInfrastructure` is the number of urban, airport and seaport tactical cells.

5. `HomeRegions.cs` builds the homes:
   - **Region:** one for each side group, in manifest order. Its hexes are the group's hexes with the role `MemberLand`, sorted.
   - **Global:** read the strategic `naming` pack (schema `1.2.0`). Each hex belongs to the trimmed, non-blank `region` of each of its `countries`. There are 24 names, in ordinal order, and the name is both ID and display name. **Homes may overlap here**, and a sea or Antarctic region counts like any other.

   A home with no hexes is an error.

6. Keep the loader, the JSON records, the classifier and the homes in separate files.

   **Don't log once per cell.** `HexCell.TryParse` and `MapResolutions.StrategicParentOf` each write a Trace line, and the global map has 288,122 tactical cells. Give each an `internal` version in `AgentWars.Core/Geometry` that doesn't log, as `HexGrid.DiskCells` is for `Disk`, and have the public one log and then call it. `HexGrid.Parent`, which `StrategicParentOf` calls, also logs a Trace line, so the internal parent lookup needs a non-logging version of it as well. The pack readers and the loader call the internal ones.

7. Tests in `AgentWars.Core.Tests/Maps`:
   - Port `src/main/terrainClassifierFromMetadata.test.ts`, the `storedStrategicTerrainKind` cases of `src/shared/landTraversalStrategic.test.ts`, and `src/shared/navalPassageTerrain.test.ts`.
   - Refusals, with small packs that the test writes to its own temporary folder and deletes: a wrong schema, a wrong record count, a duplicate cell, and a landmass file that misses a hex. Give the checks an internal method that takes the parsed records if that is simpler.
   - **`ScenarioParityTests`**, in `AgentWars.Core.Tests/Maps` so the Maps filter finds it: a `[Theory]` over the 24 map IDs of the golden file. Each loads its map once and compares the profile, homes, strategic hexes and infrastructure. It builds the feature text described in Phase 1 and compares its count and hash. On a mismatch, report the first few different hexes by cell, not only "not equal".

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Maps"
dotnet test AgentWars.Guardrails.Tests
```

All 24 maps must pass with no exception and no skipped case. Expect about a minute.

**Commit:** `Load the terrain, features and home regions of every map`

---

## Phase 6: Birth Countries and Origin Areas

Every unit remembers where it was born. Origin flags show it, and later rules give bonuses for it. Seeding stores it, so it is needed now.

Read `src/main/unitOrigin/tacticalBirthCountry.ts`, `src/main/unitOrigin/tacticalOriginAreas.ts` and `src/main/terrainNamingLoad.ts`.

### Steps

1. `AgentWars.Core/Maps/BirthCountry.cs`: `BirthCountry(string Name, string? Code)`.

2. `BirthCountries.cs` picks the country of each tactical cell from the two `naming` packs (schema `1.2.0`, same checks as in Phase 5). For one cell, take the first of these that gives a country:
   1. The first city that has a country, ordered by population (highest first, null as 0), scalerank (lowest first, null last), then name.
   2. The first country, ordered by how many of the cell's states have its code (most first, and a country with no code counts 0), scalerank, then name.
   3. The country of the first state, ordered by scalerank, then name.

   No rows at all means no country.

   Then, if the country has a code, replace its name with the name that code has most often in the `countries` rows of the **strategic** naming pack. A tie goes to the ordinal-first name. A code that isn't there keeps its own name.

   `population` and `scalerank` can have decimals in the packs, so read them as `double?`.

3. Regional maps also have `terrain_res_t_origin_units.json.zip` (schema `1.0.0`), which gives an `origin_id` for a cell. Join it with the manifest's `OriginAreas`. An ID the manifest doesn't list becomes `OriginArea(id, id, null, null)`. Not every cell has one.

4. Add two lookups to `GameMap`: `FrozenDictionary<HexCell, BirthCountry> BirthCountries` and `FrozenDictionary<HexCell, OriginArea> OriginAreas`. The second is empty on the global map. Share one `BirthCountry` object between cells with the same name and code, because the global map has 288,122 cells.

5. Port `src/main/unitOrigin/tacticalBirthCountry.test.ts`. `strategicMajorityCountry` isn't needed to start a match, so it waits for the code that reads it. The golden comparison comes with the opening units in Phase 8.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Maps"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Find the birth country and origin area of every tactical cell`

---

## Phase 7: Match State, Seats and Settings

Read `src/main/gameDb/seatResolution.ts`, `src/main/gameDb/resetGame.ts` and `src/main/gameDb/newMatchSeats.test.ts`, then `src/shared/seatRoster.ts` and `src/shared/victoryRules.ts`.

### Steps

1. The state, in `AgentWars.Core/State`, one type in each file:

```csharp
public sealed record MatchState(
    string MapId, uint Seed, MatchSettings Settings,
    ImmutableArray<MatchSeat> Seats, ImmutableArray<MatchUnit> Units)
{
    public int TurnNumber { get; init; } = 1;
    public MatchPhase Phase { get; init; } = MatchPhase.Planning;
    public ImmutableSortedDictionary<HexCell, Owner> Control { get; init; } = ImmutableSortedDictionary<HexCell, Owner>.Empty;
    public ImmutableSortedDictionary<HexCell, HexInfrastructure> Infrastructure { get; init; } = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty;
    public MatchResult? Result { get; init; }
}

public enum MatchPhase { Planning, Resolving, Ended }

public readonly record struct Owner
{
    private Owner(SeatId seat) => Seat = seat;
    public static Owner Neutral => default;
    public SeatId? Seat { get; }
    public static Owner Of(SeatId seat) => new(seat);
}

public sealed record MatchSeat(SeatId Id, SeatKind Kind, SideCode Code, HomeRegion Home, SeatDoctrine? Doctrine)
{
    public string? Nickname { get; init; }
    public SeatKnockout? Knockout { get; init; }
    public int? Place { get; init; }
    public bool IsActive => Knockout is null;
}

public sealed record SeatDoctrine(DoctrineChoice Choice, Doctrine Doctrine);

public sealed record MatchUnit(UnitId Id, Owner Owner, HexCell Cell, UnitOrigin Origin, int DisplayOrder)
{
    public int FormedTurn { get; init; } = 1;
    public bool IsMercenary { get; init; }
    public UnitType Type => Id.Type;
}

public sealed record UnitOrigin(HexCell StrategicCell, HexCell? TacticalCell, TerrainKind Terrain, bool IsUrban)
{
    public BirthCountry? Country { get; init; }
    public OriginArea? Area { get; init; }
}
```

   `default(Owner)` is Neutral on purpose. A hex that nobody controls has **no entry** in `Control`, and the comments must say that this is something else. The reference tells them apart too: a Neutral home hex is lost, and one that nobody controls isn't.

   `Infrastructure` is what each hex has now, and starts as a copy of the map's. A unit's ID never changes, so after a knockout its owner isn't the seat in the ID. Code must read `Owner`.

2. Win rule types, in `AgentWars.Core/Outcomes`:
   - `VictoryRule { LastSideStanding, MostCityHexesAtTurnLimit }`.
   - `GameEndReason { LastSideStanding, TurnLimit, MutualElimination, EndedByHuman }`.
   - `SeatOutReason { HomeControl, NoCityHexes, HomeCitiesDestroyed }`.
   - `SeatKnockout(int Turn, SeatId? By, ImmutableArray<SeatOutReason> Reasons)`.
   - `MatchResult(GameEndReason Reason, SeatId? Winner)`.
   - `VictorySettings(VictoryRule Rule, int? TurnLimit)` with a static `ForRequest(VictoryRule rule, int? requestedLimit)`. Last side standing never has a limit. The other rule keeps 20, 30, 40, 50 or 100, and any other value becomes 50.

3. `MatchSettings(GameSize Size, VictorySettings Victory, bool FogOfWar)`. Fog is stored now and used when the host plays this match. Don't name a milestone in the code comment.

4. The request, in `AgentWars.Core/Scenarios`: `NewMatchRequest(MatchSettings Settings, ImmutableArray<SeatRequest> Seats, uint? Seed)` and `SeatRequest(SeatKind Kind, string? HomeId = null, DoctrineChoice Doctrine = DoctrineChoice.Balanced, string? Nickname = null)`. Create both enums in `AgentWars.Core/Seats`, one in each file: `DoctrineChoice` is `Aggressive, Balanced, Cautious, Random`, and `Doctrine` is the first three, in that order.

5. `SeatResolution.cs` turns the requests into `MatchSeat`s:
   - **Count:** from `SeatList.MinSeats` to the map's `Profile.MaxSides`. The error names the map and its maximum.
   - **Order:** seats keep the order of the request, and the first is seat 1. The reference moves its one human to the front. The port doesn't, because every seat is a peer and several humans have no single one to move. The reference's own screen always sends the human first, or no human, so every match it can start, and every recording, gives the same seats here. The order matters: it sets the seat number, the doctrine draw and who places units first.
   - **Home:** a request with an ID takes that home. Trim it, and treat blank as none. An unknown ID, or one that another seat has, throws. A seat with no ID gets the first home, in the order of `GameMap.Homes`, that no earlier seat has. Go through the seats once, in order, as the reference does. A named home that an earlier seat was given by default is therefore a duplicate.
   - **Nickname:** `Nicknames.Normalize` for a human, with an empty result stored as null, and `Nicknames.ForAiSeat` with the home's display name for an AI. Two seats may have the same name.
   - **Doctrine:** null for a human. For an AI, the choice. For `Random`, open the stream `(RandomPurpose.Doctrine, unchecked(seed + (uint)seatNumber * 104729))`, draw once, and take index `(int)Math.Floor(draw * 3)` of aggressive, balanced, cautious.

   The reference accepts an unknown global home name and picks another. The port refuses it, because the request comes from a client that the host must check. Throw an `ArgumentException` whose text a player can read.

6. The seed: when the request has none, open `(RandomPurpose.GameSeed, null)`, draw once, and use `(uint)Math.Floor(draw * 2147483648)`. Open this stream before the doctrine ones.

7. `AgentWars.Core.Tests/Support/TestMaps.cs` builds a small `GameMap` in code, for every later test that doesn't need a real one. Use real cells, resolutions 3 and 6, and four homes of three or more hexes with urban cells, an airport and some coast. Let tests pass other urban counts.

8. Tests:
   - Port the seat and home cases of `newMatchSeats.test.ts` and the request case of `victoryRules.test.ts`. The cases about units follow in Phase 8. Skip the beat limit and sight cue cases, and any that refuse two humans, who are allowed here.
   - A match of `human, ai, human` keeps that order and has the codes `h1, a1, h2`.
   - With seed 12345, `Random` gives balanced, cautious and aggressive to seats 2, 3 and 4. With all seats AI it gives cautious, balanced and cautious to seats 1, 2 and 3. The reference gave these.
   - More seats than the map's maximum are refused, on a map whose maximum is 4.
   - A missing seed opens the game seed stream first. Use `ReplayRandomSources`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Scenarios|FullyQualifiedName~AgentWars.Core.Tests.State|FullyQualifiedName~AgentWars.Core.Tests.Outcomes"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Add the match state and resolve the seats of a new match`

---

## Phase 8: Opening Units and Control

Read `src/main/gameDb/seeding/regionScenarioSeeding.ts`, `src/main/gameDb/seeding/initialFlexAirSlot.ts`, `src/main/unitOrigin/unitBirthCellSelection.ts`, `src/shared/stableHash.ts`, and the two `seedInitialHexControl…` functions in `src/main/gameDb/resetGame.ts`.

### Steps

1. `AgentWars.Core/Scenarios/OpeningPlacement.cs` places each seat's units, seat by seat in seat order. All seats share one dictionary of which seat holds which hex. For each seat:

   1. **Candidates** are the home's hexes in cell order, with `HexGrid.Center`. Land candidates have any terrain but water and arctic. Naval candidates are water or coastal. A coastal hex is both.
   2. **Plan:** two infantry, two armor, one naval, as a list in that order.
   3. **Substitute:** with no naval candidate, replace each naval with an armor and then an infantry, in place. Then, with no land candidate, turn every infantry and armor into a naval.
   4. **Trim:** remove units over the cap, from the end of each type. Remove units whose type has no candidate.
   5. **Give one up:** remove the last infantry in the list. With no infantry, the last armor, and with no armor, the last naval.
   6. **Target:** the average latitude and the average longitude of the land candidates for infantry and armor, and of the naval candidates for naval. Add in cell order, then divide. The reference averages raw longitudes even across the 180° meridian. Keep that.
   7. **Place** the infantry, then the armor, then the naval. For each type, rank the candidates, leave out hexes that another seat holds, and put unit `i` on hex `i % count`. Units of one seat may share a hex. If there are units to place and no hex is left, throw an `InvalidOperationException` that names the seat.
   8. Add one **flex unit** (step 3 below).

   Rank the candidates like this, and keep the comment:

```csharp
// Two candidates are always equally far from their own average, so the last digits of the
// distance would decide, and those differ between platforms. Round, then use the cell order.
// The reference's digits put one cell ahead of a lower one, so that cell goes first in a tie.
candidates
    .OrderBy(candidate => Math.Round(SquaredDistance(candidate.Center, target) * 1e9))
    .ThenBy(candidate => candidate.Cell != ReferenceTieWinner)
    .ThenBy(candidate => candidate.Cell)
```

   `SquaredDistance` is the sum of the squared differences in degrees, as the reference computes it. `ReferenceTieWinner` is `HexCell.Parse("82658ffffffffff")`, the hex in Central Thailand described in **Ties Between Two Opening Hexes**. Its comment says that it keeps the reference's behavior, and that it may go once the core has passed its parity gate.

2. At the end, check that no hex holds units of two seats, and throw if one does.

3. `FlexUnitPlacement.cs` chooses the extra unit. Take the first of these that has a candidate and room under the cap:
   1. Air, on a home hex with an airport.
   2. Armor, on a land candidate.
   3. Infantry, on a land candidate.
   4. Naval, on a naval candidate.

   Order the candidates by latitude, longitude, then cell. Take the first hex that no unit of any seat is on yet, or the first of all if every one is used. If another seat holds that hex, this seat gets no extra unit. Log that at Debug.

4. **IDs:** number each seat's units by type from 1, in the order placed. `DisplayOrder` is the same number. `Units` holds seat 1's units first, and each seat's as infantry, armor, naval, then the flex unit.

5. `BirthOriginSelection.cs` picks where in the hex a unit was born:
   - The pool is the hex's urban tactical cells in cell order. With none, it is the cells that aren't water.
   - The index is `StableHash.Of($"{seed}:{unitId}") % pool.Count`, with the text formatted with the invariant culture.
   - With an empty pool, the origin has no tactical cell, the strategic hex's terrain, and no country or area.
   - Otherwise it has the cell's terrain, whether it is urban, its `BirthCountry` and its `OriginArea`.

   `AgentWars.Core/Randomness/StableHash.cs` is 32-bit FNV-1a over UTF-16 code units: start at 2166136261, and for each unit XOR it in, then multiply by 16777619, unchecked.

   Give `UnitOrigin` three read-only properties for the reference's fallbacks, because every later reader needs them: `CountryCode` is the area's code or else the country's, `AreaId` is the area's ID or else the country's name, and `AreaName` is the area's name or else the country's name.

6. `OpeningControl.cs`: first, a hex whose infantry, armor and naval units all belong to one seat goes to that seat. Air doesn't count. Then every home hex that is in the home of **exactly one** seat goes to that seat, replacing the first answer. A hex in two homes is left as the first step decided.

7. `MatchSetup.cs`: `static MatchState Create(GameMap map, NewMatchRequest request, IRandomSources random)` runs it all: seed, seats, units, control, and `Infrastructure` copied from the map's hexes. It is the only public way to start a match.

8. Tests:
   - Port `regionScenarioSeeding.test.ts`, `initialFlexAirSlot.test.ts`, `unitBirthCellSelection.test.ts`, `src/shared/initialPlacementSides.test.ts`, `src/main/sideGroupSeed.test.ts`, and what is left of `newMatchSeats.test.ts`.
   - **Extend `ScenarioParityTests`:** after the map checks, start every golden match on that map with `MatchSetup.Create`, using `SeededRandomSources`, size small, and the random doctrine for AI seats. Compare the seats' homes and doctrines, every unit (ID, type, owner, hex, order, all birth fields, formed turn, mercenary) and the control. Reuse the map that the case has loaded.
   - Compare all 35 starts in full, with no exempt unit. The `south_eastern_asia` start covers the pinned tie. Add a unit test with two equally distant candidates that expects the lower cell first.
   - **Six sides.** Start six seats on `northern_america` and on `global`, with homes given by default and three of them human. Every seat has units, no hex holds two seats, and the codes are right. These have no reference answer. Load each of these maps once for the test.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Scenarios|FullyQualifiedName~AgentWars.Core.Tests.Maps|FullyQualifiedName~StableHash"
dotnet test AgentWars.Guardrails.Tests
```

All 35 starts must match, with no exception.

**Commit:** `Place the opening units and control of a new match`

---

## Phase 9: Home Loss, Knockout and Win Rules

Read §14 of `doc/combat-rules-v4.md`, then `homeControlProgress.ts`, `endOfTurnOutcomeRules.ts`, `endOfTurnOutcome.ts` and `knockoutConsequences.ts` in `src/main/gameActions`, and `src/shared/victoryRules.ts`.

Everything in this phase goes in `AgentWars.Core/Outcomes`. All of it is pure: values in, values out.

### Steps

1. `CityHexes.cs`: count, for each seat, the hexes it controls whose **current** urban count is above 0, and rank seats by it. A seat's place is 1 plus the number of seats with more. Ties share a place.

2. `HomeLoss.cs`: `HomeLossProgress` has `LostUrbanCells`, `TotalUrbanCells`, `NeededUrbanCells`, `LostHexes`, `TotalHexes`, `EveryHexRule` and `HomeLost`. It is computed from the home's hexes, its owner, `Control`, the map's **original** urban counts, and the share, which may be null:
   - A hex is lost when another seat or Neutral controls it. A hex with no entry isn't lost.
   - Needed is `(int)Math.Ceiling(share * total - 1e-9)`. The home is lost when the lost urban cells reach it.
   - If the home had no urban cells at the start, or the share is null, the home is lost only when every hex is. Needed is then 0.
   - An empty home is never lost.

   Also port `computeHomeControlProgress`, the same count for one controller. Put the shared counting in one private method.

3. `EndOfTurnRules.cs`: `static EndOfTurnOutcome Decide(EndOfTurnFacts facts)`.
   - `EndOfTurnFacts` has the turn number, `VictorySettings`, and one `SeatFacts` for each active seat, in seat order: `SeatFacts(SeatId Seat, bool HomeLost, int CityHexes, int IntactHomeUrbanCells, ImmutableDictionary<SeatId, int> HomeCityCellsHeldBy)`. The reference passes functions here. Plain values are easier to test and log.
   - `EndOfTurnOutcome` has `Knockouts` (a list of `KnockoutDecision(SeatId Seat, SeatId? By, ImmutableArray<SeatOutReason> Reasons, int Place)`), `FinalPlaces` (seat and place, in seat order) and `MatchResult? Result`, which is null while the match goes on.

   The rules:

   1. A seat **qualifies** for a knockout when any of these holds. Store all that hold, in this order: its home is lost (`HomeControl`), it has no city hexes (`NoCityHexes`), its home has no urban cells left now (`HomeCitiesDestroyed`).
   2. If **every** active seat qualifies, nobody is knocked out. Rank them all by city hexes. The reason is `TurnLimit` if the limit is reached, and otherwise `MutualElimination`.
   3. Otherwise each qualifying seat is knocked out. They all share the place `active - qualified + 1`. `By` is the other active seat that controls the most of the home's original urban cells. A tie goes to the lower seat number. It is null when no other active seat holds any, and it is never Neutral. A seat knocked out on the same turn can be credited.
   4. If one seat is left, it is first and wins: `LastSideStanding`.
   5. If the turn limit is reached (`turn >= limit`, and only under the turn limit rule), rank the seats that are left: `TurnLimit`.
   6. When seats are ranked, the winner is the only seat in first place. Several in first place mean no winner.

4. `MatchOutcomeFacts.cs` builds the facts from a `MatchState` and its `GameMap`. City hexes and intact home cells use the state's current `Infrastructure`. Home loss and `HomeCityCellsHeldBy` use the map's original counts and `Profile.HomeLossShare`.

5. `KnockoutConsequences.cs`: `static MatchState Apply(MatchState state, SeatId seat)`. Every hex the seat controls becomes Neutral. Every unit it owns becomes Neutral, keeps its ID, origin and hex, and is no longer a mercenary. A hex with no controller stays that way. List in the type's comment what later code must add here: standing orders and their `defend` replacement, treasury, build queues and hire orders, fog intel, AI memory and operations, and agreement limits. The reference's list is in `deleteSeatPrivateRows`.

6. Port all 16 cases of `endOfTurnOutcomeRules.test.ts`, all 10 of `homeControlProgress.test.ts` and the rest of `victoryRules.test.ts`. From `knockoutConsequences.test.ts` and `unitOwnershipTransfer.test.ts`, port what concerns owner, ID, hex and control. Hiring a Neutral unit is G3.2. Add one case with six seats where two are knocked out on one turn and share fifth place.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Outcomes"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Decide home loss, knockouts and the winner`

---

## Phase 10: The Turn Lifecycle and All-Human Matches

Read `finalizeReadyTurnAfterMelee` in `src/main/gameActions/meleeInterceptReadyFinalize.ts`, and `endMatchByHuman` in `src/main/gameActions/endOfTurnOutcome.ts`.

### Steps

1. `AgentWars.Core/Turns/TurnLifecycle.cs` is the only code that changes `Phase`, `TurnNumber` or `Result` after a match is created:

   | Method | From | To |
   |---|---|---|
   | `BeginResolution(MatchState)` | Planning | Resolving |
   | `FinishTurn(MatchState, GameMap)` | Resolving | Planning on the next turn, or Ended |
   | `EndByHost(MatchState)` | Planning | Ended, reason `EndedByHuman` |

   Any other starting phase throws an `InvalidOperationException` that names the phase. A map whose ID isn't the state's throws an `ArgumentException`.

2. `FinishTurn` works in the reference's order: decide the outcome for the current turn number, write it, apply the consequences of each knockout in seat order, then add 1 to the turn number. **The number goes up even when the match has ended**, as in the reference. Store on each knocked-out seat its turn, `By`, reasons and place, and on each ranked seat its place.

   Don't name or describe this as resolving a turn. Movement, combat, production and hiring will run between `BeginResolution` and `FinishTurn`. Say that in the type's comment.

3. `EndByHost` ranks the active seats by city hexes and knocks nobody out. It doesn't change the turn number. The reason keeps the reference's name, although the host seat ends the match.

4. `HostSession` has its own phases for the stub game. Leave them, and say in the `TurnLifecycle` comment that the session will use this type when it plays real matches.

5. Tests in `AgentWars.Core.Tests/Turns`, with `TestMaps`:
   - Each allowed change, and each refused one.
   - Port the three cases of `endOfTurnOutcome.test.ts`, and the last case of `knockoutConsequences.test.ts` as a knockout through `FinishTurn`.
   - **A whole all-human match:** four human seats and no AI. The test hands one home after another to a rival between `BeginResolution` and `FinishTurn`. Check the turn numbers, the knocked-out seats and their places, and that the last seat wins.
   - An all-human match under the turn limit rule with a limit of 20 ends when turn 20 is finished.

6. In `AgentWars.Host.Tests/Sessions/HostSessionLifecycleTests.cs`, add `AllHumanMatchNeverConsultsACommander`. It runs an `"HHH"` session of three turns with scripted players (`SessionTestHarness.PlayAsync`) and a commander that counts its calls. The match finishes, and the count is 0. Check the count at the end: `CommanderPool` catches a commander's exception, so a commander that only throws would prove nothing. No test may read a key or set one.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Turns|FullyQualifiedName~AgentWars.Core.Tests.Outcomes"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~HostSessionLifecycleTests"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Add the turn lifecycle and prove that all-human matches need no commander`

---

## Phase 11: Remaining Documents

Read **How to Write `doc/` Changes** in `doc/README.md` first. The earlier phases leave their documents to this one, except `reference/README.md` and `doc/agent-effectiveness.md`.

### Steps

1. `doc/multiplayer-v1.md`:
   - **Open Decisions**, the row "Side codes in unit IDs and AI prompts": change "Start of G3.1" to "Decided December 12, 2026", in the style of the decided rows. Replace "Working assumption" with the decision: `h1` to `h6` for human seats and `a1` to `a6` for AI seats, each numbered in seat order. Keep the rest of the row.
   - **How Many Sides:** each map's maximum is now built, and enforced when a match is created.
   - **Reference Rules That Change:** add a short section on seats in a new match. Seats keep the order the host gives, where the reference moves its one human to the front. A match that lists its one human first, as the reference always does, is the same in both, and only such a match can be compared with a recording. An unknown home is refused on every map, where the reference picks another one on the global map.
   - The status line at the top.

2. `doc/architecture-v1.md`:
   - The status line and **What Each Project Holds So Far**: add `Maps`, the match state, `Scenarios`, `Outcomes`, `Units` and the lifecycle. Say that the host still plays the stub game, and why.
   - The "as built" paragraph about seats.
   - **State Ownership, Randomness:** name `IRandomSources`, its purposes and `ReplayRandomSources`. The replay version is built, and no recording exists to run it with.
   - **Map and Data, Packs:** replace "No C# code reads them yet". `GameMapLoader` reads the zips directly. Weather, road and rail aren't read yet. Add that a loaded map is a value, and that nothing holds a current map.

3. `doc/terrain-pipeline.md` and its row in `doc/README.md`: replace "No C# code reads them yet" with what the loader does. Name the C# types, and describe the classification rules as Phase 5 gives them.

4. `doc/combat-rules-v4.md`:
   - **Ported So Far:** add rows for unit caps, home loss, knockouts and the win rules (§14), and knockout consequences (§14.1, owner and control only).
   - **§14:** link to where step 1 describes the port's seat order, and to where step 5 describes the tie rule for opening hexes.

5. Create `doc/region-vs-region.md` from the reference's copy, for the port: how homes are chosen, the opening units with the tie rule for two equally distant hexes, birth origins, control, and six sides. Fold `game-size-unit-caps.md` into it as a section. Read `region-summary-1.md` too, and fold in what the port uses. Don't copy Electron parts. Register it in the index of `doc/README.md`, update the **Growing the Suite** row, and repoint links to the reference copies, such as the one in §14.

6. `doc/devleopment-plan-godot-v2.md`: add **Outcome of G3.1** in the style of the G2.2 one. Say what was built and left for later, and that maps and starts were compared with the reference itself, not with recorded turns. Record that all 35 starts match, the lines of code and tests, and the number of reference tests ported, which the Core 1 review needs.

7. Status lines in `AGENTS.md` and `README.md`, which say that no game uses the maps and that there are no other reference rules. In `AGENTS.md`, **Building and Testing**, say how to export the scenario golden data again, with a link to `reference/README.md`.

8. Check `doc/agent-effectiveness.md`: a row for each piece of work, with `Not recorded` where a count is missing. Then search `doc/`, `AGENTS.md`, `README.md` and `.cursor/rules/` for other text that this branch made wrong, such as "waits for G3.1" and "not built yet".

### Verify

Confirm that the target of each relative link you added or changed exists. Then:

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Update the documents for match state, maps and scenarios`

---

## Risks

| Risk | What to do |
|---|---|
| A parity test fails on a few hexes | Compare one hex by hand with the rules in order. The usual causes are a null read as 0, a tie, or a `_total` field |
| A parity test passes on Windows and fails on Linux | Look for a comparison of raw distances, and for the case of file names. Don't loosen the test |
| The prebuilt SQLite file can't be downloaded, or its checksum differs | Stop and report it. Don't fetch it another way, skip the check, or write golden data by hand |
| Map loading makes the test run slow | Load each map once, in `ScenarioParityTests`. Other tests use `TestMaps`, except the six-sided starts |
| The golden files change when the exporter runs again | Compare the SHA-256 values in the manifest, not the `.gz` files. Another Node version can compress differently |

## Done When

- All 24 maps load from the committed zips and equal the reference's maps.
- All 35 golden matches start exactly as in the reference.
- Each map refuses more sides than its own maximum, and six seats work on a map that allows them.
- Every ported win rule and knockout case passes, with six seats covered as well.
- An all-human match plays to its end in the core, and the host never calls a commander in one.
- Replay refuses a stream or draw that differs from the log.
- No static field holds a loaded map, a seat list or a match.
- The documents name what is built, and the side codes row is marked as decided.
