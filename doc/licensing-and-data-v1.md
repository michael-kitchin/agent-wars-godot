# Licensing and Data

*Version 1.0, December 2026. The licensing plan for the Godot port. The reference build's notices are in its `THIRD-PARTY-NOTICES.md`.*

This document lists what the port takes from the reference build, what it replaces, and what each piece obliges a release to carry. It is a plan, not a notices file. The port's own [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) started with the first shipped package, `GodotSharp`, and grows as dependencies are added. It is kept by hand until the notices check below is built. The credit line of each dataset also shows in Settings, About, under MAP DATA, and the title screen's footer points there; a guardrail test keeps the two lists together.

---

## The Port's Own License

Source code written for the port is under the MIT license, as the reference is. `LICENSE` stays the unmodified MIT text so GitHub recognizes it. Data terms go in the notices file and the README's License section.

The port is released as open source under that license. The MIT license covers the code, not the data: the terrain classes keep EarthEnv's non-commercial term (below), so the download as a whole can't be described as MIT or as free for commercial use. Decided December 11, 2026: release this way, and revisit the land-cover data only if a paid build is ever planned.

---

## Data That Carries Over

The generated packs are reused, so their terms carry over unchanged.

| Data | Used for | Terms |
|---|---|---|
| EarthEnv consensus land cover | Terrain classes | **CC BY-NC 4.0.** Prevents commercial use of the application as distributed |
| EarthEnv topography (from GMTED2010 and SRTM) | Mountain cells | No separate license stated; cite the dataset |
| GMTED2010 | The hillshade basemap, and the elevation tiles behind the 3D relief | U.S. public domain; credit "GMTED2010 courtesy of the U.S. Geological Survey" |
| CHELSA V2.1 | Monthly weather | CC0 1.0; cite the dataset |
| Natural Earth | Coasts, borders, names, cities, ports, airports, roads, rails, landmasses | Public domain |
| Country flags (hampusborgos/country-flags) | Unit origin flags, shipped as one smaller picture (`flags.png`) | No LICENSE file upstream; its README says flags are public domain. A known weak spot, unchanged. Both flag sets now ship, with sections in the notices file |
| iso3166-flags | Subdivision flags, in the same picture | MIT |
| Bootstrap Icons (airplane-fill) | The airplane glyph of airports | MIT. The reference embeds it without a notice, and the port adds one |
| Material Symbols (anchor) | The anchor glyph of seaports | Apache-2.0. The reference embeds it without a notice, and the port adds one |
| Noto Sans | Map place names, as six `woff2` files in `AgentWars.Godot/Assets/Fonts` with their `OFL.txt` | SIL Open Font License 1.1. Noto Serif, which the reference also ships for its serif theme, does not ship here |

**What the non-commercial term means for the port.** The game stays free, so the term is met. A free Steam build is planned after the GitHub release. It charges nothing, but confirm that a store release meets the term before publishing it. A paid build of any kind waits on permission from the EarthEnv authors or on replacement land-cover data.

**Raw data that must not be used.** The folder of raw sources ([architecture-v1.md](architecture-v1.md), Raw Source Data) also holds data the reference has stopped using:

- **WorldClim 2.1** (`worldclim/`). Its readme says "You are not allowed to redistribute these data." The reference replaced it with CHELSA for that reason. Don't build a pack from it.
- **USGS/Esri Global Islands** (`USGSEsriWCMC_*`). The reference no longer uses it, and its terms haven't been checked here. Check them before any use.

Using another field from a source already in the table adds no new terms. A new source needs a row in the table and an entry in the notices file first.

**Elevation.** The 3D relief ships heights derived from GMTED2010, with the water mask from Natural Earth, as elevation packs ([terrain-pipeline.md](terrain-pipeline.md), Elevation, and [architecture-v1.md](architecture-v1.md), Map Rendering). Both sources are already in the table above, so they add no terms. The Antarctic fill changes only the elevation tiles. The source files don't ship. The design canvas's map renders used a different source, the Terrarium elevation tiles from AWS Terrain Tiles. The game doesn't use or ship those. Publishing the renders is a separate use, and that source requires attribution. The credits are in [.spec/mockups/README.md](../.spec/mockups/README.md). Show the same credits wherever else the renders are published, including the design canvas.

**Map models.** Terrain hints and unit tokens are 3D models. Each must be self-made or carry a license that allows redistribution, such as CC0, with a credit in the notices file when the license asks for one. The terrain hints are built in code (`HintMeshes`), so they need no asset file, license or credit.

**The program's icon.** `AgentWars.Godot/Assets/Icon/icon.png` and `icon.ico` are the picture of the Electron game's `build/icon.ico` at `v3.10.3`, yellow "AW" letters on a dark square. It is the owner's own work under the MIT license, as the port is, so it needs no notice.

**Unit symbols.** The six pictures in `AgentWars.Godot/Assets/Units` are the owner's own set of December 26, 2026, and replace the reference's. Each file's `<metadata>` holds its content credentials, which the copies keep byte for byte. They need no notice.

**Sounds.** The port plays two sounds: a chime when the Ready button becomes enabled and a double chime when the match ends ([ux-specification.md](ux-specification.md)). Both are generated by `tools/chimes/build.py` from sine tones with the Python standard library, are self-made and need no notice. Each must be self-made or carry a license that allows redistribution, such as CC0. When the license asks for a credit, the notices file carries it.

---

## Software That Is Replaced

| Reference dependency | License | Port replacement | Replacement license |
|---|---|---|---|
| Electron | MIT (plus Chromium's notices) | Godot 4.8 .NET | MIT, plus the third-party components Godot bundles |
| h3-js | Apache-2.0 | pocketken.H3 4.5.x | Apache-2.0 |
| better-sqlite3 and SQLite | MIT; SQLite public domain | Microsoft.Data.Sqlite 10.0.x with SQLitePCLRaw and SQLite | MIT; SQLitePCLRaw Apache-2.0; SQLite public domain |
| fflate | MIT | `System.IO.Compression` in .NET | MIT (.NET) |
| dotenv | BSD-2-Clause | .NET configuration or a small reader | MIT (.NET) or none |
| Leaflet | BSD-2-Clause | Godot rendering | Covered by Godot |
| uPlot | MIT | To be chosen in G4.3: Godot drawing or a chart library | To be checked when chosen |

`AgentWars.Host` references `System.Security.Cryptography.ProtectedData` 10.0.x (MIT) to keep a model key encrypted for the Windows user ([architecture-v1.md](architecture-v1.md), Model Calls as Built). It ships with the host and has a section in the notices.

pocketken.H3 depends on NetTopologySuite (BSD-3-Clause), so NetTopologySuite ships with the core and has a section in the notices. The core does not use the polygon functions that need it (settled in G2.2). The presentation project uses NetTopologySuite's union, polygonizer and triangulator to build the meshes of the splash screen's letters, and references the same version directly. `AgentWars.Core/Geometry` also adapts the disk order and line algorithms of Uber's H3 C library, which is Apache-2.0 like the package, and the pocketken.H3 notice says so.

---

## What a Release Must Carry

Every platform's download carries all of these, in the same folders.

- **Godot's license and its bundled third-party notices.** Godot ships components such as FreeType and mbedTLS under their own terms. The engine's `COPYRIGHT.txt` lists them for the exact version used. The repository vendors it, with `LICENSE.txt`, under `licenses/`, and every export carries the folder.
- **The .NET runtime notices.** A C# export ships parts of the .NET runtime, which has its own third-party notices file. `licenses/` holds it and the runtime's license, copied from the runtime pack that the export ships.
- **Every NuGet package that ships,** with its license text and copyright line.
- **Every dataset above,** with its credit, citation and terms.
- **Fonts,** with the OFL text.

---

## Tools That Do Not Ship

The data pipelines use psycopg (LGPL-3.0), rasterio, shapely, fiona, pyproj, the Python h3 package, PostgreSQL (PostgreSQL License) and PostGIS (GPL-2.0-or-later). None of them ships with the game, so their terms apply to the tools only. The notices file says so, as the reference's does.

The development tools don't ship either. They are the two Godot MCP servers, `@coding-solo/godot-mcp` and `@tugcantopaloglu/godot-mcp` (both MIT), and the test packages of the disposable toy in `learning/HexToy/` and of the port's own test projects: xUnit.net and its Visual Studio runner (Apache-2.0) and Microsoft.NET.Test.Sdk (MIT).

The golden files are used only by tests. Those in `reference/h3/` are output of h3-js (Apache-2.0). Those in `reference/scenarios/` are output of the reference's own engine, and their terrain kinds are derived from the EarthEnv land cover in the packs, so treat them under the same non-commercial term. The export of the second set runs better-sqlite3 (MIT) in a copy outside this repository ([reference/README.md](../reference/README.md)).

---

## Checks

The notices check, the checks of the vendored notices and the release check are built.

- **Notices check.** **Built:** `dotnet test AgentWars.Guardrails.Tests`. It reads `obj/project.assets.json` of the core, host and presentation projects (indirect packages included) and the client's Godot SDK version, and requires a section in `THIRD-PARTY-NOTICES.md` for each shipped package, with its version and the word `Copyright`. It also requires the fixed credits of the datasets and the data-generation tools. It replaces the reference's npm-based `notices:check`, which cannot find a new dataset on its own either: datasets get fixed entries in the test. Build first, so that the assets files exist. A vendored file or a new dataset needs a new entry in the test, because it cannot be found by itself.
- **Vendored notices check.** **Built:** the same project's `VendoredNoticesTests`. `licenses/` must hold one `godot-<version>` folder for the client's Godot SDK version and one `dotnet-runtime-<version>` folder whose major and minor version match the client's target framework, each with its two files filled. The runtime's patch version depends on the build machine's SDK, so `tools/export_client.py` checks it against the export's own runtime configuration and fails the export when `licenses/` is for another version.
- **Release check.** **Built:** `python -m tools.release_package` exports every map for each platform (`--platform windows|linux|macos|all`), requires the notices (Godot's and the .NET runtime's among them), the license, the README and each map's elevation pack, refuses debug symbols, saved matches, keys, certificates and logs, and compares every copied pack with `SHA256SUMS` before it zips the folder. The export itself fails when `licenses/` is for another runtime version than the one shipped.

---

## Open Items

| Item | When |
|---|---|
| Chart library for the charts dialog, and its license | G4.3 |
| Whether a free Steam release meets EarthEnv's non-commercial term, and how the Steamworks SDK's own terms fit an MIT-licensed repository | Before the Steam build |
| Replacement land-cover data, if a paid build is ever wanted | Only if that changes |
