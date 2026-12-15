# Execution Plan: Short Visual Pass

## Goal

Deliver Milestone G7.4 of `doc/devleopment-plan-godot-v2.md`: the first version of light, water, solid unit tokens with a stem, coastlines, national and state borders, roads, railways, and place and city names on the 3D map. It must look good in a live match and in a replay, on the global map and on Western Europe, because the video may be filmed around December 19.

Read the decisions log first (`.spec/2026-12-14-feature-vg7-4-visual-pass-decisions.md`). Its `User` rows are binding.

| Phase | Result | Depends on | Size (code and tests) |
|---|---|---|---|
| 1 | One home for zoom limits and drawing order, and a `closest` view for pictures and measurements | Nothing | Medium, about 500 lines |
| 2 | The new light, with the palette's colors unchanged | 1 | Small, about 200 lines |
| 3 | Faint ripples on the sea | 1 | Small, about 250 lines |
| 4 | Coins with a shaded edge and a stem | 1 | Medium, about 450 lines |
| 5 | The hex marks of the terrain shader in one shared shader file, with no change on screen | Nothing | Small, about 150 lines moved |
| 6 | The five line styles with their contrast tests, and the coastline on the map | 1, 5 | Medium, about 400 lines |
| 7 | Borders, roads and railways read from their packs and cut into map tiles | 1 | Large, about 900 lines |
| 8 | National borders on the map | 6, 7 | Medium, about 450 lines |
| 9 | City names from the naming pack, and yellow disks on named cities only | 1 | Small, about 300 lines |
| 10 | State borders, roads and railways at the closest zoom | 8, 9 | Medium, about 350 lines |
| 11 | The rules for names: which, where and in what colors | 6 | Large, about 1,200 lines |
| 12 | Fonts, and the names on the map | 8, 9, 10, 11 | Medium, about 600 lines |
| 13 | Every view compared and measured, and the documents finished | All above | Small, mostly documents |

Names come last and can be left out without undoing anything else.

Phase 9 comes before Phase 10 on purpose. Today the closest zoom builds two nodes for each of Western Europe's 7,957 city cells at its first frame. Phase 9 cuts that to the named ones, so Phase 10 can measure its own cost.

## Rules for Every Phase

- **Targeted tests only.** Build with `dotnet build` (no warnings), then run the tests that the phase names. Don't run whole suites. A later review stage does that.
- **Repeat new tests.** Run each new test class five times, at least twice while another build runs. No test may depend on a short time limit, a fixed wait, an order or another test.
- **Comments.** Every new type and member gets its orienting comment (rule 04) in the same edit. Files stay under 600 lines. `CameraRig.cs` has 577, so don't add to it.
- **Where code goes.** What is drawn, when, where and in what color is decided in `AgentWars.Presentation`, with unit tests. `AgentWars.Godot` only makes meshes, materials and nodes from it.
- **Look at your pictures.** For each picture that a phase lists: build, take it, open it with the Read tool, and compare it with the named example. Say in your report what you saw.
- **Read the client's output.** Godot exits with 0 after a script error. Also run `python tools/check_scene.py` in each phase that changes `AgentWars.Godot`.
- **The other branch.** Read **Shared Files** below before you edit one of them.
- **Documents.** Each phase updates the paragraphs it makes wrong, in the same change. Phase 13 is only for what needs the whole.
- **Reference files** are read with `git -C ../agent-wars-public show v3.10.3:<path>`. Never change that clone.
- **No plan labels** in code, documents, commit messages or the decisions log.

## What Shows at Each Zoom

The user chose Electron's own zoom limits. Electron has two kinds of limit.

**The map's zoom level.** Electron's zoom `z` makes the whole circle of longitude `256 × 2^z` pixels wide. The port uses the same number, but for a map that is always 1,000 pixels high, so that the window's size changes nothing:

`z = log2(W × 1000 / (2 × D × tan(22.5°)) / 256)`

`D` is the camera's distance. `W` is the world width of 360 degrees of longitude, `40075016.6856 × SurfaceFrame.UnitsPerMeter`: about 479 on the global map and 3,354 on Western Europe. 1,000 pixels is about the height of Electron's map in a maximized window on a 1080p screen.

**The detail view.** Electron switches its detail view on when the hex in the middle of the view fills 80% of the view, and off at 70% (`src/renderer/map/terrainView.ts`). The port's camera stops at distance 20, where a usual hex fills only 41% to 51%. `CloseViewGate` already handles that: on at 90% and off at 79% of the largest fill that the camera reaches.

For every hex that can't reach that 80%, which is all of Western Europe and the global map between about 58 degrees south and north, this means: **on at distance 22.2 or nearer, off at 25.3 or farther**. The window's size and shape don't matter, because the fill is measured against the view's depth on the ground.

**Stretched hexes.** The projection stretches hexes near the poles: spans reach 145 on the global map and 306 in Eastern Europe, where some hexes also have a false span because they cross the frame's edge. Uncapped, the detail view would start there at distances of 160 to 350 and ask for the roads of half a map. So the span that the gate uses is **at most 26.5**. Even there the detail view starts at distance 30 or nearer and ends at 34.3 or nearer.

| Kind | Electron's limit | Global map | Western Europe |
|---|---|---|---|
| Coastline | Always | Always | Always |
| Continent and ocean names | Not in the detail view | Not in the detail view | Not in the detail view |
| Larger continent names (27 instead of 18 px) | `z` 4 or more | Distance 141 or less | Always outside the detail view |
| National borders and country names | `z` 4 or more, and the detail view | Distance 141 or less | Always |
| Large sea names | `z` 4 or more, and the detail view | Distance 141 or less | Always |
| State borders and names, small water names | Detail view | Detail view | Detail view |
| Roads and railways | Detail view | Detail view | Detail view |
| City names and yellow disks | Detail view | Detail view | Detail view |

A country name also needs `z ≥ min_zoom + 1`, and the other kinds have their own rules in `mapLabelRules.ts` and `mapLabelPlacement.ts`. Phase 11 ports them.

Other regions differ a little. The widest ones, such as South America and Eastern Europe, are at `z` 3.7 to 3.8 at their farthest distance, so national borders and country names are missing there and appear one or two wheel steps in. They do show at the opening view. That follows from the same formula and is not a fault.

What that gives at 16:9:

| View | Global: distance, `z` | Global shows | Western Europe: distance, `z` | Western Europe shows |
|---|---|---|---|---|
| Wide | 208, 3.4 | Coastlines, continent and ocean names | 220, 6.2 (a match opens at 125, 7.0) | Coastlines, national borders, and continent, ocean, country and large sea names |
| Middle | 104, 4.4 | Also national borders, larger continent names, 106 of the 258 country names, and large sea names | 110, 7.2 | Same as wide |
| Close | 60, 5.2 | Same, with 171 of the country names | 60, 8.0 | Same as wide |
| Closest | 20, 6.8 | Coastlines, all borders, roads, railways, and country, state, city, large sea and small water names. No continents or oceans | 20, 9.6 | Same kinds as the global map |

**Reaching the closest view.** The wheel's step is 1.15 and the camera stops at 20, so zooming in always ends inside the detail view. It takes 8 steps from distance 60. One step out (23) keeps the detail view, and a second one (26.5) ends it. The player can pan freely there. That range is narrow but usable. Don't change the limits or the camera to widen it.

**A fault to fix on the way.** `MatchMap` measures the fill with the map's first cell. On the global map that is a hex at 79 degrees north, which the projection stretches to 39 units instead of about 10, so the detail view starts at distance 44. Electron measures the hex in the middle of the view. Phase 1 does the same. The airport, seaport and city marks share this gate, so on the global map they move to their own cells nearer in than today.

## The Drawing Order

From bottom to top:

1. Terrain and water.
2. Coastline, state borders, disputed state borders, national borders, disputed national borders, roads, railways. Electron has the same order: its coast pane is 260, its border pane 270, and the roads lie above both.
3. Hex grid, territory borders, home dashes and the selection outline.
4. City disks, airport and seaport marks.
5. Place names and city names.
6. Coins, order lines, playback and sight marks.

Electron draws its names under the hex borders. Here they go over them, by the user's decision. Coins cover names, as in Electron.

**How lines stay under the hex borders.** The grid, the territory borders, the home dashes and the selection are painted by `terrain.gdshader` itself, so nothing that is drawn later can lie under them by render priority. Each line instead fades out where a hex mark covers its pixel: a shared shader function returns how much of the pixel the hex marks cover, and the line multiplies its alpha by 1 minus that. This doesn't depend on depth, on sorting or on the view. A prototype showed it working on flat ground and in the Alps.

The numbers live in `MapDrawOrder` in `AgentWars.Presentation/Map`:

| Constant | Value | Who uses it |
|---|---|---|
| `StateBorders`, `DisputedStateBorders`, `NationalBorders`, `DisputedNationalBorders`, `Roads`, `Railways` | -20 to -15, in this order | Phases 8 and 10 |
| `InfraMarks` | -11 | Phase 1. `InfraLayer`: the glyphs and the disks' rims, which are 0 today. The disks' fill is opaque and needs no number |
| `NameHalos`, `Names` | -10, -9 | Phase 12 |
| `InspectionHalos`, `InspectionLabels` | -8, -7 | Nobody yet. Kept for the other branch's production labels, codes and icons, which Electron draws under the units too |
| `CoinBodies` | 1 | Phase 4: bodies, rims, edges and stems |
| `CoinSymbols` | 2 | Phase 1. The type symbols of `UnitCoinKit`, which are 0 today |
| `CoinBadgeHalos`, `CoinBadges` | 3, 4 | Phase 1. The count and the `¤` of `CoinStack`, which are -1 and 0 today |
| `OrderLines` | 5 | Phase 1. `OrderLineLook` and the casing in `SightLayer`, 2 today |
| `CoinSelection` | 6 | Phase 1. The gold ring of `UnitCoinKit` and the colored line in `SightLayer`, 3 today |
| `Playback` | 7 | Phase 1. `PlaybackLayer`'s sprites and the ring in `SightLayer`, 4 today |

**Don't keep today's coin numbers.** With bodies at 1 and symbols at 0, every symbol and count disappears behind its own coin. A prototype showed exactly that, and showed symbols, counts and names right with the numbers above. All of today's numbers rise together, so what lies over what stays the same.

The coastline and the hex marks have no number, because the terrain shader draws them in this order itself.

## Line Styles

Widths are pixels on the screen at every zoom. Dash lengths are pixels too.

| Kind | Core | Core width | Outline | Full width | Dash on, off | Electron's value |
|---|---|---|---|---|---|---|
| Coastline | `A8D4EA`, opaque | 1.5 | `0C2740`, 0.95 | 3.4 | Solid | `6D8EA6`, 1.5 px |
| National border | `2A2140`, opaque | **2.2** | `FFF6DC`, 0.8 | **4.8** | Solid | `4E6273` at 0.8, 1.25 px |
| Disputed national border | Same | 2.2 | Same | 4.8 | 2, 4 | Same, dash 1, 3 |
| State border | `2A2140`, 0.95 | 1.1 | `FFF6DC`, 0.45 | 2.6 | 4, 3 | `4E6273` at 0.6, 1 px, dash 4, 3 |
| Road | `FFF3C8`, opaque | 2.0 | `3A2410`, 0.9 | 3.6 | Solid | White 2.0 on black 3.3 at 0.75 |
| Railway | `FFFFFF`, opaque | 1.3 | `15171A`, opaque | 3.0 | 5, 6 | Black 1.85 at 0.75 on white 3.0 at 0.5, dash 7, 5 |

A dash cuts only the core. The outline is always solid. National borders were 1.7 and 4.0 pixels in the sample pictures, and the user asked for a little more.

**The contrast rule.** For each kind and each ground color, take the core and the outline, blend each with the ground at its opacity, and compute the WCAG contrast ratio with the ground. The larger of the two must be at least 3.0. **Blend in linear light, not in sRGB**, because Godot does: mix the linear values of the two colors, then convert back. A test with a quad and a `Label3D` confirmed it. At half opacity the two ways differ a lot, so a test that blends in sRGB passes colors that fail on the screen. The ground colors are the eight of `TerrainPalette.ColorOf`, plus `ExploredSea`, `UnexploredSea` and `Unexplored`. The table's values give 3.2 or more, with the state border on forest the lowest. The sample pictures had 0.85 for the coast's outline and the state border's core, which gives only 2.6. Electron's own coastline falls to 1.17 here and its national border to 1.37, which is why the colors change.

**The difference rule.** Every two kinds differ in at least one of these:

- The CIE76 color distance of their cores is 25 or more. The nearest pair of two solid kinds is coastline and road. Coastline and railway have 25.1, and road and railway only 22.8, but a railway is dashed.
- One is dashed and the other solid.
- For two kinds of border, the full width differs by 1.5 times or more.

A solid kind must also have an outline whose contrast with its core is 3.0 or more, so that no line can pass for the grid, a territory border or an order line.

## Name Styles

Sizes are pixels on the screen. Electron's values are in `MAP_LABEL_KIND_STYLES` (`mapLabelRules.ts`) and in the Standard theme of `mapThemes.ts`.

| Kind | Size | Weight | Letter spacing | Halo | Changed from Electron |
|---|---|---|---|---|---|
| Continent | 18, or 27 beside countries | 600 | 0.35 em, capitals | 3 | Opacity beside countries 0.95, not 0.8 |
| Country | 13, or 19.5 in the detail view | 600 | 0.12 em, capitals | 2 | Opacity beside states 0.95, not 0.6 |
| State | 12 | 600 | 0.04 em | 1.5 | Was 11, weight 400, halo 1 |
| Ocean | 12 | 400 italic | 0.3 em, capitals | 2 | Colors only |
| Large sea | 11 | 400 italic | 0.06 em | 1.5 | Was 9.75 |
| Small water | 10 | 400 italic | 0.04 em | 1.5 | Was 8.25, halo 1 |
| City | 14 to 23: the width of the city's cell × 0.165 | 600 | None | 2 | Electron uses the system's font at weight 400 |

| Colors | Ink | Halo |
|---|---|---|
| Land names | `1B1E23` (Electron `3B3F46`) | `FFFFFF` at 0.85 |
| City names | `000000` | `FFFFFF` at 0.85 (Electron 0.55) |
| Water names | `C9E1F0` (Electron `2A5676`) | `0F1A26` at 0.9 |

**The contrast rule.** Blend in linear light, as for the lines. Blend the halo with the ground, at the halo's opacity times the name's. Blend the ink with that, at the name's opacity. The contrast between the two must be at least 7.0 for a name on its own kind of ground, and at least 4.5 on the other kind, because names reach over coasts. Use the same ground colors as for the lines. `ExploredSea` and `UnexploredSea` are sea, and the other nine are land. The terrain kind Water counts as land, because its palette color is what the land inside a Water hex gets.

The tables give 8.6 or more for land names and 11.9 for water names on their own ground, and 8.4 and 5.7 on the other. Electron's country names in the detail view have 2.0 here.

**How text is drawn matters as much as its color.** In the sample pictures the ink was dark and the names still came out gray. A test with Godot's `Label3D` on forest green measured why, for a 13 px name:

| How the text is made | Contrast on the screen |
|---|---|
| Font at its final size, linear filter | 5.2 |
| Font at two or four times its size, with mipmaps | 3.2 to 3.7 |
| Signed distance field font | 5.7 |
| **Font at twice its size, linear filter, no mipmaps** | **11.5** |

Phase 12 uses the last one.

## Shared Files

The branch `feature/vG4.2-console-panels-dialogs` edits some files that this plan also touches. Read its version first in its own worktree (only read). Keep each edit to what is listed, and don't move or reformat other lines.

| File | Phase | The whole edit |
|---|---|---|
| `AgentWars.Godot/Play/MatchMap.cs` | 1, 3, 8, 12 | The gate's hex, the ripples' strength, and one field with a few calls for `MapDetails` |
| `AgentWars.Godot/Terrain/MapScene.cs` | 6 | One line that turns the coastline on for a strategic map |
| `AgentWars.Presentation/Map/MapLaunchOptions.cs` | 1 | One more allowed word for `view` |
| `AgentWars.Core/Maps/GameMap.cs`, `GameMapLoader.cs` | 9 | One property and one line |
| `doc/ux/map-surface.md` | Most | Only the paragraphs about this milestone |
| `doc/ux-specification.md`, `AGENTS.md`, `doc/architecture-v1.md`, `doc/terrain-pipeline.md`, `doc/licensing-and-data-v1.md` | As named | Only the paragraphs about this milestone |

The other branch doesn't touch `SceneContent.cs`, `MapLoader.cs`, `InfraLayer.cs`, `TokenLayer.cs`, `CoinStack.cs`, `UnitCoinKit.cs`, `TerrainView.cs` or `terrain.gdshader`, so edit those freely.

No phase edits `CameraRig.cs`, `HexMarks.cs` or `MapBoard.cs`, any other file in `AgentWars.Godot/Play`, or anything in `Chrome`, `Replay`, `Tooltips`, `Settings`, `Panels`, `Lobby` or `Build`.

**`GameMap.cs` and `GameMapLoader.cs`.** The other branch's commit d81f2ff adds the property `Places` after `Weather`, and one line after `Weather = …` in the loader. This plan adds `CityNames` after `FeatureCells` in both files, so the edits don't touch. Whoever merges second keeps both properties and both lines. They don't depend on each other: `Places` is the caption of a strategic hex from the strategic naming pack, and `CityNames` is the name on a tactical cell from the tactical one.

**For whoever merges second:**

- Change `InspectionLayer`'s own render priority to `MapDrawOrder.InspectionLabels` and `InspectionHalos`.
- Pass the screen boxes of its labels to `MapDetails` as reserved boxes (Phase 12), so that names avoid them.
- T hides the terrain's fill and the city names, which give way to the hex codes as in Electron. The lines and all other names stay. Connect T to `MapDetails.SetCityNamesShown(bool)`, which hides only the city names; the yellow disks stay. Don't connect T to `SetShown`.
- The new-game map preview uses `MapScene`, so the coastline shows there by itself. Borders and names don't, unless the preview makes a `MapDetails`.

## Pictures and Measurements

### Taking a Picture

Run from the repository root in PowerShell after `dotnet build`. `$S` is your own scratch folder:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
& $env:GODOT_PATH --path AgentWars.Godot --resolution 1280x720 -- match=western_europe sides=2 seed=1 observe=on view=closest look=831f9dfffffffff matches=$S/matches screenshot=$S/alps.png
```

No option gives the closest zoom today. `view=closest` is new in Phase 1, and the other options exist. An observer sees every hex as explored. For unexplored ground, leave out `observe=on`.

Use `sides=6` on the global map. These places show each terrain. `look` takes a hex of any size:

| Place | Map | `look` | Shows |
|---|---|---|---|
| Alps | western_europe | `831f9dfffffffff` | Mountain, forest, plains, lakes |
| Paris | western_europe | `831fb4fffffffff` | Plains, and a city with many roads |
| Rotterdam | western_europe | `83196bfffffffff` | Coast, cities, sea, a national border |
| Cairo | global | `823e67fffffffff` | Desert, coast, a railway |
| Ganges | global | `823d8ffffffffff` | Plains, dense roads |
| Congo | global | `826a9ffffffffff` | Forest |
| Scandinavia | global | `8208f7fffffffff` | Coast, wetland, forest |
| Greenland | global | `820617fffffffff` | Arctic, stretched hexes |

The example pictures were in a temporary folder of the session that wrote this plan. They are gone, and the tables here are what counts. These show the chosen look:

- `4-styles-alps-closest.png`: the five styles and the drawing order. National borders are now wider, and names must be darker.
- `3-light-western-europe-close.png` and `3-light-global-middle.png`, panel A: light and water.
- `2-coins-close.png`, panel A: edge and stem.

The `electron-*.png` pictures show the Electron game. A rough prototype of everything is in `../run1/proto` beside that folder: `AgentWars.Godot/Play/ProtoLayer.cs`, `Terrain/map_line.gdshader`, and the changed `Terrain/CoinStack.cs`, `MapLighting.cs` and `terrain.gdshader`. Read it to see how something was done. Don't copy it, because it breaks this repository's rules.

### Measuring Frame Times

The target is 16.7 ms at the 99th percentile on the global map with six sides. The wide view is already at the limit: single runs of today's code gave 15.7 and 16.9 ms. Middle and close gave anything from 17 to 43 ms in the same runs, probably because other programs were busy. So:

1. Check that no other Godot, Electron or test program is running (the command lines in `Get-CimInstance Win32_Process`). If the other session's is, wait. Never stop it.
2. Measure **before** you change code, three times, then the same **after**, with the same options:

   ```powershell
   & $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 observe=on matches=$S/matches measure=$S/before-1.json
   ```

   For Western Europe use `match=western_europe sides=2` instead. Each file holds `views.<name>` with `p99_ms`, `average_ms` and `worst_ms`, for `wide`, `middle`, `close` and, from Phase 1 on, `closest`. Name the files `$S/p<phase>-<before or after>-<map>-<n>.json`. The three **after** files of one phase may serve as the **before** files of the next, when no other change has been made to the client in between and no other program was busy.
3. Compare the **median** of the three 99th percentiles (`p99_ms`) and of the three averages, for each view. If the three 99th percentiles of a view differ by more than 2 ms, something disturbed them: run three more and use all six.

A phase passes when, in each view that it draws in, the median 99th percentile is at most 16.7 ms, or at most 0.3 ms more than before when it was already over. If it doesn't pass, take the phase's own remedies in order, and measure again after each. If none is enough, keep the cheapest version that still looks right, log the numbers as a decision, and report it as unfinished. Don't drop a feature or change a zoom limit to pass.

---

## Phase 1: Zoom Limits, Drawing Order and the Closest View

**Why.** Every later phase asks what shows now and what lies over what. One tested answer keeps them from disagreeing.

**Work in `AgentWars.Presentation`:**

- `Map/MapZoom.cs`: the formula above as `Of(double distance, double unitsPerMeter)`, with the reference height (1,000) and `CountryZoom` (4) as named constants.
- `Map/MapDetailLevel.cs`: an immutable record with `Zoom` and `IsDetail`, and the rules `ShowsNationalBorders`, `ShowsStateBorders`, `ShowsRoadsAndRailways` and `ShowsCities`. Port `adminBorderGroupsForView` from `src/shared/adminBorderRules.ts` with the four tests of that file that apply.
- `Map/MapDrawOrder.cs`: the table above.
- `Surface/DetailView.cs`: answers "is this the detail view" for the span of the hex in the middle of the view. The limits depend on that span, capped at `MaxSpan` (26.5), so they are computed for each span it is given, and the on or off state is kept while the middle hex changes. Signature: `bool Update(double? span, double distance, double aspect)`, with the median span given to the constructor. When the middle of the view has no hex, use the map's **median** span. Change `CloseViewGate.Update(double fill)` to `Update(double fill, double maxFill)`, drop the constructor's argument, and keep its constants.
- `Surface/CameraPose.ForView`: `"closest"` gives `MinDistance`. Its other names fall through to `CloseDistance`, so add the case, and update the method's comment.
- `Map/MapLaunchOptions.cs`: `view` also takes `closest`.

**Work in `AgentWars.Godot`:**

- `Surface/HexSpan.cs` gets `Median(frame, cells)`, the median span of the map's strategic cells, with a test in `DetailViewTests`.
- `MatchMap.cs`: replace `_hexSpan` and `_closeGate` with `DetailView`, built with `HexSpan.Median` of `_scene.Cells`. Find the middle hex from the camera's target, only when the pose has changed: `HexGrid.CellAt(frame.LatLngAtWorld(x, z), StrategicResolution)`, and no hex when the map's cells don't hold it. `HexSpan.Of` gives its span. Keep the frame's `MapDetailLevel` in a property. `InfraLayer` gets the answer as today.
- `AgentWars.Godot/Terrain/TestPlaces.cs`: the command `"steep-closest"`, which is the steep hex at `"closest"`.
- `AgentWars.Godot/MapMeasurement.cs`: a fourth view, `("closest", "steep-closest")`, and its comments that say three views.
- `AgentWars.Godot/MapMeasurement.cs` and `AgentWars.Godot/MapScreenshot.cs`: wait while any node is in the group `map-details-loading`: before the picture, and before each view starts to record, never while it records. No node is in it yet. Phases 8 to 12 use it, and it avoids changes to other files in `Play`.
- `OrderLineLook`, `UnitCoinKit`, `CoinStack`, `PlaybackLayer`, `SightLayer` and `InfraLayer` take their priorities from `MapDrawOrder`, as its table says. The numbers change, and nothing changes on the screen. Search `AgentWars.Godot/Terrain` for `RenderPriority` and for transparent materials without one, so that none keeps an old number. Coin bodies stay opaque until Phase 4.
- `tools/measure_busy_map.py`: add `closest` to `VIEW_NAMES`, and change `tools/tests/test_measure_busy_map.py` with it.

**Tests:**

- New `Map/MapZoomTests`: distance 141.2 on the global map gives 4.0 within 0.01, and halving the distance adds 1.
- New `Map/MapDetailLevelTests`: each row of the limit table just inside and just outside its limit, on both maps. Then every kind at the wide, middle, close and closest distances of both maps, at window shapes 1.6, 1.78 and 2.1.
- New `Map/MapDrawOrderTests`: the whole order as one list that must rise strictly.
- New `Surface/DetailViewTests`: on at 22, still on at 25 and off at 26, for spans 8 to 11. Spans of 39.3, 145 and 306 turn on at 29.9 and not at 31, and are off at 35. With no hex the median span decides. Moving to another usual hex at distance 24 keeps the state. Zooming in with `CameraPose.Zoomed` from the opening distance of both maps ends in the detail view, and one step out keeps it.
- Changed: `Board/InfraMarksTests.TheCloseViewSwitchesWithHysteresis` (the gate's new signature, same numbers), `Map/MapLaunchOptionsTests` (`view=closest`) and `Surface/CameraTests` (the new view).

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapZoom|FullyQualifiedName~MapDetailLevel|FullyQualifiedName~MapDrawOrder|FullyQualifiedName~DetailView|FullyQualifiedName~InfraMarks|FullyQualifiedName~MapLaunchOptions|FullyQualifiedName~Camera"` and `python -m unittest tools.tests.test_measure_busy_map`.

**Check by eye:** `view=closest` at the Alps and at Cairo. The marks stand on their own cells in both. With `view=close` at Cairo they stay in the middle of their hexes. A sample recording and a live match at `middle` look as before: symbols, counts, the gold ring, order lines and sight lines.

**Measure:** nothing new is drawn, so this is the baseline of all four views. Measure the global map and Western Europe (`sides=2`) three times each, as **Measuring Frame Times** says, and keep the files for Phase 13. Name them `p1-after-...`.

**Documents:** `AGENTS.md` (the `view` and `measure` rows), `doc/ux/map-surface.md` (Close view).

---

## Phase 2: Light

**Why.** A lower, warmer sun shows the relief better. The palette's colors must not look different.

**The numbers.** The sun's rotation becomes -36, 35, 0 degrees, its energy 1.45, and its color (1.0, 0.96, 0.89) in linear values. The ambient light is **computed**, so that flat ground gets exactly today's light. For each linear color channel:

`ambient = oldAmbient × 0.55 + sin(48°) × 1.1 − sin(36°) × 1.45 × sunColor`

`oldAmbient` is the linear value of the sRGB color (0.72, 0.76, 0.85). The new ambient has energy 1. It comes out near (0.23, 0.30, 0.44).

**Work:**

- `AgentWars.Presentation/Map/MapLight.cs`: the sun's angles, energy and color, the computed ambient, and `OnFlatGround`, which gives the light of a flat spot per channel.
- `MapLighting.cs` reads it. `LightColor` and `AmbientLightColor` take sRGB values, so convert with `LinearToSrgb`.
- `MapLighting` holds its own copy of the lit unexplored sea as the background color. Compute it from `TerrainPalette.UnexploredSea` and `MapLight` instead. It should come out as it is now.

**The darker desert.** In the sample pictures a patch of desert was up to 4% darker, while plains and sea stayed within 3 levels of 255. Find out why before you change a number: compare the same flat desert in two pictures that have no new lines. If flat ground matches and only slopes are darker, lower the sun's energy a little. The formula then raises the ambient light by the same amount, and flat ground stays right. Stop when the mean of the desert matches too.

**Tests:** new `Map/MapLightTests`: flat ground's light equals today's within 0.5% in each channel, every palette color on flat ground differs by at most 1 level of 255, and the background equals the lit unexplored sea.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLight"`.

**Check by eye:** Cairo and the Alps at `close`, and the global map at `middle`, before and after. Average a patch of at least 60 by 40 pixels of the same desert, plains, forest, arctic and sea in both pictures, with Python and Pillow in your scratch folder. Every mean is within 3 levels in each channel. Report the numbers.

**Measure:** wide and middle. No cost is expected. Remedy: the old angles with the new colors.

**Documents:** `doc/architecture-v1.md` (Lighting), `doc/ux/map-surface.md` (Terrain and Exploration).

---

## Phase 3: Ripples on the Sea

**Why.** The sea is one flat color. Faint ripples make it read as water.

**Work:**

- `AgentWars.Presentation/Surface/SeaRipples.cs`: `Strength(distance, maxDistance)`, which is 1 up to 0.6 of the largest distance, falls evenly to 0 at 0.75 of it, and is 0 beyond. That switches ripples off at the wide view, as the user decided. The global map opens at its largest distance, so it opens without them. Regions open at 0.49 to 0.57 of theirs, depending on the region and the window, so every region opens with ripples. Also `NoiseTexture()`: a tileable gray noise of 256 by 256 bytes, made by a small fixed formula with no random numbers, with a mean of exactly half.
- `TerrainView` makes the texture once, with mipmaps. `MatchMap` sets `ripple_strength` beside `SetPixelWorld`.
- `terrain.gdshader`: inside `if (ripple_strength > 0.0 && water > 0.0)`, read the noise twice at different scales, with slow, opposite drifts (about 0.12 and 0.4 world units a second). Multiply the sea by `1 + n × 0.14 × ripple_strength`, where `n` runs from -1 to 1. No glints. The prototype computed its noise in the shader, and that was most of its 1.9 ms at the wide view. Don't do that.

**Tests:** new `Surface/SeaRipplesTests`: the strength at the wide, middle, close and closest distances of both maps, and 1 at the opening distance of every region (`CameraFit.Opening`) at window shapes 1.6, 1.78 and 2.1. The noise is the same on every call, its opposite edges join, and its mean is half within 0.5%.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~SeaRipples"`.

**Check by eye:** Rotterdam at `close` and the global map at `middle` show faint ripples. The global map at `wide` shows none. The mean color of a sea patch is within 2 levels of the picture before.

**Measure:** all four views on both maps, because Western Europe opens with ripples. Remedies: one noise read instead of two, then a strength that ends nearer in.

**Documents:** `doc/ux/map-surface.md` (Terrain and Exploration).

---

## Phase 4: Solid Coins With a Stem

**Why.** A coin faces the camera exactly, so its side can't be seen, and it looks like a flat disk that floats.

**The shape.** Sizes are world units unless they say otherwise. The nodes of a coin are children of `CoinStack.Root`, which is scaled by `CoinScale` (1.875), so divide a world size or place by it before you set it on a child. The edge is the exception: its numbers are already in the coin's own, unscaled space. A coin's local up is its face's direction, and its local +Z points down on the screen.

- **Edge.** A ring of 48 segments at the coin's radius, swept by (0, -0.3, 0.5) in the coin's own space. The camera sees a crescent below the coin. Its color is the body's color times a shade from 0.42 to 0.8 that changes around the ring, lightest at the upper left, and 0.8 of that at the far rim. The shades are vertex colors, so every seat shares one mesh. It isn't lit, like the rest of the coin.
- **Height.** `TokenPlacement.Hover` goes from 1.7 to 3.3. The sample coins of the map proof (`TokenLayer`) have no stem and must not rise. Give them `SampleHover` (1.7), and let `UndersideHeight` take the hover as an argument. Playback marks sit above the coin and rise with it.
- **Stem.** A cylinder with radius 0.17 at the top and 0.13 at the foot, in the body's color darkened by 45%. Its top is at the coin's lower rim: 0.8 of the coin's drawn radius (3.0) toward the camera, and 0.56 of it below the coin's middle. It goes straight down to the ground **at that point**, not at the middle of the hex. A flat disk of radius 0.4 marks its foot.
- A pile has one stem, and an edge on each coin. Coins that fade, and last-seen coins, have stems with the same opacity. A moving coin takes its stem along, and the foot follows the ground.

**Work:**

- `AgentWars.Presentation/Surface/TokenStem.cs`: from the ground, a place and the camera's rotation, it gives the top, the foot and the length. Never shorter than 0.1.
- `AgentWars.Presentation/Surface/CoinEdge.cs`: the ring's vertices, shades and indices.
- `UnitCoinKit`: the new meshes, and their materials by color and opacity, reused as the body's are.
- `CoinStack`: edges, stem and foot. If the file grows past 400 lines, move the stem to `CoinStem.cs`. The stem's place changes when the camera turns and when the relief changes, so `UnitLayer.Face` and `PutOnGround` both set it.
- **Coins over names.** Names are drawn without a depth test, after everything solid, so they would cover coins. Opaque coin bodies, rims, edges and stems therefore get the transparency `AlphaDepthPrePass` and the priority `CoinBodies`. Symbols, counts and `¤` already have higher ones from Phase 1. They still write depth, so order lines behind a coin stay hidden.
- `TokenLayer` draws the sample coins of the map proof and of battles. Only its height constant changes.

**Tests:**

- New `Surface/TokenStemTests`: on every hex of both maps, at 12 rotations and both reliefs, the foot lies in the coin's own hex and on the drawn ground. Leave out hexes beyond 84 degrees, as `TokenVisibilityTests` does.
- New `Surface/CoinEdgeTests`: the ring closes, the shades stay in their range, and every shade is darker than the body.
- Run `TokenVisibilityTests`, `PlacementTests` and `SightMeshTests` too. They use `TokenPlacement` and must pass without an edit. So keep the three-argument `UndersideHeight` and `CenterHeight`, which use the new `Hover`, and add overloads that take the hover.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~TokenStem|FullyQualifiedName~CoinEdge|FullyQualifiedName~TokenVisibility|FullyQualifiedName~PlacementTests|FullyQualifiedName~SightMesh"`.

**Check by eye:** both maps at `middle`, `close` and `closest`, and one picture with `turn=90`. Compare with panel A. Also open a sample recording (`recording=`, see **Running the Map** in `AGENTS.md`) and look at a pile with its count, a faded last-seen coin and the gold ring. Every coin shows its symbol. Open the map proof (`map=western_europe`) and a battle too: their coins are where they were. Then start a match with a window and click a unit's coin at `close` and `middle`: it is still selected.

**Measure:** all four views. Remedies: no shadow from stems and feet, then one mesh for stem and foot.

**Documents:** `doc/ux/map-surface.md` (Units, Coins face the camera, Not Built Yet), `doc/architecture-v1.md` (Tokens and stacks, which says "hover 1.7 units"), and `doc/ux-specification.md` (Tokens and stacks) where a sentence is now wrong.

---

## Phase 5: The Hex Marks in a Shared Shader File

**Why.** Lines must know where hex marks lie. Two copies of that code would drift apart.

**Work:**

- New `AgentWars.Godot/Terrain/hex_marks.gdshaderinc`. Move into it, unchanged, the uniforms that its code reads, the functions `on_map`, `meters`, `height_at`, `cell_number_at`, `number_at_texel`, `border_at_texel` and `border_distance_px`, and the part of `fragment()` from `texels_across` to the home dashes.
- That part becomes one function that returns a struct: the cell number, and the strength of the grid line, the territory border, the home dash and the selection ring. `VERTEX.z`, `PROJECTION_MATRIX[1][1]` and `VIEWPORT_SIZE.y` become arguments, because a function outside `fragment()` can't read them. `selection` and the border's alpha come from `cell_flags` and `cell_colors`, so their reads move along.
- A second function, `hex_mark_cover`, turns the struct into one number: 1 minus the product of (1 − strength × opacity) over the four marks. The opacities are the ones in `terrain.gdshader` today (0.85 for the grid, or 0.7 on unexplored ground, 0.85 for the border, 1 for the dash and 0.95 for the ring). Put them in the shared file as constants and use them in both places.
- `terrain.gdshader` includes the file.

**Tests:** new `Shaders/ShaderSourceTests` in `AgentWars.Guardrails.Tests`: `terrain.gdshader` includes the shared file and declares none of its functions itself. Phase 8 adds the line shader. Run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~ShaderSource"`.

**Check by eye:** nothing may change. Take both maps at all four views before and after, with the same seed, and compare them with Pillow. Ripples move, so leave out water, or set their strength to 0 in both builds while you compare. At most 0.1% of the other pixels differ by more than 2 levels.

**Measure:** wide and middle, because the compiler may treat a function differently. Remedy: return the struct's values as `out` arguments.

**Documents:** `doc/architecture-v1.md` (the list of what `Terrain/` holds), `doc/ux/map-surface.md` (Code Entry Points).

---

## Phase 6: Line Styles and the Coastline

**Why.** The styles come first, with their tests, so that each later phase only draws them.

**Work in `AgentWars.Presentation/Map`:**

- `ColorBlend.cs`: blending with an opacity in linear light, and the CIE76 distance. The WCAG ratio exists: `RgbColor.Contrast`. Don't write it again.
- `GroundLineKind.cs`: the kinds of the style table, with disputed state borders too. They look like state borders. Their data is empty today.
- `GroundLineStyle.cs` and `GroundLineStyles.cs`: the style table, one immutable record for each kind. It has more than six members, so use `required` properties with `init` (rule 10). A disputed state border uses the state border's style, so the two rules of **Line Styles** are tested over the five kinds of the table, and a test says that the disputed state border equals the state border.
- `GroundColors` is taken in `Board`, so `GroundColorSet.cs` holds the eleven ground colors that the contrast rules use, marked as land or sea.

**Work in `AgentWars.Godot`:**

- `terrain.gdshader`: the coastline, drawn into `color` after ground and water are mixed and **before** the hex edge, so it lies under every hex mark. The distance to the coast in pixels is `abs(r - 0.5) / length(vec2(dFdx(r), dFdy(r)))`, where `r` is the filtered water share in the cover texture. The length can be 0, so use `max(length(…), 1e-4)`. Draw the outline, then the core, each with an edge about one pixel soft. Fade both out where `r` is under 0.15 or over 0.85, or small waters far away turn into blots. Uniforms hold the colors and widths, set from the style.
- `TerrainView.ShowCoastline(bool)`. `MapScene.Build` turns it on unless the map is a battle.

The coastline follows the sea as it is drawn, so it can't disagree with it. Electron draws its own coast data.

**Tests:** new `Map/ColorBlendTests` (white at 0.15 over `1B1E23` gives `6F7071`, as Godot drew it, within 2 levels, and two known color distances) and `Map/GroundLineStylesTests` (both rules of **Line Styles**, with the kind and the ground in the failure text, and the exact table).

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ColorBlend|FullyQualifiedName~GroundLineStyles"`.

**Check by eye:** Scandinavia, Cairo and Rotterdam at `close` and `closest`, the global map at `wide`, and one picture without `observe=on` for unexplored ground. The coast is unbroken, reads on every ground, and lies under the hex borders and the territory borders.

**Measure:** all four views. The prototype added about 0.1 ms. Remedy: skip the block where `r` is 0 or 1.

**Documents:** `doc/ux/map-surface.md` (Selection, Scale, Names and Lines, and Known Deviations with Electron's values and the reason for each change).

---

## Phase 7: Reading Borders, Roads and Railways

**Why.** The packs hold tens of thousands of lines. They must be read off the main thread and cut into pieces that the camera can skip.

**The data is already committed.** Nothing new is extracted, and `data/generated` doesn't change.

| Pack | Holds | Use |
|---|---|---|
| `basemap/vectors/admin_borders.json.zip` | Groups `country`, `country_disputed`, `state` and `state_disputed` (empty), each with levels of detail | Global map: the `country` level for zoom 4 to 7, and the `state` level for 0 to 9. Regions: the `country` level from 7, and the `state` level from 9 |
| `terrain_res4_road_rail_vectors.json.zip` | Rows with `kind` and `points` | Global map |
| `regions/<id>/terrain_res_t_road_rail_vectors.json.zip` | The same | Each region |

The basemap packs store whole numbers. `quantum_deg` is the size of one step in degrees, and each part is `[lat, lng, Δlat, Δlng, …]`.

**Work in a new folder `AgentWars.Presentation/Lines`:**

- `VectorPackReader.cs`: port `decodePart` and `parseAdminBorderPack` of `src/shared/vectorPackDecode.ts`, with the schema check. Read zips with the core's `PackReader`, as `ElevationPack` does. `PackPaths` is internal to the core, so the path rule of the table above goes into `GroundLineData`.
- `RoadRailReader.cs`: port `parseTerrainTacticalRoadRailVectorsJson` of `src/main/terrainRoadRailVectorsLoad.ts`.
- `GroundLineData.cs`: `Load(packFolder, mapId)` returns the lines by kind. A missing pack gives no lines of that kind and one log line, because an older export may lack it. Check `File.Exists` first, because `PackReader` throws `InvalidDataException` for a missing file too. A damaged pack throws `InvalidDataException` with the pack's name.
- `LineTile.cs` and `LineTiles.cs`: cut every line into tiles. A tile is one terrain column wide (`TerrainColumns`) and about as deep. On a map that wraps, a line that crosses the edge is cut there, as `RouteLine.Build` does. On a region, drop what lies outside the frame.
- `LineMesh.cs`: for one tile and one kind, the arrays of a ribbon. Each point gives two vertices with its place, the distance along the line, the side (-1 or 1) and the line's direction on the ground, averaged at corners. Points are at most 0.3 units apart, so the ribbon follows the relief. The distance along the line goes on across a tile's edge, so dashes don't jump.
- `LineTiles.Near(footprint)`: the tiles that the camera sees, plus one ring around them. On a map that wraps, the first and the last column are neighbors.

**Also:** `tools/export_client.py` copies the packs of this phase and `basemap/vectors/map_labels.json.zip` (for Phase 12) with the maps. Change `tools/tests/test_export_client.py` with it.

**Tests:** port the cases about parts and border packs from `vectorPackDecode.test.ts`, and all of `terrainRoadRailVectorsLoad.test.ts`. New in `AgentWars.Presentation.Tests/Lines`:

- Both maps load, and the numbers of lines match: 15,746 roads and 2,845 railways on the global map, 1,734 and 2,692 in Western Europe.
- No segment of a tile is longer than 0.3 units or crosses the tile's edge.
- A line over the 180th meridian ends at one edge and goes on at the other.
- The length of all tiles together equals the length of the lines within 0.1%.
- `Near` at the 180th meridian gives tiles of both edges.
- All 24 maps load, taken from `MapCatalog.Ids`: every region has a road and railway pack. `data/generated/regions` also holds a folder `qa`, which is not a map.
- A missing pack and a damaged pack behave as described.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~.Lines."` and `python -m unittest tools.tests.test_export_client`.

**Documents:** `doc/terrain-pipeline.md` (which packs the client reads, and which level of detail), and `AGENTS.md` (what the export copies, if its sentence is now wrong).

---

## Phase 8: National Borders on the Map

**Why.** This is the first line drawn as a ribbon, so it proves the shader and the order before the dense lines come.

**The shader.** New `AgentWars.Godot/Terrain/ground_line.gdshader`: unshaded, two-sided, no depth write, no shadow, and it includes `hex_marks.gdshaderinc`.

*Vertex stage:*

1. Set the height from the heights texture, as the terrain does. A change of relief then needs no new mesh.
2. Project the point, a small step along the line, and a small step across it on the ground. Find the line's direction on the screen, and how many pixels one ground unit across the line covers.
3. Move the vertex **on the screen**, across the line, by half the full width plus 0.75 pixels. Moving it on the ground instead makes lines swell on steep slopes.
4. Set `map_uv` to the ground point that lies under the moved vertex, using the pixels per unit of step 2 and the same direction. The hex marks are looked up there.
5. Take the depth of a point 0.4 units nearer to the camera, so the line doesn't sink into the ground.

*Fragment stage:* draw the outline and the core from the distance across the line in pixels, with the dash from the distance along it divided by `pixel_world`. Multiply alpha by `1.0 - hex_mark_cover(…)`.

**Work:**

- `GroundLineMaterials.cs`: one material for each kind, from its style and its `MapDrawOrder` priority.
- **Shared values.** The line materials use the terrain's textures. `CellLookLayer` updates `cell_colors` and `cell_flags` in place, so sharing the texture objects is enough. `height_scale` and `pixel_world` are plain numbers that change, so each change must reach the line materials too. Give `TerrainView` one method that sets such a value on the terrain and on every material registered with it.
- `GroundLineLayer.cs`, an `IGroundLayer`: makes a `MeshInstance3D` for each tile and kind, as a child of `terrain.ColumnAt(index)`. The mesh is flat, so set its `CustomAabb` from the ground's height range plus 1, and again in `Refresh`.
- **What `MapDetails` needs.** `MatchMap` knows neither the pack folder nor the map. Add one property to `SceneContent`, `MapDetailSource? Details { get; init; }`, a record of the pack folder and the `GameMap`. `MapLoader.Load` sets it in both places where it makes a `SceneContent`, and `BattleLoader` leaves it null. The callers in `Play` and `Replay` don't change.
- **Textures and numbers.** The included shader file needs `heights`, `cover`, `cell_numbers`, `cell_colors`, `cell_flags`, `cell_geometry`, `world_size`, `wraps`, `height_scale`, `pixel_world` and `border_px`. A line material starts as a copy of the terrain material's values (`Material.GetShaderParameter`), taken after `CellLookLayer` has set its textures. `border_px` is never set from C#, so its default comes from the shared file.
- `MapDetails.cs`: the one thing that `MatchMap` knows. It owns the line layer, and later the names. `Build` starts reading on a worker, so a match never waits for it. `Update(MapDetailLevel level, CameraPose pose, double aspect)` shows and hides, and the aspect gives the footprint for `LineTiles.Near`. `SetCityNamesShown(bool)` hides only the city names (it does nothing until they are drawn), for the T key of the other branch. `SetShown(bool)` switches all lines and names, the coastline included. It is in the group `map-details-loading` until everything for the current view is there. A failed or cancelled load logs the error, leaves the group and shows no lines, so a picture or a measurement never waits for ever. When the match is left, also while it still loads, it cancels the worker and frees its meshes.
- `MatchMap`: one field, and one call each in `Build`, `_Process` and `_ExitTree`. Replays use `MatchMap` too, so they get the lines.

**Tests:** add `ground_line.gdshader` to `ShaderSourceTests`: it includes the shared file, and it multiplies `ALPHA` by 1 minus `hex_mark_cover`. The choice of kinds by level is `MapDetailLevel`'s, tested in Phase 1. Run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~ShaderSource"`.

**Check by eye:** the global map at `wide` (no borders) and `middle` (borders), Western Europe at `wide`, `middle` and `close`, the Alps at `closest` and with `turn=90`, and one picture with `relief=high`. Crop a place where a national border crosses a territory border and enlarge it four times: the territory border is unbroken. Start one match that you watch for three turns, and check that lines stay under a territory border that has just moved.

**Measure:** all four views, on both maps. Nothing new is drawn at the global wide view, so a change there is a fault. Remedies: the coarser level of detail for a region, then points 0.5 units apart.

**Documents:** `doc/ux/map-surface.md` (Selection, Scale, Names and Lines), `doc/architecture-v1.md` (the list of what `Terrain/` holds).

---

## Phase 9: City Names

**Why.** The core already reads the tactical naming pack, and drops the cities after it has used them for birth countries.

**Work:**

- `AgentWars.Core/Maps/CityNames.cs`: port `reduceTacticalCityOverlayLabelsByH3` of `src/main/terrainTacticalCityOverlayReduce.ts`. Keep cities whose rank is from 0 to `MapScaleranks.CityLabel`. The best rank wins. Ties are joined with " / ", the larger population first, then by name. The result maps a tactical cell to its text.
- `GameMap.CityNames` and one line in `GameMapLoader`, as **Shared Files** describes.
- `AgentWars.Presentation/Board/InfraMarks.Close`: a yellow disk on **every** cell with a name and with neither an airport nor a seaport, as in `drawTacticalCityOverlays`. It reads the names from `board.Map.CityNames`, so its signature and its callers don't change.
  - The name alone decides. 1,141 of the global map's named cells aren't urban, and 236 lie in hexes with no city, airport or seaport at all, which today's loop skips. Those get their disk too.
  - Rubble stays as it is today: lost urban cells, counted in cell order. A cell with rubble gets no yellow disk.
  - Cities in unexplored hexes stay hidden.

This doesn't need the other branch's place name loader, and it reads no pack twice.

**Tests:** port the city cases of `src/main/terrainTacticalMapOverlay.test.ts` to `AgentWars.Core.Tests/Maps/CityNamesTests`. Check the real packs: 2,407 named cells on the global map and 277 in Western Europe. Change `Board/InfraMarksTests`, where every city cell had a disk, and add: a named cell that isn't urban, a named cell in a hex without infrastructure, a lost named city, and an unexplored one. Run `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~CityNames|FullyQualifiedName~BirthCountries"` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~InfraMarks"`.

**Check by eye:** Paris at `closest`: fewer disks than before.

**Measure:** closest, on both maps, and the worst frame when the detail view first switches on. The global map may have more disks than before. Remedy: one `MultiMeshInstance3D` for each terrain column, kind and rim instead of one node for each disk.

**Documents:** `doc/ux/map-surface.md` (Close view, and remove the line about city names under What the Data Does Not Hold), `doc/terrain-pipeline.md` (Hex Naming Data).

---

## Phase 10: State Borders, Roads and Railways

**Why.** They show only at the closest zoom, where the camera sees a few tiles. Building all of them at the start would cost time and memory for nothing.

**Work:**

- `LineTileQueue.cs` in `Presentation/Lines`: a plain class that decides which detail tiles to build next and which to drop. It asks for tiles of `LineTiles.Near` when the camera is at distance 36 or nearer, nearest first. That covers the whole range in which the detail view can be on (34.3). It keeps built tiles until there are 60, and then drops the farthest ones that aren't visible.
- `GroundLineLayer` follows it. A worker makes the arrays, and the main thread makes at most two meshes for each frame. Starting at 36 and showing at 22.2 gives the worker a head start.
- A detail kind is hidden unless `MapDetailLevel` shows it, also when its tiles are built.
- While a visible tile is missing in the detail view, `MapDetails` is in `map-details-loading`.

**Tests:** new `Lines/LineTileQueueTests`: the order, the limit of 60, that it never drops a visible tile, that it asks for nothing beyond distance 36, and that it does ask at every distance where `DetailView` can be on. Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~LineTileQueue"`.

**Check by eye:** all eight places at `closest`, and `match=eastern_europe look=820327fffffffff` at `close` and `closest`, a stretched hex near the pole, where only the picture must finish. This is the main check of the styles. For each, say which of the five kinds are there and whether you can tell them apart at a glance, and compare with `4-styles-alps-closest.png`. Then zoom with the wheel from `close` to the end and back by hand: lines appear at the last step and go away two steps out, without a visible hitch.

**The order picture.** At the Rhine (`look=831fa5fffffffff`) or Rotterdam, at `closest`, find places where a road, a railway and a national border cross hex borders. Crop and enlarge them four times. Every hex border runs unbroken over all three. Phase 12 repeats this picture with a name over them.

**Measure:** this view has its own check. Measure the close and closest views on both maps, and look at the worst frame, because the camera pans while it is measured. The closest view follows the same 16.7 ms rule. Remedies: one mesh for each frame, then points 0.5 units apart, then fewer segments in roads by dropping points that lie within 0.02 units of a straight line.

**Documents:** `doc/ux/map-surface.md` (Selection, Scale, Names and Lines, and Not Built Yet).

---

## Phase 11: The Rules for Names

**Why.** Electron's placement is careful work with many tests. Port it as it is, with no Godot in it.

**Work in a new folder `AgentWars.Presentation/Names`.** Each file ports the named reference file with its tests. The numbers are the reference's test cases:

| New file | Reference (`src/shared/`) | Tests |
|---|---|---|
| `PlaceNamePack.cs` | `mapLabelPack.ts` | 2 |
| `PlaceNameRules.cs`, `PlaceNameStyle.cs` | `mapLabelRules.ts` | 7 |
| `PlaceNamePlacement.cs` | `mapLabelPlacement.ts` | 16 |
| `PlaceNameNudge.cs` | `mapLabelNudge.ts` | 9 |
| `WaterNamePlacement.cs` | `mapWaterLabelPlacement.ts` | 5 |
| `CityNameMatch.cs` | `mapLabelCityNames.ts` | 6 |
| `PlaceNameColors.cs` | `mapThemes.ts`, the Standard theme's names only | The contrast rule |

The pack is `basemap/vectors/map_labels.json.zip`. It holds 7 continents, 258 countries, 4,557 states, 7 oceans, 83 large seas and 493 small waters.

Keep these details:

- At most 150 land and 40 water names. Boxes keep 4 pixels apart and 24 from the edge of the view. A name moves by at most 60 pixels (water 36), in steps of 12, and keeps its last anchor and shift while they still work.
- **Two scales.** Which names may show uses `MapZoom`: `min_zoom`, and the size of areas in pixels, such as the 40 pixel limits. That keeps the choice independent of the window. Boxes on the screen use real pixels.
- Sort orders end in the same last tie-break as the reference. Compare strings with `StringComparer.Ordinal`, also where the reference uses `localeCompare`, and note that in a comment. `normalizedPlaceName` becomes `NormalizationForm.FormKD` without marks, in invariant lower case.
- The text's size comes from a function that the caller gives, as in the reference.
- A feature can have up to 6,506 anchors. Group them by tile once at load, and look only at those in view.
- The styles and colors are those of **Name Styles**. Where a ported test names one of Electron's changed values, use the new value and say so in the test's comment.
- `NameFrame.cs` puts it together. From the level, the view, a projection function, the city names in view and a list of reserved boxes, it returns the names to draw, with style, place and shift. The order is:
  1. City names.
  2. The ported functions in the reference's order: `placeMapLabels`, `nudgeBroadLabels`, then the water names. Electron's own rules know nothing of city names or reserved boxes, so don't change the ported code for them.
  3. A last step of our own. A place name that comes within 2 pixels of a city name or a reserved box tries its last shift, then the shifts of `labelNudgeOffsetsWithin(60)` (water 36) in order, and takes the first that is clear of those boxes and of every name already settled, inside the view. If none is, it isn't drawn.

  With no city names and no reserved boxes the result equals the port's.
- **The projection function** returns nothing for a point that must not be used: behind the camera, or outside a region's frame. On the global map it uses the terrain column's present offset, so a name shows on the copy of the land that is in view. Keep latitudes within 85.05 degrees.
- City names (`src/renderer/rendering/tacticalCityOverlays.ts`) sit above the middle of their cell, lifted as that file does it, and move down in steps of 17 pixels when they meet, at most eight times. They go first. A state with the name of a city in view isn't drawn.

**Tests:** the ported ones, and new:

- The contrast rule for every kind on every ground.
- At each view of both maps, the kinds in the result are those of the zoom table, at window heights 720, 1080 and 1440.
- Two runs of the same view give the same names. After a pan of 10 pixels, at least 90% of the names keep their anchor.
- No name meets a reserved box or a city name, and without them the result equals the port's. The tests give the text size function a fixed width for each letter, because the real one needs Godot's fonts.
- On the global map centered at 180 degrees, names show on both sides of the meridian.

Run `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~.Names."`.

**Documents:** none yet, because nothing shows.

---

## Phase 12: Names on the Map

**Why.** This draws what Phases 9 and 11 decided.

**The font.** Copy these six files from `static/fonts` at the tag to `AgentWars.Godot/Assets/Fonts`: `noto-sans-latin-400-normal.woff2`, `noto-sans-latin-400-italic.woff2`, `noto-sans-latin-600-normal.woff2`, and the same three with `latin-ext`. Commit their `.import` files with mipmaps off, hinting none and **the system fallback on**. The `latin-ext` file is the fallback of the `latin` one.

The two files together lack some Vietnamese letters. Of the 11,198 different names in all packs, seven need them, such as "Nghệ An" and "Việt Trì". Electron's font list ends in the system's fonts and so does this. With the system fallback on in both files, a test shaped every name without a missing letter. In the same change:

- `AgentWars.Godot/Assets/Fonts/OFL.txt`: the license text, from the section "Noto Sans and Noto Serif" of `THIRD-PARTY-NOTICES.md` at the reference's tag.
- `THIRD-PARTY-NOTICES.md`: a section `## Noto Sans` with the package and version (`@fontsource/noto-sans` 5.3.0), the six files, the copyright line of the reference's section, and the license text.
- `AgentWars.Guardrails.Tests/Notices/NoticesTests.cs`: change the remark "Ten headings" to eleven, and the sentence that says there are no vendored files yet, and add the row `("Noto Sans", ["Copyright 2022 The Noto Project Authors", "SIL Open Font License, Version 1.1"])`.
- `doc/licensing-and-data-v1.md`: the font's row says that Noto Sans ships, and that Noto Serif doesn't.

**Work in `AgentWars.Godot/Terrain`:**

- `NameFonts.cs`: the three faces with their fallbacks, as a `FontVariation` for each letter spacing. Godot's spacing is a whole number of pixels at the font's size, so round it at **twice** the style's size.
- `PlaceNameLayer.cs`: a pool of `Label3D` nodes. Each has:
  - `FontSize` twice the style's size, and `PixelSize` `2 × tan(fov / 2) / viewport height / 2`, with `FixedSize`.
  - A **linear filter without mipmaps**, a billboard, and `NoDepthTest`.
  - `OutlineSize` for the halo on both sides, at double size, and the priorities `Names` and `NameHalos`.
  - The shift in pixels in `Offset`, also doubled.
- A label is a child of its terrain column, at the ground's height, so it moves with the map between updates.
- Work out the names again when the camera's pose, the window, the level or the explored hexes change: at most once in six frames while the camera moves, and once when it stops. Reuse labels by their feature, so that text isn't shaped again.
- `MapDetails` owns the layer, reads the pack on its worker, and has a list of reserved boxes, which is empty for now. It stays in `map-details-loading` until the first names are placed. `MatchMap` gives it the board's explored hexes in `Show`.

**Tests:** put the sizes, the doubled spacing and the pixel size in a small class `Names/NameTextSize.cs` in `Presentation`, with `Names/NameTextSizeTests`. Run `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Notices"` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~NameTextSize"`.

**Check by eye:**

- Both maps at all four views, and the eight places at `closest`, at 1280 by 720 and at 1920 by 1080. The kinds of names match the zoom table at both sizes.
- **Contrast on the screen.** For at least one name of each kind, on plains, forest, desert and sea, cut out its box and compare the darkest 2.5% of the pixels with the lightest 5%, by the WCAG ratio. Every name reaches 4.5, and names of 13 pixels or more reach 7. If one doesn't, look at the filter and the doubled size first, and at the color last.
- **The order picture** of Phase 10 again, now with a name over a road, a railway, a national border and a hex border.
- A coin covers a name, and so do an order line and a playback mark. A name covers a city disk and an airport mark.
- Vietnam at `closest`, where a Vietnamese state name is in view: no empty boxes in names.
- Names don't jump while the camera pans slowly.

**Measure:** all four views on both maps. Names are the only thing this phase adds to the global wide view, about 10 of them. Remedies: twelve frames between updates, then placement on a worker, then at most 100 land names instead of 150 in the detail view.

**Documents:** `doc/ux/map-surface.md` (Selection, Scale, Names and Lines, Known Deviations, Not Built Yet).

---

## Phase 13: The Whole Look, Measured

**Work:**

- Take the global map and Western Europe at all four views, and one turn of a sample recording at `middle`, `close` and `closest`. Compare them with the `electron-*.png` pictures. Fix what is wrong, or list it under Known Deviations with its reason.
- Compare the minimap with a picture from before this work, on both maps. It shows none of the new lines, names or ripples, as the user decided.
- Let a match of six sides on the global map play ten turns, and watch three of them. Nothing flickers when a turn changes.
- Measure both maps three times with the rules above, and compare with the files of Phase 1.
- Compare the startup time and the memory in the same files. Report growth of over 1 second or 300 MB.

**Documents:**

- `doc/architecture-v1.md`, Measured Frame Times: a dated table of the new numbers, with the closest view. Keep the old ones.
- `doc/ux/map-surface.md`: read it whole. Nothing of this milestone is left under Not Built Yet. Known Deviations has the line and name colors, the names over hex borders, the coast from the sea's own data, the detail view's lower limit and its cap near the poles, the order of marks and names, and units that stay visible in the detail view, where Electron hides them.
- `doc/devleopment-plan-godot-v2.md`: the status of G7.4.
- `AGENTS.md`, The Project: one sentence about the new look.
- Search `doc/` for `close view`, `coastline` and `place names`, and correct what is now wrong.

**Tests:** the classes that a fix touches, and `dotnet test AgentWars.Guardrails.Tests`.

## Done When

- Every line and name shows at its zoom, in its order and in its style, and tests hold those rules.
- The palette's colors look as they did.
- The frame times meet the target, or the report says by how much they don't and what was tried.
- The documents describe the map as it now is.
