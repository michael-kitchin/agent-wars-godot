# Terrain Pipeline

What the generated map packs in `data/generated/` hold, and how they get there. This is the port's copy of the reference build's `terrain-pipeline.md`, without its Electron parts. **How to regenerate a pack** (Python, source data, settings) is in the pipeline README files in `tools/`, and this document does not copy those runbooks. No C# code reads the packs yet. Loading them is the work of the map milestone (G3.1), so this document describes the files and the rules for them, not a reader.

EarthEnv consensus land cover is CC BY-NC 4.0, and CHELSA V2.1 is CC0 1.0. The EarthEnv term prevents commercial use of anything that carries the packs. Credits are in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), and [licensing-and-data-v1.md](licensing-and-data-v1.md) says what the data terms mean for the port.

Once the engine reads a pack, the engine wins if this document drifts. Until then, the pipeline code in `tools/` wins.

## What the Packs Hold

The packs are committed as zips, byte for byte as at tag `v3.10.3`, and `data/generated/SHA256SUMS` lists the checksum of each. `python -m tools.generated_packs verify` checks them, and `unpack` extracts the JSON, which git ignores ([architecture-v1.md](architecture-v1.md), Map and Data).

Typical inputs of a match:

- Strategic and tactical base terrain, as a kind for each hex plus exceptions (`terrain_res1_metadata`, `terrain_res4_metadata`)
- Per-hex feature metadata: urban, airport and seaport counts and flags
- Road and rail side masks (`terrain_res4_road_rail_sides`) and display vectors (`terrain_res4_road_rail_vectors`)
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

How a client draws the tiles, their water color and the land recolor belong to the map surface in the UX documents ([ux-specification.md](ux-specification.md)).

## Resolutions

- **Strategic map:** H3 resolution 1 on the global map. A regional map uses resolution 2 or 3.
- **Tactical battles:** H3 resolution 4 on the global map, the children of one contested strategic cell. A regional battle uses resolution 5 or 6.

H3's own hierarchy maps parent to child: three steps, 343 tactical cells under one strategic hex. `MapResolutions` in `AgentWars.Core/Geometry` carries a map's two values as a plain value, and there is no process-wide active map. A tactical cell's terrain kind can differ from its parent's. A row is stored when the cell's kind differs from the parent's stored kind, and for every urban cell. A cell with no row reads as the parent's stored kind.

## Regional Packs

Regional maps live under `data/generated/regions/<region_id>/`. Each folder holds a manifest plus strategic (`res_s`) and tactical (`res_t`) JSON, as ten zips in all. Manifest schema 1.2.0 records side groups, origin areas and the economy. A reader must reject an older manifest.

Every region keeps at least two rings of sea around its member land. Every map is one connected set of hexes, because units never leave the footprint. Maps also carry named naval passages (straits and canals) that ships can cross. The manifest records the fill constants under `footprint.rules` and each passage under `naval_passages`, with an id, a display name and its hexes in path order. A reader must refuse a pack whose passage entry is malformed or names a hex that is not on the map. A passage hex that is neither water nor coastal is stored as `coastal`.

The runbook is [tools/regional_pipeline/README.md](../tools/regional_pipeline/README.md). The side counts a map allows, one for each home region, are in [multiplayer-v1.md](multiplayer-v1.md) (How Many Sides).

## What This Is Not

- Not a live GIS query at play time. Regeneration is an offline act, and data that the game rules read must stay as it is until the core passes its parity gate.
- Not save data. Destroyed urban cells, airports and seaports are match state on top of the generated baseline.
- Not the classification rasters. The match picture is the hillshade.

## Related

- Rules for movement, combat and weather: [combat-rules-v4.md](combat-rules-v4.md)
- Source data and the owner's folder: **Raw Source Data** in [architecture-v1.md](architecture-v1.md)
- Python tests: `python -m unittest discover -s tools/<name>_pipeline/tests -t . -p "test_*.py"`, as in [AGENTS.md](../AGENTS.md)
