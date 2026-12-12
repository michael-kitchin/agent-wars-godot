# Execution Plan: Map Data, Shared Geometry and Guardrails

## Goal

Deliver Milestone G2.2 of `doc/devleopment-plan-godot-v2.md`. At the end, the repository holds the reference's map packs and the Python pipelines that build them, a hex geometry layer that gives the same answers as the reference, the map extent and terrain cover rules, guardrail checks, and automatic checks on every pull request.

Read the decisions log (`.spec/2026-12-12-feature-vg2-2-shared-geometry-decisions.md`) first. Its `User` rows are binding.

| Phase | Result |
|---|---|
| 0 | Seat ceiling from four to six, and the documents already edited on this branch |
| 1 | Map packs, checksums, unpack script, dataset notices |
| 2 | Five Python pipelines in `tools/`, and `doc/terrain-pipeline.md` |
| 3 | pocketken.H3 behind our own types, matching all 18 golden files |
| 4 | Distances, paths and ranges across icosahedron faces, and the map's resolutions |
| 5 | Terrain cover rules |
| 6 | Web Mercator and map extent in `AgentWars.Presentation` |
| 7 | C# naming contract and its check |
| 8 | Godot check, project reference check, H3 use check, notices check |
| 9 | GitHub Actions on Windows and Linux |
| 10 | Remaining documents |

### Out of Scope

Don't build these. Each needs something that this milestone doesn't have.

| Reference code | Why it waits |
|---|---|
| `GameMapProfile`, `activeGameMap`, loaded footprint and roles, `isNeutralBorderHex`, `strategicTerrainFlags`, `pipelineTerrain`, any C# pack reader | G3.1 loads the packs and owns the map |
| `hexLlmCodeAssignment`, `tacticalBattleFootprint` | They need the loaded footprint (G3.1) and battle state (G3.7) |
| `tacticalCellCoverPlace`, `tacticalCellTerrainCover` | They read a battle snapshot (G3.7) |
| Cover tooltip HTML and `terrainCoverSourceLabel` | Panel text stays in G4 |
| `isLatLngPair` | It checks untyped model replies (G3.5) |
| `isWithinAirFerryGridRange`, `isWithinAirStrikeGridRange` | Unit ranges come with G3.2 and G3.3 |
| Flag downloads, the golden exporter, match video scripts | They don't build the packs |
| Elevation tiles, and regenerating any pack | G2.4. This milestone copies the packs byte for byte |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. **The code in this plan leaves comments out only to save space. Copied without them, it breaks the rule.**
2. Run everything from the repository root, and do the phases in order, starting with Phase 0. Commit only if your run's instructions permit it, one commit per phase, after its **Verify** section passes.
3. Never put phase numbers or other labels from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G2.2 out of code, comments and configuration.
4. Log in `AgentWars.Core` as rule 2 says. The geometry and terrain methods only read, so each public method logs one `GameLog.Trace` line with its inputs, as `SeatId.TryParse` does. Properties, operators, constructors, `ToString` and explicit interface members don't log. Inside loops, call private helpers, so one public call gives one line. `AgentWars.Presentation` and tests never log.
5. Build with no warnings. Don't suppress one to get a clean build, and don't use the null-forgiving `!`.
6. Never change a golden value or an expected value marked as coming from the reference. If such a test fails, the port is wrong. If you can't explain a mismatch, stop and report it.
7. The reference clone is `../agent-wars-public`. It is read-only, and its working tree is **newer than the tag**. Always read it with `git -C ../agent-wars-public show v3.10.3:<path>`.
8. Run only the tests each phase names. The final review runs the full suites.
9. Keep temporary files in your scratchpad. Below, `$SCRATCH` is that folder.
10. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in this milestone's row for your phase before you commit. Add the table with the first phase you do (Phase 0), in the layout of the G2.1 one. Name rows by what they build, and leave the hours blank.
11. If the code must differ from this plan, make the change, then log it as a decision.

### Raw Source Data

The raw data behind the packs is in `F:\Data` on the owner's machine, and the pipelines default to it. When work needs a different resolution or mix of fields than a pack has, look there first. **Nothing in this plan needs it.** Treat the folder as read-only, commit nothing from it, and never make a build, test or automatic check depend on it. Link to **Raw Source Data** in `doc/architecture-v1.md` instead of repeating its tables.

The working tree already holds uncommitted edits that the user asked for. They cover the raw source data, host-only saving, the stand-in commander, duplicate names with numbered flags and the per-map maximum number of sides. They belong to this branch. At planning time they were in these eight files: `AGENTS.md`, `doc/architecture-v1.md`, `doc/combat-rules-v4.md`, `doc/devleopment-plan-godot-v2.md`, `doc/game-vision-v3.md`, `doc/licensing-and-data-v1.md`, `doc/multiplayer-v1.md` and `doc/ux-specification.md`. The list may have grown, so run `git status --short` and `git diff --stat` before Phase 0 and treat every modified file you didn't change as one of them. Never revert them. Read the current text before you edit one of these files, and keep those edits. Phase 0 commits all of them, with this plan and the decisions log (`.spec/2026-12-12-feature-vg2-2-shared-geometry-*.md`), and later phases commit only their own work. Stage by file name, not with `git add -A`, so that nothing else slips in.

### Facts Checked While Planning

These were tried in throwaway code outside the repository. Trust them.

- **pocketken.H3 4.5.0.1 matches 14 of the 18 golden files as it is.** Coordinates differ by less than 1e-12 degrees. The other four need fixes. With them, every golden case passes:

| Function | Difference from h3-js 4.4.0 | Fix |
|---|---|---|
| `gridDisk` | Same cells in a different order, in 894 of 5,848 cases. The order decides ties in path searches | `HexGrid.Disk` rebuilds the C library's order near pentagons |
| `gridDistance` | Returns -1 where h3-js throws | `HexLines.Distance` returns null |
| `gridPathCells` | 39 different paths, and an empty path where h3-js throws | `HexLines.StraightPath` |
| `originToDirectedEdges` | A zero entry for a pentagon's missing edge | Filter it out |

- **h3-js has a bug that the port must copy.** Its `gridPathCells` ignores an error code from the C library. When a line starts at a pentagon and crosses its missing wedge, it returns the cells so far plus one half-built cell in base cell 0. For example, `81083ffffffffff` to `81013ffffffffff` gives `["81083ffffffffff","81007ffffffffff"]`, although the distance is 2. The reference game uses that result, and its behavior must not change before the parity gate.
- The fixed functions also matched h3-js on 802,804 more pairs, mostly all the pairs of resolution 1 cells, and on 3,066 larger disks.
- The search order in Phase 4 matched the reference's own functions on 11,162 pairs, 8,533 of which H3 can't measure. That run used full searches. Stopping at the destination and resuming later can't change an answer, because a cell keeps its first parent and depth.
- A search to depth 64 finds 10,000 to 12,500 cells and takes about 25 ms at resolutions 3, 4 and 6. A search to depth 10 takes about 0.6 ms.
- On the six regional maps at resolution 2, H3 can't measure 36% to 60% of the hex pairs, from 272 to 514 origins. On the maps at resolution 3 it can't measure 0.1% to 29%.
- The snippets in Phase 3 build with no warnings under this repository's analyzer settings, and give the golden answers for `gridDisk`, `gridDistance`, `gridPathCells` and `isValidCell`.
- For a resolution outside 0 to 15, or a latitude or longitude that isn't finite, h3-js throws. pocketken.H3 returns the invalid index 0 or an empty list, with no error.
- pocketken.H3 always brings NetTopologySuite 2.6.0 with it, so both ship.
- After the rename in Phase 2, all 228 pipeline tests pass with no raw data and no database.
- Every version in the Phase 2 constraints file has a Python 3.13 build for Windows and Linux.
- The build target in Phase 8 fails for a direct and for an indirect Godot reference.
- A prototype of the naming check, covering namespaces, file names, types, methods, properties, fields, parameters and `Async`, found nothing in today's code except the exemptions in Phase 7.

---

## Phase 0: Seat Ceiling and Carried Edits

Read **How Many Sides** in `doc/multiplayer-v1.md` first. Each map sets its own maximum number of sides: six on the global map, and one for each home region on a regional map, three to six today. Map profiles and pack loading are G3.1, so this phase changes only the shared ceiling, `SeatList.MaxSeats`, from four to six. The per-map maximum stays out of the code until then. Nothing may assume four. Two to four sides stay as in the reference.

### Steps

1. `AgentWars.Core/Seats/SeatList.cs`: set `MaxSeats` to 6, and change the comments that say "two to four" or "fewer than two or more than four" (the type's expected outcome, the `Create` outcome and its `ArgumentException` text). Say in the constant's comment that this is the ceiling for every map, and that each map's own maximum is map data.
2. `AgentWars.Core/Seats/SeatId.cs`: change the two comments that say `seat4`. `MaxNumber` follows `MaxSeats`, so `TryParse` and the constructor pick up the change without a code edit. Check this.
3. `AgentWars.Core/State/StubScenario.cs`: six seats give a 36-cell line with 18 units, which the scenario handles unchanged. Make no code change. Say in the type's comment that it scales to the ceiling.
4. `AgentWars.Host/Runner/RunnerOptions.cs`: the join seat message says "a number from 1 to 4" in `ParseJoinSeat` and in its `<exception>` comment. Build both from `SeatList.MaxSeats` (with `CultureInfo.InvariantCulture`), and don't write a new literal. The `--seats` message already uses the constants. `UsageText` names no number, so leave it. Update `AgentWars.Host/Sessions/HostSession.cs` ("Two to four seats").
5. Search again for anything that still assumes four, in code, tests, comments, `doc/`, `AGENTS.md`, `README.md` and the Godot project. Known so far: the files above, the tests below, and the "as built" line in `doc/architecture-v1.md` (`seat1` to `seat4`). `SocketLimits.MaxLineBytes` (64 KiB) is far above any stub message, so six seats don't touch it, and `AgentWars.Godot` holds no seat numbers. Use `grep -rniE "seat4|seat5|MaxSeats|four|two to|1 to 4|\b4\b" AgentWars.* doc AGENTS.md README.md` and read each hit. Fix a real assumption, and log any you leave as intended.
6. Update the tests. Each one that treated five as invalid now uses seven, the first number past the ceiling, and the tests that name four as the top get six:

   | File | Change |
   |---|---|
   | `AgentWars.Core.Tests/Seats/SeatIdTests.cs` | `ParsesSeatFour` becomes `ParsesSeatSix` (`seat6`). The refused list swaps `seat5` for `seat7`, and the list of valid names covers `seat5` and `seat6`. The out-of-range number test uses 7. Update the class and method comments |
   | `AgentWars.Core.Tests/Seats/SeatListTests.cs` | The too-many case uses 7 seats. The valid sizes run from 2 to 6. Update comments |
   | `AgentWars.Core.Tests/State/StubScenarioTests.cs` | Keep the four-seat test, and add a six-seat one: 36 cells, 18 units, last unit `seat6-unit3` on cell 33. Update the class comment |
   | `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs` | The invalid `claimSeat` text becomes `seat7`. Add `seat6` to the valid cases if the test has them |
   | `AgentWars.Host.Tests/Runner/RunnerOptionsTests.cs` | `local --seats human,ai,ai,ai,ai` (five) becomes seven seats, and `join --seat 5` becomes `join --seat 7`. Add a valid six-seat `local` parse and `join --seat 6` |

7. Add a six-seat local run to the existing runner tests, if one in `AgentWars.Host.Tests/Runner` runs a match in process, so that the host loop, views and orders are proven with six seats. Don't add a new `TwoProcess` test.
8. Docs. `doc/architecture-v1.md`: the "as built" line says `seat1` to `seat6`, and says the ceiling is shared while each map's maximum is data. `AGENTS.md`: nothing, unless a command or sentence names four seats. The edits already in the working tree describe the new rule, so don't repeat them. Check that no document says that the code stops at four.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Seats|FullyQualifiedName~AgentWars.Core.Tests.State"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Protocol|FullyQualifiedName~Runner)"
dotnet run --project AgentWars.Host -- local --seats human,ai,human,ai,human,ai
```

The last command must log `Match finished after 10 turns`, with one `seatN finished 10 turns` line for each human seat. Then `dotnet run --project AgentWars.Host -- local --seats human,ai,human,ai,human,ai,human` must exit with 2 and a message about 2 to 6 seats.

Review `git diff --stat` to be sure that only the files above, this plan and the decisions log changed.

**Commit** (the edits already in the working tree, the plan and the decisions log go in it by file name): `Raise the seat ceiling to six and record the multiplayer decisions`

---

## Phase 1: Map Packs, Checksums and Notices

### Steps

1. Create `.gitattributes` before you add any pack:

   ```text
   # Packs are already compressed, so git should not diff, convert or delta them.
   data/generated/**/*.zip binary -delta
   data/generated/**/*.webp binary -delta
   reference/**/*.gz binary
   data/generated/SHA256SUMS text eol=lf
   ```

2. Copy `data/generated` from the tag, in Git Bash:

   ```bash
   git -C ../agent-wars-public archive v3.10.3 data/generated | tar -x
   ```

   It holds 960 files, about 498 MB: 909 zips, 48 WebP files, 2 `.gitkeep` files and `regions/qa/economy-markdown.txt`. Don't rename `terrain_res1_*` or `terrain_res4_*`. The names are frozen.

3. Write `tools/generated_packs.py`, run as `python -m tools.generated_packs <command>`. `tools/` needs no `__init__.py`. Use the standard library only, with type hints, `pathlib`, `Final` and frozen dataclasses. Find the repository root from `__file__`, not from the current folder.

   | Command | Behavior |
   |---|---|
   | `verify` | Compares the SHA-256 of every `.zip` and `.webp` with `SHA256SUMS`. Lists each changed, missing or unlisted file. Exits 1 on any problem, otherwise 0 |
   | `unpack [--region ID]... [--all-regions]` | Checks the checksum of each zip it needs, then extracts it. With no option, the eight global `terrain_res*.json.zip` files. With a region, that region's ten files. Exits 1 on an unknown region or a bad checksum |
   | `zip FILE...` or `zip --region ID` | Writes `<name>.json.zip` beside each extracted JSON file, with one member named after the JSON file and deflate compression, then updates those lines of `SHA256SUMS`. If a named file is missing, exits 1 before it writes anything. With a region, it zips the files of that region that exist, as the reference does, and exits 1 if the region is unknown or has none of them |
   | `write-checksums` | Rewrites `SHA256SUMS` from the files on disk |

   - `SHA256SUMS` sits in `data/generated/`, in `sha256sum` format: `<hex>  <path>`. Paths are relative to that folder, with forward slashes, ordinal order and LF endings. It can't be JSON, because `.gitignore` ignores JSON there.
   - Take the global and regional file lists from `scripts/generated-data-manifest.cjs` and `scripts/generated-regional-manifest.cjs` at the tag. Put each in one named constant.
   - A zip must hold exactly one member with the expected name. Refuse anything else, and never build an output path from a member name.
   - Like the reference, skip a JSON file that exists, isn't empty and isn't older than its zip. This protects a regenerated file that isn't zipped yet. Extract to a temporary name in the same folder, then use `Path.replace`.
   - Basemap packs stay zipped, because their readers open the zips directly.
   - Put the work in functions that take the generated-data folder as a parameter, so tests can use a temporary folder. Name it `generated_root`, because `data_root` means the raw data folder in the pipelines. Make `zip_region(region_id, generated_root=...)` public, with the repository's `data/generated` as the default, because the regional pipeline will call it.

4. Run `python -m tools.generated_packs write-checksums`.

5. Add an empty `tools/tests/__init__.py`. Without it, `unittest discover` fails with "Start directory is not importable". Then write `tools/tests/test_generated_packs.py` with `unittest` and temporary folders. Cover: verify passes on good files; verify reports a changed, a missing and an unlisted file; unpack writes the JSON; unpack refuses a bad checksum and a zip with the wrong member; unpack keeps a newer JSON file; zip then verify passes; zip with a missing file writes nothing; zipping a region skips a file that doesn't exist.

6. Add the dataset notices to `THIRD-PARTY-NOTICES.md`. Copy these sections from the reference's file at the tag, with the same headings and full text: `GMTED2010`, `Natural Earth`, `EarthEnv Consensus Land Cover`, `EarthEnv Topography`, `CHELSA` and `Data-generation tools`. Change `scripts/` paths to `tools/`. Where the text says what "the app" ships, say what the packs hold, because no client uses them yet. Update the opening paragraph, which now covers data as well as software. Don't add flags or fonts, which aren't here.

7. Update the documents:

   - `AGENTS.md`, Building and Testing: the `verify`, `unpack` and test commands, and a sentence that a fresh clone holds only zips.
   - `doc/architecture-v1.md`: the packs are in the repository now, in Map and Data and in the `data/generated/` and `tools/` rows of Solution Layout.
   - `README.md`: the License section says that the notices file covers data too.

### Verify

```powershell
python -m tools.generated_packs verify
python -m unittest discover -s tools/tests -t . -p "test_*.py"
python -m tools.generated_packs unpack --region western_europe
git status --short --ignored data/generated
```

The unpacked JSON must show as ignored (`!!`), never as untracked. Then prove that the packs are the reference's exact files. In Git Bash:

```bash
git add .gitattributes data/generated
diff <(git ls-files -s data/generated | awk '{print $2, $4}' | grep -v SHA256SUMS) \
     <(git -C ../agent-wars-public ls-tree -r v3.10.3 data/generated | awk '{print $3, $4}') && echo identical
```

It must print `identical`. If you may not commit, unstage the files with `git restore --staged .gitattributes data/generated`.

**Commit:** `Add the generated map packs with checksums and dataset notices`

---

## Phase 2: Data Pipelines

### Steps

1. Copy the five pipelines from the tag through your scratch folder, in Git Bash:

   ```bash
   git -C ../agent-wars-public archive v3.10.3 scripts/terrain_pipeline scripts/weather_pipeline \
     scripts/regional_pipeline scripts/basemap_pipeline scripts/naming_pipeline | tar -x -C "$SCRATCH"
   cp -r "$SCRATCH"/scripts/*_pipeline tools/
   ```

2. Rename the package paths, in code, comments and README files:

   ```bash
   grep -rlIE "scripts[./](terrain|weather|regional|basemap|naming)_pipeline" tools \
     | xargs sed -i -E 's#scripts([./])(terrain|weather|regional|basemap|naming)_pipeline#tools\1\2_pipeline#g'
   ```

   The folders are as deep as before, so `Path(__file__).resolve().parents[2]` still finds the repository root.

3. Replace the Node and npm parts. These are the only logic changes allowed:

   - `tools/regional_pipeline/connectivity_repair.py`: delete `_ZIP_SCRIPT` and the `subprocess` call to Node, and call `zip_region` from `tools.generated_packs`. Update the function's docstring, including its exceptions. Remove the `subprocess` import if nothing else uses it.
   - `tools/regional_pipeline/pack_checks.py`: the four messages that name `npm run regional:economy` or `npm run regional:repair-connectivity` name the Python command instead. Update the one test that checks this text, in `tests/test_economy_assignment.py`.
   - Comments that point at a `.ts` file: say that it's in the reference build. Comments that point at a reference `.spec` file: remove the pointer.

4. Rewrite the npm commands in the pipeline README files. The reference's `package.json` at the tag shows the Python command behind each npm script:

   | Reference command | Here |
   |---|---|
   | `npm run generated:extract`, `npm run regional:extract` | `python -m tools.generated_packs unpack`, with `--region ID` or `--all-regions` |
   | `npm run generated:zip`, `npm run regional:zip` | `python -m tools.generated_packs zip FILE...`, or `zip --region ID` |
   | Other `terrain:`, `regional:` and `basemap:` scripts | The `python -m tools....` command behind the script |
   | `npm run <name>:test` | `python -m unittest discover -s tools/<name>_pipeline/tests -t . -p "test_*.py"` |

   Point links to reference documents at this repository's copy, or at the reference on GitHub at `v3.10.3` when there is none. Keep the `F:/Data` defaults, and link to **Raw Source Data** where a README explains them. The basemap commands write their zips and WebP files directly, so its README must say to run `python -m tools.generated_packs write-checksums` after them. Say that regenerating a pack is a deliberate act, and that data the rules read must stay as it is until the parity gate.

5. Add `tools/pipeline-constraints.txt`, so a new package release can't break the automatic checks:

   ```text
   # Versions the pipeline tests pass with, on Python 3.13.
   # Use: python -m pip install -r tools/basemap_pipeline/requirements.txt -c tools/pipeline-constraints.txt
   fiona==1.10.1
   h3==4.4.2
   numpy==2.3.3
   pillow==11.3.0
   psycopg==3.3.3
   psycopg-binary==3.3.3
   pyproj==3.7.2
   rasterio==1.5.0
   scipy==1.18.1
   shapely==2.1.2
   ```

   The basemap requirements file includes the terrain one, so it installs everything.

6. Write `doc/terrain-pipeline.md`, the port's copy of the reference document of that name. Describe what each pack holds, naming data, weather, the hillshade pack layout, resolutions and regional packs. Leave out the Electron parts, such as IPC, Leaflet, worker threads and packaging. Say that no C# code reads the packs yet. Link to the pipeline README files instead of repeating them. Register it in the index table of `doc/README.md` and update its **Growing the Suite** row.

7. Update `AGENTS.md` with the install and test commands, and the `tools/` row in `doc/architecture-v1.md`. Point any link in `doc/` to the reference's `terrain-pipeline.md` at the new copy.

### Verify

```powershell
foreach ($name in 'terrain','weather','regional','basemap','naming') { python -m unittest discover -s "tools/${name}_pipeline/tests" -t . -p "test_*.py" }
python -m unittest discover -s tools/tests -t . -p "test_*.py"
python -m tools.regional_pipeline.regional_cli --help
python -m tools.basemap_pipeline.basemap_cli --help
```

The five suites must pass with 71, 12, 79, 56 and 10 tests. Then, in Git Bash, this must find nothing:

```bash
grep -rnIE "npm (run|test)|(terrain|regional|basemap|generated):[a-z]|\.cjs|scripts/|scripts\.[a-z]+_pipeline" tools
```

`git status --short --ignored tools` may list only `__pycache__` folders as ignored.

**Commit:** `Add the Python pipelines that build the map packs`

---

## Phase 3: Hex Cells and the Golden Check

### Design

All code is in `AgentWars.Core/Geometry`. **Only this folder may use the `H3` namespaces.** Everything else uses our types, so nobody can skip a fix by accident.

| File | Contents |
|---|---|
| `LatLng.cs` | `public readonly record struct LatLng(double Latitude, double Longitude)`, in degrees |
| `LocalIj.cs` | `public readonly record struct LocalIj(int I, int J)` |
| `HexCell.cs` | A valid cell |
| `HexEdge.cs` | A valid directed edge, built like `HexCell` and checked with `IsValidDirectedEdge` |
| `HexGrid.cs` | Static functions on cells and edges |
| `HexLines.cs` | Static distance, straight path and local coordinates |

### Steps

1. Add `<PackageReference Include="pocketken.H3" Version="4.5.0.1" />` to `AgentWars.Core.csproj`.

2. Write `HexCell`, a `readonly record struct` that implements `IComparable<HexCell>` explicitly. A public `CompareTo` would have to log, and a sort would then log thousands of lines:

   ```csharp
   public static HexCell? TryParse(string? text) =>
       ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong value)
       && new H3Index(value).IsValidCell ? new HexCell(value) : null;

   public override string ToString() => Value.ToString("x", CultureInfo.InvariantCulture);
   ```

   - `Parse(string text)` throws `FormatException` for bad text. The constructor is internal, and `internal ulong Value { get; }` holds the index.
   - `Resolution` and `IsPentagon` are properties.
   - `CompareTo` compares `Value`. That gives the same order as the reference's string sort, because every cell prints as 15 lowercase digits. Add the comparison operators that the analyzers ask for.
   - `default(HexCell)` isn't a valid cell. Say so in the type's comment.

3. Write `HexGrid`:

   | Method | h3-js function | Library call |
   |---|---|---|
   | `LatLng Center(HexCell)` | `cellToLatLng` | `ToLatLng()`, then `LatitudeDegrees` and `LongitudeDegrees` |
   | `ImmutableArray<LatLng> Boundary(HexCell)` | `cellToBoundary` | `GetCellBoundaryVertices()` |
   | `HexCell CellAt(LatLng, int resolution)` | `latLngToCell` | `H3Index.FromLatLng`, with degrees times `Math.PI / 180` |
   | `HexCell Parent(HexCell, int resolution)` | `cellToParent` | `GetParentForResolution` |
   | `HexCell CenterChild(HexCell, int resolution)` | `cellToCenterChild` | `GetChildCenterForResolution` |
   | `ImmutableArray<HexCell> Children(HexCell, int resolution)` | `cellToChildren` | `GetChildrenForResolution` |
   | `ImmutableArray<HexCell> Disk(HexCell, int distance)` | `gridDisk` | See step 4 |
   | `ImmutableArray<HexCell> ResolutionZeroCells()` | `getRes0Cells` | `H3Index.GetRes0Cells()` |
   | `ImmutableArray<HexCell> Pentagons(int resolution)` | `getPentagons` | `H3Index.GetPentagons` |
   | `ImmutableArray<HexEdge> EdgesFrom(HexCell)` | `originToDirectedEdges` | `OriginToDirectedEdges()`, without `H3Index.Invalid` |
   | `(HexCell Origin, HexCell Destination) EdgeCells(HexEdge)` | `directedEdgeToCells` | `GetDirectedEdgeOrigin`, `GetDirectedEdgeDestination` |
   | `ImmutableArray<LatLng> EdgeBoundary(HexEdge)` | `directedEdgeToBoundary` | `GetDirectedEdgeBoundaryVertices` |

   Keep the order of every array. Throw `ArgumentOutOfRangeException` for a parent resolution finer than the cell's, a child resolution coarser than it, any resolution outside 0 to 15, a latitude or longitude that isn't finite, and a negative disk distance. These checks matter, because the library returns an invalid index for bad input and a `HexCell` must always be valid. The library has its own `LatLng`, so write `using H3LatLng = H3.Model.LatLng;`.

4. Write `Disk` like this. A disk with no pentagon keeps the library's order. A disk that holds one needs the order of the C library's fallback, which stores cells in a hash table and returns its slots in order:

   ```csharp
   private static readonly Direction[] SearchDirections =
       [Direction.J, Direction.JK, Direction.K, Direction.IK, Direction.I, Direction.IJ];

   // The body of Disk, on library types:
   H3Index[] cells = [.. origin.GridDiskDistances(distance).Select(ringCell => ringCell.Index)];
   if (!Array.Exists(cells, cell => cell.IsPentagon))
   {
       return cells;
   }
   var slots = new H3Index[Rings.MaxGridDiskSize(distance)];
   FillSlots(origin, 0, distance, slots, new int[slots.Length]);
   return [.. slots.Where(slot => slot != H3Index.Invalid)];

   private static void FillSlots(H3Index cell, int depth, int maxDepth, H3Index[] slots, int[] depths)
   {
       int slot = (int)((ulong)cell % (ulong)slots.Length);
       while (slots[slot] != H3Index.Invalid && slots[slot] != cell)
       {
           slot = (slot + 1) % slots.Length;
       }
       if (slots[slot] == cell && depths[slot] <= depth)
       {
           return;
       }
       slots[slot] = cell;
       depths[slot] = depth;
       if (depth >= maxDepth)
       {
           return;
       }
       foreach (Direction direction in SearchDirections)
       {
           (H3Index neighbor, _) = cell.GetDirectNeighbour(direction, 0);
           if (neighbor != H3Index.Invalid)
           {
               FillSlots(neighbor, depth + 1, maxDepth, slots, depths);
           }
       }
   }
   ```

   The order of `SearchDirections` matters. Say why in its comment.

5. Write `HexLines`:

   - `int? Distance(HexCell origin, HexCell destination)` calls the library's `GridDistance` and turns a negative answer into null.
   - `LocalIj? ToLocalIj(HexCell origin, HexCell cell)` returns null when `Distance` is null, and calls `CellToLocalIj` otherwise. Both functions fail on exactly the same golden pairs, so this avoids the library's exceptions.
   - `ImmutableArray<HexCell>? StraightPath(HexCell origin, HexCell destination)` returns null when `Distance` is null. Otherwise, on library types:

   ```csharp
   CoordIJK start = origin.CellToLocalIjk(origin).Cube();
   CoordIJK end = origin.CellToLocalIjk(destination).Cube();
   double inverse = distance > 0 ? 1.0 / distance : 0;
   double stepI = (end.I - start.I) * inverse;   // stepJ and stepK are the same for J and K
   for (int step = 0; step <= distance; step++)
   {
       CoordIJK local = RoundToCell(start.I + (stepI * step), start.J + (stepJ * step), start.K + (stepK * step)).Uncube();
       H3Index cell = origin.LocalIjkToCell(local);
       if (cell == H3Index.Invalid)
       {
           path.Add(UnfinishedCell(origin.Resolution, local));
           break;
       }
       path.Add(cell);
   }

   private static CoordIJK RoundToCell(double i, double j, double k)
   {
       int roundedI = RoundAwayFromZero(i);      // (int)Math.Round(value, MidpointRounding.AwayFromZero)
       int roundedJ = RoundAwayFromZero(j);
       int roundedK = RoundAwayFromZero(k);
       double errorI = Math.Abs(roundedI - i);
       double errorJ = Math.Abs(roundedJ - j);
       double errorK = Math.Abs(roundedK - k);
       if (errorI > errorJ && errorI > errorK)
       {
           roundedI = -roundedJ - roundedK;
       }
       else if (errorJ > errorK)
       {
           roundedJ = -roundedI - roundedK;
       }
       else
       {
           roundedK = -roundedI - roundedJ;
       }
       return new CoordIJK(roundedI, roundedJ, roundedK);
   }

   private static H3Index UnfinishedCell(int resolution, CoordIJK local)
   {
       H3Index cell = H3Index.Create(resolution, 0, Direction.Invalid);
       for (int level = resolution; level > 0; level--)
       {
           CoordIJK finer = local;
           bool isOdd = level % 2 == 1;
           local = isOdd ? CoordIJK.UpAperture7CounterClockwise(local) : CoordIJK.UpApertureClockwise(local);
           CoordIJK center = isOdd ? CoordIJK.DownAperture7CounterClockwise(local) : CoordIJK.DownApertureClockwise(local);
           Direction digit = CoordIJK.Normalize(finer - center);
           cell.SetDirectionForResolution(level, digit);
       }
       return cell;
   }
   ```

   The usings are `H3`, `H3.Algorithms`, `H3.Extensions` and `H3.Model`. Don't call the library's own `GridPathCells`: its rounding differs. The library's model types are mutable structs, so use the static `CoordIJK` methods as shown. Explain the copied h3-js bug in the comment of `UnfinishedCell`, and say on `StraightPath` that a path from a pentagon may end early, in a cell that isn't on the line.

6. Write the tests in `AgentWars.Core.Tests`:

   - Link the golden files into the test output with `<None Include="..\reference\h3\*" LinkBase="H3Golden" CopyToOutputDirectory="PreserveNewest" />`.
   - `Support/H3GoldenFile.cs` reads one `<function>.jsonl.gz` file line by line. It checks the case count and the SHA-256 of the uncompressed text against `manifest.json`, so a damaged file fails clearly.
   - `Geometry/HexCellTests.cs`: the `isValidCell`, `getResolution` and `isPentagon` files. `isValidCell` holds 7 invalid strings, including an empty one, which must give null and not an exception. It also holds one valid upper-case string. Test that it prints in lower case.
   - `Geometry/HexGridTests.cs`: the 12 functions in the table above.
   - `Geometry/HexLinesTests.cs`: `gridDistance`, `gridPathCells` and `cellToLocalIj`. A line with an `errorCode` expects null.
   - Test that `CellAt` throws for a coordinate that isn't finite and for resolution 16.
   - Compare coordinates within 1e-9 degrees, and everything else exactly and in order. Collect the first five mismatches with their arguments, then assert that there are none.
   - One test compares the manifest's 18 functions with the list of tested ones, so a new golden file can't go unnoticed.

7. Add notices to `THIRD-PARTY-NOTICES.md`:

   - `## pocketken.H3`: version 4.5.0.1, the project link, and the full `LICENSE` text from the package folder (Apache-2.0, "Copyright 2017 Uber Technologies, Inc."). Say that `AgentWars.Core/Geometry` also adapts the disk order and line algorithms of Uber's H3 C library, with changes.
   - `## NetTopologySuite`: version 2.6.0, the copyright line from its `.nuspec`, and the full text of `License.md` at tag `v2.6.0` of its GitHub repository.

   In `doc/licensing-and-data-v1.md`, say that NetTopologySuite ships because pocketken.H3 depends on it, and settle the open item about polygon functions: this work doesn't use them.

8. In `doc/architecture-v1.md`, under Map and Data, list the four differences and the copied bug, and say that only `AgentWars.Core/Geometry` may call the library.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Geometry"
```

**Commit:** `Add hex geometry that matches the reference on every golden case`

---

## Phase 4: Distances Across Faces and Map Resolutions

### Design

H3 can't measure a pair of cells that are too far apart on the icosahedron. On the global map that's most pairs, so the fallback is the normal case. The reference keeps separate caches for distance, path and range. The port keeps one: a breadth-first search from an origin answers all three.

A search goes only as far as the destination it was asked for, and resumes from there when a later question needs more. Don't run every search to its full depth. Regional maps ask from hundreds of origins, and a full search costs about 25 ms and fills the cache after about 16 origins, so one pass over a map could take many seconds.

### Steps

1. `AgentWars.Core/Geometry/HexSearch.cs`, an internal sealed class. It holds the queue, parents and depths of one origin's search, and exposes `int? DistanceTo(HexCell)`, `ImmutableArray<HexCell>? PathTo(HexCell)` and `int CellCount`.

   - It visits each cell's disk of distance 1 **in the order `HexGrid` returns it**, and records the parent and depth at the first visit.
   - It stops after the disk in which it finds the destination, and keeps its place for the next question. It ends for good when the next cell in the queue is at depth 64 (the reference's `PATH_FALLBACK_MAX_DEPTH`) or the queue is empty.
   - Its own `Lock` covers every read and every step, so threads can share it. Keep the cell count in a `volatile` field, so the cache can read it without waiting for that lock.
   - Use an internal, unlogged disk helper, so one search doesn't log thousands of lines.

2. `AgentWars.Core/Geometry/HexSearchCache.cs`, an internal sealed class that holds searches by origin, under a `Lock`. It finds or adds the origin's search under its lock, asks the search outside it, then takes its lock again and drops the oldest searches while it holds more than 256 origins or 200,000 cells. It always keeps the newest. Add up the cell counts at that point, because a search grows after it is added. Take both limits as constructor parameters, so a test can use small ones. A thread that still holds a dropped search can finish with it safely. Never take the cache's lock inside a search.

3. `AgentWars.Core/Geometry/HexRange.cs`, a static class with one private `HexSearchCache`. A shared cache is safe here, because H3 geometry never changes and the cache never affects an answer:

   | Method | Reference function | Behavior |
   |---|---|---|
   | `int? Distance(HexCell origin, HexCell destination)` | `computeGridDistanceWithPathFallbackPure` | `HexLines.Distance`, then the search |
   | `ImmutableArray<HexCell>? Path(HexCell origin, HexCell destination)` | `computeGridPathCellsPure` | `HexLines.StraightPath`, then the search |
   | `bool IsWithin(HexCell origin, HexCell destination, int maxRange)` | `isWithinGridRangePure`, `isWithinGridRangeSafe` | Compares `Distance` with the range. False when it is null |

   - Return null at once when the two cells have different resolutions, because a search could never reach the other cell.
   - Some reference callers use `computeGridDistancePure` on purpose, without the search. Its counterpart is `HexLines.Distance`. Say so in both comments.
   - The reference's range check falls back to `gridDisk` membership, which is the same set for ranges up to 64. Its "failed disk" result has no counterpart, because a `HexCell` is always valid.

4. `AgentWars.Core/Geometry/MapResolutions.cs`, `public sealed record MapResolutions(int Strategic, int Tactical)`. It replaces the reference's process-wide active map. Code that needs it takes it as a parameter. **Don't add a static "current map".** Port from `src/shared/h3Resolutions.ts` and `getOrderedHexList` in `src/main/mapData.ts`:

   - `static MapResolutions Global`, which is 1 and 4
   - `StrategicParentOf`, `TacticalChildrenOf`, `IsStrategicCell`, `IsTacticalCell`, `StrategicCellAt(LatLng)` and `TacticalCellAt(LatLng)`
   - `AllStrategicCells()`, every resolution 0 cell's children at the strategic resolution, sorted

5. Port the tests of `src/main/h3GridRangePure.test.ts`, `src/main/gameActions/gridRange.test.ts` and `src/shared/h3Resolutions.test.ts` that cover these functions. Leave out the failed-disk tests, for the reason in step 3, and the ferry and strike tests.

   - `HexRangeTests`: distances match `HexLines` where H3 can measure. Asking for the nearest cell first or the farthest first gives the same answers. `IsWithin` agrees with a fresh `HexGrid.Disk`. Every step of a path across faces is one hex.
   - These values come from running the reference at the tag:

   | Origin | Destination | `HexLines.Distance` | `HexRange.Distance` | `HexRange.Path` |
   |---|---|---|---|---|
   | `81083ffffffffff` | `81013ffffffffff` | 2 | 2 | `81083ffffffffff`, `81007ffffffffff` |
   | `81003ffffffffff` | `8130fffffffffff` | null | 8 | `81003ffffffffff`, `8100bffffffffff`, `810a7ffffffffff`, `810afffffffffff`, `81153ffffffffff`, `8115bffffffffff`, `81313ffffffffff`, `81317ffffffffff`, `8130fffffffffff` |
   | `8408005ffffffff` | `8408009ffffffff` | null | 2 | `8408005ffffffff`, `8408001ffffffff`, `8408009ffffffff` |
   | `81003ffffffffff` | `81f2bffffffffff` | null | 23 | 24 cells |

   - `HexSearchCacheTests`: answers stay right after eviction, with limits smaller than one search and with limits that hold a few. Several threads that ask one cache about the same origins get the same answers as one thread.
   - `MapResolutionsTests`: with 3 and 6, a strategic hexagon has 343 tactical children, and each has it as its parent. The global list has 842 cells, in order.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Geometry"
```

**Commit:** `Measure hex distances and paths across icosahedron faces`

---

## Phase 5: Terrain Cover Rules

### Steps

Work in `AgentWars.Core/Terrain`. The sources are `src/shared/terrainCoverRules.ts`, and `normalizeDbTerrainKindToTacticalCategory` in `src/shared/tacticalTerrainMovement.ts`.

1. `TacticalMovementCategory.cs`: an enum with `Plains`, `Forests`, `Mountains`, `Wetlands`, `Desert`, `Arctic`, `Coastal` and `Water`.

2. `TerrainCategories.cs`: `static TacticalMovementCategory FromTerrainKind(string? kind, string? parentTerrain)`. Compare in lower case, with `ToLowerInvariant`. `water`, `coastal`, `desert` and `arctic` map to themselves. `forest`, `mountain` and `wetland`, singular or plural, map to the plural category. Any other text is plains. Empty or null text is water when the parent is `water`, `sea` or `ocean`, and plains otherwise. Don't trim, because the reference doesn't.

3. `TerrainCoverShooter.cs` is an enum (`Surface`, `Air`). `TerrainCoverPair.cs` is a `readonly record struct` with `int Surface` and `int Air`. `TerrainCoverPlace.cs` is a sealed record with `init` properties `TerrainKind`, `IsUrban`, `IsRubble`, `IsRugged` and `IsCity`.

4. `TerrainCoverRules.cs`, a static class with these values from the reference code:

   | Source of cover | Surface | Air |
   |---|---|---|
   | Forests | 2 | 1 |
   | Mountains | 2 | 0 |
   | Wetlands | 1 | 0 |
   | Every other category | 0 | 0 |
   | Urban or rubble | 2 | 1 |
   | City | 2 | 1 |
   | Rugged | 2 | 0 |

   - `PairFor(TerrainCoverPlace)` takes the larger value in each column across every source that applies. It reads the category with the parent terrain `land`.
   - `CoverFor(TerrainCoverPlace, TerrainCoverShooter)` returns one column.
   - `ShooterForUnitType(string unitType)` returns `Air` for exactly `air`, and `Surface` otherwise. Unit types stay text until they're ported.

5. Port the tests of `terrainCoverRules.test.ts`, except the two about tooltip text and the one about the source label. Add tests for `FromTerrainKind`: plural and upper-case kinds, an unknown kind, and an empty kind on water and on land.

6. Check the cover numbers in `doc/combat-rules-v4.md`. If they disagree, the reference code wins and the document gets fixed. Leave its TypeScript symbol names until the parity gate.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~AgentWars.Core.Tests.Terrain"
```

**Commit:** `Add the terrain cover rules`

---

## Phase 6: Map Extent

### Design

This is display math, so it goes in `AgentWars.Presentation/Map`. The reference keeps its draw reference in module variables. The port uses an object that its owner holds, because the host, a client and parallel tests can share one process.

### Steps

1. Create `AgentWars.Presentation.Tests`, modeled on `AgentWars.Core.Tests.csproj` without the golden files, with a reference to `AgentWars.Presentation`. Add it to `AgentWars.slnx`.

2. `WebMercator.cs`, from `src/shared/webMercator.ts`: `const double MaxAbsLatitude = 85.05112877980659`, `AlignLongitude`, `AlignRing` and `AlignRun`, the counterparts of `alignLongitudeToReference`, `alignRingToReference` and `alignLatLngRun`. A gap of exactly 180 degrees stays as it is.

3. From `src/shared/mapExtent.ts`, one type in each file:

   - `LongitudeInterval`: a record struct with `West`, `East`, `ReferenceLongitude` and `CrossesAntimeridian`.
   - `MapExtentBox`: a record struct with `South`, `West`, `North`, `East` and `ReferenceLongitude`.
   - `MapExtent`, static: `IntervalFromCenters` (`longitudeIntervalFromCenters`), `BoxForHexes` (`mapExtentBoxForHexes`) and `BattleReferenceLongitude` (`battleDrawReferenceLng`). Each returns null where the reference does. Keep its strict `>` when comparing gaps, so ties pick the same side.
   - `MapExtentKey`: a record struct with the map ID, cell count, first cell and last cell, in place of the reference's joined string. The two cells are `HexCell?`, and null for an empty list. `For(string mapId, ImmutableArray<HexCell> cells)` builds one. `ShouldApply(MapExtentKey? applied, MapExtentKey next, bool isRefit)` is true on a refit or a different key.
   - `DrawReference`: a sealed class with settable `RegionalLongitude`, `BattleLongitude` and `IsBattleSuspended`. Its computed `Longitude` follows `drawReferenceLng`: the battle value when it's set and not suspended, otherwise the regional one.

4. Port every test of `webMercator.test.ts` and `mapExtent.test.ts`. Add one for `BoxForHexes`, which the reference doesn't test. Use the resolution 4 children of `810dbffffffffff` plus the disk of distance 3 around each, without repeats: 607 cells. These values come from running the reference at the tag. Compare them within 1e-9:

   | Value | Expected |
   |---|---|
   | Interval west and east | 169.54567230385237 and 199.07532476494924 |
   | Reference longitude, in both | 184.3104985344008 |
   | Crosses the antimeridian | true |
   | Box south and north | 61.77836247674069 and 73.7088392756418 |
   | Box west and east | 168.80240688983733 and 199.71292651537124 |

5. Add `dotnet test AgentWars.Presentation.Tests` to `AGENTS.md`. Update what `doc/architecture-v1.md` says about the presentation project and the test projects.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests
```

**Commit:** `Add map extent and Web Mercator helpers`

---

## Phase 7: Naming Contract and Check

### Steps

1. Write `doc/naming-conventions.md`, one C# contract that replaces both reference naming documents. Start from rule 14, and adapt `doc/naming-conventions.md` and `doc/naming-conventions-contract-v1.md` at the tag. Cover scope, casing, role suffixes and their meanings, frozen values, approved abbreviations, numbers in names, what the check covers, and a reviewer checklist. Include what the code already does:

   - Constants and `static readonly` fields are PascalCase, also when private. Other private fields are `_camelCase`.
   - A record's positional parameters are PascalCase, because they become properties.
   - Test methods are PascalCase without underscores, and don't need an `Async` suffix.
   - Identifiers say strategic or tactical, never `Res1` or `Res4`. Pack file names keep `res1` and `res4`.

2. Shorten `.cursor/rules/14-naming-conventions.mdc` to its main points, and link to the contract as the authority. Keep its front matter, the casing table, the banned and allowed suffixes, the rule to use the reference's word, and the frozen strings.

3. Create the test project `AgentWars.Guardrails.Tests`, with no project reference, and add it to `AgentWars.slnx`. It needs `Microsoft.CodeAnalysis.CSharp` 5.3.0 to read C# syntax. `Support/RepositoryFiles.cs` finds the repository root by walking up from `AppContext.BaseDirectory` to the folder that holds `AgentWars.slnx`. It lists the `*.cs` files in the `AgentWars.*` folders and skips `bin`, `obj` and `.godot`.

4. `Naming/NamingRules.cs` takes a relative path and source text, and returns violations with file, line, rule and name. `Naming/NamingRulesTests.cs` gives it small good and bad sources, at least one of each for every rule. `Naming/RepositoryNamingTests.cs` runs it on the repository and prints every violation:

   | Rule | Detail |
   |---|---|
   | Namespace | Equals the folder path, with dots |
   | File name | A file that declares types has one with the file's name |
   | Types, methods, properties, events, enum members, local functions | PascalCase. An interface starts with `I` and a capital |
   | Fields | PascalCase when constant, `static readonly` or not private. Otherwise `_camelCase` |
   | Parameters and locals | camelCase, or PascalCase for a record's positional parameters. Allow `_` and a leading `@` |
   | `Async` | A method that returns `Task` or `ValueTask` ends in `Async`, except `[Fact]` and `[Theory]` methods |
   | Banned suffixes | No type ends in `Utils`, `Impl`, `Manager`, `Service`, `Processor` or `Controller` |
   | Numbers | No name contains `Tool`, `Milestone`, `Phase` or `Step` followed by a digit, or `Res1` or `Res4` |

   Exempt members marked `override` (such as Godot's `_Ready`) and explicit interface implementations. Exempt `AgentWars.Host/Program.cs` from the namespace and file name rules, because it has top-level statements. Keep exemptions in one commented list.

5. If the check finds a real violation, fix the identifier. Don't add an exemption for it.

6. Update the index and **Growing the Suite** rows in `doc/README.md`, Guardrails and the test projects in `doc/architecture-v1.md`, the test command in `AGENTS.md`, and the tools that don't ship in `doc/licensing-and-data-v1.md` (Roslyn, MIT).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
```

Then give one private field a bad name, see the repository test fail and name it, and undo the change.

**Commit:** `Add the C# naming contract and its check`

---

## Phase 8: Godot, Project Reference and Notices Checks

### Steps

1. Create `Directory.Build.targets` in the repository root. It fails the build when any port project except the client can see a Godot assembly, directly or through another project or package:

   ```xml
   <Project>
     <!-- Only the client may reference Godot. The name test leaves learning/HexToy alone, which also reads this file. -->
     <Target Name="RejectGodotReference" AfterTargets="ResolveAssemblyReferences"
             Condition="$(MSBuildProjectName.StartsWith('AgentWars.')) and '$(MSBuildProjectName)' != 'AgentWars.Godot'">
       <ItemGroup>
         <GodotReference Include="@(ReferencePath)" Condition="$([System.String]::Copy('%(Filename)').StartsWith('Godot'))" />
       </ItemGroup>
       <Error Condition="'@(GodotReference)' != ''" Code="AW0001"
              Text="$(MSBuildProjectName) must not reference Godot, directly or through another project: @(GodotReference->'%(Filename)', ', ')." />
     </Target>
   </Project>
   ```

2. `AgentWars.Guardrails.Tests/Projects/ProjectReferenceTests.cs` reads each `AgentWars.*/*.csproj` as XML and compares its project references with a fixed table. `Core` has none. `Host` and `Presentation` have `Core`. `Godot` has `Host` and `Presentation`. `Guardrails.Tests` has none. Each other test project has only the project it tests. A project that isn't in the table fails the test.

3. `AgentWars.Guardrails.Tests/Projects/GeometryLibraryTests.cs` fails when a C# file outside `AgentWars.Core/Geometry` has a `using` for the `H3` namespace or one below it, including `global`, `static` and alias forms, or a qualified name that starts with `H3.`. The package reaches every project that references `Core`, so the compiler doesn't stop this. Read the names with Roslyn, as the naming check does, so comments and text don't count. Test the check with one good and one bad source.

4. `AgentWars.Guardrails.Tests/Notices/`:

   - `NoticesFile.cs` splits the markdown into sections by `##` heading.
   - `ShippedPackages.cs` finds what ships. For `Core`, `Host` and `Presentation`, read `obj/project.assets.json` and take every entry in `libraries` whose `type` is `package`, which includes indirect packages. The key is `name/version`. For the client, read the version in `Sdk="Godot.NET.Sdk/<version>"` and require `GodotSharp` at that version, plus every `PackageReference` in the project file. `GodotSharpEditor` and `Godot.SourceGenerators` don't ship.
   - `NoticesTests.cs` requires a section for each shipped package that holds its version and the word `Copyright`. The heading is the package name, as in today's `GodotSharp` section. It also requires these credits:

   | Heading | Text |
   |---|---|
   | `Natural Earth` | `Made with Natural Earth.` |
   | `GMTED2010` | `courtesy of the U.S. Geological Survey` |
   | `EarthEnv Consensus Land Cover` | `Creative Commons Attribution-NonCommercial 4.0 International License` and `https://www.earthenv.org/landcover` |
   | `EarthEnv Topography` | `10.1038/sdata.2018.40` |
   | `CHELSA` | `Creative Commons Zero 1.0 (CC0 1.0)` |
   | `Data-generation tools` | The eight license sentences under that heading in the reference's `scripts/thirdPartyNotices/noticeCheck.cjs` |

   Test the check itself with a text that lacks a section and one that has an old version. Say in a comment that a vendored file or a new dataset needs an entry here. There are no vendored files yet.

5. Update Guardrails in `doc/architecture-v1.md`, the checks in `doc/licensing-and-data-v1.md` (the notices check is built, any release check isn't), and the notices item in `AGENTS.md`, which should say that a new dataset or vendored file also needs an entry in the check.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet build learning/HexToy/HexToy.slnx
```

Then prove that the Godot check works. Add `<PackageReference Include="GodotSharp" Version="4.7.2" />` to `AgentWars.Core.csproj`, run `dotnet build AgentWars.Host`, see error `AW0001`, and undo the edit by hand. Run `dotnet build` again so the assets files are right.

**Commit:** `Check for Godot references, project references and missing notices`

---

## Phase 9: Automatic Checks on Pull Requests

### Steps

1. Create `.github/workflows/checks.yml`:

   ```yaml
   # Builds the solution and runs every automated test and check on Windows and Linux for each pull request.
   # Needs no model key, no Godot program and no raw map sources. The Godot load check runs by hand.
   name: Checks

   on:
     pull_request:
     workflow_dispatch:

   concurrency:
     group: checks-${{ github.ref }}
     cancel-in-progress: true

   permissions:
     contents: read

   jobs:
     checks:
       name: Build and test (${{ matrix.os }})
       runs-on: ${{ matrix.os }}
       timeout-minutes: 30
       strategy:
         fail-fast: false
         matrix:
           os: [windows-2025, ubuntu-24.04]
       steps:
         - name: Check out
           uses: actions/checkout@v7

         - name: Set up .NET
           uses: actions/setup-dotnet@v6
           with:
             dotnet-version: "10.0.x"

         - name: Set up Python
           uses: actions/setup-python@v7
           with:
             python-version: "3.13"
             cache: pip
             cache-dependency-path: |
               tools/**/requirements.txt
               tools/pipeline-constraints.txt

         - name: Build
           run: dotnet build AgentWars.slnx

         - name: Test
           run: dotnet test AgentWars.slnx --no-build

         - name: Check the map packs
           run: python -m tools.generated_packs verify

         - name: Install pipeline packages
           run: python -m pip install -r tools/basemap_pipeline/requirements.txt -c tools/pipeline-constraints.txt

         - name: Test the pipelines
           shell: bash
           run: |
             python -m unittest discover -s tools/tests -t . -p "test_*.py"
             for name in terrain weather regional basemap naming; do
               python -m unittest discover -s "tools/${name}_pipeline/tests" -t . -p "test_*.py"
             done
   ```

   These action versions run on Node 24. Don't use older ones such as `checkout@v4`, which run on Node 20, because GitHub is retiring it.

   It has no path or branch filter, because every pull request is checked. GitHub runs `bash` steps with `-e`, so one failing suite fails the step.

2. This will be the solution's first run on Linux. Search the projects and tests for backslashes in paths that code opens, file names whose case doesn't match `git ls-files`, and `\r\n` in compared text. Fix what you find.

3. Update Guardrails in `doc/architecture-v1.md`. Add a short paragraph to Building and Testing in `AGENTS.md`: what the checks run, that the Godot load check isn't among them, and that a new test project or check must work on both systems.

### Verify

Nothing before the pull request proves that the workflow works. Check that the file parses. If PyYAML is missing, install it in a virtual environment in your scratch folder:

```powershell
python -c "import yaml, pathlib; print(list(yaml.safe_load(pathlib.Path('.github/workflows/checks.yml').read_text())['jobs']))"
dotnet build AgentWars.slnx
python -m tools.generated_packs verify
```

Say in your report that the workflow hasn't run yet. Whoever opens the pull request must read both results. A failing check means that this work isn't done.

**Commit:** `Run the build, tests and checks on every pull request`

---

## Phase 10: Remaining Documents

### Steps

1. Search `doc/`, `README.md`, `AGENTS.md` and `.cursor/rules/` for text that this branch made wrong, such as "Not built yet", "no reference rules yet", "not in this repository yet", and links to reference documents that now have a copy here. The host loop is still a stub, with the seat ceiling at six. Terrain cover and hex geometry are ported, but no game uses them yet.

2. In `doc/devleopment-plan-godot-v2.md`, add an outcome note for this milestone in the style of the G2.1 one. Say what was built, the H3 differences and their fixes, and what was left for later and why. Say that the geometry passed its ported tests and golden files, and that nothing was compared with recorded turns. Say whether the pull request checks have run. Say that the shared seat ceiling rose from four to six and that each map's own maximum waits for G3.1. Record the lines and test files ported, which the plan asks for at the first core review.

3. Check that `doc/agent-effectiveness.md` has a row for each piece of work. Write `Not recorded` where a count is missing.

4. Check that `AGENTS.md` has every command from the **Verify** sections that a developer needs.

### Verify

Confirm that the target of each relative link you added or changed exists. Then run `dotnet build` and `dotnet test AgentWars.Guardrails.Tests`.

**Commit:** `Update the documents for the map data and shared geometry`

---

## Risks

| Risk | What to do |
|---|---|
| The first push is about 475 MB | No file is near GitHub's 100 MB limit. If the push times out, try again. Don't switch to Git LFS without asking |
| Each check downloads about 500 MB twice, and a private repository has limited free minutes | New pushes cancel older runs. Report the first run's time, so the user can judge the cost |
| A test passes on Windows and fails on Linux | Likely on the first run. Fix the cause. Don't skip the test on one system |
| A copied pipeline module is over the preferred file size | Leave it. The plan for this milestone is to change only what the new location requires |

## Done When

- `python -m tools.generated_packs verify` passes, and the packs are identical to the reference's at the tag.
- All five pipelines' tests pass from `tools/`, with no Node, raw data or database.
- `SeatList.MaxSeats` is 6, no code or test treats four as the top or five as invalid, and a six-seat stub match finishes.
- All 18 golden files pass, with no skipped case.
- The naming, Godot, project reference, H3 use and notices checks pass, and each was seen to fail on a deliberate mistake.
- Nothing outside `AgentWars.Core/Geometry` uses an `H3` namespace, and there is no static "current map".
- The final review has run every suite, and the pull request's checks pass on Windows and Linux.
