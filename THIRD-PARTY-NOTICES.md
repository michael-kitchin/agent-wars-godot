# Third-Party Notices

This file lists the third-party software that ships with Agent Wars (Godot port), and the datasets behind the map packs in `data/generated/`. Source code written for this project is under the MIT license in `LICENSE`. The software part starts with the first shipped package and grows as dependencies are added. The test packages and development tools do not ship, and [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) lists them. EarthEnv consensus land cover is CC BY-NC 4.0. That term prevents commercial use of anything that carries the packs.

## GodotSharp

The Godot client references the `GodotSharp` 4.7.2 package, the C# bindings to the Godot engine. It is licensed under the MIT license, with the text and copyright lines of `LICENSE.txt` at Godot's `4.7.2-stable` tag.

```text
Copyright (c) 2014-present Godot Engine contributors (see AUTHORS.md).
Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## GMTED2010

The match hillshade is drawn from GMTED2010 elevation. That elevation is U.S. Geological Survey public-domain data. Elevation: GMTED2010 courtesy of the U.S. Geological Survey.

https://www.usgs.gov/coastal-changes-and-impacts/gmted2010

## Natural Earth

Map names, coasts, lakes, urban areas, airports, and ports are derived from Natural Earth. The packs also hold coastlines, lake shores, national borders, state borders, and place names derived from the 1:10m ocean, lakes, geography marine polygons, admin 0 countries, admin 0 land boundaries, admin 1 states and provinces, admin 1 boundary lines, and geography regions. All versions of Natural Earth raster and vector map data are in the public domain. No permission is needed to use Natural Earth. Crediting the authors is unnecessary.

The maintainers offer this citation for people who want one: Made with Natural Earth.

https://www.naturalearthdata.com/about/terms-of-use/

## EarthEnv Consensus Land Cover

EarthEnv Global 1-km Consensus Land Cover Version 1 by Tuanmu & Jetz is licensed under a Creative Commons Attribution-NonCommercial 4.0 International License.

https://www.earthenv.org/landcover

https://creativecommons.org/licenses/by-nc/4.0/

Agent Wars samples those rasters onto H3 cells and classifies the samples into terrain categories. That sampling and classification is a modification of the licensed data.

Cite: Tuanmu, M.-N. and W. Jetz. 2014. A global 1-km consensus land-cover product for biodiversity and ecosystem modelling. Global Ecology and Biogeography 23(9): 1031-1045. https://doi.org/10.1111/geb.12182

## EarthEnv Topography

The EarthEnv topography page (https://www.earthenv.org/topography) states no separate license. It says the layers are derived from global 250 m GMTED2010 and near-global 90 m SRTM4.1dev. The filenames used here are the `tri_*`, `slope_*`, and `elevation_*` GMTED grids named in `tools/terrain_pipeline/config.py`.

Amatulli, G., Domisch, S., Tuanmu, M.-N., Parmentier, B., Ranipeta, A., Malczyk, J., and Jetz, W. (2018) A suite of global, cross-scale topographic variables for environmental and biodiversity modeling. Scientific Data 5: 180040. https://doi.org/10.1038/sdata.2018.40

## CHELSA

Monthly weather in the generated packs is classified from CHELSA version 2.1 monthly mean temperature (`tas`) and precipitation (`pr`) for 1981-2010. Each hex uses the mean of a 10-arc-minute box around its centroid. The rasters are not shipped. The classification into mild, rain, snow, and heat is a modification of that data. The generated weather packs, `data/generated/terrain_res1_weather.json.zip` and each region's `terrain_res_s_weather.json.zip`, are tracked in this repository and hold the weather for the game.

CHELSA V2.1 is published under Creative Commons Zero 1.0 (CC0 1.0). https://creativecommons.org/publicdomain/zero/1.0/

https://www.chelsa-climate.org/datasets/chelsa_climatologies

https://doi.org/10.16904/envidat.228

Cite: Karger, D.N., Conrad, O., Böhner, J., Kawohl, T., Kreft, H., Soria-Auza, R.W., Zimmermann, N.E., Linder, H.P., Kessler, M. (2017). Climatologies at high resolution for the earth's land surface areas. Scientific Data 4: 170122. https://doi.org/10.1038/sdata.2017.122

Cite: Karger, D.N., Conrad, O., Böhner, J., Kawohl, T., Kreft, H., Soria-Auza, R.W., Zimmermann, N.E., Linder, H.P., Kessler, M. (2021). Climatologies at high resolution for the earth's land surface areas. EnviDat. https://doi.org/10.16904/envidat.228

## Data-generation tools

psycopg is LGPL-3.0-only. The terrain pipeline installs it as `psycopg[binary]`. The LGPL applies to that tool, not to Agent Wars, because the tool is not shipped. https://www.psycopg.org/ https://www.gnu.org/licenses/lgpl-3.0.html This package is used while generating data. It is not included in the application.

rasterio is BSD-3-Clause. https://github.com/rasterio/rasterio This package is used while generating data. It is not included in the application.

Python package h3 is Apache-2.0. https://github.com/uber/h3-py This package is used while generating data. It is not included in the application.

shapely is BSD-3-Clause. https://github.com/shapely/shapely This package is used while generating data. It is not included in the application.

fiona is BSD 3-Clause. https://github.com/Toblerity/Fiona This package is used while generating data. It is not included in the application.

pyproj is MIT. https://github.com/pyproj4/pyproj This package is used while generating data. It is not included in the application.

PostgreSQL is under the PostgreSQL License. https://www.postgresql.org/about/licence/ The terrain pipeline README requires it. It is not included in the application.

PostGIS is GPL-2.0-or-later. https://postgis.net/ The terrain pipeline README requires it. It is not included in the application.

The terrain pipeline README also names a PostgreSQL extension called h3. That extension is not the Python package h3 and not h3-js. This repository does not name the extension's distribution. It is not included in the application.

## Still Required in a Release

A release must also carry the engine's own `COPYRIGHT.txt` for the exact version used, which lists the components bundled in the engine under their own terms, and the .NET runtime's third-party notices. [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) says what a release must carry.
