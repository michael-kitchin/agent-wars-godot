# Terrain Pipeline

What the generated map packs in `data/generated/` hold, and how they get there. This is the port's copy of the reference build's `terrain-pipeline.md`, without its Electron parts, plus the elevation packs, which are the port's own. **How to regenerate a pack** (Python, source data, settings) is in the pipeline README files in `tools/`, and this document does not copy those runbooks. `GameMapLoader` in `AgentWars.Core/Maps` reads the packs that the rules need, and **How the Loader Reads the Packs** below says what it does with them.

EarthEnv consensus land cover is CC BY-NC 4.0, and CHELSA V2.1 is CC0 1.0. The EarthEnv term prevents commercial use of anything that carries the packs. Credits are in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), and [licensing-and-data-v1.md](licensing-and-data-v1.md) says what the data terms mean for the port.

The engine now reads every pack that it needs, so the engine wins if this document drifts from what the loader does. `ElevationPack` in `AgentWars.Presentation/Elevation` does the same for elevation. The pipeline code in `tools/` still wins for what a pack holds.

## What the Packs Hold

The reference's packs are committed as zips, byte for byte as at tag `v3.10.3`. The elevation packs were built here. `data/generated/SHA256SUMS` lists the checksum of every one. `python -m tools.generated_packs verify` checks them, and `unpack` extracts the JSON, which git ignores ([architecture-v1.md](architecture-v1.md), Map and Data).

Typical inputs of a match:

- Strategic and tactical base terrain, as a kind for each hex plus exceptions (`terrain_res1_metadata`, `terrain_res4_metadata`)
- Per-hex feature metadata: urban, airport and seaport counts and flags
- Road and rail side masks (`terrain_res4_road_rail_sides`) and display vectors (`terrain_res4_road_rail_vectors`). The core loader reads the side masks into `GameMap.RoadSides` and `GameMap.RailSides` for battle marches. The pack is optional, as in the reference: a map without it loads with no sides and logs one line
- Landmass connectivity for strategic land pathfinding (`terrain_res1_landmass`)
- Hex naming data (`terrain_res1_naming`, `terrain_res4_naming`)
- Monthly weather (`terrain_res1_weather`)
- The hillshade basemap in `data/generated/basemap/`
- For each region, a manifest plus strategic and tactical files

The file names `terrain_res1_*` and `terrain_res4_*` are frozen. Identifiers in code say strategic and tactical (coding rule 14).

## Hex Naming Data

The naming files list the countries, states, cities and water bodies that overlap each strategic and tactical hex, taken from Natural Earth. Naming schema `1.2.0` adds `country_code` to every country, state and city row: an uppercase ISO 3166-1 alpha-2 code, or `null` when Natural Earth has none (disputed and special areas such as Somaliland). A reader must reject any other value. Country codes come from `ISO_A2_EH`, falling back to `ISO_A2`, and resolve through `ADM0_A3`, so states and cities use the same code as their country. Water names that Natural Earth spells in all capitals (`INDIAN OCEAN`) are converted to title case.

A birth cell's country is its largest city (population, then lower scalerank, then name). With no city that names a country, it is the country row with the most states in the cell, then lower scalerank, then name. With no country row, it is the country of the most prominent state. A cell with none of those rows has no country. The runbook is [tools/naming_pipeline/README.md](../tools/naming_pipeline/README.md).

## Weather

`terrain_res1_weather.json` holds twelve months for every strategic hex on the global map. January is month 0. Each month stores the weather a player sees (`mild`, `rain`, `snow` or `heat`) and whether the month counts as heat for acclimation. A hot wet month is stored as rain that still counts as heat.

The file is CHELSA V2.1 1981-2010 temperature and precipitation, reduced to the mean of a 10-arc-minute box around each hex centroid, land and water. The thresholds are in [combat-rules-v4.md](combat-rules-v4.md): snow at or below 0 degrees Celsius, otherwise rain at or above 120 mm, otherwise heat at or above 23 degrees, otherwise mild. A centroid the raster does not cover copies the nearest sampled hex in that pack: two strategic steps for the global pack, and the manifest's `weather_water_land_steps` for a region (5 at resolution 2, 14 at resolution 3). Beyond that radius the year is mild, and a hex the pack does not list is mild. The runbook is [tools/weather_pipeline/README.md](../tools/weather_pipeline/README.md).

## Hillshade

The picture under the hexes is a hillshade built from GMTED2010 elevation and Natural Earth water by [tools/basemap_pipeline](../tools/basemap_pipeline/README.md).

The global pack is `data/generated/basemap/global/`, and each regional pack is `data/generated/basemap/regions/<region_id>/`. A pack holds `basemap_pack.json.zip` (schema 1, member `basemap_pack.json`), `indexes.json.zip`, `land.webp`, `water.webp`, and one zip for each partition that stores shaded tiles. A partition with only flat tiles has no zip. A partition with no flat or shaded tile is left out of the index, and a tile the index does not name is water. Tiles use XYZ order. Zooms 0 to 7 come from the global pack, and zooms 8 and 9 from the region's pack.

Coastlines, the coast edge mask, borders and place names are `data/generated/basemap/vectors/<name>.json.zip`. The four names are `coastlines`, `coast_edge_mask`, `admin_borders` and `map_labels`. Each zip holds one member, `<name>.json`, with schema `1.0.0` and `kind` equal to that name. A reader must refuse a member name that contains `..` or a backslash, or starts with `/`. The basemap packs stay zipped, because their readers open the zips directly, and a regenerated pack needs a restart of whatever reads it.

The border document's groups are `country`, `country_disputed`, `state` and `state_disputed`. A `featurecla` that contains "disputed" or "indefinite" is stored in that level's disputed group.

The client draws the borders, roads and railways over the ground from these packs (`AgentWars.Presentation/Lines`). It reads `admin_borders`, taking the first level of each group on the global map (the country level that serves zoom 4 and up, and the state level that serves zoom 0 and up) and the last level on a region (from zoom 7 and from zoom 9). It reads the display vectors, `terrain_res4_road_rail_vectors` for the global map and `regions/<id>/terrain_res_t_road_rail_vectors` for a region, and drops a row whose kind is not `road` or `rail` or that has fewer than two valid points. A pack that is missing gives no lines of its kind and one log line, and a pack that is damaged is an error that names it. The export copies these packs and `map_labels` with each map.

How a client draws the tiles, their water color and the land recolor belong to the map surface in the UX documents ([ux-specification.md](ux-specification.md)).

## Elevation

The 3D map reads real heights from `data/generated/elevation/<map id>/`, written by the elevation step of the same basemap pipeline. Only the client reads them: the core, the rules and a dedicated host never load an elevation pack, and the hillshade above is unchanged.

- **What a pack holds.** A manifest, `elevation_pack.json.zip`, and one zip for each partition of tiles. A tile is 256 by 256 heights in whole meters, delta-coded and deflated, with a mask of the pixels that are water. Sea reads 0 m, a lake keeps its height, and land below sea level stays negative. [tools/basemap_pipeline](../tools/basemap_pipeline/README.md), Elevation Packs, gives the byte layout and the commands.
- **Two levels for each map.** A strategic level that the whole map is drawn from, and a battle level that a battle is cut from. The global map uses zooms 5 and 6, the regions at strategic resolution 2 use 5 and 7, and those at resolution 3 use 6 and 8. The user accepted these zooms on December 12, 2026.
- **Which maps have one.** All 24 maps of the catalog. The exporter and the client treat a map without a pack as an error.
- **Sources and fill.** GMTED2010 heights and Natural Earth water. The source has no heights between 56 degrees S and 70 degrees S, so land there is filled from the heights around it, in the elevation tiles only.
- **Size.** 457 MiB for all 24 packs in compressed zip bytes: 78 MiB for the global map, 15 MiB for Western Europe, and between 2 MiB (Caribbean) and 70 MiB (Eastern Europe) for the other regions. The largest single file is 18.9 MB.

## Resolutions

- **Strategic map:** H3 resolution 1 on the global map. A regional map uses resolution 2 or 3.
- **Tactical battles:** H3 resolution 4 on the global map, the children of one contested strategic cell. A regional battle uses resolution 5 or 6.

H3's own hierarchy maps parent to child: three steps, 343 tactical cells under one strategic hex. `MapResolutions` in `AgentWars.Core/Geometry` carries a map's two values as a plain value, and there is no process-wide active map. A tactical cell's terrain kind can differ from its parent's. A row is stored when the cell's kind differs from the parent's stored kind, and for every urban cell. A cell with no row reads as the parent's stored kind.

## Regional Packs

Regional maps live under `data/generated/regions/<region_id>/`. Each folder holds a manifest plus strategic (`res_s`) and tactical (`res_t`) JSON, as ten zips in all. Manifest schema 1.2.0 records side groups, origin areas and the economy. A reader must reject an older manifest. The homes and costs of each map are in [region-vs-region.md](region-vs-region.md) (The Maps).

Every region keeps at least two rings of sea around its member land. Every map is one connected set of hexes, because units never leave the footprint. Maps also carry named naval passages (straits and canals) that ships can cross. The manifest records the fill constants under `footprint.rules` and each passage under `naval_passages`, with an id, a display name and its hexes in path order. A reader must refuse a pack whose passage entry is malformed or names a hex that is not on the map. A passage hex that is neither water nor coastal is stored as `coastal`.

The runbook is [tools/regional_pipeline/README.md](../tools/regional_pipeline/README.md). The side counts a map allows, one for each home region, are in [multiplayer-v1.md](multiplayer-v1.md) (How Many Sides).

## How the Loader Reads the Packs

`GameMapLoader.Load(packFolder, mapId)` reads the zips straight from `data/generated/` with `System.Text.Json`, checks them, and returns a `GameMap`: a value that holds the `MapProfile`, the home regions, the strategic hexes, the tactical cells, and the birth countries and origin areas. Nothing holds a current map.

The map ID is `global` or one of the 23 region IDs of `MapCatalog`.

### Reading and Checking

The global map reads `terrain_res1_*` and `terrain_res4_*`. A region reads its own `regions/<id>/terrain_res_s_*`, `terrain_res_t_*`, the naming packs, `region_manifest.json.zip` and the origin units pack. The weather pack is read now. The map loader reads neither road and rail nor the hillshade, and the client reads the road and rail display vectors itself.

A pack must pass these checks:

- **Schema.** 2.0.0 for the metadata and land mass packs, 1.0.0 for the origin units pack, 1.2.0 for the naming packs, and 1.2.0 or later for the manifest.
- **Header.** The resolution is the map's, and the record count matches the records.
- **Cells.** Every cell is on the pack's grid and appears once.
- **Cover.** The strategic metadata and land mass packs cover exactly the map's hexes, and every tactical metadata cell lies under one of them.

A pack that fails a check is refused with a message that names the map and the problem. A file that cannot be read is named by its folder and file name. The full path stays in the inner exception, because it can hold a user name.

### Terrain and Features

`TerrainClassifier` gives a tactical cell the first terrain that fits:

1. **Water,** when the record has no land cover data, or when `all_water` is set.
2. **Wetlands,** when the cell intersects water and has at most two water edges.
3. **Coastal,** when the cell intersects water in any other way.
4. **Arctic,** when the arctic mean is 26 or more.
5. **Forest,** when the forest mean is 38 or more.
6. **Mountain,** when the ruggedness mean is 24 or more, or the slope mean is 5 or more and the top elevation is 700 or more.
7. **Desert,** when the desert mean is 28 or more.
8. **Plains,** for anything else.

Whether a cell is urban, or has an airport or a seaport, depends on the map's scalerank limits.

A strategic hex takes the terrain that most of its tactical cells have, and a tie goes to the first name in alphabetical order, as `TerrainKind` is declared. Its infrastructure counts the urban, airport and seaport cells below it.

A water hex that has a continent or island ID and less than 85 percent water is stored as coastal, and then a naval passage hex that is neither water nor coastal is stored as coastal.

### Home Regions

A regional map has one for each side group of its manifest, made of that group's member land hexes. The global map's homes come from the `region` of each country row of the strategic naming pack. A home's hexes are in cell order.

### Birth Countries and Origin Areas

`CityNames` reduces the tactical cities of a cell to the text that the close view shows: of the cities with a scalerank from 0 to the map's city label limit, those with the best rank win, and ties are joined with " / ", larger population first, then by name (`GameMap.CityNames`; 2,407 cells on the global map, 277 in Western Europe). The yellow disks of the close view stand on these cells, not on urban cells.

`BirthCountries` picks a tactical cell's country by the rule in Hex Naming Data above, and a row with no scalerank sorts last. The name is replaced by the name that the code has most often in the strategic naming pack, and an equal count goes to the first name in ordinal order. Equal countries share one object.

`HexPlaces` ports the reference's `terrainNamingCaption.ts` for strategic hexes and fills `GameMap.Places`: the caption of each hex as runs of text with flag codes, and its continents. The caption lists the five best states by scale rank (a missing rank last, ties in the pack's order) when they cover every country and continent of the hex, grouped by country and joined by semicolons. Otherwise it lists the countries grouped by continent, and a hex with neither shows its water bodies, highest scale rank last and a missing rank first. A continent that a country row lacks falls back to the country's own name, as the reference's unseen-battle sentence does. The loader reads the `continent` of each country row and the `water` rows once, from the pack that it already holds, which adds about 25 ms to the global map's load.

A regional map also has origin areas from its origin units pack, joined with the manifest's catalog.

### The Map Profile

`MapProfile` holds the map's rules, scalerank limits, resolutions, its maximum number of sides, and the share of urban cells at which a home counts as lost: 0.8 on the global map and 0.9 on a regional map. The numbers for each map are in [region-vs-region.md](region-vs-region.md) (The Maps).

### Compared With the Reference

`ScenarioParityTests` loads all 24 maps and compares them with the reference's own loaded maps, which `reference/scenarios/` records ([reference/README.md](../reference/README.md)).

## What This Is Not

- Not a live GIS query at play time. Regeneration is an offline act, and data that the game rules read stayed as it was until the core passed its parity gate on December 19, 2026. Changing it is allowed now, on purpose and in its own change, with the tests that read it.
- Not save data. Destroyed urban cells, airports and seaports are match state on top of the generated baseline.
- Not the classification rasters. The match picture is the hillshade.

## Related

- Rules for movement, combat and weather: [combat-rules-v4.md](combat-rules-v4.md)
- Source data and the owner's folder: **Raw Source Data** in [architecture-v1.md](architecture-v1.md)
- Python tests: `python -m unittest discover -s tools/<name>_pipeline/tests -t . -p "test_*.py"`, as in [AGENTS.md](../AGENTS.md)
