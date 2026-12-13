# Execution Plan: The Map Proof

## Goal

Deliver Milestone G2.4 of `doc/devleopment-plan-godot-v2.md`. The Godot client opens to a tilted 3D map with real relief, for the global map and Western Europe. The player can pan, zoom, rotate and click it, change the projection and the exaggeration, and open one battle. The elevation tiles behind it are built by a new pipeline step and committed.

Read the decisions log (`.spec/2026-12-12-feature-vg2-4-map-proof-decisions.md`) first. Its `User` rows are binding.

| Phase | Result | Depends on |
|---|---|---|
| 1 | The current client shell exports to Windows and starts | Nothing |
| 2 | The elevation tile format and the pipeline step that writes it | Nothing |
| 3 | Elevation packs for the global map and Western Europe | 2 |
| 4 | C# reads the elevation packs | 2, 3 |
| 5 | Projections, and the frame that places a map in the 3D world | Nothing |
| 6 | Heights, water, cells and border distances laid out on a frame | 4, 5 |
| 7 | The drawn ground on the CPU, and picking checked against the golden cells | 6 |
| 8 | The 3D terrain, the camera and endless scrolling | 7 |
| 9 | Territory, fog, selection and clicking | 8 |
| 10 | Tokens, a stack, trees and a route across 180° | 9 |
| 11 | One battle | 10 |
| 12 | The test panel | 11 |
| 13 | Frame rate measurements and the exported map build | 1, 12 |
| 14 | Documents | All above |
| **STOP** | **The user tries the map** | 1 to 14 |
| 15 | Elevation packs for the other 22 maps, and the final choices recorded | The user's acceptance |

## The Stop Before the Last Phase

**An implementing agent must halt after Phase 14.** It must not start Phase 15, build packs for other maps, or write that the map was accepted. Only the user accepts the map.

Phase 15 may start only when the decisions log has rows with Source `User` that accept the map's look, its default exaggeration and its projection. An agent never adds such a row. A passing measurement, a good screenshot or an `Agent` row is not acceptance.

When you halt, end your report with this section, with real values filled in:

1. **How to start it.** The path of the exported program from Phase 13, and the command that runs it from the repository.
2. **What to judge:**
   - Does the relief read at a glance when zoomed out, at middle distance and close up, on both maps?
   - Does relief hide borders, tint, trees or tokens, while rotating with Q and E, on Default and High?
   - Is Default right for each map and for the battle? Which number would be better?
   - Web Mercator or Miller? Look at Greenland, Scandinavia and Antarctica.
   - Pan across the Pacific. Do the route, the borders and a selected hex cross 180° normally?
   - Zoom the global map all the way out, then pan and rotate it. The zoom stops before the east and west ends of the world could show, so you never see the whole world at once. Is the widest view wide enough? The map still ends at the north and south, as a regional map does on every side. Is that fine?
   - Open a battle on a steep hex. Does the ground look blocky? That decides whether one zoom finer is worth about three times the size.
3. **The measurements** of Phase 13, and anything that failed.
4. **What happens next.** The user's answers go into the decisions log as `User` rows. Requested changes are made before Phase 15. Phase 15 then builds the remaining packs.

If the user rejects the relief, follow **If relief fails** in the development plan: first lower the exaggeration and the mesh detail, then keep the tilted camera over a flat map.

## Out of Scope

Don't build these, and don't leave empty versions of them: the minimap, hex tooltips, the terrain legend, real tokens or hint art, place names, coastlines and admin borders from the vector packs, roads and rails, order editing, order arrows beyond one sample route, host or protocol code, rules, the Settings screen, levels of detail, a terrain plugin, sound, and exports for macOS and Linux. The check that joins the map with model calls and saves (development plan, Check Before Step 3) waits for G2.3.

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type member except an `override`, including private fields, enum members, constructors and test methods. Copy the layout of `AgentWars.Presentation/Map/WebMercator.cs`. Python uses the docstring layout of `tools/basemap_pipeline/pack_writer.py`. **The code in this plan leaves comments out only to save space.**
2. Run everything from the repository root, and do the phases in order. Commit only if your run's instructions permit it: one commit per phase, after its **Verify** section passes, staged by file name.
3. Never put phase numbers or other labels from this plan in commits, code, configuration, `doc/` or the decisions log. Keep milestone names such as G2.4 out of commits, code and configuration.
4. `AgentWars.Core` is not changed by this plan, and it never loads a heightmap. Another branch is changing it at the same time.
5. Logic with no Godot type goes in `AgentWars.Presentation`, under the folder each phase names, with tests. `AgentWars.Godot` only creates nodes, uploads textures and passes input on.
6. `AgentWars.Presentation` doesn't log. `AgentWars.Godot` logs with `GameLog`, never `GD.Print`.
7. No static field holds a map, a pack or a surface. Pass them as parameters.
8. Nothing may read `F:\Data` except the pipeline commands that you run by hand. Never write to that folder. Tests, builds and pull request checks must pass without it, without Godot and without a graphics card.
9. Build with no warnings, don't suppress one to get a clean build, and don't use the null-forgiving `!` except on node fields set in `_Ready`, as `CameraRig` in `learning/HexToy` does. Expect CA1819 (don't return arrays from properties): expose `ReadOnlyMemory<T>` or `ImmutableArray<T>`, and wrap a large array without copying it through `ImmutableCollectionsMarshal.AsImmutableArray`.
10. Keep files at 600 lines or fewer and methods at six parameters or fewer.
11. Use plain loops in `_Process` and in the per-texel code, not LINQ.
12. Godot runs the last built assembly, so build before each run. Godot exits with 0 after script errors, so read its output for `ERROR:`, `SCRIPT ERROR:` and `WARNING:`.
13. Commit each `.uid` and `.import` file beside its source. Run the import command once after you add a script or shader, so that Godot writes the `.uid`.
14. Run only the tests that each phase names. The final review runs the full suites and the load check.
15. From Phase 8 on, each phase asks for screenshots of what it built. They are how you see your own work, and they are not a test suite. Save them to your scratchpad, open each one with an image reader, and describe what you saw in your report. Never commit one.
16. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in your phase's row. Add a `G2.4 Map Proof` table with the first phase, in the layout of the G3.1 one. Name rows by what they build, and leave the hours blank.
17. If the code must differ from this plan, make the change, then log it as a decision.
18. Stop and report, instead of working around it, when a projection or picking check fails and you can't find a bug that explains it. The user decides those.

In the commands below, `$SCRATCH` is your scratchpad folder. Set `GODOT_PATH` first in each new shell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
```

## Facts Checked While Planning

These were tried in throwaway code outside the repository, on the development machine, with real heights. Trust these.

**Frame rate.** A plain grid mesh is fast enough on the GTX 1060, so this plan has no levels of detail. Each test drew 256 chunks, 20,000 cone trees in 64 batches and 200 coins, with no antialiasing, one shadow split and the frame cap off. The window was 1,920 by 1,061.

| Map and grid | Whole map | Middle | Close |
|---|---|---|---|
| Global, 2,048 by 1,501 | 10.2 ms | 7.0 ms | 3.9 ms |
| Western Europe, 2,048 by 1,921 | 12.0 ms | 11.4 ms | 6.1 ms |
| Western Europe, 1,024 by 960 | 7.4 ms | 6.8 ms | 3.7 ms |

The "whole map" view of the global map can no longer be reached, because the camera now stops before it (Phase 8). Its numbers are an upper limit for the widest view that is allowed.

These are averages. The slowest 1% of frames took up to 15.6 ms. With four shadow splits and 4x MSAA the whole global map took 22 ms, which would miss the target of 16.7 ms. Use one shadow split (`Orthogonal`).

**Texture format.** `Image.Format.R16` works in Godot 4.7.2 with `GenerateMipmaps`, linear filtering and reads in the vertex shader. The shader sees 0 to 1, so a height is stored as meters plus 12,000 and read as `texture(...).r * 65535.0 - 12000.0`. No floating-point texture is needed.

**Cells.** `HexGrid.CellAt` answers about 800,000 points a second on one thread. Filling a grid by comparing the edges of 64-texel blocks (Phase 6) took 0.9 seconds for 8,192 by 6,006 texels and 0.12 seconds for Western Europe, in a Debug build on all threads. No texel was wrong in 400,000 random checks of each.

**Loading.** `GameMapLoader.Load` took 4.5 seconds for the global map and 1.3 for Western Europe in a Debug build.

**Jagged borders.** Borders drawn by comparing neighboring cell IDs look like stairs when the camera is close. Phase 6 therefore stores a distance to the border.

**Token height.** This was calculated for a coin of radius 1.6 units at each hex center, from every direction, at a camera tilt of 55°, leaving out hexes beyond 84° latitude. The units are those of Phase 5. To keep the coin's center from being hidden by relief, it must hover this far above the highest ground under it:

| Map | Default | High |
|---|---|---|
| Global | 0.53 | 1.62 |
| Western Europe | 0.26 | 1.43 |

**Antarctica has a gap in the source.** The GMTED2010 files have no heights between 56°S and 70°S, so land there reads as sea level, with a cliff of about 2,000 m at 70°S. The global elevation grid in the same folder also ends at 56°S. Filling the land there from its neighbors with `rasterio.fill.fillnodata` cut the average step at 70°S from 2,010 m to 11 m, in 45 seconds. The existing hillshade reads the same source, and this plan leaves the hillshade alone.

**Polar hexes.** Some hexes have their centers beyond 85.05°, the limit of Web Mercator: at least two on the global map, and five in Eastern Europe, which are sea.

**Sizes.** With the delta coding of Phase 2, the world is 18 MB at zoom 5 and 60 MB at zoom 6, and Western Europe is 13 MB at zoom 8. Battle tiles for all 23 regions come to about 308 MB. Phase 2 stores a water mask and a wider margin as well, so expect somewhat more.

**Exporting.** These were tried with `--export-pack`, which needs no templates:

- Without a solution file beside the project, Godot prints `no solution file exists`, exports anyway and leaves the C# out. A solution named after the assembly, `AgentWars.Godot.slnx` in `AgentWars.Godot/`, fixes it.
- Godot builds the configuration `ExportRelease`. The minimal `.slnx` of Phase 1 works.
- The real client, with its reference to the `AgentWars.Host` program, got through this export for `net10.0` without an error. Nobody has started an exported program yet.

**Test hexes.** In Western Europe, `831f9dfffffffff` is steep (the central Alps) and `831969fffffffff` is flat (the Netherlands). On the global map, `813c3ffffffffff` holds the Himalaya and `816abffffffffff` the Congo basin.

**Memory.** Processing blocks in ten parallel processes ran out of memory, because each one held the whole ocean. Keep the pipeline in one process.

---

## Phase 1: Trial Export of the Client Shell

The client is still a shell, so a failure here is about the toolchain and nothing else.

### Steps

1. **Install the export templates.** Skip this when `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\version.txt` exists and reads `4.7.2.stable.mono`.
   - Download `Godot_v4.7.2-stable_mono_export_templates.tpz` (1,202,598,411 bytes) and `SHA512-SUMS.txt` to `$SCRATCH` from the `4.7.2-stable` release: `gh release download 4.7.2-stable --repo godotengine/godot --pattern <name> --dir <folder>`.
   - Compare the SHA-512 sum (`Get-FileHash -Algorithm SHA512`) with the file's line. **If they differ, stop and report.** Don't try another source.
   - The file is a zip. Unpack it into its own new folder in `$SCRATCH`, then move the contents of its `templates` folder to the folder above.
2. Add `AgentWars.Godot/AgentWars.Godot.slnx`:

   ```xml
   <!-- Godot leaves the C# out of an export unless a solution with the assembly's name sits beside the project. Build with AgentWars.slnx. -->
   <Solution>
     <Project Path="AgentWars.Godot.csproj" />
   </Solution>
   ```
3. Add `AgentWars.Godot/export_presets.cfg` with one preset, `Windows`: platform `Windows Desktop`, `runnable=true`, `export_filter="all_resources"`, an empty `export_path`, `binary_format/architecture="x86_64"`, `binary_format/embed_pck=false`, `dotnet/include_scripts_content=false`, `dotnet/include_debug_symbols=false`, `dotnet/embed_build_outputs=false`. Commit no machine path and no signing option.
4. Add `tools/export_client.py`, modeled on `tools/check_scene.py`. Run it as `python -m tools.export_client`, because `python tools/export_client.py` can't import from `tools`. It:
   - takes `--output`, which defaults to `dist/windows`, and refuses a folder that isn't empty unless `--clean` is given. `--clean` may delete only a folder under `dist/`;
   - runs Godot with `--headless --path AgentWars.Godot --export-release Windows <output>/AgentWars.exe`, with the output as an absolute path;
   - fails on an error line, a nonzero exit code, a missing `AgentWars.exe`, or no `AgentWars.Godot.dll` anywhere in the output;
   - starts the exported program with `--headless --quit-after 120`, and fails unless it prints the ready line of `check_scene.py` and no error line.

   Import `find_problems` from `tools.check_scene` instead of copying it. If the exported program returns no output, turn on the preset's console wrapper (`debug/export_console_wrapper`) and start that program.
5. Put pure decisions (which folder may be cleaned, what counts as a failed export) in functions, and test them in `tools/tests/test_export_client.py` without starting Godot.
6. Add the command and the template setup to `AGENTS.md` (Commands and Godot Setup). `dist/` is already ignored.

### Verify

```powershell
dotnet build
python -m unittest discover -s tools/tests -t . -p "test_export_client.py"
python -m tools.export_client --clean
git status --short
```

`git status` shows no file under `dist/` or `.godot/`. **If the exported program can't start, stop and report the output.** This is the failure that the milestone wants to find early.

**Commit:** `Export the client shell for Windows and start it`

---

## Phase 2: Elevation Tiles in the Pipeline

### The Format

Each map has a folder, `data/generated/elevation/<map id>/`. It holds `elevation_pack.json.zip` and one zip for each partition that has tiles, named by `ancestor_key` in `tile_partitions.py`, as the hillshade does. Tiles use the same XYZ grid of 256 by 256 pixels.

| Map | Strategic zoom | Battle zoom |
|---|---|---|
| Global (resolution 1) | 5 | 6 |
| Larger regions (resolution 2) | 5 | 7 |
| Smaller regions (resolution 3) | 6 | 8 |

**One tile** is a member named `{z}/{x}/{y}.bin`, deflated at level 9. Its content before compression is exactly 139,264 bytes:

| Bytes | Content |
|---|---|
| 65,536 | The low byte of each delta, row by row from the north-west |
| 65,536 | The high byte of each delta |
| 8,192 | The water mask, one bit for each pixel, highest bit first (`numpy.packbits`). 1 is water |

A height is a whole number of meters as a signed 16-bit value. A delta is the height minus the height to its left. In the first column it is the height minus the one above, and the first pixel's delta is its own height. Deltas wrap at 16 bits.

**Water.** A pixel is water when at least half of it is. Sea pixels are set to 0 m. **Lake pixels keep their source height**, because a lake at 0 m would be a pit in a mountain range. Land below sea level keeps its negative height.

**The manifest** is the member `elevation_pack.json`, with sorted keys:

```json
{"schema_version": "1.0.0", "map_id": "western_europe", "strategic_zoom": 6, "battle_zoom": 8,
 "settings_hash": "...", "sources_hash": "...",
 "partitions": {"z3_x3_y2": "<sha256 of the zip>"},
 "tiles": ["6/31/20"], "ocean_tiles": ["6/30/20"]}
```

`ocean_tiles` names each covered tile that is all sea and is not stored. A tile in neither list isn't covered by the pack.

### Steps

1. `write_stored_zip` in `pack_writer.py` gets a keyword argument `deflate: bool = False`. With it, members use `ZIP_DEFLATED` and `compresslevel=9`. The default must write the same bytes as before.
2. `tools/basemap_pipeline/elevation_tiles.py`: `encode_tile(heights: np.ndarray, water: np.ndarray) -> bytes` and `decode_tile(payload: bytes) -> tuple[np.ndarray, np.ndarray]`. Both refuse a wrong shape or length with a `ValueError`.
3. `tools/basemap_pipeline/elevation_coverage.py`:
   - `zooms_for(resolution: int) -> ElevationZooms`, the table above.
   - `strategic_tiles(cells, zoom)`: for the global map, every tile. For a region, every tile that touches its camera box (`map_extent_box_for_hexes`) grown by 8% of its width and height on each side, after `boxes_within_world`. Clamp latitudes to the Mercator limit, and take every column when the grown box is 360° wide or more.
   - `battle_tiles(cells, zoom)`: for each strategic cell, the box of its boundary with longitudes aligned to its center, grown by 35% of its width and height on each side. Take every tile that touches it, and wrap the column. A cell that contains a pole, or whose aligned box is wider than 180°, takes every column of its rows. For the global map, take every tile.
4. `tools/basemap_pipeline/polar_gap.py`: `fill_polar_gap(world_dem, ocean_shapefile, destination)`. Copy `dem_30s.tif`, then work on rows 17,520 to 19,219, which run from 56°S to just south of 70°S:
   - rasterize the Natural Earth ocean on the same grid;
   - set sea pixels without data to 0;
   - fill the remaining land pixels without data with `rasterio.fill.fillnodata(..., max_search_distance=1200, smoothing_iterations=0)`;
   - write only the pixels that had no data;
   - build the same overviews as `build_world_dem`, last.
5. `tools/basemap_pipeline/elevation_pack.py`: an `ElevationPackRequest` dataclass, and `write_elevation_pack(request) -> dict[str, int]`, which works in blocks of 4 by 4 tiles in one process:
   - **Source.** The filled 30-arc-second raster for zooms 5 and 6, and for any block whose south edge is below 55°S. The 7.5-arc-second mosaic otherwise. Read with `read_dem_3857` and `Resampling.average`, then `numpy.rint`.
   - **Water.** Ocean and lakes separately, each through `water_coverage` with the same supersampling as the hillshade. Cache both projected geometries in the work folder, as `load_water_geometry_3857` does. Don't use that function itself, because it merges sea and lakes.
   - Print one progress line for each block row, and the total bytes for each zoom at the end.
   - Refuse a partition zip above 95 MB, because GitHub refuses files above 100 MB.
6. Two commands, in a new `elevation_cli.py` with its own parser, as `vector_cli.py` has. `basemap_cli.py` is already 519 lines long.
   - `sources --gmted-dir --data-root --work`: writes `dem_30s.tif` with `build_world_dem` when it is missing, then `dem_30s_filled.tif`. It needs the mosaics that `basemap_cli sources` writes.
   - `pack --map <id> --gmted-dir --data-root --work --output`: any map ID, including `global`.
7. Tests in `tools/basemap_pipeline/tests`, with small synthetic arrays and no source data:
   - A tile survives encoding and decoding: negative heights, the extremes -32,768 and 32,767, and a mixed mask. Assert some bytes of one small known pattern by hand, because C# reads the same layout.
   - Coverage: the battle tiles of Western Europe hold every boundary point of every tactical cell in the footprint (`battle_footprint`) of every strategic hex. Read the committed manifest.
   - Coverage across 180° (Australia and New Zealand), and the polar cells of Eastern Europe.
   - The gap fill on a small made-up raster: sea becomes 0, land is filled, and known pixels don't change. Keep the fill itself in a function that takes arrays.
   - A pack of two made-up tiles has the right manifest, and writing it twice gives the same bytes.
   - `write_stored_zip` without `deflate` still stores its members.
8. Describe the format and commands in the pipeline README, under a new heading **Elevation Packs**, with the Antarctica gap and its fill.

### Verify

```powershell
python -m unittest discover -s tools/basemap_pipeline/tests -t . -p "test_*.py"
python -m tools.generated_packs verify
```

**Commit:** `Add a pipeline step that writes elevation tiles`

---

## Phase 3: The First Two Elevation Packs

### Steps

1. `basemap_cli sources` writes into the GMTED2010 folder when an extracted `.tif` is missing or has the wrong size. That folder is read-only. Before you run it, check with a scratch script that `select_member` finds an extracted file of the right size for each archive in `inventory_sources`. They were all there in December 2026. **If one isn't, stop and report.**
2. Run the commands. Two of them read about 28 GB, so run them in the background and wait for them:

   ```powershell
   python -m tools.basemap_pipeline.basemap_cli sources --gmted-dir F:/Data/gmted2010 --work .test/basemap/world/work
   python -m tools.basemap_pipeline.elevation_cli sources --gmted-dir F:/Data/gmted2010 --data-root F:/Data --work .test/basemap/world/work
   python -m tools.basemap_pipeline.elevation_cli pack --map western_europe --gmted-dir F:/Data/gmted2010 --data-root F:/Data --work .test/basemap/world/work --output data/generated/elevation/western_europe
   python -m tools.basemap_pipeline.elevation_cli pack --map global --gmted-dir F:/Data/gmted2010 --data-root F:/Data --work .test/basemap/world/work --output data/generated/elevation/global
   python -m tools.generated_packs write-checksums
   ```
3. Check the diff of `data/generated/SHA256SUMS`: only lines under `elevation/` are added, and no other line changes.
4. Compare the sizes with the planning figures. Western Europe should be near 15 to 20 MB and the global map near 80 to 90 MB, both levels together. **If either is more than half as large again, find out why** before you go on, and report it if you can't.
5. Decode a few tiles in a scratch script and check: the ground near Mont Blanc (45.833°N, 6.865°E) at zoom 8 is above 3,500 m, some land in the Netherlands is below 0 m, Lake Geneva is water at about 372 m, and no long step of hundreds of meters runs along 70°S.
6. Record the measured sizes for each level in the pipeline README. The documents in `doc/` follow in Phase 14.

### Verify

```powershell
python -m tools.generated_packs verify
git status --short
```

**Commit:** `Add elevation packs for the global map and Western Europe`

---

## Phase 4: Reading Elevation in C#

All in `AgentWars.Presentation/Elevation`.

### Steps

1. `ElevationTile`: a sealed class with `const int Size = 256`, `static ElevationTile Decode(ReadOnlySpan<byte> payload)`, `int HeightAt(int column, int row)` and `bool IsWaterAt(int column, int row)`. A payload of another length throws an `InvalidDataException`.
2. `TileAddress(int Zoom, int Column, int Row)`: a readonly record struct, with the text form `z/x/y` and `PartitionKey()`, the C# counterpart of `ancestor_key`. Port the cases of `test_tile_partitions.py`.
3. `ElevationPackJson`: the manifest as a record with `required` members. Read it with `PackReader.Read` from `AgentWars.Core/Maps`, whose naming policy already fits the keys.
4. `ElevationPack`: opened with `ElevationPack.Open(string packFolder, string mapId)`, and disposable.
   - It refuses a schema other than `1.0.0` and a manifest for another map, with a message that names the map and not the full path.
   - `ElevationTile? TileAt(TileAddress address)` returns the decoded tile, one shared all-sea tile for an ocean tile, and null for a tile that the pack doesn't cover.
   - It decodes tiles on demand and keeps them in memory until it is disposed. `ZipArchive` isn't safe for several threads, so lock around reading the bytes and decode outside the lock.
   - Don't check the SHA-256 of a zip when the game loads it. `generated_packs verify` does that.
5. `ElevationSampler(ElevationPack pack, int zoom)`: `ElevationSample SampleAt(double latitude, double longitude, bool smooth)`, where `ElevationSample` holds `double Meters` and `double WaterShare`.
   - The pixel position follows Web Mercator, with pixel centers at half coordinates. The column wraps around the world. The row is clamped, so a point beyond 85.05° takes the nearest row.
   - Bilinear by default. With `smooth`, use Catmull-Rom over 4 by 4 pixels for the height only, so that a battle drawn finer than its tiles shows no facets. Water share is always bilinear.
   - A pixel in a tile that the pack doesn't cover comes from the strategic zoom at the same place. If that is missing too, it is sea at 0 m.
6. `PackFolderLocator.Find(IEnumerable<string> startFolders)`: walks up from each folder until it finds `data/generated/SHA256SUMS`, and throws a `DirectoryNotFoundException` that says what is missing. The client calls it in Phase 8. An export under `dist/` without packs of its own finds the repository's, which is why Phase 13 starts the export outside the repository.
7. Tests in `AgentWars.Presentation.Tests/Elevation`:
   - The same hand-checked bytes as in the Python test decode to the same heights.
   - A made-up pack written to a temporary folder: stored, ocean and uncovered tiles, a wrong schema, a wrong map and a short payload.
   - Sampling a tilted plane is exact for both modes, and sampling works across 180° and beyond 85.05°.
   - From the committed packs: Mont Blanc, the Netherlands and Lake Geneva, as in Phase 3, step 5.

   Link `AgentWars.Core.Tests/Support/PackFolder.cs` into the test project with `<Compile Include="..." Link="Support/PackFolder.cs" />` instead of copying it.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Elevation"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Read the elevation packs in the presentation project`

---

## Phase 5: Projections and the Surface Frame

In `AgentWars.Presentation/Map` and `AgentWars.Presentation/Surface`.

### Steps

1. `PlanePoint(double X, double Y)` in `Map`: a readonly record struct. X runs east and Y north, on a globe of radius 1.
2. `IMapProjection` in `Map`: `PlanePoint Project(LatLng point)`, `LatLng Unproject(PlanePoint point)`, `double MaxAbsLatitude` and `bool IsCylindrical`. `Unproject` returns a longitude from -180 to 180. With φ and λ in radians:

   | Class | Forward | Inverse | Limit |
   |---|---|---|---|
   | `WebMercatorProjection` | x = λ, y = ln tan(π/4 + φ/2) | φ = 2 atan(e^y) − π/2 | `WebMercator.MaxAbsLatitude` |
   | `MillerProjection` | x = λ, y = 1.25 ln tan(π/4 + 0.4φ) | φ = 2.5 (atan(e^(0.8y)) − π/4) | 90 |
   | `AzimuthalProjection(LatLng center)` | azimuthal equidistant on a sphere | its inverse | 90 |

   Cylindrical projections clamp the latitude to their limit. **Battles use the azimuthal projection**, because a battle hex can hold a pole or straddle 180°, and Miller stretches hexes sideways near the poles. Handle the azimuthal center itself, where the general formula divides by zero.
3. `MapScale` in `Surface`: the world units. **One unit is a tenth of the average width of the hexes on that map**, so a hex is about 10 units wide. The camera, the coins and the trees can then use the same numbers on every map and in battles.
   - `UnitsPerKilometer(int resolution)` is 10 divided by the average width, flat side to flat side: 836.7, 316.1, 119.5, 45.2, 17.07 and 6.45 km for resolutions 1 to 6.
   - The earth's radius is 6,371.0088 km.
4. `SurfaceFrame`, a sealed record: the rectangle of the plane that is drawn, and how it maps to texels and to the 3D world.
   - Members, as `required` properties: `Projection`, `West` and `North` (plane), `TexelSize` (plane units per texel, the same both ways), `Columns`, `Rows`, `UnitsPerPlane`, `UnitsPerMeter` and `Wraps`.
   - Methods: `LatLngAt(double column, double row)`, `TexelAt(LatLng)`, `WorldAt(LatLng)` and `LatLngAtWorld(double x, double z)`. World X runs east and Z south, with 0, 0 at the middle of the frame. A wrapping frame accepts any X.
   - For a cylindrical map, `TexelAt` and `WorldAt` first align the longitude to the frame's middle longitude with `WebMercator.AlignLongitude`.
5. `SurfaceFrames` builds them:
   - `ForMap(GameMap map, IMapProjection projection, int strategicZoom)`. **Global:** the whole width, 8,192 columns at zoom 5, `Wraps` true, up to ±90° in Miller and ±85.05° in Mercator. **Region:** the latitude and longitude box of `MapExtent.BoxForHexes`, grown by 5% of its width and height **in degrees** on each side and then projected, with the texel size of the tile zoom, `2π / (256 · 2^zoom)`, and `Wraps` false. Growing it in degrees keeps it inside the tiles, which are grown by 8% in degrees; growing it on the plane could pass them at the southern edge of a tall Mercator map. **Cap the width at 360° and the latitudes at the projection's limit.** Eastern Europe is 352° wide, so without the cap its frame would show part of the world twice.
   - `UnitsPerPlane` is the earth's radius in km × cos(middle latitude of the map) × `UnitsPerKilometer`. The global map uses latitude 0. `UnitsPerMeter` is `UnitsPerKilometer` / 1,000.
   - `ForBattle(IReadOnlyCollection<HexCell> cells, LatLng center, int resolution)`, where `resolution` is the map's **tactical** resolution, so that a battle cell is about 10 units wide like a strategic hex is: the box of all cell corners in the azimuthal plane, grown by 2%, with 1,024 texels along its longer side. Its `UnitsPerPlane` is the earth's radius in km × `UnitsPerKilometer`, **with no cosine**, because the azimuthal projection is true to scale at its center. `Wraps` is false.

   Off therefore shows true heights at the map's middle latitude. Web Mercator and Miller stretch the ground elsewhere, but not the heights. Say so in the comment.
6. Tests:
   - Round trips at several latitudes for each projection, within 1e-9 degrees.
   - One value worked out by hand for each: Miller at 45° gives y ≈ 0.8428, Web Mercator at 45° gives y ≈ 0.8814.
   - The pole, the center and points on both sides of 180° for the azimuthal one.
   - Texel to world to texel round trips, and the frame of Australia and New Zealand across 180°.
   - The frame of Eastern Europe is at most 360° wide and stays inside the latitude limit, in both projections. Read the committed manifest.
   - A battle hex at 60° latitude is about as many units wide as one near the equator.
   - Hexes near the middle latitude of both maps are 6 to 14 units wide.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Projection|FullyQualifiedName~Surface"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Add map projections and the frame that places a map in the 3D world`

---

## Phase 6: Laying the Map Out on the Frame

In `AgentWars.Presentation/Surface`. Everything that the shader reads is laid out on the display frame, not on the tiles. The tile format therefore doesn't depend on the projection, and one shader serves both projections and battles.

### Steps

1. `SurfaceBuilder.Build(SurfaceRequest request, CancellationToken cancellation)` returns a `MapSurface`. A request holds the frame, the sampler, whether sampling is smooth, and the cells with their resolution. It works in parallel by row, checks for cancellation in each row, and is called off the main thread.
2. `MapSurface` is immutable and holds the frame and:

   | Member | Type | Content |
   |---|---|---|
   | `Heights` | 16-bit values, one per texel | Meters + 12,000, rounded and clamped. Named constant `HeightOffset` |
   | `Cover` | 2 bytes per texel | Water share × 255, then border distance |
   | `CellNumbers` | 2 bytes per texel, low byte first | The index in `Cells` plus 1. **0 is off the map** |
   | `Cells` | `ImmutableArray<HexCell>` | The map's cells in order |
3. `CellNumberGrid` fills the cell numbers with `HexGrid.CellAt`. Work on blocks of 64 by 64 texels in parallel. For a block, look up the cells of its edge texels. If they are all the same cell, the whole block is that cell. Otherwise split it in four and repeat, down to blocks less than 3 texels wide or high, which are looked up one by one. Remember each looked-up cell, so that no texel is asked for twice.
4. `BorderDistanceGrid` stores how far a texel is from the edge of its own cell, as `min(distance in texels / 8, 1) × 255`. It stores 255 farther away, and for texels off the map.
   - Only texels within 9 texels of a texel with another cell number need a distance.
   - Take the cell's corners from `HexGrid.Boundary`, and split each edge into 8 pieces along the great circle, because a hex edge is curved on the map. At 60°N the curve of a global hex is more than a texel deep.
   - For each piece, align its first longitude to the texel and its second to its first, project both, and measure the distance to the segment. This needs no special case at 180° or at a pole. Azimuthal frames need no alignment.
   - On a wrapping frame, a texel's neighbors wrap around the left and right edges.
5. Tests with made-up tiles and small frames:
   - Each texel's cell equals a direct lookup, for a global frame of 512 columns and for a small regional one.
   - Borders: the distance is at most 1 texel on an edge and grows inward, and the first and last columns of a wrapping frame agree.
   - Heights match the sampler, including negative ones.
   - From the committed packs: build Western Europe in Miller. `Cells` equals the map's hexes, and every hex has texels.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Surface"
dotnet test AgentWars.Guardrails.Tests
```

**Commit:** `Lay heights, water, cells and border distances out on the drawn map`

---

## Phase 7: The Drawn Ground and Picking

In `AgentWars.Presentation/Surface`.

**The drawn ground is the mesh, not the heightmap.** The mesh has fewer vertices than the heightmap has texels, so between vertices the screen shows flat triangles. Picking and token heights must use those triangles, or clicks and tokens come apart from what the player sees.

### Steps

1. `ReliefExaggeration` (`Off`, `Default`, `High`) and `ExaggerationTable`. Off is 1 and High is twice the Default:

   | Strategic resolution of the map | Strategic Default | Battle Default |
   |---|---|---|
   | 1 | 30 | 3.5 |
   | 2 | 15 | 2 |
   | 3 | 10 | 1.5 |
2. `SurfaceMesh` decides the grid for a frame. The columns are the smaller of 2,048 and the frame's columns, rounded down to a multiple of 16. The rows keep the grid cells as square as possible, also in a multiple of 16. The mesh is split into 16 by 16 chunks. Both the CPU ground and the Godot mesh take their numbers from here.
3. `DrawnGround(MapSurface surface, double exaggeration)`: the height of every vertex in world units, and `WithExaggeration(double)`, which shares the meters and changes only the scale. Read a vertex's meters from `Heights` with bilinear filtering at its texture coordinate, in the same way as the graphics card: the texel position is `u × columns − 0.5`, wrapped or clamped.
   - `double HeightAt(double x, double z)` finds the grid cell and the triangle in it. **Every grid cell is split along the same diagonal, from its north-east to its south-west corner.** The mesh in Phase 8 uses the same one. Put the rule in `SurfaceMesh`.
   - `double HighestWithin(double x, double z, double radius)` is the highest vertex in the circle, or `HeightAt` the center when that is higher.
4. `GroundRay`: `GroundHit? Cast(DrawnGround ground, GroundRayStart ray)`, with positions in `double`. Step through the grid cells that the ray passes over, in order (the Amanatides and Woo grid walk), and test both triangles of each cell exactly. Don't march in fixed steps, which can jump over a thin ridge. Start where the ray enters the box that holds the ground, and stop where it leaves it. On a wrapping frame the column wraps, and a ray may cross at most one world width.
5. `SurfacePicker.CellAt(...)`: casts the ray, turns the hit into latitude and longitude, and asks `HexGrid.CellAt`. It returns null when the ray misses or the cell isn't on the map.
6. **The golden check.** `PickingGoldenTests` in `AgentWars.Presentation.Tests/Surface`. Link the golden file readers and the `reference/h3` files into the test project as `AgentWars.Core.Tests` does.
   - **Global:** every `latLngToCell` case at resolution 1, in both projections. Skip a point beyond the projection's limit.
   - **Western Europe:** every `cellToLatLng` and `latLngToCell` case at resolution 3 that lies on the map. There are few, so add the center of each hex and the points 90% of the way from the center to each corner, with the hex itself as the answer.
   - For each point, aim at the ground there from straight above and from four sides at a tilt of 55°, at Default and High exaggeration. Take the numbers from `ExaggerationTable`. When a ridge stands in the way, the ray rightly hits something else. Detect that by comparing the hit with the point, and leave the ray out. No ray from above may be left out.
   - The picked cell equals the golden cell for every ray that isn't left out, and so does the cell in `CellNumbers` at that texel. **Leave out points within one texel of a cell edge,** and assert that at least 85% of the points remain.
   - Also assert that at least 80% of the tilted rays remain, so that a broken ray can't pass as hidden.
   - Never change a golden value. A mismatch means stop and find the bug.
7. Other tests: a flat ground gives the analytic answer, a thin ridge one grid cell wide isn't missed, heights agree on both sides of the diagonal, and picking works at 179.9° and -179.9°.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Surface"
dotnet test AgentWars.Guardrails.Tests
```

Report how many points and rays each map and projection checked, and how many were left out.

**Commit:** `Pick hexes on the raised ground and check them against the golden cells`

---

## Phase 8: The 3D Terrain and the Camera

### Steps

1. `CameraPose` in `AgentWars.Presentation/Surface`: an immutable record with the target on the ground plane, the distance, the rotation around the vertical axis, and the rules for changing them.
   - The tilt is fixed at 55°, the angle between the view and the ground. The vertical field of view is 45°.
   - The distance runs from 20 units to the widest one that `CameraLimits` allows. The limit wins when it is below 20. A wheel step multiplies the distance by 1.15 and stops at the limit.
   - Regions clamp the target to the map. The global map clamps only north and south, and its X is kept within one world width.
   - `view=wide` is the widest distance allowed, `view=middle` is half of it, and `view=close` is 60 units.
2. `CameraFootprint` and `CameraLimits` in `AgentWars.Presentation/Surface`. They take the window's width divided by its height, so they need no Godot type.
   - `CameraFootprint` is the four points where the corners of the view meet the plane at height 0, for a pose and a window shape. At a tilt of 55° the top of the view looks 32.5° down, so all four always exist.
   - **A map that doesn't wrap** (a region or a battle): the widest distance is the smallest one at which all four corners of the frame are in view, with the target at the middle of the map and no rotation. Work it out from the width, the height and the window shape. A distance taken from the width alone cuts off tall maps: Western Europe is 1.08 times as tall as it is wide, and South America 1.49 times.
   - **The global map: the east and west ends of the world must never come into view, and no copy of it is drawn.** The widest distance is the one at which the longest line between two corners of the footprint is 0.9 of the world's width. That line doesn't change when the camera turns, so rotating never changes the zoom or shows an end. Step 6 always covers 15/16 of a world width. The rest is room for raised ground and for coins and ribbons that stick out over an edge.
   - The footprint grows in step with the distance, so work it out once for distance 1 and divide. Expect about 0.43 of the world's width (208 units) at 16:9, 0.55 at 4:3, 0.33 at 21:9 and 0.74 for an upright 9:16 window.
   - Both projections have the same world width, so they have the same limit on the global map.
   - When the window changes shape, work the limit out again and bring the distance inside it in the same frame. Keep the last limit while the window has no size, as when it is minimized.

   Test the rules of both steps:
   - For windows of 9:16, 1:1, 4:3, 16:10, 16:9, 21:9 and 32:9, in both projections, at the widest distance, turned in steps of 15° and with the target at several X values including both sides of 180°: the columns, as step 6 places them, cover the footprint's whole width from west to east without a gap, with at least 5 units to spare on each side.
   - The same holds after a wide window replaces a narrow one at the narrow one's widest distance.
   - A wheel step outward at the limit changes nothing.
   - For a wide and a tall region, all four corners of the frame are in view at the widest distance.
3. `MapLaunchOptions` in `AgentWars.Presentation/Map` parses the arguments after `--`: `map=`, `projection=miller|mercator`, `relief=off|default|high`, `view=wide|middle|close`, `look=<cell>`, `turn=<degrees>` and `screenshot=<file>`. Later phases add more. An unknown or bad option comes back as a message that `MapView` logs as an error, and the default is used. Defaults: global, Miller, Default, `wide`. Test it.
4. `AgentWars.Godot/Terrain/terrain.gdshader`. This is the planning shader with borders from the distance. Keep its structure:

   ```glsl
   shader_type spatial;
   uniform sampler2D heights : filter_linear_mipmap, repeat_enable;
   uniform sampler2D cover : filter_linear_mipmap, repeat_enable;
   uniform sampler2D cell_numbers : filter_nearest, repeat_enable;
   uniform float height_scale;
   uniform vec2 world_size;
   uniform bool wraps;
   varying vec2 map_uv;

   vec2 on_map(vec2 uv) {
       vec2 half_texel = 0.5 / vec2(textureSize(heights, 0));
       vec2 clamped = clamp(uv, half_texel, 1.0 - half_texel);
       return wraps ? vec2(uv.x, clamped.y) : clamped;
   }
   float meters(float stored) { return stored * 65535.0 - 12000.0; }
   float height_at(vec2 uv) { return meters(texture(heights, on_map(uv)).r) * height_scale; }

   void vertex() {
       map_uv = UV;
       VERTEX.y = meters(textureLod(heights, on_map(UV), 0.0).r) * height_scale;
   }

   void fragment() {
       vec2 pace = max(1.0 / vec2(textureSize(heights, 0)), fwidth(map_uv));
       float east = height_at(map_uv + vec2(pace.x, 0.0)) - height_at(map_uv - vec2(pace.x, 0.0));
       float south = height_at(map_uv + vec2(0.0, pace.y)) - height_at(map_uv - vec2(0.0, pace.y));
       vec2 surface = texture(cover, on_map(map_uv)).rg;
       float water = smoothstep(0.45, 0.55, surface.r);
       vec3 up = normalize(vec3(-east / (2.0 * pace.x * world_size.x), 1.0, -south / (2.0 * pace.y * world_size.y)));
       NORMAL = normalize((VIEW_MATRIX * vec4(mix(up, vec3(0.0, 1.0, 0.0), water), 0.0)).xyz);
       float texels_from_border = surface.g * 8.0;
       float line = 1.0 - smoothstep(0.6, 0.6 + max(fwidth(texels_from_border), 0.2), texels_from_border);
       ALBEDO = mix(mix(vec3(0.45, 0.50, 0.35), vec3(0.20, 0.35, 0.50), water), vec3(0.08, 0.10, 0.12), line * 0.55);
       ROUGHNESS = 1.0;
       SPECULAR = 0.0;
   }
   ```

   `repeat_enable` acts in both directions, which is why `on_map` clamps. Don't draw lines from neighboring cell numbers. The border part is new and wasn't tried in planning, so tune the line width by looking, and keep thin lines from vanishing when zoomed out.
5. `AgentWars.Godot/Terrain/TerrainView.cs` builds the chunks and textures from a `MapSurface`.
   - Textures: `Heights` as `R16` and `Cover` as `Rg8`, both with mipmaps, and `CellNumbers` as `Rg8` without. Create the `Image` objects and their mipmaps on the worker. Create `ImageTexture` objects on the main thread.
   - Split the chunks into **16 columns, each a `Node3D`**. Trees, coins and everything else that stands on a column becomes a child of its node.
   - Each chunk sets `CustomAabb` to its raised height range. `SetExaggeration` changes the shader value, the `DrawnGround` and every `CustomAabb` together.
6. **Endless scrolling.** On a wrapping map, each column moves by whole world widths to the place nearest the middle of the view: `offset = round((middleX − columnX) / width) × width`. `middleX` is halfway between the footprint's westernmost and easternmost corner. Don't use the camera's target, because a turned camera sees much farther ahead of it than behind it. Put the formula in `SurfaceFrame` and test it. The world is drawn once, and the limit of step 2 keeps its ends and the moving columns out of view. Only 16 nodes move, and only when their offset changes.
7. `AgentWars.Godot/Terrain/CameraRig.cs` applies a `CameraPose` and gives `CameraLimits` the size of the viewport, again whenever it changes. The wheel zooms, dragging with the left button pans so that the grabbed ground point stays under the pointer (on the plane at height 0), Q and E rotate while held, and Home resets. A press that moves less than 5 pixels is a click, which Phase 9 uses.
8. `AgentWars.Godot/MapView.cs` and `MapView.tscn`, an instance under `Main.tscn`, hold the light, the environment and the parts above.
   - **Camera:** near plane 1 unit and far plane 1,500 units, which covers the farthest ground at the widest distance in any window shape.
   - **Light:** one `DirectionalLight3D` with `Orthogonal` shadows, whose distance follows the camera's distance. Ambient light keeps shaded slopes readable. Use FXAA.
   - **Loading** runs in `Task.Run`: `GameMapLoader.Load`, the pack, the surface and the images. `_Process` checks whether the task has completed and then builds the nodes. Don't use `CallDeferred` from the worker, because that can crash the engine at shutdown (rule 17). **Closing during a load:** the worker also creates `Image` objects, and an engine call made while Godot shuts down can crash it. Make each of those calls under a lock, after checking a closed flag and the cancellation. In `_ExitTree`, set the flag under the same lock, then cancel the work. Closing then waits for one image at most. Work without engine calls stays outside the lock. A newer request cancels an older one. Show a plain "Loading" label until the map is there.
   - **Errors:** a missing or bad pack logs an error and shows one sentence on the screen. It must not crash.
   - **Packs:** find them with `PackFolderLocator`, from `ProjectSettings.GlobalizePath("res://")` in the editor build and from the folder of `OS.GetExecutablePath()` in an export.
9. `AgentWars.Godot/MapScreenshot.cs`: with `screenshot=`, wait until the map is loaded and 30 frames have been drawn, save the picture, log its path and quit. Without a window there is no picture, so log an error when the display server is `headless`.
10. `Main` still logs the ready line of `check_scene.py` at once, and doesn't wait for the map. The load check runs headless for 120 frames, so loading must also end cleanly when the program quits halfway.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Surface|FullyQualifiedName~MapLaunchOptions"
dotnet test AgentWars.Guardrails.Tests
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
& $env:GODOT_PATH --path AgentWars.Godot --resolution 1920x1080 -- map=western_europe view=close look=831f9dfffffffff screenshot=$SCRATCH/alps.png
```

Also take both maps at `view=wide` in both projections. Take the global map at `view=wide` with `look=` on a Pacific hex near 180°, at `turn=0`, `45` and `90`, and once each in a 4:3 and a 21:9 window. Check that no east or west end of the world shows in any of them and that there is no seam at 180°. The background may show only beyond the north and south edges. Also check that borders are smooth lines, the sea is flat, and hills don't vanish at the edge of the screen. The output must hold no error or warning line.

**Commit:** `Draw the map as raised 3D terrain with a camera that scrolls around the world`

---

## Phase 9: Territory, Fog and Selection

### Steps

1. `CellLook` in `AgentWars.Presentation/Map`: an immutable record for one cell with its ground color, side color, tint strength, whether it's fogged and whether it's selected. `CellLookTable.Encode(...)` turns the looks of `MapSurface.Cells` into bytes for two textures. Each has one column per cell number, so column 0 is the ground off the map:
   - `cell_colors`, `Rgba8`, two rows: the ground color, then the side color with the tint strength as alpha. The shader reads it with `source_color`.
   - `cell_flags`, `Rgba8`, one row: fog in red, selection in green, and 255 in blue when the cell is on the map.

   Use a small neutral type for colors, not a Godot one.
2. `TerrainPalette`: one muted ground color for each `TerrainKind`. Match boards 3 and 4 in `.spec/mockups/`. Ground off the map is gray and darker.
3. `SampleBoard.Create(GameMap map)` in `AgentWars.Presentation/Map`: made-up content that is the same every time, and uses no random numbers.
   - **Territory:** the hexes of the first four home regions, one color each, close to the mockups: `#115E59`, `#C2410C`, `#2563EB` and `#9D174D`. Use fewer when the map has fewer homes. Other land has no side.
   - **Fog:** every hex more than three steps from a hex of the first side.
   - Its comment says that it's sample content for trying the map, and that seat views replace it.
4. The shader reads both textures with `texelFetch`, by cell number. Order: ground or water color, then the side's tint, then the border, then fog (mix 65% toward gray and darken), then the selection, a bright band from 1 to 4 texels inside the hex edge, from the border distance. Water also gets tint and fog. Trees and tokens aren't affected.
5. A click casts a ray through `SurfacePicker` and selects the hex. Clicking off the map clears the selection. Update only the flags texture, with `ImageTexture.Update`. Show the hex ID, its terrain and its height in a small label.
6. Godot gives the ray in world space. On a wrapping map the picker handles any X, so pass it through unchanged.
7. Add a launch option `select=<cell>` that selects a hex as a click would.
8. Tests: encoding puts each cell in the right column, territory belongs to at most one side, the board is equal on two calls, fog leaves the first side's hexes clear, and the new option is parsed.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~CellLook|FullyQualifiedName~SampleBoard|FullyQualifiedName~TerrainPalette|FullyQualifiedName~MapLaunchOptions"
dotnet test AgentWars.Guardrails.Tests
```

Take screenshots of both maps at `view=middle` with a steep hex, a flat hex, and a hex that 180° crosses selected.

**Commit:** `Draw territory, fog and selection on the raised ground`

---

## Phase 10: Tokens, Trees and a Route

### Steps

1. `TokenPlacement` in `AgentWars.Presentation/Surface`: a coin has a radius of 1.6 units and a thickness of 0.35, and its underside hovers 1.7 units above `HighestWithin` its radius. All are named constants. The height changes with the exaggeration.
2. `SampleBoard` gets:
   - **Coins:** one on a flat hex and one on a steep one, a stack of three on a flat hex and one on a steep one, and one on the first hex of each side's territory. Use the test hexes above and neighbors of them.
   - **One route,** as a list of hexes. On the global map it is the path from `HexRange` between a hex near Japan and one near California, which crosses 180°. In Western Europe it crosses the Alps.
3. `AgentWars.Godot/Terrain/TokenLayer.cs`: plain cylinders with a lighter rim in the side's color, with no token art. A stack is three slightly offset coins with a `Label3D` count. Coins cast shadows.
4. `TreePlacement` in `AgentWars.Presentation/Surface`: about 40 trees in each forest hex, at positions from a small hash of the cell's text and the tree's number, so a hex looks the same every time. Don't use `Random.Shared`, or `string.GetHashCode`, which changes between runs. Leave out points in water, in another cell, or under the hex's coin.
5. `AgentWars.Godot/Terrain/TreeLayer.cs`: one `MultiMesh` for each chunk that has trees, as a child of its column, with a cone of 5 sides about 0.5 units high. Trees don't cast shadows. They stand on `HeightAt`, so they move when the exaggeration changes. A `MultiMeshInstance3D` also needs a `CustomAabb`.
6. `RouteLine` in `AgentWars.Presentation/Surface`: splits each leg into pieces of about 1 unit along the great circle, aligns each longitude to the one before it, and follows the ground 0.4 units up. It also cuts the line where it passes from one terrain column to the next. `AgentWars.Godot/Terrain/RouteLayer.cs` draws each part as a flat ribbon that is a child of its column, with an arrowhead in the last column, so the route moves with the ground under it. Don't move the whole route as one piece: a route a quarter of the world long would jump while one of its ends is in view.
7. `TokenVisibilityTests`, from the committed packs: for each hex of both maps, put a coin there and look from 12 rotations, at a tilt of 55° and a distance of 60 units, at Default and High. Use `GroundRay`. The coin's center and at least three of six rim points must be visible. Skip hexes whose center lies beyond 84°. **If this fails, raise the hover height, up to 2.5 units.** If that isn't enough, stop and report the hexes.
8. Other tests: trees are equal on two calls and stand in their own hex, the parts of the route join without a gap at each column edge and across 180°, and it stays above the ground.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Token|FullyQualifiedName~Tree|FullyQualifiedName~RouteLine|FullyQualifiedName~SampleBoard"
dotnet test AgentWars.Guardrails.Tests
```

Take screenshots of the Alps at Default and High, each at `turn=0` and `turn=135`, of the Pacific route, and of the Netherlands at Off.

**Commit:** `Add hovering coins, trees and a route that crosses 180 degrees`

---

## Phase 11: One Battle

### Steps

1. `BattleArea.CellsFor(HexCell hex, GameMap map)` in `AgentWars.Presentation/Map`: every tactical child of the hex, plus each cell within three rings of one whose strategic parent is on the map, sorted. This is the rule of `battle_footprint` in `tools/basemap_pipeline/battle_footprint.py`. Port the cases of `test_battle_footprint.py`.
2. Build the battle surface with `SurfaceFrames.ForBattle`, the sampler at the battle zoom, and `smooth` on. The hex's center is the center of the projection. Nothing else in `SurfaceBuilder` changes.
3. The battle uses the same `TerrainView`, shader, camera, coins, trees and picking, at the battle's own exaggeration. The camera uses the limit for a map that doesn't wrap. Ground colors come from `GameMap.TacticalCells`. Cells outside the battle hex are fogged, so that the hex stands out. Place six sample coins in two colors.
4. `MapView` keeps the strategic map in memory, hides it while the battle is open, and returns to the same camera. A battle opens for the selected hex, or with a new launch option, `battle=<cell>`.
5. Tests:
   - The cells of the steep and flat test hexes of both maps.
   - The surface of a hex beside 180° and of a polar hex of the global map builds, and every cell has texels.
   - Every boundary point of every battle cell of each Western Europe hex has battle-level tiles, so that the fallback to the strategic level is only used in corners.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~BattleArea|FullyQualifiedName~Surface|FullyQualifiedName~MapLaunchOptions"
dotnet test AgentWars.Guardrails.Tests
```

Take screenshots of battles at `831f9dfffffffff`, `831969fffffffff` and `813c3ffffffffff`, whole and close. Look for facets, steps or stairs, and say honestly in the report whether the ground looks blocky. **Don't change the zoom yourself.** The user decides that.

**Commit:** `Open a battle on the raised ground of one hex`

---

## Phase 12: The Test Panel

### Steps

1. `AgentWars.Godot/MapTestPanel.cs` and `.tscn`: a small panel in the top left corner. Its orienting comment says that it's temporary and that the real screens replace it. It has:
   - Map: Global or Western Europe
   - Projection: Miller or Web Mercator
   - Relief: Off, Default or High, with the number in use. It applies at once, without rebuilding the surface
   - A slider for the Default value, from 1 to 60, so that the user can look for a better number. The panel shows the number, and nothing saves it
   - Open battle on the selected hex, and Back to map
   - Go to: steep hex, flat hex, 180° meridian, widest view
   - The average and the worst frame time of the last second, and the frame rate
   - One line of help: drag, wheel, Q and E, Home, click
2. The panel raises C# events, and `MapView` acts on them. Controls are disabled while a map loads. A click on the panel doesn't reach the map.
3. `FrameTimeSummary` in `AgentWars.Presentation/Map`: the average, the 99th percentile and the worst of a list of times in milliseconds. Measure with `Time.GetTicksUsec()`, because Godot caps `delta`. Test it.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FrameTimeSummary"
dotnet test AgentWars.Guardrails.Tests
```

Run the client and use every control once, through the `godot-scene` MCP server or with screenshots. Switch the map and the projection several times, and close the window during a load. The output must hold no error.

**Commit:** `Add a panel for trying the map's settings`

---

## Phase 13: Measurements and the Exported Map

### Steps

1. `AgentWars.Godot/MapMeasurement.cs`, with a new launch option, `measure=<file>`. It:
   - sets the window to borderless at exactly 1,920 by 1,080, and turns V-Sync and the frame cap off. It refuses to measure when the viewport has another size;
   - runs three views of the loaded map: wide, middle, and close at the steep hex, as Phase 8 defines them. On the global map, wide is the widest zoom allowed, not every hex on screen. For a region or a battle, it is the whole map. Each runs for 5 seconds after 60 warm-up frames, while the camera pans and turns slowly;
   - writes the settings, the graphics card, the viewport size and the `FrameTimeSummary` of each view as JSON, then quits.
2. Measure both maps in both projections at Default, both maps at High in Miller, and the two steep battles. Run each twice and keep both results.
3. **The target:** the 99th percentile of every view is at most 16.7 ms. The global map is judged at its widest allowed zoom. If one misses it, change one thing at a time and measure again, in this order: the shadow distance, fewer trees for each hex, 1,536 mesh columns, 1,024 mesh columns. If it still fails, stop and report. Don't add levels of detail or a terrain plugin.
4. If every view stays under 10 ms, try 2x MSAA and keep it if the target still holds. Log the choice.
5. Measure the time from starting the program to the first drawn map, and the memory in use, for both maps. These have no target. Report them.
6. Extend `tools/export_client.py`:
   - `--maps global,western_europe` copies what those maps need to `<output>/data/generated`: `SHA256SUMS`, the packs that `GameMapLoader` reads, and the elevation packs. For a map, that is the strategic and tactical metadata, both naming packs and the strategic land mass pack. A region also needs its manifest and its origin units, and reads no global pack. An ID that has no elevation pack is an error. `--maps` defaults to `global,western_europe`, and `--maps none` copies nothing. The default matters because from Phase 8 on the exported program logs an error for a missing pack, and the headless start check fails on any error line. Use `--maps none` only for a check that expects it.
   - After the headless start, it starts the exported program once more with a window and `screenshot=`, and fails unless the picture is written.

   Extend its tests for the list of copied files.
7. Export with both maps, and copy the output folder to `$SCRATCH`, outside the repository. Start it there, so that it can't find the repository's own packs. Take a screenshot of each map, and run one measurement in the exported build.

### Verify

```powershell
dotnet build
python -m unittest discover -s tools/tests -t . -p "test_export_client.py"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptions"
dotnet test AgentWars.Guardrails.Tests
python -m tools.export_client --clean --maps global,western_europe
git status --short
```

**Commit:** `Measure the map's frame rate and export it with its data`

---

## Phase 14: Documents

Follow **How to Write `doc/` Changes** in `doc/README.md`. Describe what is built. **Write the projection, the Default exaggerations, the tile zooms and the look as proposed and waiting for the user's acceptance**, and the 22 other packs as not built.

### Steps

1. `doc/architecture-v1.md`:
   - **Map Rendering** changes from target to built: the tile format and zooms, what is laid out on the display frame and why, the world unit, the drawn ground, picking, the border distance, endless scrolling, the zoom limit that keeps the ends of the world out of view, battles in an azimuthal projection, and the loading thread. Correct what turned out different.
   - Replace the size estimates with the measured sizes. Keep estimates for maps that aren't built, and mark them as estimates.
   - Record the frame times with the conditions.
   - Note the Antarctica gap in Raw Source Data.
   - Update the status line, the table of projects, What Each Project Holds So Far, and Map and Data.
2. `doc/terrain-pipeline.md`: an **Elevation** section with what the packs hold, which maps have one, and that only the client reads them.
3. `doc/devleopment-plan-godot-v2.md`: an **Outcome So Far** under G2.4 with each point of the Map Check as met, not met or waiting for the user. Change the hypothesis of G2.4, which says "with every hex on screen": the global map is judged at its widest allowed zoom, because the camera stops before the ends of the world show, and a regional map with every hex on screen. Say that the user decided it, and check that the Map Check and Open Decisions agree. **Point 3 (the user's acceptance) and point 6 (every map's tiles) stay open.** Don't mark the milestone or step 2 as done. Leave the rows of Open Decisions open, and add the measured facts to their notes.
4. `doc/ux-specification.md`: check Map Look and Camera against the build. Say that the global map scrolls east and west endlessly, that its zoom stops before the ends of the world come into view, so the whole world is never on screen at once, and that a regional map can be seen whole. The minimap still shows the whole map. Where the build differs, fix the build or add an Open Question. The test panel isn't part of the UX.
5. `doc/licensing-and-data-v1.md` and `THIRD-PARTY-NOTICES.md`: the elevation packs use GMTED2010 and Natural Earth water. Extend the existing sections.
6. `AGENTS.md`, `README.md` and `doc/README.md`: their status lines, the new commands, and how to run the map. Update the sentences of `AGENTS.md` that say what is ported and what the packs hold.
7. `doc/agent-effectiveness.md`: complete the rows.
8. Rule 17: add any Godot mistake that you made and the rule doesn't cover. Add that an export needs a solution file beside the project.
9. Search `doc/`, `AGENTS.md`, `README.md` and the pipeline README for `nothing is built`, `target design`, `elevation`, `shell`, `every hex on screen` and `G2.4`, and fix what is now wrong.

### Verify

```powershell
dotnet test AgentWars.Guardrails.Tests
python -m tools.generated_packs verify
git diff --stat
```

Check that every link in the changed documents points at a file and heading that exist, and that no label from this plan is in them.

**Commit:** `Describe the map, its elevation packs and what waits for acceptance`

---

## STOP: The User Tries the Map

Halt here. Report as **The Stop Before the Last Phase** describes. Reviews and the final tests of Phases 1 to 14 may go on, but nobody starts Phase 15 without the `User` rows.

---

## Phase 15: Every Map

**Check first:** the decisions log has `User` rows that accept the look, the default exaggeration and the projection. Quote them in your report. Without them, stop.

### Steps

1. Make the changes that the user asked for with the acceptance, and nothing else. Set the accepted defaults in `ExaggerationTable` and `MapLaunchOptions`. If the user wants a finer battle zoom, change the table in `elevation_coverage.py`, rebuild the affected packs, and give the user the new total size **before** you commit about three times the data.
2. Delete the projection that was rejected, with its tests, its launch option and its place in the panel. The azimuthal one stays for battles. Keep the existing `WebMercator` helpers, which other code uses.
3. Build the other 22 regional packs, one at a time in one process, with the commands of Phase 3. Run them in the background. Run both `sources` commands again only when the work folder is empty.
4. Update the checksums. Only lines under `elevation/` are added, unless step 1 rebuilt a pack. At the planned zooms, the total should be near 400 MB, with no file above 95 MB. If it is above 500 MB, stop and report.
5. Extend the pack test to every map of `MapCatalog`: the manifest opens, the zooms fit the resolution, and the center of every strategic hex within 85° has a strategic and a battle tile, or one that is named as ocean. Don't build a surface for each map in a test, which would be slow.
6. Add every map that has a pack to the panel's map list. Open Australia and New Zealand, and Eastern Europe. They cross 180°, and Eastern Europe holds the pole and is almost a full turn wide. Fix what is wrong there, with a test.
7. Take one screenshot of each map at `view=wide`, and look at all of them. Every regional map must be fully in view.
8. Update the documents of Phase 14: the accepted choices with the user's decision as the source, the Open Decisions rows as decided, the measured sizes, the tile format as recorded, and the Map Check points that are now met. The check that joins the map with model calls and saves stays open.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Elevation|FullyQualifiedName~Projection|FullyQualifiedName~Surface|FullyQualifiedName~MapLaunchOptions"
dotnet test AgentWars.Guardrails.Tests
python -m unittest discover -s tools/basemap_pipeline/tests -t . -p "test_elevation*.py"
python -m tools.generated_packs verify
```

**Commits:** `Set the accepted map defaults`, then `Add elevation packs for every regional map`

---

## Risks

| Risk | What to do |
|---|---|
| The exported program doesn't start | Phase 1 finds it on an empty client. Read `%APPDATA%\Godot\mono\build_logs`. Report it if the cause is Godot's support for `net10.0` |
| Picks are wrong near steep ground | Compare the CPU ground with the mesh: the diagonal, the half-texel offset, and the mip level in the vertex shader, which must be 0 |
| Picks are wrong everywhere by a constant | Check the directions of world X and Z and of the rows. Work out one corner by hand |
| Hills vanish at the edge of the screen | `CustomAabb` wasn't updated with the exaggeration |
| An end of the world shows, or ground jumps from one side to the other | Check that the distance was limited again after a resize, and that columns follow the middle of the view and not the target |
| A seam at 180° | Check the texture repeat, and whether a column was moved by a wrong width |
| The pipeline runs out of memory | Keep one process, and clip the ocean to each block |
| A test that loads the global surface is slow | Build it once for a test class, in a fixture |
| Tests fail only on Linux | Look for file name case, or a path joined with a backslash |

## Done When

Before the stop:

- The client opens to the global map. Western Europe, both projections, three relief settings and one battle can be chosen in the panel.
- Picks and the overlay agree 100% with the golden cells, leaving out points within one texel of an edge.
- Every measured view stays at or under 16.7 ms at the 99th percentile on the development machine at 1,920 by 1,080. For the global map, the widest view is the widest zoom allowed.
- Routes, borders and selection cross 180° without a break, and the world scrolls around endlessly. Its east and west ends never come into view, at any zoom, rotation or window shape.
- No coin is hidden by relief on Default or High at the camera's tilt.
- The exported Windows build starts outside the repository and shows both maps.
- Builds, tests and pull request checks need neither the raw data nor Godot nor a graphics card.
- The documents say what is built and what waits for the user.

After the user's acceptance:

- All 24 maps have an elevation pack that is committed and verified.
- The accepted projection, exaggerations and tile format are recorded with the user as their source.
