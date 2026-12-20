# Basemap pipeline

This package builds two things. The prototype commands write a one-region preview under `.test/basemap/` and are not what the match loads. The pack commands write the hillshade that the game will load from `data/generated/basemap/`. The reference build serves it through an `agentwars-basemap` protocol.

## What it makes

Gray land with transparent water, in two styles. `plain` is a standard hillshade. `stylized` flattens gentle slopes, doubles the contrast of steep slopes, and applies a light blur: a Gaussian sigma of 0.375 pixels on the relief and 1 pixel on the slope used for flattening. Plain does not use that blur. Both smooth elevation along the crest (`ridge_smooth_sigma_px` is 6 pixels at the zoom being drawn) so a ridgeline stays continuous without blurring across the slope. Both use the same light, the same gray ramp, and the same relief: native slopes are doubled (`relief_exaggeration` is 2), and each coarser zoom multiplies that by `zoom_exaggeration_step` (1.2). The comparison is flattening, contrast, and that light blur.

A client that uses the tiles must draw its water color underneath the tile layer. `PREVIEW_WATER_RGB` in `basemap_settings.py` is only the color the pipeline preview and the composites use.

## Inputs

Natural Earth ocean and lakes come from `--data-root` (default `InputRasterSet.root` in `tools/terrain_pipeline/config.py`).

Elevation is GMTED2010 7.5-arc-second breakline emphasis. The file name contains `bln075`. That is the finest elevation in `F:/Data`, and the statistic that keeps ridges and valleys. The median (`med075`), the mean, and the global ArcGrid `md75_grd.zip` are the same resolution and are not read. Put the GeoTIFFs in `--gmted-dir` (default `F:/Data/gmted2010`).

1. Sign in to USGS EarthExplorer (https://earthexplorer.usgs.gov, free account), or open the GMTED2010 viewer (https://topotools.cr.usgs.gov/gmted_viewer/viewer.htm).
2. Find GMTED2010 under Digital Elevation. Select the 7.5-arc-second tiles that cover the region. Western Europe needs 30°N–50°N and 50°N–70°N, each for 30°W–0° and 0°–30°E.
3. Download the breakline-emphasis statistic. Its file name contains `bln075`. Unzip it if it arrives zipped.
4. Put the `.tif` files, with any sidecar files, directly in the `--gmted-dir` folder.

Region JSON is read from `data/generated/regions/<region>/`. A `.json.zip` is read in place and is not extracted.

## Commands

Run these from the repository root, in this order. `all` runs the same sequence and stops at the first failure.

```powershell
python -m pip install -r tools/basemap_pipeline/requirements.txt
python -m tools.basemap_pipeline.basemap_cli validate --region western_europe --battle 831f80fffffffff
python -m tools.basemap_pipeline.basemap_cli dem --region western_europe
python -m tools.basemap_pipeline.basemap_cli weights --region western_europe
python -m tools.basemap_pipeline.basemap_cli tiles --region western_europe --style plain
python -m tools.basemap_pipeline.basemap_cli tiles --region western_europe --style stylized
python -m tools.basemap_pipeline.basemap_cli composites --region western_europe --battle 831f80fffffffff
python -m tools.basemap_pipeline.basemap_cli preview --region western_europe --battle 831f80fffffffff
python -m tools.basemap_pipeline.basemap_cli report --region western_europe
python -m tools.basemap_pipeline.basemap_cli all --region western_europe --battle 831f80fffffffff
python -m unittest discover -s tools/basemap_pipeline/tests -t . -p "test_*.py"
```

`--verbose` turns on debug logging. Progress lines are printed either way.

## Outputs

Under `.test/basemap/<region>/`:

- `work/dem_4326.tif`, `work/flat_weight_z9.tif`, `work/flat_weight_preview.png`
- `work/water_3857.wkb` and `work/water_3857.json`
- `<region>_plain.mbtiles` and `<region>_stylized.mbtiles`
- `tiles/plain/{z}/{x}/{y}.webp` and `tiles/stylized/{z}/{x}/{y}.webp`
- `composites/` for the strategic zoom and the requested battle
- `preview/index.html`
- `report.json` and `report.md`

Native tiles are zooms 5 through 9. The preview stretches zoom 9 up to zoom 12.

## Styles

`PLAIN_STYLE` and `STYLIZED_STYLE` live in `basemap_settings.py`.

Flattening uses slope, not brightness. A slope that faces away from the northwest light can be as dark as a steep slope that faces the light, so a brightness threshold would flatten the wrong ground. Slope is computed once at zoom 9, smoothed, and ramped from 2° to 5°. Lower zooms average that raster through its overviews.

Water is transparent because lossy WebP does not keep a flat blue. Flat land is gray 210 because that byte survives the same encoder. Where the flat weight is 0 and the pixel is land, the byte is exactly 210.

## MBTiles

Each archive has `metadata`, `map`, `images`, and a `tiles` view. `images` stores each distinct WebP once. `map` stores one row per tile, with the row in TMS order. The tile folders use XYZ order, which is what the preview asks Leaflet for. Fully opaque tiles are RGB WebP. Tiles with any transparency are RGBA WebP. Quality is 80 and method is 4.

## Limits

One region at a time. A region that crosses the antimeridian, or is wider than 180°, is rejected. The elevation margin stops at longitude ±180 and latitude ±90. A point past the Mercator limit stays on the edge tile. A DEM above `dem_max_pixels` (600 million) is rejected. Zooms outside 5 through 9 are not rendered.

## Licensing

Elevation: GMTED2010 courtesy of the U.S. Geological Survey. Water, coastlines, borders, and place names: Made with Natural Earth.

## Match packs

`sources` extracts one elevation member from each GMTED zip in `F:/Data/gmted2010` and writes `.test/basemap/world/work/bln075.vrt` and `dsc300.vrt`. A zip that contains `bln075` uses that member. A 7.5-arc-second zip without it uses `dsc075`. Antarctica uses `dsc300`. `regional-pack` writes zooms 8 and 9 for one region. `global-pack` writes the 30-arc-second world elevation and zooms 0 through 7.

```powershell
python -m tools.basemap_pipeline.basemap_cli sources --gmted-dir F:/Data/gmted2010 --work .test/basemap/world/work
python -m tools.basemap_pipeline.basemap_cli regional-pack --region western_europe --gmted-dir F:/Data/gmted2010 --work .test/basemap/world/work --output data/generated/basemap/regions/western_europe
python -m tools.basemap_pipeline.basemap_cli global-pack --gmted-dir F:/Data/gmted2010 --work .test/basemap/world/work --output data/generated/basemap/global
```

`--skip-existing` keeps a partition whose settings hash and sources hash still match. A tile is water when every pixel has alpha 0, flat land when every pixel is opaque and gray 206 through 214, and shaded otherwise. Only shaded tiles are stored. Flat land is `land.webp` and water is `water.webp`. A tile the index does not name is water.

The tree is `data/generated/basemap/global/` and `data/generated/basemap/regions/<id>/`: `basemap_pack.json.zip`, `indexes.json.zip`, `land.webp`, `water.webp`, and one zip per partition that has shaded tiles.

## Vector documents

These commands write coastlines, the coast edge mask, and borders. They do not regenerate tiles. Water, coastlines, and the mask come from the same Natural Earth ocean and lakes the tiles use (`ne_10m_ocean.shp` and `ne_10m_lakes.shp`). Borders come from the land-boundary lines, not from country or state polygons: `ne_10m_admin_0_boundary_lines_land.shp` and `ne_10m_admin_1_states_provinces_lines.shp`. A `featurecla` containing "disputed" or "indefinite" is stored in that level's disputed group.

Coastline bands are zooms 0–3 in 360° cells, 3–5 in 30° cells, 5–7 in 10° cells, and 7 upward in 2° cells. National borders start at zoom 4 (10°, then 2°). State borders use 5° cells through zoom 9 and 1° cells after that. The mask is one 2° grid. Each zip is one compact JSON member under `data/generated/basemap/vectors/`.

```powershell
python -m tools.basemap_pipeline.vector_cli coast --data-root F:/Data --output data/generated/basemap/vectors --work .test/basemap/vectors/work
python -m tools.basemap_pipeline.vector_cli mask --data-root F:/Data --output data/generated/basemap/vectors --work .test/basemap/vectors/work
python -m tools.basemap_pipeline.vector_cli borders --data-root F:/Data --output data/generated/basemap/vectors --work .test/basemap/vectors/work
python -m tools.basemap_pipeline.vector_cli all --data-root F:/Data --output data/generated/basemap/vectors --work .test/basemap/vectors/work
```

`all` runs coast, mask, borders, and labels. The counts and the zip size are printed and written to `.test/basemap/vectors/work/report.json`. `labels` reads `ne_10m_geography_regions_polys.shp`, `ne_10m_admin_0_countries.shp`, `ne_10m_admin_1_states_provinces.shp`, `ne_10m_geography_marine_polys.shp`, and `ne_10m_lakes.shp`, and writes `map_labels.json.zip`. `build_label_document` lives in `label_document.py`. The document lists continents, countries, states, oceans, major water, and minor water. Straits and channels carry `"narrow": true` and have one anchor. Each other feature's first anchor is its primary point.

## Elevation Packs

The Godot client reads real heights for its 3D map from `data/generated/elevation/<map id>/`. Each folder holds `elevation_pack.json.zip` and one zip for each partition that has tiles, named by `ancestor_key` as the hillshade partitions are. Tiles use the same XYZ grid of 256 by 256 pixels. Only the client reads them, and the hillshade is unchanged.

| Map | Strategic zoom | Battle zoom |
|---|---|---|
| Global (resolution 1) | 5 | 6 |
| Larger regions (resolution 2) | 5 | 7 |
| Smaller regions (resolution 3) | 6 | 8 |

### Tile Format

A tile is the member `{z}/{x}/{y}.bin`, deflated at level 9. Before compression it is 139,264 bytes: 65,536 low bytes of the deltas, 65,536 high bytes, then 8,192 bytes of water mask (one bit for each pixel, highest bit first, 1 for water).

- **Heights.** A height is a whole number of meters as a signed 16-bit value. Sea pixels are 0 m. Lake pixels keep their source height, so a lake in a mountain range is not a pit. Land below sea level stays negative.
- **Deltas.** A delta is the height minus the one to its left, or minus the one above in the first column, and the first pixel's delta is its own height. Deltas wrap at 16 bits.
- **Water.** A pixel is water when at least half of it is.

### Manifest and Coverage

The manifest `elevation_pack.json` has sorted keys: `schema_version`, `map_id`, `strategic_zoom`, `battle_zoom`, `settings_hash`, `sources_hash`, `partitions` (the SHA-256 of each zip), `tiles` and `ocean_tiles`. The ocean tiles are covered tiles that are all sea and are not stored. A tile in neither list is not covered.

A partition zip above 95 MB is refused, because GitHub refuses files above 100 MB.

Strategic tiles for a region cover its camera box grown by 8% on each side. Battle tiles cover, for each strategic hex, its boundary box grown by 35% on each side. A hex that holds a pole takes every column of its rows. The global map takes every tile.

### Commands

Run these from the repository root after `basemap_cli sources`:

```powershell
python -m tools.basemap_pipeline.elevation_cli sources --gmted-dir F:/Data/gmted2010 --data-root F:/Data --work .test/basemap/world/work
python -m tools.basemap_pipeline.elevation_cli pack --map western_europe --gmted-dir F:/Data/gmted2010 --data-root F:/Data --work .test/basemap/world/work --output data/generated/elevation/western_europe
python -m tools.generated_packs write-checksums
```

Run the pack commands one at a time. Each works in blocks of 4 by 4 tiles in one process, because ten parallel processes each holding the whole ocean ran out of memory.

### The Antarctica Gap

The GMTED2010 files have no heights between 56°S and 70°S, so land there reads as sea level, with a cliff of about 2,000 m at 70°S. `polar_gap.py` copies `dem_30s.tif` to `dem_30s_filled.tif`, sets sea pixels without data to 0, and fills the remaining land with `rasterio.fill.fillnodata` (search distance 1,200 pixels, no smoothing). Only the pixels without data change. Zooms 5 and 6, and any block south of 55°S, read the filled raster. The hillshade still reads the original.

### Measured Sizes

These are the packs of every map, in compressed zip bytes. Bytes by zoom were measured for the first two only.

All 24 together are 457 MiB (478,775,903 bytes). No file is near the 95 MB limit for one partition zip, and the largest single zip is `z0_x0_y0.zip` of the global pack at 18.9 MB, ahead of one of 14.3 MB in the Eastern Europe pack.

| Map | Zooms (strategic / battle) | Bytes by zoom | Folder size |
| --- | --- | --- | --- |
| Global | 5 / 6 | 5: 18,859,400; 6: 62,251,535 | 78 MiB |
| Western Europe | 6 / 8 | 6: 1,583,706; 8: 13,621,871 | 15 MiB |
| Australia and New Zealand | 5 / 7 | not listed | 7 MiB |
| Caribbean | 6 / 8 | not listed | 2 MiB |
| Central America | 6 / 8 | not listed | 11 MiB |
| Central Asia | 6 / 8 | not listed | 25 MiB |
| Eastern Asia | 5 / 7 | not listed | 21 MiB |
| Eastern Europe | 5 / 7 | not listed | 70 MiB |
| Horn and Great Lakes | 6 / 8 | not listed | 13 MiB |
| Libya, Egypt and Sudan | 6 / 8 | not listed | 16 MiB |
| Maghreb | 6 / 8 | not listed | 14 MiB |
| Middle Africa North | 6 / 8 | not listed | 11 MiB |
| Middle Africa South | 6 / 8 | not listed | 14 MiB |
| Northern America | 5 / 7 | not listed | 25 MiB |
| Northern Europe | 6 / 8 | not listed | 24 MiB |
| South America | 5 / 7 | not listed | 14 MiB |
| South Eastern Asia | 5 / 7 | not listed | 8 MiB |
| Southern Africa | 6 / 8 | not listed | 9 MiB |
| Southern Asia East | 6 / 8 | not listed | 15 MiB |
| Southern Asia West | 6 / 8 | not listed | 17 MiB |
| Southern East Africa | 6 / 8 | not listed | 11 MiB |
| Southern Europe | 6 / 8 | not listed | 13 MiB |
| West Africa Coast | 6 / 8 | not listed | 10 MiB |
| Western Asia North | 6 / 8 | not listed | 14 MiB |

Heights along 70°S on the filled raster change gradually at zoom 6 (2,527 m at 69.9°S, 2,638 m at 70°S and 2,658 m at 70.1°S on 60°E), so the cliff of the source is gone.

## After Writing Packs

The pack commands write their zips and WebP files straight into `data/generated/basemap/`, so `data/generated/SHA256SUMS` is out of date afterward. Run `python -m tools.generated_packs write-checksums` and then `python -m tools.generated_packs verify`. Regenerating a pack is a deliberate act. Data that the game rules read stayed as it was until the core passed its parity gate on December 19, 2026, and changing it is allowed now, on purpose and in its own change ([doc/devleopment-plan-godot-v2.md](../../doc/devleopment-plan-godot-v2.md)). The default folder `F:/Data` is described in [Raw Source Data](../../doc/architecture-v1.md#raw-source-data), and no build, test or check may read it.
