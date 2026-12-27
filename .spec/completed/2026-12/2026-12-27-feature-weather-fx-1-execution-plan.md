# Execution Plan: Weather on the Map, With Line, Model and Sign Fixes

This plan builds everything that [2026-12-27-strategic-map-weather-effects-visual-spec.md](2026-12-27-strategic-map-weather-effects-visual-spec.md) ("the spec") describes, with its media folder `2026-12-27-strategic-map-weather-effects-media/`. It also does four things the owner added to this build:

- fixes the long straight border lines across the North America map;
- keeps terrain models off water;
- gives the default palette's dunes a sand color that suits the desert;
- gives hire-only build signs a paler face again.

The owner dropped the earlier height changes (lower urban blocks, a tree cap). **Heights stay as they are.** Don't change `HintKinds.StepOf`, `BattleBlockStep` or `SizeOf`.

Read the decisions log first: [2026-12-27-feature-weather-fx-1-decisions.md](2026-12-27-feature-weather-fx-1-decisions.md). Its **User** rows bind you, and a later User row overrides an earlier one. The **Agent** rows are the planner's calls, and the phases follow them. When you make a call of your own, add a row as your run's prompt says.

**Leave the spec and its media folder where they are.** Don't stage, move or edit them. The run that opens the pull request archives them with this plan and the decisions log.

Each phase ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | No border line crosses a regional map from the far side of the world | None |
| 2 | No terrain model stands over water | None |
| 3 | Default-palette dunes in a sand color that suits the desert | None |
| 4 | Hire-only build signs with a pale side-color face and near-black ink | None |
| 5 | The weather rules in Presentation: which weather each hex shows, the zoom measure, the look's numbers | None |
| 6 | The weather grid and the per-cell weather row, in Presentation | 5 |
| 7 | The three new effect switches and the `weather=` proof option, in Presentation | 5 |
| 8 | Room in crowded files, and the new draw order (no visible change) | None |
| 9 | The weather plumbing in the client and the ground treatment on the terrain | 5, 6, 7, 8 |
| 10 | Wet and snow on pieces, build panels and terrain hints | 9 |
| 11 | Cloud decks | 9 |
| 12 | Falling rain and snow | 11 |
| 13 | Heat shimmer | 9 |
| 14 | Documentation pictures and a last pass over the documents | 1 to 13 |

Phases 1 to 4 are small fixes that stand alone, so they go first. Phases 5 to 7 put every weather rule and number in Presentation, with tests, before any client code uses them. Phase 8 makes room in files at the 600-line limit and renumbers the draw order. Phases 9 to 13 each add one visible weather effect.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These matter most here:
   - **01, 04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does. Every shader file and shader include opens with the three-line header (what it draws, why it exists, what to expect), as `terrain.gdshader` and `haze.gdshaderinc` do.
   - **06:** one copy of shared code. One rule says which weather a hex shows, shared by the icon, the battle header and the effects. One registry sets the weather uniforms, and one shader include holds the weather lookups. One footprint check keeps every kind of model off water.
   - **09:** a file should stay at or under 600 lines and must never pass 1000. Count before you edit. These are near the limit:
     - `CameraRig.cs` 600, `MatchMap.cs` 596, `TerrainView.cs` 595, `MapLaunchOptions.cs` 582;
     - `ReplayPlayer.cs` 566, `InfraLayer.cs` 564, `BattleMap.cs` 551, `MapView.cs` 550, `PlaceNameLayer.cs` 547.

     Phase 8 makes room in `TerrainView.cs`.
   - **10:** at most 6 parameters. A positional record's parameters count.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`, **16** for Markdown, **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The Godot project holds no rules. Every number and decision that can live in `AgentWars.Presentation` lives there, with tests. Shader-only shaping numbers, such as noise frequencies, are named `const`s in the shader include, each with a comment.
3. `doc/ux-specification.md`, The Interface Matches the Reference. The reference has no weather effects, so each effect is a Known Deviation in `doc/ux/map-surface.md`.
4. The whole spec, and every picture in its media folder, before Phase 9. The text wins over a picture. In `reference/three-js-weather-study.js`, read the `patch`, `clouds`, `rain`, `snow`, `post` and `update` blocks. Port their numbers and shapes, not their structure.
5. The element documents that each phase names. Each phase updates the documents it makes wrong, in the same change.

### The Picture Check

The owner chose this (decisions log): **each phase that adds or changes a shader** takes one short `screenshot=` picture of the map proof and reads its output for shader errors. It is a compile check, because Godot compiles a shader only when it draws it, and neither `dotnet build` nor `--import` catches a shader error. It isn't a smoke test: take only the pictures the phase names, and play no match. Phases 1 to 3 also take the pictures they name, to see their fixes.

Run it in PowerShell from the repository root, after `dotnet build`. `$S` is a new folder in your scratchpad or under the system temp folder, never in the repository:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
$S = "<new scratch folder>"
$env:APPDATA = "$S/appdata"; $env:LOCALAPPDATA = "$S/localappdata"
New-Item -ItemType Directory -Force "$S/appdata", "$S/localappdata" | Out-Null
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- map=western_europe view=closest look=831f9dfffffffff weather=mixed screenshot=$S/mixed.png *> $S/mixed.log
Select-String -Path $S/mixed.log -Pattern 'SHADER ERROR','ERROR:','SCRIPT ERROR','USER ERROR'
```

- An empty result means the shaders compiled. Open the picture and compare it with the spec's image that the phase names.
- Never use the godot-run or godot-scene MCP servers, because they run on the owner's real profile.
- Never set a model key.
- A phase that says **compare with weather off** also takes the same picture without `weather=`, twice before its change and once after, all three with `effects-off=waves,glint,markmotion,lostcoins,routeflow` so that less of the picture moves with the clock. It then compares them pixel by pixel with a short Python script in the scratch folder, using Pillow, which is installed. The script prints how many pixels differ by more than 2 in any channel and the box around them.
  - The two pictures before the change give the noise of an unchanged program. The sea's ripples follow the clock and have no switch, so expect some noise on water.
  - The picture after the change passes when its count against the first picture is within that noise and its box lies where the noise lies. Mild hexes must otherwise stay identical. Report both counts and the boxes.

`weather=` is parsed from Phase 7 and drawn from Phase 9, so the phases before that leave it out.

### What the Planner Found

These are the facts the planner checked. Check each one again before you build on it.

**The lines across North America (Phase 1).**
- The owner's screenshot shows several long, straight, horizontal double lines on the `northern_america` map. They have the national border's look. They start inland, near the line between Canada and the United States, or farther west, and run east through the St. Lawrence area and far out over the Atlantic, past the last hexes.
- **Cause: a border that crosses the far side of the world is drawn straight across a regional map.**
  - `GroundLineData.Load` loads the borders of the whole world from `basemap/vectors/admin_borders.json.zip` for every map, a region included.
  - `LineTiles.Unwrapped` (`AgentWars.Presentation/Lines/LineTiles.cs`, about line 304) places each point with `SurfaceFrame.WorldAt`. On a cylindrical projection, `SurfaceFrame.Aligned` moves every longitude to within 180 degrees of the frame's middle longitude.
  - A regional map doesn't wrap, so a border that crosses the meridian opposite the middle gets two neighboring points about 360 degrees apart. For a middle near 100°W that meridian is near 80°E, where the borders of Kazakhstan, Russia and China lie at the latitudes of southern Canada.
  - `Unwrapped` fixes such a jump only when `_frame.Wraps`. `Add` then cuts the long segment at the tile edges (`Splits`) and keeps every piece whose middle lies inside the map (about line 233), so a straight horizontal piece of a border in Asia crosses the whole map.
  - The global map wraps and is not affected. A battle uses the azimuthal projection, which `Aligned` leaves alone.
- **The fix belongs in the code, not the data.** The pack is a correct world pack, and every map reads it. On a frame that doesn't wrap, a path must break where two neighboring points are more than half the world's circumference apart in world X. That is where the line leaves through the far side of the world.
- `LineTilesTests` (`AgentWars.Presentation.Tests/Lines/LineTilesTests.cs`) is where the regression test goes.
- **The country names are not a fault.** On that view the United States' name sits over Quebec and Canada's below it. Here is why:
  - `PlaceNamePlacement.ChooseAnchor` uses the first anchor of a name when it is in view. Otherwise it uses the in-view anchor nearest the middle of the view, which is the reference's rule.
  - The pack's anchors include one for the United States at 46.60°N, 69.05°W, in northern Maine, and one for Canada at 45.64°N, 71.48°W, in southern Quebec.
  - A name is centered on its anchor, so "UNITED STATES OF AMERICA" runs over the Quebec border and "CANADA" lies just south of it. That is the reference's behavior and is left alone.

**Models over water (Phase 2).**
- The owner's screenshot shows a desert with a long lake across several land hexes, and dune models whose ends lie on the lake. The small sun icons are weather marks, not models.
- `HintPlacement.Place` (`AgentWars.Presentation/Surface/HintPlacement.cs`, 154 lines) tests one texel, the one under a model's **center**. It skips the spot when `surface.WaterAt(column, row) >= WaterLimit` (128, a water share of one half).
- The terrain shader draws water from the same cover texture (`terrain.gdshader` line 45: `smoothstep(0.45, 0.55, surface.r)`), so the data marks the lake exactly as the player sees it. The data is precise enough. The fault is that a model reaches beyond its center:
  - A dune is 1.4 to 1.8 units long, with its ends 0.5 of its size from the center and its sides 0.19 (`HintMeshData.Dune`).
  - A rock reaches 0.55 of its size, and a tree's crown and a floe reach about half.
  - A model's center on the shore can therefore leave most of it on the water.
- `HintPlacement.ForCell` places a world-map urban block at a tactical cell's center (`UrbanSpots.Spot`) with the same single-texel test.
- `HintLayer` scales a model's ground footprint by `spot.Scale` for every kind but blocks and rubble, which use `HintKinds.BlockWidth × spot.Width × widthScale` (`HintLayer.cs` about line 344, and `widthScale` is `HintKinds.BattleBlockScale` in a battle).
- Battles place their hints with the same `HintPlacement.Place`, so one fix covers both.
- `HintPlacementTests` uses `MapFixture` with real surfaces. `TreesStayWhereTheyWere` pins the first tree spot and the count of five hexes. A coastal hex may lose a spot after the fix: update only the counts that change, and name them in your report.

**The dune color (Phase 3).**
- The default palette is `MapPalettes.Fewer`. Its desert ground is `D5BC8C` (hue about 40°, saturation about 46%, lightness about 69%), and its dune fill is `9C8460` (hue about 36°, saturation about 24%, lightness about 49%). The dune is a dull grey-brown, half as saturated as the sand around it.
- **The outline needs no change.** `hint_lined.gdshader` draws a dune's sides at 50% of its own color and each edge line at half the face beside it (`doc/ux/map-surface.md`, Known Deviations "3D models have dark sides" and "The models with sides carry lines"). A new fill keeps the 50% darker outline by itself.
- The other palettes' dunes are already warm sand a little deeper than their desert: Classic and Calm (Calm takes Classic's hints) `B88F4E` on `D9B77A` and `D8BF8E`, Standard, Topographic and Nautical `B89B5E` on `DDBF86` to `DFBA6F`, and Night `6B5A38` on `8D7447`. Only the default's dune reads grey.

**The hire-only sign (Phase 4).**
- `BuildPanel3D.Set` (`AgentWars.Godot/Terrain/BuildPanel3D.cs`) fills the face with the side color when `panel.Offered` and with `PieceColors.OffFill` (`#141414`) otherwise.
  - A selected face is `face.Lightened(BuildPanels.SelectedLighten)` (0.2), and the border is `PieceColors.Border`, or `Cream` when selected.
  - `_icon.Modulate` is `BuildPanels.IconColor(panel)`: cream for a hire panel and white otherwise. `_text.Modulate` is always cream.
- A hire-only panel has `IsHire` and `Offered` true. A press on it selects no hex.
- **The owner's answer:** a hire-only face is the side color mixed halfway toward white, the icon and the figure are the near-black ink `#141414`, and the border is unchanged.
- `BuildPanelsTests.AHireOnlyHexHasAHirePanel` asserts the cream icon. `doc/ux/build-popup.md` lines 11 and 21 and `doc/ux/map-surface.md` line 109 describe the look.

**Weather in the game.**
- `WeatherState` is Mild, Rain, Snow or Heat. `WeatherRules.StateAt(map, cell, turn, startMonth)` gives a strategic hex's weather, and Mild for a hex without a record.
- The weather rule is on when `MatchView.Settings.Bonuses.Weather != BonusLevel.Off`.
- **The icon** (`HexIconLines.Of`, lines 39 to 41) shows when the Weather tab is on, the rule is on and the viewer explored the hex. **The owner's choice:** the effects draw on every hex, explored or not, and ignore the Weather tab.
- **A battle's weather:** `BattleHeaderFacts.Of` (lines 56 to 61) reads `WeatherRules.StateAt(map, view.Hex, world.TurnNumber, bonuses.StartMonth)` from the newest world view when the rule is on. `BattleWiring.cs` line 272 has the map, the world view and the battle view.
- **Where a client view arrives:** `LiveView.cs` lines 75 to 76, 109 to 110 and 129 to 130 call `_map.Inspection.SetView(_gameMap, view, player)` for live views, playback frames and the result, and `ReplayScreen.cs` line 229 does the same for recordings. `MapInspection` (224 lines) is built in `MatchMap.cs` line 215. Computing the weather in `MapInspection.SetView` covers live play, P playback and recordings in one place.
- The new-game preview (`LobbyPreview`) calls none of these, so it shows no effects (owner-accepted).

**The map's drawing.**
- **Scale.** Every map and battle has hexes 10 world units across (`MapScale.CellSpanUnits`).
  - `R` = `PieceGeometry.Radius` = 2.0 everywhere, and a piece's underside is `PieceGeometry.Lift` = 1.6 R above the ground.
  - The camera's vertical field of view is `CameraPose.FieldOfViewDegrees` = 45, with `KeepAspect.Height`, so the visible ground is `2 × distance × tan(22.5°) × aspect` wide at the look point.
- **The terrain** is 256 chunk meshes in 16 column nodes (`TerrainView.BuildChunks`), drawn by `terrain.gdshader` with the uniforms of `hex_marks.gdshaderinc`.
  - Chunk UV is the map UV, and world x and z run from −size/2 to +size/2. Check this in `BuildChunk` and `SurfaceMesh.XAt`.
  - On a wrapping map the columns move by whole world widths (`PlaceColumns`). A shader that turns a world position into map UV takes `fract` of x on a wrapping map, as `cell_number_at` does.
  - The terrain material is opaque with `ROUGHNESS = 1` and `SPECULAR = 0`.
  - The fragment stage finds `marks.number`, the ground color, the water share `water` and the normal `up`, then mixes the sea, the coastline, the hex edge, the seat-colored marks (by emission) and the haze. The ground treatment goes after the ground and sea are mixed and before the coastline and the hex edge, so every mark lies over it.
- **Cell textures.** `CellLookLayer` uploads `cell_colors` (3 rows) and `cell_flags` (1 row: red 255 when unexplored, green when selected, blue on the map) to the terrain material only.
  - Each has one column per cell number, with column 0 off the map, and is updated in place with `ImageTexture.Update`.
  - `MapSurface.CellAt` gives `Cells[number − 1]` for a number above 0.
  - Mirror `CellLookTable.EncodeFlags` for a new per-cell row.
- **Materials that follow the terrain.** `TerrainView.RegisterLineMaterial` gives a material the terrain's later shared values through `SetShared` (`height_scale` on a relief change, `pixel_world`) and the haze. `GroundLineMaterials.cs` line 51 copies texture uniforms by name with `terrain.Material!.GetShaderParameter(name)`.
- **Draw order** (`MapDrawOrder`) orders the transparent pass. Pieces and panels are `AlphaDepthPrePass` materials, which write depth and draw in that pass in priority order. Order lines (5), sight lines (6), playback (7 and 8), names (−9), inspection labels with the weather icons (−7), infra marks (−11) and the selection ring under a stack (`SelectionRings`, −13, no depth test) all draw after anything numbered lower.
  - A cloud sheet that writes no depth and has a lower number is drawn first, and everything the spec says must not be hazed then draws over it at full color.
  - **The priority orders only the transparent pass.** Godot draws every opaque material before any transparent one, so an opaque overlay is hazed by the cloud whatever its number. Two overlays are opaque today: the fill of the airport, seaport and city disks (`InfraLayer.DiskMaterial`, `Transparency` off when it isn't the rim), whose rim and glyph are transparent, and the fortification ticks (`MarkLayer.Material`). Phase 11 moves the disk fill into the transparent pass, and the ticks stay with the ground (decisions log, Agent).
  - The exception is the terrain's own selection ring (`marks.ring`), which Phase 11 handles.
  - `MapDrawOrderTests` checks that `All` rises strictly.
- **Piece and panel materials** are `StandardMaterial3D`:
  - `UnitPieceKit.Paint` and `RingPaint`: albedo with alpha, `Roughness`, `Metallic`. Alpha 1 is `AlphaDepthPrePass` with `DepthDrawMode.OpaqueOnly`, and below 1 it is `Alpha` with `DepthDrawMode.Always`. The priority is `PieceBodies` or `PieceSymbols`.
  - `BuildPanelKit.Paint`: albedo, roughness 0.6, `AlphaDepthPrePass`, `PieceBodies`.

  The symbols, digits, panel text and glyphs, the hover ring and the selection ring keep their materials (owner-accepted list).
  - A piece's top-face cream ring runs from 0.81 R to 0.87 R (`RingCenter` 0.84 R, `RingWidth` 0.06 R).
  - A tab is a disc of `TabRadius` 0.45 R with its ring at 0.84 × `TabRadius`.
  - A panel board leans 28° from vertical (`PanelGeometry.LeanDegrees`), so its face's normal has an up component of about 0.47, under the snow threshold.
- **Kits:** `UnitLayer` (made with `new UnitLayer(_scene.Terrain)` in `MatchMap` and `BattleMap`), `TokenLayer` (the proof's samples) and `TokenDocShots` each make a `UnitPieceKit`. `BuildPanelLayer(terrain)` makes a `BuildPanelKit`. The kits are per layer, so per map.
  - **`WreckLayer` shares the units' kit** (`new WreckLayer(_scene.Terrain, _units.Kit)` in `MatchMap.cs` line 207 and `BattleMap.cs` line 328), and its lost coins are `UnitPiece`s painted with `kit.Paint`, with a color that whitens every frame (`Whiten(look.Body, mix)`). Wrecks must not take the weather (decisions log, User), and a registry of those paints would grow every frame.
  - **The gold selection paint is a ring paint.** `UnitPiece.PaintRings` paints the top-face ring and the tabs' rings with `RingPaint(ChromeColors.Selection, …)` while the piece is selected, and `SetLit` paints the lit layers' bands the same way. Rim snow at 0.77 to 0.91 R would cover that gold.
- **Hints** are multimeshes drawn by `hint.gdshader` and `hint_lined.gdshader`, opaque, with `ROUGHNESS = 1`, `SPECULAR = 0` and the color from `COLOR`. `HintLayer.Build` registers both materials for haze.
- **Piece shadows** are decals with `CullMask = MapLayers.Ground` (`UnitPiece.cs` line 335). New cloud and particle meshes use `Layers = MapLayers.Drawn` only.
- **Picking** is ray math in C# (`SurfacePicker`, `PiecePick`, `PanelPick`), not physics, so nothing new can take a click.
- **The frame hook.** `LookBands.Update(pose, aspect, frame, terrain)` runs each frame from `MatchMap.cs` line 265, `BattleMap.cs` line 352, `MapView.cs` line 242 and `LobbyPreview.cs` line 291. `CameraLimits(...).MaxDistance` is the map's largest camera distance, and `LookBands` writes a value only when it changed.
- **Switches.**
  - `LookEffect`, `EffectRows.All` (12 rows, though its comment says fourteen) and `EffectSet`.
  - `LookSwitches.IsOn(effect)`, and `MapScene.ApplySwitches` reaching each `ILookSwitchLayer`.
  - Reduce motion is `Chrome.MotionSetting.Reduced`.
  - `doc/ux/settings.md` line 19 and `doc/ux/map-surface.md` line 283 list the rows, and `AGENTS.md`'s Running the Map table lists the `effects-off` names.
- **Launch options.** `MapLaunchOptions` (582 lines). `ProofOnly` (line 420) lists the map proof's options, and such an option clashes with `match=` and the others already.
- **Background tasks:** `MinimapPanel.cs` lines 272 and 290 start a `Task.Run` and check it in later frames. Nothing posts back from the worker.
- **Deterministic scatter:** `HintPlacement.Unit(text, index, axis)` hashes a text to a number from 0 to 1. Never use `Random` or Godot's random functions.
- **Distance grids:** `ShoreDistanceGrid.Build` downsamples by 4 and runs a two-pass chamfer sweep, with two passes on a wrapping map. `ShoreDistanceGridTests`, `GroundFactory` and `MapFixture` show how tests build a small surface.

## Phase 1: No Border Line Across a Regional Map

**Goal.** On a map that doesn't wrap, a line that runs through the far side of the world is broken there, so no straight piece of it crosses the map. Line pieces elsewhere stay as they are.

1. The plane's X of a cylindrical projection is the longitude in radians (`SurfaceFrames.ForMap` lays the global frame from `-π` over `2π`), so the full circle in a frame's world units is `2π × UnitsPerPlane`, a regional frame's included. Check that against `Projection.Project` of two longitudes 90 degrees apart before you use it.
2. In `LineTiles` (`AgentWars.Presentation/Lines/LineTiles.cs`), make `Unwrapped` return a list of paths instead of one. On a frame that doesn't wrap **and whose projection is cylindrical** (`Projection.IsCylindrical`), start a new path wherever two neighboring points are more than half that circle apart in world X. A battle's azimuthal frame doesn't wrap either, and it has no such circle, so its paths are never broken. Name the limit and explain it in the comment: on a cylindrical frame each longitude is aligned to the middle, so that jump means the line crossed the meridian opposite the middle. The wrapping branch stays as it is.
3. `Add` runs its loop for each path. `distance` keeps counting across a break, so a dash pattern goes on. Call `Flush()` at each path's end.
4. Regression tests in `LineTilesTests`:
   - **A line through the far side doesn't cross the map.** On a regional frame built the way the existing tests build one, add a line at a latitude inside the map whose points run from 179° east of the frame's middle longitude to 181° east of it. Expect no tile. It fails before the fix.
   - **A line inside the map is unchanged:** the same pieces as before.
   - **A wrapping map still joins a line across 180°.** If an existing test covers it, name it in your report.
   - If `MapFixture` or the existing tests can load a real region with `GroundLineData.Load`, add one test: on `northern_america` no piece of a national border has a segment longer than a quarter of the map's width. If they can't, say so in your report and keep the synthetic test.
5. **Picture.** Take one picture of `map=northern_america view=wide screenshot=$S/na.png` before the fix and one after, with the picture check's profile setup. Before, the long lines show, and after they don't. Look at the borders near the Great Lakes, which must be unchanged.
6. **Docs.** `doc/ux/map-surface.md` describes the lines over the ground. Add a sentence: a line that leaves a regional map through the far side of the world is cut there. Record the country-name finding in your report, not in the docs, because nothing changed.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Lines"`.

## Phase 2: No Terrain Model Over Water

**Goal.** No part of any terrain model stands where the map draws water, on the world map or in a battle, for every kind. A spot whose footprint touches water is skipped. Models elsewhere stay where they were.

1. **The footprint of each kind:** a new `HintFootprint` (`AgentWars.Presentation/Surface/HintFootprint.cs`).
   - `Reaches(HintKind kind)` gives, for 8 directions 45 degrees apart in the mesh's own frame, the farthest horizontal reach of the kind's mesh in that direction (the largest dot product of a vertex with the direction), as a share of the mesh's size. Compute it once per kind from the mesh's data and cache it in a static `ImmutableDictionary` built at first use, rather than typing numbers.
   - `HintMeshData.Of` has only the kinds with sides (blocks, rubble, dunes, rocks and floes), and it throws for the others. For a dune it gives 0.5 along its length, 0.19 across and the diagonals between.
   - The evergreen tree, the grass tuft and the reed are built in the Godot project (`HintMeshes`: three frustums, and leaning blades). Move their radii, blade width and lean into a small Presentation class that both `HintMeshes` and `HintFootprint` read (rule 06), and give each of these kinds its widest reach in all 8 directions. The deciduous tree's corners are in `DeciduousTreeMesh`. `HintLayer` asks `Place` for `Tree` spots and may draw them as deciduous trees, so `Tree` takes the wider of the two trees.
   - For blocks and rubble the footprint scale is `HintKinds.BlockWidth × spot.Width` (times `widthScale` in a battle), as `HintLayer` draws them.
2. **One check:** `HintPlacement.IsDry(MapSurface surface, WorldPoint center, double yaw, double scale, HintKind kind)`, 5 parameters. It tests the center and the 8 footprint points, turned by `yaw` and scaled by `scale` in world units.
   - Find each point's texel from the center's texel, without turning it back into a latitude and longitude. `WorldAt` and `TexelAt` are both affine in the plane position for every projection (`SurfaceFrame.cs`, lines 151 to 169), so a world offset `(dx, dz)` is a texel offset of `(dx, dz) / (frame.UnitsPerPlane × frame.TexelSize)`, with the row growing with Z. Prove it in a test against `TexelAt` of `LatLngAtWorld` on a world frame and a battle frame. Wrap the column on a wrapping frame as `Place` does. This keeps the nine tests cheap on the global map.
   - A point off the map counts as wet.
   - A point counts as wet when `WaterAt >= WaterLimit`, the same threshold as today.
   - Check that the yaw turns the footprint the same way `HintLayer` turns the mesh (`Basis.Identity.Rotated(Vector3.Up, yaw)`). Godot's rotation about up is counterclockwise seen from above, with x toward z negative. A test that places a dune along the shore catches a wrong sign.
   - Add a margin of one texel's width in world units (`frame.TexelSize × frame.UnitsPerPlane`, or the nearest equivalent) to each reach, so a model doesn't touch the filtered coastline the shader draws. Name it.
3. **Use it.**
   - In `Place`, compute the yaw and the size of each spot before the test (move those lines up), and replace the center's water test with `IsDry`. The cell test stays on the center, so a model may still reach a little over a hex border as it does now.
   - In `ForCell`, test the block's footprint at the largest block width, `HintKinds.BlockWidth × StepOf(Block, High).WidthShare`, because the level isn't known there.
   - **Battle cities.** A battle draws each urban cell as `BattleCityCluster.Of`, six blocks 1.9 to 2.7 units from the cell's center, each `HintKinds.BlockWidth × HintKinds.BattleBlockScale × spot.Width` wide, about 1.2 units at full width (`BattleGround.UrbanSpots` and `RubbleSpots`). `ForCell` tests only the center, so a coastal battle city keeps blocks on the sea. Test each block of the cluster with `IsDry` at its own point, yaw and width, and leave out the wet ones. Keep the cluster's count and order for the dry ones, so a block's hash, height and turn don't change.
   - Every hint kind goes through these two methods. Confirm with `grep -rn "WaterAt" AgentWars.Presentation AgentWars.Godot` that no other placement reads water.
4. **Tests** in `HintPlacementTests`:
   - **The regression test.** For every land cell of one real map with inland water in its desert (try `libya_egypt_sudan`, with Lake Nasser, if `MapFixture` can build it, otherwise use the global map), and every kind that cell's terrain uses, every spot that `Place` returns has every footprint point dry. Report how many spots the fix removed on that map. It fails before the fix.
   - **A synthetic test.** On a small surface from the test helpers with a strip of water, a dune whose center is dry but whose end lies on the strip is skipped, and the same dune turned along the strip is kept.
   - **A battle city on a shore** keeps only the blocks of its cluster whose footprint is dry.
   - `HintFootprint` gives 0.5 along a dune and 0.19 across it, within 1e-9.
   - Update `TreesStayWhereTheyWere` only where a count changes, and keep its first-spot positions.
5. **Picture.** Find a hex like the owner's: a desert with inland water in `libya_egypt_sudan` near Lake Nasser (about 23°N, 32.8°E). Take `map=libya_egypt_sudan view=closest look=<that cell> screenshot=$S/lake.png` before and after. No model stands on the water after. Don't claim more than the picture shows.
6. **Docs.** `doc/ux/map-surface.md`, where it describes where hints go: no part of a model stands on water, and a model whose footprint would touch water is left out.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Placement|FullyQualifiedName~HintFootprint|FullyQualifiedName~UrbanSpots|FullyQualifiedName~BattleGround"`.

## Phase 3: Sand-Colored Dunes in the Default Palette

**Goal.** The default palette's dunes read as part of the desert, a deeper and warmer tone of the same sand, and stay visible against it.

1. In `MapPalettes.Fewer`, change the dune entry of `Hints` from `9C8460` to `C4A06A`. That is hue about 36°, saturation about 43% and lightness about 59%: within 4 degrees and 3 points of saturation of the desert ground `D5BC8C`, and 10 points darker, so a dune's lit top stays a little darker than the sand and its 50% sides and lines stay clearly darker.
2. **The other palettes keep their dunes** (decisions log, Agent). Each is already a warm sand a little deeper than its desert.
3. A test in the palette tests (find them with `grep -rln "MapPalettes" AgentWars.Presentation.Tests`): for every palette, the dune color's hue is within 8 degrees of its desert ground, its saturation is at least 0.55 of the ground's, and its lightness is 0.06 to 0.25 below the ground's. Compute hue, saturation and lightness in the test with a small helper. If the helper would help elsewhere, put it on `RgbColor`. If another palette fails the rule, stop and report it rather than changing that palette.
   - The bound of 0.55 is set from today's colors. Standard, Topographic and Nautical keep `B89B5E`, whose saturation is about 0.61 to 0.69 of their deserts', and the old default `9C8460` is about 0.51 of `D5BC8C`, so the test fails before the change and passes after it for every palette. Check these shares with the helper before you write the test.
4. **Picture.** `map=libya_egypt_sudan view=closest look=<a desert cell> screenshot=$S/dunes.png`, before and after. The dunes read as sand ridges with dark sides, not grey shapes, and stay visible on the ground. If they nearly vanish, take a darker tone of the same hue (lightness 0.13 to 0.15 below the ground), log it, and say so. This has happened before: an earlier build's dune of `C8A060` vanished on Classic's desert and was darkened to `B88F4E` (decisions log of the terrain lighting build in `.spec/completed/2026-12/`).
5. **Docs.** Search `doc/` for `9C8460` and for where the Default palette's hint colors are described (`doc/ux/map-surface.md`, `doc/ux/settings.md`). Update any color you find and add a Known Deviations line with the owner's request.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapPalette"`.

## Phase 4: Paler Hire-Only Signs

**Goal.** A hire-only panel's face is the side color mixed halfway toward white, its hammer icon and figure are `#141414`, and its border is unchanged.

1. In `BuildPanels`:
   - Add `public const float HireLighten = 0.5f;`, in the style of `SelectedLighten`.
   - `IconColor`: a hire panel takes `PieceColors.OffFill`, and every other panel stays white.
   - Add `TextColor(BuildPanel panel)`: a hire panel takes `PieceColors.OffFill`, and every other panel stays `PieceColors.Cream`.
   - Update the comments: the ink reads on any side's pale color.
2. In `BuildPanel3D.Set`:
   - The face is `panel.IsHire ? side.Lightened(BuildPanels.HireLighten) : panel.Offered ? side : OffFill`.
   - The selected look stays for build panels.
   - `_text.Modulate` takes `BuildPanels.TextColor(panel)`.
3. Tests in `BuildPanelsTests`: the hire icon and text are `OffFill`, a build panel has a white icon and cream text, and `HireLighten` is 0.5.
4. **Docs.** `doc/ux/build-popup.md` lines 11 and 21, and the panel line of `doc/ux/map-surface.md` (line 109): a hire-only panel has a pale face in the side's color and a near-black icon and figure. Add a Known Deviations entry with the owner's request.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~BuildPanels"`. No shader changes, so there is no picture.

## Phase 5: The Weather Rules in Presentation

**Goal.** Three tested types hold every weather rule and number. No client code uses them yet.

1. **`ShownWeather`** (`AgentWars.Presentation/Board/ShownWeather.cs`):
   - `ForHex(GameMap map, MatchView view, HexCell cell)`: Mild when the rule is off, otherwise `WeatherRules.StateAt(map, cell, view.TurnNumber, bonuses.StartMonth)`. It ignores exploration (owner's choice) and the Weather tab.
   - `ForCells(GameMap map, MatchView view, ImmutableArray<HexCell> cells)`: one state per cell, in order. A cell that isn't a strategic hex is Mild.
   - `ForBattle(GameMap map, MatchView world, BattleView battle)`: the battle's weather, Mild when the rule is off. It reads `WeatherRules.StateAt(map, battle.Hex, battle.StrategicTurn, bonuses.StartMonth)`, the turn on which the engine froze the battle's weather (`BattleStart.Freeze` sets `Battle.Weather` from `state.TurnNumber`), rather than the newest world view's turn, so the map shows the weather that the battle's rules use (decisions log, Agent). `world` gives only the settings.
   - Keep one copy of the rule:
     - `HexIconLines` keeps its explored and Weather-tab conditions and asks `ForHex` for the state, adding the icon only when the rule is on, as now.
     - `BattleHeaderFacts` asks `ForBattle` and keeps its word and icon only when the rule is on. The header then reads the battle's own turn too. If an existing header test builds a battle view whose `StrategicTurn` differs from its world view's turn and its expected weather changes, fix the fixture so the two turns agree and say so in your report.
   - Check that `HexTooltipContext.State` gives the same turn and settings, and keep the behavior.
   - Tests: rule off gives all Mild, rule on gives `StateAt` for an unexplored hex too, and `ForBattle` reads the battle's `StrategicTurn` when the world view is a later turn. The existing icon and header tests stay unchanged, apart from a fixture named above.
2. **`WeatherZoom`** (`AgentWars.Presentation/Map/WeatherZoom.cs`):
   - `HexesAcross(distance, aspect) = 2 × distance × tan(FieldOfViewDegrees / 2) × aspect / MapScale.CellSpanUnits`.
   - `Closeness(distance, maxDistance, aspect)` gives `k`. With `H` and `Hmax` from `HexesAcross`, it is 1 when `Hmax <= 7`, and otherwise `clamp(ln(Hmax / H) / ln(Hmax / 7), 0, 1)`.
   - `GroundStrength(k) = 0.75 + 0.25k`, `CloudStrength(k) = 0.15 + 0.85k` and `MotionStrength(k) = clamp((k − 0.86) / 0.14, 0, 1)`, with every number named.
   - Tests:
     - the spec's table;
     - with `Hmax` 20, motion starts near 8 hexes and is full at 7;
     - `Hmax` of 7 or less gives `k` 1;
     - the strengths change smoothly: sample 100 distances, with no step larger than a small bound.
3. **`WeatherLook`** (`AgentWars.Presentation/Map/WeatherLook.cs`): every number in the spec's Value Reference as a named constant, with a comment naming the spec line it comes from. Lengths in `R` are multiples of `PieceGeometry.Radius`:
   - rain terrain 0.66 and models 0.80, gloss roughness 0.16, and sheen color `#808C9F` (the mockup's 0.50, 0.58, 0.68) with a base of 0.035 and a share at a shallow angle of 0.55;
   - snow `#F1F6FC`, full cover within 20°, bare beyond 37° (as cosines), greatest cover 0.85, and the rim fade `SnowRimFrom` 0.77 and `SnowRimTo` 0.91 of a disc's radius;
   - heat: red ×1.10, blue ×0.80, warm yellow 0.07 and 0.035;
   - clouds: heights 1.15 R and 1.45 R, greatest opacities 0.50 and 0.40, snow clouds 0.30 thinner, colors `#7C818E` and `#F7F9FD`, patches half a hex to a hex, drift 0.1 R a second, fade width a fifth of a hex (`CloudFadeWidth = MapScale.CellSpanUnits / 5`), and smoothing 1.2 units;
   - particles: a column of 3.5 R;
     - rain: 0.5 R long, 9°, 8 R a second, 45 per hex, opacity 0.60 to 0.20;
     - snow: 0.06 R to 0.10 R across, at least 1.5 px, 0.90 opaque, 0.5 R a second, sway 0.13 R, 70 per hex;
   - shimmer: greatest shift 0.0025 of the view height across, under half that down, waves 1/9 of the view height apart at half a wave a second;
   - the mean hex area `3√3 / 8 × CellSpanUnits²` ≈ 64.95.

   Tests:
   - both cloud heights are under `PieceGeometry.Lift`, and the particle column is above it;
   - the snow cosines are ordered;
   - a panel face's up component (sin `LeanDegrees`) is under the bare cosine;
   - the ring's inner edge (0.81 R) is inside the rim fade, so snow covers the ring, and half the symbol square (0.725 R) is under `SnowRimFrom`, so the symbol stays clear;
   - each color equals its hex value.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~ShownWeather|FullyQualifiedName~WeatherZoom|FullyQualifiedName~WeatherLook|FullyQualifiedName~HexIconLines|FullyQualifiedName~BattleHeader|FullyQualifiedName~HexOverlays"`.

## Phase 6: The Weather Grid and the Per-Cell Row

**Goal.** Two pure functions turn a weather per cell into the bytes the client uploads.

1. **`WeatherCellTable.Encode(IReadOnlyList<WeatherState> byCell)`** (`AgentWars.Presentation/Map/`): one RGBA texel per cell number, with column 0 off the map, laid out as `CellLookTable.EncodeFlags` does. Red is 255 for Rain, green for Snow, blue for Heat, and alpha is 255. The terrain reads it by `marks.number`, so the ground treatment stops at the hex border and hexes of the same weather join with no seam.
2. **`WeatherGrid`** (`AgentWars.Presentation/Surface/WeatherGrid.cs`), modeled on `ShoreDistanceGrid`:
   - `public const int Factor = 4;`
   - `Build(MapSurface surface, IReadOnlyList<WeatherState> byCell, int split)` returns a `WeatherGridImage(int Columns, int Rows, byte[] Rgba, ImmutableArray<bool> CloudChunks)`. `byCell` is indexed like `surface.Cells`, and `split` is the terrain's chunk split, 16.
   - Each texel takes the cell at the middle of its `Factor × Factor` block (`surface.CellNumberAt`). Off-map texels are Mild. RGB holds rain, snow and heat as 0 or 255, so linear filtering gives models, particles and the shimmer a soft edge about one texel wide.
   - Alpha is the cloud depth: the distance to the nearest texel that is neither Rain nor Snow, divided by `WeatherLook.CloudFadeWidth` and clamped to 0 to 1, as 0 to 255. Rain and snow count together, so two cloudy hexes join without a fade.
   - Move `ShoreDistanceGrid`'s private `Sweep` and `Neighbor` into a shared internal class `ChamferSweep` with its own test, rather than copying them (rule 06). `ShoreDistanceGridTests` stays green.
   - `CloudChunks[column × split + row]` is true when the chunk's share of the map UV holds any Rain or Snow texel.
   - `Build` doesn't touch Godot, so it runs on a worker.
3. Tests on a small surface from the existing helpers:
   - off-map texels are Mild, and a rain cell's texels are red;
   - alpha rises from 0 at an area's edge to 255 a fifth of a hex inside;
   - a rain hex beside a snow hex has alpha 255 across their border;
   - the distance wraps on a wrapping surface;
   - `CloudChunks` marks exactly the cloudy chunks;
   - `WeatherCellTable` gives `(cells + 1) × 4` bytes, with the right values.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~WeatherGrid|FullyQualifiedName~WeatherCellTable|FullyQualifiedName~ShoreDistanceGrid|FullyQualifiedName~ChamferSweep"`.

## Phase 7: Switches and the Proof Option

**Goal.** The three effect switches and `weather=` exist in Presentation, tested.

1. **Switches** (decisions log, User):
   - Add `Clouds`, `Precipitation` and `Shimmer` to `LookEffect`, after `RouteFlow` and before `Warmup`.
   - Add rows to `EffectRows.All` in that order:
     - Clouds: "Clouds", "Draws the patchy cloud that hangs under the pieces in rain and snow. Reduce motion holds it still."
     - Precipitation: "Falling rain and snow", "Draws rain and snow falling at the closest views." + `MotionNote`
     - Shimmer: "Heat shimmer", "Makes the air over hot ground shimmer at the closest views." + `MotionNote`
   - Fix the class comment's count to fifteen. The ground treatment has no switch.
   - Tests: the `EffectRows` and `EffectSet` tests take the new count, `effects-off=clouds,precipitation,shimmer` parses, and the words round-trip through `ToText` and `Parse`.
2. **`weather=`** (decisions log, User):
   - In `MapLaunchOptions`, add `weather` to `ProofOnly` and parse `rain|snow|heat|mixed` into a `ProofWeather? Weather` property. A bad value is a problem and is ignored, as for `relief=`. If the file would pass 600 lines, move the value parsing into the new type's `TryParse`.
   - `ProofWeather` (`AgentWars.Presentation/Map/ProofWeather.cs`) is an enum. `ProofWeatherField.For(ImmutableArray<HexCell> cells, HexCell? look, ProofWeather weather)`:
     - Rain, Snow and Heat paint every cell.
     - Mixed paints a pattern like the mockup's within 6 hexes (`HexGrid.Disk`) of `look`, or of the middle cell when `look` is null. Cells more than about 1.5 hex spans south of the look are Heat, cells west of a narrow mild band through the look are Rain, cells east of it are Snow, and the rest are Mild. Use named constants.
     - Tests: all four states appear, the band through the look is Mild, and two calls give the same result.
   - In a battle opened with `battle=`, `mixed` paints Rain.
   - The proof forces the effects, because it has no match.
   - Tests for parsing, the problem text, and the clash with `match=`.
3. **Docs.**
   - `AGENTS.md`'s Running the Map table: add the three names to `effects-off`, and a `weather` row: "`rain`, `snow`, `heat` or `mixed`. The map proof paints that weather, or a mixed pattern around the look, for pictures of the weather effects. With `battle=` the battle takes it, and `mixed` paints rain".
   - `doc/ux/settings.md` line 19 and `doc/ux/map-surface.md` line 283: the three rows.
   - The rows work from Phases 11 to 13. Say so in your report.

**Verify.** `dotnet build`, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~EffectRows|FullyQualifiedName~EffectSet|FullyQualifiedName~MapLaunchOptions|FullyQualifiedName~ProofWeather"`, and `dotnet test AgentWars.Guardrails.Tests`.

## Phase 8: Room and Draw Order

**Goal.** Nothing visible changes. Crowded files get room, and the draw order gets the new places.

1. **`TerrainView.cs`:** move `SourceColorOf`, `ShaderColor` and `ApplyHexGrid` into a new `internal static class TerrainUniforms` with their comments, and update the callers (`grep -rn "TerrainView.SourceColorOf\|TerrainView.ShaderColor\|ApplyHexGrid"`).
2. **`MapDrawOrder`:** add and renumber so `All` still rises strictly:
   - `HeatShimmer = -30`, first in the transparent pass. It moves only the opaque ground, and what draws after it stays crisp (decisions log, Agent).
   - The six ground lines move down by one: `StateBorders` −21, `DisputedStateBorders` −20, `NationalBorders` −19, `DisputedNationalBorders` −18, `Roads` −17 and `Railways` −16.
   - `LowerCloudSheet = -15` and `UpperCloudSheet = -14`, after the railways. The ground lines are hazed with the ground, and the selection ring, infra marks, names, icons, pieces, panels and order overlays draw over the cloud.
   - `InfraDisks = -13`, the fill of the airport, seaport and city disks, which Phase 11 moves into the transparent pass. It lies under the selection ring as the opaque fill does today.
   - `SelectionRings` moves from −13 to −12. `InfraMarks` stays at −11, over the ring and the fill.
   - `WeatherParticles = 5`, after `PieceBadges`, so particles test depth against pieces and panels and fall past and in front of them. `OrderLines`, `SightLines`, `PlaybackGlow` and `Playback` move up by one, to 6 to 9.

   Search for the old numbers in code and docs. Update `MapDrawOrder`'s remarks, and extend `MapDrawOrderTests`: clouds between `Railways` and `InfraDisks`, `InfraDisks` under `SelectionRings`, particles between `PieceBadges` and `OrderLines`, the shimmer lowest.

**Verify.** `dotnet build` and `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapDrawOrder"`.

## Phase 9: Weather Plumbing and the Ground Treatment

**Goal.** A match, a battle and the proof upload their weather, the strengths follow the zoom, and the terrain draws the wet, snow and heat ground (spec, Ground Treatment; acceptance checks 1 to 7, 16, 17, 19, 20, 22 and 23 for the ground).

1. **`WeatherUniforms`** (`AgentWars.Godot/Terrain/WeatherUniforms.cs`): a registry of `ShaderMaterial`s that use the weather. `TerrainView` gets `public WeatherUniforms Weather { get; } = new();`.
   - `Register(material)` adds a material and sets everything current on it: the `WeatherLook` constants, with colors through `TerrainUniforms.SourceColorOf`, the textures, the map size and wrap, the strengths and the clock.
   - `SetCells(ImageTexture)` sets `weather_cells`, and `SetGrid(ImageTexture)` sets `weather_grid`.
   - `SetMap(Vector2 worldSize, bool wraps)` sets `weather_map_size` and `weather_wraps`. These are their own names, so they don't clash with `hex_marks`' `world_size`.
   - `SetStrengths(ground, cloud, motion)` writes only on a change larger than 0.005, or when a value reaches 0 or 1.
   - `SetClock(float seconds, Vector2 drift)` sets `weather_clock` and `cloud_drift`.
   - Log once, at info level, how many materials are registered when a match's map is built, and report the number. It shows whether paints multiply with fades.
2. **`weather_look.gdshaderinc`:**
   - It declares those uniforms and the strengths `weather_ground`, `weather_cloud` and `weather_motion`, each with a default of 0, and every lookup is multiplied by its strength. The two textures declare `hint_default_black`, because Godot's default for an unset sampler is white, which would read as rain, snow, heat and full cloud on a registered material before the first grid arrives. `weather_grid` is filtered and repeats (`filter_linear, repeat_enable`). A material that uses the include and is never registered therefore draws no weather. Phase 10 relies on this for wrecks, the selection gold and the doc shots' pieces.
   - It gives these functions:
     - `weather_uv(world)`, with `fract` of x when `weather_wraps`, as `on_map` does;
     - `weather_at(world)`, the filtered grid;
     - `weather_fbm(p)`, the mockup's `wFbm` and value noise, but with an integer hash of the lattice cell (`uvec2(ivec2(floor(p)))` mixed by integer multiplies and shifts). The mockup's hash multiplies the coordinate by 456 and takes the fraction, which works only near the origin: world coordinates here reach hundreds or thousands of units before the noise scales them, where that fraction is lost in 32-bit floats and the noise turns into stripes or a flat value;
     - `wet_color`, `snow_cover_ground(up_y, noise)`, `heat_cast(color)` and `wet_sheen(normal, view)`, each one of the spec's formulas, shared by the terrain, the hints and the models.
3. **`MapWeather`** (`AgentWars.Godot/Terrain/MapWeather.cs`), a `Node3D` child of `MapScene`, made in `FinishBuild` after `CellLookLayer`:
   - It uploads a mild `weather_cells` and registers the terrain material with `terrain.Weather`. `MapScene` gets a `Weather` property.
   - `Show(ImmutableArray<WeatherState> byCell)`:
     - It returns at once when the array equals the shown one (`SequenceEqual`).
     - Otherwise it updates `weather_cells` in place, so the ground changes at once.
     - Then it starts a `Task.Run` of `WeatherGrid.Build` with a generation number, keeps only the newest result, polled as `MinimapPanel` does, and uploads it with `SetGrid`. Nothing posts from the worker. Poll in `MapWeather`'s own `_Process`, not in `Follow`: a world map covered by a battle (and the map proof's hidden world map) gets no `Follow` call, and its pending build would otherwise hold the loading group below for good.
   - `Follow(CameraPose pose, double aspect)`, each frame:
     - `k` comes from `WeatherZoom.Closeness` with the map's `CameraLimits.MaxDistance` (keep one `CameraLimits` as `LookBands` does), and gives the strengths.
     - The clock advances by the frame's delta. The drift advances by `delta × motion strength × WeatherLook.CloudDrift`, so drifting starts and stops smoothly. Both hold still under Reduce motion (decisions log, User).
   - It implements `ILookSwitchLayer` and joins `MapScene`'s switch list. Phases 11 to 13 give it parts to switch.
   - **Pictures wait for the grid.** `MapScreenshot` and `MapMeasurement` already wait while any node is in the group `MapMeasurement.LoadingGroup` (as `MapDetails` uses it). `MapWeather` joins that group when it starts a grid build and leaves it two frames after it has uploaded the newest result, so a picture never shows, or compiles, only half of the weather. Without this the 30 settle frames can end before the worker does, and the cloud, particle and shimmer shaders would not be drawn at all.
4. **Feed it.**
   - **Matches, playback and recordings:** `MapInspection.SetView` calls `weather.Show(ShownWeather.ForCells(map, view, cells))`. `MapInspection` gets the weather and the scene's cells through its constructor at `MatchMap.cs` line 215. `MatchMap` adds `_scene.Weather.Follow(_rig.Pose, _rig.Aspect);` beside line 265. Keep `MatchMap.cs` at 600 lines or under, moving a helper out if needed.
   - **Battles:** `BattleWiring.ShowView(map, view, board, world)` sets every battle cell to `ShownWeather.ForBattle(parts.Map, strategic, view)`. It runs when the battle opens and with every battle view after that, and it has the map. Don't use `ShowFrame` (line 272), which runs every frame and has no map. Add a small accessor on `BattleMap`. `BattleMap` calls `Follow` beside line 352.
   - **The proof:** `MapView` shows `ProofWeatherField.For(...)` when `weather=` is given, on the world proof and on a `battle=` proof, and calls `Follow` beside line 242.
   - The new-game preview calls nothing and stays mild.
5. **`terrain.gdshader`:** include `weather_look.gdshaderinc`.
   - Read the cell's weather with `texelFetch(weather_cells, ivec2(marks.number, 0), 0)` times `weather_ground`.
   - **Snow,** before the sea mix: `ground = mix(ground, snow_color, cover × 0.85 × snow × (1 − water))`. Here `cover = smoothstep(cos 37°, cos 20°, up.y + (weather_fbm(world.xz × 1.7) − 0.5) × 0.16)`, using the drawn normal `up`.
   - **Rain,** after `color = mix(ground, sea, water)` and before the coastline: `color *= mix(1.0, 0.66, rain)`.
   - **Heat,** in the same place: `color = mix(color, color × vec3(1.10, 1.0, 0.80) + vec3(0.07, 0.035, 0.0), heat)`.
   - **Gloss,** after the marks: `ROUGHNESS = mix(1.0, 0.16, rain × (1 − mark_alpha))`, `SPECULAR = 0.5 × rain × (1 − mark_alpha)`, and `EMISSION += wet_sheen(...) × rain × (1 − mark_alpha) × (1 − haze)`.

   Each formula is a mix with 0 on a mild hex, so it stays exact. `ShaderSourceTests` stays green.
6. **Docs.**
   - `doc/ux/map-surface.md` gets a Weather section: the ground treatment, the border rule, every hex explored or not, the weather rule, and battles. Add Known Deviations: the reference draws no weather on the map.
   - `doc/ux/tactical-battle-controls.md`: the battle's weather covers its map.
   - `doc/architecture-v1.md` (map rendering): the per-cell row, the grid on a worker, `WeatherUniforms`, and the draw order.

**Verify.**
- `dotnet build`, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Weather"` and `dotnet test AgentWars.Guardrails.Tests`.
- The picture check with `weather=mixed`, compared with `strategic-seven-hexes.png` and `strategic-heat-seven-hexes.png`.
- `view=wide`, compared with `strategic-whole-map.png`.
- `battle=831f9dfffffffff weather=snow`, compared with `battle-snow.png`.
- **Compare with weather off.**

## Phase 10: Wet and Snow on the Models

**Goal.** Pieces, panels and hints get the milder wet look and patchy snow on surfaces that face up, with snow only at the rim of a piece's top face and of a tab's top (spec, Models; acceptance check 8). Heat leaves models alone.

1. **`model_weather.gdshaderinc`:** a function that changes the surface's color, roughness, specular and sheen from the world position, the world normal (`(INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz`) and the local radius. A caller with haze (the hints) applies it to the color before the haze mix and multiplies the sheen by `1 − haze`, so far snow and sheen haze like the ground.
   - **Wet:** albedo × `mix(1.0, 0.80, rain)`, roughness toward 0.16, and the sheen.
   - **Snow:** `cover = smoothstep(0.82, 0.96, world_up) × smoothstep(0.30, 0.52, weather_fbm(world.xz × 4.5 + world.y)) × 0.85 × snow`.
   - **The rim:** a material `uniform vec2 snow_rim`, default (0, 0), meaning snow anywhere up-facing. **Not an instance uniform** (decisions log, Agent): Godot gives every instance whose shader declares one a block of 16 slots in a buffer of 65,536, so 4,096 instances at most, and a large match draws over 600 piles of up to 8 painted meshes each, on top of the hints that already use one. The cover is multiplied by `snow_rim.y > snow_rim.x ? smoothstep(snow_rim.x, snow_rim.y, length(local.xz)) : 1.0`, where the vertex stage passes the model-space radius as a varying. Test the order explicitly: GLSL leaves `smoothstep` with equal edges undefined, and some drivers give NaN there.
2. **Paints become shader materials.**
   - `model_paint.gdshader` (`render_mode depth_prepass_alpha`) and `model_paint_clear.gdshader` (`render_mode blend_mix, depth_draw_always`, alpha below 1). Both have `uniform vec4 albedo : source_color`, `roughness` and `metallic`, and include `weather_look` and `model_weather`.
   - Both shaders write `ALPHA = albedo.a`, even when it is 1, which keeps the material in the transparent pass. A shader that writes no alpha draws in the opaque pass, where its priority is ignored and the cloud would haze the piece.
   - `UnitPieceKit.Paint` and `RingPaint`, and `BuildPanelKit.Paint`, make these with the same `RenderPriority` and register them with the kit's `WeatherUniforms?`, which the kit takes in its constructor:
     - `UnitLayer` and `BuildPanelLayer` pass `terrain.Weather`;
     - `TokenLayer` passes its terrain's, if it has one;
     - `TokenDocShots` passes null.
   - Keep the cache keys, adding the rim size of step 3. Fix the types the callers use (`grep -rn "StandardMaterial3D" AgentWars.Godot/Terrain`), such as `PieceTabs.PaintRings`.
   - **Wrecks get no weather** (decisions log, User). `MatchMap` and `BattleMap` give `WreckLayer` a kit of its own, made with no `WeatherUniforms`, in place of `_units.Kit`, so its paints are never registered. Check that the kit's meshes are cheap to make twice, or let the second kit share the first's meshes.
   - **The selection gold gets no weather** (decisions log, Agent). The gold ring paint of a selected piece and the gold bands of `SetLit` come from a kit method that is never registered, such as `SelectionRingPaint(alpha)`, so snow never covers the selection.
   - Godot's `StandardMaterial3D` defaults (specular 0.5, Burley diffuse, Schlick-GGX) match a spatial shader's. To check, print the generated code once with `RenderingServer.ShaderGetCode(RenderingServer.MaterialGetShader(material.GetRid()))`.
3. **Rim radii:** the rim is part of a paint's cache key, with three values: none, a piece's disc (`WeatherLook.SnowRimFrom` and `SnowRimTo` × R) and a tab's disc (the same × `TabRadius`). The kit sets `snow_rim` when it makes the material.
   - The body and the top-face ring take the piece's disc.
   - Each tab's disc and its ring take the tab's disc. `UnitPiece.PaintRings` hands one paint to the top ring and the tabs' rings today, so it now passes a paint for each.
   - The stalk and the foot take the body's color with no rim, a paint of their own, and the post and board have none.
   - Find where `UnitPiece` and `PieceTabs` make the meshes. If a mesh's origin is not on its axis, say so and use its center.
   - Log the number of registered materials once more after the proof's sample pieces are drawn. A number that keeps rising from frame to frame means a fading paint is registered, so find it and keep it out.
4. **Hints:** `hint.gdshader` and `hint_lined.gdshader` include both files with no rim. Their `ROUGHNESS = 1` and `SPECULAR = 0` become the wet mix. The world position is `(MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz`, which includes the instance's transform. `HintLayer.Build` registers both materials with `terrain.Weather`.
5. **Docs.** The Weather section lists the models:
   - the pieces' bodies, rings, tabs, stalks and feet, the panels' boards and posts, and the trees, blocks and other hints are darker and glossy in rain;
   - snow lies in patches on their tops, only at the rim of a symbol or number face;
   - symbols, digits, panel text, flights and marks are unchanged.

**Verify.**
- `dotnet build`, the `WeatherLook` tests and `dotnet test AgentWars.Guardrails.Tests`.
- **Compare with weather off** on `map=western_europe view=closest look=831f9dfffffffff`, where the proof's sample pieces show. This is the main risk of the phase.
- The picture check with `weather=mixed`, compared with `closeup-rain.png` and `closeup-snow.png`.

## Phase 11: Cloud Decks

**Goal.** Rain and snow hexes get two patchy, see-through, unlit sheets at 1.15 R and 1.45 R that stay in their area and haze nothing the player reads (spec, Cloud Decks; acceptance checks 9 to 13 and 21).

1. **`cloud_deck.gdshader`:** `render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled`, and includes `hex_marks.gdshaderinc` and `weather_look.gdshaderinc`.
   - **Vertex stage:** `y` = the highest of the ground at the vertex and at six points around it, from `textureLod(heights, …, 2.0)`, plus `lift` (a per-material uniform of 1.15 R or 1.45 R). The ring's radius is a uniform, the larger of 1.2 units and the sheet's vertex spacing, so a ridge between two vertices doesn't break through the sheet. The sheet is smooth with no steps at hex borders, and peaks may poke through.
   - **Fragment stage:**
     - `cover = smoothstep(0.0, 1.0, grid.a)`, discarding below 0.01;
     - `n = weather_fbm(world.xz × patch + shift + cloud_drift)`, with `patch` chosen so patches are 5 to 10 units across (check in a picture) and `shift` different for each sheet;
     - the snow share is `grid.g / (grid.r + grid.g)`;
     - `alpha = smoothstep(0.30, 0.70, n) × cover × weather_cloud × greatest opacity × mix(1.0, 0.70, snow share)`;
     - the color mixes the rain and snow colors by the snow share, times `mix(0.86, 1.06, n)`.
   - **The selected hex stays clear** (decisions log, User). Read `hint_depth_texture` at `SCREEN_UV`, rebuild the ground's world position behind the pixel with `INV_PROJECTION_MATRIX` and `INV_VIEW_MATRIX`, find its cell with `cell_number_at`, and multiply the alpha by `1 − selected`. `selected` is the largest `cell_flags.g` at that point and at six points 0.6 units around it, because the terrain's ring covers both sides of the hex's border, and the point's own cell alone would leave the ring's outer half hazed.
2. **`CloudDecks`** (`AgentWars.Godot/Terrain/CloudDecks.cs`), made by `MapWeather`:
   - For each chunk that `CloudChunks` marks, two `MeshInstance3D`s go into that chunk's column node (`terrain.ColumnAt`), so they wrap with the terrain.
   - Each uses a coarse copy of the chunk mesh, one vertex about every unit: `ceil(1 / spacing)` grid steps (see the "Mesh spacing" log line). Its last column and row lie on the chunk's edge even when the step doesn't divide the chunk, so neighboring sheets leave no gap. Give `TerrainView.BuildChunk` an optional step, or write a small builder, without copying the chunk code.
   - On the global map the terrain's spacing is already above a unit, so that copy is as fine as the terrain itself. Log the number of cloud vertices when a grid result is shown. The final review measures the frame cost, and if the clouds cost too much there, the first remedy is a coarser step, about 2 units.
   - Two materials with `RenderPriority` `LowerCloudSheet` and `UpperCloudSheet`, `Layers = MapLayers.Drawn`, `CastShadow = Off`, and a `CustomAabb` from `Ground.HeightRange` raised by the upper lift plus a margin.
   - Copy the texture uniforms from the terrain material as `GroundLineMaterials` does, `cell_flags` included, which updates in place. Share its list of names and its copy loop rather than writing a second one (rule 06). Register with `terrain.RegisterLineMaterial` and `terrain.Weather`.
   - A new grid result shows or hides the chunks that changed.
   - Everything is hidden when `LookSwitches.IsOn(LookEffect.Clouds)` is false (`ApplySwitches`). Under Reduce motion the decks stay and stop drifting.
3. **The disk fill over the cloud.** `InfraLayer.DiskMaterial` makes the fill of a disk that isn't a rim with `Transparency` off, so it draws in the opaque pass and the cloud hazes it, while its rim and glyph (`InfraMarks`, transparent) stay crisp. Give the fill `Transparency = Alpha` with its alpha of 1 and `RenderPriority = MapDrawOrder.InfraDisks`, so the whole mark draws over the cloud. The fill then also covers the ground lines that pass under a disk, as its rim and glyph already do: check a city on a road in the mild picture and say what changed. The fortification ticks stay opaque and are hazed with the territory border (decisions log, Agent).
4. **Docs.** The Weather section describes the cloud and what draws over it (and that the ground, the ground lines, the territory border and the fortification ticks lie under it), the draw-order paragraph takes the new numbers and the disk fill's place, and the Clouds row works now.

**Verify.**
- `dotnet build` and `dotnet test AgentWars.Guardrails.Tests`.
- `weather=mixed` at `view=closest`, compared with `closeup-rain.png`: panels crisp in the fog, pieces over it, and no cloud over mild hexes.
- `view=middle`, compared with `strategic-medium.png`.
- One with `select=` on a rain cell of the mixed field: its ring is clear.
- A city, airport or seaport disk in a rain hex is as crisp as one in a mild hex.
- **Compare with weather off.**
- `effects-off=clouds` shows no cloud.

## Phase 12: Falling Rain and Snow

**Goal.** At the closest zooms rain streaks and snowflakes fall in their own hexes, from 3.5 R to the ground (spec, Falling Particles; acceptance checks 14, 15 and 21).

1. **`ParticleField`** (`AgentWars.Presentation/Surface/ParticleField.cs`), with tests:
   - `TileSize = 40.0` and `Tiles = 5`: a window of 5 by 5 tiles centered on the tile under the look point. Test that it covers `CameraFootprint` at the distance where `MotionStrength` first rises above 0, with an aspect of 21 to 9, on the map with the largest `Hmax` (the global map), where that distance is greatest.
   - If the far edge of a tilted view lies outside it, compute the smallest odd `Tiles` that covers it rather than raising the tile size, log it, and report the particle count that follows. A streak 0.5 R long is still several pixels at that edge.
   - `CountPerTile(perHex) = round(perHex × TileSize² / WeatherLook.HexArea)`, about 1108 rain streaks and 1724 flakes. Hexes drawn larger far from the equator get more (decisions log, Agent).
   - `Offsets(seedText, count)`: deterministic offsets and seeds, hashed as `HintPlacement.Unit` does.
   - `WindowOrigin(lookX, lookZ)`, snapped to the tile grid.
2. **Shaders.**
   - `rain.gdshader` draws a two-vertex line (`PrimitiveType.Lines`, one pixel wide), with `UV.y` 0 at the bottom end and 1 at the top.
   - `snow.gdshader` draws a quad that faces the camera, `mix(0.06 R, 0.10 R, seed)` across and at least 1.5 px.
   - Both use `render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled`, include `hex_marks.gdshaderinc` and `weather_look.gdshaderinc`, and take the base from `MODEL_MATRIX`.
   - The height is `fract(seed × k − weather_clock × speed / column) × 3.5 R`, with the rain's 9° slant and the snow's sway, from the mockup.
   - The opacity is the grid's rain (or snow) at the base × `weather_motion`, with the mockup's fade-in at the top. Rain runs from 0.60 at the top to 0.20 at the bottom, and snow is 0.90 at the center with a soft edge.
   - A particle below 0.01 moves outside the clip box.
3. **`WeatherParticles`** (`AgentWars.Godot/Terrain/WeatherParticles.cs`), made by `MapWeather`:
   - 25 rain and 25 snow `MultiMeshInstance3D`s share one rain and one snow `MultiMesh` (with `UseCustomData` for the seed). They are children of the scene, not of the columns, and the grid lookup wraps.
   - `RenderPriority = WeatherParticles`, `Layers = MapLayers.Drawn`, `CastShadow = Off`, and a custom box of the tile's area with the ground's height range plus 3.5 R, so tiles out of view are culled.
   - `Follow` moves the tiles when the snapped origin changes.
   - The particles show only when `weather_motion > 0`, the grid holds rain or snow, `LookSwitches.IsOn(LookEffect.Precipitation)` is true and Reduce motion is off (decisions log, User).
   - Copy the terrain's textures and numbers (`heights`, `world_size`, `wraps`, `height_scale` and the rest) into their materials with the helper the cloud decks use, then register them with `RegisterLineMaterial`, which keeps `height_scale` current, and with `terrain.Weather`. Registering alone copies nothing.
4. **Docs.** Add the particles to the Weather section. The Falling rain and snow row works now.

**Verify.**
- `dotnet build` and the `ParticleField` tests.
- `weather=mixed` at `view=closest`, compared with `closeup-rain.png` and `closeup-snow.png`.
- `view=middle` shows none.

## Phase 13: Heat Shimmer

**Goal.** At the closest zooms the picture of hot ground wobbles a little, rising, and fades toward the heat area's border (spec, Heat Shimmer; acceptance checks 14, 15 and 18). The owner allows leaving it out if it costs too much. If so, stop, say so, and log a row.

1. **`heat_shimmer.gdshader`:** `render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled`, on a 2 by 2 `QuadMesh`, with `POSITION = vec4(VERTEX.xy, 1.0, 1.0);`.
   - It reads `hint_screen_texture` (the opaque pass in Forward+) and `hint_depth_texture`.
   - It rebuilds the ground's world position and reads the heat with `weather_at`.
   - It offsets `SCREEN_UV` by the mockup's phase formula:
     - waves 1/9 of the view height apart, at half a wave a second;
     - at most `0.0025 × VIEWPORT_SIZE.y` pixels across, times heat times `weather_motion`, and 0.4 of that down.
   - It discards where there is no heat.
   - Pieces, panels, names, lines and icons draw after it and stay crisp (decisions log, Agent). The interface is a CanvasLayer and is never touched.
2. **`HeatShimmer`** (`AgentWars.Godot/Terrain/HeatShimmer.cs`): a `MeshInstance3D` child of `MapWeather`, with a `RenderPriority` of `HeatShimmer`, a `CustomAabb` large enough to be in every view (the shader places the quad on the screen, so only culling reads its place) and `Layers = MapLayers.Drawn`. It is a child of the scene and not of the camera: the map proof shares one camera between its world map and its battle, so a quad on the camera would still show the hidden world map's heat over the battle.
   - It shows only when `weather_motion > 0`, the grid holds heat, `Shimmer` is on and Reduce motion is off.
   - Register its material.
3. **Docs.** Add the shimmer to the Weather section. The Heat shimmer row works now.

**Verify.**
- `dotnet build`.
- `weather=heat` at `view=closest`: the panel text and the symbols read easily.
- `view=middle` matches a picture with `effects-off=shimmer`.

## Phase 14: Pictures and the Last Pass

**Goal.** The documentation pictures show the new look, and every document is current.

1. Retake the documentation pictures once (decisions log, User) with `python -m tools.doc_shots --scratch <folder outside the repository>`, with a scratch `APPDATA` and `LOCALAPPDATA` (`tools/doc_shots/README.md`). Look at every changed picture: weather in the shots' months, models kept off water, the dune color, pale hire signs, and the Settings page's new rows. Keep only real changes, and list them with the reason.
2. Last pass over the documents. Search `doc/`, `README.md` and `AGENTS.md` for `weather`, `effects-off`, `MAP EFFECTS`, `dune`, `hire`, `9C8460`, and the old draw priorities −20 to −13.
   - Update `doc/how-to-play.md` where it describes the weather.
   - Update `AGENTS.md`'s status paragraph (The Project): add "rain, snow and heat on the map, with a cloud deck, falling rain and snow and a heat shimmer at the closest views".
   - Every new look is a Known Deviation in `doc/ux/map-surface.md`, with the owner's choices.
3. List in your report the spec's acceptance checks that a picture showed, and the ones that only a running match can show: motion, smooth zoom, clicks through cloud, a match with the weather rule off, the Weather tab off, Reduce motion.

**Verify.** `dotnet build`, `dotnet test AgentWars.Guardrails.Tests`, and `python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media`.

## For the Later Stages

- **Final review and full tests:** run every suite.
  - Measure frame cost with `measure=` on the global map with six sides and on Western Europe with two, with the effects on and with `effects-off=clouds,precipitation,shimmer`, and record it in `doc/architecture-v1.md` as earlier looks are.
  - If the particles or the shimmer push a view past the budget the architecture document gives, lower the counts first, then drop the shimmer, and log it.
  - Time the hint build of the global map before and after the footprint check. It tests 9 texels per spot instead of 1, and runs once per map.
- **Try the feature:**
  - Use `weather=` on the proof for the checks a picture shows.
  - Use a match for the rest: a winter month on the global map with the rule on and off, a battle in rain, the Weather tab off, Reduce motion, and each switch.
  - Look at the hire-only signs, the dunes on the default palette, and models along lakes and coasts.
  - Look at `northern_america` at several zooms for any line across the map.
